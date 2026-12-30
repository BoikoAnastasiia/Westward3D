"""The table for the player must say what the battle model really does."""
from pathlib import Path
from random import Random
import json
import sys
import unittest

ROOT = Path(__file__).parent.parent
sys.path.insert(0, str(ROOT / 'source'))
import battle_trial as battle

TEXT = (ROOT / 'design/STATS.md').read_text(encoding='utf-8')


def row(name):
    line = next(l for l in TEXT.split('\n') if l.startswith(f'| {name} |'))
    return [c.strip() for c in line.strip('|').split('|')][1:]


def span(average):
    return '{}–{}'.format(*battle.damage_range(average))


class StatsTests(unittest.TestCase):
    def test_table_matches_the_model(self):
        scale = range(1, 11)
        self.assertEqual(row('Инициатива: собранности за ход'), [str(battle.focus_gain(i)) for i in scale])
        self.assertEqual(row('Инициатива: запас собранности'), [str(battle.focus_pool(i)) for i in scale])
        step = battle.COMBAT['aim']['skill_step']
        self.assertEqual(row('Меткость: шанс попасть'), [f'{step * (i - 5):+}%'.replace('-', '−') if i != 5 else '0' for i in scale])
        self.assertEqual(row('Подвижность: клеток за ход'), [str(battle.steps(i)) for i in scale])
        self.assertEqual(row('Выносливость: здоровье'), [str(75 + 5 * i) for i in scale])
        stun = battle.COMBAT['close_combat']['stun_per_strength']
        self.assertEqual(row('Сила: оглушить дубинкой'), [f'{stun * i}%' for i in scale])
        m = battle.FOES['melee']
        self.assertEqual(row('Ближний бой: попасть по врагу с навыком 5'),
                         [f"{max(m['minimum'], min(m['maximum'], m['base'] + m['step'] * (i - 5)))}%" for i in scale])

    def test_weapon_damage_in_the_document(self):
        prices = json.loads((ROOT / 'data/design/prices.json').read_text(encoding='utf-8'))['weapons']
        for key, models in battle.MODELS.items():
            self.assertEqual(row(prices[key]['name']), [span(v) for v in models.values()])
        self.assertEqual(row('Метательный нож'), [span(battle.THROW['damage'])])

    def test_roll_stays_in_the_shown_range(self):
        man = battle.fighter()
        fight = battle.Battle([man], [battle.foe('bandit')], 1)
        fight.rng = Random(3)
        low, high = battle.damage_range(24)
        plain = [fight.roll(24, 0) for _ in range(5000)]
        self.assertEqual((min(plain), max(plain)), (low, high))
        self.assertAlmostEqual(sum(plain) / len(plain), 24, delta=.3)
        self.assertEqual(fight.roll(5, 50), 1)

    def test_one_page_lists_every_skill_and_perk(self):
        page = (ROOT / 'design/FIGHTER.md').read_text(encoding='utf-8')
        arsenal = (ROOT / 'design/ARSENAL.md').read_text(encoding='utf-8')
        for title, count in (('## Активные приёмы', 20), ('## Пассивные перки', 10)):
            part = arsenal.split(title + '\n')[1].split('\n## ')[0]
            names = [l.split('|')[1].strip(' *') for l in part.split('\n') if l.startswith('| ')][1:]
            self.assertEqual(len(names), count)
            for name in names:
                self.assertIn(name, page)
            if count == 20:
                self.check_focus(part)

    def check_focus(self, part):
        titles = json.loads((ROOT / 'data/design/people.json').read_text(encoding='utf-8'))['perks']
        titles |= json.loads((ROOT / 'data/design/chapters.json').read_text(encoding='utf-8'))['skill_names']
        rows = [[x.strip(' *') for x in l.split('|')[1:-1]] for l in part.split('\n') if l.startswith('| ')]
        shown = {r[0]: (r[2], r[3]) for r in rows[1:]}
        for key, cost in battle.COMBAT['skill_cost'].items():
            self.assertEqual(shown[titles[key]], (str(cost['focus']), 'Да' if cost['action'] else 'Нет'))
            self.assertLessEqual(cost['focus'], battle.focus_pool(3))
        self.assertEqual(battle.COMBAT['skill_cost']['throw_knife']['focus'], battle.THROW['focus'])
        self.assertEqual(battle.COMBAT['skill_cost']['throw_bottle']['focus'], battle.COMBAT['thrown_bottle']['focus'])

    def test_example(self):
        man = battle.fighter()
        self.assertEqual(man['health'], 95)
        self.assertEqual(battle.chance(battle.COMBAT, 'revolver', 3, 'shot', man['shoot'], 'crude'), 79)


if __name__ == '__main__':
    unittest.main()
