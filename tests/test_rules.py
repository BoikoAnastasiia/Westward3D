"""Skills, bosses and injuries: the numbers live once and agree with the battle trial."""
from pathlib import Path
import sys
import unittest

sys.path.insert(0, str(Path(__file__).parent.parent / 'source'))
import rules_table as r
from price_catalog import ROOT, read

SKILLS, COMBAT, BOSSES, HURT = read('skills'), read('combat'), read('bosses'), read('injuries')


class RulesTest(unittest.TestCase):
    def test_documents_are_current(self):
        for name in ('ARSENAL', 'CHAPTERS'):
            self.assertEqual((ROOT / 'design' / f'{name}.md').read_text(encoding='utf-8'), r.render(name))

    def test_every_skill_has_two_levels_a_price_and_a_chapter(self):
        self.assertEqual(set(SKILLS['active']), set(COMBAT['skill_cost']))
        self.assertEqual(set(SKILLS['active']), set(r.opened()))
        self.assertEqual((len(SKILLS['active']), len(SKILLS['passive'])), (21, 11))
        for levels in [*SKILLS['active'].values(), *(p['levels'] for p in SKILLS['passive'].values())]:
            self.assertEqual(len(levels), 2)
            self.assertEqual(set(levels[0]), set(levels[0]) & set(levels[1]))
            self.assertNotEqual({k: v for k, v in levels[0].items() if k != 'text'}, {k: v for k, v in levels[1].items() if k != 'text'})

    def test_first_level_is_what_the_battle_trial_uses(self):
        one = {k: v[0] for k, v in SKILLS['active'].items()}
        mode, knife, bottle = COMBAT['aim']['mode'], COMBAT['throwing_knife'], COMBAT['thrown_bottle']
        self.assertEqual((one['aim']['aim_more'], -one['hip']['aim_less'], -one['random_fire']['aim_less']), (mode['aimed'], mode['hip'], mode['hip']))
        self.assertEqual(one['random_fire']['shots'], COMBAT['random_fire']['shots'])
        self.assertEqual({k: one['throw_knife'][k] for k in knife}, knife)
        self.assertEqual({k: one['throw_bottle'][k] for k in bottle}, bottle)
        self.assertEqual({k: one['mark'][k] for k in COMBAT['mark']}, COMBAT['mark'])
        self.assertEqual((one['sand']['blind_percent'], one['sand']['uses']), (COMBAT['aim']['blind_percent'], COMBAT['sand']['uses_per_battle']))
        self.assertEqual((one['fast_reload']['focus'], one['fast_reload']['usual']), (COMBAT['skill_cost']['fast_reload'], COMBAT['action_cost']['reload']))

    def test_perks_agree_with_the_battle_trial(self):
        p = {k: v['levels'] for k, v in SKILLS['passive'].items()}
        close, heal = COMBAT['close_combat'], COMBAT['healing']
        self.assertEqual([x['stun_percent'] for x in p['heavy_hand']], close['heavy_hand_percent'])
        self.assertEqual(p['steady_hand'][0]['usual'], close['shaken'])
        self.assertEqual([x['bandage_percent'] for x in p['medic']], heal['bandage_percent'][1:])
        self.assertEqual([x['root_percent'] for x in p['medic']], [heal['root_percent'] * n for n in heal['root_turns'][1:]])

    def test_bosses_follow_the_chapters(self):
        foes = read('enemies')
        for b, c in zip(BOSSES['bosses'], read('chapters')['chapters'], strict=True):
            self.assertEqual(len(b['phases']), c['phases'], b['chapter'])
            skill = b['phases'][0].get('skill')
            if skill:
                self.assertIn(skill, c['after_win']['skills'])
        five, six = BOSSES['bosses'][4]['phases'][0], BOSSES['bosses'][5]['phases'][0]
        self.assertEqual([five['dynamite'], five['near']], foes['dynamite_health_percent'])
        self.assertEqual((six['poison'], six['turns']), (foes['wound']['poison'], foes['wound']['turns']))
        self.assertEqual(BOSSES['rules']['helpers'], foes['bands']['boss']['foes'])
        self.assertEqual(BOSSES['rules']['helpers_flee_percent'], foes['leader_flee_percent'])

    def test_injuries(self):
        self.assertEqual(set(HURT['injury']['stats']), set(read('people')['limits']['stat_caps']))
        self.assertIn(HURT['injury']['deadly_below_lowest'], HURT['injury']['stats'])
        self.assertEqual(HURT['downed']['focus'], COMBAT['action_cost']['bandage'])
        days = [level.get('injury_days') for level in read('chapters')['buildings']['infirmary']['levels']]
        self.assertEqual((HURT['healing']['bed_days_per_point'], days), (7, [2, 2, 1]))
        outcomes = read('reputation')['outcomes']
        self.assertEqual((HURT['party_dead']['reputation'], HURT['last_stand']['reputation']), (outcomes['wipeout'], outcomes['last_stand']))


if __name__ == '__main__':
    unittest.main()
