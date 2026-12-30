"""Everybody carries a gun and a close weapon. What do stuns do to a battle?

Speed comes from mobility alone. A blow spoils the aim of the target and,
when the weapon is blunt, may cost it a turn. Numbers are a proposal.
"""
from concurrent.futures import ProcessPoolExecutor
from random import Random

from battle_trial import COMBAT, FOES, PEOPLE, Battle, aims, band_foes, distance, fighter, pace, refill

GROWTH = ('strength', 'mobility', 'melee', 'mobility', 'endurance', 'strength')
CLOSE = COMBAT['close_combat']
HEAVY_STEP = CLOSE['heavy_strength_damage']  # knives keep the common step
CLUB, STUN_PER_STRENGTH, SHAKEN = COMBAT['model_damage']['club']['standard'], CLOSE['stun_per_strength'], CLOSE['shaken']


def strong(rank):
    f = fighter('brawler', rank)
    s = dict(PEOPLE['backgrounds']['brawler']['stats'])
    for i in range(2 * (rank - 1)):
        s[GROWTH[i % len(GROWTH)]] += 1
    return dict(f, **s, health=75 + 5 * s['endurance'])


class CloseBattle(Battle):
    lock = False  # may the same target lose two turns in a row

    def hit(self, u, start, target, end, mode='shot'):
        p = super().hit(u, start, target, end, mode)
        return max(5, p - SHAKEN) if p and u.get('shaken') and u['weapon'] not in ('knife', 'bite') else p

    def threat(self, u, cell):
        """Shooters also step back from a gunman who carries a club or a machete."""
        total = super().threat(u, cell)
        for e in self.others(u):
            d = distance(e['at'], cell)
            if 'club' in e and e['weapon'] not in ('knife', 'bite') and d <= pace(e) + 1:
                total += max(0, self.blow(e, u) * .75 - self.power(e, u, d) * self.hit(e, e['at'], u, cell) / 100)
        return total

    def stun(self, u, target):
        if 'club' not in u or u.get('cuts') or target.get('steady') and not self.lock:
            return 0
        return max(u.get('stun', 0), STUN_PER_STRENGTH * u['strength'])

    def heavy(self, u):
        return u['club'] + HEAVY_STEP * (u['strength'] - 5)

    def strength_of(self, u):
        return self.heavy(u) if 'club' in u else super().strength_of(u)

    def blow(self, u, target):
        return max(1, self.heavy(u) - target['armor']['blow'])

    def chance(self, u, target):
        m = FOES['melee']
        return max(m['minimum'], min(m['maximum'], m['base'] + m['step'] * (u['melee'] - target['melee'])))

    def attack(self, u, target, mode='shot'):
        """Knives of the enemies spoil the aim as well."""
        before = target['hp']
        super().attack(u, target, mode)
        if u['weapon'] in ('knife', 'bite') and target['hp'] < before:
            target['shaken'] = True

    def plan(self, u, close):
        """Best value of a gunshot or of a blow from any cell in reach."""
        best = (-1e9, None, None)
        foes = self.others(u)
        for c in sorted(self.reachable(u)):
            danger = u.get('care', 0) * self.threat(u, c)
            for e in foes:
                if close:
                    if distance(c, e['at']) != 1:
                        continue
                    p, d = self.chance(u, e), self.blow(u, e)
                    extra = 20 * self.stun(u, e) / 100 + 6 * (e['weapon'] not in ('knife', 'bite'))
                else:
                    p, d, extra = self.hit(u, c, e, e['at'], 'aimed' if aims(u) else 'shot'), self.power(u, e, distance(c, e['at'])), 0
                if p:
                    best = max(best, (p / 100 * (min(d, e['hp']) + 15 * (d >= e['hp']) + extra) - danger, c, id(e)))
        return best

    def act(self, u):
        if u.get('stunned'):
            u.update(stunned=False, steady=True, shaken=False)
            return
        self.move(u)
        u.update(steady=False, shaken=False)

    def move(self, u):
        if 'club' in u:
            blow = self.plan(u, True)
            if blow[1] and blow[0] > self.plan(u, False)[0]:
                refill(u)
                if self.help(u):
                    self.throw(u)
                    return
                target = next(e for e in self.others(u) if id(e) == blow[2])
                u['at'] = blow[1]
                u['focus'] -= COMBAT['action_cost']['strike']
                if self.rng.random() * 100 < self.chance(u, target):
                    target['shaken'] = True
                    if self.rng.random() * 100 < self.stun(u, target):
                        target['stunned'] = True
                    self.hurt(target, self.roll(self.heavy(u), target['armor']['blow']))
                    if u.get('cuts'):
                        self.cut(u, target)
                self.throw(u)
                return
        super().act(u)


CASES = {
    'только револьверы': (0, False, 0, False),
    'у всех ещё дубинка': (0, True, 0, False),
    'один сильный': (1, True, 0, False),
    'двое сильных': (2, True, 0, False),
    'один с перком 60%': (1, True, 60, False),
    'один с перком 90%': (1, True, 90, False),
    'двое с перком 90%': (2, True, 90, False),
    'двое, 90%, без передышки': (2, True, 90, True),
}


def share(chapter, case, band, runs=150):
    big, club, stun, lock = CASES[case]
    rank, won = FOES['chapters'][chapter - 1]['ranks'][0], 0
    for seed in range(runs):
        party = [fighter(b, rank) for b in ('soldier', 'trapper', 'soldier', 'trapper')[:4 - big]]
        party += [dict(strong(rank), stun=stun, care=.4) for _ in range(big)]
        if club:
            party = [dict(p, club=CLUB) for p in party]
        battle = CloseBattle(party, band_foes(chapter, band, Random(f'{chapter}-{band}-{seed}')), seed)
        battle.lock = lock
        won += battle.run()['won']
    return won / runs


def main():
    chapters = (2, 4, 7, 10)
    jobs = [(c, case, band) for band in ('3-4', 'boss') for case in CASES for c in chapters]
    with ProcessPoolExecutor(6) as pool:
        done = list(pool.map(share, *zip(*jobs)))
    for i in range(0, len(jobs), 4):
        print(f'{jobs[i][2]}, {jobs[i][1]}:', *(f'{v:.0%}' for v in done[i:i + 4]))


if __name__ == '__main__':
    main()
