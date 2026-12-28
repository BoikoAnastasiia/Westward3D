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

    def test_twins_are_even(self):
        won = 0
        for seed in range(200):
            won += battle.Battle([battle.fighter()], [dict(battle.fighter(), name='twin')], seed).run()['won']
        self.assertTrue(75 < won < 125, won)

    def test_letter_is_honest(self):
        for order in battle.FOES['orders']:
            run = lambda party: battle.trial(party, order['foes'], 60, rank=order['rank'])['won']
            asked = run(battle.squad(order))
            self.assertGreater(asked, .65, order['name'])
            self.assertLess(run(battle.squad(order, order['people'] - 1)), asked, order['name'])
            if order['asks'] > 1:
                self.assertLess(run(battle.squad(order, outfit=(1,))), asked, order['name'])

    def test_foes_are_built_like_us(self):
        limits = battle.PEOPLE['limits']
        for seed in range(300):
            e = battle.foe('bandit', 1 + seed % 7, battle.Random(seed))
            stats = [e[k] for k in ('strength', 'endurance', 'initiative', 'shoot', 'melee', 'mobility')]
            self.assertEqual(sum(stats), limits['novice_total'] + limits['points_per_rank'] * (e['rank'] - 1))
            self.assertTrue(all(2 <= v <= 10 for v in stats))
            self.assertLessEqual(abs(e['outfit'][0] - e['rank']), 1)
            self.assertLessEqual(len(e['outfit'][1]), 3)

    def test_foes_do_not_depend_on_the_party(self):
        self.assertEqual(battle.foe('leader', 3, battle.Random(5)), battle.foe('leader', 3, battle.Random(5)))
        self.assertEqual(battle.foe('wolf', 7), battle.foe('wolf', 1))

    def test_outfit_upgrades(self):
        plain, leather = battle.armor(2), battle.armor(2, ('blow', 'blow'))
        self.assertEqual(leather['blow'] - plain['blow'], 6)
        self.assertEqual(leather['bullet'], plain['bullet'])
        with self.assertRaises(ValueError):
            battle.armor(1, ('fire',) * 4)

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
