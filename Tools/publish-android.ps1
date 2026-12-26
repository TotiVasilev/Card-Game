# Builds the game for Android phones and puts it on GitHub as a release of its own, beside the one for Windows:
#   https://github.com/TotiVasilev/Card-Game/releases
#
#   .\Tools\publish-android.ps1 -Notes "What is new"     builds and publishes the phone version
#   .\Tools\publish-android.ps1 -BuildOnly               only builds it
#
# Publish the Windows version first (Tools\publish.ps1). The phone version gets the same number, so that friends can see
# which ones belong together. It builds a copy of the project, so Unity can stay open. Only saved changes are included.
param([string]$Notes = "New version of the game.", [switch]$BuildOnly)
$ErrorActionPreference = "Stop"

$repo = "TotiVasilev/Card-Game"
$project = Split-Path $PSScriptRoot
$work = "$env:LOCALAPPDATA\CardGameBuild"
$copy = "$work\Android"
$apk = "$work\CardGame.apk"
$log = "$work\android.log"
$gh = "$work\gh\bin\gh.exe"
[Net.ServicePointManager]::SecurityProtocol = "Tls12"

if (-not $BuildOnly) {
    & $gh auth status --hostname github.com | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Not signed in to GitHub. Run: & `"$gh`" auth login --hostname github.com --git-protocol https --web" }
}

$tags = @((Invoke-RestMethod "https://api.github.com/repos/$repo/releases?per_page=100") | ForEach-Object { $_.tag_name })
$newest = $tags | Where-Object { $_ -match '^v\d+\.\d+\.\d+$' } | ForEach-Object { [version]$_.Substring(1) } | Sort-Object | Select-Object -Last 1
if (-not $newest) { throw "Publish the Windows version first." }
$version = "$newest"
if (-not $BuildOnly -and $tags -contains "mobile-v$version") { throw "Version $version for phones is already there. Publish the next Windows version first." }

# Phones only accept an update that is signed with the same key as the version before. The key is made once and stays on
# this computer. It must never get into the project, which everybody can see. Keep a copy of both files somewhere safe.
$editor = ([regex]::Match((Get-Content "$project\ProjectSettings\ProjectVersion.txt" -Raw), 'm_EditorVersion: (\S+)')).Groups[1].Value
$unityFolder = "C:\Program Files\Unity\Hub\Editor\$editor\Editor"
$key = "$env:USERPROFILE\.android\card-game.keystore"
$password = "$env:USERPROFILE\.android\card-game password.txt"
if (-not (Test-Path $key)) {
    if ($tags -like "mobile-v*") { throw "The key $key is missing. Put the copy of it back. With a new key nobody could update the game." }
    New-Item -ItemType Directory -Force (Split-Path $key) | Out-Null
    $secret = [Guid]::NewGuid().ToString("N")
    [IO.File]::WriteAllText($password, $secret)
    $made = Start-Process "$unityFolder\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -PassThru -Wait -WindowStyle Hidden -ArgumentList "-genkeypair", "-keystore", "`"$key`"", "-alias", "cardgame", "-keyalg", "RSA", "-keysize", "2048", "-validity", "20000", "-dname", "`"CN=Card Game`"", "-storepass", $secret, "-keypass", $secret
    if ($made.ExitCode -ne 0 -or -not (Test-Path $key)) { throw "Making the key failed." }
}

Write-Output "Building version $version for Android ..."
foreach ($folder in "Assets", "Packages", "ProjectSettings") {
    robocopy "$project\$folder" "$copy\$folder" /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copying $folder failed." }
}
# These parts of Unity are only for the editor or not used by the game. Without them the app is smaller.
$manifest = "$copy\Packages\manifest.json"
$text = [IO.File]::ReadAllText($manifest) -replace '(?m)^\s*"com\.unity\.(ai\.assistant|ai\.inference|ai\.navigation|collab-proxy|timeline|visualscripting)": "[^"]*",\r?\n', ''
[IO.File]::WriteAllText($manifest, $text)
New-Item -ItemType Directory -Force "$copy\Assets\Editor" | Out-Null
Copy-Item "$PSScriptRoot\Android\*" "$copy\Assets\Editor" -Force

if (Test-Path $apk) { Remove-Item $apk }
$env:CARDGAME_VERSION = $version
$env:CARDGAME_OUT = $apk
$env:CARDGAME_KEYSTORE = $key
$env:CARDGAME_KEYPASS = [IO.File]::ReadAllText($password)
try {
    $unity = Start-Process "$unityFolder\Unity.exe" -PassThru -ArgumentList "-batchmode", "-projectPath", "`"$copy`"", "-buildTarget", "Android", "-executeMethod", "AndroidBuild.Run", "-logFile", "`"$log`""
    $null = $unity.Handle
    $unity.WaitForExit()
} finally { $env:CARDGAME_KEYPASS = $null }
if ($unity.ExitCode -ne 0 -or -not (Test-Path $apk)) { throw "The build failed. See $log" }
Write-Output ("{0:0} MB in {1}" -f ((Get-Item $apk).Length / 1MB), $apk)
if ($BuildOnly) { $global:LASTEXITCODE = 0; return }

Write-Output "Uploading ..."
$how = "$Notes`n`n**How to install:** open this page on your phone and tap CardGame.apk below. When it is downloaded, open it. If the phone asks, allow your browser to install apps, then tap Install. To update, do the same again: your cards and decks stay.`n`nThis is the version for Android phones and tablets (Android 8 or newer). The version for Windows is [here](https://github.com/$repo/releases/tag/v$version). Phones and computers can play against each other when both have version $version."
$notesFile = "$work\notes android.md"
[IO.File]::WriteAllText($notesFile, $how)
& $gh release create "mobile-v$version" $apk --repo $repo --title "Card Game $version for Android" --notes-file $notesFile --latest=false
if ($LASTEXITCODE -ne 0) { throw "The upload failed." }
Write-Output "Done: https://github.com/$repo/releases/tag/mobile-v$version"
