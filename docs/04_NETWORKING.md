# Сетевая часть: мультиплеер до 50 игроков (Photon PUN2)

Изначально игра полностью играбельна офлайн: матч против 29 ИИ-ботов. Сетевой
слой сделан как опциональный мост, чтобы сборка в CI не зависела от сторонних
ассетов (Photon ставится только через Asset Store).

## Включение Photon PUN2 (5 шагов)

1. **Импорт PUN 2 — FREE** из Unity Asset Store (бесплатный, Exit Games).
2. Аккаунт на [photonengine.com](https://www.photonengine.com) → Create App (PUN) → скопируйте App Id.
3. Вставьте App Id в `Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings.asset`
   (инспектор: PUN → Setup).
4. **Player Settings → Scripting Define Symbols**: добавьте `PHOTON_PUN2`.
5. Раскомментируйте `Scripts/Network/PhotonBridge.cs` (в файле всё готово, обёрнуто
   в комментарии с инструкцией) и в `MatchController.StartMatch()` замените блок
   спавна ботов на:

```csharp
PhotonConnector.ConnectAndJoin(GameConfig.MaxNetworkPlayers);
```

## Что синхронизируется

| Данные | Механизм |
|---|---|
| Позиции/повороты игроков | `PhotonTransformView` + `PhotonView` на аватаре |
| Выстрелы (визуал) | `RpcFireFx(origin, dir, tracer)` — всем в комнате |
| Урон | `RpcApplyDamage(viewId, amount, dir, attackerId, headshot)` — через `PhotonView` цели |
| Фазы зоны | Master Client пишет `Hashtable` в room properties, остальные читают |
| Лут | детерминированный seed в room properties → все клиенты спавнят одинаковый лут |
| Матч-цикл | host-авторитарный: живые/победу считает мастер |

## План расширения (если понадобится >50 игроков)

- Серверная валидация попаданий через Photon server plugin или Unity Game Server Hosting;
- Interest management (Photon View Grouping) — синхронизировать только игроков в радиусе 100 м;
- Ло-детализация сетевых апдейтов: 10 Гц позиция + интерполяция вместо 30 Гц.

> Примечание: relay-серверы PUN бесплатны до 20 CCU. Для 50 игроков в одном
> матче подойдёт план «Free 100 CCU» или self-hosted Photon Server.
