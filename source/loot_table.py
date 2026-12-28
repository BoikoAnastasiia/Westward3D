"""Generate design/LOOT.md from data/design/loot.json and count the load."""
import json
from pathlib import Path

ROOT = Path(__file__).parent.parent
DATA = json.loads((ROOT / 'data/design/loot.json').read_text(encoding='utf-8'))


def load(data, kills, take_meat=True):
    """Weight of everything taken, small hides add up and round up once."""
    tenths = 0
    for name in kills:
        a = data['animals'][name]
        tenths += a['hide_tenths'] + 10 * a['trophy_weight'] + 10 * (a['meat'] if take_meat else 0)
    return -(-tenths // 10)


def render(data):
    lines = ['# Добыча со зверей', '',
             '[Звери](ENEMIES.md#животные) · [Поклажа](JOURNEY.md#поклажа) · [Данные](../data/design/loot.json)', '',
             '**Решено автором.** Не каждого зверя едят. С кролика мясо есть, с медведя нет, зато у него ценные лёгкие трофеи. '
             'Шкуры считаем уже готовыми и высушенными, поэтому они лёгкие. Распределение по остальным зверям и все числа пробные.', '',
             'Порция мяса весит 1 и кормит одного человека день. Вес шкур складываем и округляем вверх один раз, десять заячьих шкурок весят 1. '
             'Когти, клыки и погремушку покупает бродячий знахарь, рога — мастер.', '',
             '| Зверь | Мясо, порций | Шкура, вес | Шкура, центов | Трофей | Вес | Центов |', '|---|---:|---:|---:|---|---:|---:|']
    for a in data['animals'].values():
        hide = (str(a['hide_tenths'] / 10).replace('.', ',').removesuffix(',0'), a['hide_cents']) if a['hide_cents'] else ('—', '—')
        trophy = (a['trophy'], a['trophy_weight'], a['trophy_cents']) if a['trophy'] else ('—', '—', '—')
        lines.append('| ' + ' | '.join(map(str, (a['name'], a['meat'] or '—', *hide, *trophy))) + ' |')
    lines += ['', 'Файл собирается командой python3 source/loot_table.py.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    (ROOT / 'design/LOOT.md').write_text(render(DATA), encoding='utf-8')
