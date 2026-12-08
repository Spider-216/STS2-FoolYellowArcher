#Requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GameDataDir,
    [Parameter(Mandatory)][string]$AssetRoot,
    [Parameter(Mandatory)][string]$ReleaseZip,
    [string]$OutputDir = (Join-Path $PSScriptRoot 'artifacts/fool_yellow_archer')
)

$ErrorActionPreference = 'Stop'
$GameDataDir = (Resolve-Path -LiteralPath $GameDataDir).Path
$AssetRoot = (Resolve-Path -LiteralPath $AssetRoot).Path
$ReleaseZip = (Resolve-Path -LiteralPath $ReleaseZip).Path
$buildOutput = Join-Path $PSScriptRoot '.godot/release-build'
$pack = Join-Path $buildOutput 'fool_yellow_archer.pck'

dotnet build (Join-Path $PSScriptRoot 'FoolYellowArcher.csproj') -c Release --output $buildOutput "-p:GameDataDir=$GameDataDir" "-p:NaifrogAssetRoot=$AssetRoot"
if ($LASTEXITCODE -ne 0) { throw 'The MOD assembly failed to build.' }

python (Join-Path $PSScriptRoot 'pack_portraits.py') $ReleaseZip $pack
if ($LASTEXITCODE -ne 0) { throw 'The Godot resource pack failed to build.' }

New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $buildOutput 'fool_yellow_archer.dll'), $pack, (Join-Path $PSScriptRoot 'fool_yellow_archer.json') -Destination $OutputDir
Write-Output (Resolve-Path -LiteralPath $OutputDir).Path
