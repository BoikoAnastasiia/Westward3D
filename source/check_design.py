"""Offline checks for the design catalogue. This does not start or alter a game."""
from pathlib import Path
import json
import sys
from collections import Counter

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'data/design'


def require(valid, message):
    if not valid:
        raise ValueError(message)


def unique(items):
    result = {}
    for key, value in items:
        require(key not in result, 'Повтор ключа ' + key)
        result[key] = value
    return result


def read(name):
    value = json.loads((DATA / (name+'.json')).read_text(encoding='utf-8'), object_pairs_hook=unique)
    require(value['schema'] == 1, name + ': неизвестная схема')
    return value


def number(value, bounds, label):
    require(type(value) is int and bounds[0] <= value <= bounds[1],
            f'{label} = {value}, допустимо {bounds}')


def eligible(world):
    # Only complete authored itineraries. Shared places never imply transfers.
    ports = {}
    for route_id, route in world['itineraries'].items():
        goals = ports.setdefault(route['port'], {})
        require(route['goal'] not in goals, f'{route_id}: два пути для одной пары')
        goals[route['goal']] = route_id
    return ports


def validate_world(rules, world):
    require(world['status']=='fixture', 'Эта проверка предназначена для условной карты')
    agreed, draft = rules['agreed'], rules['draft']
    require(agreed['route_mode']=='automatic_fixed_itinerary', 'Ручной выбор пути не предусмотрен')
    require(agreed['content_mode']=='shared_era' and agreed['setting_era']==[1820,1880],
            'Единая эпоха 1820–1880')
    limits = draft['route_limits']
    for group in ('places','stages','itineraries'):
        for key, record in world[group].items():
            require(not {'year','years','start_year','end_year'}.intersection(record),
                    key+' ограничение по году не предусмотрено')
    places, stages = world['places'], world['stages']
    for key, place in places.items():
        require(place['type'] in ('port','stop','goal'), key+' тип места')
    for key, stage in stages.items():
        require(stage['from'] != stage['to'], key+' нулевая петля')
        for end in ('from','to'):
            require(stage[end] in places,key+' неизвестное место')
        for field in ('distance','risk_pct'):
            number(stage[field],limits[field],key+' '+field)
        for field, pool in [('terrain','terrain'),('surface','surface'),('camp','camp_types')]:
            require(stage[field] in draft[pool],key+' '+field)
    used = set()
    for key, route in world['itineraries'].items():
        current = route['port']
        require(places[current]['type']=='port' and places[route['goal']]['type']=='goal', key+' неверные концы')
        number(len(route['stages']),[1,limits['stages_max']],key+' длина')
        for index, code in enumerate(route['stages']):
            stage = stages[code]
            require(stage['from']==current, key+' разрыв перед '+code)
            if index:
                require(places[current]['type']=='stop',key+' промежуточный пункт')
            current = stage['to']
            used.add(code)
        require(current==route['goal'],key+' неверная цель')
    require(used==set(stages),'Есть участки вне маршрутов')
    require(eligible(world),'Нет полного пути')


def validate_people(rules, people):
    a,d = rules['agreed'],rules['draft']
    campaign = a['campaign']
    owner = campaign['owner']
    require(owner=='veteran' and campaign['owner_can_deploy'] is False,
            'Ветеран остаётся на ранчо')
    require(owner not in a['party_roles'] and owner not in d['pilot']['party'],
            'Владелец не входит в отряд')
    for key in ('camp_models','battle_models'):
        require(owner not in {model.lower() for model in rules['prototype'][key]},
                'Владелец не участвует в походных сценах')
    require(campaign['expedition_wipeout']=='return_to_ranch' and
            campaign['retain_ranch_progress'] is True, 'Потеря отряда сохраняет ранчо')
    limits, roles = people['limits'],people['roles']
    require(people['status']=='draft','Неверный статус персонажей')
    require(set(roles)==set(a['party_roles'])==set(d['pilot']['party']),'Состав ролей')
    require(len(people['skills'])==limits['skill_count'],'Количество навыков')
    require(set(d['pilot']['battle_max'])==set(a['sides']),'Стороны боя')
    require(set(rules['prototype']['battle_models'].values())==set(a['sides']),'Модели сторон')
    for role, record in roles.items():
        require(set(record['base'])==set(people['skills'])-{'shoot','melee'},role+' походные навыки')
        for skill, score in record['base'].items():
            number(score,limits['skill'],role+' '+skill)
        require(sum(record['base'].values())==(0 if role=='guard' else limits['road_points']),role+' сумма навыков')
        for stat, score in record.get('stats',{}).items():
            number(score,limits['combat_skill'],role+' '+stat)
    require('specialty' not in roles['guard'],'Специализацию охранника задаёт прошлое')
    require(roles['settler']['specialty'] in people['skills'],'Специализация переселенца')
    stats = set(limits['stat_caps'])
    for key, record in people['backgrounds'].items():
        require(set(record['stats'])==stats,key+' характеристики')
        for stat, score in record['stats'].items():
            number(score,limits['novice_stat'],key+' '+stat)
        require(sum(record['stats'].values())==limits['novice_total'],key+' сумма характеристик')
        require(record['specialty'] in roles['guard']['base'],key+' походный навык')
        require(('passive' in record) != ('technique' in record),key+' одно стартовое умение')
        require(record.get('passive') in {None,*people['passives']} and
                record.get('technique') in {None,*people['perks']},key+' неизвестное умение')
    require(limits['combat_skill']==a['combat']['skill_range']==[1,10], 'Шкала боевых навыков')
    require(a['combat']['escort_size']==[1,4] and d['pilot']['battle_max']['party']==4, 'Размер отряда')
    for code, check in people['checks'].items():
        require(check['skill'] in people['skills'],code+' неизвестный навык')
    number(len(people['perks']),[1,limits['perk_count_max']],'перки')
    for key, perk in people['passives'].items():
        require(set(perk)=={'name','check'} and perk['check'] in people['checks'],key+' неверный эффект')
    unlock = limits['perk_unlock_xp']
    ranks = limits['rank_xp']
    require(len(ranks)==7 and ranks==sorted(set(ranks)) and ranks[0]==0 and ranks[-1]==limits['xp'][1],'Пороги рангов')
    steps = [b-a for a,b in zip(ranks,ranks[1:])]
    require(steps==sorted(steps),'Каждый следующий ранг не дешевле прошлого')
    number(limits['points_per_rank'],[1,5],'Очки за ранг')
    require(limits['perk_ranks']==[1,1,4,6] and unlock==[ranks[i-1] for i in limits['perk_ranks']],'Порядок открытия слотов')
    require(sorted(set(limits['perk_ranks']+limits['passive_ranks']))==list(range(1,8)) and len(limits['passive_ranks'])==4,'Каждый ранг даёт перк')
    for threshold in unlock:
        number(threshold,limits['xp'],'порог')
    counts = Counter()
    for person, example in people['examples'].items():
        counts[example['role']] += 1
        number(example['xp'],limits['xp'],person+' опыт')
        learned = example['passives']
        require(len(learned)==len(set(learned)) and set(learned)<=set(people['passives']),person+' пассивные умения')
        chosen = example['perks']
        require(len(chosen)==len(set(chosen)) and set(chosen)<=set(people['perks']),person+' набор перков')
        require(len(chosen)<=sum(t<=example['xp'] for t in unlock),person+' лишний перк')
        require(('background' in example)==(example['role']=='guard'),person+' прошлое только у охранника')
        if 'background' in example:
            past = people['backgrounds'][example['background']]
            require(past.get('passive') in {None,*learned},person+' умение из прошлого')
    require(dict(counts)==d['pilot']['party'],'Состав каравана')
    require({k:v['role'] for k,v in people['examples'].items()}==rules['prototype']['camp_models'],'Роли моделей лагеря')
    for key, pace in d['paces'].items():
        for field in ('distance','food','fatigue'):
            number(pace[field],[1,100],key+' '+field)


def validate_ranch(rules, ranch):
    campaign = rules['agreed']['campaign']
    start, caps = ranch['start'], ranch['limits']
    for key, contract in ranch['contract_examples'].items():
        number(contract['recommended'],rules['agreed']['combat']['escort_size'],key+' рекомендованный состав')
        require(len(contract['suggested_passives'])<=contract['recommended'],key+' пожелания заказчика')
    projects = ranch['projects']
    number(ranch['clock']['empty_outing_hours'],[0,ranch['clock']['hours']['outing']-1],'Пустая вылазка')
    require(ranch['status']=='draft','Статус ранчо')
    require(start['building']==campaign['ranch_start'] and start['built']==[],
            'Изначально только кирпичный дом')
    number(start['treasury_cents'],[1,2*ranch['upkeep']['hire_cents']-1],'Стартовые деньги')
    number(ranch['opening']['starting_food'],[1,start['reserve_food']],'Стартовое мясо')
    require(len(projects)==caps['projects'],'Количество проектов ранчо')
    ready = set()
    totals = {k:start[k] for k in caps if k!='projects'}
    for key, value in totals.items():
        number(value,[0,caps[key]],key)
    for code, record in projects.items():
        require(record['action'] in campaign['ranch_actions'],code+' тип работы')
        require(set(record['requires'])<=set(projects),code+' неизвестная предпосылка')
        number(record['cost_cents'],[1,100000],code+' цена')
        number(record['hours'],[1,500],code+' часы')
        require(record['materials'],code+' материалы')
        for n in record['materials'].values():
            number(n,[1,100],code+' количество')
        require(record['add'] and set(record['add'])<=set(totals),code+' неизвестный эффект')
        for field, gain in record['add'].items():
            number(gain,[1,caps[field]],code+' '+field)
            totals[field]+=gain
    while len(ready)<len(projects):
        unlocked = {k for k,v in projects.items() if set(v['requires'])<=ready}-ready
        require(unlocked,'Цикл зависимостей ранчо')
        ready.update(unlocked)
    require(all(totals[k]==caps[k] for k in totals),'Итоговые пределы ранчо')
    require(campaign['starting_hires']==0 and campaign['first_battle']=='solo_veteran_hunt'
            and ranch['opening']['hire_requires_first_kill'] is True
            and ranch['opening']['repeat_tutorial_after_wipeout'] is False,
            'Сначала одиночная охота')
    require(campaign['service']=='escort_only' and set(campaign['client_transport'])=={'wagon','horses'}
            and projects['stable']['add']=={'private_stalls':1}
            and start['private_stalls']==0 and 'fallback' not in ranch, 'Транспорт заказчика')
    r, u = ranch['recovery'], ranch['upkeep']
    require(campaign['owner_can_die'] is False and campaign['owner_can_deploy'] is False
            and r['cash_required_cents']==0 and not r['required_projects']
            and not r['requires_hired_staff'] and not r['requires_consumables']
            and r['owner_recovery_days']>0, 'Охота доступна при разорении')
    rec = ranch['recruitment']
    xp = rec['tier_xp']
    require(rec['interval_days']==7 and len(rec['tiers'])==len(u['level_bonus'])==len(xp)>=7
            and xp==sorted(set(xp)) and xp[0]==0 and xp[-1]>0, 'Ранги найма')
    starts = [row['from'] for row in rec['by_rating']]
    require(starts[0]==0 and starts==sorted(set(starts)),'Рейтинг ранчо')
    require(not any(rec['by_rating'][0]['weights'][1:])
            and all(row['weights'][-1]<=3 for row in rec['by_rating']),'Порог найма')
    prices = rec['hire_by_rank_cents']
    require(len(prices)==len(xp) and prices==sorted(set(prices)) and prices[0]==ranch['upkeep']['hire_cents'],'Цена найма')
    for weights in (row['weights'] for row in rec['by_rating']):
        require(len(weights)==len(rec['tiers'])==len(rec['tier_xp']) and sum(weights)==100
                and all(0<=w<=100 for w in weights),'Вероятности кандидатов')
    require(0 < u['idle_warning_days'] < u['idle_exit_days'] and u['bar_return_pct']==20,
            'Срок простоя и шанс новой встречи')
    require(all(c['risk'] in u['risk_bonus'] for c in ranch['contract_examples'].values()),
            'Надбавка за риск')
    require(u['grace_days']==2 and u['can_rehire_departed'] and projects['coop']['add']['hen_capacity']==ranch['poultry']['first_capacity'],
            'Содержание наёмников')
    require(min(start['staff_capacity'],start['candidates'])>=2 and start['students_per_lesson']>=1
            and min(start['reserve_food'],start['reserve_water'])>0, 'Базовые наём и обучение')


def validate_resources(rules, ranch, data):
    items = data['items']
    hunt = ranch['local_hunt']
    require(hunt['bonus_days']==3 and sum(row['weight'] for row in hunt['outcomes'])==100,
            'Срок и вероятности местной охоты')
    for row in hunt['outcomes']:
        number(row['weight'],[1,100],'Вес исхода охоты')
        require(row['loot'] and set(row['loot'])<=set(items),'Неизвестная добыча')
        for count in row['loot'].values():
            number(count,[1,100],'Количество добычи')
    campaign = rules['agreed']['campaign']
    require(campaign['transfer']=='instant_both_ways', 'Переезды вне контракта')
    require(data['status']=='draft' and set(rules['draft']['resources'])<=set(items), 'Базовые ресурсы')
    for key,item in items.items():
        require(item['sources'] and set(item['sources'])<=set(data['sources']),key+' источник')
    require('craft' not in items['nails']['sources'], 'Гвозди сами не делаем')
    for key,n in data['food_yield'].items():
        require(key in items and key!='food', 'Продукт '+key)
        number(n,[1,100],key)
    require(data['food_yield']['meat']==ranch['recovery']['food_per_meat'],'Порция мяса')
    hen = ranch['poultry']
    require(hen['max_hens']==ranch['limits']['hen_capacity'] and hen['eggs_per_batch']>0
            and data['food_yield'][hen['daily_product']]==1,'Порция яиц')
    animals = ranch['livestock']
    require(animals['half_units_per_coop']==0 and animals['half_units_per_horse']==1
            and set(animals['postal_days'])<=set(range(1,8)), 'Содержание животных')
    decor = {j['decor'] for j in data['jobs'].values() if 'decor' in j}
    for key,job in data['jobs'].items():
        require(job['cost'] and (('decor' in job) != ('output' in job)),key+' результат')
        require('requires_decor' not in job or job['requires_decor'] in decor,key+' подготовка')
        require('hours' not in job,key+' крафт мгновенный')
        for group in (job['cost'],job.get('output',{})):
            for item,n in group.items():
                require(item in items,key+' материал '+item)
                number(n,[1,100],key)
        require('nails' not in job.get('output',{}),'Нельзя изготовить гвозди')


def validate_homestead(data, resources, people):
    g, lib = data['garden'], data['library']
    require(data['status']=='draft' and g['sides']==[1,2,3,4], 'Размер огорода')
    require(len(g['crops'])==16 and set(g['crops'])=={
        k for k,v in resources['items'].items() if 'garden' in v['sources']}, 'Список культур')
    for k,c in g['crops'].items():
        require(k in resources['food_yield'],k+' порции')
        number(c['days'],[1,100],k+' days')
        number(c['sale_cents'],[1,1000],k+' sale_cents')
    for k,t in data['orchard']['trees'].items():
        require('orchard' in resources['items'][k]['sources'] and k in resources['food_yield'],k+' сад')
    require(0 < lib['with_manual_days'] < lib['lesson_days'], 'Срок обучения')
    for k,book in lib['books'].items():
        require(('passive' in book) != ('language' in book), k+' тип книги')
        if 'passive' in book:
            require(book['passive'] in people['passives'], k+' неизвестная пассивка')


def validate_combat(rules, data, resources):
    agreed = rules['agreed']['combat']
    require(agreed['turns']=='individual' and agreed['first']=='highest_initiative'
            and agreed['retreat'] is False and agreed['requires_weapon'], 'Правила боя')
    require(data['status']=='draft','Статус боевой модели')
    for action,cost in data['cost'].items():
        number(cost,[1,data['ap']],action)
    for name,w in data['weapons'].items():
        if 'shots' in w:
            require('ammo' not in w,name+' боезапас не считаем')
            require(set(w['shots'])<=set(data['cost']) & set(data['aim']['mode']),name+' выстрелы')
            require(w['base']==sorted(w['base'],reverse=True),name+' дистанция')
    for key,unit in data['examples'].items():
        number(unit['initiative'],data['initiative'],key)
        number(unit['strength'],data['strength']['range'],key+' сила')
    require(set(data['examples'])=={k for k,v in rules['prototype']['battle_models'].items()
                                  if v!='civilian'},'Участники боя')


def validate_growth(people, ranch, combat):
    limits = people['limits']
    require(limits['rank_xp']==ranch['recruitment']['tier_xp'],'Одна шкала рангов для найма и развития')
    for key, contract in ranch['contract_examples'].items():
        require(set(contract['suggested_passives'])<=set(people['passives']),key+' неизвестное умение')
    for person, example in people['examples'].items():
        if example['role']!='guard':
            continue
        rank = sum(example['xp']>=t for t in limits['rank_xp'])
        now = {k:combat['examples'][person][k] for k in limits['stat_caps']}
        start = people['backgrounds'][example['background']]['stats']
        for stat, score in now.items():
            number(score,[1,limits['stat_caps'][stat]],person+' '+stat)
        # Two novice shifts may move at most two points away from the background.
        require(sum(now.values())==limits['novice_total']+limits['points_per_rank']*(rank-1)
                and sum(max(0,start[k]-now[k]) for k in now)<=limits['novice_shifts'],person+' сумма по рангу')


def load():
    rules, people, world = map(read,('rules','people','route_fixture'))
    validate_people(rules, people)
    validate_world(rules, world)
    ranch = read('ranch')
    validate_ranch(rules,ranch)
    resources = read('resources')
    validate_resources(rules,ranch,resources)
    from construction_trial import check_site
    check_site(ranch,resources)
    combat = read('combat')
    validate_combat(rules,combat,resources)
    validate_growth(people,ranch,combat)
    validate_homestead(read('homestead'),resources,people)
    return rules, people, world


if __name__ == '__main__':
    try:
        r,p,w = load()
        print('OK —',len(p['roles']),'роли,',len(p['backgrounds']),'прошлых,',len(p['skills']),'навыков,',len(p['perks']),'перков')
        print('Все пути эпохи',eligible(w))
    except (ValueError, KeyError, TypeError, IndexError, OSError) as exc:
        sys.exit('Ошибка справочника: '+str(exc))
