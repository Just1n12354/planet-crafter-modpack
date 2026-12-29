# Build and install. Usage: .\build.ps1 [-GameDir "D:\SteamLibrary\steamapps\common\The Planet Crafter"] [-OutDir folder]
param([string]$GameDir = "C:\Program Files (x86)\Steam\steamapps\common\The Planet Crafter", [string]$OutDir)
$ErrorActionPreference = 'Stop'
$spiel = $GameDir
if (-not (Test-Path "$spiel\BepInEx\core\BepInEx.dll")) { throw "BepInEx 5 not found in $spiel" }
$m = "$spiel\Planet Crafter_Data\Managed"
if (-not $OutDir) { $OutDir = "$spiel\BepInEx\plugins\JustinHelfer" }
$ziel = $OutDir
New-Item -ItemType Directory -Force $ziel | Out-Null
$refs = @('mscorlib', 'netstandard', 'System', 'System.Core', 'Assembly-CSharp', 'Unity.Netcode.Runtime', 'Unity.InputSystem',
    'Unity.TextMeshPro', 'UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.IMGUIModule', 'UnityEngine.TextRenderingModule',
    'UnityEngine.UI', 'UnityEngine.UIModule', 'UnityEngine.UIElementsModule') | ForEach-Object { "$m\$_.dll" }
$refs += "$spiel\BepInEx\core\BepInEx.dll", "$spiel\BepInEx\core\0Harmony.dll"
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$a = @('/nologo', '/target:library', '/nostdlib', '/noconfig', '/codepage:65001', "/out:$ziel\JustinHelfer.dll")
$a += $refs | Where-Object { Test-Path $_ } | ForEach-Object { "/reference:$_" }
& $csc @a "$PSScriptRoot\JustinHelfer.cs"
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
"Built: $ziel\JustinHelfer.dll"
