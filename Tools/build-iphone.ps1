# Prepares the game for iPhones. It ends with a project for a Mac, because only a Mac can finish an iPhone app:
#   %LOCALAPPDATA%\CardGameBuild\iPhone.zip
# It builds a copy of the project, so Unity can stay open. Only saved changes are included.
$ErrorActionPreference = "Stop"

$repo = "TotiVasilev/Card-Game"
$project = Split-Path $PSScriptRoot
$work = "$env:LOCALAPPDATA\CardGameBuild"
$copy = "$work\iPhone"
$out = "$work\iPhone project"
$zip = "$work\iPhone.zip"
$log = "$work\iphone.log"
[Net.ServicePointManager]::SecurityProtocol = "Tls12"

$tags = @((Invoke-RestMethod "https://api.github.com/repos/$repo/releases?per_page=100") | ForEach-Object { $_.tag_name })
$newest = $tags | Where-Object { $_ -match '^v\d+\.\d+\.\d+$' } | ForEach-Object { [version]$_.Substring(1) } | Sort-Object | Select-Object -Last 1
if (-not $newest) { throw "Publish the Windows version first." }

$editor = ([regex]::Match((Get-Content "$project\ProjectSettings\ProjectVersion.txt" -Raw), 'm_EditorVersion: (\S+)')).Groups[1].Value
$unityFolder = "C:\Program Files\Unity\Hub\Editor\$editor\Editor"
if (-not (Test-Path "$unityFolder\Data\PlaybackEngines\iOSSupport")) { throw "Unity needs its iPhone part: Unity Hub, Installs, Add modules, iOS Build Support." }

Write-Output "Preparing version $newest for iPhones ..."
foreach ($folder in "Assets", "Packages", "ProjectSettings") {
    robocopy "$project\$folder" "$copy\$folder" /MIR /MT:16 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copying $folder failed." }
}
# These parts of Unity are only for the editor or not used by the game. Without them the app is smaller.
$manifest = "$copy\Packages\manifest.json"
$text = [IO.File]::ReadAllText($manifest) -replace '(?m)^\s*"com\.unity\.(ai\.assistant|ai\.inference|ai\.navigation|collab-proxy|timeline|visualscripting)": "[^"]*",\r?\n', ''
[IO.File]::WriteAllText($manifest, $text)
New-Item -ItemType Directory -Force "$copy\Assets\Editor" | Out-Null
# The one for Android is needed too: it prepares the pictures.
Copy-Item "$PSScriptRoot\Android\*", "$PSScriptRoot\iPhone\*.cs" "$copy\Assets\Editor" -Force

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
$env:CARDGAME_VERSION = "$newest"
$env:CARDGAME_OUT = $out
$unity = Start-Process "$unityFolder\Unity.exe" -PassThru -ArgumentList "-batchmode", "-projectPath", "`"$copy`"", "-buildTarget", "iOS", "-executeMethod", "IosBuild.Run", "-logFile", "`"$log`""
$null = $unity.Handle
$unity.WaitForExit()
if ($unity.ExitCode -ne 0 -or -not (Test-Path "$out\Unity-iPhone.xcodeproj")) { throw "Preparing failed. See $log" }

if (Test-Path $zip) { Remove-Item $zip }
& "$env:SystemRoot\System32\tar.exe" -a -c -f $zip -C $out .
if ($LASTEXITCODE -ne 0) { throw "Packing failed." }
Write-Output ("{0:0} MB in {1}" -f ((Get-Item $zip).Length / 1MB), $zip)
