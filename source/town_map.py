"""Черновой план Кампо: одни и те же числа для карты design/TOWN_MAP.svg и для макета source/town_model.py. В игре этих домов ещё нет.
Запуск: python3 source/town_map.py. Метры, x вправо, z от камеры."""
from pathlib import Path

# имя, x середины фасада, z фасада, ширина, глубина, этажи, крыльцо: '' нет, 'porch' навес, 'balcony' балкон; kind: open, later, home, yard
MAIN, HILL = 9.5, 33   # фасады главной и верхней улицы
ROWS = [
    (MAIN, -40.0, [('Кузница', 8.5, 12, 1, '', 'open'), ('Плотник', 7.5, 12, 1, 'porch', 'open'), ('Каменщик', 7, 12, 1, '', 'open'), 3.2,
                   ('Гаскиллы, еда', 7.5, 13, 1, 'porch', 'open'), ('Отель и дилижансы', 12, 13, 2, 'balcony', 'later'), ('Салун Джо', 9, 13, 2, 'balcony', 'open'), 3.2,
                   ('Банк', 8, 12, 2, '', 'open'), ('Аптека', 6.5, 12, 1, 'porch', 'open'), ('Оружие', 6.5, 12, 1, 'porch', 'open')]),
    (HILL, -45.0, [('Дом', 7, 8, 1, 'porch', 'home'), 3, ('Кожи Ортеги', 7.5, 10, 1, 'porch', 'open'), ('Книги', 7, 10, 2, '', 'later'), ('Почта', 6.5, 10, 1, 'porch', 'later'), 5,
                   ('Церковь', 9, 15, 1, '', 'open'), 5, ('Сладости', 6.5, 10, 1, 'porch', 'later'), ('Доктор', 7, 10, 2, 'balcony', 'later'), ('Шериф', 7, 10, 1, 'porch', 'later'), 3.5, ('Дом', 7.5, 9, 2, 'balcony', 'home'), 3, ('Дом', 7, 8, 1, 'porch', 'home')]),
    (51, -36.0, [('Дом', 6.5, 7, 1, '', 'home'), 9, ('Дом', 6, 7, 1, '', 'home'), 28, ('Школа', 8, 11, 1, '', 'later'), 8, ('Дом', 6.5, 7, 1, '', 'home')]),
]
# низкий ближний край: он не закрывает улицу
NEAR = [('Конюшня', -28, -17.5, 13, 9, 'yard'), ('Загон', -15.5, -17, 11, 9, 'yard'), ('Рынок', -1, -12, 15, 3, 'open'), ('Колодец', 10.5, -12, 3, 3, 'yard'), ('Станция', 24, -17, 17, 6, 'later')]
TRACK = -24.5
STREETS = [(1, 15), (29, 7)]  # середина и ширина
RISE = ((23, 0), (30, 2.6), (44, 3.2), (50, 5.6), (70, 11))  # холм за главной улицей
COLOUR = {'open': '#D98E5F', 'later': '#8FA6B8', 'home': '#D8C79E', 'yard': '#A9B58A'}


def height(z):
    if z <= RISE[0][0]:
        return 0
    for (a, h), (b, k) in zip(RISE, RISE[1:]):
        if z <= b:
            return h + (k - h) * (z - a) / (b - a)
    return RISE[-1][1]


def houses():
    for front, x, row in ROWS:
        for h in row:
            if isinstance(h, (int, float)):
                x += h
                continue
            name, wide, deep, floors, porch, kind = h
            yield name, x + wide / 2, front, wide, deep, floors, porch, kind
            x += wide


def main():
    k = 9
    def px(x): return (x + 52) * k
    def py(z): return (63 - z) * k
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {104 * k} {101 * k}" font-family="sans-serif" font-size="11" text-anchor="middle"><title>План Кампо</title>',
           f'<rect width="{104 * k}" height="{101 * k}" fill="#DCD8B8"/>']
    for z, wide in STREETS:
        out.append(f'<rect x="0" y="{py(z + wide / 2)}" width="{104 * k}" height="{wide * k}" fill="#B98A62"/>')
    out.append(f'<text x="{px(0)}" y="{py(3.5)}" fill="#fff" font-size="18">Главная улица, 15 м</text><text x="{px(-44)}" y="{py(28.5)}" fill="#fff" font-size="13">Верхняя улица</text>')
    out.append(f'<path d="M0 {py(TRACK)} H{104 * k}" stroke="#4A4A4A" stroke-width="10" stroke-dasharray="4 8"/><path d="M0 {py(TRACK) - 4} H{104 * k} M0 {py(TRACK) + 4} H{104 * k}" stroke="#333" stroke-width="1.6"/>')
    def box(name, x, z, wide, deep, kind, two=False):
        label = name.split(', ')[0] if len(name) > wide * 1.45 else name
        words = label.split(' и ')
        out.append(f'<rect x="{px(x - wide / 2):.0f}" y="{py(z + deep):.0f}" width="{wide * k:.0f}" height="{deep * k:.0f}" fill="{COLOUR[kind]}" stroke="#4A3526" stroke-width="{2.4 if two else 1}"/>')
        for i, w in enumerate(words):
            out.append(f'<text x="{px(x):.0f}" y="{py(z + deep / 2) + 4 + 13 * i:.0f}" fill="#2A1C12">{("и " if i else "") + w}</text>')
        if two:
            out.append(f'<text x="{px(x):.0f}" y="{py(z + deep) + 14:.0f}" fill="#2A1C12" font-size="9">2 этажа</text>')
    for name, x, z, wide, deep, floors, _, kind in houses():
        box(name, x, z, wide, deep, kind, floors > 1)
    for name, x, z, wide, deep, kind in NEAR:
        box(name, x, z - deep / 2, wide, deep, kind)
    for i, (kind, what) in enumerate((('open', 'открыто сразу'), ('later', 'сначала закрыто'), ('home', 'жильё'), ('yard', 'двор'))):
        out.append(f'<rect x="{20 + i * 190}" y="{100 * k - 20}" width="16" height="16" fill="{COLOUR[kind]}" stroke="#4A3526"/><text x="{42 + i * 190}" y="{100 * k - 7}" text-anchor="start" font-size="14" fill="#2A1C12">{what}</text>')
    out.append(f'<text x="{92 * k}" y="{100 * k - 7}" font-size="14" fill="#2A1C12">камера смотрит отсюда ↑</text></svg>')
    Path(__file__).parents[1].joinpath('design/TOWN_MAP.svg').write_text('\n'.join(out) + '\n')


if __name__ == '__main__':
    main()
