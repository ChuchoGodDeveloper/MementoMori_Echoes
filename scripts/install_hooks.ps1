$ErrorActionPreference = "Stop"
$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path

Push-Location $RepoRoot
try {
    git config core.hooksPath .githooks
    git lfs install --local | Out-Null
    Write-Host "Git hooks activados en .githooks y Git LFS configurado." -ForegroundColor Green
}
finally {
    Pop-Location
}
