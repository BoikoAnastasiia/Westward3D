"""Every boss must be beatable: what the chapter asks for can be built by then."""
from pathlib import Path
import json
import unittest

DATA = Path(__file__).resolve().parents[1] / 'data/design'
read = lambda name: json.loads((DATA / (name + '.json')).read_text(encoding='utf-8'))
PLAN = read('chapters')
LEVELS = {f'{key}_{n}': level for key, b in PLAN['buildings'].items() for n, level in enumerate(b['levels'], 1)}


class ChaptersTest(unittest.TestCase):
    def test_ten_chapters_with_unique_attacks(self):
        self.assertEqual(len(PLAN['chapters']), len(read('enemies')['chapters']))
        self.assertEqual(len({c['attack'] for c in PLAN['chapters']}), 10)
        self.assertEqual(len({c['key'] for c in PLAN['chapters']}), 10)

    def test_ranch_rating_opens_fighters_in_time(self):
        """Someone stronger than the enemies of the chapter comes rarely."""
        table, rating = read('ranch')['recruitment']['by_rating'], 0
        for chapter, foes in zip(PLAN['chapters'], read('enemies')['chapters']):
            row = [r for r in table if rating >= r['from']][-1]['weights']
            self.assertGreaterEqual(max(n for n, w in enumerate(row, 1) if w), foes['ranks'][0])
            self.assertLessEqual(sum(row[foes['ranks'][1]:]), 12)  # stronger than the enemies is luck
            rating += len(chapter['projects'])
        self.assertEqual(rating, 24)

    def test_two_phase_bosses(self):
        self.assertEqual([n for n, c in enumerate(PLAN['chapters'], 1) if c['phases'] == 2], [3, 7, 10])

    def test_each_chapter_can_be_built_in_order(self):
        built = []
        for number, chapter in enumerate(PLAN['chapters'][:-1], 1):
            self.assertIn(chapter['key'], chapter['projects'])
            self.assertTrue(1 <= len(chapter['projects']) <= 3, number)
            self.assertEqual({LEVELS[p]['chapter'] for p in chapter['projects']}, {number})
            built += chapter['projects']
        self.assertEqual(sorted(built), sorted(LEVELS))
        for b in PLAN['buildings'].values():
            order = [level['chapter'] for level in b['levels']]
            self.assertEqual(order, sorted(set(order)))

    def test_nothing_is_built_in_the_last_chapter(self):
        last = PLAN['chapters'][-1]
        self.assertEqual((last['projects'], last['key'], last['prepare']), ([], None, {}))
        combat = read('combat')
        late = combat['level_from_chapter'] + list(combat['weapon_from_chapter'].values()) + combat['healing']['balm_chapter']
        self.assertLess(max(late), 9)

    def test_counters_are_open_before_their_boss(self):
        known = {x for group in PLAN['start'].values() for x in group}
        for chapter in PLAN['chapters']:
            for group in chapter['prepare'].values():
                self.assertFalse(known & set(group))
                known |= set(group)
            self.assertLessEqual(set(chapter['counter']), known, chapter['attack'])
            for group in chapter['after_win'].values():
                self.assertFalse(known & set(group))
                known |= set(group)
        skills = set(read('people')['perks']) | set(PLAN['skill_names'])
        weapons = set(read('combat')['weapons']) | set(PLAN['new_weapons'])
        self.assertLessEqual(skills | weapons | set(PLAN['guards']), known)
        self.assertEqual(len(skills), 20)
        self.assertEqual(set(read('combat')['skill_cost']), skills)

    def test_enemies_do_not_carry_weapons_too_early(self):
        foes, opened = read('enemies'), set(PLAN['start']['weapons'])
        for number, chapter in enumerate(PLAN['chapters'], 1):
            for kind, first in foes['from_chapter'].items():
                if first == number:
                    self.assertIn(foes['people'][kind]['weapon'], opened, kind)
            opened |= set(chapter['after_win'].get('weapons', []))

    def test_models_open_in_order_and_after_their_weapon(self):
        combat, opened = read('combat'), dict.fromkeys(PLAN['start']['weapons'], 1)
        for number, chapter in enumerate(PLAN['chapters'], 1):
            opened = dict.fromkeys(chapter['prepare'].get('weapons', []), number) | opened
            opened = dict.fromkeys(chapter['after_win'].get('weapons', []), number + 1) | opened
        opened.pop('second_revolver')
        self.assertEqual(combat['weapon_from_chapter'], opened)
        levels = combat['level_from_chapter']
        self.assertEqual((len(levels), levels), (4, sorted(set(levels))))
        prices = read('prices')['weapons']
        self.assertEqual(set(combat['models']), set(opened))
        self.assertEqual(set(prices), set(opened))
        for weapon, names in combat['models'].items():
            damage, cents = list(combat['model_damage'][weapon].values()), prices[weapon]['cents']
            self.assertEqual((len(names), len(damage), len(cents)), (4, 4, 4))
            self.assertEqual((damage, cents), (sorted(set(damage)), sorted(set(cents))))

    def test_workbench_keeps_up_with_ranks(self):
        limit = {b['level']: b['outfit_max'] for b in read('outfit')['workbench']}
        for number, chapter in enumerate(PLAN['chapters'][1:], 2):
            top = read('enemies')['chapters'][number - 1]['ranks'][1]
            self.assertGreaterEqual(limit[chapter['workbench']], top, number)
            bench = max(level['workbench'] for level in PLAN['buildings']['workshop']['levels'] if level['chapter'] <= number)
            self.assertEqual(chapter['workbench'], bench)

    def test_stable_levels_improve_breeding(self):
        stable = PLAN['buildings']['stable']['levels']
        self.assertEqual([level['stalls'] for level in stable], [4, 6, 6, 8])
        self.assertEqual([level['foals_per_week'] for level in stable], [0, 1, 1, 2])
        self.assertEqual([level['choose_parents'] for level in stable], [False, False, True, True])

    def test_each_chapter_costs_more_than_the_last(self):
        money = [sum(LEVELS[p]['cost'].get('money', 0) for p in c['projects']) for c in PLAN['chapters'][:-1]]
        self.assertEqual(money, sorted(money))
        self.assertGreaterEqual(money[1], 500)

    def test_every_level_costs_materials_the_player_can_buy(self):
        materials = read('loot')['materials']
        for key, building in PLAN['buildings'].items():
            money = [level['cost'].get('money', 0) for level in building['levels']]
            self.assertEqual(money, sorted(set(money)), key)
            for level in building['levels']:
                used = set(level['cost']) - {'money'}
                self.assertTrue(used <= set(materials) - {'sulfur'} | {'board', 'beam', 'stone', 'glass'} and used & {'wood', 'board'})
        self.assertNotIn('money', PLAN['buildings']['home']['levels'][0]['cost'])
        for key in materials:
            self.assertTrue({'buy', 'journey'} <= set(read('resources')['items'][key]['sources']), key)
        names = ' '.join(row['name'] for row in read('loot')['chest']['table'])
        self.assertNotRegex(names, 'Глина|Древесина|Дерево')

    def test_player_never_sees_a_chapter_number(self):
        self.assertNotRegex(PLAN['locked_text'], r'\d|глав')

    def test_four_riders_by_the_third_boss(self):
        best = lambda field: max(level.get(field, 0) for level in LEVELS.values() if level['chapter'] <= 3)
        self.assertGreaterEqual(min(best('stalls'), best('beds')), 4)
        self.assertEqual(read('reputation')['from_chapter']['courier'], 3)

    def test_two_full_parties_have_beds_and_horses(self):
        self.assertEqual([k for k, level in LEVELS.items() if level.get('parties')], ['office_3'])
        for field in ('beds', 'stalls'):
            self.assertEqual(max(level.get(field, 0) for level in LEVELS.values()), 8)

    def test_some_buildings_stay_optional(self):
        self.assertFalse(set(PLAN['optional']) & set(PLAN['buildings']))


if __name__ == '__main__':
    unittest.main()
