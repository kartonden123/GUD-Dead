# Сборка APK — пошаговая инструкция

## 1. Лицензия Unity (один раз)

GitHub Actions нужен доступ к Unity. Для Personal-лицензии (бесплатно):

1. Создайте аккаунт на [id.unity.com](https://id.unity.com), выберите план **Personal**.
2. Получите файл лицензии `.ulf`:
   - **Проще:** установите Unity Hub + редактор 2022.3.55f1 локально, войдите — файл будет в
     `C:\ProgramData\Unity\Unity_lic.ulf` (Windows), `/Library/Application Support/Unity/Unity_lic.ulf` (macOS),
     `~/.local/share/unity3d/Unity/Unity_lic.ulf` (Linux).
   - **Без установки:** инструкция game-ci <https://game.ci/docs/github/activation> (шаг Activation) — workflow выдаст `.ulf`.
3. В GitHub: **Settings → Secrets and variables → Actions → New repository secret**:

| Secret | Значение |
|---|---|
| `UNITY_LICENSE` | полное содержимое `Unity_lic.ulf` (XML) |
| `UNITY_EMAIL` | e-mail аккаунта Unity |
| `UNITY_PASSWORD` | пароль аккаунта Unity |

Подпись (опционально, для Google Play):

| Secret | Значение |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | base64 keystore (`base64 -w0 my.keystore`) |
| `ANDROID_KEYSTORE_PASS` | пароль keystore |
| `ANDROID_KEYALIAS_NAME` | alias |
| `ANDROID_KEYALIAS_PASS` | пароль alias |

Без keystore-секретов workflow соберёт **отладочно-подписанный APK** — его
достаточно для установки на телефон и тестирования.

## 2. Сборка в облаке

1. Форк/пуш репозитория в свой GitHub.
2. Вкладка **Actions** → workflow `build-android-apk` → **Run workflow** (или автоматически на push).
3. Через ~15–25 минут в завершённом job появится артефакт **GUDDead-APK**.
4. Скачайте, распакуйте, передайте `GUDDead.apk` на телефон.

Что делает workflow:
- game-ci/unity-builder@v4 в контейнере Unity 2022.3.55f1 (Android module + IL2CPP);
- вызывает `ZoneZero.EditorTools.BuildScript.BuildAndroid`:
  - `ProjectBootstrap.EnsureProject()` — генерирует URP-ассет, материалы,
    WeaponDef'ы, 30+ префабов и сцену (проект полностью самовосстанавливающийся);
  - настраивает Player Settings: `com.zoneden.zonezerobr`, minSdk 26
    (Android 8.0), targetSdk 34, IL2CPP, ARMv7+ARM64, landscape;
  - `BuildPipeline.BuildPlayer` → `UnityProject/Build/GUDDead.apk`;
- загружает APK в артефакты (30 дней хранения).

## 3. Сборка локально

1. Установите [Unity Hub](https://unity.com/download) → редактор **2022.3.55f1** с модулями
   **Android Build Support → Android SDK & NDK Tools + OpenJDK**.
2. `git clone <ваш-форк>` → откройте папку `UnityProject` в Hub.
3. Дождитесь импорта. Меню **GUD Dead → Setup / Rebuild Project** (создаст все ассеты и сцену).
4. **File → Build Settings**: платформа Android, сцена `Main` уже в списке → **Build**.

## 4. Установка и тест на устройстве

```bash
adb install -r GUDDead.apk        # или просто откройте APK на телефоне
adb logcat -s Unity                  # смотреть логи
```

В настройках телефона разрешите «Установка из неизвестных источников».

Чек-лист первого запуска:
- Меню → PLAY → появление на карте, 29 ботов активны.
- Левая половина экрана — джойстик (вверх до упора = спринт), правая — обзор.
- FIRE стреляет, RLD перезаряжает, NADE кидает гранату, USE — сесть/выйти из джипа.
- Зона сужается каждые ~60–80 сек, снаружи — урон (красная вспышка).
- Победа: остаться последним → экран VICTORY → BACK TO LOBBY.

## 5. Частые проблемы

| Симптом | Причина / решение |
|---|---|
| `License / not activated` в Actions | секрет `UNITY_LICENSE` не задан или устарел — перегенерируйте `.ulf` |
| `Compilation failed` в логе билда | лог Unity покажет файл:строку сломанного скрипта |
| APK не ставится | Android < 8.0, либо не включена установка из источников |
| Чёрный экран | телефон без GLES3 — поставьте качество LOW в меню |
| `No scenes in build settings` | убедитесь, что `Editor/ProjectBootstrap.cs` в проекте (билд-метод сам создаёт сцену) |
