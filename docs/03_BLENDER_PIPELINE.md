# Blender-пайплайн: hi-poly модели, запекание нормалей, анимации

Low-poly блокaуты (24 OBJ) уже сгенерированы `tools/gen_models.py` и лежат в
проекте. Чтобы поднять их до «реалистичного» уровня, используйте скрипты в
`blender/` — они строят hi-poly версии, создают PBR-материалы, разворачивают UV,
запекают normal maps и экспортируют FBX.

## 1. Запуск

```bash
cd GUDDead/blender
blender --background --python run_all.py                      # всё сразу
# или по отдельности:
blender --background --python lib_zz.py --python zz_weapons.py
```

Результат: `UnityProject/Assets/_ZoneZero/Art/Models/HiPoly/*.fbx` + normal-запекания в `Art/Textures/`.
В GUI: Blender → вкладка **Scripting** → Open → `zz_weapons.py` → Run.

## 2. Что генерирует каждый скрипт

| Скрипт | Результат |
|---|---|
| `zz_weapons.py` | rifle / sniper / shotgun / pistol: bevel-детали, дульные тормоза, оптика; пары `<name>_HI` (subdiv) + `<name>_LO` (decimate 35%) + запечённая normal map |
| `zz_environment.py` | стены (solid/door/window с boolean-проёмами), пол/крыша, лестница, башня, ящики, бочки, забор, сосна/дуб с displacement, камни |
| `zz_character.py` | солдат: quad-меш (subdiv-ready), FP-руки, арматура 15 костей + авто-веса |
| `zz_vehicle.py` | джип: шасси, капот, кабина, сиденья, руль, roll cage, бамперы, фары, 4 отдельных колеса с протектором |

## 3. Анимации через Mixamo (бесплатно)

1. Запустите `zz_character.py` → получите `HiPoly/soldier_rigged.fbx`.
2. Зайдите на [mixamo.com](https://www.mixamo.com) (бесплатный Adobe ID) → Upload Character.
3. Выберите анимации: **Idle, Walking, Running, Rifle Idle, Rifle Shoot, Reload, Jump, Crouch Idle, Death**.
4. Download FBX → положите в `Assets/_ZoneZero/Art/Animations/`.
5. В Unity: **Rig → Humanoid** → клипы в Animator Controller. Параметры:
   `Speed` (float), `Crouch` (bool), `Fire` (trigger), `Dead` (bool).

## 4. Импорт в Unity (замена блокaутов)

1. Скопируйте FBX в `Assets/_ZoneZero/Art/Models/HiPoly/`.
2. В `ProjectBootstrap.CreateProp/CreateViewModel` замените путь `Models/<name>.obj`
   на `Models/HiPoly/<name>.fbx` → меню **GUD Dead → Setup / Rebuild Project** пересоберёт префабы.
3. Текстуры подключаются автоматически: mask-карта — R=metallic, G=roughness (конвенция Unity).

## 5. Чек-лист тех-художника

- масштаб: 1 юнит Blender = 1 м, применённые трансформы (Ctrl+A → All);
- пивоты: оружие — у рукояти, +Z к дульному срезу; пропсы — по земле; персонаж — между ступней;
- ло-поли: оружие ≤ 8k, окружение ≤ 2k, персонаж ≤ 25k трисов; колёса — отдельные объекты;
- UV: без пересечений, отступ 2 px, атлас на комплект;
- запекание: `lib_zz.bake_normal(hi, lo)` — Cycles, selected-to-active, max_ray_distance 0.3.
