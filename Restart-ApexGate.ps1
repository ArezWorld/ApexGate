$ErrorActionPreference = "SilentlyContinue"

$exe = Join-Path $PSScriptRoot "ApexGate.exe"

Get-Process ApexGate | Stop-Process -Force
Start-Sleep -Milliseconds 800

if (Test-Path $exe) {
    Start-Process -FilePath $exe
}
