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
        for field in ('key', 'attack', 'counter'):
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

    def test_some_projects_stay_optional(self):
        needed = {p for c in PLAN['chapters'] for p in c['projects']}
        self.assertEqual(set(PROJECTS) - needed, {'coop', 'coop_plus', 'depot', 'annex', 'range'})


if __name__ == '__main__':
    unittest.main()
