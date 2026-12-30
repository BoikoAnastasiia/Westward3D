"""Every recipe lives in data/design/recipes.json. This prints it as design/CRAFT.md."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def read(n):
    return json.loads((ROOT / 'data/design' / f'{n}.json').read_text(encoding='utf-8'))


DATA = read('recipes')


def prices():
    """Base cents of everything that is made or used, by its id."""
    goods, loot, shop, combat = read('goods'), read('loot'), read('prices'), read('combat')
    out = goods['priced'] | {k: v['price_cents'] for k, v in loot['materials'].items()} | loot['herbs']['sale_cents']
    out |= {f'balm_{i}': c for i, c in enumerate(combat['healing']['balm_cents'], 1)}
    out |= {k: v['sale_cents'] for k, v in read('homestead')['garden']['crops'].items()}
    out |= {'healing_root': loot['healing_root_cents'], 'whiskey': combat['healing']['whiskey']['cents'],
            'ram_horn': loot['animals']['bighorn']['trophy_cents']}
    out |= {f'{k}_{i}': c for k, w in shop['weapons'].items() for i, c in enumerate(w['cents'], 1)}
    out |= {f'outfit_{i}': c for i, c in enumerate(shop['outfit_levels'], 1)}
    named = {i['name']: i['cents'] for g in goods['groups'].values() for i in g['items']}
    return out | {k: named[r['name']] for k, r in DATA['recipes'].items() if r['name'] in named}


def buyable():
    """Things a shop sells, so nobody can turn them into endless money."""
    res = read('resources')['items']
    gear = {k for k, r in DATA['recipes'].items() if k not in res}
    gear |= {f'{k}_{i}' for k in read('combat')['models'] for i in range(1, 5)}
    return gear | {k for k, v in res.items() if 'buy' in v['sources']}


def names():
    models = {f'{k}_{i}': n for k, v in read('combat')['models'].items() for i, n in enumerate(v, 1)}
    return {k: v['name'] for k, v in read('resources')['items'].items()} | models | {k: r['name'] for k, r in DATA['recipes'].items()}


def need(cost, name):
    return ', '.join(f'{name[k][0].lower() + name[k][1:]} {n}' for k, n in cost.items())


def where(r):
    return DATA['places'][r['place']] + (f" {r['level']}" if r['level'] else '')


def herbs_needed(r):
    """Bundles of a weak, a medium and a strong herb, any of them will do."""
    word = {'healing': 'лечебные травы', 'poison': 'ядовитые травы'}
    return [word[k] + ' ' + ' / '.join(str(-(-n // p)) for p in (1, 2, 3)) for k, n in r.get('herbs', {}).items()]


def chapter(r):
    return f"после босса {r['chapter']}" if r.get('after_boss') else str(r['chapter'])


def outfits():
    return [r['need'] for r in DATA['recipes'].values() if r['group'] == 'outfit']


def render():
    name, cents = names(), prices()
    usd = lambda c: f'${c / 100:.2f}'.replace('.', ',')
    lines = ['# Весь крафт', '', '[Что решено](STATUS.md) · [Цены](CATALOG.md) · [Добыча](LOOT.md) · [Данные](../data/design/recipes.json)', '',
             '**Решено автором.** Любой крафт мгновенный. Цена вещи одна, сделали мы её или купили. Рецепты бомб приняты.', '',
             'Остальные рецепты, которых раньше не было, — предложение: оружие ближнего боя, лук ★★ и выше, жгут, маска, вьюки. Предлагаем и точные количества.', '',
             'Число после названия места — уровень постройки. Главу игроку не показываем.']
    for key, title in DATA['groups'].items():
        rows = [r for r in DATA['recipes'].values() if r['group'] == key]
        lines += ['', f'## {title}', '']
        if key in DATA['notes']:
            lines += [DATA['notes'][key], '']
        lines += ['| Что делаем | Где | Глава | Из чего | Цена |', '|---|---|---:|---|---:|']
        for k, r in DATA['recipes'].items():
            if r['group'] == key:
                n = r.get('makes', 1)
                price = usd(cents[k]) if k in cents else '—'
                lines.append(f"| {r['name']}{f' × {n}' if n > 1 else ''} | {where(r)} | {chapter(r)} | {', '.join(filter(None, [need(r['need'], name), *herbs_needed(r)]))} | {price} |")
    lines += ['', '## Улучшения', '', 'Каждое ставим один раз. [Улучшения оружия](CATALOG.md#улучшение-оружия) и [одежды](CATALOG.md#одежда-что-нужно) хранятся в том же файле данных.', '',
              '## Не делаем сами', '', 'Огнестрельное оружие, динамит, китайский шёлк и тигельную сталь только покупаем, находим или получаем в награду. '
              'Кожу выделываем [из шкур](LOOT.md#со-зверей). Мелкие работы по дому, шторы и коврики — [в списке работ](RESOURCES.md#пробные-работы). '
              'Переносную баррикаду [собираем прямо в бою](COVER.md).', '',
              'Файл собирается командой python3 source/craft_table.py.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    (ROOT / 'design/CRAFT.md').write_text(render(), encoding='utf-8')
