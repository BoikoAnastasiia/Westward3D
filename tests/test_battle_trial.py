import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / 'source'))
import battle_trial as battle


class BattleTrial(unittest.TestCase):
    def won(self, party, foes, **k):
        return battle.trial(party, foes, 80, **k)['won']

    def test_same_seed_same_battle(self):
        run = lambda: battle.Battle([battle.fighter()], [battle.foe('bandit')], 7).run()
        self.assertEqual(run(), run())

    def test_novice_alone(self):
        self.assertGreater(self.won([battle.fighter()], ['bandit']), .85)
        self.assertLess(self.won([battle.fighter()], ['bandit', 'robber']), .8)
        self.assertLess(self.won([battle.fighter()], ['bear']), .2)

    def test_second_fighter_matters(self):
        pair = [battle.fighter(), battle.fighter('trapper')]
        self.assertGreater(self.won(pair, ['bandit', 'robber']), .95)
        self.assertGreater(self.won(pair, ['bear']), .8)

    def test_letter_is_honest(self):
        for order in battle.FOES['orders']:
            run = lambda party: battle.trial(party, order['foes'], 60, tier=order['tier'])['won']
            asked = run(battle.squad(order))
            self.assertGreater(asked, .75, order['name'])
            self.assertLess(run(battle.squad(order, order['people'] - 1)), asked, order['name'])
            if order['rank'] > 1:
                self.assertLess(run(battle.squad(order, rank=1)), asked, order['name'])

    def test_tiers(self):
        low, high = battle.foe('bandit'), battle.foe('bandit', 2)
        self.assertGreater(high['health'], low['health'])
        self.assertGreater(high['shoot'], low['shoot'])
        self.assertEqual((low['quality'], high['quality']), ('crude', 'fine'))
        self.assertEqual(battle.foe('wolf', 2), battle.foe('wolf'))

    def test_everyone_has_valid_stats(self):
        for tier in range(3):
            for kind, record in battle.FOES['people'].items():
                for key in ('strength', 'initiative', 'shoot', 'melee', 'mobility'):
                    self.assertTrue(1 <= battle.foe(kind, tier)[key] <= 10, (kind, key))

    def test_rock_blocks_and_cover_helps(self):
        b = battle.Battle([battle.fighter()], [battle.foe('bandit')], 1)
        u, e = b.units
        b.cover = {}
        u['at'], e['at'] = (0, 0), (4, 0)
        clear = b.hit(u, u['at'], e, e['at'])
        b.cover = {(3, 0): 'low'}
        self.assertEqual(clear - b.hit(u, u['at'], e, e['at']), 20)
        b.cover = {(2, 0): 'rock'}
        self.assertEqual(b.hit(u, u['at'], e, e['at']), 0)


if __name__ == '__main__':
    unittest.main()
