"""Draw the site plan of the seven buildings into design/RANCH_PLAN.svg. No libraries needed."""
from html import escape

from price_catalog import ROOT, read

INK, LIGHT, RUST, GREEN, TEAL, GOLD, SAND = '#362b25', '#fff9ed', '#994625', '#47614b', '#3f676d', '#94651f', '#867052'
X0, Y0, U = 60, 180, 17
# Те же дороги, что в игре: на юг в город, на запад в лес, на север к роднику.
ROADS = ([(64, 38), (65, 46), (65.6, 51), (67.4, 65), (66.6, 83), (68, 104)], [(64, 38), (46, 37.2), (25, 39.5), (0, 39)], [(64, 40), (69.4, 38), (74.8, 34), (84, 30), (84, 12), (80, 0)])
FIELDS = [('#b68042', '#f1c778'), ('#52693f', '#97ac66'), ('#85502f', '#d98949'), ('#647542', '#b4c680')]


def text(x, y, said, size=22, color=INK, bold=False, title=False, middle=False):
    font = 'Georgia, serif' if title else 'Arial, sans-serif'
    return (f'<text x="{x}" y="{y}" font-family="{font}" font-size="{size}" fill="{color}"'
            f'{" font-weight=" + chr(34) + "bold" + chr(34) if bold or title else ""}'
            f'{" text-anchor=" + chr(34) + "middle" + chr(34) if middle else ""}>{escape(said)}</text>')


def rect(x, y, w, h, fill, border=LIGHT):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{fill}" stroke="{border}" stroke-width="2"/>'


def totals(name, field):
    return [level[field] for level in read('chapters')['buildings'][name]['levels']]


def render():
    ranch = read('ranch')
    plot, start = ranch['plot'], ranch['start']
    beds, stalls = totals('home', 'beds'), totals('stable', 'stalls')
    row = lambda values: '   →   '.join(map(str, dict.fromkeys(values)))
    labels = {
        'house': ('Главный дом|кабинет и кухня', RUST), 'west': (f'Жилое крыло|всего {beds[1]} мест', RUST),
        'east': ('Мастерская', GOLD), 'clinic': ('Лазарет', GOLD), 'yard': ('Учебный|двор', GREEN),
        'stable': (f'Конюшня|до {stalls[-1]} лошадей', GREEN), 'paddock': ('Загон|жеребята и мустанги', GREEN),
        'coop': ('Курятник|по желанию', TEAL), 'store': ('Склад|с погребом', GOLD),
        'court': ('Свободный двор', SAND), 'gate': ('Ворота', SAND), 'garden': ('Большое поле, по желанию    /    16 участков', GREEN)}
    right = X0 + plot['width'] * U + 62
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {right + 535} 2050">', f'<rect width="{right + 535}" height="2050" fill="#faf3e4"/>',
           text(60, 80, 'Путь на Запад   /   Ранчо', 48, title=True),
           text(60, 133, f"Генплан при полной застройке   •   {plot['width']} × {plot['height']} условных клеток   •   Север вверху", 24),
           rect(X0, Y0, plot['width'] * U, plot['height'] * U, '#ede1c5', INK)]
    for points in ROADS:
        line = ' '.join(f'{X0 + x * U},{Y0 + y * U}' for x, y in points)
        out.append(f'<polyline points="{line}" fill="none" stroke="#d4b68c" stroke-width="17"/>')
    for key, (a, b, w, h) in plot['areas'].items():
        name, color = labels[key]
        x, y, w, h = X0 + a * U, Y0 + b * U, w * U, h * U
        out.append(rect(x, y, w, h, color))
        if key == 'garden':
            for n in range(16):
                left, top = x + 14 + n % 4 * 251, y + 60 + n // 4 * 205
                base, crop = FIELDS[(n % 4 + n // 4 * 3) % 4]
                out.append(rect(left, top, 238, 192, base))
                out += [f'<rect x="{left + 7}" y="{top + 6 + z * 15}" width="223" height="7" fill="{crop}"/>' for z in range(12)]
                out += [f'<circle cx="{left + 31}" cy="{top + 30}" r="22" fill="{INK}"/>',
                        text(left + 31, top + 37, str(n + 1), 21, LIGHT, bold=True, middle=True)]
        parts = name.split('|')
        middle = y + (26 if key == 'garden' else h / 2) + 7
        for i, said in enumerate(parts):
            out.append(text(x + w / 2, middle + (i - (len(parts) - 1) / 2) * 27, said, 18, LIGHT, bold=not i, middle=True))
    out.append(text(60, 1998, 'Светлые дорожки связывают дворы. Главы, цены и материалы — в плане дома.', 21))
    x = right
    out.append(text(x, 208, 'Дом внутри', 34, title=True))
    for y, title, rooms, color in [
            (262, 'Второй этаж, последний уровень', [(0, 0, 9, 7, 'Спальни'), (9, 0, 9, 7, 'Спальни')], TEAL),
            (450, 'Первый этаж', [(0, 0, 6, 5, 'Кухня'), (6, 0, 4, 5, 'Лестница'), (10, 0, 8, 5, 'Кабинет'),
                                  (0, 5, 11, 8, 'Общая комната'), (11, 5, 7, 8, 'Спальня')], RUST)]:
        out.append(text(x, y + 22, title, 24, color, bold=True))
        for a, b, w, h, room in rooms:
            left, top = x + a * 25.5, y + 44 + b * 14
            out += [rect(left, top, w * 25.5 - 3, h * 14 - 3, color), text(left + w * 12.75, top + h * 7 + 6, room, 19, LIGHT, middle=True)]
    for y, title, values, notes in [
            (760, 'Мест для наёмников', [start['beds']] + beds, ['До четырёх человек в одном походе.']),
            (960, 'Мест для лошадей', stalls, ['Хозяин копит на лошадей', 'и сам выбирает их у заводчиков.']),
            (1190, 'Большое поле', [1, 4, 9, 16], ['Каждый участок засеваем целиком.', 'Отдельные растения поливать', 'и собирать вручную не нужно.'])]:
        out += [text(x, y, title, 34, GREEN, title=True), text(x, y + 56, row(values), 32, RUST, bold=True)]
        out += [text(x, y + 100 + 35 * i, said, 23) for i, said in enumerate(notes)]
    return '\n'.join(out + ['</svg>', ''])


if __name__ == '__main__':
    (ROOT / 'design/RANCH_PLAN.svg').write_text(render(), encoding='utf-8')
