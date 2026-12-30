from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent.parent / 'source'))
import craft_table as craft
import price_catalog as c


class CraftingTest(unittest.TestCase):
    def setUp(self):
        self.craft, self.loot, self.prices = c.read('crafting') | c.read('recipes')['upgrades'] | {'outfit_levels': craft.outfits()}, c.read('loot'), c.read('prices')
        self.cents = c.read('goods')['priced'] | {k: v['price_cents'] for k, v in self.loot['materials'].items()} | {
            'ram_horn': self.loot['animals']['bighorn']['trophy_cents'],
            'fire_solution': next(i['cents'] for i in c.read('goods')['groups']['gear']['items'] if i['name'] == 'Раствор от огня')}

    def value(self, cost):
        return sum(self.cents[k] * n for k, n in cost.items())

    def test_workshop_upgrades_are_cheaper_than_town(self):
        for w in self.craft['weapon_upgrades'].values():
            for need, town in zip(w['by_level'], self.prices['weapon_steps'], strict=True):
                self.assertLess(self.value(need), town)
        for need, town in zip(self.craft['outfit_armor_by_level'], self.prices['outfit_armor'], strict=True):
            self.assertLess(self.value(need), town)
        for u in self.craft['outfit_upgrades']:
            self.assertLess(self.value(u['cost']), self.prices['outfit_upgrade'])

    def test_late_steps_need_something_special(self):
        common = {'wood', 'leather', 'metal', 'glass', 'cloth'}
        rows = [w['by_level'] for w in self.craft['weapon_upgrades'].values()]
        for steps in rows:
            self.assertEqual([len(set(s) - common) for s in steps], [0, 0, 1, 2])
            worth = [self.value(s) for s in steps]
            self.assertEqual(worth, sorted(worth))
        armor = self.craft['outfit_armor_by_level']
        self.assertEqual([len(set(s) - common) for s in armor], [0, 0, 0, 0, 1, 1, 2])
        self.assertEqual(['metal' in s for s in armor], [False] * 2 + [True] * 5)
        worth = [self.value(s) for s in armor]
        self.assertEqual(worth, sorted(worth))
        self.assertEqual(c.read('outfit')['upgrades'], len(c.read('outfit')['kinds']))
        self.assertEqual(self.craft['weapon_limits'], {'damage': 1, 'aim': 1})

    def test_buying_materials_to_resell_never_pays(self):
        """One price for made and bought things. Even with every trade bonus."""
        goods, res, trade = c.read('goods'), c.read('resources'), self.loot['trade']
        own = goods['priced'] | self.cents
        named = {i['name']: i['cents'] for g in goods['groups'].values() for i in g['items']}
        made = list(zip(self.craft['outfit_levels'], self.prices['outfit_levels'], strict=True))
        decor = {'cot': 'Грубая кровать с соломой', 'shelf': 'Самодельный книжный шкаф', 'curtains': 'Простые ситцевые шторы'}
        made += [(res['jobs'][k]['cost'], named[n]) for k, n in decor.items()]
        made += [(j['cost'], sum(own[k] * n for k, n in j['output'].items())) for j in res['jobs'].values()
                 if 'output' in j and all('buy' in res['items'][k]['sources'] for k in j['cost'])]
        self.assertGreater(len(made), 9)
        for cost, price in made:
            spent = sum(own[k] * n for k, n in cost.items())
            self.assertGreater(spent * trade['buy_min'], price * trade['sell_max'], cost)

    def test_craft_document_is_current(self):
        self.assertEqual((c.ROOT / 'design/CRAFT.md').read_text(encoding='utf-8'), craft.render())

    def test_every_recipe_is_complete(self):
        name, chapters = craft.names(), c.read('chapters')['buildings']
        for k, r in craft.DATA['recipes'].items():
            self.assertTrue(set(r['need']) <= set(name) and all(n > 0 for n in r['need'].values()), k)
            self.assertTrue(r['need'] or r['herbs'], k)
            self.assertTrue(r['group'] in craft.DATA['groups'] and r['place'] in craft.DATA['places'], k)
            if r['level']:
                opened = next(x['chapter'] for i, x in enumerate(chapters[r['place']]['levels'], 1) if i == r['level'])
                self.assertGreaterEqual(r['chapter'], opened, k)

    def test_later_herbs_are_stronger(self):
        kinds = self.loot['herbs']['kinds']
        for family in ('healing', 'poison'):
            rows = sorted((h['chapter'], h['power']) for h in kinds.values() if h['family'] == family)
            self.assertEqual([p for _, p in rows], sorted(p for _, p in rows))
            self.assertEqual((rows[0], {p for _, p in rows}), ((1, 1), {1, 2, 3}))
        self.assertIn('лечебные травы 6 / 3 / 2', craft.render())

    def test_hunting_skill_saves_the_hide_and_guts_are_always_there(self):
        h = self.loot['hunting']
        rows = [v for k, v in h['hide_percent'].items() if k not in ('bomb', 'fire')] + [h['trophy_percent']]
        for row in rows:
            self.assertEqual((len(row), row), (6, sorted(set(row))))
        self.assertTrue(all(a['guts'] in ('guts', 'deer_guts', 'bear_guts') for a in self.loot['animals'].values()))
        self.assertEqual({c.read('goods')['priced'][k] for k in ('guts', 'deer_guts', 'bear_guts')}, {h['guts_cents']})

    def test_the_weapon_decides_if_the_hide_is_whole(self):
        from loot_table import hide_chance
        for s in range(6):
            row = [hide_chance(s, w) for w in ('bow', 'knife', 'rifle', 'revolver', 'axe', 'shotgun')]
            self.assertEqual(row, sorted(row, reverse=True))
            self.assertEqual(hide_chance(s, 'bomb'), 0)
        self.assertEqual(hide_chance(5, 'bow'), 100)
        self.assertEqual([hide_chance(s, 'shotgun') for s in (0, 1, 5)], [0, 20, 75])

    def test_spoiled_hide_is_much_worse_than_a_whole_one(self):
        from loot_table import spoiled_leather
        spoiled = self.loot['hunting']['spoiled_hide']
        self.assertEqual(craft.DATA['recipes']['leather']['need'], {'spoiled_hide': 1})
        self.assertEqual(c.read('goods')['priced']['spoiled_hide'], spoiled['cents'])
        got = {k: spoiled_leather(self.loot, a['leather']) for k, a in self.loot['animals'].items()}
        self.assertEqual([got[k] for k in ('rabbit', 'raccoon', 'fox', 'coyote', 'bear')], [0, 1, 1, 1, 1])
        for k, a in self.loot['animals'].items():
            self.assertTrue(got[k] < a['leather'] or not a['leather'], k)

    def test_no_recipe_prints_money(self):
        """Buy every part at the best discount, sell at the best price: still a loss."""
        cents, shop, trade = craft.prices(), craft.buyable(), self.loot['trade']
        checked = 0
        for k, r in craft.DATA['recipes'].items():
            if 'herbs' not in r and set(r['need']) <= shop:
                spent = sum(cents[i] * n for i, n in r['need'].items())
                self.assertGreater(spent * trade['buy_min'], cents[k] * r.get('makes', 1) * trade['sell_max'], k)
                checked += 1
        self.assertGreater(checked, 40)

    def test_same_outfit_upgrades_everywhere(self):
        kinds = c.read('outfit')
        self.assertEqual({u['name'] for u in self.craft['outfit_upgrades']},
                         {k['name'] for k in kinds['kinds'].values()} - {'Прочность'})

    def test_whole_hide_is_worth_its_leather(self):
        animals = self.loot['animals']
        self.assertEqual(animals['bear']['leather'], 20)
        for a in animals.values():
            self.assertEqual(bool(a['leather']), bool(a['hide_cents']), a['name'])
            self.assertLessEqual(a['leather'] * self.cents['leather'], a['hide_cents'], a['name'])

    def test_crafting_takes_no_time(self):
        for r in list(craft.DATA['recipes'].values()) + list(c.read('resources')['jobs'].values()):
            self.assertNotIn('hours', r)

    def test_enemy_outfit_is_worse_than_a_new_one(self):
        """Weak on the body, and never more than a fifth of the leather back."""
        trophy = self.craft['trophy_outfit']
        self.assertGreater(trophy['protection_divisor'], 1)
        last = 0
        for scrap, new in zip(trophy['scrap'], self.craft['outfit_levels'], strict=True):
            self.assertLessEqual(5 * scrap['leather'], new['leather'])
            self.assertLess(self.value(scrap), self.value(new) / 2)
            self.assertGreater(self.value(scrap), last)
            last = self.value(scrap)

    def test_no_instant_profit(self):
        t = self.loot['trade']
        self.assertLess(t['sell_max'], t['buy_min'])
        for place, sell in t['price_percent'].items():
            self.assertLess(sell, t['buy_percent'][place])


if __name__ == '__main__':
    unittest.main()
