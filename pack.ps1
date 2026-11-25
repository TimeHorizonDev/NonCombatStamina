<#
.SYNOPSIS
  Builds the Hexium/Thunderstore zip for NonCombatStamina.

.DESCRIPTION
  Packages a flat zip in ..\_Publish (or -PublishDir). The store README is generated
  at pack time from README.md: the "Building from source" section is replaced with a
  GitHub source link, and the ServerSync license path is adjusted for the flat layout.
  There is no second committed README.

  Build the Release configuration first (or pass -Build).
#>
param(
    [string]$Configuration = "Release",
    [string]$PublishDir = "",
    [switch]$Build
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
if (-not $PublishDir) {
    $PublishDir = Join-Path $root "..\_Publish"
}

if ($Build) {
    $msbuild = "C:\Program Files\Microsoft Visual Studio\18\Professional\MSBuild\Current\Bin\MSBuild.exe"
    & $msbuild (Join-Path $root "NonCombatStamina.csproj") /restore /p:Configuration=$Configuration /v:minimal
    if ($LASTEXITCODE -ne 0) { throw "MSBuild failed with exit code $LASTEXITCODE" }
}

$manifest = Get-Content (Join-Path $root "manifest.json") -Raw | ConvertFrom-Json
$version = $manifest.version_number
$dll = Join-Path $root "bin\$Configuration\NonCombatStamina.dll"
if (-not (Test-Path $dll)) {
    throw "Missing $dll. Build the $Configuration configuration first, or pass -Build."
}

New-Item -ItemType Directory -Force -Path $PublishDir | Out-Null
$stage = Join-Path $PublishDir "_ncs_zip_stage"
$zip = Join-Path $PublishDir "TimeHorizon-NonCombatStamina-$version.zip"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

$readme = Get-Content (Join-Path $root "README.md") -Raw
$packaged = [regex]::Replace(
    $readme,
    '(?ms)^## Building from source\r?\n.*?(?=\r?\n## )',
    "Source code and build instructions: https://github.com/TimeHorizonDev/NonCombatStamina`r`n"
)
$packaged = $packaged.Replace('`libs/ServerSync.LICENSE.txt`', '`ServerSync.LICENSE.txt`')
$utf8NoBom = New-Object System.Text.UTF8Encoding $false
[System.IO.File]::WriteAllText((Join-Path $stage "README.md"), $packaged, $utf8NoBom)

Copy-Item (Join-Path $root "manifest.json") $stage
Copy-Item (Join-Path $root "icon.png") $stage
Copy-Item (Join-Path $root "CHANGELOG.md") $stage
Copy-Item (Join-Path $root "LICENSE") $stage
Copy-Item (Join-Path $root "libs\ServerSync.LICENSE.txt") (Join-Path $stage "ServerSync.LICENSE.txt")
Copy-Item $dll $stage

if (Test-Path $zip) { Remove-Item $zip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
Remove-Item $stage -Recurse -Force

$zi = Get-Item $zip
Write-Host ("Wrote {0} ({1} bytes)" -f $zi.FullName, $zi.Length)
