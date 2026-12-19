# ApexGate — HANDOFF

Дата: 2026-12-19
Репозиторий: `C:\Users\danil\Documents\Default Project\VpnZapretTray`
GitHub: https://github.com/ArezWorld/ApexGate
Ветка: `main`, версия **1.9.8.0**, релиз **v1.9.8** (последний коммит — см. `git log`).

## О проекте

ApexGate — Windows-трей-приложение (WinForms, C#, .NET Framework, GDI+) для управления четырьмя взаимоисключающими режимами:

- **Запрет** — `zapret-discord-youtube` через службу Windows `zapret` (`winws.exe` или `winws2.exe`);
- **Happ** — VPN-клиент Happ через `happ://` deep links и службу `HappService`;
- **v2rayN** — `v2rayN.exe` + TUN `xray_tun` + SOCKS `127.0.0.1:10808`;
- **Выкл**.

## Что уже сделано (1.9.2 → 1.9.8)

- Редизайн UI 800×128: аврора/glass, карточки режимов 120×72 с плитками иконок, активный акцент только у выбранного режима, прямоугольный док 38×38.
- «Компоненты» — 3 карточки сервисов + кнопки «service.bat», «Открыть Happ», «Открыть v2rayN».
- «Настройки» — группы «Запрет», «Happ», «Интерфейс», «Управление» + отдельная карточка «Опасные действия».
- Трей: активный режим с акцентом и зелёной точкой, Happ — пинг, v2rayN — IP; ошибка красная (заголовок, иконка, рамка, индикатор).
- v2rayN: **проверка «ожидаемого IP» удалена**; подключается с любым профилем/IP, IP только отображается.
- Happ: `HappService` проверяется/запускается, при необходимости переводится из Disabled в ручной запуск; используются `happ://connect` / `happ://disconnect`, повторная попытка и перезапуск при зависании.
- Логи: убрана чёрная полоса, фон выровнен, принудительная перерисовка.
- Убраны тёмные полосы под текстом и треугольники на скруглениях карточек; высота подписей масштабируется с размером шрифта.
- zapret 2.0.0: поддержан `winws2.exe`, `%LUA%`-пути, многострочные `.bat`-команды, удаление обоих процессов winws/winws2.
- Синхронизация стратегии: если стратегию переключили в оригинальном `service.bat`, ApexGate читает ключ реестра `zapret-discord-youtube` службы `zapret` и обновляет выбранную стратегию.
- **Автоподбор стратегии zapret**: Настройки → «Запрет» → «Подбор». Перебирает стратегии, измеряет скорость загрузки через `https://speed.cloudflare.com/__down?bytes=1500000`, выбирает лучшую, сохраняет её, при ошибке/отмене возвращает прежнюю стратегию и режим. Во время проверки кнопка становится «Стоп»; отмена прерывает текущий запрос и восстанавливает состояние.
- Повторный запуск через ярлык при уже работающем ApexGate теперь открывает **главное окно**, а не панель трея.
- Док разделов при открытой карточке принудительно показывается (`DockMenu.ShowNow`) и не пропадает.
- Описания GitHub-релизов генерируются из `CHANGELOG.md` через `release.ps1` + `RELEASE_NOTES.md` + `body_path` в workflow.
- Happ: в главном окне внизу показывается название активного сервера (`HappManager.ActiveVpnName()` из `lastServerName`/`lastServerHost`), а также в подсказке трея, заголовке меню трея и уведомлении о подключении.
- Меню трея: справа у строк «Запрет», «Happ», «v2rayN» добавлены кнопки открытия соответствующего приложения (`TrayPanel.OpenAppRect`/`OpenExternalApp`: `service.bat`, `Happ.OpenOnly()`, `V2rayN.OpenOnly()`) без переключения режима. Всплывающий ToolTip с названием сервера в меню трея убран.

## Ключевые файлы

- `src/Core/ZapretManager.cs` — служба zapret, `BuildArgs`, `winws2`, `SyncStrategyFromService`.
- `src/Core/ZapretAutoSelector.cs` — перебор стратегий, замер скорости, отмена, откат.
- `src/Core/HappManager.cs` — deep links, `HappService`, строгая проверка туннеля.
- `src/Core/V2rayNManager.cs` — TUN/SOCKS, `OpenOnly`, IP только для отображения.
- `src/App/TrayApp.cs` — режимы, трей, `BeginExclusiveAction`/`EndExclusiveAction`, `ShowEventLoop` → `ShowWindow`.
- `src/UI/MainForm.cs` — окно 800px, лист, док, `ShowDockWindow`, `ShowSheet`, анимация карточки.
- `src/UI/DockMenu.cs` — layered-док; `ShowDock` (анимация), `ShowNow` (без анимации, поверх окон).
- `src/UI/ModeButton.cs`, `StatusRow.cs`, `AuroraBackground.cs`, `ComponentCard.cs` — компоненты UI.
- `src/UI/Sheets/SettingsSheet.cs` — настройки и кнопка «Подбор»/«Стоп».
- `release.ps1`, `build.ps1`, `.github/workflows/build.yml` — сборка, zip, релиз и release notes.
- `Restart-ApexGate.cmd` / `.ps1` — перезапуск с UAC: убивает старый процесс и запускает новый exe.

## Важные правила и ловушки

- Работать по todo-блокам, после каждого блока — сборка/проверка.
- Не публиковать релиз без проверки. Новый релиз: поднять версию в `AssemblyInfo.cs`, `release.ps1`, `UpdateChecker` (User-Agent), обновить `README.md`, добавить раздел в `CHANGELOG.md`, затем коммит, push `main`, тег `vX.Y.Z`, push тега. Workflow сам соберёт zip и подставит `RELEASE_NOTES.md`.
- `release.ps1` должен оставаться в UTF-8 **с BOM** (в нём русские строки для Windows PowerShell 5.1).
- `ApexGate.exe` блокируется запущенным elevated-процессом. Если приложение запущено, `build.ps1`/`release.ps1` не перезапишут exe. Варианты: закрыть через трей → «Выход», запустить `Restart-ApexGate.cmd`, либо временно переименовать `ApexGate.exe` в `ApexGate.old*.exe` и положить новый файл (как делалось при обновлениях).
- **Всегда применять изменения локально:** после правок недостаточно компиляции в temp — нужно собрать локальный `ApexGate.exe` (`build.ps1`) и перезапустить приложение (`Restart-ApexGate.cmd`, пользователь подтверждает UAC). Если exe занят: переименовать `ApexGate.exe` в `ApexGate.old*.exe` → `build.ps1` → `Restart-ApexGate.cmd`; после перезапуска удалить старый `ApexGate.old*.exe`.
- Запуск через второй экземпляр: `Program.KillOutdatedInstances()` убивает старые версии, `ShowEventLoop` теперь вызывает `ShowWindow()`, не `ShowPanel()`.
- v2rayN: **не возвращать** проверку ожидаемого IP и не менять профиль; допустима только правка `EnableTun` в `guiNConfig.json` с бэкапом.
- zapret 2.0.0: `bin\winws2.exe`, `service.bat` тот же, ключ реестра тот же; `BuildArgs` должен обрабатывать пустые строки внутри `^`-продолжений и `%LUA%`.
- Happ: `HappService` может быть Disabled; `HappManager.EnsureService()` запускает и переводит в demand. `IsTunnelUp()` — только SOCKS 10808, принадлежащий Happ/happd, или живой `happ-tun` адаптер (не просто процесс ядра).
- Док: при открытой карточке `ShowSheet` вызывает `ShowDockWindow(true)`; `_anim.Tick` и `HoverWatchTick` восстанавливают док, если он пропал. Не убирать эту страховку.
- Автоподбор: в режимах Happ/v2rayN не запускается; `TrayApp.BeginExclusiveAction()` блокирует переключение режимов; `SettingsSheet` не перезагружает стратегию во время `_autoRunning`; отмена — `CancellationTokenSource` + `request.Abort()`.
- `GEMINI_BRIEF.md` частично устарел (старые размеры/круглый док); источник истины — этот файл и текущий код/CHANGELOG.

## Текущие локальные пути и настройки

- zapret 1.10.4: `C:\Users\danil\Desktop\zapret-discord-youtube-1.10.4` (`winws.exe`)
- zapret 2.0.0: `C:\Users\danil\Desktop\zapret-discord-youtube-2.0.0` (`winws2.exe`)
- Happ: `C:\Program Files\FlyFrogLLC\Happ\Happ.exe`
- v2rayN: `C:\v2rayN-windows-64\v2rayN.exe`
- Настройки: `%APPDATA%\ApexGate\settings.ini`
- Логи: `%APPDATA%\ApexGate\app.log`

## Проверка

- Компиляция в temp:
  `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /platform:anycpu /out:<temp>\ApexGate-test.exe /win32manifest:app.manifest /win32icon:app.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll <все src\**\*.cs>`
- `selftest`: `tools/selftest.cs` + все `src\*.cs` кроме `Program.cs`; проверяет zapret, Happy, v2rayN, автозапуск.
- UI-проверки: офскрин-харнессы в `%TEMP%\opencode\apexuitest` (FinalCapture, DockMainFormTest, ZapretVersionTest и др.) — при необходимости пересобрать.
- Для локального exe: `powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1` (если приложение закрыто).

## Следующие шаги

Задача «название активного VPN Happ в интерфейсе» и быстрые кнопки открытия приложений из меню трея выполнены и выпущены в 1.9.8. Новые задачи в этом чате ещё не сформулированы — уточнить у пользователя.

## Как продолжить в новом чате

1. Открыть новый чат в том же проекте/папке.
2. Первым сообщением отправить:

```text
Прочитай HANDOFF.md в C:\Users\danil\Documents\Default Project\VpnZapretTray и проверь git status/log.
Продолжаем работу над ApexGate. Учитывай HANDOFF.md как основной контекст; GEMINI_BRIEF.md может быть устаревшим.
Не публикуй релиз без проверки. Работай по todo-блокам.
Моя следующая задача: <описание>
```

3. При необходимости приложить свежий скриншот ошибки и точный текст сообщения.
