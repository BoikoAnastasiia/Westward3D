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
OUTFIT = json.loads((DATA / 'outfit.json').read_text(encoding='utf-8'))
HEAL = COMBAT['healing']
BANDAGE = HEAL['bandage_percent'][0]
ROLL = COMBAT['damage_roll']
MODELS, PARTS, THROW = COMBAT['model_damage'], COMBAT['weapon_parts'], COMBAT['throwing_knife']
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


TOP = len(PEOPLE['limits']['rank_xp'])


def damage_range(average):
    """What the card shows, before the outfit of the target."""
    s = ROLL['spread_percent']
    return (average * (100 - s) + 50) // 100, (average * (100 + s) + 50) // 100


COST, SKILL = COMBAT['action_cost'], COMBAT['skill_cost']


def focus_gain(initiative):
    """Points for one turn. Everything but walking is paid from them."""
    f = COMBAT['focus']
    return f['base'] + sum(initiative >= i for i in f['more_from_initiative'])


def focus_pool(initiative):
    return focus_gain(initiative) + COMBAT['focus']['carry']


def refill(u):
    u['exposed'] = False
    u['focus'] = min(u['focus'], COMBAT['focus']['carry']) + focus_gain(u['initiative'])


def one_more(wounds):
    """Each wound or dose runs its own three turns, a new one over the limit replaces the oldest."""
    w = FOES['wound']
    return sorted(wounds + [w['turns']])[-w['most_wounds']:]


def cover_loss(damage, weapon, made_of):
    """Wood takes the full blow and twice as much from an axe, stone a quarter unless hit by a maul."""
    r = COMBAT['cover_damage']
    if made_of == 'stone':
        return damage * r['maul_stone_percent' if weapon == 'maul' else 'stone_percent'] // 100
    return damage * r['axe_wood_percent'] // 100 if weapon == 'axe' and made_of == 'wood' else damage


def aims(u):
    """Only the listed weapons give the aimed shot."""
    return 'aim' in u['perks'] and u['weapon'] in COMBAT['weapon_skills']['aimed_shot']


def pace(u):
    """Cells a turn. An arrow pins for one turn, a lost leg cripples a small animal for good."""
    if u.get('pinned') or u.get('crippled'):
        return 0
    return int(steps(u['mobility']) * (COMBAT['weapon_skills']['machete']['speed_percent'] / 100) ** u.get('legs_lost', 0))


def bleeding(u):
    """Every open wound takes a share of full health, poison takes a fixed number."""
    return round(u['health'] * len(u['bleed']) * FOES['wound']['bleed_percent'] / 100)


def steps(mobility):
    return min(5, 2 + (mobility - 1) // 2)


def armor(level, upgrades=()):
    """Damage an outfit takes off by source, plus percent points off bleeding. Silk stops only bullets."""
    kinds = OUTFIT['kinds']
    if len(set(upgrades)) != len(upgrades):
        raise ValueError('Каждое улучшение ставим один раз')
    tough, silk = 'tough' in upgrades, kinds['tough']['silk']
    base = OUTFIT['armor_by_level'][level - 1] + tough * kinds['tough']['less']
    return dict(bullet=base + (tough and level >= silk['from_level']) * silk['bullet_less'], blow=base,
                fire=base + upgrades.count('guard') * kinds['guard']['less'],
                bleed=upgrades.count('guard') * kinds['guard']['chance_less'])


def vials(level, upgrades=()):
    """How many small bottles fit on the belt of this outfit. Medicine has its own pocket."""
    return OUTFIT['belt']['vials_by_level'][level - 1] + OUTFIT['kinds']['pouch']['vials'] * ('pouch' in upgrades)


def fighter(background='soldier', rank=1, weapon='revolver', quality=None, outfit=None):
    """A hired gun of the given rank. Two points a rank go round GROWTH."""
    if outfit and outfit[0] > rank + OUTFIT['above_rank_max']:
        raise ValueError('Одежда не по рангу')
    s = dict(PEOPLE['backgrounds'][background]['stats'])
    for i in range(2 * (rank - 1)):
        s[GROWTH[i % len(GROWTH)]] += 1
    return dict(s, name=background, health=75 + 5 * s['endurance'], weapon=weapon,
                quality=quality or gun_quality(rank), armor=armor(*(outfit or (rank,))),
                care=0.7, medicine='bandage', perks={p for r, p in PERKS if rank >= r})


def gun_quality(rank):
    return [q for q, r in FOES['quality_from_rank'].items() if rank >= r][-1]


def shifted(value, percent, rng):
    """The value itself or a neighbour, inside the common scale of ranks."""
    step = rng.choices([int(k) for k in percent], list(percent.values()))[0]
    return max(1, min(TOP, value + step))


def foe(kind, rank=1, rng=None):
    """People are rolled like hired guns: rank, stats, outfit. Animals have no rank."""
    if kind in FOES['animals']:
        return dict(FOES['animals'][kind], name=kind, weapon='bite', armor=armor(1))
    rng = rng or Random(0)
    record, limits = FOES['people'][kind], PEOPLE['limits']
    low, high = limits['novice_stat']
    stats = dict.fromkeys(record['likes'], low)
    for points, cap in ((limits['novice_total'] - low * len(stats), high),
                        (limits['points_per_rank'] * (rank - 1), 10)):
        for _ in range(points):
            free = [k for k in stats if stats[k] < cap]
            key = rng.choices(free, [record['likes'][k] + .3 for k in free])[0]
            stats[key] += 1
    o = FOES['outfit']
    outfit = (shifted(rank, o['level_shift_percent'], rng),
              tuple(rng.sample(list(OUTFIT['kinds']), k=rng.choices(range(OUTFIT['upgrades'] + 1), o['upgrade_percent'])[0])))
    meds = FOES['medicine_percent']
    return dict(record, **stats, medicine=rng.choices(list(meds), list(meds.values()))[0], name=kind, rank=rank, outfit=outfit, armor=armor(*outfit),
                health=75 + 5 * stats['endurance'], quality=gun_quality(rank),
                perks={p for r, p in PERKS if rank >= r})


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
        self.worn, self.broken = {}, 0
        self.units, self.fuses = [], []
        for side, group, columns in (('us', party, (0, 1)), ('foe', foes, (FOES['ambush_distance'], FOES['ambush_distance'] + 1) if ambush else (self.w - 2, self.w - 1))):
            free = [(x, y) for x in columns for y in range(2, self.h - 2) if (x, y) not in self.cover]
            for u, at in zip(group, self.rng.sample(free, len(group))):
                gun = COMBAT['weapons'].get(u['weapon'], {})
                self.units.append(dict(u, side=side, at=at, hp=u['health'], loaded=gun.get('capacity', 0),
                                       spare=12, focus=0, marks=3, bleed=[], poison=[], down=False, gone=False,
                                       falls=0, perks=u.get('perks', set())))
        self.round = 0

    def up(self, side=None):
        return [u for u in self.units if not u['down'] and not u['gone'] and side in (None, u['side'])]

    def others(self, u):
        return [e for e in self.up() if e['side'] != u['side']]

    def reachable(self, u, reach=None):
        reach = pace(u) if reach is None else reach
        busy = {v['at'] for v in self.units if not v['gone'] and v is not u} | set(self.cover)
        seen, edge = {u['at']}, [u['at']]
        for _ in range(reach):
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
        p = self.aim(u, start, target, end, mode)
        return COMBAT['mark']['hit_percent'] if p and target.get('marked') == u['side'] and u['weapon'] not in ('knife', 'bite') else p

    def aim(self, u, start, target, end, mode):
        d = distance(start, end)
        if d == 1 and target.get('prey'):
            return FOES['prey_close_percent']
        if u['weapon'] in ('knife', 'bite'):
            m = FOES['melee']
            blade = COMBAT['aim']['quality'][u.get('quality', 'standard')] + PARTS['aim'] * ('aim' in u.get('parts', ())) if u['weapon'] == 'knife' else 0
            pack = 0
            if 'pack' in u.get('skills', ()):
                pack = FOES['animal_skills']['pack_hit'] * sum(distance(v['at'], end) == 1 for v in self.up(u['side']) if v is not u)
            small = COMBAT['aim']['small_target'] * ('small' in target.get('skills', ()))
            return max(m['minimum'], min(m['maximum'], m['base'] + blade + pack - small + m['step'] * (u['melee'] - target['melee']))) if d == 1 else 0
        path = line(start, end)
        bodies = {v['at'] for v in self.units if not v['gone'] and v is not u and v is not target and not v['down']}
        if any(self.cover.get(c) == 'rock' or c in bodies for c in path):
            return 0
        cover = self.cover.get(path[-1], 'open') if path else 'open'
        if target.get('exposed'):
            cover = 'open'
        p = chance(COMBAT, u['weapon'], d, mode, u['shoot'], u.get('quality', 'standard'), cover, small='small' in target.get('skills', ()), dodge=target.get('dodge', 0)) or 0
        if p and 'aim' in u.get('parts', ()):
            p = min(99, p + PARTS['aim'])
        if p and u.get('stinks'):
            p = max(1, p - FOES['animal_skills']['stink_aim_less'])
        if p and u.get('drunk'):
            p = max(1, p - HEAL['whiskey']['aim_less'])
        return max(1, p - COMBAT['weapon_skills']['machete']['leader_aim_less']) if p and u.get('arms_lost') else p

    def raw(self, u, d=3):
        """Average damage before the outfit. Only buckshot depends on the distance."""
        if u['weapon'] == 'bite':
            return self.bite(u)
        raw = MODELS[u['weapon']][u.get('quality', 'standard')]
        raw += PARTS['damage'] * ('damage' in u.get('parts', ()))
        spread = COMBAT['weapons'].get(u['weapon'], {}).get('damage_percent')
        if spread:
            raw = (raw * spread[min(d, len(spread)) - 1] + 50) // 100
        if u['weapon'] in ('knife', 'bow'):
            step = COMBAT['weapons'][u['weapon']].get('strength_damage', COMBAT['strength']['damage_step'])
            raw += step * (u['strength'] - 5)
        return raw

    def bite(self, u):
        r, skills = FOES['animal_skills'], u.get('skills', ())
        raw = u['bite']
        if 'pack' in skills and 'leads' not in skills:
            raw += r['leader_bite'] * any('leads' in v.get('skills', ()) for v in self.up(u['side']))
        if 'rage' in skills and u['hp'] * 100 < u['health'] * r['rage_below_percent']:
            raw = raw * r['rage_bite_percent'] // 100
        return raw * r['charge_bite_percent'] // 100 if u.get('charging') else raw

    def pounce(self, u):
        """Out of the bushes to the loneliest one, a bite, then back with the cells that are left."""
        def alone(e):
            return min((distance(e['at'], v['at']) for v in self.up(e['side']) if v is not e), default=99)
        for e in sorted(self.others(u), key=alone, reverse=True):
            for used in range(pace(u) + 1):
                near = [c for c in self.reachable(u, used) if distance(c, e['at']) == 1]
                if near:
                    left = pace(u) - used
                    u['at'] = min(near, key=lambda c: self.threat(u, c))
                    self.attack(u, e)
                    u['at'] = min(sorted(self.reachable(u, left)), key=lambda c: self.threat(u, c))
                    return True
        return False

    def power(self, u, target, d=None):
        return max(1, self.raw(u, d or distance(u['at'], target['at'])) - target['armor']['blow' if u['weapon'] in ('knife', 'bite') else 'bullet'])

    def roll(self, average, less):
        """A die for the damage, then the outfit."""
        return max(1, self.rng.randint(*damage_range(average)) - less)

    def threat(self, u, cell):
        total = sum(40 for at, _ in self.fuses if distance(cell, at) <= 1)
        for e in self.others(u):
            if e['weapon'] in ('knife', 'bite'):
                reach = pace(e) + 1
                total += self.power(e, u) * .75 * (distance(e['at'], cell) <= reach)
            else:
                total += self.power(e, u, distance(e['at'], cell)) * self.hit(e, e['at'], u, cell) / 100
        return total

    def hurt(self, target, amount, bleeding=False):
        soaked = min(target.get('extra', 0), amount)
        if soaked:
            target['extra'] -= soaked
        target['hp'] -= amount - soaked
        if bleeding:
            target['bleed'] = one_more(target['bleed'])
        if target['hp'] <= 0 and not target['down']:
            target['down'], target['falls'] = True, target['falls'] + 1
            if target['side'] == 'foe':
                target['gone'] = True
                if target.get('leader') and self.rng.random() * 100 < FOES['leader_flee_percent']:
                    for e in self.up('foe'):
                        e['gone'] = e['fled'] = True

    def attack(self, u, target, mode='shot'):
        p = self.hit(u, u['at'], target, target['at'], mode)
        if COMBAT['weapons'].get(u['weapon'], {}).get('reload', u['weapon'] not in ('knife', 'bite')):
            u['loaded'] -= 1
        if self.rng.random() * 100 < p:
            bleeds = u['weapon'] in BLEEDS and self.rng.random() * 100 >= target['armor']['bleed']
            close = u['weapon'] in ('knife', 'bite')
            raw = self.raw(u, distance(u['at'], target['at']))
            if target.get('marked') == u['side'] and u['weapon'] not in ('knife', 'bite'):
                target['marked'] = None
                raw = raw * COMBAT['mark']['damage_percent'] // 100
            self.hurt(target, self.roll(raw, target['armor']['blow' if close else 'bullet']), bleeds)
            if u.get('cuts'):
                self.cut(u, target)
            self.gun_skill(u, target)
            skills = u.get('skills', ())
            if 'poison' in skills:
                target['poison'] = one_more(target['poison'])
            if 'stink' in skills:
                target['stinks'] = FOES['animal_skills']['stink_turns']
            if close and 'spines' in target.get('skills', ()):
                self.hurt(u, FOES['animal_skills']['spines_damage'])
            if 'grab' in skills:
                target['pinned'] = True
            if u.get('charging'):
                target['prone'] = True
            if u.get('coated'):
                target['poison'] = one_more(target['poison'])
                u['coated'] = False
        else:
            self.wear(u, target)
        if u['weapon'] == 'bow':
            u['coated'] = False

    def wear(self, u, target):
        """A shot that misses somebody behind cover always lands in that cover."""
        path = line(u['at'], target['at'])
        kind = self.cover.get(path[-1]) if path else None
        if not COMBAT['cover_damage']['misses_hit_cover'] or u['weapon'] in ('knife', 'bite') or kind not in ('low', 'high') or target.get('exposed'):
            return
        cell, what = path[-1], COMBAT['cover_kinds']['crate' if kind == 'low' else 'stack']
        damage = self.roll(self.raw(u, distance(u['at'], cell)), 0)
        self.worn[cell] = self.worn.get(cell, 0) + cover_loss(damage, u['weapon'], what['made_of'])
        if self.worn[cell] >= what['strength']:
            del self.cover[cell]
            self.broken += 1

    def gun_skill(self, u, target):
        """Buckshot may finish a neighbour at once, an arrow may pin the target. A leader never dies at once."""
        rules = COMBAT['weapon_skills']
        if target['down'] or target['gone']:
            return
        if u['weapon'] == 'shotgun' and distance(u['at'], target['at']) == 1 and not target.get('leader'):
            r = rules['shotgun']
            weak = target['hp'] * 100 < target['health'] * r['weak_below_percent']
            if self.rng.random() * 100 < r['kill_weak_percent' if weak else 'kill_percent']:
                self.hurt(target, target['hp'] + target.get('extra', 0))
        if u['weapon'] == 'bow' and self.rng.random() * 100 < rules['bow']['pin_percent']:
            target['pinned'] = True

    def cut(self, u, target):
        """A machete takes an arm. The same rule for both sides, a second lost arm is death for good."""
        r = COMBAT['weapon_skills']['machete']
        if target['name'] in r['no_limbs'] or target['gone'] or target['down'] or self.rng.random() * 100 >= r['cut_percent']:
            return False
        target['bleed'] = one_more(target['bleed'])
        if target['weapon'] == 'bite':
            if target['name'] in r['big_animals']:
                target['legs_lost'] = min(r['most_limbs'], target.get('legs_lost', 0) + 1)
            else:
                target['crippled'] = True
        elif target.get('leader'):
            if target.get('arms_lost'):
                self.hurt(target, self.roll(self.strength_of(u) * r['leader_damage_percent'] // 100 - self.strength_of(u), 0))
            target['arms_lost'] = 1
        elif target.get('one_arm'):
            target.update(hp=0, down=True, gone=True, dead=True, falls=target['falls'] + 1)
        else:
            target['one_arm'] = True
            if target['weapon'] != 'knife':
                target.update(weapon='knife', coated=False)
        return True

    def strength_of(self, u):
        return self.raw(u, 1)

    def tick(self, u):
        """Bleeding and poison at the end of the own turn. A fallen fighter bleeds on and loses a mark instead."""
        if u.get('chewing') and not u['down'] and not u['gone']:
            u['chewing'] -= 1
            u['hp'] = min(u['health'], u['hp'] + u['health'] * u['chew_percent'] / 100)
        u['pinned'] = False
        u['stinks'] = max(0, u.get('stinks', 0) - 1)
        if u.get('drunk'):
            u['drunk'] -= 1
            if not u['drunk']:
                u['extra'] = 0
        if u['bleed'] and not u['gone']:
            if u['down']:
                u['marks'] -= 1
                u['gone'] = u['dead'] = u['marks'] <= 0
            else:
                blood = bleeding(u)
                u['bleed'] = [n - 1 for n in u['bleed'] if n > 1]
                self.hurt(u, blood)
        if u['poison'] and not u['gone']:
            dose = len(u['poison']) * FOES['wound']['poison']
            u['poison'] = [n - 1 for n in u['poison'] if n > 1]
            if not u['down']:
                self.hurt(u, dose)

    def help(self, u):
        """True when medicine took most of the turn. The root and whiskey still leave a shot."""
        kind = u.get('medicine')
        if kind == 'root' and u['hp'] <= .7 * u['health'] and u['focus'] >= COST['root']:
            u.update(medicine=None, chewing=HEAL['root_turns'][0], chew_percent=HEAL['root_percent'], focus=u['focus'] - COST['root'])
        if kind == 'brew' and u['hp'] <= .5 * u['health']:
            u.update(medicine=None, chewing=HEAL['brew_turns'], chew_percent=HEAL['brew_percent'], focus=u['focus'] - COST['brew'])
            return True
        if kind == 'whiskey' and u['focus'] >= COST['whiskey'] and self.threat(u, u['at']) > 0:
            w = HEAL['whiskey']
            u.update(medicine=None, drunk=w['turns'], extra=u['health'] * w['extra_percent'] / 100, focus=u['focus'] - COST['whiskey'])
        if kind == 'bandage':
            cells = self.reachable(u)
            for v in self.units:
                if v['side'] == u['side'] and v['down'] and not v['gone'] and v['bleed'] and v['marks'] <= 2:
                    near = [c for c in cells if distance(c, v['at']) == 1]
                    if near:
                        u['at'] = min(near, key=lambda c: self.threat(u, c))
                        v.update(down=False, hp=v['health'] * BANDAGE / 100, bleed=[])
                        u.update(medicine=None, focus=u['focus'] - COST['bandage'])
                        return True
        balms = {f'balm_{i}': n for i, n in enumerate(HEAL['balm_health'], 1)}
        gain = u['health'] * BANDAGE / 100 if kind == 'bandage' else balms.get(kind)
        if gain and u['hp'] <= .4 * u['health']:
            u.update(hp=min(u['health'], u['hp'] + gain), medicine=None, bleed=[] if kind == 'bandage' else u['bleed'],
                     focus=u['focus'] - COST['bandage' if kind == 'bandage' else 'balm'])
            return True
        return False

    def act(self, u):
        if u.get('stunned'):
            u.update(stunned=False, steady=True)
            return
        u['steady'] = False
        refill(u)
        if u.get('prone'):
            u.update(prone=False, focus=u['focus'] - FOES['animal_skills']['charge_focus_less'])
        if 'pounce' in u.get('skills', ()) and self.pounce(u):
            return
        if self.help(u):
            self.throw(u)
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
        if u.get('dynamite') and self.round > 1 and u['focus'] >= COST['bomb']:
            spots = [e['at'] for e in foes if distance(u['at'], e['at']) <= 4]
            if spots:
                u.update(dynamite=u['dynamite'] - 1, focus=u['focus'] - COST['bomb'])
                self.fuses.append((self.rng.choice(spots), self.round + 1))
                return
        gun = u['weapon'] not in ('knife', 'bite')
        load = SKILL['fast_reload'] if 'fast_reload' in u['perks'] else COST['reload']
        attack = COST.get('shot_' + u['weapon'], COST['shot']) if gun else COST['knife_strike']
        needed = attack + load * (gun and not u['loaded'])
        ready = u['focus'] >= needed
        mode = 'aimed' if gun and aims(u) and u['focus'] >= needed + SKILL['aim'] else 'shot'
        # An archer steps out to shoot and stays in the open until the next own turn.
        steps_out = ready and COMBAT['weapons'].get(u['weapon'], {}).get('leaves_cover', False)
        u['exposed'] = steps_out
        best = None
        for c in sorted(cells):
            danger = u.get('care', 0) * self.threat(u, c) if u.get('care') else 0
            near = min(distance(c, e['at']) for e in foes)
            options = [(-danger - near * (3 if not gun else 1), None)]
            if ready:
                for i, e in enumerate(foes):
                    p = self.hit(u, c, e, e['at'], mode)
                    if p:
                        d = self.power(u, e, distance(c, e['at']))
                        gain = p / 100 * (min(d, e['hp']) + 15 * (d >= e['hp']))
                        options.append((gain - danger, i))
            value, target = max(options, key=lambda o: o[0])
            if best is None or value > best[0]:
                best = value, c, target
        start = u['at']
        _, u['at'], target = best
        u['charging'] = 'charge' in u.get('skills', ()) and distance(start, u['at']) >= FOES['animal_skills']['charge_cells']
        u['exposed'] = steps_out and target is not None
        if target is None:
            if gun and u['loaded'] < COMBAT['weapons'][u['weapon']]['capacity'] and u['spare'] and u['focus'] >= load:
                self.reload(u, load)
            self.throw(u)
            return
        e = foes[target]
        if 'mark' in u['perks'] and gun and u['loaded'] and e.get('marked') != u['side'] and self.hit(u, u['at'], e, e['at'], mode) <= 65 and u['focus'] >= SKILL['mark']:
            e['marked'] = u['side']
            u['focus'] -= SKILL['mark']
            self.throw(u)
            return
        if self.spray(u, e, mode):
            self.throw(u)
            return
        if gun and not u['loaded']:
            self.reload(u, load)
        if u.get('vials') and u['weapon'] in ('knife', 'bow') and not u.get('coated') and u['focus'] >= attack + SKILL['poison']:
            u.update(vials=u['vials'] - 1, coated=True, focus=u['focus'] - SKILL['poison'])
            mode = 'shot'
        u['focus'] -= attack + SKILL['aim'] * (mode == 'aimed')
        self.attack(u, e, mode)
        if gun and not u['loaded'] and u['spare'] and u['focus'] >= load:
            self.reload(u, load)
        if 'hip' in u['perks'] and u['weapon'] == 'revolver' and u['focus'] >= SKILL['hip'] and u['loaded']:
            left = [e for e in self.others(u) if self.hit(u, u['at'], e, e['at'], 'hip') >= 40]
            if left:
                u['focus'] -= SKILL['hip']
                self.attack(u, max(left, key=lambda e: self.hit(u, u['at'], e, e['at'], 'hip')), 'hip')
        self.throw(u)

    def spray(self, u, target, mode):
        """Shots at random from cover, when they promise more than one good shot."""
        rule = COMBAT['random_fire']
        if 'random_fire' not in u['perks'] or u['weapon'] != rule['weapon'] or u['loaded'] < rule['shots'] or u['focus'] < SKILL['random_fire']:
            return False
        seen = [e for e in self.others(u) if self.hit(u, u['at'], e, e['at'], rule['mode'])]
        blind = rule['shots'] * sum(self.hit(u, u['at'], e, e['at'], rule['mode']) * self.power(u, e) for e in seen) / max(1, len(seen))
        if blind <= self.hit(u, u['at'], target, target['at'], mode) * self.power(u, target):
            return False
        u['focus'] -= SKILL['random_fire']
        for _ in range(rule['shots']):
            seen = [e for e in self.others(u) if self.hit(u, u['at'], e, e['at'], rule['mode'])]
            if seen:
                self.attack(u, self.rng.choice(seen), rule['mode'])
            else:
                u['loaded'] -= 1
        return True

    def throw(self, u):
        """A knife or a bottle is cheap enough to add to a shot. Knives run out, bottles do not."""
        if 'throw' in u['perks'] and u.get('thrown', 0) < THROW['carried']:
            thing, cost = THROW, SKILL['throw_knife']
        elif 'bottle' in u['perks']:
            thing, cost = COMBAT['thrown_bottle'], SKILL['throw_bottle']
        else:
            return
        if u['focus'] < cost:
            return
        spot = dict(u, weapon='revolver', parts=())
        near = [(self.hit(spot, u['at'], e, e['at']), e) for e in self.others(u) if distance(u['at'], e['at']) <= thing['range']]
        near = [(p, e) for p, e in near if p]
        if near:
            p, e = max(near, key=lambda x: x[0])
            u['focus'] -= cost
            u['thrown'] = u.get('thrown', 0) + (thing is THROW)
            if self.rng.random() * 100 < p:
                self.hurt(e, self.roll(thing['damage'], e['armor']['blow']))
                if not e.get('steady') and self.rng.random() * 100 < thing.get('stun_percent', 0):
                    e['stunned'] = True

    def reload(self, u, cost):
        u['focus'] -= cost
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
                        self.hurt(v, max(1, v['health'] * FOES['dynamite_health_percent'][v['at'] != at] / 100 - v['armor']['fire']))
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


def band_foes(chapter, band, rng):
    """Who really waits behind a letter that only promises a range."""
    low, high = FOES['chapters'][chapter - 1]['ranks']
    b = FOES['bands'][band]
    fewer = FOES['chapters'][chapter - 1].get('fewer_percent', 50)
    count = b['foes'][0 if rng.random() * 100 < fewer else 1]
    kinds = [k for k, c in FOES['from_chapter'].items() if chapter >= c]
    picked = rng.choices(kinds, [FOES['kind_weight'][k] for k in kinds], k=count)
    foes = [foe(k, rng.randint(low, high), rng) for k in picked]
    if b.get('leader'):
        # Only novices live in the first chapter, the leader included.
        bonus = FOES['people']['leader']['rank_bonus'] if chapter > 1 else 0
        foes.append(foe('leader', min(TOP, high + bonus), rng))
    return foes


def summary(results):
    mean = lambda key: sum(r[key] for r in results) / len(results)
    return {k: mean(k) for k in ('won', 'draw', 'rounds', 'falls', 'dead', 'health')}


def trial(party, foes, runs=300, ambush=False, rank=1):
    x = []
    for seed in range(runs):
        rng = Random(f'foes-{seed}')
        x.append(Battle([dict(p) for p in party], [foe(k, rank, rng) for k in foes], seed, ambush).run())
    return summary(x)


def chapter_trial(chapter, band, people, runs=120, rank=None, outfit=None):
    """Our people have the lower rank of the chapter unless told otherwise."""
    rank = rank or FOES['chapters'][chapter - 1]['ranks'][0]
    names = ('soldier', 'trapper', 'drover', 'orderly')[:people]
    x = []
    for seed in range(runs):
        party = [fighter(b, rank, outfit=outfit) for b in names]
        x.append(Battle(party, band_foes(chapter, band, Random(f'{chapter}-{band}-{seed}')), seed).run())
    return summary(x)


def main():
    jobs = [(c, b, n) for c in (1, 2, 4, 6, 8, 10) for b in FOES['bands'] for n in (1, 2, 3, 4)]
    with ProcessPoolExecutor(4) as pool:
        done = [pool.submit(chapter_trial, *job) for job in jobs]
        for k in range(0, len(jobs), 4):
            c, b, _ = jobs[k]
            print(f'Глава {c}, {b}:', ', '.join(f"{jobs[k + i][2]} чел. {done[k + i].result()['won']:.0%}" for i in range(4)))


if __name__ == '__main__':
    main()
