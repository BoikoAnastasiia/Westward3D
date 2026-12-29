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
        total, _ = b.chapter(1)
        self.assertFalse({'beam', 'leather', 'stone', 'metal'} & set(total))
        workshop = next(v for k, _, v in b.levels() if k == 'workshop_1')
        self.assertNotIn('beam', workshop['cost'])

    def test_most_stone_comes_after_the_quarry_opens(self):
        opened = next(v['chapter'] for k, _, v in b.levels() if k == b.read('crafting')['quarry']['needs'])
        early = sum(b.chapter(n)[0].get('stone', 0) for n in range(1, opened + 1))
        late = sum(b.chapter(n)[0].get('stone', 0) for n in range(opened + 1, 10))
        self.assertGreater(late, 4 * early)

    def test_two_horses_carry_the_stone(self):
        q = b.read('crafting')['quarry']
        self.assertLessEqual(q['stone'] * q['stone_load'], q['people'] * b.read('horses')['breeds']['mustang']['load'])

    def test_sawing_bought_wood_is_not_a_business(self):
        own, t = b.read('goods')['priced'], b.read('loot')['trade']
        wood = b.read('loot')['materials']['wood']['price_cents'] * t['buy_percent']['ranch'] / 100
        for job in ('saw', 'saw_workshop', 'beam'):
            j = b.read('resources')['jobs'][job]
            (item, n), = j['output'].items()
            gain = own[item] * n * t['price_percent']['ranch'] / 100 - wood * j['cost']['wood']
            self.assertLess(gain, 100, job)


if __name__ == '__main__':
    unittest.main()
