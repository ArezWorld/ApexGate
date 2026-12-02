# ApexGate — план интеграции v2rayN

Статус: в работе, ветка `feature/v2rayn-mode`.

- [x] **Блок 1. Модель и настройки**
  - `Mode.V2rayN`, `ModeInfo`, цвет `AccentV2ray`, иконка `IconKind.V2rayN`.
  - `Settings`: `V2rayNPath`, `V2rayNExpectedIp`, `LastMode`; загрузка/сохранение.
  - `Detect.V2rayNExe()`, `UpdateChecker.GetV2rayNInstalled()`.
  - Проверка: `build.ps1` — успешно.
- [x] **Блок 2. V2rayNManager**
  - Start/Stop/IsRunning/IsTunUp/WaitReady, TUN `xray_tun`, SOCKS 10808,
    single-instance, graceful close, ожидание очистки TUN, проверка IP.
  - Проверка на живой системе: процесс найден, `xray_tun` Up, `10808` слушает,
    `GetExitIp()` = `93.115.27.127`, версия `7.25.6`.
- [x] **Блок 3. TrayApp**
  - Взаимное исключение zapret/Happ/v2rayN, определение режима, автозапуск `LastMode`.
  - v2rayN определяется первым (TUN + SOCKS), затем Happ, затем zapret.
  - `LastMode` сохраняется при успешном переключении/обнаружении; `--autostart` поднимает v2rayN.
- [x] **Блок 4. Главная панель**
  - 4 кнопки режимов, футер, новый спокойный фон.
  - Сетка: Запрет / Happ / v2rayN / Выкл; кнопки окна сдвинуты, шрифты подогнаны под 4 карточки.
  - Новый фон: медленные aurora-ленты + мягкие свечения, без бегущей точки.
  - Проверка: `build.ps1` успешно; офскрин-скриншот панели и клик-тест (Happ/V2rayN/Off) прошли.
- [ ] **Блок 5. Трей и «Компоненты»**
  - Пункт v2rayN в меню, путь/версия/статус v2rayN.
- [ ] **Блок 6. Уборка и тесты**
  - Удалить мёртвый код, финальная сборка, selftest, офскрин-тест UI.
