"""Run from Westward3D with python3 -B tests/test_design.py."""
import sys
import unittest
from random import Random
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'source'))
import check_design as design
from construction_trial import check_site, work
from ranch_trial import grow_road_skills
from ranch_trial import start_local_hunt, finish_local_hunt, member_day
from ranch_trial import award_trip_xp, rank_index, depart, idle_day, travel_rate, weekly_visit, novice_stats, recruit_tier
import combat_trial as battle
import interior_trial as room
from reputation_trial import Standing
from day_trial import return_hour, schedule, arrival, stock, lost_items
from resource_table import render
from ranch_trial import contract_quote, harvest_trial, dialogue_available, livestock_day, can_hire, hunting_days, evening


class DesignTests(unittest.TestCase):
    def setUp(self):
        self.r,self.p,self.w = design.load()

    def bad_world(self):
        with self.assertRaises(ValueError):
            design.validate_world(self.r,self.w)

    def bad_person(self):
        with self.assertRaises(ValueError):
            design.validate_people(self.r,self.p)

    def test_road_skills_grow_with_rank(self):
        people = design.read('people')
        base = people['roles']['guard']['base']
        self.assertEqual(grow_road_skills(people, base, 'notice', 0, 0, Random(1)), base)
        for seed in range(50):
            ace = grow_road_skills(people, base, 'notice', 0, 6, Random(seed))
            self.assertTrue(1 <= sum(ace.values()) - sum(base.values()) <= 6)
            self.assertLessEqual(max(ace.values()), 5)
        grown = lambda uses: sum(grow_road_skills(people, base, 'notice', 0, 1, Random(s), uses)['care'] > base['care']
                                 for s in range(500))
        self.assertGreater(grown(dict(care=6)), 2 * grown({}))
        self.assertEqual(grown(dict(care=6)), grown(dict(care=60)))
        full = dict.fromkeys(base, 5)
        self.assertEqual(grow_road_skills(people, full, 'notice', 0, 6, Random(1)), full)

    def test_no_transfer_at_shared_stop(self):
        self.assertEqual(design.eligible(self.w),
                         {'p1':{'w1':'test_1','w2':'test_2'},'p2':{'w2':'test_3'}})

    def test_broken_sequence(self):
        self.w['itineraries']['test_1']['stages'].remove('c')
        self.bad_world()

    def test_no_year_gates(self):
        for group in ('places','stages','itineraries'):
            entry = next(iter(self.w[group].values()))
            entry['years'] = [1850,1880]
            self.bad_world()
            del entry['years']

    def test_conflict(self):
        self.w['itineraries']['other'] = self.w['itineraries']['test_1']
        self.bad_world()

    def test_no_valid_port(self):
        self.w['itineraries'].clear()
        self.w['stages'].clear()
        self.bad_world()

    def test_limits(self):
        self.w['stages']['a']['risk_pct']=101
        self.bad_world()

    def test_duplicate_perk(self):
        self.p['examples']['Guide']['perks']=['aim','aim']
        self.bad_person()

    def test_extra_perk(self):
        self.p['examples']['Guard']['perks'].append('dash')
        self.bad_person()

    def test_unknown_check(self):
        self.p['passives']['watch']['check']='missing'
        self.bad_person()

    def test_veteran_stays_home(self):
        self.r['agreed']['campaign']['owner_can_deploy'] = True
        self.bad_person()

    def test_wipeout_does_not_end_campaign(self):
        self.r['agreed']['campaign']['expedition_wipeout'] = 'game_over'
        self.bad_person()

    def test_ranch_progress_persists(self):
        self.r['agreed']['campaign']['retain_ranch_progress'] = False
        self.bad_person()

    def test_ranch_limits(self):
        ranch = design.read('ranch')
        ranch['projects']['quarters']['add']['staff_capacity'] += 1
        with self.assertRaisesRegex(ValueError,'пределы'):
            design.validate_ranch(self.r,ranch)

    def test_ranch_cycle(self):
        ranch = design.read('ranch')
        ranch['projects']['roof']['requires'] = ['quarters']
        with self.assertRaisesRegex(ValueError,'Цикл'):
            design.validate_ranch(self.r,ranch)

    def test_ranch_recovery(self):
        for key,value in [('cash_required_cents',1),('required_projects',['roof']),
                          ('requires_consumables',True),('requires_hired_staff',True)]:
            with self.subTest(key=key):
                ranch = design.read('ranch')
                ranch['recovery'][key] = value
                with self.assertRaises(ValueError):
                    design.validate_ranch(self.r,ranch)

    def test_opening_stash(self):
        r = design.read('ranch')
        self.assertEqual(hunting_days(r,0),(200,2))
        self.assertEqual(hunting_days(r,0,rebuilding=True),(0,0))
        for cash in (0,2*r['upkeep']['hire_cents']):
            r['start']['treasury_cents'] = cash
            with self.assertRaises(ValueError):
                design.validate_ranch(self.r,r)

    def test_first_hunt(self):
        r = design.read('ranch')
        self.assertFalse(can_hire(r,False,2000,10,1))
        self.assertFalse(can_hire(r,True,0,10,1))
        self.assertFalse(can_hire(r,True,2000,0,1))
        cash, food = hunting_days(r,1)
        self.assertTrue(can_hire(r,True,cash,food,1))
        self.assertEqual(cash-r['upkeep']['hire_cents'],300)
        self.assertEqual(evening(r,food,1,0),(4,0,0))
        self.assertFalse(can_hire(r,True,2000,5,0))

    def test_rebuild_week(self):
        r = design.read('ranch')
        u = r['upkeep']
        self.assertGreaterEqual(r['start']['reserve_water'],14*u['water_per_person_day'])
        for sold,remaining in enumerate([1,0,-1]):
            cash, food = hunting_days(r,5,sold,rebuilding=True)
            self.assertGreaterEqual(cash,2*u['hire_cents']+14*u['base_travel_cents'])
            self.assertEqual(food-14*u['food_per_person_day'],remaining)

    def test_unconscious_days(self):
        r = design.read('ranch')
        self.assertEqual(evening(r,1,1,1),(0,0,0))
        for water,expected in [(0,2),(2,0)]:
            missed, halves = 0, 2
            for day in range(1,r['recovery']['owner_recovery_days']+1):
                out = livestock_day(r,['coop'],day,hens=5,horses=0,halves=halves)
                food, water, missed = evening(r,out['halves']//2,water,missed)
                halves = 2*food+out['halves']%2
            self.assertEqual(missed,expected)

    def test_resource_table(self):
        path = design.ROOT/'design/RESOURCES.md'
        self.assertEqual(render(design.read('resources')),path.read_text(encoding='utf-8'))

    def test_work_materials(self):
        data = design.read('resources')
        data['jobs']['cot']['cost']['missing'] = 1
        with self.assertRaisesRegex(ValueError,'материал'):
            design.validate_resources(self.r,design.read('ranch'),data)

    def test_livestock_week(self):
        r = design.read('ranch')
        built = ['stable','coop','coop_plus']
        for policy,net,cash in [('food',14,500),('sell',-14,850)]:
            halves, eggs, money = 16,0,0
            for day in range(1,8):
                out = livestock_day(r,built,day,hens=10,horses=1,halves=halves,
                                    eggs=eggs,rent=1,policy=policy)
                halves,eggs = out['halves'],out['eggs']
                money += out['egg_sales']+out['rent']
            self.assertEqual((halves-16,money,eggs),(net,cash,0))

    def test_breeding(self):
        from ranch_trial import start_breeding
        r = design.read('ranch')
        b = ['coop','coop_plus','stable','stall_plus']
        self.assertEqual(start_breeding(r,b,'brood',5,5,0),dict(days=7,young=2,eggs=0,cents=0))
        self.assertEqual(start_breeding(r,b,'brood',9,5,0)['young'],1)
        self.assertEqual(start_breeding(r,b,'foal',1,0,600),dict(days=14,young=1,eggs=0,cents=0))
        for kind,n in [('foal',2),('brood',10)]:
            with self.assertRaises(ValueError):
                start_breeding(r,b,kind,n,5,600)
        for feed in (0,2):
            o=livestock_day(r,b,2,hens=5,horses=1,halves=feed,brooding=True,raising=True)
            self.assertEqual((o['eggs'],o['brood_tick'],o['foal_tick']),(4,1,1) if feed else (0,0,0))
        with self.assertRaises(ValueError):
            livestock_day(r,b,2,hens=5,horses=1,halves=4,raising=True,rent=1)

    def test_horse_pastures(self):
        from ranch_trial import start_breeding
        r = design.read('ranch')
        def day(away):
            return livestock_day(r,list(r['projects']),2,hens=0,horses=8,away=away,halves=12)
        self.assertEqual(day(0)['feed'],4)
        self.assertEqual(day(1)['feed'],3)
        self.assertEqual(start_breeding(r,list(r['projects']),'foal',7,0,0,own_sire=True)['young'],1)
        with self.assertRaises(ValueError):
            start_breeding(r,list(r['projects']),'foal',8,0,0,own_sire=True)
        self.assertEqual(r['livestock']['purchase_cents']['working'],r['livestock']['horse_price_cents'])

    def test_pack_horse(self):
        r = design.read('ranch')
        def trip(n,found):
            return battle.expedition_trial(r,2,7,n,6,found,pack_horse=True)
        self.assertEqual(trip(2,10),dict(food=17.5,water=14,pay=1400,searches=2,loot=8))
        self.assertEqual(trip(1,10)['loot'],6)
        self.assertEqual(trip(2,3)['loot'],3)
        self.assertEqual(trip(0,10)['loot'],0)
        def home(rent):
            return livestock_day(r,['stable'],2,hens=0,horses=1,away=1,rent=rent,halves=12)
        self.assertEqual(home(0)['feed'],0)
        with self.assertRaises(ValueError):
            home(1)

    def test_feed_and_capacity(self):
        r = design.read('ranch')
        b = ['coop','stable','stall_plus']
        def farm(hens,horses,**kw):
            return livestock_day(r,b,2,hens=hens,horses=horses,rent=horses,**kw)
        self.assertEqual(farm(0,0,halves=6)['feed'],0)
        self.assertEqual(farm(4,0,halves=6)['eggs'],4)
        self.assertEqual(farm(4,0,halves=6,eggs=4)['eggs'],3)
        self.assertEqual(farm(5,2,halves=6)['rent'],500)
        self.assertEqual(farm(5,2,halves=4,reserved=4)['feed'],0)
        self.assertEqual(farm(5,2,halves=4,reserved=4)['produced'],0)
        self.assertEqual(farm(5,2,halves=0)['rent'],0)
        self.assertEqual(farm(5,0,halves=32)['eggs'],5)
        with self.assertRaises(ValueError):
            farm(6,0,halves=10)

    def test_harvest_choices(self):
        garden = design.read('homestead')['garden']
        resources = design.read('resources')
        crops = ['potato','potato','tomato','corn']
        self.assertEqual(harvest_trial(garden,resources,crops,{2},2),(-30,13))
        self.assertEqual(harvest_trial(garden,resources,crops,set(),2),(-180,15))
        self.assertEqual(harvest_trial(garden,resources,['potato']*16,set(),4),(-800,80))
        with self.assertRaises(ValueError):
            harvest_trial(garden,resources,['corn']*17,set(),4)

    def test_language_gate(self):
        lang = design.read('homestead')['library']['books']['chinuk']['language']
        self.assertTrue(dialogue_available(True,lang,[set(),{lang}]))
        self.assertFalse(dialogue_available(False,lang,[{lang}]))
        self.assertFalse(dialogue_available(True,lang,[set()]))

    def test_personal_stable(self):
        r = design.read('ranch')
        r['projects']['stable']['add'] = {'wagon':1}
        with self.assertRaises(ValueError):
            design.validate_ranch(self.r,r)

    def test_book_perk(self):
        h = design.read('homestead')
        h['library']['books']['tracks']['passive'] = 'missing'
        with self.assertRaises(ValueError):
            design.validate_homestead(h,design.read('resources'),self.p)

    def test_reputation_recovery(self):
        r = design.read('reputation')
        lost = Standing().finish(r,'wipeout')
        self.assertEqual(lost.score,-10)
        self.assertEqual(lost.offers(r,set()),{'fallback'})
        self.assertEqual(lost.finish(r,'fallback_success').score,0)
        self.assertEqual(lost.home_day(r,True).home_day(r,True).score,0)
        for _ in range(10):
            lost = lost.home_day(r)
        self.assertEqual(lost.score,0)
        self.assertIn('ordinary',lost.offers(r,set()))

    def test_reputation_floors(self):
        r = design.read('reputation')
        state = Standing()
        for _ in range(5):
            state = state.finish(r,'wipeout')
        self.assertEqual(state.score,r['min'])
        for _ in range(50):
            state = state.home_day(r,True)
        self.assertEqual(state.score,0)
        self.assertEqual(Standing(-2).finish(r,'fallback_success').score,0)
        self.assertEqual(Standing(99).finish(r,'bank_success').score,r['max'])

    def test_reputation_idle(self):
        r = design.read('reputation')
        letters = {'family','express','valuables'}
        state = Standing(25)
        for _ in range(20):
            state = state.home_day(r)
        self.assertIn('bank',state.offers(r,letters))
        state = state.home_day(r)
        self.assertEqual(state.score,24)
        self.assertNotIn('bank',state.offers(r,letters))
        self.assertIn('bank',state.finish(r,'challenge_success').offers(r,letters))
        for _ in range(300):
            state = state.home_day(r)
        self.assertEqual(state.score,0)

    def test_reputation_progress(self):
        r = design.read('reputation')
        state = Standing()
        for _ in range(100):
            state = state.finish(r,'ordinary_success')
        self.assertEqual(state.score,20)
        self.assertEqual(Standing(35).finish(r,'ordinary_success'),Standing(35))
        state = Standing().finish(r,'ordinary_success')
        self.assertIn('express',state.offers(r,{'family'}))
        state = state.finish(r,'challenge_success').finish(r,'challenge_success')
        self.assertNotIn('bank',state.offers(r,{'family','express'}))
        self.assertIn('bank',state.offers(r,{'family','express','valuables'}))
        self.assertEqual(state.finish(r,'bank_success').score,47)

    def test_rare_crops_have_a_purpose(self):
        g = design.read('homestead')['garden']
        rare = g['rare_crops']
        self.assertFalse(set(rare) & set(g['crops']))
        self.assertEqual({c['use'] for c in rare.values()},{'stable','medkit','food','sale'})
        shop = max((c['sale_cents']-c['seed_cents'])/c['days'] for c in g['crops'].values())
        self.assertGreater(rare['hops']['sale_cents']/rare['hops']['days'],shop)
        self.assertGreater(rare['red_wheat']['food']/rare['red_wheat']['days'],5/9)

    def test_only_families_at_first(self):
        r = design.read('reputation')
        state = Standing()
        self.assertEqual(state.offers(r,{'family'}),{'ordinary'})
        self.assertEqual(Standing(40).offers(r,{'family','express','valuables'},chapter=1),{'ordinary'})
        state = state.finish(r,'ordinary_success')
        self.assertIn('courier',state.offers(r,set()))
        self.assertNotIn('merchant',state.offers(r,{'family'}))
        self.assertNotIn('valuables',state.offers(r,{'family'}))
        state = state.finish(r,'ordinary_success')
        self.assertTrue({'merchant','valuables'} <= state.offers(r,{'family'}))

    def test_empty_outing(self):
        clock = design.read('ranch')['clock']
        self.assertEqual(return_hour(clock,8),10)
        self.assertEqual(return_hour(clock,10,gathered=True),18)
        self.assertEqual(return_hour(clock,8,hunted=True),16)
        self.assertEqual(return_hour(clock,8,hunted=True,gathered=True),16)
        with self.assertRaises(ValueError):
            return_hour(clock,13)

    def test_day_budget(self):
        c = design.read('ranch')['clock']
        jobs = design.read('resources')['jobs']
        self.assertEqual(schedule(c,jobs,['outing','lesson','patch','clean']),20)
        self.assertEqual(schedule(c,jobs,['fence','frame']),20)
        for plan in (['outing','outing'],['fence','outing'],['outing','frame','lesson']):
            with self.assertRaises(ValueError):
                schedule(c,jobs,plan)

    def test_consequences(self):
        r = design.read('reputation')
        success = 'bank_success'
        self.assertEqual(arrival(0,1,success),'failed')
        self.assertEqual(arrival(1,0,success),'wipeout')
        self.assertEqual(arrival(1,0,success,mutual=True),'wipeout')
        self.assertEqual(arrival(1,0,success,final_battle=True),'wipeout')
        last = arrival(1,0,success,mutual=True,final_battle=True)
        self.assertEqual(Standing(7).finish(r,last).score,7)
        loss = arrival(0,0,success)
        self.assertEqual(Standing().finish(r,loss).score,-10)
        self.assertEqual(Standing(3).finish(r,success,'aid_bandits').score,-3)
        self.assertEqual(Standing(3).finish(r,loss,'aid_bandits').score,-13)
        self.assertEqual(Standing().finish(r,success,'robbery').score,-8)

    def test_stock_and_losses(self):
        r = design.read('reputation')
        for tier, minimum in r['shop'].items():
            self.assertIn(tier,stock(r,minimum))
            self.assertNotIn(tier,stock(r,minimum-1))
        gear = {'a':'home','b':'guard','c':'guard-2'}
        self.assertEqual(lost_items(gear,set()),{'b','c'})
        self.assertEqual(lost_items(gear,{'guard'}),{'c'})

    def test_individual_order(self):
        c = design.read('combat')
        units = dict(c['examples'],Miner={'initiative':10,'side':'civilian'})
        self.assertEqual(battle.order(units),['Guide','Bandit','Guard','Raider'])
        self.assertEqual(c['cost']['step']*2+c['cost']['aimed'],c['ap'])

    def test_close_shots(self):
        c = design.read('combat')
        for key,w in c['weapons'].items():
            for mode in w.get('shots',[]):
                for skill in range(1,11):
                    for quality in c['aim']['quality']:
                        n = battle.chance(c,key,1,mode,skill,quality)
                        self.assertGreaterEqual(n,100 if mode=='aimed' else 95)
                        self.assertIsNone(battle.chance(c,key,1,mode,blocked=True))
                        self.assertLessEqual(battle.chance(c,key,1,mode,skill,quality,blind=True),50)
        self.assertLess(battle.chance(c,'revolver',1,cover='high'),95)
        self.assertLess(battle.chance(c,'bow',1,small=True),95)

    def test_blind_turn(self):
        c = design.read('combat')
        self.assertTrue(battle.sand_allowed(c,{'dirty_tricks'},'sand',1,2))
        self.assertFalse(battle.sand_allowed(c,set(),'sand',1,2))
        self.assertFalse(battle.sand_allowed(c,{'dirty_tricks'},'snow',1,2))
        self.assertFalse(battle.sand_allowed(c,{'dirty_tricks'},'sand',1,2,uses=1))
        left = c['sand']['duration_turns']
        self.assertEqual(battle.chance(c,'revolver',1,blind=bool(left)),47)
        self.assertEqual(battle.chance(c,'revolver',1,'aimed',blind=True),50)
        left = battle.end_own_turn(left)
        self.assertEqual(battle.chance(c,'revolver',1,blind=bool(left)),97)

    def test_range_and_cover(self):
        c = design.read('combat')
        self.assertEqual([battle.chance(c,k,5) for k in ('revolver','shotgun','rifle','bow')],[65,35,84,67])
        self.assertIsNone(battle.chance(c,'shotgun',6))
        self.assertEqual(battle.chance(c,'revolver',5,cover='low'),45)
        for k,w in c['weapons'].items():
            for mode in w.get('shots',[]):
                for blind in (False,True):
                    p = [battle.chance(c,k,i+1,mode,blind=blind) for i in range(len(w['base']))]
                    self.assertEqual(p,sorted(p,reverse=True))

    def test_avoidance_and_weapons(self):
        self.assertEqual(battle.options('ambush',True,True,True),{'fight'})
        self.assertIn('avoid',battle.options('animals',True))
        self.assertNotIn('avoid',battle.options('animals'))
        self.assertFalse(battle.equipped(None,6,6,rules=design.read('combat')))
        self.assertFalse(battle.equipped('bow',0,6,rules=design.read('combat')))
        self.assertTrue(battle.equipped('bow',6,0,rules=design.read('combat')))
        self.assertTrue(battle.equipped('knife',0,0,rules=design.read('combat')))

    def test_skill_bounds(self):
        stats = self.p['backgrounds']['trapper']['stats']
        for key in stats:
            old = stats[key]
            for value in (1,6):
                stats[key] = value
                self.bad_person()
            stats[key] = old
        design.validate_people(self.r,self.p)

    def test_novice_roll(self):
        for background in self.p['backgrounds']:
            for seed in range(200):
                stats = novice_stats(self.p,background,Random(seed))
                self.assertEqual(sum(stats.values()),22)
                self.assertTrue(all(2<=v<=5 for v in stats.values()))

    def test_growth_total(self):
        ranch, combat = design.read('ranch'), design.read('combat')
        design.validate_growth(self.p,ranch,combat)
        combat['examples']['Guard']['strength'] += 1
        with self.assertRaises(ValueError):
            design.validate_growth(self.p,ranch,combat)

    def test_ap_transfer(self):
        c = design.read('combat')
        self.assertEqual(battle.next_delta(c,5),1)
        self.assertEqual(battle.next_delta(c,7,1),0)
        self.assertEqual(battle.next_delta(c,7),-1)
        self.assertEqual(battle.next_delta(c,3,-1,True),0)
        self.assertEqual(battle.next_delta(c,3,watch=True),0)
        for args in [(8,1),(6,-1),(5,0,True)]:
            with self.assertRaises(ValueError):
                battle.next_delta(c,*args)

    def test_staffing(self):
        d = design.read('ranch')['contract_examples']
        bounds = self.r['agreed']['combat']['escort_size']
        team = ['guard','guard','guard','guard','guard']
        for n in range(6):
            self.assertEqual(battle.can_staff(team[:n],5,bounds), 1<=n<=4)
        self.assertEqual((d['bank_trial']['recommended'],d['bankers']['recommended']),(3,4))
        self.assertTrue(battle.can_staff(['guard'],5,bounds))
        self.assertFalse(battle.can_staff(team[:3],2,bounds))
        self.assertFalse(battle.can_staff(['veteran'],5,bounds))
        self.assertFalse(battle.helper_fits(self.r['draft']['pilot'],4))

    def test_knockout(self):
        c = design.read('combat')
        self.assertEqual(battle.knockout_chance(c,5,5,26,True,True),20)
        self.assertEqual(battle.knockout_chance(c,5,5,25,True,True),60)
        self.assertEqual(battle.knockout_chance(c,8,5,100,True,True,strength=9),56)
        self.assertEqual(battle.knockout_chance(c,8,5,20,True,True,strength=9,max_hp=80),95)
        for kwargs in ({'blocked':True},{'used':True}):
            self.assertIsNone(battle.knockout_chance(c,8,5,25,True,True,**kwargs))
        units = {'a':dict(side='party',initiative=3),'b':dict(side='hostile',initiative=4,health=20,dazed=True)}
        self.assertEqual(battle.battle_result(units),'ongoing')
        units['b']['unconscious'] = True
        self.assertEqual(battle.battle_result(units),'victory')
        self.assertEqual(battle.order(units),['a'])
        self.assertEqual(units['b']['health'],20)
        units['a']['health'] = 0
        self.assertEqual(battle.battle_result(units),'mutual')
        units['b']['unconscious'] = False
        self.assertEqual(battle.battle_result(units),'defeat')

    def test_strength(self):
        c = design.read('combat')
        self.assertFalse(battle.equipped('bow',6,0,rules=c,strength=2))
        self.assertIsNone(battle.chance(c,'bow',3,strength=2))
        self.assertEqual(battle.chance(c,'bow',3,strength=3),82)
        self.assertEqual(battle.chance(c,'revolver',3,strength=1),battle.chance(c,'revolver',3,strength=10))
        self.assertEqual([battle.melee_damage(c,s) for s in (1,5,10)],[27,35,45])

    def test_trip_size(self):
        r = design.read('ranch')
        self.assertEqual(battle.expedition_trial(r,4,7,3,2,7),
                         dict(food=28,water=28,pay=2800,searches=2,loot=6))
        self.assertEqual(battle.expedition_trial(r,1,7,0,3,7)['loot'],0)

    def test_owner_income(self):
        r = design.read('ranch')
        for client, contract in r['contract_examples'].items():
            n = contract['recommended']
            self.assertGreater(contract_quote(r,client,n,n)['profit'],0)
        self.assertEqual([contract_quote(r,'farmers',n,n)['profit'] for n in range(1,5)],
                         [3450,2100,750,-600])
        stocked = contract_quote(r,'farmers',2,2,stored_food=14)
        self.assertEqual((stocked['cash_required'],stocked['cash_change'],stocked['profit']),(2000,2800,2100))
        self.assertEqual(contract_quote(r,'farmers',2,0)['profit'],2700)
        self.assertEqual(contract_quote(r,'farmers',2,0,extra_cents=400)['profit'],2300)

    def test_payroll(self):
        r = design.read('ranch')
        self.assertEqual(travel_rate(r,'normal',0,()),100)
        self.assertEqual(travel_rate(r,'hard',800,['tracks','tracks']),180)
        self.assertEqual(travel_rate(r,'extreme',2800,['a','b','c']),260)
        pair = [(0,()),(800,('tracks',))]
        quote = contract_quote(r,'farmers',2,0,profiles=pair)
        self.assertEqual((quote['wages'],quote['profit']),(1680,2420))
        for key in ('bank_trial','bankers'):
            n = r['contract_examples'][key]['recommended']
            self.assertGreater(contract_quote(r,key,n,n,profiles=[(2800,('a','b'))]*n)['profit'],0)

    def test_hunt_return(self):
        import json
        r = design.read('ranch')
        m = dict(status='home',idle=20,missed=1)
        start_local_hunt(r,m,21,Random(9))
        expected = m['pending_loot'].copy()
        with self.assertRaises(ValueError):
            start_local_hunt(r,m,21,Random(8))
        loaded = json.loads(json.dumps(m))
        self.assertEqual(finish_local_hunt(r,loaded,21),expected)
        self.assertEqual(finish_local_hunt(r,loaded,21),{})
        self.assertEqual(member_day(r,loaded,21),'stay')
        self.assertEqual((loaded['idle'],loaded['idle_bonus'],loaded['missed']),(0,3,1))
        with self.assertRaises(ValueError):
            start_local_hunt(r,loaded,21,Random(8))
        for n in range(1,25):
            self.assertEqual(member_day(r,loaded,21+n),
                             'stay' if n<17 else 'warn' if n<24 else 'leave')

    def test_hunt_no_stacking(self):
        r = design.read('ranch')
        m = dict(status='home',idle=11)
        for day in (12,13):
            start_local_hunt(r,m,day,Random(day))
            self.assertTrue(finish_local_hunt(r,m,day))
            self.assertEqual(m['idle_bonus'],3)
        m['status']='deployed'
        self.assertEqual(member_day(r,m,14),'stay')
        self.assertEqual(m['idle_bonus'],0)
        for state in ('deployed','training','injured','dead'):
            with self.assertRaises(ValueError):
                start_local_hunt(r,dict(status=state),15,Random(2))

    def test_hunt_distribution(self):
        from collections import Counter
        r = design.read('ranch')
        class Fixed:
            def randrange(self,n): return roll
        counts = Counter()
        for roll in range(100):
            m = dict(status='home')
            start_local_hunt(r,m,1,Fixed())
            counts[tuple(sorted(finish_local_hunt(r,m,1).items()))] += 1
        self.assertEqual(sorted(counts.values()),[5,15,20,25,35])

    def test_personal_idle(self):
        r = design.read('ranch')
        self.assertEqual(idle_day(r,13),(14,'warn'))
        self.assertEqual(idle_day(r,20,available=False),(20,'warn'))
        self.assertEqual(idle_day(r,20),(21,'leave'))
        self.assertEqual(idle_day(r,20,deployed=True),(0,'stay'))

    def test_departure(self):
        r = design.read('ranch')
        class Fixed:
            def __init__(self,n): self.n=n
            def randrange(self,n): return self.n
            def randint(self,a,b): return a
        for reason in ('dismissed','idle','shortage','death'):
            log = {}
            for i in range(100):
                ticket = depart(r,log,'a',i,10,reason,Fixed(i))
                self.assertIs(ticket,depart(r,log,'a',i,11,reason,Fixed(0)))
                self.assertFalse(ticket.visible(r,24))
            self.assertEqual(sum(t.visible(r,17) for t in log.values()),0 if reason=='death' else 20)

    def test_weekly_visit(self):
        r = design.read('ranch')
        visits = {}
        rng = Random(9)
        batch = weekly_visit(r,self.p['backgrounds'],visits,1,[],rng)
        self.assertEqual(len(batch),2)
        built = ['roof','office','quarters']
        self.assertEqual(batch,weekly_visit(r,self.p['backgrounds'],visits,7,built,rng))
        self.assertEqual(len(weekly_visit(r,self.p['backgrounds'],visits,8,built,rng)),4)
        stages = r['recruitment']['stages']
        for index, stage in enumerate(stages):
            works = stages[1:index+1]
            tiers = [recruit_tier(r,works,i) for i in range(100)]
            self.assertEqual([tiers.count(i) for i in range(7)],r['recruitment']['weights'][stage])

    def test_rank_gates(self):
        r = design.read('ranch')
        missing_roof = set(r['projects'])-{'roof'}
        self.assertEqual(max(recruit_tier(r,missing_roof,i) for i in range(100)),1)
        self.assertEqual(recruit_tier(r,set(r['projects']),99),5)
        for tier,xp in enumerate(r['recruitment']['tier_xp']):
            self.assertEqual(rank_index(r,xp),tier)
            if tier:
                self.assertEqual(rank_index(r,xp-1),tier-1)
        self.assertEqual(travel_rate(r,'extreme',7000,['a','b']),300)
        self.assertEqual(contract_quote(r,'bankers',4,4,profiles=[(7000,('a','b'))]*4)['profit'],5000)
        r['recruitment']['weights']['ruins']=[84,15,0,0,1,0,0]
        with self.assertRaisesRegex(ValueError,'Порог'):
            design.validate_ranch(self.r,r)

    def test_rank_progress_requires_travel(self):
        r = design.read('ranch')
        for activity in ('book','training','local_hunt','other_team'):
            self.assertEqual(award_trip_xp(r,6999,100,activity=activity),6999)
        self.assertEqual(award_trip_xp(r,2700,400,activity='ordinary'),2799)
        self.assertEqual(award_trip_xp(r,4500,400,activity='ordinary'),4500)
        self.assertEqual(award_trip_xp(r,4400,3000,activity='manual_hard'),6999)
        self.assertEqual(award_trip_xp(r,6999,500,activity='delegated_hard'),6999)
        for kwargs in ({'success':False},{'returned':False}):
            self.assertEqual(award_trip_xp(r,6999,500,activity='manual_hard',**kwargs),6999)
        self.assertEqual(award_trip_xp(r,6999,1,activity='manual_hard'),7000)

    def test_leadership_course(self):
        from ranch_trial import complete_leadership_lesson as lesson, can_delegate
        c = design.read('homestead')['leadership_course']
        wins = {'family'}
        self.assertEqual(lesson(c,[],7000,wins,0),(0,None))
        self.assertEqual(lesson(c,['office'],7000,set(),0),(0,None))
        self.assertFalse(can_delegate(c,set(),7000,wins,'family',story=False,hard=False))
        progress = 0
        for expected in [None,None,c['perk']]:
            progress, perk = lesson(c,['office'],800,wins,progress)
            self.assertEqual(perk,expected)
        for story,hard,xp,job,expected in [(False,False,800,'family',True),
                (True,False,7000,'family',False),(True,True,7000,'family',False),
                (False,True,2799,'family',False),(False,True,2800,'bank',False),
                (False,True,2800,'family',True)]:
            self.assertEqual(can_delegate(c,{perk},xp,wins,job,story=story,hard=hard),expected)

    def test_story_horses(self):
        for case in ('no_stall','duplicate','no_price'):
            r = design.read('ranch')
            if case=='no_stall':
                r['projects']['stable']['chapter']='I'
            if case=='duplicate':
                r['milestones']['II']['horse_id']='spark'
            if case=='no_price':
                r['story_horses']['september']['price_tier']='missing'
            with self.assertRaisesRegex(ValueError,'сюжетная лошадь'):
                check_site(r,design.read('resources'))

    def test_plot_and_progression(self):
        for case in ('collision','gate','material'):
            r = design.read('ranch')
            if case=='collision':
                r['plot']['areas']['garden']=r['plot']['areas']['house']
            if case=='gate':
                r['milestones']['I']['requires']=['workshop']
            if case=='material':
                r['projects']['workshop']['materials']['tin']=1
            with self.assertRaises(ValueError):
                check_site(r,design.read('resources'))

    def test_construction(self):
        r = design.read('ranch')
        state = dict(built={'roof'},chapters=set(),remaining={},hours=12,
                     cash=2000,items=dict(r['projects']['quarters']['materials']))
        with self.assertRaises(ValueError):
            work(r,state,'quarters',12)
        state['chapters'].add('I')
        state['items']['glass'] = 1
        with self.assertRaises(ValueError):
            work(r,state,'quarters',12)
        self.assertEqual(state['cash'],2000)
        state['items']['glass'] = 2
        work(r,state,'quarters',12)
        self.assertNotIn('quarters',state['built'])
        self.assertEqual(state['cash'],0)
        state['hours']=12
        work(r,state,'quarters',12)
        self.assertIn('quarters',state['built'])
        self.assertFalse(state['remaining'])
        with self.assertRaises(ValueError):
            work(r,state,'quarters',12)

    def test_cross_room_placement(self):
        before = room.LAYOUT
        after = room.move(before,'shelf','bed',1,1)
        self.assertEqual(after['shelf'][0],'bed')
        self.assertEqual(before['shelf'][0],'hall')
        self.assertEqual(set(before),set(after))
        self.assertEqual(room.move(before,'shelf','bed',1,1,True)['shelf'][3:5],(1,2))
        for zone,x,y in [('office',0,0),('hall',4,6),('bed',6,1),('store',8,6)]:
            self.assertIs(room.move(before,'shelf',zone,x,y),before)

    def test_corridor_remains_open(self):
        layout = dict(room.LAYOUT)
        layout['barrier']=('bed',3,0,1,7,'Ширма')
        self.assertFalse(room.valid(layout))

    def test_skill_budget(self):
        self.p['roles']['guard']['base']['notice'] += 1
        self.bad_person()


if __name__=='__main__':
    unittest.main()
