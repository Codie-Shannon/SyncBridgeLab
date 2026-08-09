$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
Set-Location $RepoRoot

$ChromeCandidates = @(
    "$env:ProgramFiles\Google\Chrome\Application\chrome.exe"
    "$env:ProgramFiles(x86)\Google\Chrome\Application\chrome.exe"
    "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe"
    "$env:LocalAppData\Google\Chrome\Application\chrome.exe"
)

$Chrome = $ChromeCandidates |
    Where-Object { Test-Path $_ -PathType Leaf } |
    Select-Object -First 1

if (-not $Chrome) {
    throw 'Chrome or Edge was not found.'
}

$Site = Join-Path $RepoRoot 'evidence-site'
$Group1 = Join-Path $RepoRoot 'docs\screenshot-groups\screenshot-group-01-sg01-offline-outbox-sync-and-device-continuity'
$Group2 = Join-Path $RepoRoot 'docs\screenshot-groups\screenshot-group-02-sg02-conflict-review-recovery-and-audit-evidence'

function Capture {
    param([string]$Page, [string]$Target, [int]$Width, [int]$Height)

    $Uri = [System.Uri]::new((Join-Path $Site $Page)).AbsoluteUri
    & $Chrome `
        --headless=new `
        --disable-gpu `
        --hide-scrollbars `
        --force-device-scale-factor=1 `
        "--window-size=$Width,$Height" `
        "--screenshot=$Target" `
        $Uri

    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $Target -PathType Leaf)) {
        throw "Screenshot capture failed: $Target"
    }
}

Capture 'overview.html'  (Join-Path $Group1 '01-desktop-overview.png') 1440 900
Capture 'workflow.html'  (Join-Path $Group1 '02-desktop-workflow.png') 1440 900
Capture 'review.html'    (Join-Path $Group1 '03-desktop-review.png') 1440 900
Capture 'workflow.html'  (Join-Path $Group1 '04-mobile-workflow.png') 390 844

Capture 'assurance.html' (Join-Path $Group2 '01-desktop-assurance.png') 1440 900
Capture 'reporting.html' (Join-Path $Group2 '02-desktop-reporting.png') 1440 900
Capture 'boundaries.html'(Join-Path $Group2 '03-desktop-boundaries.png') 1440 900
Capture 'assurance.html' (Join-Path $Group2 '04-mobile-assurance.png') 390 844

Write-Host 'Two screenshot groups recaptured.' -ForegroundColor Green
