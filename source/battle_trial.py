"""Offline battles on a small field. Both sides look one turn ahead, no real tactics.

A person plays better than this, so read the results as the lower bound.
"""
import json
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from pathlib import Path
from random import Random

from combat_trial import chance

DATA = Path(__file__).resolve().parent.parent / 'data/design'
FOES = json.loads((DATA / 'enemies.json').read_text(encoding='utf-8'))
COMBAT = json.loads((DATA / 'combat.json').read_text(encoding='utf-8'))
PEOPLE = json.loads((DATA / 'people.json').read_text(encoding='utf-8'))
DAMAGE = COMBAT['turn_trial']['damage']
BLEEDS = {'knife', 'shotgun', 'bite'}
GROWTH = ('shoot', 'endurance', 'shoot', 'mobility', 'endurance', 'initiative')
PERKS = ((2, 'aim'), (4, 'hip'), (6, 'fast_reload'))


def distance(a, b):
    return max(abs(a[0] - b[0]), abs(a[1] - b[1]))


@lru_cache(maxsize=None)
def line(a, b):
    n = distance(a, b)
    return tuple((round(a[0] + (b[0] - a[0]) * i / n + 1e-9), round(a[1] + (b[1] - a[1]) * i / n + 1e-9))
                 for i in range(1, n))


def fighter(background='soldier', rank=1, weapon='revolver', quality='standard', armor=0):
    """A hired gun of the given rank. Two points a rank go round GROWTH."""
    s = dict(PEOPLE['backgrounds'][background]['stats'])
    for i in range(2 * (rank - 1)):
        s[GROWTH[i % len(GROWTH)]] += 1
    return dict(s, name=background, health=75 + 5 * s['endurance'], weapon=weapon, quality=quality,
                armor=FOES['armor'][armor], care=0.7, bandage=1,
                perks={p for r, p in PERKS if rank >= r})


def foe(kind, tier=0):
    """People get tougher with the tier. Animals stay what they are."""
    if kind in FOES['animals']:
        return dict(FOES['animals'][kind], name=kind, weapon='bite')
    record, t = FOES['people'][kind], FOES['tiers']
    grades = ('crude', 'standard', 'fine')
    grade = grades.index(record.get('quality', 'standard')) + t['quality_step'][tier]
    return dict(record, name=kind, health=round(record['health'] * t['health_percent'][tier] / 100),
                shoot=min(10, record['shoot'] + t['skill'][tier]), melee=min(10, record['melee'] + t['skill'][tier]),
                quality=grades[min(2, grade)])


class Battle:
    def __init__(self, party, foes, seed, ambush=False):
        self.rng = Random(seed)
        self.first = 'foe' if ambush else None
        f = FOES['field']
        self.w, self.h = f['width'], f['height']
        cells = [(x, y) for x in range(1, self.w - 1) for y in range(self.h)]
        self.rng.shuffle(cells)
        self.cover = {}
        for kind, n in (('rock', f['rocks']), ('high', f['high_cover']), ('low', f['low_cover'])):
            for _ in range(n):
                self.cover[cells.pop()] = kind
        self.units, self.fuses = [], []
        for side, group, columns in (('us', party, (0, 1)), ('foe', foes, (FOES['ambush_distance'], FOES['ambush_distance'] + 1) if ambush else (self.w - 2, self.w - 1))):
            free = [(x, y) for x in columns for y in range(2, self.h - 2) if (x, y) not in self.cover]
            for u, at in zip(group, self.rng.sample(free, len(group))):
                gun = COMBAT['weapons'].get(u['weapon'], {})
                self.units.append(dict(u, side=side, at=at, hp=u['health'], loaded=gun.get('capacity', 0),
                                       spare=12, focus=0, marks=3, bleed=False, down=False, gone=False,
                                       falls=0, armor=u.get('armor', 0), perks=u.get('perks', set())))
        self.round = 0

    def up(self, side=None):
        return [u for u in self.units if not u['down'] and not u['gone'] and side in (None, u['side'])]

    def others(self, u):
        return [e for e in self.up() if e['side'] != u['side']]

    def reachable(self, u):
        steps = min(5, 2 + (u['mobility'] - 1) // 2)
        busy = {v['at'] for v in self.units if not v['gone'] and v is not u} | set(self.cover)
        seen, edge = {u['at']}, [u['at']]
        for _ in range(steps):
            new = []
            for x, y in edge:
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        c = (x + dx, y + dy)
                        if (c in seen or c in busy or not (0 <= c[0] < self.w and 0 <= c[1] < self.h)
                                or dx and dy and ((x + dx, y) in busy or (x, y + dy) in busy)):
                            continue
                        seen.add(c)
                        new.append(c)
            edge = new
        return seen

    def hit(self, u, start, target, end, mode='shot'):
        """Percent to hit, or 0 when the shot is impossible."""
        d = distance(start, end)
        if u['weapon'] in ('knife', 'bite'):
            m = FOES['melee']
            return max(m['minimum'], min(m['maximum'], m['base'] + m['step'] * (u['melee'] - target['melee']))) if d == 1 else 0
        path = line(start, end)
        bodies = {v['at'] for v in self.units if not v['gone'] and v is not u and v is not target and not v['down']}
        if any(self.cover.get(c) == 'rock' or c in bodies for c in path):
            return 0
        cover = self.cover.get(path[-1], 'open') if path else 'open'
        return chance(COMBAT, u['weapon'], d, mode, u['shoot'], u.get('quality', 'standard'), cover) or 0

    def power(self, u, target):
        raw = u['bite'] if u['weapon'] == 'bite' else DAMAGE[u['weapon']]
        if u['weapon'] == 'knife':
            raw += 2 * (u['strength'] - 5)
        return max(1, raw - target['armor'])

    def threat(self, u, cell):
        total = sum(40 for at, _ in self.fuses if distance(cell, at) <= 1)
        for e in self.others(u):
            if e['weapon'] in ('knife', 'bite'):
                reach = min(5, 2 + (e['mobility'] - 1) // 2) + 1
                total += self.power(e, u) * .75 * (distance(e['at'], cell) <= reach)
            else:
                total += self.power(e, u) * self.hit(e, e['at'], u, cell) / 100
        return total

    def hurt(self, target, amount, bleeding=False):
        target['hp'] -= amount
        target['bleed'] |= bleeding
        if target['hp'] <= 0 and not target['down']:
            target['down'], target['falls'] = True, target['falls'] + 1
            if target['side'] == 'foe':
                target['gone'] = True
                if target.get('leader') and self.rng.random() * 100 < FOES['leader_flee_percent']:
                    for e in self.up('foe'):
                        e['gone'] = e['fled'] = True

    def attack(self, u, target, mode='shot'):
        p = self.hit(u, u['at'], target, target['at'], mode)
        if u['weapon'] not in ('knife', 'bite'):
            u['loaded'] -= 1
        if self.rng.random() * 100 < p:
            self.hurt(target, self.power(u, target), u['weapon'] in BLEEDS)

    def tick(self, u):
        """Bleeding at the end of the own turn. A fallen fighter loses a mark instead."""
        if u['bleed'] and not u['gone']:
            if u['down']:
                u['marks'] -= 1
                u['gone'] = u['dead'] = u['marks'] <= 0
            else:
                self.hurt(u, FOES['bleed'])

    def help(self, u):
        if not u.get('bandage'):
            return False
        cells = self.reachable(u)
        for v in self.units:
            if v['side'] == u['side'] and v['down'] and not v['gone'] and v['bleed'] and v['marks'] <= 2:
                near = [c for c in cells if distance(c, v['at']) == 1]
                if near:
                    u['at'] = min(near, key=lambda c: self.threat(u, c))
                    v.update(down=False, hp=13, bleed=False)
                    u['bandage'] = 0
                    return True
        if u['bleed'] and u['hp'] <= 35:
            u.update(bleed=False, hp=min(u['health'], u['hp'] + 13), bandage=0)
            return True
        return False

    def act(self, u):
        u['focus'] = min(4, u['focus'] + 2)
        if self.help(u):
            return
        cells = self.reachable(u)
        foes = self.others(u)
        if u.get('executes'):
            victims = [v for v in self.units if v['side'] != u['side'] and v['down'] and not v['gone']]
            for v in victims:
                if u.get('aims_at') is v and distance(u['at'], v['at']) == 1:
                    v['gone'] = v['dead'] = True
                    u['aims_at'] = None
                    return
                near = [c for c in cells if distance(c, v['at']) == 1]
                if near:
                    u['at'], u['aims_at'] = min(near, key=lambda c: self.threat(u, c)), v
                    return
        if u.get('dynamite') and self.round > 1:
            spots = [e['at'] for e in foes if distance(u['at'], e['at']) <= 4]
            if spots:
                u['dynamite'] -= 1
                self.fuses.append((self.rng.choice(spots), self.round + 1))
                return
        gun = u['weapon'] not in ('knife', 'bite')
        quick = 'fast_reload' in u['perks'] and u['focus'] >= 2
        ready = not gun or u['loaded'] or quick
        mode = 'aimed' if gun and 'aim' in u['perks'] and u['focus'] >= 1 else 'shot'
        best = None
        for c in sorted(cells):
            danger = u.get('care', 0) * self.threat(u, c) if u.get('care') else 0
            near = min(distance(c, e['at']) for e in foes)
            options = [(-danger - near * (3 if not gun else 1), None)]
            if ready:
                for i, e in enumerate(foes):
                    p = self.hit(u, c, e, e['at'], mode)
                    if p:
                        d = self.power(u, e)
                        gain = p / 100 * (min(d, e['hp']) + 15 * (d >= e['hp']))
                        options.append((gain - danger, i))
            value, target = max(options, key=lambda o: o[0])
            if best is None or value > best[0]:
                best = value, c, target
        _, u['at'], target = best
        if target is None:
            if gun and u['loaded'] < COMBAT['weapons'][u['weapon']]['capacity'] and u['spare']:
                self.reload(u)
            return
        if gun and not u['loaded']:
            self.reload(u)
            u['focus'] -= 2
        if mode == 'aimed':
            u['focus'] -= 1
        self.attack(u, foes[target], mode)
        if 'hip' in u['perks'] and u['weapon'] == 'revolver' and u['focus'] >= 3 and u['loaded']:
            left = [e for e in self.others(u) if self.hit(u, u['at'], e, e['at'], 'hip') >= 40]
            if left:
                u['focus'] -= 3
                self.attack(u, max(left, key=lambda e: self.hit(u, u['at'], e, e['at'], 'hip')), 'hip')

    def reload(self, u):
        n = min(COMBAT['weapons'][u['weapon']]['capacity'] - u['loaded'], u['spare'])
        u['loaded'] += n
        u['spare'] -= n

    def run(self, limit=60):
        while self.up('us') and self.up('foe') and self.round < limit:
            self.round += 1
            for at, when in [f for f in self.fuses if f[1] <= self.round]:
                self.fuses.remove((at, when))
                for v in self.up():
                    if distance(v['at'], at) <= 1:
                        self.hurt(v, 25 if v['at'] == at else 10)
            queue = sorted((u for u in self.units if not u['gone']),
                           key=lambda u: (self.round > 1 or u['side'] != self.first, -u['initiative']))
            for u in queue:
                if not (self.up('us') and self.up('foe')):
                    break
                if u['gone']:
                    continue
                if not u['down']:
                    self.act(u)
                self.tick(u)
        ours = [u for u in self.units if u['side'] == 'us']
        won = bool(self.up('us')) and not self.up('foe')
        return dict(won=won, draw=self.round >= limit, rounds=self.round,
                    falls=sum(u['falls'] for u in ours),
                    dead=sum(bool(u.get('dead')) for u in ours) if won else len(ours),
                    health=sum(max(0, u['hp']) for u in ours) / sum(u['health'] for u in ours))


def trial(party, foes, runs=300, ambush=False, tier=0):
    x = [Battle([dict(p) for p in party], [foe(k, tier) for k in foes], seed, ambush).run() for seed in range(runs)]
    mean = lambda key: sum(r[key] for r in x) / runs
    return {k: mean(k) for k in ('won', 'draw', 'rounds', 'falls', 'dead', 'health')}


def main():
    novice, trapper = fighter(), fighter('trapper')
    armed = dict(rank=6, armor=2, quality='fine')
    squads = {
        'Один новичок': ([novice], 0, (['robber'], ['bandit'], ['bandit', 'robber'], ['wolf', 'wolf'], ['bear'])),
        'Два новичка': ([novice, trapper], 0, (['bandit'] * 2, ['bandit', 'bandit', 'robber'], ['bandit', 'marksman'],
                                              ['bandit', 'leader'], ['bear'])),
        'Двое III ранга': ([fighter(rank=3), fighter('trapper', 3)], 0,
                           (['bandit', 'bandit', 'marksman'], ['bandit', 'bandit', 'leader'])),
        'Трое IV ранга': ([fighter(b, 4, armor=1) for b in ('soldier', 'trapper', 'drover')], 1,
                          (['cutthroat', 'bandit', 'bandit'], ['bandit', 'bandit', 'marksman', 'leader'])),
        'Четверо VI ранга': ([fighter(b, **armed) for b in ('soldier', 'drover', 'orderly')]
                             + [fighter('trapper', weapon='rifle', **armed)], 2,
                            (['cutthroat', 'dynamiter', 'marksman', 'bruiser', 'leader'],)),
    }
    names = {k: v['name'] for group in ('people', 'animals') for k, v in FOES[group].items()}
    jobs = [(squad, party, tier, foes) for squad, (party, tier, battles) in squads.items() for foes in battles]
    with ProcessPoolExecutor(4) as pool:
        results = [pool.submit(trial, party, foes, 240, tier=tier) for _, party, tier, foes in jobs]
        for (squad, _, _, foes), done in zip(jobs, results):
            r = done.result()
            print(f"{squad}: {', '.join(names[k] for k in foes)} — победа {r['won']:.0%}, "
                  f"падений {r['falls']:.2f}, погибло {r['dead']:.2f}, здоровья осталось {r['health']:.0%}")


if __name__ == '__main__':
    main()
