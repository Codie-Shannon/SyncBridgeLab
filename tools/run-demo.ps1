$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
Set-Location $RepoRoot

$Python = Get-Command python -ErrorAction SilentlyContinue
if (-not $Python) { $Python = Get-Command py -ErrorAction SilentlyContinue }
if (-not $Python) { throw 'Python is required to serve the evidence UI.' }

Write-Host 'Evidence UI: http://127.0.0.1:5080/overview.html' -ForegroundColor Cyan
& $Python.Source -m http.server 5080 --bind 127.0.0.1 --directory .\evidence-site
