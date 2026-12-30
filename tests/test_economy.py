from pathlib import Path
import importlib.util
import sys
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'source'))


def load(name):
    spec = importlib.util.spec_from_file_location(name, ROOT / f'source/{name}.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


e, h = load('economy_trial'), load('horse_price')


class EconomyTest(unittest.TestCase):
    def test_document_is_current(self):
        self.assertEqual((ROOT / 'design/PRICES.md').read_text(encoding='utf-8'), e.render())

    def test_agreed_prices(self):
        self.assertEqual(h.price(h.DATA['breeds']['mustang']), 10000)
        self.assertEqual(h.price(h.DATA['breeds']['thoroughbred']), 100000)
        roof = e.read('chapters')['buildings']['home']['levels'][2]
        self.assertEqual((roof['gives'], roof['cost']['money']), ('Черепичная крыша, 6 мест', 20000))

    def test_better_goods_cost_more(self):
        p = e.read('prices')
        for row in [w['cents'] for w in p['weapons'].values()] + [p['outfit_levels'], p['weapon_steps'], p['outfit_armor']]:
            self.assertEqual(row, sorted(set(row)))

    def test_every_chapter_is_affordable(self):
        chapters = [e.chapter(n) for n in range(1, 11)]
        profit = [c['trip'] for c in chapters]
        self.assertEqual(profit, sorted(profit))
        self.assertGreater(profit[0], 0)
        self.assertEqual(chapters[0]['trips'], 2)
        self.assertTrue(all(4 <= c['trips'] <= 6 for c in chapters[1:]))
        self.assertTrue(all(.15 <= c['wages'] / c['fee'] <= .25 for c in chapters))

    def test_order_pay(self):
        o = e.ORDERS
        letters = [e.letter(d, f, m) for d in range(o['days'][0], o['days'][1] + 1)
                   for f in range(e.least_fights(d), max(e.least_fights(d), min(d, o['fights'][1])) + 1) for m in range(o['men'][0], o['men'][1] + 1)]
        for n in range(1, 11):
            pay = [e.order_pay(e.TYPICAL, n, 3, d) for d in range(1, 12)]
            self.assertEqual(pay, sorted(pay, reverse=True))  # faster never pays less
            full = e.order_pay(e.TYPICAL, n, 3)
            self.assertAlmostEqual(pay[0] / full, 1.3, delta=.02)
            self.assertAlmostEqual(pay[-1] / full, .7, delta=.02)
            for d in (2, 3, 4, 6):  # the same pay is shared by those who went
                left = [e.order_left(e.TYPICAL, n, 3, party, d) for party in (1, 2, 3, 4)]
                self.assertEqual(left, sorted(left, reverse=True))
            for k in letters + [e.BOSS]:  # one late day still pays a full house of the dearest fighters
                if n > 1 or k['men'] < 4:
                    self.assertGreaterEqual(e.order_left(k, n, k['men'], 3 if n == 1 else 4, k['days'] + 1, dear=True), 0, (n, k))
        for a, b in ((e.letter(3, 2), e.letter(4, 2)), (e.letter(4, 2), e.letter(4, 3)), (e.letter(4, 2), e.letter(4, 2, 4))):
            for n in range(1, 11):  # longer, more dangerous and bigger orders pay more
                self.assertGreater(e.order_pay(b, n, b['men']), e.order_pay(a, n, a['men']))
        for k in letters + [e.BOSS]:
            pay = [e.order_pay(k, n, 4) for n in range(1, 11)]
            self.assertEqual(pay, sorted(set(pay)))

    def test_same_price_everywhere(self):
        p, loot = e.read('prices')['supplies'], e.read('loot')
        found = {r['name']: r['value_cents'] for r in loot['chest']['table']}
        self.assertEqual(p['antidote'], found['Противоядие'])
        self.assertEqual(p['medkit'], found['Аптечка'])
        self.assertEqual(p['food_day'], e.read('ranch')['quote_trial']['food_value_cents'])

    def test_ranch_always_recovers(self):
        days = [e.comeback(n) for n in (0, 4, 9, 16)]
        self.assertEqual(days, sorted(days, reverse=True))
        self.assertLessEqual(days[0], 5)
        self.assertEqual(days[-1], 0)

    def test_hunted_deer_matches_recovery(self):
        deer, r = e.read('loot')['animals']['deer'], e.read('ranch')['recovery']
        self.assertEqual((deer['meat'], round((deer['hide_cents'] + deer['trophy_cents']) * e.read('loot')['trade']['price_percent']['ranch'] / 100)), (r['hunt_meat'], r['hide_price_cents']))

    def test_garden_has_food_and_cash_crops(self):
        crops, food = e.read('homestead')['garden']['crops'], e.read('resources')['food_yield']
        portion = e.read('prices')['supplies']['food_day']
        eat = {k for k, c in crops.items() if food[k] * portion > c['sale_cents']}
        self.assertTrue({'corn', 'potato'} <= eat)
        self.assertTrue({'pepper', 'melon', 'tomato'} <= set(crops) - eat)
        self.assertFalse(any('seed_cents' in c for c in crops.values()))


if __name__ == '__main__':
    unittest.main()
