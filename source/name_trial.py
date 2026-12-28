"""Offline name generator for hired guards and gang leaders."""
import json
from pathlib import Path
from random import Random

DATA = json.loads((Path(__file__).parent.parent / 'data/design/names.json').read_text(encoding='utf-8'))


def draw(rng, make, taken, limit=500):
    for _ in range(limit):
        name = make()
        if name not in taken:
            taken.add(name)
            return name
    raise RuntimeError('Свободные имена закончились')


def person(data, rng, taken):
    """First name and surname from one origin, never used twice."""
    kinds = data['origins']
    origin = rng.choices(kinds, [o['weight'] for o in kinds])[0]
    gender = 'f' if rng.random() < data['women_share']['guards'] else 'm'
    name = draw(rng, lambda: rng.choice(origin[gender]) + ' ' + rng.choice(origin['surnames']),
                taken | set(data['avoid']))
    taken.add(name)
    return {'name': name, 'gender': gender, 'origin': origin['id']}


def leader(data, rng, taken):
    """A nickname tells the player how this leader fights."""
    trait = rng.choice(list(data['leader_traits']))
    kinds = data['origins']
    origin = rng.choices(kinds, [o['weight'] for o in kinds])[0]
    gender = 'f' if rng.random() < data['women_share']['leaders'] else 'm'
    pick = lambda: (rng.choice(data['leader_traits'][trait]['nicknames'])[gender] + ' '
                    + rng.choice(origin[gender] if rng.random() < .5 else origin['surnames']))
    name = draw(rng, pick, taken | set(data['avoid']))
    taken.add(name)
    return {'name': name, 'gender': gender, 'trait': trait}


if __name__ == '__main__':
    rng, taken = Random(), set()
    print('Наёмники:', ', '.join(person(DATA, rng, taken)['name'] for _ in range(12)))
    for _ in range(10):
        boss = leader(DATA, rng, taken)
        print('Главарь:', boss['name'], '—', DATA['leader_traits'][boss['trait']]['text'])
