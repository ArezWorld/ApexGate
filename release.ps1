$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$version = "1.9.4"

& (Join-Path $root "build.ps1")

$dist = Join-Path $root "dist"
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
New-Item -ItemType Directory $dist | Out-Null

Copy-Item (Join-Path $root "ApexGate.exe") $dist
Copy-Item (Join-Path $root "README.md") $dist
Copy-Item (Join-Path $root "LICENSE") $dist

$zip = Join-Path $root ("ApexGate-" + $version + ".zip")
if (Test-Path $zip) { Remove-Item $zip -Force }

Compress-Archive -Path (Join-Path $dist "*") -DestinationPath $zip

# Release notes for GitHub Releases (extract the matching CHANGELOG section)
$notesPath = Join-Path $root "RELEASE_NOTES.md"
try {
    $changelog = Get-Content (Join-Path $root "CHANGELOG.md") -Raw -Encoding UTF8
    $pattern = "(?ms)^##\s+" + [regex]::Escape($version) + "\s*\r?\n(.*?)(?=^##\s+|\Z)"
    $match = [regex]::Match($changelog, $pattern)
    $body = if ($match.Success) { $match.Groups[1].Value.Trim() } else { "- См. CHANGELOG.md." }

    $header = @"
> [!IMPORTANT]
> ## ❗ ПРИЛОЖЕНИЕ МОЖЕТ СТАРТОВАТЬ В ТРЕЕ
>
> Если включён запуск в трее, окно не откроется автоматически. Ищите значок-крыло **ApexGate** в трее Windows; если его не видно — нажмите ^ возле часов. Клик по значку → «Открыть приложение».

## ApexGate $version

"@

    $footer = @"

### Ссылки

- Репозиторий: https://github.com/ArezWorld/ApexGate
- Все релизы: https://github.com/ArezWorld/ApexGate/releases
"@

    [IO.File]::WriteAllText($notesPath, $header + $body + $footer,
        (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "Release notes: $notesPath"
}
catch {
    Write-Warning "Не удалось сформировать RELEASE_NOTES.md: $($_.Exception.Message)"
    $fallback = "## ApexGate $version`r`n`r`n- См. CHANGELOG.md.`r`n`r`n" +
        "- Репозиторий: https://github.com/ArezWorld/ApexGate`r`n"
    [IO.File]::WriteAllText($notesPath, $fallback,
        (New-Object System.Text.UTF8Encoding($false)))
}

Write-Host "Release: $zip"
