"""Offline trial of the camp map generator. No Godot runtime state.

A map is built from a seed and then checked. A map that breaks a promise to
the player is thrown away and the next one is tried.
"""
from collections import deque
import json
from pathlib import Path
from random import Random

from economy_trial import BOSS, TYPICAL, letter, risk_of, weight_of_fights

RULES = json.loads((Path(__file__).parent.parent / 'data/design/journey.json').read_text(encoding='utf-8'))


def gap(a, b):
    return abs(a[0] - b[0]) + abs(a[1] - b[1])


def map_rules(rules, speed, days):
    """Same promises for another speed and trip length. 3 cells and 3 days give the base map."""
    width = speed * days
    scale = lambda pair: [max(1, round(n * width / rules['width'])) for n in pair]
    return {**rules, 'cells_per_day': speed, 'width': width, 'fast_nights': days - 1,
            'safe_nights': [2 * days - 1, 2 * days],
            'min_fast_fights': rules['min_fast_fights'] / rules['fast_nights'] * (days - 1),
            'rocks': scale(rules['rocks']), 'rivers': scale(rules['rivers'])}


def party_speed(rules, squad, client, lend=False):
    """The slowest one sets the pace. squad lists True for a fighter with a horse.

    lend gives two of our horses to the clients. By convention the whole party
    then moves at riding speed, whoever walks and whatever the wagon is.
    """
    s = rules['speed']
    who = s['clients'][client]
    if lend:
        if who['speed'] >= s['mounted'] or sum(squad) < s['horses_to_lend']:
            raise ValueError('Коней одолжить нельзя')
        return s['mounted']
    walkers = max(0, len(squad) - sum(squad) - who['seats'])
    ours = ([s['mounted']] if any(squad) else []) + ([s['on_foot']] if walkers else [])
    return min([who['speed'], *ours])


def reach(rules, rocks, origin):
    """Cells the squad can camp on after one day, walking around rocks."""
    seen, queue = {origin: 0}, deque([origin])
    while queue:
        cell = queue.popleft()
        if seen[cell] == rules['cells_per_day']:
            continue
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            near = (cell[0] + dx, cell[1] + dy)
            if (0 <= near[0] < rules['width'] and 0 <= near[1] < rules['height']
                    and near not in rocks and near not in seen):
                seen[near] = seen[cell] + 1
                queue.append(near)
    del seen[origin]
    return set(seen)


def village_chain(rules, rng, start, goal, cells):
    """Villages one day apart, with no shortcut between them."""
    day, chain = rules['cells_per_day'], []
    while len(chain) <= rules['safe_nights'][1]:
        last = chain[-1] if chain else start
        if chain and gap(last, goal) <= day:
            return chain
        older = [start, *chain][:-1]
        options = [c for c in cells if 2 <= gap(c, last) <= day and c != goal
                   and all(gap(c, o) > day for o in older)]
        if not options:
            return None
        chain.append(rng.choice(options))
    return None


def draft(rules, rng):
    w, h = rules['width'], rules['height']
    start = (0, rng.randint(*rules['edge_rows']))
    goal = (w - 1, rng.randint(*rules['edge_rows']))
    days = rules['fast_nights'] + 1
    if not (days - 1) * rules['cells_per_day'] < gap(start, goal) <= days * rules['cells_per_day']:
        return None
    cells = [(x, y) for x in range(w) for y in range(h)]
    villages = village_chain(rules, rng, start, goal, cells)
    if villages is None:
        return None
    free = [c for c in cells if c not in villages and c not in (start, goal)]
    rocks = set(rng.sample(free, rng.randint(*rules['rocks'])))
    land = {}
    for x, y in cells:
        line = start[1] + (goal[1] - start[1]) * x / (w - 1)
        near = abs(y - line) <= rules['danger_band']
        if rng.random() < rules['surprise']:
            near = not near
        land[x, y] = 'danger' if near else 'medium'
    land.update({v: 'village' for v in [*villages, start, goal]})
    return {'start': start, 'goal': goal, 'villages': villages, 'rocks': rocks, 'land': land}


def least_fights(rules, world, max_days, only_villages=False):
    """Lowest expected number of night attacks for each exact trip length."""
    ways = {c: reach(rules, world['rocks'], c) for c in world['land'] if c not in world['rocks']}
    best, result = {world['start']: 0.0}, {}
    for day in range(1, max_days + 1):
        following = {}
        for cell, fights in best.items():
            for near in ways[cell]:
                kind = world['land'][near]
                if near == world['goal']:
                    result[day] = min(fights, result.get(day, fights))
                elif not only_villages or kind == 'village':
                    total = fights + rules['night_risk'][kind]
                    if total < following.get(near, 99):
                        following[near] = total
        best = following
    return result


def straight_road(rules, world):
    """Night risks on the shortest trip of a player who heads right through the danger."""
    ways = {c: reach(rules, world['rocks'], c) for c in world['land'] if c not in world['rocks']}
    best = {world['start']: ()}
    for _ in range(4 * (rules['fast_nights'] + 1)):
        ends = [r for c, r in best.items() if world['goal'] in ways[c]]
        if ends:
            return max(ends, key=sum)
        following = {}
        for cell, risks in best.items():
            for near in ways[cell]:
                now = (*risks, rules['night_risk'][world['land'][near]])
                if sum(now) > sum(following.get(near, (-1,))):
                    following[near] = now
        best = following
    raise ValueError('Цель недостижима')


def fight_odds(rules, risks, boss=False):
    """Chance of 0, 1, 2… fights in one trip. The boss waits at the end and counts as one of them."""
    cap = rules['max_fights'] - boss
    odds = [1.0] + [0.0] * cap
    for risk in risks:
        odds = [p * (1 - risk if n < cap else 1) + (odds[n - 1] * risk if n else 0) for n, p in enumerate(odds)]
    return ([0.0] if boss else []) + odds


def fair(rules, world):
    low, high = rules['safe_nights']
    fast = rules['fast_nights'] + 1
    quick = least_fights(rules, world, fast)
    if list(quick) != [fast] or quick[fast] < rules['min_fast_fights']:
        return False
    routes = least_fights(rules, world, high + 1)
    safe = least_fights(rules, world, high + 1, only_villages=True)
    return (safe and low <= min(safe) - 1 <= high
            and min(d for d, f in routes.items() if f == 0) == min(safe))


def add_tiles(rules, world, rng, limit=200):
    """Give every cell a kind of country. Sure water is never more than a day away."""
    land, rocks = world['land'], world['rocks']
    kinds = {risk: [k for k, t in rules['tiles'].items() if t['risk'] == risk and k != 'river']
             for risk in ('medium', 'danger')}
    # Neighbouring cells share a kind, so the map has regions and not a patchwork.
    centres = [((rng.randrange(rules['width']), rng.randrange(rules['height'])), k)
               for risk in kinds for k in kinds[risk]]
    tiles = {c: 'village' if risk == 'village' else
             min((x for x in centres if x[1] in kinds[risk]), key=lambda x: gap(x[0], c))[1]
             for c, risk in land.items() if c not in rocks}
    calm = [c for c in tiles if land[c] == 'medium']
    ways = {c: reach(rules, rocks, c) for c in tiles}
    for _ in range(limit):
        rivers, want = set(), rng.randint(*rules['rivers'])
        for cell in rng.sample(calm, len(calm)):
            if len(rivers) < want and all(gap(cell, r) >= 2 for r in rivers):
                rivers.add(cell)
        wet = rivers | {c for c in tiles if tiles[c] == 'village'}
        if all(c in wet or ways[c] & wet for c in tiles):
            tiles.update({c: 'river' for c in rivers})
            world['tiles'] = tiles
            return True
    return False


def shown(rules, tile, squad=()):
    """Percent the player sees. The best fighter counts. 0 and 100 never change."""
    how, result = rules['tile_skill'], {}
    for key in ('beasts', 'bandits', 'water', 'food', 'plants'):
        base, (skill, sign) = rules['tiles'][tile][key], how[key]
        extra = max(0, max((m.get(skill, 0) for m in squad), default=0) - how['from'])
        result[key] = base if base in (0, 100) else min(how['max'], max(how['min'], base + sign * extra * how['step']))
    return result


def hardship(rules, stats, days, rng):
    """Days without food, water or both. Works like an injury: endurance below 1 is death."""
    h, stats = rules['hardship'], dict(stats)
    for _ in range(days * h['stats_lowered_per_day']):
        can = [k for k in h['stats'] if stats[k] > h['min'] or k == h['deadly_below_min']]
        stats[rng.choice(can)] -= h['by']
        if stats[h['deadly_below_min']] < h['min']:
            return None
    return stats


def choices(rules, kind, squad=(), passed=False):
    """Percent for every button of the meeting card. The best fighter counts, paying always works."""
    meeting, result = rules['meeting'], {}
    for name, c in meeting[kind].items():
        if name == 'pay':
            result[name] = 100
        elif name != 'pass' or not passed:
            fit = lambda m: (c['step'] * m.get(c['skill'], 0)
                             + c.get('initiative_step', 0) * max(0, m.get('initiative', 0) - c.get('initiative_from', 0)))
            result[name] = min(meeting['max'], c['base'] + max(map(fit, squad), default=0))
    return result


def other_stops(rules, world, was, skipped):
    """Passed by: back to the map, the same day and the same cells, without the one we left."""
    return reach(rules, world['rocks'], was) - {skipped}


def arrive(rules, tile, rng, squad=(), fights=0, boss=False):
    """What waits at a stop. Enemies are met on arrival or never, the night is always calm.
    Water and plants are separate rolls."""
    t, roll = shown(rules, tile, squad), rng.randrange(100)
    if fights >= rules['max_fights'] - boss:
        t = {**t, 'beasts': 0, 'bandits': 0}
    attack = 'beasts' if roll < t['beasts'] else 'bandits' if roll < t['beasts'] + t['bandits'] else None
    return {'attack': attack, 'water': rng.randrange(100) < t['water'], 'plants': rng.randrange(100) < t['plants']}


def generate(seed, rules=RULES, limit=2000):
    rng = Random(seed)
    for attempt in range(1, limit + 1):
        world = draft(rules, rng)
        if world and fair(rules, world) and add_tiles(rules, world, rng):
            return world, attempt
    raise RuntimeError('Не удалось собрать карту')


def hunt(rules, tile, luck, roll, squad=()):
    """Loot and experience for one hunter. Luck is compared with the food percent of the cell. Rolls are 0 to 99."""
    if tile == 'village':
        raise ValueError('В селе не охотятся')
    if luck >= shown(rules, tile, squad)['food']:
        return {}, rules['hunt']['nothing_xp']
    for row in rules['hunt'][rules['tiles'][tile]['risk']]:
        if roll < row['weight']:
            return dict(row['loot']), row['xp']
        roll -= row['weight']
    raise ValueError('Бросок вне таблицы')


def order_xp(rules, chapter, order=TYPICAL):
    """The order itself is the main source of experience. It counts promised days and fights, the boss letter is double."""
    p = rules['xp']['order_percent']
    percent = p['boss'] if order.get('boss') else p['day'] * order['days'] + p['fight'] * weight_of_fights(order)
    return round(rules['xp']['order_by_chapter'][chapter - 1] * percent / 100)


def lesson(rules, earned, rank, order_rank):
    """Hidden scale: weaker fighters learn more, stronger ones less. The order rank is its strongest usual enemy."""
    xp, gap = rules['xp'], rank - order_rank
    if gap > 0:
        percent = xp['stronger_percent'][min(gap, len(xp['stronger_percent']) - 1)]
    else:
        percent = 100 + xp['weaker_bonus_percent'] * min(-gap, xp['weaker_ranks_max'])
    return round(earned * percent / 100)


def trip_xp(rules, chapter, fights=(), *, peaceful=(), hunts=(), order=TYPICAL):
    """Experience for one survivor of a finished trip. It is never split."""
    xp = rules['xp']
    worth = lambda group: sum(xp['enemy'][kind] for kind in group)
    return round(order_xp(rules, chapter, order) + sum(worth(g) for g in fights)
                 + xp['peaceful_share'] * sum(worth(g) for g in peaceful) + sum(hunts))


def career(rules, ranch, trips, hired=1, share=1, before_last_boss=False):
    """Total experience after every chapter, or just before the last boss. A short order first, one long in the middle, the boss last."""
    from ranch_trial import award_trip_xp, rank_index
    office = json.loads((Path(__file__).parent.parent / 'data/design/chapters.json').read_text())['buildings']['office']['levels']
    strongest = [c['ranks'][1] for c in json.loads((Path(__file__).parent.parent / 'data/design/enemies.json').read_text())['chapters']]
    total, result, turn = 0, {}, 0.0
    for chapter in range(hired, len(trips) + 1):
        n = round(trips[chapter - 1])
        built = [k for k in ranch['recruitment']['rank_gates'] if office[int(k[-1]) - 1]['chapter'] <= chapter]
        for i in range(n):
            turn += share
            if turn < 1:
                continue
            turn -= 1
            if before_last_boss and chapter == len(trips) and i == n - 1:
                break
            order = BOSS if i == n - 1 else letter(2, 1) if i == 0 else letter(6, 3) if i == 2 else TYPICAL
            foes = ('common' if chapter < 4 else 'seasoned',) * (2 if chapter < 3 else 3)
            earned = trip_xp(rules, chapter, [foes] * min(2, order['fights'] + order.get('boss', False)), order=order)
            earned = lesson(rules, earned, rank_index(ranch, total) + 1, strongest[chapter - 1])
            total = award_trip_xp(ranch, total, earned, built=built, activity='ordinary' if risk_of(order) == 'normal' else 'manual_hard')
        result[chapter] = total
    return result


def show(world):
    marks = {'village': 'С', 'medium': '·', 'danger': '!'}
    for y in range(RULES['height']):
        print(' '.join('A' if (x, y) == world['start'] else 'B' if (x, y) == world['goal']
                       else '^' if (x, y) in world['rocks'] else '~' if world['tiles'][x, y] == 'river' else marks[world['land'][x, y]]
                       for x in range(RULES['width'])))


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    from collections import defaultdict
    from statistics import mean
    seeds = range(600)
    with ProcessPoolExecutor(3) as pool:
        made = list(pool.map(generate, seeds, chunksize=20))
    risk, layouts, nights = defaultdict(list), set(), defaultdict(int)
    for world, attempt in made:
        layouts.add((world['start'], world['goal'], tuple(world['villages'])))
        for days, fights in least_fights(RULES, world, 7).items():
            risk[days].append(fights)
        nights[min(least_fights(RULES, world, 7, only_villages=True)) - 1] += 1
    print('карт', len(made), 'попыток в среднем', round(mean(a for _, a in made), 1),
          'максимум', max(a for _, a in made))
    print('разных раскладок', len(layouts), 'ночёвок только в сёлах', dict(nights))
    for days in sorted(risk):
        print(days, 'дней: нападений на самом осторожном пути', round(mean(risk[days]), 2))
    show(made[7][0])
