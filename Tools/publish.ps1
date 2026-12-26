# Builds the game for Windows and puts it on GitHub, where friends can download it:
#   https://github.com/TotiVasilev/Card-Game/releases/latest
#
#   .\Tools\publish.ps1 -Notes "What is new"     builds and publishes the next version
#   .\Tools\publish.ps1 -BuildOnly               only builds and checks it
#
# It builds a copy of the project, so Unity can stay open. Only saved changes are included.
param([string]$Notes = "New version of the game.", [switch]$BuildOnly)
$ErrorActionPreference = "Stop"

$repo = "TotiVasilev/Card-Game"
$project = Split-Path $PSScriptRoot
$work = "$env:LOCALAPPDATA\CardGameBuild"
$copy = "$work\Project"
$out = "$work\Card Game"
$zip = "$work\CardGame.zip"
$gh = "$work\gh\bin\gh.exe"
[Net.ServicePointManager]::SecurityProtocol = "Tls12"

if (-not $BuildOnly) {
    & $gh auth status --hostname github.com | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Not signed in to GitHub. Run: & `"$gh`" auth login --hostname github.com --git-protocol https --web" }
}

# The next number after the newest version on GitHub. The first one is 0.1.0.
$version = "0.1.0"
$tags = @((Invoke-RestMethod "https://api.github.com/repos/$repo/releases") | ForEach-Object { $_.tag_name } | Where-Object { $_ -match '^v\d+\.\d+\.\d+$' })
if ($tags.Count -gt 0) {
    $newest = $tags | ForEach-Object { [version]$_.Substring(1) } | Sort-Object | Select-Object -Last 1
    $version = "{0}.{1}.{2}" -f $newest.Major, $newest.Minor, ($newest.Build + 1)
}
Write-Output "Building version $version ..."

foreach ($folder in "Assets", "Packages", "ProjectSettings") {
    robocopy "$project\$folder" "$copy\$folder" /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copying $folder failed." }
}
$settings = "$copy\ProjectSettings\ProjectSettings.asset"
$text = [IO.File]::ReadAllText($settings) -replace '(?m)^(  bundleVersion: )[^\r\n]*', "`${1}$version"
[IO.File]::WriteAllText($settings, $text)

$editor = ([regex]::Match((Get-Content "$project\ProjectSettings\ProjectVersion.txt" -Raw), 'm_EditorVersion: (\S+)')).Groups[1].Value
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
$unity = Start-Process "C:\Program Files\Unity\Hub\Editor\$editor\Editor\Unity.exe" -PassThru -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$copy`"", "-logFile", "`"$work\build.log`"", "-buildWindows64Player", "`"$out\CardGame.exe`""
$null = $unity.Handle
$unity.WaitForExit()
if ($unity.ExitCode -ne 0 -or -not (Test-Path "$out\CardGame.exe")) { throw "The build failed. See $work\build.log" }

Write-Output "Checking that it starts ..."
$game = Start-Process "$out\CardGame.exe" -PassThru -ArgumentList "-batchmode", "-nographics", "-logFile", "`"$work\start.log`""
Start-Sleep 12
if ($game.HasExited) { throw "The game closed by itself. See $work\start.log" }
$game.Kill()
$game.WaitForExit()
if (Select-String -Path "$work\start.log" -Pattern "Exception" -Quiet) { throw "The game starts with an error. See $work\start.log" }

# Unity's own notes about the build are not for players.
Get-ChildItem $out -Directory | Where-Object { $_.Name -match 'DontShip|DoNotShip' } | Remove-Item -Recurse -Force
Write-Output "Packing ..."
if (Test-Path $zip) { Remove-Item $zip }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($out, $zip, "Optimal", $true)
Write-Output ("{0:0} MB in {1}" -f ((Get-Item $zip).Length / 1MB), $zip)
if ($BuildOnly) { $global:LASTEXITCODE = 0; return }

Write-Output "Uploading ..."
$how = "$Notes`n`n**How to play:** download CardGame.zip, unzip all of it, and start CardGame.exe. If Windows warns about it, choose More info, then Run anyway. Everybody needs the same version to play together. The version for Android phones is on the [list of all releases](https://github.com/$repo/releases)."
$notesFile = "$work\notes.md"
[IO.File]::WriteAllText($notesFile, $how)
& $gh release create "v$version" $zip --repo $repo --title "Card Game $version for Windows" --notes-file $notesFile --latest
if ($LASTEXITCODE -ne 0) { throw "The upload failed." }
Write-Output "Done: https://github.com/$repo/releases/latest"
