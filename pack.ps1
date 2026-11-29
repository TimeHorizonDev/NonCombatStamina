<#
.SYNOPSIS
  Builds Hexium and/or Thunderstore zips for NonCombatStamina.

.DESCRIPTION
  Packages a flat zip in ..\_Publish (or -PublishDir) for each requested store.
  The store README is generated at pack time from README.md: the More mods
  section is filled with that store's links only, the Building from source, Support, and For mod authors
  sections are omitted, GitHub links other than the ValheimMods support repo are scrubbed, and the
  ServerSync license path is adjusted for the flat layout. There is no
  second committed README.

  Build the Release configuration first (or pass -Build). Nothing is deployed.
#>
param(
    [ValidateSet("Hexium", "Thunderstore", "Both")]
    [string]$Store = "Both",
    [string]$Configuration = "Release",
    [string]$PublishDir = "",
    [switch]$Build
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$packStore = Join-Path $root "..\_Publish\PackStore.ps1"
if (-not (Test-Path -LiteralPath $packStore)) {
    throw "Missing shared packer: $packStore"
}
. $packStore

if ($Build) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
    $msbuild = $null
    if (Test-Path -LiteralPath $vswhere) {
        $msbuild = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
    }
    if (-not $msbuild) {
        $msbuild = "C:\Program Files\Microsoft Visual Studio\18\Professional\MSBuild\Current\Bin\MSBuild.exe"
    }
    if (-not (Test-Path -LiteralPath $msbuild)) { throw "MSBuild was not found." }
    & $msbuild (Join-Path $root "NonCombatStamina.csproj") /restore /p:Configuration=$Configuration /v:minimal
    if ($LASTEXITCODE -ne 0) { throw "MSBuild failed with exit code $LASTEXITCODE" }
}

$manifest = (Get-Utf8Text (Join-Path $root "manifest.json")) | ConvertFrom-Json
$version = $manifest.version_number
$plugin = Get-Utf8Text (Join-Path $root "NonCombatStamina.cs")
$pluginVersion = [regex]::Match($plugin, 'const string VERSION = "([^"]+)"').Groups[1].Value
if ($pluginVersion -ne $version) {
    throw "manifest.json is version $version but NonCombatStamina.cs says $pluginVersion."
}

$stores = if ($Store -eq "Both") { @("Hexium", "Thunderstore") } else { @($Store) }
foreach ($s in $stores) {
    Export-TimeHorizonStorePackage `
        -Store $s `
        -RepoRoot $root `
        -PublishDir $PublishDir `
        -ModId "NonCombatStamina" `
        -DllFileName "NonCombatStamina.dll" `
        -Configuration $Configuration `
        -ReadmeReplacements @{
            '`libs/ServerSync.LICENSE.txt`' = '`ServerSync.LICENSE.txt`'
        } `
        -ExtraFiles @(
            @{ Src = "LICENSE"; Dest = "LICENSE" },
            @{ Src = "libs\ServerSync.LICENSE.txt"; Dest = "ServerSync.LICENSE.txt" }
        )
}
