"""Offline balance checks only. The caller chooses whom to provision first."""
from __future__ import annotations
from dataclasses import dataclass

from construction_trial import capacity as capacity_of


def can_hire(ranch, first_hunt_won, cash, food, water):
    u = ranch['upkeep']
    return ((first_hunt_won or not ranch['opening']['hire_requires_first_kill'])
            and cash >= u['hire_cents'] and food >= u['food_per_person_day']
            and water >= u['water_per_person_day'])


def evening(ranch, food, water, missed):
    u = ranch['upkeep']
    if missed >= u['grace_days']:
        return food, water, missed
    if food < u['food_per_person_day'] or water < u['water_per_person_day']:
        return food, water, missed + 1
    return food - u['food_per_person_day'], water - u['water_per_person_day'], 0


def carry_water(ranch, source, stored, hours=0):
    """Water at home after one day of carrying, there is no upper limit. Walks to the spring still help beside a well."""
    s = ranch['water']['sources']
    if s[source].get('endless'):
        return float('inf')
    return stored + s[source].get('per_day', 0) + hours * s['spring']['per_hour']


def water_need(ranch, people, horses=0, coop=False):
    d = ranch['water']['drinks_per_day']
    return people * d['person'] + horses * d['horse'] + coop * d['coop']


def rank_index(ranch, xp):
    if not 0 <= xp <= ranch['recruitment']['tier_xp'][-1]:
        raise ValueError('Опыт вне шкалы')
    return sum(xp >= threshold for threshold in ranch['recruitment']['tier_xp']) - 1


def road_skills(people, specialty, rank, choices=()):
    """The past gives the first point. The player spends one more at each listed rank."""
    limits, skills = people['limits'], dict(people['roles']['guard']['base'])
    skills[specialty] += limits['road_start']
    if len(choices) > sum(rank >= r for r in limits['road_point_ranks']):
        raise ValueError('Очков походных навыков меньше')
    for key in choices:
        if skills[key] >= limits['skill'][1]:
            raise ValueError('Навык уже на максимуме')
        skills[key] += 1
    return skills


def rank_limit(ranch, built):
    """Highest rank the desk in the office allows, from 1 to 7. It limits both growth and hiring."""
    for project, rank in ranch['recruitment']['rank_gates'].items():
        if project not in built:
            return rank - 1
    return len(ranch['recruitment']['tiers'])


def award_trip_xp(ranch, xp, earned, *, activity, returned=True, success=True, built=None):
    rec = ranch['recruitment']
    if not returned or not success or activity not in rec['progression_caps']:
        return xp
    cap = rec['progression_caps'][activity]
    if xp < rec['tier_xp'][-2]:
        cap = min(cap,rec['tier_xp'][-1]-1)
    if built is not None and rank_limit(ranch, built) < len(rec['tier_xp']):
        cap = min(cap, rec['tier_xp'][rank_limit(ranch, built)]-1)
    return max(xp,min(xp+earned,cap))


def travel_rate(ranch, risk, xp, relevant_skills, ask=50):
    """Pay for one day on the road. ask is 0..100, how much this person wants, drawn once and kept for life."""
    u = ranch['upkeep']
    low, high = u['wage_cents'][rank_index(ranch, xp)]
    step = u['wage_step_cents']
    wage = low + round((high - low) * ask / 100 / step) * step
    return wage + u['risk_bonus'][risk] + min(len(set(relevant_skills)), u['max_paid_skills']) * u['bonus_per_skill']


def payroll(ranch, risk, profiles, days):
    return sum(travel_rate(ranch, risk, xp, skills) for xp,skills in profiles)*days


def idle_day(ranch, days, *, deployed=False, available=True, bonus=0):
    u = ranch['upkeep']
    days = 0 if deployed else days + int(available)
    state = ('leave' if days >= u['idle_exit_days'] + bonus else
             'warn' if days >= u['idle_warning_days'] + bonus else 'stay')
    return days, state


def spend_hours(ranch, member, day, hours):
    """Everybody has a day of their own. Returns the hours left today."""
    if member['status'] != 'home' or member.get('is_owner', False) or member.get('work_day', day) > day:
        raise ValueError('Боец занят')
    used = hours + (member['used_hours'] if member.get('work_day') == day else 0)
    left = ranch['clock']['end'] - ranch['clock']['start'] - used
    if left < 0:
        raise ValueError('Сегодня не успеет')
    member.update(work_day=day, used_hours=used)
    return left


def start_errand(ranch, member, day, name):
    spend_hours(ranch, member, day, ranch['errands'][name]['hours'])
    member.update(status='errand', hunt_day=day, pending_loot=ranch['errands'][name]['brings'].copy())


def finish_errand(member, day):
    """Only a trip resets the idle days, an errand just does not add one."""
    if member['status'] != 'errand' or member['hunt_day'] != day:
        return {}
    member['status'] = 'home'
    return member.pop('pending_loot')


def day_of_duties(ranch, duties):
    """What one person gets done today. The list order is the order of work, what does not fit is skipped."""
    left, done = ranch['clock']['end'] - ranch['clock']['start'], []
    for name in duties:
        if name not in done and ranch['duties']['hours'][name] <= left:
            left -= ranch['duties']['hours'][name]
            done.append(name)
    return done


def start_trip(ranch, member, day, place, rng, owned=()):
    """Everything on the list has a chance of its own. Things for the house never repeat."""
    trip = ranch['trips'][place]
    spend_hours(ranch, member, day, ranch['trips']['hours'])
    loot, left = {}, [f['id'] for f in trip['finds'] if f['id'] not in owned]
    for row in trip['loot']:
        if rng.randrange(100) >= row['percent']:
            continue
        if row['item'] != 'find':
            loot[row['item']] = row['count']
        elif left:
            loot['find'] = left[rng.randrange(len(left))]
    member.update(status='trip', hunt_day=day, pending_loot=loot)


def finish_trip(ranch, member, day):
    if member['status'] != 'trip' or member['hunt_day'] != day:
        return {}
    member.update(status='home', idle=0, idle_bonus=ranch['trips']['bonus_days'])
    return member.pop('pending_loot')


def member_day(ranch, member, day, available=True):
    if member['status'] in ('trip', 'errand') or member.get('hunt_day') == day:
        return 'stay'
    deployed = member['status'] == 'deployed'
    if deployed:
        member['idle_bonus'] = 0
    member['idle'], state = idle_day(ranch, member['idle'], deployed=deployed,
                                     available=available, bonus=member.get('idle_bonus',0))
    return state


@dataclass(frozen=True)
class Departure:
    person_id: str
    departure_id: str
    visit_day: int | None

    def visible(self, ranch, day):
        return self.visit_day is not None and 0 <= day-self.visit_day < ranch['upkeep']['bar_stay_days']


def depart(ranch, log, person_id, departure_id, day, reason, rng):
    key = (person_id, departure_id)
    if key not in log:
        if reason not in ('death','idle','dismissed','shortage'):
            raise ValueError('Причина ухода')
        u = ranch['upkeep']
        visit = None
        if reason != 'death' and rng.randrange(100) < u['bar_return_pct']:
            visit = day + rng.randint(*u['bar_delay_days'])
        log[key] = Departure(person_id, departure_id, visit)
    return log[key]




def hunting_days(ranch, days, sold_first_day=0, *, rebuilding=False):
    r = ranch['recovery']
    cash, food = ranch['start']['treasury_cents'], ranch['opening']['starting_food']
    if rebuilding:
        cash, food = 0, 0
    if not 0 <= sold_first_day <= r['hunt_meat']:
        raise ValueError('Недопустимое количество мяса')
    for day in range(days):
        sold = 0 if day else sold_first_day
        cash += sold*r['meat_price_cents'] + r['hunt_hides']*r['hide_price_cents']
        food += (r['hunt_meat']-sold)*r['food_per_meat']
        food = min(ranch['start']['reserve_food'], max(0, food-r['owner_food_per_active_day']))
    return cash, food


def livestock_day(ranch, built, day, *, hens, horses, halves, eggs=0, policy='food',
                  rent=0, reserved=0, away=0, brooding=False, raising=False):
    """One day after protecting human rations. Food is counted in half-portions."""
    a, p = ranch['livestock'], ranch['poultry']
    capacity = lambda field: capacity_of(ranch, built, field)
    if (not 0<=hens<=capacity('hen_capacity') or not (0<=away<=horses and 0<=rent<=min(a['postal_limit'],horses-away-int(raising)) and horses<=capacity('stalls'))
            or min(halves,eggs,reserved)<0 or day<1 or policy not in ('food','sell','keep')):
        raise ValueError('Проверить животных и запасы')
    if brooding and not hens:
        raise ValueError('Нужна наседка')
    available = max(0,halves-reserved)
    coop_cost = a['half_units_per_coop']
    fed = hens if hens and available>=coop_cost else 0
    coop = coop_cost if fed else 0
    grazed = min(horses-away, capacity('grazing'))
    horses_fed = grazed + min(horses-away-grazed,(available-coop)//a['half_units_per_horse'])
    consumed = coop + (horses_fed-grazed)*a['half_units_per_horse']
    eggs += max(0,fed-int(brooding))*p['eggs_per_hen']
    batches = eggs//p['eggs_per_batch'] if policy!='keep' else 0
    if policy=='food':
        batches = min(batches,(2*capacity('reserve_food')-halves+consumed)//2)
    if halves>2*capacity('reserve_food'):
        raise ValueError('Запас превышает вместимость')
    eggs -= batches*p['eggs_per_batch']
    made = 2*batches if policy=='food' else 0
    sold = batches*p['batch_price_cents'] if policy=='sell' else 0
    postal = (day-1)%7+1 in a['postal_days']
    hire = min(rent,max(0,horses_fed-int(raising)))*a['rental_cents'] if postal else 0
    return dict(halves=halves-consumed+made,eggs=eggs,feed=consumed,produced=made,
                egg_sales=sold,rent=hire,brood_tick=int(brooding and fed>0),
                foal_tick=int(raising and horses_fed>0))


def start_brood(ranch, built, hens, eggs, *, active=False):
    """One hen sits at a time. Foals follow horses.json."""
    cfg = ranch['livestock']['brood']
    free = capacity_of(ranch, built, 'hen_capacity') - hens
    if active or hens < 1 or free < 1 or eggs < cfg['eggs']:
        raise ValueError('Нужны свободная наседка, место и яйцо')
    return dict(days=cfg['days'], young=min(cfg['young'], free), eggs=eggs-cfg['eggs'])


def harvest_trial(garden, resources, planted, sold, side):
    """One complete cycle on prepared ground, one decision per plot."""
    if side not in garden['sides'] or len(planted) > side**2:
        raise ValueError('Не хватает секций')
    if not set(sold) <= set(range(len(planted))):
        raise ValueError('Неизвестная секция')
    cash = food = 0
    for i, crop_id in enumerate(planted):
        crop = garden['crops'][crop_id]
        if i in sold:
            cash += crop['sale_cents']
        else:
            food += resources['food_yield'][crop_id]
    return cash, food


def dialogue_available(talk_allowed, required_language, active_speakers):
    return talk_allowed and any(not required_language or required_language in languages
                                for languages in active_speakers)


def recruit_tier(ranch, rating, roll):
    """The rating is the number of finished building levels. Furniture does not count."""
    if not 0 <= roll < 100 or rating < 0:
        raise ValueError('Неверный бросок или рейтинг')
    row = [r for r in ranch['recruitment']['by_rating'] if rating >= r['from']][-1]
    for tier, weight in enumerate(row['weights']):
        if roll < weight:
            return tier
        roll -= weight
    raise ValueError('Неполная таблица кандидатов')


def hire_price(ranch, tier, chapter):
    """Strong people cost more as the game goes on. A novice never does, so a ruined ranch can start again."""
    rec = ranch['recruitment']
    cents, grow = rec['hire_by_rank_cents'][tier], rec['hire_chapter']
    if tier == 0:
        return cents
    return round(cents * (100 + grow['step_percent'] * (chapter - grow['base'])) / 10000) * 100


def novice_stats(people, background, rng, start=None, keep=()):
    """Move single points between two stats, keeping bounds and the total."""
    limits = people['limits']
    low, high = limits['novice_stat']
    stats = dict(start or people['backgrounds'][background]['stats'])
    for _ in range(limits['novice_shifts']):
        source = rng.choice([k for k in stats if stats[k]>low and k not in keep])
        target = rng.choice([k for k in stats if stats[k]<high and k!=source])
        stats[source] -= 1
        stats[target] += 1
    return stats


def native_novice(people, background, rng, bosses_beaten=0):
    """Most native hires are archers: strong, sharp and with a bow perk instead of the one from the past."""
    n = people['native_hires']
    if rng.randrange(100) >= n['bow_percent']:
        return dict(archer=False, poison=False, stats=novice_stats(people, background, rng))
    poison = bosses_beaten >= n['poison']['after_boss'] and rng.randrange(100) < n['poison']['percent']
    return dict(archer=True, poison=poison, stats=novice_stats(people, background, rng, n['stats'], n['keep']))


def weekly_visit(ranch, backgrounds, visits, day, built, rng, rating=0):
    """Call on each campaign morning, including skipped days. Store once per week."""
    r = ranch['recruitment']
    elapsed = day-r['first_visit_day']
    if elapsed < 0:
        return ()
    start = day-elapsed%r['interval_days']
    if start not in visits:
        if start != day:
            raise ValueError('Пропущено утро обновления')
        n = capacity_of(ranch, built, 'candidates')
        visits[start] = tuple((f'visit-{start}-{i}',rng.choice(sorted(backgrounds)),
                               r['tier_xp'][min(recruit_tier(ranch,rating,rng.randrange(100)), rank_limit(ranch,built)-1)])
                              for i in range(n))
    return visits[start]
