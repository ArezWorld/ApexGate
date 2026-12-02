$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "Не найден csc.exe: $csc" }

$icon = Join-Path $root "app.ico"
$iconGen = Join-Path $root "tools\icongen.exe"

Write-Host "Генерация иконки..."
$iconArgs = @(
    "/nologo",
    "/target:exe",
    "/platform:anycpu",
    "/optimize+",
    ("/out:" + $iconGen),
    "/r:System.dll",
    "/r:System.Drawing.dll",
    (Join-Path $root "tools\dev\iconmain.cs"),
    (Join-Path $root "src\UI\Theme.cs"),
    (Join-Path $root "src\UI\Brand.cs")
)
& $csc $iconArgs
if ($LASTEXITCODE -ne 0) { throw "Ошибка сборки генератора иконки: $LASTEXITCODE" }
& $iconGen $icon
if ($LASTEXITCODE -ne 0) { throw "Ошибка генерации иконки: $LASTEXITCODE" }

$sources = Get-ChildItem (Join-Path $root "src") -Recurse -Filter *.cs | ForEach-Object { $_.FullName }

$refs = @(
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll"
)

$mainArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/optimize+",
    ("/out:" + (Join-Path $root "VpnZapretTray.exe")),
    ("/win32manifest:" + (Join-Path $root "app.manifest")),
    ("/win32icon:" + $icon)
) + $refs + $sources

Write-Host "Сборка VpnZapretTray.exe..."
& $csc $mainArgs
if ($LASTEXITCODE -ne 0) { throw "Ошибка компиляции: $LASTEXITCODE" }

Write-Host "OK: $(Join-Path $root 'VpnZapretTray.exe')"

# Необязательная консольная проверка (без прав администратора)
$selftest = Join-Path $root "tools\selftest.cs"
if (Test-Path $selftest) {
    $testSources = $sources | Where-Object { -not $_.EndsWith("Program.cs") }
    $testArgs = @(
        "/nologo",
        "/target:exe",
        "/platform:anycpu",
        "/optimize+",
        ("/out:" + (Join-Path $root "tools\selftest.exe"))
    ) + $refs + @($selftest) + $testSources

    Write-Host "Сборка selftest.exe..."
    & $csc $testArgs
    if ($LASTEXITCODE -ne 0) { throw "Ошибка компиляции selftest: $LASTEXITCODE" }
    Write-Host "OK: $(Join-Path $root 'tools\selftest.exe')"
}
