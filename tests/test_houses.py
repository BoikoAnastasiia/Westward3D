import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
KIT = json.loads((ROOT / 'data/design/houses.json').read_text())
PLAN = json.loads((ROOT / 'unity/Assets/Resources/town_plan.json').read_text())


class Houses(unittest.TestCase):
    def test_every_house_can_be_made(self):
        """Для любого вида дома, возраста и этажности в наборе есть каждая деталь."""
        ages = [a['id'] for a in KIT['ages']]
        self.assertEqual(ages, ['new', 'worn', 'old'])
        for kind in ('home', 'hut'):
            for age in ages:
                for part in ('roofs', 'fronts', 'walls', 'paints'):
                    fit = [p for p in KIT[part] if p.get('share', 1) > 0 and kind in (p.get('kinds') or [kind]) and age in (p.get('ages') or [age])]
                    self.assertGreaterEqual(len(fit), 2, f'{part}: {kind}, {age}')
                for floors in ((1, 2) if kind == 'home' else (1,)):
                    self.assertTrue([p for p in KIT['porches'] if p['floors'] == floors and kind in (p.get('kinds') or [kind]) and age in (p.get('ages') or [age])], (kind, age, floors))

    def test_age_shows(self):
        """Новый дом целый, старый с дырами и выбитыми окнами."""
        new, worn, old = KIT['ages']
        self.assertEqual((new['holes'], new['broken'], new['patches']), (0, 0, 0))
        self.assertGreater(old['holes'], 0)
        self.assertGreater(old['broken'], worn['broken'])
        self.assertLess(new['sign'], worn['sign'])
        self.assertLess(worn['sign'], old['sign'])

    def test_town(self):
        """В городе есть дома всех трёх возрастов, на продажу только неинтерактивные, дома в ряду не налезают друг на друга."""
        houses = PLAN['houses']
        self.assertEqual({h['age'] for h in houses}, {0, 1, 2})
        for h in houses:
            if h['sale']:
                self.assertIn(h['kind'], ('home', 'ruin'), h['id'])
        self.assertTrue([h for h in houses if h['kind'] == 'ruin' and h['sale']])
        for z in {h['z'] for h in houses}:
            row = sorted((h for h in houses if h['z'] == z), key=lambda h: h['x'])
            for a, b in zip(row, row[1:]):
                self.assertLessEqual(a['x'] + a['wide'] / 2, b['x'] - b['wide'] / 2 + 0.05, (a['id'], b['id']))


if __name__ == '__main__':
    unittest.main()
