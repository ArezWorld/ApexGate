# Разработка

Этот файл — для сборки, проверки и публикации. Пользователю достаточно [README](README.md).

## Сборка

Нужен Windows и .NET Framework 4.8 (Visual Studio не требуется).

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Готовый файл: `VpnZapretTray.exe`.

## Релизный архив

```powershell
powershell -ExecutionPolicy Bypass -File .\release.ps1
```

Появится `VpnZapretTray-<версия>.zip` в корне: `exe`, `README.md`, `LICENSE`.
`DEVELOPMENT.md`, `docs`, `tools` в архив не входят.

## Проверка

`tools\selftest.exe` — консольная проверка путей, стратегий и версий.
Результат пишется в `%APPDATA%\VpnZapretTray\selftest.txt`.

## Структура

```
src\
  Program.cs        — точка входа, единственный экземпляр
  TrayApp.cs        — трей и логика переключения
  TrayPanel.cs      — меню в трее
  SettingsForm.cs   — главное окно
  PathsForm.cs      — настройки путей, проверка обновлений
  HelpForm.cs       — справка
  ModeSwitch.cs     — переключатель режимов
  DarkCheckBox.cs   — чекбокс под тёмную тему
  GearButton.cs     — шестерёнка
  HelpButton.cs     — кнопка «?»
  LogoButton.cs     — кнопки-логотипы Z/H
  ZapretManager.cs  — служба zapret и разбор стратегий
  HappManager.cs    — управление Happ через deep links
  UpdateChecker.cs  — проверка версий
  ServiceApi.cs     — WinAPI для служб
  ProcessLauncher.cs— запуск Happ без прав администратора
  Autostart.cs      — задача Планировщика
  Detect.cs         — автопоиск путей
  Settings.cs       — settings.ini
  IconFactory.cs    — иконки трея
  Theme.cs          — оформление
  Log.cs            — лог
docs\
  tray-guide.png    — схема для README
  release-notes-1.7.1.md
tools\
  make-icon.ps1     — генерация app.ico
  make-tray-image.ps1 — схема трея
  selftest.cs       — консольная проверка
  dev\              — вспомогательные UI-тесты (не входят в релиз)
app.manifest        — requireAdministrator, DPI aware
build.ps1           — сборка
release.ps1         — релизный zip
.github\workflows\build.yml — сборка в GitHub Actions
```

## Версия

При выпуске новой версии обновите:

- `src/AssemblyInfo.cs`;
- `src/SettingsForm.cs` (подпись версии внизу);
- `src/HelpForm.cs` (подпись в справке);
- `release.ps1` (`$version`);
- `README.md` (имя архива);
- `CHANGELOG.md`.

## GitHub Actions

Workflow `.github/workflows/build.yml` собирает проект на `windows-latest`:

- на push и pull request — загружает zip в артефакты;
- на тег `v*` — создаёт GitHub Release и прикрепляет zip.

## Публикация

```powershell
git tag v1.7.1
git push origin v1.7.1
```

Тег должен совпадать с версией в `release.ps1`.
