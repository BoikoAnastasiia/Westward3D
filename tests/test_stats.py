"""The table for the player must say what the battle model really does."""
from pathlib import Path
from random import Random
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
        self.assertEqual(row('Инициатива: удачный удар'), [f'{battle.lucky_chance(i)}%' for i in scale])
        self.assertEqual(row('Подвижность: клеток за ход'), [str(battle.steps(i)) for i in scale])
        self.assertEqual(row('Выносливость: здоровье'), [str(75 + 5 * i) for i in scale])
        stun = battle.COMBAT['close_combat']['stun_per_strength']
        self.assertEqual(row('Сила: оглушить дубинкой'), [f'{stun * i}%' for i in scale])
        m = battle.FOES['melee']
        self.assertEqual(row('Ближний бой: попасть по врагу с навыком 5'),
                         [f"{max(m['minimum'], min(m['maximum'], m['base'] + m['step'] * (i - 5)))}%" for i in scale])

    def test_weapon_damage_in_the_document(self):
        names = dict(revolver='Револьвер', rifle='Винтовка', shotgun='Дробовик', bow='Лук', knife='Нож')
        for key, name in names.items():
            self.assertEqual(row(name), [span(v) for v in battle.MODELS[key].values()])
        close = battle.COMBAT['close_combat']
        for name, value in (('Дубинка', close['blunt']['club']), ('Кувалда', close['blunt']['maul']),
                            ('Топор', close['blades']['axe']), ('Сабля', close['blades']['sabre']),
                            ('Метательный нож', battle.THROW['damage']), ('Дробовик вплотную', 90)):
            self.assertEqual(row(name), [span(value)])

    def test_roll_stays_in_the_shown_range(self):
        man = battle.fighter()
        fight = battle.Battle([man], [battle.foe('bandit')], 1)
        fight.rng = Random(3)
        low, high = battle.damage_range(24)
        plain = [fight.roll(dict(man, initiative=0), 24, 0) for _ in range(5000)]
        self.assertEqual((min(plain), max(plain)), (low, high))
        self.assertAlmostEqual(sum(plain) / len(plain), 24, delta=.3)
        lucky = [fight.roll(dict(man, initiative=10), 24, 0) for _ in range(5000)]
        self.assertAlmostEqual(sum(d > high for d in lucky) / len(lucky), .3 * 10 / 13, delta=.04)
        self.assertEqual(fight.roll(man, 5, 50), 1)

    def test_mark_is_sure_lucky_and_once_a_battle(self):
        man = dict(battle.fighter(), initiative=0, shoot=1, perks={'mark'})
        fight = battle.Battle([man], [battle.foe('bandit')], 1)
        u, e = fight.units
        e.update(hp=1000, health=1000)
        fight.cover = {}
        u['at'], e['at'] = (2, 5), (8, 5)
        low, high = battle.damage_range(fight.raw(u))
        fight.act(u)
        self.assertTrue(low * 3 // 2 <= 1000 - e['hp'] <= high * 3 // 2)
        for _ in range(6):
            fight.act(u)
        self.assertEqual(u['marked'], 1)

    def test_example(self):
        man = battle.fighter()
        self.assertEqual(man['health'], 95)
        self.assertEqual(battle.chance(battle.COMBAT, 'revolver', 3, 'shot', man['shoot'], 'crude'), 79)
        self.assertEqual(battle.lucky_chance(man['initiative']), 15)


if __name__ == '__main__':
    unittest.main()
