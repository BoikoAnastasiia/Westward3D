from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent.parent / 'source'))
import build_plan as b


class BuildPlanTest(unittest.TestCase):
    def test_document_is_current(self):
        self.assertEqual((b.ROOT / 'design/BUILD_PLAN.md').read_text(encoding='utf-8'), b.render())

    def test_every_upgrade_has_a_look_and_few_known_materials(self):
        for key, _, level in b.levels():
            used = set(level['cost']) - {'money'}
            self.assertTrue(level['look'], key)
            self.assertLessEqual(used, set(b.MATERIALS), key)
            self.assertLessEqual(len(used), 6, key)

    def test_first_chapter_needs_no_workshop(self):
        total = b.chapter(1)
        self.assertFalse({'beam', 'leather', 'stone', 'metal'} & set(total))
        workshop = next(v for k, _, v in b.levels() if k == 'workshop_1')
        self.assertNotIn('beam', workshop['cost'])

    def test_most_stone_comes_after_the_quarry_opens(self):
        opened = next(v['chapter'] for k, _, v in b.levels() if k == b.read('crafting')['quarry']['needs'])
        early = sum(b.chapter(n).get('stone', 0) for n in range(1, opened + 1))
        late = sum(b.chapter(n).get('stone', 0) for n in range(opened + 1, 10))
        self.assertGreater(late, 4 * early)

    def test_two_horses_carry_the_stone(self):
        q = b.read('crafting')['quarry']
        self.assertLessEqual(q['stone'] * q['stone_load'], q['people'] * b.read('horses')['breeds']['mustang']['load'])

    def test_instant_work_never_prints_money(self):
        """Best possible trade is buying and selling at the base price."""
        own, t = b.read('goods')['priced'], b.read('loot')['trade']
        wood = b.read('loot')['materials']['wood']['price_cents'] * t['buy_min'] / 100
        for job in ('saw', 'beam'):
            j = b.read('resources')['jobs'][job]
            self.assertEqual(j['hours'], 0)
            (item, n), = j['output'].items()
            self.assertLessEqual(own[item] * n * t['sell_max'] / 100, wood * j['cost']['wood'], job)

    def test_simple_builds_first_and_visiting_workers_later(self):
        """`by` only picks who is shown working, the window is always the same."""
        by = {key: v['build']['by'] for key, _, v in b.levels()}
        self.assertTrue(all(v['build']['by'] == 'self' for _, _, v in b.levels() if v['chapter'] < 4))
        self.assertEqual((by['home_3'], by['home_4']), ('crew', 'crew'))

    def test_buildings_grow_at_the_same_time(self):
        rules = b.read('crafting')['construction']
        self.assertTrue(rules['parallel'] and rules['one_level_per_building'])
        for n in range(1, 10):
            self.assertTrue(1 <= b.longest(n) <= 8, n)

    def test_window_never_says_crew(self):
        self.assertNotRegex(b.render().lower(), 'бригад')


if __name__ == '__main__':
    unittest.main()
