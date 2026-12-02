# Разработка

Этот файл — для сборки, проверки и публикации. Пользователю достаточно [README](README.md).

## Сборка

Нужен Windows и .NET Framework 4.8 (Visual Studio не требуется).

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Готовый файл: `ApexGate.exe`.

## Релизный архив

```powershell
powershell -ExecutionPolicy Bypass -File .\release.ps1
```

Появится `ApexGate-<версия>.zip` в корне: `exe`, `README.md`, `LICENSE`.
`DEVELOPMENT.md`, `docs`, `tools` в архив не входят.

## Проверка

`tools\selftest.exe` — консольная проверка путей, стратегий и версий.
Результат пишется в `%APPDATA%\ApexGate\selftest.txt`.

## Структура

```
src\
  Program.cs          — точка входа, единственный экземпляр
  AssemblyInfo.cs     — версия
  App\
    TrayApp.cs        — трей и логика переключения
    Settings.cs       — settings.ini
    Log.cs            — лог
  Core\
    ZapretManager.cs  — служба zapret и разбор стратегий
    HappManager.cs    — управление Happ через deep links
    V2rayNManager.cs  — запуск/остановка v2rayN, TUN xray_tun, SOCKS 10808, IP
    PingMonitor.cs    — пинг текущего сервера Happ
    UpdateChecker.cs  — проверка версий
    ServiceApi.cs     — WinAPI для служб
    ProcessLauncher.cs— запуск Happ без прав администратора
    Autostart.cs      — задача Планировщика
    Detect.cs         — автопоиск путей
    Native.cs         — WinAPI
  UI\
    Theme.cs          — палитра, шрифты, примитивы
    Brand.cs          — логотип и app.ico
    Icons.cs          — векторные иконки
    MainForm.cs       — горизонтальная панель и выезжающие разделы
    StripView.cs      — вся панель: название, режимы, меню, анимация
    NavDock.cs        — ряд иконок разделов под панелью
    Sheet.cs          — карточка раздела
    SheetContent.cs   — база блоков меню
    IconTab.cs        — круглая иконка-кнопка
    FlatButton.cs     — скруглённая кнопка
    Toggle.cs         — переключатель
    TextScroll.cs     — тонкий скроллбар
    MenuTheme.cs      — оформление контекстных меню
    IconFactory.cs    — иконки трея
    TrayPanel.cs      — меню в трее
    Sheets\
      SettingsSheet.cs
      ComponentsSheet.cs
      LogsSheet.cs
      HelpSheet.cs
tools\
  selftest.cs         — консольная проверка
  dev\                — вспомогательные UI-тесты (не входят в релиз)
app.manifest          — requireAdministrator, DPI aware
build.ps1             — сборка (генерирует app.ico из Brand)
release.ps1           — релизный zip
.github\workflows\build.yml — сборка в GitHub Actions
```

## Версия

При выпуске новой версии обновите:

- `src/AssemblyInfo.cs`;
- `src/UI/Sheets/HelpSheet.cs` (подпись в справке);
- `release.ps1` (`$version`);
- `README.md` (имя архива);
- `CHANGELOG.md`.

## GitHub Actions

Workflow `.github/workflows/build.yml` собирает проект на `windows-latest`:

- на push и pull request — загружает zip в артефакты;
- на тег `v*` — создаёт GitHub Release и прикрепляет zip.

## Публикация

```powershell
git tag v1.8.0
git push origin v1.8.0
```

Тег должен совпадать с версией в `release.ps1`.
