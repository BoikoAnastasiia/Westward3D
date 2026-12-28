"""Stationary 100-HP target. One normal shot OR reload per turn, no perks."""
import json
from pathlib import Path
from math import ceil
from random import Random
from combat_trial import chance
rules=json.loads((Path(__file__).resolve().parents[1]/'data/design/combat.json').read_text())
def turns(key, damage, distance, cover, runs=10000):
    weapon = rules['weapons'][key]
    probability = chance(rules,key,distance,cover=cover)/100
    rng=Random(32)
    total=0
    for _ in range(runs):
        shots=hits=0
        while hits*damage<100:
            shots+=1
            hits+=rng.random()<probability
        total+=shots+(shots-1)//weapon['capacity']
    return round(total/runs,1)
if __name__=='__main__':
    for key,new in rules['turn_trial']['damage'].items():
        old=rules['weapons'][key]['damage']
        print(key,ceil(100/old),ceil(100/new))
        if key!='knife':
            for dist,cover in [(3,'open'),(3,'low'),(5,'open')]:
                print(dist,cover,turns(key,old,dist,cover),turns(key,new,dist,cover))
