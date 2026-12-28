# Publishes the app and builds its installer.
# Usage: powershell -ExecutionPolicy Bypass -File installer\Build-Installer.ps1 [-OutputDir D:\Downloads]
param([string]$OutputDir = 'D:\Downloads')

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repo 'src\VR.StreamFlickerFix\VR.StreamFlickerFix.csproj'
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1

if (-not $iscc) { throw 'Inno Setup 6 was not found.' }

dotnet publish $project -p:PublishProfile=win-x64 --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
& $iscc /Q "/DAppVersion=$version" "/DOutputDir=$OutputDir" (Join-Path $PSScriptRoot 'StreamFlickerFix.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed.' }

Write-Host "Built $OutputDir\StreamFlickerFixSetup-$version.exe"
