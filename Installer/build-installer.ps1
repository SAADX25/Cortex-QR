$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..")
$publishDir = Join-Path $root "publish\win-x64"
$scriptPath = Join-Path $PSScriptRoot "CortexQR.iss"

# Clean previous publish artifacts so no stale v1 files remain
if (Test-Path $publishDir) {
    Write-Host "Cleaning previous publish folder..."
    Remove-Item -Recurse -Force $publishDir
}

Write-Host "Publishing Cortex QR v2.0.0 (win-x64 self-contained Release)..."
dotnet publish (Join-Path $root "CortexQR.csproj") `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -o $publishDir `
    /p:PublishSingleFile=false `
    /p:DebugType=None `
    /p:DebugSymbols=false

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$isccCommand = Get-Command "ISCC.exe" -ErrorAction SilentlyContinue
$isccPath = if ($isccCommand) { $isccCommand.Source } else { $null }

if (-not $isccPath) {
    $candidates = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    )
    foreach ($candidate in $candidates) {
        if (Test-Path $candidate) {
            $isccPath = $candidate
            break
        }
    }
}

if (-not $isccPath) {
    throw "ISCC.exe was not found. Install Inno Setup 6, then run this script again."
}

Write-Host "Building installer with Inno Setup ($isccPath)..."
& $isccPath $scriptPath
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE"
}

Write-Host "Done. Installer output:"
Get-ChildItem (Join-Path $PSScriptRoot "Output") -Filter "*.exe" | Select-Object Name, Length, LastWriteTime
