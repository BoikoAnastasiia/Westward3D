from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent.parent / 'source'))
import price_catalog as c


class CatalogTest(unittest.TestCase):
    def test_document_is_current(self):
        self.assertEqual((c.ROOT / 'design/CATALOG.md').read_text(encoding='utf-8'), c.render())

    def test_every_name_once_with_one_price(self):
        rows = [row for _, items in c.sections() for row in items]
        names = [name.lower() for name, _ in rows]
        self.assertEqual(sorted(names), sorted(set(names)))
        self.assertEqual([name for name, cents in rows if cents <= 0], ['Вода'])

    def test_same_price_in_other_files(self):
        goods, prices = c.read('goods'), c.read('prices')['supplies']
        for mine, theirs in (('food', 'food_day'), ('ammo', 'cartridge'), ('bandage', 'bandage'), ('antidote', 'antidote'), ('medkit', 'medkit')):
            self.assertEqual(goods['priced'][mine], prices[theirs])
        gear = {i['name']: i['cents'] for i in goods['groups']['gear']['items']}
        self.assertEqual((gear['Пороховая бомба'], gear['Динамит']), (prices['powder_bomb'], prices['dynamite']))

    def test_finds(self):
        groups = c.read('goods')['groups'].values()
        self.assertEqual(sum(g.get('chance_percent', 0) for g in groups), 100)
        chest = {r['name']: r['value_cents'] for r in c.read('loot')['chest']['table']}
        self.assertAlmostEqual(chest['Ценная находка'], c.find_value(), delta=25)

    def test_trader_order(self):
        p = c.read('loot')['trade']['price_percent']
        self.assertGreater(p['ranch'], p['village'])


if __name__ == '__main__':
    unittest.main()
