import sys
import unittest
from unittest import mock
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / 'source'))
import battle_trial as battle


class BattleTrial(unittest.TestCase):
    def won(self, party, foes, **k):
        return battle.trial(party, foes, 80, **k)['won']

    def test_same_seed_same_battle(self):
        run = lambda: battle.Battle([battle.fighter()], [battle.foe('bandit')], 7).run()
        self.assertEqual(run(), run())

    def test_twins_are_even(self):
        won = 0
        for seed in range(200):
            won += battle.Battle([battle.fighter()], [dict(battle.fighter(), name='twin')], seed).run()['won']
        self.assertTrue(75 < won < 125, won)

    def test_letter_range_is_honest(self):
        for chapter in range(1, 11):
            low, high = battle.FOES['chapters'][chapter - 1]['ranks']
            for band, rule in battle.FOES['bands'].items():
                sizes = set()
                for seed in range(60):
                    foes = battle.band_foes(chapter, band, battle.Random(seed))
                    bosses = [f for f in foes if f.get('leader')]
                    self.assertEqual(len(bosses), int(bool(rule.get('leader'))))
                    others = [f for f in foes if not f.get('leader')]
                    sizes.add(len(others))
                    self.assertTrue(all(low <= f['rank'] <= high for f in others))
                    self.assertTrue(all(battle.FOES['from_chapter'][f['name']] <= chapter for f in others))
                self.assertEqual(sizes, set(rule['foes']))

    def test_first_chapter_has_only_novices(self):
        for band in battle.FOES['bands']:
            for seed in range(40):
                self.assertEqual({f['rank'] for f in battle.band_foes(1, band, battle.Random(seed))}, {1})

    def test_bandage_heals_a_share_of_health(self):
        for endurance, health in ((2, 85), (5, 100), (10, 125)):
            man = dict(battle.fighter(), endurance=endurance, health=health)
            fight = battle.Battle([man], [battle.foe('bandit')], 1)
            u = fight.units[0]
            u['hp'] = 10
            self.assertTrue(fight.help(u))
            self.assertAlmostEqual(u['hp'], 10 + health * .35)

    def test_vials_heal_a_fixed_number(self):
        for kind, gain in (('balm_1', 30), ('balm_5', 125)):
            for endurance, health in ((2, 85), (10, 125)):
                man = dict(battle.fighter(), endurance=endurance, health=health, medicine=kind)
                u = battle.Battle([man], [battle.foe('bandit')], 1).units[0]
                u.update(hp=10, bleed=[3])
                fight = battle.Battle([man], [battle.foe('bandit')], 1)
                self.assertTrue(fight.help(u))
                self.assertEqual(u['hp'], min(health, 10 + gain))
                self.assertTrue(u['bleed'])

    def test_root_heals_slowly_and_keeps_the_action(self):
        fight = battle.Battle([dict(battle.fighter(), medicine='root')], [battle.foe('bandit')], 1)
        u = fight.units[0]
        u.update(hp=10, focus=6)
        self.assertFalse(fight.help(u))
        self.assertEqual(u['focus'], battle.COST['shot'])
        for _ in range(5):
            fight.tick(u)
        self.assertAlmostEqual(u['hp'], 10 + u['health'] * .3)

    def test_brew_heals_everything_but_takes_the_action(self):
        fight = battle.Battle([dict(battle.fighter(), medicine='brew')], [battle.foe('bandit')], 1)
        u = fight.units[0]
        u.update(hp=5, focus=6)
        self.assertTrue(fight.help(u))
        for _ in range(3):
            fight.tick(u)
        self.assertEqual(u['hp'], u['health'])

    def test_whiskey_is_a_shield_that_spoils_the_aim(self):
        fight = battle.Battle([dict(battle.fighter(), medicine='whiskey')], [battle.foe('bandit')], 1)
        u, e = fight.units
        fight.cover, u['at'], e['at'], u['focus'] = {}, (3, 3), (5, 3), 2
        before = fight.hit(u, u['at'], e, e['at'])
        self.assertFalse(fight.help(u))
        self.assertEqual(fight.hit(u, u['at'], e, e['at']), before - 20)
        fight.hurt(u, u['health'] * .5)
        self.assertEqual(u['hp'], u['health'])
        u['extra'] = 10
        for _ in range(3):
            fight.tick(u)
        self.assertEqual((u['extra'], u['hp']), (0, u['health']))
        self.assertEqual(fight.hit(u, u['at'], e, e['at']), before)

    def test_better_balm_heals_more(self):
        heal = battle.HEAL
        for key in ('balm_health', 'balm_cents', 'balm_chapter'):
            self.assertEqual(heal[key], sorted(set(heal[key])))
            self.assertEqual(len(heal[key]), 5)

    def test_parts_raise_damage_and_aim(self):
        man, enemy = battle.fighter(), battle.foe('bandit')
        fight = battle.Battle([man], [enemy], 1)
        u, e = fight.units
        fight.cover, u['at'], e['at'] = {}, (3, 3), (8, 3)
        power, hit = fight.power(u, e), fight.hit(u, u['at'], e, e['at'])
        u['parts'] = ('damage', 'aim')
        self.assertEqual((fight.power(u, e), fight.hit(u, u['at'], e, e['at'])), (power + 3, hit + 8))

    def test_thrown_knife_costs_focus_and_runs_out(self):
        fight = battle.Battle([dict(battle.fighter(), perks={'throw'})], [battle.foe('bandit')], 1)
        u, e = fight.units
        fight.cover, u['at'], e['at'], e['hp'] = {}, (3, 3), (5, 3), 1000
        for _ in range(5):
            u['focus'] = 2
            fight.throw(u)
        self.assertEqual(u['thrown'], 3)
        self.assertFalse(e['bleed'])
        self.assertLess(e['hp'], 1000)

    def test_foes_carry_medicine_too(self):
        seen = {battle.foe('bandit', rng=battle.Random(s))['medicine'] for s in range(60)}
        self.assertEqual(seen, set(battle.FOES['medicine_percent']))

    def test_more_people_help(self):
        for chapter in (1, 10):
            few, many = (battle.chapter_trial(chapter, '3-4', n, 50)['won'] for n in (2, 4))
            self.assertLess(few + .3, many)

    def test_outfit_follows_rank(self):
        battle.fighter(rank=1, outfit=(2,))
        with self.assertRaises(ValueError):
            battle.fighter(rank=1, outfit=(3,))

    def test_foes_are_built_like_us(self):
        limits = battle.PEOPLE['limits']
        for seed in range(300):
            e = battle.foe('bandit', 1 + seed % 7, battle.Random(seed))
            stats = [e[k] for k in ('strength', 'endurance', 'initiative', 'shoot', 'melee', 'mobility')]
            self.assertEqual(sum(stats), limits['novice_total'] + limits['points_per_rank'] * (e['rank'] - 1))
            self.assertTrue(all(2 <= v <= 10 for v in stats))
            self.assertEqual(e['rank'], 1 + seed % 7)
            self.assertLessEqual(abs(e['outfit'][0] - e['rank']), 1)
            self.assertLessEqual(len(e['outfit'][1]), 3)

    def test_foes_do_not_depend_on_the_party(self):
        self.assertEqual(battle.foe('leader', 3, battle.Random(5)), battle.foe('leader', 3, battle.Random(5)))
        self.assertEqual(battle.foe('wolf', 7), battle.foe('wolf', 1))

    def test_outfit_upgrades(self):
        plain, leather = battle.armor(2), battle.armor(2, ('tough',))
        self.assertEqual(leather['blow'] - plain['blow'], 3)
        self.assertEqual(leather['bullet'], leather['blow'])
        rows = [[battle.armor(n, u) for n in range(1, 8)] for u in ((), ('tough',))]
        self.assertEqual([a['blow'] for a in rows[0]], [1, 2, 3, 5, 6, 8, 9])
        self.assertEqual([a['blow'] for a in rows[1]], [4, 5, 6, 8, 9, 11, 12])
        self.assertEqual([a['bullet'] for a in rows[1]], [4, 5, 6, 11, 12, 14, 15])
        with self.assertRaises(ValueError):
            battle.armor(1, ('guard',) * 2)
        guard = battle.armor(2, ('guard',))
        self.assertEqual((guard['fire'] - plain['fire'], guard['bleed'], guard['bullet']), (8, 50, plain['bullet']))
        plain, more = ([battle.vials(n, u) for n in range(1, 8)] for u in ((), ('pouch',)))
        self.assertEqual((plain[0], more[0], more[-1]), (1, 3, 8))
        self.assertEqual(plain, sorted(plain))

    def test_rock_blocks_and_cover_helps(self):
        b = battle.Battle([battle.fighter()], [battle.foe('bandit')], 1)
        u, e = b.units
        b.cover = {}
        u['at'], e['at'] = (0, 0), (4, 0)
        clear = b.hit(u, u['at'], e, e['at'])
        b.cover = {(3, 0): 'low'}
        self.assertEqual(clear - b.hit(u, u['at'], e, e['at']), 20)
        b.cover = {(2, 0): 'rock'}
        self.assertEqual(b.hit(u, u['at'], e, e['at']), 0)


class WeaponTest(unittest.TestCase):
    def test_blood_takes_a_share_and_poison_a_number_for_three_turns(self):
        for health in (85, 100, 200):
            for wound, value, turn in (('bleed', [3], round(health / 20)), ('bleed', [3, 3], round(health / 10)), ('poison', [3], 10), ('poison', [3, 3], 20)):
                b, u, e = self.fight('revolver')
                u.update(hp=health, health=health, **{wound: value})
                for _ in range(5):
                    b.tick(u)
                self.assertEqual(health - u['hp'], 3 * turn)

    def test_wounds_add_up_to_three_and_a_bandage_closes_all(self):
        b, u, e = self.fight('revolver')
        for n in (1, 2, 3, 3):
            b.hurt(u, 0, True)
            self.assertEqual(len(u['bleed']), n)
        u.update(hp=10, medicine='bandage', focus=6)
        b.help(u)
        self.assertFalse(u['bleed'])

    def test_one_vial_poisons_one_hit(self):
        b, u, e = self.fight('bow')
        b.cover = {}
        u.update(coated=True, at=(0, 0), strength=9)
        e['at'] = (3, 0)
        e.update(hp=10000)
        e['marked'] = u['side']
        b.attack(u, e)
        self.assertEqual((e['poison'], u['coated']), ([3], False))
        e['marked'] = u['side']
        b.attack(u, e)
        self.assertEqual(e['poison'], [3])
        u['coated'] = True
        e['marked'] = u['side']
        b.attack(u, e)
        self.assertEqual(e['poison'], [3, 3])

    def test_mark_makes_the_next_shot_sure_and_stronger(self):
        b, u, e = self.fight('revolver', perks={'mark'})
        u['at'], e['at'] = (0, 0), (5, 0)
        self.assertLess(b.hit(u, u['at'], e, e['at']), 100)
        e['marked'] = u['side']
        self.assertEqual(b.hit(u, u['at'], e, e['at']), 100)
        friend = dict(u)
        self.assertEqual(b.hit(friend, u['at'], e, e['at']), 100)
        b.attack(friend, e, 'shot')
        self.assertIsNone(e['marked'])
        self.assertLess(b.hit(u, u['at'], e, e['at']), 100)

    def test_nobody_overspends_focus(self):
        for seed in range(12):
            party = [battle.fighter(k, 5, weapon=w) for k, w in (('soldier', 'revolver'), ('trapper', 'rifle'), ('drover', 'shotgun'))]
            for p in party:
                p['perks'] = {'aim', 'hip', 'mark', 'throw'}
            fight = battle.Battle(party, battle.band_foes(9, '3-4', battle.Random(seed)), seed)
            act = fight.act
            def checked(u):
                act(u)
                self.assertGreaterEqual(u['focus'], 0)
            fight.act = checked
            fight.run()

    def test_bottle_never_runs_out_and_may_stun(self):
        b, u, e = self.fight('revolver', perks={'bottle'})
        u['at'], e['at'], e['hp'] = (0, 0), (2, 0), 10000
        stunned = 0
        for _ in range(400):
            u['focus'], e['stunned'] = 3, False
            b.throw(u)
            self.assertEqual(u['focus'], 0)
            stunned += e['stunned']
        self.assertTrue(60 < stunned < 120)
        e.update(stunned=True)
        b.act(e)
        self.assertEqual((e['stunned'], e['steady'], e['at']), (False, True, (2, 0)))

    def fight(self, weapon, **more):
        b = battle.Battle([dict(battle.fighter(weapon=weapon, quality='standard'), **more)], [battle.foe('bandit')], 1)
        b.cover = {}
        return b, *b.units

    def test_buckshot_is_deadly_only_close(self):
        b, u, e = self.fight('shotgun')
        raw = [b.raw(u, d) for d in range(1, 6)]
        self.assertEqual(raw, sorted(raw, reverse=True))
        self.assertGreaterEqual(raw[0], 50)
        self.assertLess(raw[-1], 20)
        b, u, e = self.fight('rifle')
        self.assertEqual(b.raw(u, 1), b.raw(u, 9))

    def test_bow_wants_strength_and_aim(self):
        for weapon, stronger, better in (('bow', 9, 24), ('rifle', 0, 12)):
            b, u, e = self.fight(weapon, strength=5, shoot=5)
            u['at'], e['at'] = (0, 0), (6, 0)
            raw, hit = b.raw(u), b.hit(u, u['at'], e, e['at'])
            u.update(strength=8, shoot=8)
            self.assertEqual((b.raw(u) - raw, b.hit(u, u['at'], e, e['at']) - hit), (stronger, better))

    def test_archer_shoots_in_the_open(self):
        for weapon, open_after in (('bow', True), ('rifle', False)):
            b, u, e = self.fight(weapon)
            u['at'], e['at'] = (0, 0), (3, 0)
            b.act(u)
            self.assertEqual(u['exposed'], open_after)
        b, u, e = self.fight('rifle')
        u['at'], e['at'] = (0, 0), (3, 0)
        b.cover = {(2, 0): 'high'}
        hidden = b.hit(u, u['at'], e, e['at'])
        e['exposed'] = True
        self.assertGreater(b.hit(u, u['at'], e, e['at']), hidden)

    def test_only_a_revolver_fires_at_random(self):
        for weapon, fires in (('revolver', True), ('rifle', False), ('bow', False)):
            b, u, e = self.fight(weapon, perks={'random_fire'})
            u['at'], e['at'], u['focus'], u['loaded'] = (0, 0), (2, 0), 8, 6
            e['hp'] = 10 ** 6
            self.assertEqual(b.spray(u, e, 'shot'), fires)
            self.assertEqual((u['loaded'], u['focus']), (2, 1) if fires else (6, 8))

    def test_a_machete_takes_arms_and_legs(self):
        rule = battle.COMBAT['weapon_skills']['machete']
        with mock.patch.dict(rule, cut_percent=100):
            for ours in (False, True):
                b, u, e = self.fight('knife')
                u, e = (e, u) if ours else (u, e)
                e['weapon'] = 'revolver'
                b.cut(u, e)
                self.assertEqual((e['weapon'], e['gone'], len(e['bleed'])), ('knife', False, 1))
                b.cut(u, e)
                self.assertTrue(e['gone'] and e['dead'])
            b, u, e = self.fight('knife')
            e.update(leader=True, hp=10 ** 6)
            aim = b.hit(e, (0, 0), u, (5, 0))
            b.cut(u, e)
            self.assertEqual(aim - b.hit(e, (0, 0), u, (5, 0)), rule['leader_aim_less'])
            left = e['hp']
            b.cut(u, e)
            self.assertLess(e['hp'], left)
            self.assertFalse(e['gone'])
            for animal, cells in (('bear', [2, 1, 0]), ('wolf', [0, 0, 0])):
                b = battle.Battle([battle.fighter(weapon='knife')], [battle.foe(animal)], 1)
                u, e = b.units
                walked = []
                for _ in cells:
                    b.cut(u, e)
                    walked.append(battle.pace(e))
                self.assertEqual(walked, cells)

    def test_buckshot_kills_a_neighbour_but_not_a_leader(self):
        with mock.patch.dict(battle.COMBAT['weapon_skills']['shotgun'], kill_percent=100):
            for leader, far, falls in ((False, 1, True), (True, 1, False), (False, 2, False)):
                b, u, e = self.fight('shotgun')
                u['at'], e['at'], e['leader'] = (0, 0), (far, 0), leader
                b.gun_skill(u, e)
                self.assertEqual(e['down'], falls)

    def test_an_arrow_pins_for_one_turn(self):
        with mock.patch.dict(battle.COMBAT['weapon_skills']['bow'], pin_percent=100):
            b, u, e = self.fight('bow')
            b.gun_skill(u, e)
            self.assertEqual(b.reachable(e), {e['at']})
            b.tick(e)
            self.assertGreater(len(b.reachable(e)), 1)

    def beast(self, *kinds, people=1):
        b = battle.Battle([battle.fighter() for _ in range(people)], [battle.foe(k) for k in kinds], 1)
        b.cover = {}
        return b, b.units[:people], b.units[people:]

    def test_a_cougar_bites_the_loner_and_leaves(self):
        b, (one, two, three), (cat,) = self.beast('cougar', people=3)
        one['at'], two['at'], three['at'], cat['at'] = (0, 0), (1, 0), (5, 5), (8, 5)
        with mock.patch.object(b, 'attack') as bite:
            self.assertTrue(b.pounce(cat))
        self.assertIs(bite.call_args[0][1], three)
        self.assertGreater(battle.distance(cat['at'], three['at']), 1)
        self.assertLessEqual(battle.distance(cat['at'], (8, 5)), 5)

    def test_beasts_have_their_own_skills(self):
        r = battle.FOES['animal_skills']
        b, _, (wolf, leader) = self.beast('wolf', 'wolf_leader')
        self.assertEqual(b.bite(wolf), wolf['bite'] + r['leader_bite'])
        leader['gone'] = True
        self.assertEqual(b.bite(wolf), wolf['bite'])
        b, _, (bear,) = self.beast('grizzly')
        calm, bear['hp'] = b.bite(bear), bear['health'] * .4
        self.assertEqual(b.bite(bear), calm * 3 // 2)
        b, (man,), (snake,) = self.beast('rattlesnake')
        man['at'], snake['at'] = (0, 0), (1, 0)
        with mock.patch.object(b, 'hit', return_value=100):
            b.attack(snake, man)
        self.assertEqual(man['poison'], [3])
        self.assertFalse(any(b.cut(man, snake) for _ in range(30)))

    def test_small_beasts_annoy_and_prey_dodges(self):
        r = battle.FOES['animal_skills']
        b, (man,), (skunk,) = self.beast('skunk')
        man['at'], skunk['at'] = (0, 0), (1, 0)
        aim = b.hit(man, (0, 0), skunk, (3, 0))
        with mock.patch.object(b, 'hit', return_value=100):
            b.attack(skunk, man)
        self.assertEqual(aim - b.hit(man, (0, 0), skunk, (3, 0)), r['stink_aim_less'])
        b, _, (rat, spiny) = self.beast('rat', 'porcupine')
        with mock.patch.object(b, 'hit', return_value=100):
            b.attack(rat, spiny)
        self.assertEqual(rat['hp'], rat['health'] - r['spines_damage'])
        for x in battle.FOES['prey'].values():
            self.assertLess(battle.chance(battle.COMBAT, 'revolver', 3, dodge=x['dodge']), 65)

    def test_prey_is_shot_from_afar(self):
        b, (man,), (hare,) = self.beast('rat')
        hare.update(prey=True, dodge=battle.FOES['prey']['rabbit']['dodge'])
        close, far = (b.hit(man, (0, 0), hare, (x, 0)) for x in (1, 3))
        self.assertEqual(close, battle.FOES['prey_close_percent'])
        self.assertGreater(far, 5 * close)

    def test_a_miss_wears_the_cover_out(self):
        b, u, e = self.fight('revolver')
        u['at'], e['at'], b.cover = (0, 0), (3, 0), {(2, 0): 'low'}
        with mock.patch.object(b, 'hit', return_value=0):
            shots = 0
            while b.cover and shots < 9:
                b.attack(u, e)
                shots += 1
        self.assertIn(shots, (2, 3, 4))
        self.assertEqual(e['hp'], e['health'])
        for weapon, wood, stone in (('revolver', 40, 10), ('axe', 80, 10), ('maul', 40, 40)):
            self.assertEqual([battle.cover_loss(40, weapon, x) for x in ('wood', 'stone')], [wood, stone])

    def test_only_a_rifle_gives_the_aimed_shot(self):
        self.assertEqual([w for w in ('revolver', 'rifle', 'shotgun', 'bow') if battle.aims(dict(weapon=w, perks={'aim'}))], ['rifle'])

    def test_bow_needs_no_reload(self):
        for weapon, left in (('bow', 1), ('rifle', 0)):
            b, u, e = self.fight(weapon)
            u['at'], e['at'] = (0, 0), (2, 0)
            b.attack(u, e)
            self.assertEqual(u['loaded'], left)


if __name__ == '__main__':
    unittest.main()
