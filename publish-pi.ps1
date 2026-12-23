#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$build = Join-Path $root ("publish/pi-" + [Guid]::NewGuid().ToString('N'))
$api = Join-Path $build 'app'
$client = Join-Path $build 'client'
dotnet publish "$root/src/DoomsdayTraining.Api" -c Release -r linux-arm64 --self-contained true -o $api
if ($LASTEXITCODE) { throw 'API-bygget misslyckades.' }
dotnet publish "$root/src/DoomsdayTraining.Web" -c Release -o $client
if ($LASTEXITCODE) { throw 'Webbbygget misslyckades.' }
if (!(Test-Path -LiteralPath "$client/wwwroot/index.html") -or !(Test-Path -LiteralPath "$api/DoomsdayTraining.Api")) {
    throw 'Paketet saknar startsida eller körbar fil.'
}
[IO.Directory]::Move("$client/wwwroot", "$api/wwwroot")
Write-Output "Färdigt paket i $api"
