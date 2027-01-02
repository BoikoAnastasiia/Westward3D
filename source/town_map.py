"""План Кампо: одни и те же числа для игры, для карты design/TOWN_MAP.svg и для макета source/town_model.py.
Запуск: python3 source/town_map.py. Метры, x вправо, z от камеры. Игра читает unity/Assets/Resources/town_plan.json, его пишет эта же команда."""
import json
from pathlib import Path

# id, имя, ширина, глубина, этажи, крыльцо: '' нет, 'porch' навес, 'balcony' балкон; kind: open, later, home, ruin, yard; возраст: new, worn, old; 'sale' — продаётся.
# Число между домами — проход. Вид жилых домов бросает набор деталей data/design/houses.json
MAIN, HILL, TOP = 9.5, 35, 54.5   # фасады главной, верхней и дальней улицы
ROWS = [
    (MAIN, -60.2, [('home2', 'Дом', 7.5, 9, 1, 'porch', 'home', 'old', 'sale'), 2, ('furniture', 'Мебель и краски', 7.5, 9, 2, 'balcony', 'later', 'new'), 3.2,
                   ('smith', 'Кузница', 8, 9, 1, '', 'open', 'worn'), ('carpenter', 'Плотник', 7, 9, 1, '', 'open', 'worn'), 1.4, ('mason', 'Каменщик', 6.6, 9, 1, '', 'open', 'worn'), 3.2,
                   ('grocery', 'Гаскиллы, еда', 7.5, 9, 1, 'porch', 'open', 'new'), ('hotel', 'Отель и дилижансы', 12, 9, 2, 'balcony', 'later', 'new'), ('saloon', 'Салун Джо', 9, 9, 2, 'balcony', 'open', 'worn'), 3.2,
                   ('bank', 'Банк', 8, 9, 2, '', 'open', 'new'), 1.2, ('chemist', 'Аптека', 5.9, 9, 1, 'porch', 'open', 'worn'), ('guns', 'Оружие', 5.9, 9, 1, 'porch', 'open', 'worn'), 3.2,
                   ('cabaret', 'Кабаре', 9, 9, 2, 'balcony', 'open', 'new'), 1.6, ('home1', 'Дом', 7, 9, 1, 'porch', 'home', 'old')]),
    (HILL, -68.0, [('home1', 'Дом', 7, 8, 1, 'porch', 'home', 'worn'), 3, ('home4', 'Дом', 7.5, 8, 2, 'balcony', 'home', 'new'), 6, ('ruin', 'Сгоревший дом', 8, 7, 1, '', 'ruin', 'old', 'sale'), 6,
                   ('tanner', 'Кожи Ортеги', 7.5, 7, 1, 'porch', 'open', 'worn'), ('books', 'Книги', 7, 7, 2, '', 'later', 'worn'), ('post', 'Почта', 6.5, 7, 1, 'porch', 'later', 'worn'), 5,
                   ('church', 'Церковь', 9, 13, 1, '', 'open', 'worn'), 5, ('sweets', 'Сладости', 6.1, 7, 1, 'porch', 'later', 'new'), ('doctor', 'Доктор', 6.7, 7, 2, 'balcony', 'later', 'new'), 1.3, ('sheriff', 'Шериф', 6.4, 7, 1, 'porch', 'later', 'worn'), 3.5,
                   ('home3', 'Дом', 7.5, 7, 2, 'balcony', 'home', 'old', 'sale'), 3, ('home2', 'Дом', 7, 7, 1, 'porch', 'home', 'new'), 3, ('home1', 'Дом', 7.5, 7, 1, 'porch', 'home', 'worn'), 3, ('home2', 'Дом', 7, 7, 1, 'porch', 'home', 'new')]),
    (TOP, -62.0, [('hut1', 'Дом', 6.5, 6, 1, '', 'home', 'old'), 5, ('hut2', 'Дом', 6, 6, 1, '', 'home', 'worn'), 6, ('hut3', 'Дом', 6.5, 6, 1, '', 'home', 'new'), 5, ('hut1', 'Дом', 6, 6, 1, '', 'home', 'worn'), 6, ('hut2', 'Дом', 6.5, 6, 1, '', 'home', 'old', 'sale'), 7,
                  ('hut3', 'Дом', 6, 6, 1, '', 'home', 'worn'), 3, ('school', 'Школа', 13, 12, 1, '', 'open', 'new'), 3.5, ('hut1', 'Дом', 6.5, 6, 1, '', 'home', 'new'), 5, ('hut3', 'Дом', 6, 6, 1, '', 'home', 'old'), 5, ('hut2', 'Дом', 6.5, 6, 1, '', 'home', 'worn'), 5, ('hut1', 'Дом', 6, 6, 1, '', 'home', 'old')]),
]
# низкий ближний край: он не закрывает улицу
NEAR = [('hay', 'Сеновал', -57, -17.5, 8, 8, 'yard'), ('stable', 'Конюшня', -43, -17.5, 13, 9, 'yard'), ('paddock', 'Загон', -29.5, -17, 11, 9, 'yard'), ('market', 'Большой базар', -6.5, -14, 30, 11, 'open'), ('well', 'Колодец', 14.2, -12.5, 3, 3, 'yard'),
        ('station', 'Станция', 30, -17, 15, 6, 'later'), ('tank', 'Водокачка', 44, -18.5, 4, 4, 'yard'), ('depot', 'Склад грузов', 54, -17.5, 10, 7, 'yard'),
        ('corn', 'Кукуруза', -71.5, -13.4, 15, 13, 'yard'), ('graves', 'Кладбище', -71.5, 14.5, 13, 13, 'yard'), ('circus', 'Цирк', 71.5, -12.5, 13, 13, 'yard')]
TRACK = -25.5
STREETS = [(0, 6.6), (29, 6), (50, 4.6)]  # середина и ширина
LANES = [(-41.6, 3, 7, 29), (-15.4, 3, 7, 29), (16.3, 3, 7, 29), (40.5, 3, 7, 29), (-7, 3, 29, 50), (31.8, 3, 29, 50)]  # проходы между улицами: x, ширина, от z, до z
RISE = ((21.5, 0), (26, 3), (43, 3), (48, 5.6), (64, 5.6), (90, 11))  # холм за главной улицей
RIVER = [(86, 94), (82, 72), (82.5, 54), (80, 40), (75.5, 29), (69.8, 22.5), (67, 16.5), (70.4, 11), (79, 9), (92, 10.5)]  # середина реки, точные числа в TownRiver.cs
AGES = ['new', 'worn', 'old']
COLOUR = {'open': '#D98E5F', 'later': '#8FA6B8', 'home': '#D8C79E', 'yard': '#A9B58A', 'ruin': '#6B5F57'}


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
            id1, name, wide, deep, floors, porch, kind, age = h[:8]
            yield id1, name, x + wide / 2, front, wide, deep, floors, porch, kind, AGES.index(age), 'sale' in h
            x += wide


def main():
    k, half = 9, 80
    def px(x): return (x + half) * k
    def py(z): return (66 - z) * k
    wide1, tall1 = 2 * half * k, 101 * k
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {wide1} {tall1}" font-family="sans-serif" font-size="11" text-anchor="middle"><title>План Кампо</title>',
           f'<rect width="{wide1}" height="{tall1}" fill="#DCD8B8"/>']
    for z, wide in STREETS:
        out.append(f'<rect x="0" y="{py(z + wide / 2)}" width="{wide1}" height="{wide * k}" fill="#B98A62"/>')
    for x, wide, a, b in LANES:
        out.append(f'<rect x="{px(x - wide / 2)}" y="{py(b)}" width="{wide * k}" height="{(b - a) * k}" fill="#B98A62"/>')
    river = 'M' + ' L'.join(f'{px(x):.0f} {py(z):.0f}' for x, z in RIVER)
    out.append(f'<path d="{river}" fill="none" stroke="#7FA3B0" stroke-width="{8 * k}" stroke-linejoin="round"/><text x="{px(73)}" y="{py(14)}" fill="#24414A" font-size="13">Река</text>')
    for name, z, size in (('Главная улица, 6,6 м', -0.6, 18), ('Верхняя улица', 28.5, 13), ('Дальняя улица', 49.5, 13)):
        out.append(f'<text x="{px(-58 if size < 18 else 0)}" y="{py(z)}" fill="#fff" font-size="{size}">{name}</text>')
    out.append(f'<path d="M0 {py(TRACK)} H{wide1}" stroke="#4A4A4A" stroke-width="10" stroke-dasharray="4 8"/><path d="M0 {py(TRACK) - 4} H{wide1} M0 {py(TRACK) + 4} H{wide1}" stroke="#333" stroke-width="1.6"/>')
    def box(name, x, z, wide, deep, kind, two=False, age=None, sale=False):
        words = name.split(', ')[0].split(' ') if len(name) > wide * 1.3 else [name]
        words = ['Отель и', 'дилижансы'] if name.startswith('Отель') else words
        out.append(f'<rect x="{px(x - wide / 2):.0f}" y="{py(z + deep):.0f}" width="{wide * k:.0f}" height="{deep * k:.0f}" fill="{COLOUR[kind]}" stroke="#4A3526" stroke-width="{2.4 if two else 1}"/>')
        for i, w in enumerate(words):
            out.append(f'<text x="{px(x):.0f}" y="{py(z + deep / 2) + 4 + 13 * i:.0f}" fill="{"#fff" if kind == "ruin" else "#2A1C12"}">{w}</text>')
        if age is not None:
            out.append(f'<text x="{px(x):.0f}" y="{py(z) - 5:.0f}" fill="{"#fff" if kind == "ruin" else "#5A4636"}" font-size="9">{("новый", "поношенный", "старый")[age]}{", продаётся" if sale else ""}</text>')
        if two:
            out.append(f'<text x="{px(x):.0f}" y="{py(z + deep) + 14:.0f}" fill="#2A1C12" font-size="9">2 этажа</text>')
    for _, name, x, z, wide, deep, floors, _, kind, age, sale in houses():
        box(name, x, z, wide, deep, kind, floors > 1, age, sale)
    for _, name, x, z, wide, deep, kind in NEAR:
        box(name, x, z - deep / 2, wide, deep, kind)
    for i, (kind, what) in enumerate((('open', 'открыто сразу'), ('later', 'сначала закрыто'), ('home', 'жильё'), ('yard', 'двор'))):
        out.append(f'<rect x="{20 + i * 190}" y="{tall1 - 29}" width="16" height="16" fill="{COLOUR[kind]}" stroke="#4A3526"/><text x="{42 + i * 190}" y="{tall1 - 16}" text-anchor="start" font-size="14" fill="#2A1C12">{what}</text>')
    out.append(f'<text x="{wide1 - 120}" y="{tall1 - 16}" font-size="14" fill="#2A1C12">камера смотрит отсюда ↑</text></svg>')
    root = Path(__file__).parents[1]
    root.joinpath('design/TOWN_MAP.svg').write_text('\n'.join(out) + '\n')
    plan = dict(houses=[dict(id=i, x=round(x, 2), z=z, wide=w, deep=d, kind=k, floors=f, age=a, sale=s) for i, _, x, z, w, d, f, _, k, a, s in houses()],
                near=[dict(id=i, x=x, z=z, wide=w, deep=d, kind=k) for i, _, x, z, w, d, k in NEAR],
                streets=[dict(z=z, wide=w) for z, w in STREETS], lanes=[dict(x=x, wide=w, a=a, b=b) for x, w, a, b in LANES], rise=[dict(z=z, y=y) for z, y in RISE], track=TRACK)
    root.joinpath('unity/Assets/Resources/town_plan.json').write_text(json.dumps(plan, indent=1) + '\n')


if __name__ == '__main__':
    main()
