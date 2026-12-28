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


def chest_value(data, kind):
    """Average value in cents of one chest."""
    chest = data['chest']
    return chest['rolls'][kind] * sum(r['weight'] * r['value_cents'] for r in chest['table']) / 100


def render(data):
    items = json.loads((ROOT / 'data/design/resources.json').read_text(encoding='utf-8'))['items']
    chest, herbs = data['chest'], data['herbs']
    lines = ['# Добыча', '',
             '[Звери](ENEMIES.md#животные) · [Поклажа](JOURNEY.md#поклажа) · [Данные](../data/design/loot.json)', '',
             '## Где что найти', '',
             '| Где | Что |', '|---|---|',
             '| Убитые разбойники | Немного денег, патроны, их оружие |',
             '| Сундук разбойников | Деньги, ткань, бинты, противоядие, редко аптечка |',
             '| Звери | Мясо, шкуры, трофеи |',
             '| [Охота за пределами ранчо](HIRING.md#местная-охота) | Мясо, шкуры, перья, грибы. Ходит ветеран или свободный наёмник |',
             '| Луг у ранчо и открытый привал | Травы |',
             '| Лес у ранчо и лесной привал | Грибы |',
             '| Брошенный лагерь или повозка | Ткань, патроны, доски, гвоздей нет |',
             '| Село и город | Лавка, врач |',
             '| Задания | Особые вещи и ткань от портного |', '',
             '## Со зверей', '',
             '**Решено автором.** Не каждого зверя едят. С кролика мясо есть, с медведя нет, зато у него ценные лёгкие трофеи. '
             'Шкуры считаем уже готовыми и высушенными, поэтому они лёгкие. Распределение по остальным зверям и все числа пробные.', '',
             'Порция мяса весит 1 и кормит одного человека день. Вес шкур складываем и округляем вверх один раз, десять заячьих шкурок весят 1. '
             'Когти, клыки и погремушку покупает бродячий знахарь, рога — мастер.', '',
             '| Зверь | Мясо, порций | Шкура, вес | Шкура, центов | Трофей | Вес | Центов |', '|---|---:|---:|---:|---|---:|---:|']
    for a in data['animals'].values():
        hide = (str(a['hide_tenths'] / 10).replace('.', ',').removesuffix(',0'), a['hide_cents']) if a['hide_cents'] else ('—', '—')
        trophy = (a['trophy'], a['trophy_weight'], a['trophy_cents']) if a['trophy'] else ('—', '—', '—')
        lines.append('| ' + ' | '.join(map(str, (a['name'], a['meat'] or '—', *hide, *trophy))) + ' |')
    c = chest['chance_percent']
    lines += ['', '## Сундук разбойников', '',
              '**Решено автором.** Когда победили всех разбойников, может появиться сундук. Дальше предложение.', '',
              f"Шанс {c['medium']}% на средней местности и {c['danger']}% на опасной. У главаря сундук есть всегда, даже если остальные разбежались. "
              f"В обычном сундуке {chest['rolls']['ordinary']} находки, у главаря {chest['rolls']['leader']}. "
              f"В среднем это {chest_value(data, 'ordinary'):.0f} и {chest_value(data, 'leader'):.0f} цента в ценах лавки.", '',
              '| Находка | Количество | Шанс | Вес |', '|---|---|---:|---:|']
    lines += [f"| {r['name']} | {r['count']} | {r['weight']}% | {r['load']} |" for r in chest['table']]
    use = {'healing_herbs': 'Останавливают кровь в бою, нужны для аптечки и противоядия',
           'herbs': 'Только на продажу или украсить кухню', 'poison_herbs': 'Яд в лаборатории'}
    lines += ['', '## Травы', '',
              '**Решено автором.** Травы собираем для лечения, для чая на продажу и для яда. Числа и способ сбора пробные.', '',
              f"На привале вне села один боец может пойти за травами, а в лесу за [грибами](#грибы), вместо отдыха. Приносит {herbs['bundles']} пучка и {herbs['xp']} опыта. "
              'Он рядом с лагерем и при нападении дерётся с первого раунда. На снегу трав нет. На лугу у ранчо их собирает ветеран. Пучки ничего не весят.', '',
              '| Трава | Шанс | Зачем | Цена пучка, центов |', '|---|---:|---|---:|']
    lines += [f"| {items[k]['name']} | {n}% | {use[k]} | {herbs['sale_cents'].get(k, '—')} |" for k, n in herbs['chance_percent'].items()]
    m = data['mushrooms']
    use = {'mushrooms': 'Еда, корзинка весит 1 и кормит одного человека день', 'puffball': 'Останавливает кровь, заменяет лечебную траву',
           'fly_agaric': 'Яд, заменяет ядовитую траву'}
    lines += ['', '## Грибы', '',
              '**Решено автором.** Грибы бывают съедобные, ядовитые и лечебные. Числа пробные.', '',
              f"В лесу сбор даёт {m['count']} находки вместо трав, остальные правила те же. Боец не ошибается, случайно отравиться нельзя. "
              'Дождевик и мухомор ничего не весят. Споры и мякоть дождевика действительно применяли, чтобы остановить кровь, '
              '[обзор 1983 года](https://ethnobiology.org/sites/default/files/pdfs/JoE/3-1/Burk1983.pdf).', '',
              '| Гриб | Шанс | Зачем |', '|---|---:|---|']
    lines += [f"| {items[k]['name']} | {n}% | {use[k]} |" for k, n in m['chance_percent'].items()]
    lines += ['', '## Что делаем в лаборатории', '', '| Предмет | Нужно | Часы |', '|---|---|---:|']
    for k, r in data['laboratory'].items():
        lines.append(f"| {items[k]['name']} | " + ', '.join(f"{items[i]['name']} × {n}" for i, n in r['cost'].items()) + f" | {r['hours']} |")
    lines += ['', 'Дождевик годится вместо лечебной травы, мухомор вместо ядовитой, их можно смешивать.', '', 'Яд — предложение. Одной порцией смазываем нож или шесть стрел на один бой. Раненый враг отравлен и теряет 5 здоровья в конце каждого своего хода.']
    lines += ['', 'Файл собирается командой python3 source/loot_table.py.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    (ROOT / 'design/LOOT.md').write_text(render(DATA), encoding='utf-8')
