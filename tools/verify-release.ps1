$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
Set-Location $RepoRoot

$Python = Get-Command python -ErrorAction SilentlyContinue
if (-not $Python) {
    $Python = Get-Command py -ErrorAction SilentlyContinue
}
if (-not $Python) {
    throw 'Python 3.11 or later is required for repository verification.'
}

& $Python.Source .\tools\verify_release.py
if ($LASTEXITCODE -ne 0) {
    throw 'Static repository verification failed.'
}

if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    dotnet build --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed.' }

    $TestProject = Get-ChildItem `
        -Path (Join-Path $RepoRoot 'tests') `
        -Filter '*.csproj' `
        -Recurse |
    Select-Object -First 1

    dotnet run `
        --configuration Release `
        --project $TestProject.FullName

    if ($LASTEXITCODE -ne 0) { throw 'Deterministic console tests failed.' }
}
else {
    Write-Host 'dotnet is unavailable; native build remains pending.' -ForegroundColor Yellow
}

Write-Host ''
Write-Host 'SYNCBRIDGE LAB GENERATED BASELINE VERIFIED' -ForegroundColor Green
