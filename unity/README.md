# Ранчо в Unity

Черновая версия двора из простых фигур. Здесь проверяем, удобно ли играть днями и часами. Модели из Blender появятся позже.

- Unity 6000.7.1f1, URP. Сцена `Assets/Scenes/Ranch.unity`.
- Правила дня лежат в `Assets/Scripts/Rules`, они не зависят от Unity. Двор, люди и экран в `Assets/Scripts/Game`.
- Числа берутся из `data/design/ranch.json`. После правок там выбрать в меню «Westward → Обновить данные из design». Тест заметит, если копия устарела.
- Двор поворачиваем мышкой, потянув за землю, или кнопками справа внизу. Окошко с выбором висит над самим местом.
- Сцена собирается кодом, `Assets/Editor/Setup.cs`. Меню «Westward → Собрать сцену заново» затирает правки, сделанные в сцене руками.

## Собрать и проверить

```bash
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath unity -executeMethod Westward.Setup.BuildMac -logFile -
```

```bash
/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity -batchmode -projectPath unity -runTests -testPlatform EditMode -logFile -
```

Готовая игра появится в `unity/Build/Ranch.app`. С ключом `-shots папка` она сама проходит несколько дней, сохраняет кадры и закрывается.

## Чего пока нет

Охоты как мини-игры, комнат, уборки, кур, коней и сохранения. Еда с охоты, 4 у хозяина и 2 у бойца, и запас на старте поставлены на глаз. Колодец доступен сразу, без сценки второй главы.
