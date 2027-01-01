"""Рисует черновую карту Кампо в design/TOWN_MAP.svg. Запуск: python3 source/town_map.py
Места готовых домов те же, что в unity/Assets/Scripts/Game/Town.cs. Остальное предложение, в игре этих домов нет."""
from pathlib import Path

READY = [('Книги', -31.9, 13.6), ('Каменщик', -20.9, 7.4), ('Кузница', -10.3, 9.4), ('Церковь', 0, 12.6), ('Банк', 10.3, 9.9), ('Салун', 22.2, 7.6),
         ('Плотник', -23.4, -3), ('Кожи', -21, -15.2), ('Еда', 24.8, -2.6), ('Аптека', 23, -12.8), ('Оружие', 22.6, -22.6), ('Рынок', 0, -5), ('Колодец', -3.4, -14.6)]
NEW = [('Почта', -22, -26.5), ('Сладости', 23, -32.5), ('Доктор', 35.5, -13), ('Станция', 36, 24), ('Шериф', 35.5, -3), ('Школа', -12, 23.5),
       ('Дом 1', -35.5, -3), ('Дом 2', -35, -14), ('Дом 3', -35, -25), ('Дом 4', 34.5, 7), ('Дом 5', 12, 23)]


def main():
    def at(x, z): return (x + 48) * 7.1, (34 - z) * 7.1
    road = 'M' + ' L'.join('%.0f %.0f' % at(x, z) for x, z in [(-27, -39), (-15, -27), (-14, -10), (-11, 0), (0, 4), (11, 0), (14, -10), (15, -27), (27, -39)])
    out = ['<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 682 530" font-family="sans-serif" font-size="12" text-anchor="middle"><title>Черновая карта Кампо</title>',
           '<rect width="682" height="530" fill="#E4E0C6"/>', f'<path d="{road}" fill="none" stroke="#B98A62" stroke-width="26" stroke-linejoin="round"/>',
           '<path d="M0 32 H682" stroke="#5E5E5E" stroke-width="7" stroke-dasharray="3 7"/><path d="M0 28 H682 M0 36 H682" stroke="#444" stroke-width="1.5"/>']
    for group, fill, line, dash in ((READY, '#F5C4B3', '#712B13', ''), (NEW, '#E1F5EE', '#085041', ' stroke-dasharray="4 3"')):
        for name, x, z in group:
            px, py = at(x, z)
            out.append(f'<rect x="{px - 35:.0f}" y="{py - 14:.0f}" width="70" height="28" rx="4" fill="{fill}" stroke="{line}"{dash}/><text x="{px:.0f}" y="{py + 4:.0f}" fill="{line}">{name}</text>')
    out.append('<text x="341" y="515" fill="#444">Отсюда смотрит камера</text></svg>')
    Path(__file__).parents[1].joinpath('design/TOWN_MAP.svg').write_text('\n'.join(out) + '\n')


main()
