"""Run from Westward3D with python3 -B tests/test_design.py."""
import sys
import unittest
from random import Random
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'source'))
import check_design as design
from construction_trial import capacity, check_site, next_day, start_build
from ranch_trial import road_skills
from ranch_trial import start_trip, finish_trip, member_day
from economy_trial import BOSS, TYPICAL, letter
from ranch_trial import award_trip_xp, rank_limit, rank_index, depart, idle_day, travel_rate, weekly_visit, novice_stats, recruit_tier, hire_price
import combat_trial as battle
import interior_trial as room
from reputation_trial import Standing, reward, agrees, growth, home_shelves
import reputation_trial
from day_trial import return_hour, schedule, arrival, stock, lost_items
from resource_table import render
from ranch_trial import harvest_trial, dialogue_available, livestock_day, can_hire, hunting_days, evening


class DesignTests(unittest.TestCase):
    def setUp(self):
        self.r,self.p,self.w = design.load()

    def bad_world(self):
        with self.assertRaises(ValueError):
            design.validate_world(self.r,self.w)

    def bad_person(self):
        with self.assertRaises(ValueError):
            design.validate_people(self.r,self.p)

    def test_any_road_skill_is_full_before_the_last_rank(self):
        people = design.read('people')
        top = people['limits']['skill'][1]
        self.assertEqual(sum(road_skills(people, 'talk', 1).values()), 1)
        for key in people['roles']['guard']['base']:
            self.assertEqual(road_skills(people, key, 5, [key] * 4)[key], top)
            other = 'care' if key != 'care' else 'talk'
            self.assertEqual(road_skills(people, other, 6, [key] * 5)[key], top)
        with self.assertRaises(ValueError):  # the last rank gives no road point
            road_skills(people, 'talk', 7, ['care'] * 6)
        with self.assertRaises(ValueError):
            road_skills(people, 'talk', 6, ['talk'] * 5)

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

    def test_no_second_list_of_buildings(self):
        ranch = design.read('ranch')
        ranch['projects'] = {}
        with self.assertRaisesRegex(ValueError,'Семь'):
            design.validate_ranch(self.r,ranch)

    def test_ranch_recovery(self):
        for key,value in [('cash_required_cents',1),('required_projects',['home_1']),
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
        for sold,remaining in enumerate([1,0,-1]):
            cash, food = hunting_days(r,5,sold,rebuilding=True)
            self.assertGreaterEqual(cash,2*u['hire_cents'])
            self.assertEqual(food-14*u['food_per_person_day'],remaining)

    def test_ruined_house_asks_for_the_first_building(self):
        home, first = design.read('ranch')['home'], design.read('chapters')['buildings']['home']['levels'][0]
        big = [r for r in home['repairs'] if r['id'] not in home['small']]
        cost = {k: sum(r['cost'].get(k, 0) for r in big) for k in first['cost']}
        self.assertEqual((sum(r['days'] for r in big), cost), (first['build']['days'], first['cost']))
        frame = design.read('resources')['jobs']['frame']['cost']  # окно и дверь чиним как раму
        self.assertEqual([home['window']['cost']] + [r['cost'] for r in home['repairs'] if r['id'] == 'door'], [frame, frame])

    def test_water(self):
        from ranch_trial import carry_water, water_need
        r, levels = design.read('ranch'), design.read('chapters')['buildings']
        top = lambda name, field, n: max((l[field] for l in levels[name]['levels'] if l['chapter'] <= n and field in l), default=0)
        spare = r['clock']['end'] - r['clock']['start'] - r['clock']['hours']['outing']
        for n in range(1, 6):  # a full ranch drinks no more than a day of hunting leaves time to carry
            need = water_need(r, 1 + top('home', 'beds', n), top('stable', 'stalls', n), coop=True)
            self.assertLessEqual(need, carry_water(r, 'spring', 0, spare), n)
            if n >= r['water']['sources']['well']['chapter']:
                self.assertLessEqual(need, carry_water(r, 'well', 0), n)
        self.assertGreaterEqual(carry_water(r, 'spring', 0, spare), 14)
        self.assertEqual(carry_water(r, 'spring', 14, 1), 19)
        self.assertEqual(carry_water(r, 'pump', 0), float('inf'))
        for place in [r['start'], *(l for b in levels.values() for l in b['levels'])]:
            self.assertNotIn('reserve_water', place)
        self.assertEqual(r['water']['sources']['pump']['chapter'], 6)

    def test_errands(self):
        from ranch_trial import finish_errand, spend_hours, start_errand, water_need
        r = design.read('ranch')
        m = dict(status='home', idle=5)
        start_errand(r, m, 3, 'water')
        with self.assertRaises(ValueError):
            start_trip(r,m,3,'forest',Random(1))
        loot = finish_errand(m, 3)
        self.assertGreaterEqual(loot['water'], water_need(r, 6, coop=True))
        self.assertLess(loot['water'], r['water']['sources']['well']['per_day'])
        self.assertEqual((finish_errand(m, 3), m['status']), ({}, 'home'))
        self.assertEqual((member_day(r, m, 3), m['idle']), ('stay', 5))
        start_trip(r, m, 3, 'forest', Random(1))  # 2 + 8 hours of 12
        self.assertIn('wood', finish_trip(r, m, 3))
        with self.assertRaises(ValueError):
            spend_hours(r, m, 3, r['clock']['hours']['perk_swap'])
        self.assertEqual(spend_hours(r, m, 4, r['clock']['hours']['perk_swap']), 9)
        start_trip(r, m, 4, 'hills', Random(1))
        outings = design.read('outings')['places']
        for name in ('forest', 'creek', 'hills'):
            sure = r['trips'][name]['loot'][0]
            self.assertEqual(sure['percent'], 100)
            self.assertEqual(outings[name]['finds'][sure['item']], sure['count'])

    def test_duties(self):
        from ranch_trial import day_of_duties
        r = design.read('ranch')
        chores = ['coop', 'stable', 'water', 'clean']
        self.assertEqual(day_of_duties(r, chores), chores)
        self.assertEqual(day_of_duties(r, chores + ['hunt']), chores)
        self.assertEqual(day_of_duties(r, ['hunt', 'coop', 'stable', 'clean']), ['hunt', 'coop', 'stable'])
        self.assertIn(r['duties']['opens'], [f'office_{i}' for i in (1, 2, 3)])

    def test_unconscious_days(self):
        r = design.read('ranch')
        self.assertEqual(evening(r,1,1,1),(0,0,0))
        for water,expected in [(0,2),(2,0)]:
            missed, halves = 0, 2
            for day in range(1,r['recovery']['owner_recovery_days']+1):
                out = livestock_day(r,['coop_1'],day,hens=5,horses=0,halves=halves)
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
        built = ['stable_1','coop_1','coop_2']
        for policy,net,cash,left in [('food',15,500,15),('sell',-7,710,0)]:
            halves, eggs, money = 16,0,0
            for day in range(1,8):
                out = livestock_day(r,built,day,hens=10,horses=1,halves=halves,
                                    eggs=eggs,rent=1,policy=policy)
                halves,eggs = out['halves'],out['eggs']
                money += out['egg_sales']+out['rent']
            self.assertEqual((halves-16,money,eggs),(net,cash,left))

    def test_brood(self):
        from ranch_trial import start_brood
        r = design.read('ranch')
        b = ['coop_1','coop_2','stable_1']
        self.assertEqual(start_brood(r,b,9,5),dict(days=3,young=1,eggs=4))
        for hens,eggs in [(10,5),(0,5),(5,0)]:
            with self.assertRaises(ValueError):
                start_brood(r,b,hens,eggs)
        for feed in (0,2):
            o=livestock_day(r,b,2,hens=5,horses=1,halves=feed,brooding=True,raising=True)
            self.assertEqual((o['eggs'],o['brood_tick'],o['foal_tick']),(4,1,1) if feed else (4,1,0))
        with self.assertRaises(ValueError):
            livestock_day(r,b,2,hens=5,horses=1,halves=4,raising=True,rent=1)

    def test_horse_pastures(self):
        r = design.read('ranch')
        def day(away):
            return livestock_day(r,['stable_4','kitchen_1'],2,hens=0,horses=8,away=away,halves=12)
        self.assertEqual(day(0)['feed'],4)
        self.assertEqual(day(1)['feed'],3)
        self.assertEqual(r['livestock']['purchase_cents']['working'],r['livestock']['horse_price_cents'])

    def test_pack_horse(self):
        r = design.read('ranch')
        def trip(n,found):
            return battle.expedition_trial(r,2,7,n,6,found,pack_horse=True)
        self.assertEqual(trip(2,10),dict(food=17.5,water=14,pay=1260,searches=2,loot=8))
        self.assertEqual(trip(1,10)['loot'],6)
        self.assertEqual(trip(2,3)['loot'],3)
        self.assertEqual(trip(0,10)['loot'],0)
        def home(rent):
            return livestock_day(r,['stable_1'],2,hens=0,horses=1,away=1,rent=rent,halves=12)
        self.assertEqual(home(0)['feed'],0)
        with self.assertRaises(ValueError):
            home(1)

    def test_feed_and_capacity(self):
        r = design.read('ranch')
        b = ['coop_1','stable_1']
        def farm(hens,horses,**kw):
            return livestock_day(r,b,2,hens=hens,horses=horses,rent=horses,**kw)
        self.assertEqual(farm(0,0,halves=6)['feed'],0)
        self.assertEqual(farm(4,0,halves=6)['eggs'],4)
        self.assertEqual(farm(4,0,halves=6,eggs=4)['eggs'],3)
        self.assertEqual(farm(5,2,halves=6)['rent'],500)
        self.assertEqual(farm(5,2,halves=4,reserved=4)['feed'],0)
        self.assertEqual(farm(5,2,halves=4,reserved=4)['produced'],2)
        self.assertEqual(farm(5,2,halves=0)['rent'],0)
        self.assertEqual(farm(5,0,halves=32)['eggs'],5)
        with self.assertRaises(ValueError):
            farm(6,0,halves=10)

    def test_harvest_choices(self):
        garden = design.read('homestead')['garden']
        resources = design.read('resources')
        crops = ['potato','potato','tomato','corn']
        self.assertEqual(harvest_trial(garden,resources,crops,{2},2),(207,13))
        self.assertEqual(harvest_trial(garden,resources,crops,set(),2),(0,15))
        self.assertEqual(harvest_trial(garden,resources,['potato']*16,set(),4),(0,80))
        with self.assertRaises(ValueError):
            harvest_trial(garden,resources,['corn']*17,set(),4)

    def test_language_gate(self):
        lang = design.read('homestead')['library']['books']['chinuk']['language']
        self.assertTrue(dialogue_available(True,lang,[set(),{lang}]))
        self.assertFalse(dialogue_available(False,lang,[{lang}]))
        self.assertFalse(dialogue_available(True,lang,[set()]))

    def test_personal_stable(self):
        r = design.read('ranch')
        r['start']['stalls'] = 1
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
        self.assertEqual(Standing(99).finish(r,'delivered',points=4).score,r['max'])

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
        self.assertIn('bank',state.finish(r,'delivered',points=1).offers(r,letters))
        for _ in range(300):
            state = state.home_day(r)
        self.assertEqual(state.score,0)

    def test_reputation_progress(self):
        r = design.read('reputation')
        self.assertEqual((design.ROOT/'design/REPUTATION.md').read_text(encoding='utf-8'),reputation_trial.render())
        for k,score in ((letter(2,1),1),(TYPICAL,2),(letter(6,3),3),(BOSS,4)):
            points = [reward(r,k,d) for d in range(1,15)]
            self.assertEqual(points,sorted(points,reverse=True))  # faster never gives less
            self.assertEqual(points[-1],0)
            self.assertEqual(reward(r,k,k['days']),score)
        self.assertIn('bank',Standing(25).offers(r,{'family','express','valuables'}))
        self.assertNotIn('bank',Standing(25).offers(r,{'family','express'}))

    def test_reputation_opens_fighters_and_goods(self):
        r = design.read('reputation')
        self.assertTrue(agrees(r,r['min'],0))
        self.assertFalse(agrees(r,59,6))
        self.assertTrue(agrees(r,60,6))
        self.assertTrue(agrees(r,0,6,ours=True))
        self.assertLess(r['hire_by_rank'][-1],r['max'])
        self.assertEqual(r['shop']['unique'],r['max'])
        for row in (r['hire_by_rank'],r['weapon_by_level'],list(r['shop'].values())):
            self.assertEqual(row,sorted(set(row)))
        slow, usual, fast = (growth(r,d) for d in (-1,0,1))
        self.assertTrue(all(a<=b<=c for a,b,c in zip(slow,usual,fast)))
        self.assertEqual(usual[-1],r['max'])
        self.assertGreaterEqual(slow[-1],r['hire_by_rank'][-1])
        ranks = design.read('prices')['trial']['guard_rank']
        for n in range(1,10):  # the rank a chapter needs is open when the chapter starts
            self.assertGreaterEqual(usual[n-1],r['hire_by_rank'][ranks[n]-1])
        for level,n in enumerate(design.read('combat')['level_from_chapter']):
            self.assertGreaterEqual(usual[n-2] if n>1 else 0,r['weapon_by_level'][level])
        goods = design.read('goods')
        shelves = home_shelves(goods,r)
        self.assertEqual(sum(len(x) for s in shelves.values() for x in s.values()),
                         sum(len(goods['groups'][k]['items']) for k in reputation_trial.HOME))
        self.assertIn('Пианино',shelves['unique']['furniture'])

    def test_rare_crops_have_a_purpose(self):
        g = design.read('homestead')['garden']
        rare = g['rare_crops']
        self.assertFalse(set(rare) & set(g['crops']))
        self.assertEqual({c['use'] for c in rare.values()},{'stable','medkit','food','sale','outfit'})
        shop = max(c['sale_cents']/c['days'] for c in g['crops'].values())
        self.assertGreater(rare['hops']['sale_cents']/rare['hops']['days'],shop)
        self.assertGreater(rare['red_wheat']['food']/rare['red_wheat']['days'],5/9)

    def test_only_families_at_first(self):
        r = design.read('reputation')
        state = Standing()
        self.assertEqual(state.offers(r,{'family'}),{'ordinary'})
        self.assertEqual(Standing(40).offers(r,{'family','express','valuables'},chapter=1),{'ordinary'})
        state = state.finish(r,'delivered',points=5)
        self.assertIn('courier',state.offers(r,set()))
        self.assertNotIn('merchant',state.offers(r,{'family'}))
        self.assertNotIn('valuables',state.offers(r,{'family'}))
        state = state.finish(r,'delivered',points=5)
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
        self.assertEqual(schedule(c,jobs,['outing','lesson','patch','clean']),18)
        self.assertEqual(schedule(c,jobs,['fence','frame','cot']),c['start'])
        for plan in (['outing','outing'],['outing','lesson','lesson','lesson']):
            with self.assertRaises(ValueError):
                schedule(c,jobs,plan)

    def test_consequences(self):
        r = design.read('reputation')
        success = 'delivered'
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
        self.assertTrue(battle.sand_allowed(c,{'dirty_tricks'},1,2))
        self.assertFalse(battle.sand_allowed(c,set(),1,2))
        self.assertFalse(battle.sand_allowed(c,{'dirty_tricks'},2,2))
        self.assertFalse(battle.sand_allowed(c,{'dirty_tricks'},1,2,uses=1))
        left = c['sand']['duration_turns']
        self.assertEqual(battle.chance(c,'revolver',1,blind=bool(left)),29)
        self.assertEqual(battle.chance(c,'revolver',1,'aimed',blind=True),30)
        left = battle.end_own_turn(left)
        self.assertEqual(battle.chance(c,'revolver',1,blind=bool(left)),97)

    def test_range_and_cover(self):
        c = design.read('combat')
        self.assertEqual([battle.chance(c,k,5) for k in ('revolver','shotgun','rifle','bow')],[65,35,84,57])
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
        self.assertFalse(battle.equipped(None,rules=design.read('combat')))
        self.assertTrue(battle.equipped('bow',rules=design.read('combat')))
        self.assertTrue(battle.equipped('knife',rules=design.read('combat')))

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
        self.assertFalse(battle.equipped('bow',rules=c,strength=4))
        self.assertIsNone(battle.chance(c,'bow',3,strength=4))
        self.assertEqual(battle.chance(c,'bow',3,strength=5),72)
        self.assertEqual(battle.chance(c,'revolver',3,strength=1),battle.chance(c,'revolver',3,strength=10))
        self.assertEqual([battle.melee_damage(c,s) for s in (1,5,10)],[27,35,45])

    def test_trip_size(self):
        r = design.read('ranch')
        self.assertEqual(battle.expedition_trial(r,4,7,3,2,7),
                         dict(food=28,water=28,pay=2520,searches=2,loot=6))
        self.assertEqual(battle.expedition_trial(r,1,7,0,3,7)['loot'],0)

    def test_payroll(self):
        r = design.read('ranch')
        self.assertEqual([travel_rate(r,'normal',0,(),ask) for ask in (0,25,50,75,100)],[80,85,90,95,100])
        self.assertEqual(travel_rate(r,'hard',800,['tracks','tracks']),160+40+20)
        self.assertEqual(travel_rate(r,'extreme',2800,['a','b','c'],100),300+80+40)
        rows = [travel_rate(r,'normal',xp,(),ask) for xp in r['recruitment']['tier_xp'] for ask in (0,100)]
        self.assertEqual(rows,sorted(rows))

    def test_hunt_return(self):
        import json
        r = design.read('ranch')
        m = dict(status='home',idle=20,missed=1)
        start_trip(r,m,21,'forest',Random(9))
        expected = m['pending_loot'].copy()
        with self.assertRaises(ValueError):
            start_trip(r,m,21,'forest',Random(8))
        loaded = json.loads(json.dumps(m))
        self.assertEqual(finish_trip(r,loaded,21),expected)
        self.assertEqual(finish_trip(r,loaded,21),{})
        self.assertEqual(member_day(r,loaded,21),'stay')
        self.assertEqual((loaded['idle'],loaded['idle_bonus'],loaded['missed']),(0,3,1))
        with self.assertRaises(ValueError):
            start_trip(r,loaded,21,'forest',Random(8))
        for n in range(1,25):
            self.assertEqual(member_day(r,loaded,21+n),
                             'stay' if n<17 else 'warn' if n<24 else 'leave')

    def test_hunt_no_stacking(self):
        r = design.read('ranch')
        m = dict(status='home',idle=11)
        for day in (12,13):
            start_trip(r,m,day,'forest',Random(day))
            self.assertTrue(finish_trip(r,m,day))
            self.assertEqual(m['idle_bonus'],3)
        m['status']='deployed'
        self.assertEqual(member_day(r,m,14),'stay')
        self.assertEqual(m['idle_bonus'],0)
        for state in ('deployed','training','injured','dead'):
            with self.assertRaises(ValueError):
                start_trip(r,dict(status=state),15,'forest',Random(2))

    def test_trees_by_the_yard(self):
        t, fence = design.read('ranch')['trees'], design.read('resources')['jobs']['fence']['cost']['wood']
        well = design.read('ranch')['water']['sources']['well']['cost']['wood']
        self.assertGreaterEqual(t['wood'],2*fence)  # one tree is enough to mend two pieces
        self.assertLess(t['wood'],well)
        # Felling everything helps once, after that the trips still bring more wood.
        self.assertLess(t['count']*t['wood']/t['grow_days'],2*design.read('ranch')['trips']['forest']['loot'][0]['count'])

    def test_bushes_and_herbs_by_the_yard(self):
        r = design.read('ranch'); wild = {w['id']: w for w in r['wild']}
        self.assertEqual(set(wild), {'bush', 'yarrow', 'herbs', 'jimsonweed', 'marble'})
        self.assertEqual((wild['bush']['item'], wild['bush']['give']), ('wood', 1))
        self.assertEqual((wild['marble']['item'], wild['marble']['give']), ('stone', 2))  # белый камень на скале
        for w in wild.values():  # дерево выгоднее куста, сбор у дома не заменяет вылазку
            self.assertLess(w['count']*w['give']/w['grow_days'], r['trees']['count']*r['trees']['wood']/r['trees']['grow_days'])
            self.assertLessEqual(w['count']*w['give']/w['grow_days'], 1)

    def test_town_shops(self):
        from price_catalog import base_prices
        town, trade, res = design.read('town'), design.read('loot')['trade'], design.read('resources')['items']
        self.assertEqual((town['sell_percent'], town['buy_percent']), (trade['price_percent']['ranch'], trade['buy_percent']['ranch']))
        sold, own = {}, base_prices()
        for shop in town['shops']:
            for w in shop['wares']:
                self.assertNotIn(w['item'], sold, 'каждый товар только в своей лавке'); sold[w['item']] = shop['id']
                self.assertEqual(w['cents'], own[w['item']], w['name'])
                self.assertNotIn('seed', w['item'])
        for item in sold:
            self.assertEqual(sold[item] == 'market', res.get(item, {}).get('buyer') == 'Рынок', item)

    def test_trip_chances(self):
        from collections import Counter
        r, rng = design.read('ranch'), Random(5)
        for place in ('forest','creek','hills'):
            trip, counts, food = r['trips'][place], Counter(), 0
            for _ in range(4000):
                m = dict(status='home')
                start_trip(r,m,1,place,rng)
                loot = finish_trip(r,m,1)
                food += loot.get('meat',0)
                counts.update(loot.keys())
            for row in trip['loot']:
                self.assertAlmostEqual(counts[row['item']]/40,row['percent'],delta=3)
            self.assertTrue(.7 <= food/4000 <= 1.3)  # a man feeds himself, no more
        own = [f['id'] for f in r['trips']['forest']['finds']]
        for i in range(200):
            m = dict(status='home')
            start_trip(r,m,1,'forest',Random(i),own[:2])
            self.assertIn(finish_trip(r,m,1).get('find'),(None,own[2]))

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
        built = ['home_1','office_1']
        self.assertEqual(batch,weekly_visit(r,self.p['backgrounds'],visits,7,built,rng))
        self.assertEqual(len(weekly_visit(r,self.p['backgrounds'],visits,8,built,rng)),4)
        for row in r['recruitment']['by_rating']:
            tiers = [recruit_tier(r,row['from'],i) for i in range(100)]
            self.assertEqual([tiers.count(i) for i in range(7)],row['weights'])

    def test_hire_price(self):
        r = design.read('ranch')
        self.assertEqual(hire_price(r,6,5),40000)  # the author's example
        self.assertEqual({hire_price(r,0,n) for n in range(1,11)},{300})
        for tier in range(1,7):
            row = [hire_price(r,tier,n) for n in range(1,11)]
            self.assertEqual(row,sorted(set(row)))
            self.assertGreater(row[0],hire_price(r,tier-1,1))

    def test_rank_gates(self):
        r = design.read('ranch')
        self.assertEqual({recruit_tier(r,0,i) for i in range(100)},{0})
        self.assertEqual(recruit_tier(r,24,99),6)
        for tier,xp in enumerate(r['recruitment']['tier_xp']):
            self.assertEqual(rank_index(r,xp),tier)
            if tier:
                self.assertEqual(rank_index(r,xp-1),tier-1)
        r['recruitment']['by_rating'][0]['weights']=[99,0,0,0,1,0,0]
        with self.assertRaisesRegex(ValueError,'Порог'):
            design.validate_ranch(self.r,r)

    def test_desk_limits_growth_and_hiring(self):
        r = design.read('ranch')
        for built, rank, top in (([],3,1599), (['office_2'],5,4499), (['office_2','office_3'],7,7000)):
            self.assertEqual(rank_limit(r,built),rank)
            self.assertEqual(award_trip_xp(r,top-1,900,activity='manual_hard',built=built),min(top,7000) if top<7000 else 7000)
            seen = {xp for seed in range(300) for _,_,xp in weekly_visit(r,self.p['backgrounds'],{},1,built,Random(seed),24)}
            self.assertEqual(max(seen),r['recruitment']['tier_xp'][rank-1])

    def test_rank_progress_requires_travel(self):
        r = design.read('ranch')
        for activity in ('book','training','local_hunt','other_team'):
            self.assertEqual(award_trip_xp(r,6999,100,activity=activity),6999)
        self.assertEqual(award_trip_xp(r,2700,400,activity='ordinary'),3100)
        self.assertEqual(award_trip_xp(r,6900,400,activity='ordinary'),7000)
        self.assertEqual(award_trip_xp(r,4400,3000,activity='manual_hard'),6999)
        for kwargs in ({'success':False},{'returned':False}):
            self.assertEqual(award_trip_xp(r,6999,500,activity='manual_hard',**kwargs),6999)
        self.assertEqual(award_trip_xp(r,6999,1,activity='manual_hard'),7000)

    def test_story_horses(self):
        for name,tier in (('blizzard','working'),('september','missing')):
            r = design.read('ranch')
            r['story_horses'][name]['price_tier'] = tier
            with self.assertRaisesRegex(ValueError,'сюжетная лошадь'):
                check_site(r,design.read('resources'))

    def test_plot_and_progression(self):
        for case in ('collision','order','material','place'):
            r, c = design.read('ranch'), design.read('chapters')
            if case=='collision':
                r['plot']['areas']['garden']=r['plot']['areas']['house']
            if case=='order':
                c['chapters'][0]['projects'].append('home_3')
            if case=='material':
                c['buildings']['workshop']['levels'][0]['cost']['tin']=1
            if case=='place':
                del r['plot']['buildings']['kitchen']
            with self.assertRaises(ValueError):
                check_site(r,design.read('resources'),c)

    def test_construction(self):
        r = design.read('ranch')
        state = dict(built={'home_1'},chapter=1,growing={},cash=10000,items=dict(wood=12,board=24,beam=6,clay=18,nails=36,glass=1))
        for chapter,glass in ((1,2),(2,1)):
            state['chapter'],state['items']['glass'] = chapter,glass
            with self.assertRaises(ValueError):
                start_build(r,state,'home_2')
        self.assertEqual(state['cash'],10000)
        state['items']['glass'] = 2
        start_build(r,state,'home_2')
        self.assertEqual((state['cash'],set(state['items'].values())),(0,{0}))
        with self.assertRaises(ValueError):
            start_build(r,state,'home_2')
        self.assertEqual(capacity(r,state['built'],'beds'),3)
        for _ in range(6):
            next_day(state)
        self.assertEqual((state['growing'],capacity(r,state['built'],'beds')),({},5))

    def test_site_plan_is_current(self):
        from ranch_plan import render
        drawn = Path(design.__file__).resolve().parents[1]/'design/RANCH_PLAN.svg'
        self.assertEqual(drawn.read_text(encoding='utf-8'),render())

    def test_native_hires_are_mostly_archers(self):
        from ranch_trial import native_novice
        people, need = design.read('people'), design.read('combat')['strength_by_level']['bow'][0]
        self.assertIn(people['native_hires']['passive'],design.read('skills')['passive'])
        many = [native_novice(people,'trapper',Random(i),6) for i in range(4000)]
        archers = [m for m in many if m['archer']]
        self.assertAlmostEqual(len(archers)/len(many),.7,delta=.03)
        self.assertAlmostEqual(sum(m['poison'] for m in archers)/len(archers),.3,delta=.03)
        for m in many:
            self.assertEqual(sum(m['stats'].values()),people['limits']['novice_total'])
        for m in archers:
            self.assertGreaterEqual(m['stats']['strength'],need)
            self.assertEqual(m['stats']['shoot'],5)
        self.assertFalse(any(native_novice(people,'trapper',Random(i),5)['poison'] for i in range(500)))

    def test_every_level_gives_its_total(self):
        r = design.read('ranch')
        for field,name,totals in (('beds','home',[3,5,6,8]),('stalls','stable',[4,6,6,8]),('hen_capacity','coop',[5,10]),
                                  ('reserve_food','kitchen',[48,48,96])):
            built = [f'{name}_{i}' for i in range(1,len(totals)+1)]
            self.assertEqual([capacity(r,built[:i],field) for i in range(1,len(totals)+1)],totals)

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
