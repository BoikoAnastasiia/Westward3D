"""Does a close fighter pay for a place in the party? Proposal, not agreed rules."""
from concurrent.futures import ProcessPoolExecutor
from random import Random

from battle_trial import FOES, PEOPLE, Battle, band_foes, distance, fighter

GROWTH = ('strength', 'melee', 'endurance', 'melee', 'mobility', 'strength')
RUSH, TIED = 2, 40


def brawler(rank, damage):
    f = fighter('brawler', rank, weapon='knife')
    s = dict(PEOPLE['backgrounds']['brawler']['stats'])
    for i in range(2 * (rank - 1)):
        s[GROWTH[i % len(GROWTH)]] += 1
    return dict(f, **s, health=75 + 5 * s['endurance'], close=damage, care=.3)


class CloseBattle(Battle):
    rules = True

    def power(self, u, target):
        if 'close' not in u:
            return super().power(u, target)
        return max(1, u['close'] + 2 * (u['strength'] - 5) - target['armor']['blow'])

    def reachable(self, u):
        """Two more cells with a close weapon, still five at most."""
        extra = 2 * RUSH if self.rules and 'close' in u else 0
        return super().reachable(dict(u, mobility=u['mobility'] + extra))

    def hit(self, u, start, target, end, mode='shot'):
        p = super().hit(u, start, target, end, mode)
        tied = self.rules and u['weapon'] not in ('knife', 'bite') and any(
            'close' in e and distance(e['at'], start) == 1 for e in self.others(u))
        return max(5, p - TIED) if p and tied else p

    def act(self, u):
        before = len(self.others(u))
        super().act(u)
        if self.rules and 'close' in u and 0 < len(self.others(u)) < before:
            super().act(u)


def share(chapter, close, damage, rules, runs=150):
    rank, won = FOES['chapters'][chapter - 1]['ranks'][0], 0
    for seed in range(runs):
        party = [fighter(b, rank) for b in ('soldier', 'trapper', 'soldier', 'trapper')[:4 - close]]
        party += [brawler(rank, damage) for _ in range(close)]
        battle = CloseBattle(party, band_foes(chapter, '3-4', Random(f'{chapter}-3-4-{seed}')), seed)
        battle.rules = rules
        won += battle.run()['won']
    return won / runs


def main():
    cases = ((0, 0, False), (1, 40, False), (1, 40, True), (2, 40, True))
    jobs = [(c, *case) for c in (2, 4, 7, 10) for case in cases]
    with ProcessPoolExecutor(4) as pool:
        done = list(pool.map(share, *zip(*jobs)))
    print('Глава: четыре стрелка, один вблизи по старым правилам, один по новым, двое по новым')
    for i in range(0, len(jobs), len(cases)):
        print(jobs[i][0], *(f'{v:.0%}' for v in done[i:i + len(cases)]))


if __name__ == '__main__':
    main()
