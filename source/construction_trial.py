"""Offline check of plot, supply chains, milestone reachability and progress."""
import json
from itertools import combinations
from pathlib import Path


def check_site(ranch, resources):
    plot = ranch['plot']
    areas, projects = plot['areas'], ranch['projects']
    for name,(x,y,w,h) in areas.items():
        if not (w>0 and h>0 and 0<=x<=plot['width']-w and 0<=y<=plot['height']-h):
            raise ValueError('Граница участка '+name)
    for a,b in combinations(areas,2):
        x,y,w,h = areas[a]
        i,j,u,v = areas[b]
        if x<i+u and i<x+w and y<j+v and j<y+h:
            raise ValueError('Пересечение '+a+' '+b)
    unlocked, done = {None}, set()
    purchases = set()
    for stage in [None,*ranch['milestones']]:
        if stage:
            gate = ranch['milestones'][stage]
            capacity = ranch['start']['staff_capacity'] + sum(
                projects[k]['add'].get('staff_capacity',0) for k in done)
            if not set(gate['requires'])<=done or not 1<=gate['min_crew']<=min(4,capacity):
                raise ValueError('Недостижимая веха '+stage)
            horse = gate['horse_id']
            stalls = sum(projects[k]['add'].get('private_stalls',0) for k in done)
            offer = ranch['story_horses'].get(horse,{})
            price = ranch['livestock']['purchase_cents'].get(offer.get('price_tier'),0)
            if horse in purchases or price<=0 or stalls<=len(purchases):
                raise ValueError('Недоступная сюжетная лошадь '+stage)
            purchases.add(horse)
            unlocked.add(stage)
        before = None
        while len(done)!=before:
            before=len(done)
            available={k for k,item in resources['items'].items()
                       if {'buy','gather'}.intersection(item['sources'])}
            if 'I' not in unlocked:
                available.discard('beam')
            for job in resources['jobs'].values():
                if job.get('requires_project') in done and set(job['cost'])<=available:
                    available.update(job.get('output',{}))
            for k,made in json.loads((Path(__file__).resolve().parents[1]/'data/design/recipes.json').read_text(encoding='utf-8'))['recipes'].items():
                if k in resources['items'] and made['place'] in done and set(made['need'])<=available:
                    available.add(k)
            for k,job in projects.items():
                if (job['area'] in areas and job['chapter'] in unlocked and
                        set(job['requires'])<=done and set(job['materials'])<=available):
                    done.add(k)
    if set(projects)!=done:
        raise ValueError('Недоступная стройка '+str(set(projects)-done))


def work(ranch, state, key, hours):
    """State is a design fixture. Caller passes available hours of this day."""
    job = ranch['projects'][key]
    if (key in state['built'] or not set(job['requires'])<=state['built'] or
            (job['chapter'] and job['chapter'] not in state['chapters'])):
        raise ValueError('Стройка закрыта')
    left = state['remaining'].get(key,job['hours'])
    if not 0<hours<=min(left,state['hours']):
        raise ValueError('Недоступные часы')
    if key not in state['remaining']:
        if (state['cash']<job['cost_cents'] or
                any(state['items'].get(k,0)<n for k,n in job['materials'].items())):
            raise ValueError('Не хватает материалов или денег')
        state['cash']-=job['cost_cents']
        for k,n in job['materials'].items():
            state['items'][k]-=n
    state['hours']-=hours
    if hours==left:
        state['built'].add(key)
        state['remaining'].pop(key,None)
    else:
        state['remaining'][key]=left-hours
