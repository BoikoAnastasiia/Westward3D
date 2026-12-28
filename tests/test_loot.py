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

    def test_load(self):
        self.assertEqual(loot.load(loot.DATA, ['rabbit'] * 10, False), 1)
        self.assertEqual(loot.load(loot.DATA, ['bear']), 2)
        self.assertEqual(loot.load(loot.DATA, ['bison']), 21)


if __name__ == '__main__':
    unittest.main()
