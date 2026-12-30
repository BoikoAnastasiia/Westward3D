"""The seven buildings of chapters.json: what is open, what it costs, what it gives."""
from itertools import combinations

from price_catalog import read


def levels(ranch, chapters=None):
    """Every upgrade by its id, such as home_2. The optional coop comes from ranch.json."""
    chapters = chapters or read('chapters')
    out = {f'{k}_{i}': v for k, b in chapters['buildings'].items() for i, v in enumerate(b['levels'], 1)}
    return out | {f'coop_{i}': v for i, v in enumerate(ranch['poultry']['levels'], 1)}


def before(key):
    name, n = key.rsplit('_', 1)
    return f'{name}_{int(n) - 1}' if n != '1' else None


def capacity(ranch, built, field):
    """The best finished level counts, the numbers are totals and never add up."""
    known = levels(ranch)
    return max(ranch['start'].get(field, 0), *(known[k].get(field, 0) for k in built), 0)


def check_site(ranch, resources, chapters=None):
    chapters = chapters or read('chapters')
    plot, known = ranch['plot'], levels(ranch, chapters)
    areas = plot['areas']
    for name, (x, y, w, h) in areas.items():
        if not (w > 0 and h > 0 and 0 <= x <= plot['width'] - w and 0 <= y <= plot['height'] - h):
            raise ValueError('Граница участка ' + name)
    for a, b in combinations(areas, 2):
        x, y, w, h = areas[a]
        i, j, u, v = areas[b]
        if x < i + u and i < x + w and y < j + v and j < y + h:
            raise ValueError('Пересечение ' + a + ' ' + b)
    if set(plot['buildings']) != {k.rsplit('_', 1)[0] for k in known} or any(
            not set(v) <= set(areas) for v in plot['buildings'].values()):
        raise ValueError('Место для каждой постройки')
    recipes, done = read('recipes')['recipes'], set()
    for number, chapter in enumerate(chapters['chapters'], 1):
        for key in chapter['projects']:
            goods = {k for k, item in resources['items'].items() if {'buy', 'gather'} & set(item['sources'])}
            goods |= {k for k, r in recipes.items() if r['place'] == 'home' or f"{r['place']}_{r['level']}" in done}
            level = known[key]
            if level['chapter'] != number or before(key) not in done | {None} or not set(level['cost']) - {'money'} <= goods:
                raise ValueError('Недоступная стройка ' + key)
            done.add(key)
    if done != {k for k in known if not k.startswith('coop')}:
        raise ValueError('Недоступная стройка вне глав')
    tiers = [h['price_tier'] for h in ranch['story_horses'].values()]
    if len(set(tiers)) != len(tiers) or not set(tiers) <= set(ranch['livestock']['purchase_cents']):
        raise ValueError('Недоступная сюжетная лошадь')


def start_build(ranch, state, key):
    """Pay for everything once. Different buildings grow at the same time."""
    level, name = levels(ranch)[key], key.rsplit('_', 1)[0]
    if (key in state['built'] or before(key) not in state['built'] | {None} or level['chapter'] > state['chapter']
            or any(k.rsplit('_', 1)[0] == name for k in state['growing'])):
        raise ValueError('Стройка закрыта')
    need = dict(level['cost'])
    cash = need.pop('money', 0)
    if state['cash'] < cash or any(state['items'].get(k, 0) < n for k, n in need.items()):
        raise ValueError('Не хватает материалов или денег')
    state['cash'] -= cash
    for k, n in need.items():
        state['items'][k] -= n
    state['growing'][key] = level['build']['days']


def next_day(state, on_trip=False):
    """The whole ranch stands still while the player leads a trip."""
    if on_trip:
        return
    for key in list(state['growing']):
        state['growing'][key] -= 1
        if not state['growing'][key]:
            del state['growing'][key]
            state['built'].add(key)
