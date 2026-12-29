from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent.parent / 'source'))
import loot_table as loot


class LootTests(unittest.TestCase):
    def test_document_is_current(self):
        self.assertEqual((loot.ROOT / 'design/LOOT.md').read_text(encoding='utf-8'), loot.render(loot.DATA))

    def test_author_rules(self):
        animals = loot.DATA['animals']
        self.assertGreater(animals['rabbit']['meat'], 0)
        self.assertEqual(animals['bear']['meat'], 0)
        self.assertEqual(animals['bear']['trophy_weight'], 0)
        for a in animals.values():
            self.assertTrue(a['meat'] or a['hide_cents'] or a['trophy_cents'], a['name'])
            self.assertEqual(bool(a['hide_tenths']), bool(a['hide_cents']), a['name'])

    def test_chances(self):
        self.assertEqual(sum(r['weight'] for r in loot.DATA['chest']['table']), 100)
        self.assertEqual(sum(loot.DATA['herbs']['chance_percent'].values()), 100)
        self.assertEqual(sum(loot.DATA['mushrooms']['chance_percent'].values()), 100)

    def test_lab_uses_known_items(self):
        items = loot.json.loads((loot.ROOT / 'data/design/resources.json').read_text(encoding='utf-8'))['items']
        for key, recipe in (loot.DATA['infirmary'] | loot.DATA['workshop'] | loot.DATA['kitchen']).items():
            self.assertTrue({key, *recipe['cost']} <= set(items))

    def test_ranch_pays_best(self):
        price = loot.DATA['trade']['price_percent']
        self.assertTrue(price['ranch'] > price['village'] > price['peddler'])

    def test_load(self):
        self.assertEqual(loot.load(loot.DATA, ['rabbit'] * 10, False), 1)
        self.assertEqual(loot.load(loot.DATA, ['bear']), 2)
        self.assertEqual(loot.load(loot.DATA, ['bison']), 21)


if __name__ == '__main__':
    unittest.main()
