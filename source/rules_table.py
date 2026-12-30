"""Print skills.json and bosses.json into the tables of ARSENAL.md and CHAPTERS.md."""
from price_catalog import ROOT, read

WHO = {'melee': 'Ближний бой', 'shooter': 'Стрелок', 'any': 'Любой'}


def text(level):
    said = level['text'].format(**level)
    return said[0].upper() + said[1:]


def names():
    return read('people')['perks'] | read('chapters')['skill_names']


def opened():
    """When the skill opens: with a chapter or after its boss."""
    plan = read('chapters')
    out = {k: (1, False) for k in plan['start']['skills']}
    for n, c in enumerate(plan['chapters'], 1):
        out |= {k: (n, False) for k in c['prepare'].get('skills', [])}
        out |= {k: (n, True) for k in c['after_win'].get('skills', [])}
    return out


def active():
    combat, when, name, skills = read('combat'), opened(), names(), read('skills')['active']
    first = set(read('chapters')['start']['skills'])
    lines = ['| Приём | Глава | Собранность | Большое | Уровень 1 | Уровень 2 |', '|---|---:|---:|---|---|---|']
    for k in sorted(skills, key=lambda k: when[k]):
        n, after = when[k]
        title = f'**{name[k]}**' if k in first else name[k]
        big = 'Да' if k in combat['big_actions'] else 'Нет'
        lines.append(f"| {title} | {'после ' * after}{n} | {combat['skill_cost'][k]} | {big} | {' | '.join(map(text, skills[k]))} |")
    return lines


def passive():
    return ['| Перк | Кому | Уровень 1 | Уровень 2 |', '|---|---|---|---|'] + [
        f"| {p['name']} | {WHO[p['for']]} | {' | '.join(map(text, p['levels']))} |" for p in read('skills')['passive'].values()]


def bosses():
    plan, name = read('chapters')['chapters'], names()
    lines = ['| Глава | Атака | Защита | Первая фаза | Вторая фаза |', '|---:|---|---|---|---|']
    for b, c in zip(read('bosses')['bosses'], plan):
        said = [text(p) + (' *(предложение)*' if p['status'] == 'draft' else '') for p in b['phases']] + ['—']
        guard = ', '.join(name.get(x, x) for x in c['counter']) or 'Убить помощников'
        lines.append(f"| {b['chapter']} | {c['attack']} | {guard} | {said[0]} | {said[1]} |")
    return lines


BLOCKS = [('ARSENAL', '## Активные приёмы', active), ('ARSENAL', '## Пассивные перки', passive),
          ('CHAPTERS', '## Атаки боссов в цифрах', bosses)]


def put(doc, heading, table):
    """Replace the first table after the heading."""
    lines = doc.split('\n')
    start = next(i for i in range(lines.index(heading), len(lines)) if lines[i].startswith('|'))
    end = next(i for i in range(start, len(lines)) if not lines[i].startswith('|'))
    return '\n'.join(lines[:start] + table + lines[end:])


def render(name):
    doc = (ROOT / 'design' / f'{name}.md').read_text(encoding='utf-8')
    for n, heading, table in BLOCKS:
        if n == name:
            doc = put(doc, heading, table())
    return doc


if __name__ == '__main__':
    for n in dict.fromkeys(b[0] for b in BLOCKS):
        (ROOT / 'design' / f'{n}.md').write_text(render(n), encoding='utf-8')
