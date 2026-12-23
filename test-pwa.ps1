#Requires -Version 7.0
param([uri]$BaseUrl = 'https://doomsdaytraining.bensoft.dev/')

$ErrorActionPreference = 'Stop'
function Get-AppResponse([string]$RelativeUrl) {
    $url = [uri]::new($BaseUrl, $RelativeUrl)
    if ($url.Authority -ne $BaseUrl.Authority -or $url.Scheme -ne $BaseUrl.Scheme) {
        throw "Annan server i manifestet $RelativeUrl"
    }
    Invoke-WebRequest -Uri $url -MaximumRedirection 0 -TimeoutSec 30
}

$script = [Text.Encoding]::UTF8.GetString((Get-AppResponse 'service-worker-assets.js').RawContentStream.ToArray())
$manifest = ($script -replace '^self\.assetsManifest\s*=\s*', '').Trim().TrimEnd(';') | ConvertFrom-Json
$assets = @($manifest.assets | Where-Object {
    $_.url -match '\.(dll|pdb|wasm|html|js|json|css|woff2?|svg|webmanifest|png|jpe?g|gif|ico|blat|dat)$' -and
    $_.url -ne 'service-worker.js'
})
if ('index.html' -notin $assets.url) { throw 'Manifestet saknar startsidan.' }

foreach ($asset in $assets) {
    $response = Get-AppResponse $asset.url
    $digest = [Security.Cryptography.SHA256]::HashData($response.RawContentStream.ToArray())
    if ('sha256-' + [Convert]::ToBase64String($digest) -cne $asset.hash) {
        throw "Fel filversion för $($asset.url)"
    }
}
Write-Output "PWA $($manifest.version) godkänd med $($assets.Count) kontrollerade filer."

$query = '?queryId=check-' + [guid]::NewGuid().ToString('N')
try {
    $date = [DateOnly]::ParseExact((Get-AppResponse "date$query").Content, 'yyyy-MM-dd', [cultureinfo]::InvariantCulture)
    $result = (Get-AppResponse "result$query").Content
    if ($result -ne $date.ToString('dddd', [cultureinfo]'sv-SE')) {
        throw "Fel veckodag för $date"
    }
}
finally {
    $null = Get-AppResponse "session/clear$query"
}
Write-Output "iOS-genvägarna godkända för $date ($result)."
