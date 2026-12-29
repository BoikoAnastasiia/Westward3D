"""Every boss must be beatable: what the chapter asks for can be built by then."""
from pathlib import Path
import json
import unittest

DATA = Path(__file__).resolve().parents[1] / 'data/design'
read = lambda name: json.loads((DATA / (name + '.json')).read_text(encoding='utf-8'))
PLAN, RANCH = read('chapters'), read('ranch')
PROJECTS = {**RANCH['projects'], **PLAN['new_projects']}


class ChaptersTest(unittest.TestCase):
    def test_ten_chapters_with_unique_attacks(self):
        self.assertEqual(len(PLAN['chapters']), len(read('enemies')['chapters']))
        for field in ('key', 'attack'):
            self.assertEqual(len({c[field] for c in PLAN['chapters']}), 10)

    def test_two_phase_bosses(self):
        self.assertEqual([n for n, c in enumerate(PLAN['chapters'], 1) if c['phases'] == 2], [3, 7, 10])

    def test_each_chapter_can_be_built_in_order(self):
        built = set()
        for number, chapter in enumerate(PLAN['chapters'], 1):
            self.assertIn(chapter['key'], chapter['projects'])
            for key in chapter['projects']:
                project = PROJECTS[key]
                self.assertNotIn(key, built)
                self.assertLessEqual(set(project['requires']), built, key)
                if project['chapter']:
                    self.assertLess(PLAN['stage_opens_after_chapter'][project['chapter']], number, key)
                built.add(key)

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
        self.assertEqual(len(skills), 19)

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
            opened |= dict.fromkeys(chapter['after_win'].get('weapons', []), number + 1)
        for weapon, names in combat['models'].items():
            chapters, damage = combat['model_from_chapter'][weapon], list(combat['model_damage'][weapon].values())
            self.assertEqual((len(names), len(chapters), len(damage)), (3, 3, 3))
            self.assertEqual((chapters, damage), (sorted(set(chapters)), sorted(set(damage))))
            self.assertEqual(chapters[0], opened[weapon])

    def test_workbench_keeps_up_with_ranks(self):
        limit = {b['level']: b['outfit_max'] for b in read('outfit')['workbench']}
        for number, chapter in enumerate(PLAN['chapters'][1:], 2):
            top = read('enemies')['chapters'][number - 1]['ranks'][1]
            self.assertGreaterEqual(limit[chapter['workbench']], top, number)

    def test_third_stable_level_gives_a_horse_to_everyone(self):
        stalls = [RANCH['projects'][k]['add']['private_stalls'] for k in PLAN['stable_levels']]
        self.assertEqual([sum(stalls[:n]) for n in range(1, 6)], [1, 2, 4, 6, 8])

    def test_four_riders_by_the_third_boss(self):
        built = [p for c in PLAN['chapters'][:3] for p in c['projects']]
        total = lambda key: RANCH['start'][key] + sum(RANCH['projects'][p]['add'].get(key, 0) for p in built)
        self.assertGreaterEqual(total('private_stalls'), 4)
        self.assertGreaterEqual(total('staff_capacity'), 4)
        self.assertEqual(read('reputation')['from_chapter']['courier'], 3)

    def test_second_party_comes_with_the_barracks(self):
        self.assertEqual([k for k, p in RANCH['projects'].items() if p['add'].get('contracts')], ['barracks'])

    def test_some_projects_stay_optional(self):
        needed = {p for c in PLAN['chapters'] for p in c['projects']}
        self.assertEqual(set(PROJECTS) - needed, {'kitchen', 'coop', 'coop_plus', 'depot', 'annex'})


if __name__ == '__main__':
    unittest.main()
