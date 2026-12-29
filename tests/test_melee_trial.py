"""A blow spoils the aim, a stun costs one turn but never two in a row."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'source'))
from battle_trial import foe
from melee_trial import CloseBattle, strong


def pair():
    battle = CloseBattle([dict(strong(1), club=32)], [foe('bandit')], 1)
    return (battle, *battle.units)


class MeleeTest(unittest.TestCase):
    def test_strength_drives_stun(self):
        battle, ours, theirs = pair()
        self.assertEqual(battle.stun(ours, theirs), 25)
        self.assertEqual(battle.stun(dict(ours, strength=10), theirs), 50)
        self.assertEqual(battle.stun(dict(ours, stun=90), theirs), 90)

    def test_knife_never_stuns(self):
        battle, ours, theirs = pair()
        self.assertEqual(battle.stun(theirs, ours), 0)

    def test_stun_costs_one_turn_and_not_two(self):
        battle, ours, theirs = pair()
        theirs['stunned'] = True
        at = theirs['at']
        battle.act(theirs)
        self.assertEqual((theirs['at'], theirs['loaded']), (at, 6))
        self.assertEqual(battle.stun(ours, theirs), 0)
        battle.act(theirs)
        self.assertEqual(battle.stun(ours, theirs), 25)

    def test_blow_spoils_the_next_shot(self):
        battle, ours, theirs = pair()
        battle.cover.clear()
        clean = battle.hit(theirs, (5, 5), ours, (4, 5))
        theirs['shaken'] = True
        self.assertEqual(battle.hit(theirs, (5, 5), ours, (4, 5)), clean - 40)


if __name__ == '__main__':
    unittest.main()
