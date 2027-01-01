"""People for the hiring window of the game: python3 source/hire.py. It gathers data/design/people.json, names.json and ranch.json, the copy is never edited by hand."""
import json, pathlib
root = pathlib.Path(__file__).resolve().parent.parent
STATS = ['strength', 'endurance', 'initiative', 'shoot', 'melee', 'mobility']
PASTS = {'trapper': ('Trapper', 'Tracker'), 'drover': ('Drover', 'Friend of Beasts'), 'soldier': ('Former Soldier', 'Sharp Eye'), 'brawler': ('Brawler', 'Shove'), 'orderly': ("Doctor's Aide", 'Skilled Bandaging')}
RANKS = ['Rookie', 'Blooded', 'Seasoned', 'Professional', 'Veteran', 'Master', 'Ace']

def hire():
    data = lambda name: json.loads((root / f'data/design/{name}.json').read_text())
    people, names, ranch = data('people'), data('names'), data('ranch'); r, up = ranch['recruitment'], ranch['upkeep']
    return json.dumps({
        'beds': ranch['start']['beds'], 'newcomers': ranch['start']['candidates'], 'every_days': r['interval_days'], 'women_percent': round(names['women_share']['guards'] * 100),
        'base_chapter': r['hire_chapter']['base'], 'chapter_percent': r['hire_chapter']['step_percent'], 'return_percent': up['bar_return_pct'], 'return_from': up['bar_delay_days'][0], 'return_to': up['bar_delay_days'][1], 'return_stays': up['bar_stay_days'],
        'wage_step': up['wage_step_cents'], 'stat_low': people['limits']['novice_stat'][0], 'stat_high': people['limits']['novice_stat'][1], 'stat_shifts': people['limits']['novice_shifts'],
        'ranks': [{'name': n, 'cents': c, 'wage_from': w[0], 'wage_to': w[1]} for n, c, w in zip(RANKS, r['hire_by_rank_cents'], up['wage_cents'])],
        'by_rating': [{'from': b['from'], 'weights': b['weights']} for b in r['by_rating']],
        'pasts': [{'id': i, 'name': PASTS[i][0], 'skill': PASTS[i][1], 'stats': [b['stats'][s] for s in STATS]} for i, b in people['backgrounds'].items()],
        'names': [{'id': o['id'], **o['en']} for o in names['origins']],
    }, ensure_ascii=False, indent=1) + '\n'

if __name__ == '__main__':
    (root / 'unity/Assets/Resources/hire.json').write_text(hire())
