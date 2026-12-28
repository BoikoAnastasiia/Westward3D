from pathlib import Path
from random import Random
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent.parent / 'source'))
import name_trial as names


class NameTests(unittest.TestCase):
    def test_lists_have_no_repeats(self):
        for origin in names.DATA['origins']:
            for key in ('m', 'f', 'surnames'):
                self.assertEqual(len(origin[key]), len(set(origin[key])), origin['id'] + key)

    def test_nobody_shares_a_name(self):
        rng, taken = Random(1), set()
        made = [names.person(names.DATA, rng, taken)['name'] for _ in range(400)]
        made += [names.leader(names.DATA, rng, taken)['name'] for _ in range(200)]
        self.assertEqual(len(made), len(set(made)))
        self.assertEqual(taken, set(made))

    def test_women_are_rare(self):
        rng, taken = Random(2), set()
        women = sum(names.person(names.DATA, rng, taken)['gender'] == 'f' for _ in range(1000))
        self.assertTrue(60 <= women <= 140, women)
        self.assertTrue(all(names.leader(names.DATA, rng, taken)['gender'] == 'm' for _ in range(200)))

    def test_same_seed(self):
        make = lambda: names.leader(names.DATA, Random(3), set())
        self.assertEqual(make(), make())


if __name__ == '__main__':
    unittest.main()
