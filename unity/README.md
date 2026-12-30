# Ранчо в Unity

Первая версия двора. Здесь проверяем, удобно ли играть днями и часами, и ищем вид игры. Модели и текстуры рисует код, образец — `source/reference/Westward.png`.

- Unity 6000.7.1f1, URP. Сцена `Assets/Scenes/Ranch.unity`.
- Правила дня лежат в `Assets/Scripts/Rules`, они не зависят от Unity. Двор, люди и экран в `Assets/Scripts/Game`.
- Числа берутся из `data/design/ranch.json`. После правок там выбрать в меню «Westward → Обновить данные из design». Тест заметит, если копия устарела.
- Двор поворачиваем мышкой, потянув за землю, или кнопками справа внизу. Окошко с выбором висит над самим местом.
- Выбрать человека: нажать на него или на карточку. Потом нажать на дерево или кусок забора, он срубит или починит. Дела можно ставить в очередь.
- Вид: `Assets/Shaders/Painted.shader` красит всё, `Assets/Editor/Textures.cs` рисует текстуры, `Sculpt.cs` лепит фигуры, `House.cs`, `Land.cs` и `Plants.cs` собирают дом, землю и растения.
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

Охоты как мини-игры, комнат, уборки, кур, коней и сохранения. Запас на старте поставлен на глаз. Находки для дома сами появляются у крыльца, потому что комнат ещё нет. Починка забора берёт только дерево, часы не тратит. Шрифт системный, PT Serif, в проект не скопирован. Колодец доступен сразу, без сценки второй главы.
