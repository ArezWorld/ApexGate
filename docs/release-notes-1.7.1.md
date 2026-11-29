> [!IMPORTANT]
> ## ❗ ПРИЛОЖЕНИЕ СРАЗУ ПОЯВЛЯЕТСЯ В ТРЕЕ WINDOWS
>
> **Окно настроек не открывается автоматически, если включён запуск в трее. Ищите иконку щита возле часов. Клик по иконке → «Настройки».**
>
> ![Схема: иконка VPN / Запрет в трее Windows](https://raw.githubusercontent.com/ArezWorld/vpn-zapret-tray/main/docs/tray-guide.png)

## Что исправлено в 1.7.1

Стратегии с batch-экранированием `^!` — например, **general (FAKE TLS AUTO)** — создавали службу `zapret`, но она сразу останавливалась.

Причина: приложение передавало в `winws.exe` аргумент

```
--dpi-desync-fake-tls=^!
```

вместо

```
--dpi-desync-fake-tls=!
```

Официальный `service.bat` снимает batch-экранирование, а наш парсер — нет. Теперь `^!` корректно превращается в `!`, и запрет включается.

## Установка / обновление

1. Скачайте `VpnZapretTray-1.7.1.zip`.
2. Закройте старую версию (или запустите новую — она закроет старую сама).
3. Запустите `VpnZapretTray.exe`, подтвердите UAC.
4. Настройки сохраняются: `%APPDATA%\VpnZapretTray`.

## Ссылки

- Репозиторий: https://github.com/ArezWorld/vpn-zapret-tray
- Все релизы: https://github.com/ArezWorld/vpn-zapret-tray/releases
