$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$version = "1.7.1"

& (Join-Path $root "build.ps1")

$dist = Join-Path $root "dist"
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
New-Item -ItemType Directory $dist | Out-Null

Copy-Item (Join-Path $root "VpnZapretTray.exe") $dist
Copy-Item (Join-Path $root "README.md") $dist
Copy-Item (Join-Path $root "LICENSE") $dist

$zip = Join-Path $root ("VpnZapretTray-" + $version + ".zip")
if (Test-Path $zip) { Remove-Item $zip -Force }

Compress-Archive -Path (Join-Path $dist "*") -DestinationPath $zip

Write-Host "Release: $zip"
