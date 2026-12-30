import json,sys,unittest
from pathlib import Path
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root/'source'))
from turn_trial import Turn
from combat_trial import chance
rules=json.loads((root/'data/design/combat.json').read_text())
class Trial(unittest.TestCase):
    def test_mobility(self):
        for m,n in enumerate([2,2,3,3,4,4,5,5,6,6],1):
            t=Turn(mobility=m,perks=('dash',)).play('step').play('dash')
            self.assertEqual((t.steps,t.next_turn().steps),(n+1,n))
        for m in (0,11,3.5):
            with self.assertRaises(ValueError):Turn(mobility=m)
        for key,n in dict(Guide=4,Guard=3,Bandit=3,Raider=5).items():
            self.assertEqual(Turn(mobility=rules['examples'][key]['mobility']).steps,n)

    def test_belt(self):
        with self.assertRaises(ValueError):Turn(belt=('smoke','fire'))
        for item in rules['turn_trial']['throwables']:
            t=Turn(quartermaster=True,belt=(item,'flash'))
            with self.assertRaises(ValueError):t.throw(item,5)
            with self.assertRaises(ValueError):t.throw(item,3,False)
            t=t.throw(item,4)
            self.assertEqual(t.next_turn().belt,('flash',))
            with self.assertRaises(ValueError):t.play('shot')

    def test_progress(self):
        from turn_trial import progression
        p=json.loads((root/'data/design/people.json').read_text())
        stats=dict(mobility=8,endurance=5)
        t=progression(p,4500,stats,['mobility']*2,['aim','dash','hip'],['tracker','watch','medic','marksman'])
        self.assertEqual((t['rank'],t['points'],t['slots'],t['stats']['mobility']),(6,8,1,10))
        self.assertEqual(progression(p,7000,stats)['points'],12)
        # A single rank may put both points into one stat.
        self.assertEqual(progression(p,300,stats,['endurance']*2)['stats']['endurance'],7)
        with self.assertRaises(ValueError):progression(p,0,stats,['mobility'])
        with self.assertRaises(ValueError):progression(p,4500,stats,['mobility']*3)
        with self.assertRaises(ValueError):progression(p,4500,stats,(),['aim','hip','dash','push','sand'])
        with self.assertRaises(ValueError):Turn().play('aim')

    def test_ranks(self):
        limits=json.loads((root/'data/design/people.json').read_text())['limits']
        for xp,n in [(0,2),(1599,2),(1600,3),(4499,3),(4500,4),(7000,4)]:
            self.assertEqual(sum(xp>=v for v in limits['perk_unlock_xp']),n)

    def test_hunt(self):
        self.assertEqual(chance(rules,'bow',5,small=True,grass=True),27)
        self.assertEqual(chance(rules,'bow',2,'aimed',small=True),74)
        t=Turn(perks=('aim','fast_reload'),loaded=1,capacity=1,spare=5)
        for move in ('step','step','step','aim','end'):t=t.play(move)
        t=t.next_turn().play('fast_reload').play('shot')
        self.assertEqual((t.loaded,t.spare,t.focus),(0,4,0))

    def test_shot_and_bandage_never_share_a_turn(self):
        t=Turn(focus=10)
        with self.assertRaises(ValueError):t.play('bandage').play('shot')
        with self.assertRaises(ValueError):t.play('shot').play('bandage')
        self.assertEqual(Turn(perks=('throw_knife',)).play('bandage').play('throw_knife').focus,0)
        with self.assertRaises(ValueError):Turn().play('reload').play('shot')

    def test_mine(self):
        self.assertEqual(chance(rules,'revolver',4,cover='low'),56)
        self.assertEqual(chance(rules,'revolver',3,'aimed'),99)
        t=Turn(perks=("aim","hip"),initiative=6)
        for move in ('step','step','aim','step'):t=t.play(move)
        self.assertEqual((t.steps,t.action,t.focus,t.loaded),(0,False,0,5))
        with self.assertRaises(ValueError):t.play('shot')
        self.assertEqual(t.next_turn().play('shot').play('hip').loaded,3)
    def test_limits(self):
        t=Turn(perks=('sand',)).play('sand').next_turn()
        with self.assertRaises(ValueError):t.play('sand')
        with self.assertRaises(ValueError):t.play('watch').play('step')
        self.assertEqual(t.next_turn().next_turn().focus,8)
        with self.assertRaises(ValueError):Turn(perks=('aim',),loaded=0).play('aim')
        with self.assertRaises(ValueError):Turn(perks=('dash',)).play('dash').play('dash')
        self.assertFalse(Turn(perks=('knockout',)).play('knockout').action)
if __name__=='__main__':unittest.main()
