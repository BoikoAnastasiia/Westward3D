import copy
from pathlib import Path
from random import Random
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent.parent / 'source'))
import journey_trial as journey


class JourneyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.r = journey.RULES
        cls.worlds = [journey.generate(seed)[0] for seed in range(60)]

    def test_same_seed_same_map(self):
        self.assertEqual(journey.generate(5)[0], self.worlds[5])
        self.assertNotEqual(self.worlds[4], self.worlds[5])

    def test_every_map_keeps_promises(self):
        for w in self.worlds:
            routes = journey.least_fights(self.r, w, 7)
            safe = min(journey.least_fights(self.r, w, 7, only_villages=True))
            self.assertEqual(min(routes), 3)
            self.assertGreaterEqual(routes[3], 1.15)
            self.assertIn(safe - 1, (5, 6))
            self.assertTrue(all(routes[d] > 0 for d in routes if d < safe))

    def test_no_trap(self):
        for w in self.worlds:
            # Any cell the squad can camp on still leads to the goal.
            seen, todo = {w['start']}, [w['start']]
            while todo:
                for c in journey.reach(self.r, w['rocks'], todo.pop()) - seen:
                    seen.add(c)
                    todo.append(c)
            self.assertIn(w['goal'], seen)

    def test_sure_water_is_a_day_away(self):
        for w in self.worlds:
            sure = {c for c, t in w['tiles'].items() if self.r['tiles'][t]['water'] == 100}
            for c in w['tiles']:
                self.assertTrue(c in sure or journey.reach(self.r, w['rocks'], c) & sure)

    def test_tile_percent_matches_risk(self):
        for t in self.r['tiles'].values():
            self.assertAlmostEqual(t['beasts'] + t['bandits'], 100 * self.r['night_risk'][t['risk']])
        for w in self.worlds:
            for c, t in w['tiles'].items():
                self.assertEqual(self.r['tiles'][t]['risk'], w['land'][c])

    def test_skills_change_the_shown_percent(self):
        scout, trapper = dict(notice=4, survival=2), dict(notice=3, survival=5)
        self.assertEqual(journey.shown(self.r, 'canyon', [scout])['bandits'], 48)
        self.assertEqual(journey.shown(self.r, 'canyon', [scout, trapper]),
                         dict(beasts=5, bandits=48, water=35, food=60, plants=30))
        self.assertEqual(journey.shown(self.r, 'village', [trapper])['beasts'], 0)
        self.assertEqual(journey.shown(self.r, 'river', [trapper])['water'], 100)
        self.assertEqual(journey.shown(self.r, 'forest', [trapper])['plants'], 95)

    def test_no_food_or_water(self):
        man = dict(strength=3, endurance=1, initiative=1, shoot=5, melee=2, mobility=4)
        self.assertEqual(journey.hardship(self.r, man, 0, Random(1)), man)
        for seed in range(50):
            weak = journey.hardship(self.r, man, 1, Random(seed))
            if weak:
                self.assertEqual(sum(man.values()) - sum(weak.values()), 1)
            self.assertIsNone(journey.hardship(self.r, man, 200, Random(seed)))
        strong = dict(man, endurance=5)
        dead = lambda m, days: sum(journey.hardship(self.r, m, days, Random(i)) is None for i in range(2000))
        self.assertEqual(dead(strong, 4), 0)
        self.assertGreater(dead(man, 2), dead(man, 1))
        self.assertGreater(dead(man, 1), 0)
        for kind, cents in self.r['village_prices_cents'].items():
            self.assertGreater(cents, 0, kind)

    def test_meeting_choices(self):
        self.assertEqual(journey.choices(self.r, 'bandits'), dict(attack=25, talk=30, pay=100, **{'pass': 30}))
        squad = [dict(notice=3, survival=1), dict(talk=3, initiative=8)]
        self.assertEqual(journey.choices(self.r, 'bandits', squad), dict(attack=70, talk=90, pay=100, **{'pass': 75}))
        self.assertEqual(journey.choices(self.r, 'beasts', squad), dict(attack=40, scare=40, **{'pass': 60}))
        self.assertNotIn('pass', journey.choices(self.r, 'bandits', squad, passed=True))

    def test_passing_by_always_leaves_another_stop(self):
        for seed in range(40):
            world, _ = journey.generate(seed)
            for was in world['land']:
                if was in world['rocks']:
                    continue
                near = journey.reach(self.r, world['rocks'], was)
                for skipped in near:
                    self.assertTrue(journey.other_stops(self.r, world, was, skipped))
                    self.assertNotIn(skipped, journey.other_stops(self.r, world, was, skipped))

    def test_camp_follows_the_shown_percent(self):
        rng = Random(4)
        nights = [journey.arrive(self.r, 'canyon', rng) for _ in range(5000)]
        share = lambda ok: 100 * sum(map(ok, nights)) / len(nights)
        self.assertAlmostEqual(share(lambda n: n['attack'] == 'bandits'), 60, delta=3)
        self.assertAlmostEqual(share(lambda n: n['attack'] == 'beasts'), 20, delta=3)
        self.assertAlmostEqual(share(lambda n: n['water']), 20, delta=3)

    def test_short_road_usually_brings_two_fights(self):
        for client, days, usual in (('family_wagon', 3, .5), ('family_on_foot', 4, .8)):
            rules = journey.map_rules(self.r, self.r['speed']['clients'][client]['speed'], days)
            odds = [journey.fight_odds(rules, journey.straight_road(rules, journey.generate(s, rules)[0])) for s in range(40)]
            self.assertTrue(all(abs(sum(o) - 1) < 1e-9 and len(o) == 4 for o in odds))
            self.assertGreater(sum(sum(o[2:]) for o in odds) / len(odds), usual, client)

    def test_never_more_than_three_fights(self):
        self.assertEqual([round(p, 3) for p in journey.fight_odds(self.r, [1] * 6)], [0, 0, 0, 1])
        self.assertEqual([round(p, 3) for p in journey.fight_odds(self.r, [1] * 6, boss=True)], [0, 0, 0, 1])
        for fights, boss in ((3, False), (2, True)):
            self.assertEqual({journey.arrive(self.r, 'canyon', Random(i), fights=fights, boss=boss)['attack'] for i in range(99)}, {None})

    def test_slowest_sets_the_pace(self):
        speed = lambda *a, **k: journey.party_speed(self.r, *a, **k)
        self.assertEqual(speed([True], 'courier'), 5)
        self.assertEqual(speed([True, False], 'courier'), 3)
        self.assertEqual(speed([False], 'family_wagon'), 4)
        self.assertEqual(speed([False, False], 'merchant'), 3)
        self.assertEqual(speed([False, True], 'merchant'), 4)

    def test_two_lent_horses(self):
        speed = lambda *a, **k: journey.party_speed(self.r, *a, **k)
        for client in ('family_wagon', 'family_on_foot', 'merchant', 'banker'):
            self.assertEqual(speed([True, True], client, lend=True), 5)
            with self.assertRaises(ValueError):
                speed([True, False], client, lend=True)
        with self.assertRaises(ValueError):
            speed([True, True], 'courier', lend=True)

    def test_map_for_every_client(self):
        self.assertEqual(journey.map_rules(self.r, 3, 3), self.r)
        for client in self.r['speed']['clients'].values():
            for days in client['fast_days']:
                rules = journey.map_rules(self.r, client['speed'], days)
                for seed in range(8):
                    world, _ = journey.generate(seed, rules)
                    self.assertEqual(min(journey.least_fights(rules, world, 2 * days + 1)), days)

    def test_walkers_are_late_with_a_courier(self):
        rules = journey.map_rules(self.r, 5, 2)
        for seed in range(20):
            world, _ = journey.generate(seed, rules)
            slow = {**rules, 'cells_per_day': 3}
            self.assertGreaterEqual(min(journey.least_fights(slow, world, 6)), 3)

    def test_unfair_map_is_rejected(self):
        w = copy.deepcopy(self.worlds[0])
        w['land'] = {c: 'village' for c in w['land']}
        self.assertFalse(journey.fair(self.r, w))

    def test_trip_xp(self):
        fight = ('common', 'common', 'leader')
        self.assertEqual(journey.trip_xp(self.r, 1, [fight]), 52)
        self.assertEqual(journey.trip_xp(self.r, 1, [fight], hunts=[2, 1]), 55)
        self.assertEqual(journey.trip_xp(self.r, 1, peaceful=[('common',) * 3]), 43)
        self.assertEqual(journey.trip_xp(self.r, 10, order=journey.BOSS), 1000)
        self.assertEqual([journey.order_xp(self.r, 6, journey.letter(d, f)) for d, f in ((2, 1), (4, 2), (6, 3))], [55, 110, 165])

    def test_orders_teach_more_than_killing(self):
        for chapter in range(1, 11):
            fights = [('common' if chapter < 4 else 'seasoned',) * (2 if chapter < 3 else 4)] * 2
            whole = journey.trip_xp(self.r, chapter, fights)
            self.assertGreater(journey.order_xp(self.r, chapter) / whole, 2 / 3)

    def test_experience_scales_with_rank(self):
        self.assertEqual([journey.lesson(self.r, 100, rank, 4) for rank in range(1, 8)], [175, 150, 125, 100, 50, 25, 10])
        self.assertEqual(journey.lesson(self.r, 100, 1, 7), 175)

    def test_ranks_keep_up_with_chapters(self):
        import economy_trial as economy
        ranch = economy.read('ranch')
        trips = [economy.chapter(n)['trips'] for n in range(1, 11)]
        grown = journey.career(self.r, ranch, trips)
        rank = lambda xp: sum(xp >= t for t in ranch['recruitment']['tier_xp'])
        self.assertEqual((rank(grown[9]), rank(grown[10])), (6, 7))
        for share in (1, .9, .75):
            ready = journey.career(self.r, ranch, trips, share=share, before_last_boss=True)
            self.assertEqual((rank(ready[9]), rank(ready[10])), (6, 7))
        for chapter in range(2, 10):
            self.assertGreaterEqual(rank(grown[chapter]), economy.read('enemies')['chapters'][chapter]['ranks'][0])

    def test_hunt(self):
        for kind in ('medium', 'danger'):
            self.assertEqual(sum(x['weight'] for x in self.r['hunt'][kind]), 100)
        found = {}
        for tile, t in self.r['tiles'].items():
            if tile == 'village':
                continue
            rolls = [journey.hunt(self.r, tile, luck, roll) for luck in range(100) for roll in range(0, 100, 5)]
            self.assertTrue(all(xp > 0 for _, xp in rolls))
            found[tile] = 100 * sum(bool(loot) for loot, _ in rolls) / len(rolls)
            self.assertEqual(found[tile], t['food'])
        self.assertEqual(min(found, key=found.get), 'wasteland')
        with self.assertRaises(ValueError):
            journey.hunt(self.r, 'village', 0, 0)


if __name__ == '__main__':
    unittest.main()
