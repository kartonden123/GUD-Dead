# Источники ассетов и лицензии

## Сгенерировано в этом репозитории (основной объём)

| Ассеты | Инструмент | Лицензия |
|---|---|---|
| 8 PBR-текстурных наборов + 5 спрайтов | `tools/gen_textures.py` (numpy + Pillow, value-noise fBm) | MIT (этот репозиторий) — результат ваш |
| 21 WAV-звук (выстрелы, UI, взрыв, музыка) | `tools/gen_sounds.py` (субтрактивный/аддитивный синтез) | MIT |
| 24 low-poly OBJ-модели | `tools/gen_models.py` | MIT |
| Hi-poly FBX + запечённые normal maps | `blender/*.py` (Blender — GPL-инструмент, экспорт — ваш) | MIT |

То есть **ни один бинарный ассет не взят со стороны** — всё воспроизводимо
из кода, включая звук и текстуры.

## Сторонние бесплатные ресурсы (если захотите улучшить)

| Ресурс | Что взять | Лицензия |
|---|---|---|
| [Mixamo](https://www.mixamo.com) | риг + анимации персонажа (idle/run/shoot/reload/jump/death) | Adobe ToS — бесплатно, включая коммерческое |
| [Kenney.nl](https://kenney.nl/assets) | альтернативные low-poly пропсы, UI-звуки | CC0 |
| [Freesound.org](https://freesound.org) | записанные выстрелы/взрывы вместо синтезированных | CC0 / CC-BY (проверяйте каждый) |
| [polyhaven.com](https://polyhaven.com) | HDRi-небо, PBR-текстуры 2K–4K | CC0 |
| [Photon PUN2 Free](https://assetstore.unity.com/packages/tools/network/pun-2-free-119922) | мультиплеер | Free license (100 CCU) |
| [Unity Particle Pack](https://assetstore.unity.com/packages/essentials/asset-packs/particle-pack-147629) | улучшенные взрывы/дым | Unity Asset Store ToS |

## Шрифты
UI использует встроенный шрифт Unity (LegacyRuntime) — лицензия не требуется.

## Права
Все названия оружия и имена в игре вымышленные. Игра не использует торговые
марки Call of Duty / Activision — только жанр «battle royale» (жанры не
охраняются авторским правом).
