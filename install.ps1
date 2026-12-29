# Installs the whole modpack. Usage: powershell -ExecutionPolicy Bypass -File install.ps1 [-GameDir "D:\...\The Planet Crafter"]
param([string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\The Planet Crafter", [string]$PluginDir)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path "$GameDir\BepInEx\core\BepInEx.dll")) { throw "BepInEx 5 not found in $GameDir" }
if (Get-Process 'Planet Crafter' -ErrorAction SilentlyContinue) { throw "Close the game first" }
if (-not $PluginDir) { $PluginDir = "$GameDir\BepInEx\plugins" }

# akarnokd's mods (Apache-2.0) are downloaded from the author's own release, not copied into this repository.
$release = 'https://github.com/akarnokd/ThePlanetCrafterMods/releases/download/v810'
$mods = 'CheatCraftFromNearbyContainers', 'CheatAutoStore', 'UIContinue', 'UIInventoryMoveMultiple', 'UIModConfigMenu'
$tmp = Join-Path $env:TEMP ("modpack-" + [guid]::NewGuid())
New-Item -ItemType Directory -Force $tmp, $PluginDir | Out-Null
foreach ($mod in $mods) {
    $zip = "$tmp\$mod.zip"
    Invoke-WebRequest "$release/akarnokd-$mod.zip" -OutFile $zip -UseBasicParsing
    # Skip if this DLL is already installed somewhere, otherwise BepInEx would see it twice.
    if (Get-ChildItem $PluginDir -Recurse -Filter "$mod.dll") { "Already installed: $mod"; continue }
    Expand-Archive $zip -DestinationPath "$PluginDir\akarnokd-$mod" -Force
    "Installed: $mod"
}
Remove-Item $tmp -Recurse -Force

# Auto Store on V instead of K, range 40 m. An existing config is left alone.
$cfg = "$GameDir\BepInEx\config\akarnokd.theplanetcraftermods.cheatautostore.cfg"
if (-not (Test-Path $cfg)) {
    New-Item -ItemType Directory -Force (Split-Path $cfg) | Out-Null
    Set-Content $cfg "[General]", "Key = <Keyboard>/V", "Range = 40"
}

& "$PSScriptRoot\src\build.ps1" -GameDir $GameDir -OutDir "$PluginDir\JustinHelfer"
