# Путь на Запад • передача проекта Westward3D

Продолжаем на русском. Этот файл фиксирует последнюю точку обсуждения. В случае расхождений с ранними эскизами сначала сверить [последние решения](design/DECISIONS.md) и текущую просьбу автора. Цены, баланс, имена и сюжетные примеры остаются пробными.

## Сообщение для нового чата

> Продолжаем разработку «Пути на Запад» из приложенного архива. Прочитай START_HERE.md, AGENTS.md, README.md, design/DECISIONS.md и design/PLAN.md. Работай только с Westward3D. Сохрани текущий стиль и существующие сцены. Мы обсуждаем боевую систему. Лечебные средства, травмы и условия смерти из design/TREATMENT.md приняты за основу черновика. Сроки лечения решены. Дорогу игрок выбирает на каждой стоянке, см. design/JOURNEY.md. Карта из клеток и охота на ночёвке записаны, генератор в source/journey_trial.py. Добыча и шкала опыта записаны. Начни с репутации за скорость, перечисли открытые решения и предложи компактный вариант. Не начинай проект заново.

## Как открыть

Распаковать ZIP в отдельную папку, открыть Westward3D/project.godot через Godot 4.8 Standard, дождаться импорта. Рендерер GL Compatibility. F5 запускает лагерь Mesa. Для поля боя открыть Battle.tscn и нажать F6. На Mac использовать локальный Godot без браузера. Для запуска хватает готовых ресурсов art. Исходники Blender и Python сохранены в source. Не трогать the-settlers, the-settlers-2 и другие проекты.

## Что можно проверить в игре

- **Mesa.tscn** — рабочая 3D-сцена привала, повозка, лошади, персонажи, анимации, выбор, движение, камера и подсветка.
- **Battle.tscn** — компактная «Серебряная жила». Есть перемещение, укрытия и позы, два бойца, враги и мирный шахтёр. Удержание Option/Alt показывает принадлежность. Полноценной очереди, стрельбы и вражеского ИИ пока нет. Управление и сборка описаны в [README](README.md).
- **Frontier и Canyon** — более ранние варианты. Ранчо, экономика, походы и лечение остаются проектными материалами. Схемы участка и комнат в design — иллюстрации для планирования.
- **data/design** содержит справочники JSON. **source/** содержит генераторы графики и расчётные модели. Успешные тесты Python подтверждают отдельные правила, а не работающую кампанию. Проверки Godot в tests относятся к существующим сценам.

## Навигация

1. [Последние решения и открытые вопросы](design/DECISIONS.md) · [План](design/PLAN.md) · [Архитектура](design/ARCHITECTURE.md) · [Правила](design/RULES.md)
2. [Текущий вариант хода](design/COMBAT_TURN.md) · [Лечение](design/TREATMENT.md) · [Ранги, прошлое и расчёты урона](design/LEVELS.md) · [Оружие, точность и ранняя версия с ОД](design/COMBAT.md)
3. [Наём](design/HIRING.md) · [Контракты](design/CONTRACTS.md) · [Поход по карте](design/JOURNEY.md) · [Противники](design/ENEMIES.md) · [Главы](design/CHAPTERS.md) · [Оружие, приёмы и предметы](design/ARSENAL.md) · [Добыча](design/LOOT.md) · [Маршруты](design/ROUTES.md) · [Время](design/TIME.md) · [Охота и снабжение](design/LIVELIHOOD.md) · [Животные](design/WILDLIFE.md)
4. [Ранчо](design/RANCH.md) · [Ремонт и мебель](design/HOME.md) · [Сметы](design/BUILDINGS.md) · [Ресурсы](design/RESOURCES.md) · [Поле и библиотека](design/HOMESTEAD.md) · [Хозяйство](design/LIVESTOCK.md) · [Лошади и сюжет](design/HORSES.md)
5. [Участок](design/RANCH_PLAN.png) · [Дерево](design/RANCH_TREE.png) · [Комнаты](design/ROOMS.png) · [Карта](design/WESTWARD.png)

## Проверки из корня проекта

Для проверки расчётов нужен Python 3, для генераторов схем также Pillow. Для команд Godot заменить godot на путь к исполняемому файлу, если он отсутствует в PATH.

```sh
python3 -B source/check_design.py
python3 -B tests/test_design.py
python3 -B tests/test_turn_trial.py
python3 -B tests/test_battle_trial.py
python3 -B tests/test_chapters.py
python3 -B tests/test_melee_trial.py
python3 -B source/melee_trial.py
python3 -B source/weapon_comparison.py
godot --headless --import
godot --headless --fixed-fps 60 --script tests/test_design.gd
godot --headless --fixed-fps 60 --script tests/test_mesa.gd
godot --headless --fixed-fps 60 --script tests/test_battle.gd
```
