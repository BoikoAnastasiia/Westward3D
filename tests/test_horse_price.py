from pathlib import Path
import importlib.util
import json
import random
import unittest

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('horse_price', ROOT / 'source/horse_price.py')
h = importlib.util.module_from_spec(spec)
spec.loader.exec_module(h)
BREEDS = h.DATA['breeds']
FULL = (h.DATA['max_step'],) * 3


class HorsePriceTest(unittest.TestCase):
    def test_five_breeds_from_cheap_to_dear(self):
        prices = [h.price(b) for b in BREEDS.values()]
        self.assertEqual(len(prices), 5)
        self.assertEqual(prices, sorted(set(prices)))

    def test_strong_is_slow_and_fast_is_weak(self):
        self.assertEqual(max(BREEDS, key=lambda k: BREEDS[k]['load']), min(BREEDS, key=lambda k: BREEDS[k]['speed']))
        self.assertEqual(max(BREEDS, key=lambda k: BREEDS[k]['speed']), min(BREEDS, key=lambda k: BREEDS[k]['load']))

    def test_full_speed_training_adds_a_cell(self):
        for b in BREEDS.values():
            self.assertGreater(h.cells(h.trained(b, FULL)['speed']), h.cells(b['speed']))

    def test_every_horse_keeps_up_with_a_wagon(self):
        wagon = json.loads((ROOT / 'data/design/journey.json').read_text())['speed']['clients']['family_wagon']['speed']
        self.assertTrue(all(h.cells(b['speed']) >= wagon for b in BREEDS.values()))

    def test_reselling_without_training_never_pays(self):
        trade = json.loads((ROOT / 'data/design/loot.json').read_text())['trade']
        self.assertEqual(h.DATA['price']['sell_percent'], trade['price_percent']['ranch'])
        for b in BREEDS.values():
            self.assertLess(h.sale(b), h.price(b))

    def test_foal_takes_each_stat_from_a_parent(self):
        a, b = BREEDS['percheron'], BREEDS['thoroughbred']
        for seed in range(30):
            child = h.foal(a, b, random.Random(seed))
            self.assertTrue(all(child[k] in (a[k], b[k]) for k in h.STATS))
        self.assertEqual(h.foal(a, b), {'load': 90, 'speed': 70, 'spirit': 120})

    def test_card_buttons(self):
        self.assertEqual(h.buttons((3, 3, 2)), ['sell', 'improve'])
        self.assertEqual(h.buttons(FULL), ['sell'])

    def test_repeat_sales_are_cheaper(self):
        horse = BREEDS['thoroughbred']
        self.assertEqual([h.sale(horse, sold=n) for n in range(3)], [90000, 45000, 22500])


if __name__ == '__main__':
    unittest.main()
