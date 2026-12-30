"""Offline name generator for hired guards and gang leaders."""
import json
from pathlib import Path
from random import Random

DATA = json.loads((Path(__file__).parent.parent / 'data/design/names.json').read_text(encoding='utf-8'))


def draw(rng, make, taken, limit=500):
    """Reroll until the name is free. Each try may use another origin."""
    for _ in range(limit):
        result = make()
        if result['name'] not in taken:
            taken.add(result['name'])
            return result
    raise RuntimeError('Свободные имена закончились')


def pick_origin(data, rng):
    kinds = data['origins']
    return rng.choices(kinds, [o['weight'] for o in kinds])[0]


def person(data, rng, taken, near=()):
    """First name and surname from one origin, never used twice. near holds names of people already around."""
    gender = 'f' if rng.random() < data['women_share']['guards'] else 'm'
    busy = {name.split()[0] for name in near}

    def make():
        origin = pick_origin(data, rng)
        first = rng.choice([n for n in origin[gender] if n not in busy] or origin[gender])
        return {'name': first + ' ' + rng.choice(origin['surnames']),
                'gender': gender, 'origin': origin['id']}
    return draw(rng, make, taken)


def leader(data, rng, taken):
    """A nickname tells the player how this leader fights."""
    trait = rng.choice(list(data['leader_traits']))
    gender = 'f' if rng.random() < data['women_share']['leaders'] else 'm'

    def make():
        origin = pick_origin(data, rng)
        nickname = rng.choice(data['leader_traits'][trait]['nicknames'])[gender]
        return {'name': nickname + ' ' + rng.choice(origin[gender] if rng.random() < .5 else origin['surnames']),
                'gender': gender, 'trait': trait}
    return draw(rng, make, taken)


if __name__ == '__main__':
    rng, taken = Random(), set()
    print('Наёмники:', ', '.join(person(DATA, rng, taken)['name'] for _ in range(12)))
    for _ in range(10):
        boss = leader(DATA, rng, taken)
        print('Главарь:', boss['name'], '—', DATA['leader_traits'][boss['trait']]['text'])
