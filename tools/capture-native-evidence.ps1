param(
    [string]$RepoRoot = (Split-Path -Parent $PSScriptRoot)
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Set-Location $RepoRoot

function Resolve-Browser {
    foreach ($Path in @(
        'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
        'C:\Program Files\Microsoft\Edge\Application\msedge.exe'
        'C:\Program Files\Google\Chrome\Application\chrome.exe'
        'C:\Program Files (x86)\Google\Chrome\Application\chrome.exe'
    )) {
        if (Test-Path -LiteralPath $Path -PathType Leaf) { return $Path }
    }
    throw 'Microsoft Edge or Google Chrome is required for native evidence capture.'
}

function Assert-CaptureRoute {
    param([Parameter(Mandatory)][string]$Url)

    try {
        $Response = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 10
    }
    catch {
        throw "Evidence route preflight failed for ${Url}: $($_.Exception.Message)"
    }

    if ($Response.StatusCode -lt 200 -or $Response.StatusCode -ge 300) {
        throw "Evidence route preflight returned HTTP $($Response.StatusCode) for $Url"
    }

    $Body = [string]$Response.Content
    if ([string]::IsNullOrWhiteSpace($Body)) {
        throw "Evidence route preflight returned an empty body for $Url"
    }

    $ErrorSignals = @(
        '404',
        'Not Found',
        'page could not be found',
        'Cannot GET',
        'ERR_CONNECTION'
    )

    foreach ($Signal in $ErrorSignals) {
        if ($Body.IndexOf($Signal, [System.StringComparison]::OrdinalIgnoreCase) -ge 0) {
            throw "Evidence route preflight found error text '$Signal' for $Url"
        }
    }
}

$Browser = Resolve-Browser
$WebProject = Join-Path $RepoRoot 'src\SyncBridgeLab.Web\SyncBridgeLab.Web.csproj'
$WebDll = Join-Path $RepoRoot 'src\SyncBridgeLab.Web\bin\Release\net8.0\SyncBridgeLab.Web.dll'
$LogRoot = Join-Path $RepoRoot 'artifacts\native-web'
$StdOut = Join-Path $LogRoot 'stdout.log'
$StdErr = Join-Path $LogRoot 'stderr.log'
$Port = 5184
$BaseUrl = "http://127.0.0.1:$Port"

New-Item -ItemType Directory -Force -Path $LogRoot | Out-Null
Remove-Item -LiteralPath $StdOut,$StdErr -Force -ErrorAction SilentlyContinue

dotnet build $WebProject --configuration Release --no-restore
if ($LASTEXITCODE -ne 0) { throw 'SyncBridge Lab Web Release build failed before evidence capture.' }

$Process = Start-Process `
    -FilePath 'dotnet' `
    -ArgumentList @($WebDll,'--urls',$BaseUrl) `
    -WorkingDirectory (Split-Path $WebProject -Parent) `
    -RedirectStandardOutput $StdOut `
    -RedirectStandardError $StdErr `
    -PassThru

try {
    $Healthy = $false
    for ($Attempt=1; $Attempt -le 40; $Attempt++) {
        Start-Sleep -Milliseconds 500
        try {
            $Response = Invoke-RestMethod -Uri "$BaseUrl/health" -TimeoutSec 2
            if ($Response.status -eq 'Healthy') { $Healthy = $true; break }
        } catch {}
        if ($Process.HasExited) { break }
    }

    if (-not $Healthy) {
        throw (
            "SyncBridge Lab web host did not become healthy.`r`n" +
            (Get-Content -LiteralPath $StdErr -Raw -ErrorAction SilentlyContinue)
        )
    }

    $Smoke = [ordered]@{
        health = Invoke-RestMethod -Uri "$BaseUrl/health"
        status = Invoke-RestMethod -Uri "$BaseUrl/api/status"
        demo = Invoke-RestMethod -Uri "$BaseUrl/api/demo"
    }

    $Command = @{
        commandId = 'CMD-001'
        deviceId = 'DEVICE-A'
        recordId = 'REC-001'
        baseVersion = 1
        data = @{ name = 'Offline value' }
        createdAt = (Get-Date).ToUniversalTime().ToString('o')
    } | ConvertTo-Json -Depth 5

    $Smoke.queue = Invoke-RestMethod `
        -Uri "$BaseUrl/api/outbox" `
        -Method Post `
        -ContentType 'application/json' `
        -Body $Command

    $Smoke.outbox = Invoke-RestMethod -Uri "$BaseUrl/api/outbox?take=10"

    $Smoke.ack = Invoke-RestMethod `
        -Uri "$BaseUrl/api/outbox/ack/CMD-001" `
        -Method Post

    $Push = @{
        commandId='PUSH-001'
        baseVersion=2
        serverVersion=2
    } | ConvertTo-Json

    $Smoke.push = Invoke-RestMethod `
        -Uri "$BaseUrl/api/sync/push" `
        -Method Post `
        -ContentType 'application/json' `
        -Body $Push

    $ConflictBody = @{
        recordId='REC-009'
        localVersion=3
        remoteVersion=4
        localData=@{ name='Local' }
        remoteData=@{ name='Remote' }
    } | ConvertTo-Json -Depth 5

    $Smoke.conflict = Invoke-RestMethod `
        -Uri "$BaseUrl/api/conflicts" `
        -Method Post `
        -ContentType 'application/json' `
        -Body $ConflictBody

    $Resolve = @{ choice='Manual' } | ConvertTo-Json

    $Smoke.resolve = Invoke-RestMethod `
        -Uri "$BaseUrl/api/conflicts/$($Smoke.conflict.conflictId)/resolve" `
        -Method Post `
        -ContentType 'application/json' `
        -Body $Resolve

    $Smoke.audit = Invoke-RestMethod -Uri "$BaseUrl/api/audit"

    if (
        $Smoke.queue.state -ne 'Queued' -or
        @($Smoke.outbox).Count -ne 1 -or
        $Smoke.ack.state -ne 'Acknowledged' -or
        $Smoke.push.state -ne 'Synced' -or
        $Smoke.resolve.state -ne 'Resolved' -or
        @($Smoke.audit).Count -lt 4
    ) {
        throw 'SyncBridge Lab native sync API smoke failed.'
    }

    $EvidenceRoot = Join-Path $RepoRoot 'docs\screenshot-groups'
    $TempProfile = Join-Path $env:TEMP ('SyncBridgeLab-Browser-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path $TempProfile | Out-Null

    try {
        $Specs = @(
            [pscustomobject]@{Group='screenshot-group-01-offline-outbox-sync-and-device-continuity';File='01-desktop-overview.png';Page='overview.html';Size='1440,900'}
            [pscustomobject]@{Group='screenshot-group-01-offline-outbox-sync-and-device-continuity';File='02-desktop-workflow.png';Page='workflow.html';Size='1440,900'}
            [pscustomobject]@{Group='screenshot-group-01-offline-outbox-sync-and-device-continuity';File='03-desktop-review.png';Page='review.html';Size='1440,900'}
            [pscustomobject]@{Group='screenshot-group-01-offline-outbox-sync-and-device-continuity';File='04-mobile-workflow.png';Page='workflow.html';Size='390,844'}
            [pscustomobject]@{Group='screenshot-group-02-conflict-review-recovery-and-audit-evidence';File='01-desktop-assurance.png';Page='assurance.html';Size='1440,900'}
            [pscustomobject]@{Group='screenshot-group-02-conflict-review-recovery-and-audit-evidence';File='02-desktop-reporting.png';Page='reporting.html';Size='1440,900'}
            [pscustomobject]@{Group='screenshot-group-02-conflict-review-recovery-and-audit-evidence';File='03-desktop-boundaries.png';Page='boundaries.html';Size='1440,900'}
            [pscustomobject]@{Group='screenshot-group-02-conflict-review-recovery-and-audit-evidence';File='04-mobile-assurance.png';Page='assurance.html';Size='390,844'}
        )

        foreach ($Spec in $Specs) {
            $GroupDir = Join-Path $EvidenceRoot $Spec.Group
            New-Item -ItemType Directory -Force -Path $GroupDir | Out-Null
            $Output = Join-Path $GroupDir $Spec.File
            $CaptureUrl = "$BaseUrl/$($Spec.Page)"

            Assert-CaptureRoute -Url $CaptureUrl
            Remove-Item -LiteralPath $Output -Force -ErrorAction SilentlyContinue

            $Args = @(
                '--headless=new'
                '--disable-gpu'
                '--hide-scrollbars'
                "--user-data-dir=$TempProfile"
                "--window-size=$($Spec.Size)"
                "--screenshot=$Output"
                $CaptureUrl
            )

            $Capture = Start-Process -FilePath $Browser -ArgumentList $Args -Wait -PassThru

            if ($Capture.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $Output -PathType Leaf)) {
                throw "Browser evidence capture failed: $($Spec.File)"
            }
        }
    }
    finally {
        Remove-Item -LiteralPath $TempProfile -Recurse -Force -ErrorAction SilentlyContinue
    }

    [System.IO.File]::WriteAllText(
        (Join-Path $LogRoot 'api-smoke.json'),
        (($Smoke | ConvertTo-Json -Depth 20) + "`n"),
        (New-Object System.Text.UTF8Encoding($false))
    )

    Write-Host 'SYNCBRIDGE LAB NATIVE WEB EVIDENCE PASSED' -ForegroundColor Green
    Write-Host 'Outbox/push/conflict/audit smoke: passed'
    Write-Host 'Native screenshots: 8'
}
finally {
    if ($Process -and -not $Process.HasExited) {
        Stop-Process -Id $Process.Id -Force -ErrorAction SilentlyContinue
        $Process.WaitForExit()
    }
}
