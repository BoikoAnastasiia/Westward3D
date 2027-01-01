"""Numbers of the weapons for the game: python3 source/arms.py. They come from data/design/combat.json, the copy is never edited by hand."""
import json, pathlib
root = pathlib.Path(__file__).resolve().parent.parent
LEVELS = ['crude', 'standard', 'fine', 'master']

def arms():
    c = json.loads((root / 'data/design/combat.json').read_text()); out = []
    for kind in ('revolver', 'rifle', 'shotgun', 'bow', 'knife'):
        w = c['weapons'][kind]
        for n, level in enumerate(LEVELS):
            damage, base = c['model_damage'][kind][level], w.get('base', []); part = w.get('damage_percent', [100] * len(base))
            out.append({'id': kind if n == 0 else f'{kind}_{level}', 'kind': kind, 'name': c['models_en'][kind][n], 'level': n, 'damage': damage,
                        'aim': [min(99, a + c['aim']['quality'][level]) for a in base], 'hurt': [round(damage * p / 100) for p in part],
                        'shots': 0 if w.get('reload') is False else w.get('capacity', 0), 'strength': w.get('strength_required', 0)})
    return json.dumps({'arms': out}, ensure_ascii=False, indent=1) + '\n'

if __name__ == '__main__':
    (root / 'unity/Assets/Resources/arms.json').write_text(arms())
