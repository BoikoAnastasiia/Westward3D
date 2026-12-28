"""Small offline examples for the campaign design. No Godot runtime state."""
def schedule(clock, jobs, actions):
    hour = clock['start']
    for action in actions:
        cost = jobs[action]['hours'] if action in jobs else clock['hours'][action]
        if hour + cost > clock['end']:
            raise ValueError('Недостаточно часов')
        hour += cost
    return hour


def return_hour(clock, departure, *, gathered=False, hunted=False):
    reserved = clock['hours']['outing']
    if departure < clock['start'] or departure + reserved > clock['end']:
        raise ValueError('Недостаточно часов')
    return departure + (reserved if gathered or hunted else clock['empty_outing_hours'])


def arrival(clients_alive, guards_alive, otherwise):
    if not clients_alive and not guards_alive:
        return 'wipeout'
    if not clients_alive or not guards_alive:
        return 'failed'
    return otherwise


def stock(rules, score):
    return {tier for tier, minimum in rules['shop'].items() if score >= minimum}


def lost_items(carriers, survivors):
    # Each item's last carrier includes any transfers after battle.
    return {item for item, carrier in carriers.items()
            if carrier != 'home' and carrier not in survivors}
