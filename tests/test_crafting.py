from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent.parent / 'source'))
import price_catalog as c


class CraftingTest(unittest.TestCase):
    def setUp(self):
        self.craft, self.loot, self.prices = c.read('crafting'), c.read('loot'), c.read('prices')
        self.cents = {k: v['price_cents'] for k, v in self.loot['materials'].items()} | {
            'glass': c.read('goods')['priced']['glass'],
            'fire_solution': next(i['cents'] for i in c.read('goods')['groups']['gear']['items'] if i['name'] == 'Раствор от огня')}

    def value(self, cost):
        return sum(self.cents[k] * n for k, n in cost.items())

    def test_workshop_is_cheaper_than_town(self):
        for w in self.craft['weapon_upgrades'].values():
            for key, town in self.prices['weapon_upgrades'].items():
                self.assertLess(self.value(w[key]), town)
        for need, town in zip(self.craft['outfit_levels'], self.prices['outfit_levels'], strict=True):
            self.assertLess(self.value(need), town)

    def test_same_outfit_upgrades_everywhere(self):
        kinds = c.read('outfit')
        self.assertEqual({u['name'] for u in self.craft['outfit_upgrades']},
                         {k['name'] for k in (kinds['kinds'] | kinds['later_kinds']).values()})

    def test_whole_hide_is_worth_its_leather(self):
        animals = self.loot['animals']
        self.assertEqual(animals['bear']['leather'], 20)
        for a in animals.values():
            self.assertEqual(bool(a['leather']), bool(a['hide_cents']), a['name'])
            self.assertLessEqual(a['leather'] * self.cents['leather'], a['hide_cents'], a['name'])

    def test_crafting_takes_no_time(self):
        recipes = [r for g in ('infirmary', 'workshop', 'kitchen') for r in self.loot[g].values()]
        for r in recipes + list(c.read('resources')['jobs'].values()):
            self.assertNotIn('hours', r)

    def test_enemy_outfit_is_worse_than_a_new_one(self):
        """Weak on the body, and never more than a quarter of the leather back."""
        trophy = self.craft['trophy_outfit']
        self.assertGreater(trophy['protection_divisor'], 1)
        last = 0
        for scrap, new in zip(trophy['scrap'], self.craft['outfit_levels'], strict=True):
            self.assertLessEqual(4 * scrap['leather'], new['leather'])
            self.assertLess(self.value(scrap), self.value(new) / 2)
            self.assertGreater(self.value(scrap), last)
            last = self.value(scrap)

    def test_no_instant_profit(self):
        t = self.loot['trade']
        self.assertLessEqual(t['sell_max'], t['buy_min'])
        for place, sell in t['price_percent'].items():
            self.assertLess(sell, t['buy_percent'][place])


if __name__ == '__main__':
    unittest.main()
