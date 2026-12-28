"""Offline proposals for the design discussion. No actual attacks in Godot."""
def order(units):
    return [u for u in sorted(units, key=lambda u: (-units[u]['initiative'], u))
            if units[u].get('active', True) and units[u].get('side') != 'civilian'
            and not units[u].get('unconscious') and units[u].get('health',100)>0]


def chance(rules, weapon, distance, mode='shot', skill=5, quality='standard',
           cover='open', blocked=False, small=False, grass=False, dodge=0, marksman=False, blind=False, strength=5):
    if not 1 <= skill <= 10:
        raise ValueError('Стрельба от 1 до 10')
    w, a = rules['weapons'][weapon], rules['aim']
    if (strength < w.get('strength_required',1) or blocked or mode not in w.get('shots',[]) or not 1 <= distance <= len(w['base'])):
        return None
    raw = (w['base'][distance-1] + (skill-a['reference_skill'])*a['skill_step']
           + a['quality'][quality] + a['mode'][mode] - a['cover'][cover]
           - a['small_target']*small - a['grass']*grass - dodge)
    if marksman and mode == 'aimed':
        raw += a['marksman']
    if blind:
        raw = min(100,raw) - a['blind_penalty']
    if not blind and distance == 1 and cover == 'open' and not (small or grass or dodge):
        floor = a['aimed_point_blank'] if mode == 'aimed' else a['point_blank']
        return max(floor, min(raw,100))
    return max(0, min(raw,99))


def options(kind, wildlife_success=False, negotiation_success=False, spotted_early=False):
    choices = {'fight'}
    if kind == 'animals' and wildlife_success:
        choices.add('avoid')
    if kind == 'dispute' and negotiation_success:
        choices.add('agreement')
    if kind == 'patrol' and spotted_early:
        choices.add('detour')
    return choices


def equipped(weapon, arrows, cartridges, *, rules, strength=5):
    if weapon == 'knife':
        return True
    if weapon == 'bow':
        return arrows > 0 and strength >= rules['weapons']['bow']['strength_required']
    return weapon in ('revolver','shotgun','rifle') and cartridges > 0


def sand_allowed(rules, known, terrain, distance, ap, uses=0, blocked=False):
    s = rules['sand']
    return (s['requires'] in known and terrain in s['terrain']
            and distance == 1 and ap >= rules['cost']['sand']
            and uses < s['uses_per_battle'] and not blocked)


def end_own_turn(turns_blind):
    return max(0, turns_blind-1)


def next_delta(rules, spent, delta=0, dazed=False, watch=False):
    """Return next turn's saved point or debt after a legal turn."""
    flex = rules['flex']
    budget = rules['ap'] + delta - (rules['impact']['daze_penalty'] if dazed else 0)
    extra = flex['advance'] if delta == 0 and not dazed else 0
    if not 0 <= spent <= min(flex['turn_cap'], budget + extra):
        raise ValueError('Недостаточно очков')
    return min(0 if watch else flex['reserve'], budget - spent)


def can_staff(roles, capacity, bounds):
    return (bounds[0] <= len(roles) <= min(bounds[1],capacity)
            and set(roles) <= {'guard'})


def expedition_trial(ranch, count, days, survivors, sites, available_loot, *, risk="normal", profiles=None, pack_horse=False):
    from ranch_trial import payroll
    if profiles is None:
        profiles = [(0,())]*count
    if len(profiles)!=count:
        raise ValueError("Размер отряда")
    if not (1 <= count <= 4 and 0 <= survivors <= count):
        raise ValueError('Размер отряда')
    u, s = ranch['upkeep'], ranch['scouting']
    animal = ranch['livestock']
    feed = days*animal['half_units_per_horse']/2 if pack_horse else 0
    slots = survivors*s['loot_slots_per_survivor']
    if survivors and pack_horse:
        slots += animal['pack_slots']
    return dict(food=count*days*u['food_per_person_day']+feed,
                water=count*days*u['water_per_person_day'],
                pay=payroll(ranch,risk,profiles,days),
                searches=min(sites,count*s['search_per_member']),
                loot=min(available_loot,slots))


def helper_fits(pilot, escorts):
    return escorts < pilot['battle_max']['party'] and pilot['settler_helpers_max'] > 0


def melee_damage(rules, strength):
    return rules['weapons']['knife']['damage'] + rules['strength']['damage_step'] * (
        strength - rules['strength']['reference'])


def knockout_chance(rules, attacker, defender, hp, learned, adjacent, *,
                    strength=5, max_hp=100, blocked=False, used=False):
    if not learned or not adjacent or blocked or used or not 0 < hp <= max_hp:
        return None
    k = rules['impact']['knockout']
    raw = (k['base'] + k['melee_step'] * (attacker-defender)
           + k['strength_step'] * (strength-rules['strength']['reference']))
    if 100*hp <= k['wounded_pct']*max_hp:
        raw += k['wounded_bonus']
    return max(k['minimum'],min(k['maximum'],raw))


def battle_result(units):
    sides = {units[key]['side'] for key in order(units)}
    if 'party' not in sides:
        return 'defeat' if 'hostile' in sides else 'mutual'
    return 'ongoing' if 'hostile' in sides else 'victory'
