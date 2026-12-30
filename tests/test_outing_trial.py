from pathlib import Path
from random import Random
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent.parent / 'source'))
import outing_trial as o


class OutingTest(unittest.TestCase):
    def test_document_is_current(self):
        self.assertEqual((o.ROOT / 'design/OUTINGS.md').read_text(encoding='utf-8'), o.render())

    def test_everything_named_exists(self):
        for p in o.O['places'].values():
            self.assertLessEqual(set(p['beasts']), set(o.LOOT['animals']))
            self.assertLessEqual(set(p['finds']), set(o.ITEMS))
        self.assertLessEqual({*o.O['crops']['known_at_start'], o.O['crops']['first_find']}, set(o.CROPS))

    def test_trial_visits_every_place(self):
        rng, last, seen = Random(1), None, set()
        for _ in range(200):
            place = o.next_place(rng, last)
            self.assertNotEqual(place, last)
            last = place
            seen.add(place)
        self.assertEqual(seen, set(o.O['places']))

    def test_snakes_stay_away_until_the_poison_boss(self):
        met = lambda chapter: {o.outing(Random(i), 'hills', chapter=chapter)['beast'] for i in range(300)}
        self.assertNotIn('rattlesnake', met(6))
        self.assertIn('rattlesnake', met(7))

    def test_few_crops_always_bring_seeds_and_carrot_is_first(self):
        known = list(o.O['crops']['known_at_start'])
        for i in range(3):
            seed = o.outing(Random(i), 'forest', known=known)['seed']
            self.assertNotIn(seed, [None, *known])
            known.append(seed)
        self.assertEqual(known[2], 'carrot')
        self.assertIsNone(o.outing(Random(1), 'forest', known=list(o.CROPS))['seed'])

    def test_poor_owner_always_meets_food_with_a_hide(self):
        for i in range(200):
            beast = o.LOOT['animals'][o.outing(Random(i), 'hills', poor=True)['beast']]
            self.assertTrue(beast['meat'] >= 4 and beast['hide_cents'])

    def test_early_owner_meets_no_bear(self):
        early = {o.outing(Random(i), 'hills')['beast'] for i in range(300)}
        late = {o.outing(Random(i), 'hills', chapter=3)['beast'] for i in range(300)}
        self.assertNotIn('bear', early)
        self.assertIn('bear', late)

    def test_ruin_is_never_final(self):
        self.assertLessEqual(max(o.back_on_feet(Random(i)) for i in range(1000)), 10)


if __name__ == '__main__':
    unittest.main()
