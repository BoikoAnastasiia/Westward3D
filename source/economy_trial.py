"""Price list and a trial: how many trips a chapter needs before everything in it is bought."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[1]
def read(n):
    return json.loads((ROOT / 'data/design' / f'{n}.json').read_text(encoding='utf-8'))


def chapter(n, prices=None, ranch=None, chapters=None):
    """Money of one chapter in cents. Fights, deaths and side orders are not counted."""
    prices, ranch, chapters = prices or read('prices'), ranch or read('ranch'), chapters or read('chapters')
    t, u, i = prices['trial'], ranch['upkeep'], n - 1
    men, days = t['guards'][i], t['days'][i]
    wage = u['base_travel_cents'] + u['level_bonus'][t['guard_rank'][i] - 1]
    spent = men * days * (wage + prices['supplies']['food_day'])
    trip = t['family_fee_cents'][i] - spent + t['loot_cents'] + t['ranch_week_cents'][i]
    build = sum(level['cost'].get('money', 0) for b in chapters['buildings'].values()
                for level in b['levels'] if level['chapter'] == n)
    need = build + t['other_cents'][i]
    return dict(trip=trip, build=build, other=t['other_cents'][i], trips=-(-need // trip))


def usd(cents):
    return ('$' + f'{cents / 100:.2f}').replace('.00', '').replace('.', ',')


def render():
    p, ranch, combat = read('prices'), read('ranch'), read('combat')
    guns = read('chapters')
    lines = ['# Цены', '',
             '[Последние решения](DECISIONS.md) · [Ранчо](RANCH.md#что-нужно-для-построек) · [Лошади](LIVESTOCK.md#породы) · [Данные](../data/design/prices.json)', '',
             '**Решено автором.** Цены близки к настоящим ценам эпохи, как в Red Dead Redemption. Самая простая лошадь около $100, чистокровная скаковая около $1000, черепичная крыша $200. '
             'Прежний масштаб, где деньги были в 20 раз мельче, отменён. Остальные числа — предложение.', '',
             '## Что взято из истории', '',
             '| Что | Тогда | У нас |', '|---|---:|---:|',
             f"| День рабочего | около $1 | {usd(ranch['upkeep']['base_travel_cents'])} |",
             '| Рабочая лошадь | $150 | $100–210 |',
             '| Хорошая верховая | $200 | $370 |',
             f"| Револьвер Кольт 1873 года | $17 | {usd(p['weapons']['revolver']['cents'][1])}, лучший {usd(p['weapons']['revolver']['cents'][2])} |",
             f"| Простая дульнозарядная винтовка | $8–16 | {usd(p['weapons']['rifle']['cents'][0])} |",
             f"| Винчестер 1873 года | около $50 | {usd(p['weapons']['rifle']['cents'][2])}, наша лучшая винтовка |",
             f"| Хорошее ружьё, заряжается с казны | $60 | {usd(p['weapons']['shotgun']['cents'][2])} |",
             '| Небольшой каркасный дом | $500 | второй этаж $800 |', '',
             'Источники: [цены на Диком Западе](https://www.hhhistory.com/2018/06/what-things-cost-in-old-west.html), '
             '[Винчестер 1873 года](https://live.rockislandauction.com/riac-blog/the-rifle-that-won-the-west-winchester-model-1873), '
             '[Библиотека Ла-Кросса](https://archives.lacrosselibrary.org/blog/sawmills-nails-and-immigrants/), '
             '[цены и заработки 1870-х](https://libraryguides.missouri.edu/pricesandwages/1870-1879). '
             'Первые два — популярные пересказы, цены приблизительные. Надёжной цены мустанга и першерона не нашли.', '',
             '## Оружие', '',
             '| Оружие | ★ | ★★ | ★★★ |', '|---|---:|---:|---:|']
    lines += [f"| {w['name']} | " + ' | '.join(map(usd, w['cents'])) + ' |' for w in p['weapons'].values()]
    made = {'club': 'дубинка', 'axe': 'топор', 'whip': 'хлыст', 'machete': 'тесак', 'sabre': 'сабля', 'maul': 'кувалда'}
    up = p['weapon_upgrades']
    lines += ['', 'Названия моделей — в [арсенале](ARSENAL.md#модели). Продаём за половину.', '',
              '**Делаем в мастерской**, платим за материалы: ' + ', '.join(f"{made[k]} {usd(v)}" for k, v in p['made_weapons'].items()) + '.', '',
              f"**Улучшение одного оружия:** меткость {usd(up['aim'])}, урон {usd(up['damage'])}, особое {usd(up['special'])}.", '',
              '## Одежда', '', '| Уровень | ' + ' | '.join(map(str, range(1, 8))) + ' |', '|---|' + '---:|' * 7,
              '| Комплект | ' + ' | '.join(map(usd, p['outfit_levels'])) + ' |', '',
              f"Каждое улучшение одежды стоит {p['outfit_upgrade_percent']}% цены комплекта.", '',
              '## Расходники', '', '| Предмет | Цена |', '|---|---:|']
    s = p['supplies']
    lines += [f'| {n} | {usd(s[k])} |' for k, n in (('cartridge', 'Патрон'), ('bandage', 'Бинт'), ('antidote', 'Противоядие'),
              ('medkit', 'Аптечка'), ('powder_bomb', 'Пороховая бомба'), ('dynamite', 'Динамит'), ('food_day', 'Еда на человека в день'))]
    lines += ['| Бальзамы, от слабого до лучшего | ' + ', '.join(map(usd, combat['healing']['balm_cents'])) + ' |',
              f"| Виски | {usd(combat['healing']['whiskey']['cents'])} |", '',
              '## Хватает ли заработка', '',
              'Расчёт семейного рейса. Прибыль — это плата заказчика минус жалованье и еда, плюс добыча '
              f"{usd(p['trial']['loot_cents'])} и доход ранчо за это время. «Остальное» — оружие, одежда и лошади главы.", '',
              '| Глава | Платит семья | Прибыль рейса | Постройки | Остальное | Рейсов |', '|---:|---:|---:|---:|---:|---:|']
    total = 0
    for n in range(1, 11):
        c = chapter(n, p, ranch, guns)
        total += c['trips']
        lines.append(f"| {n} | {usd(p['trial']['family_fee_cents'][n - 1])} | {usd(round(c['trip'], -2))} | "
                     f"{usd(c['build']) if c['build'] else '—'} | {usd(c['other'])} | {c['trips']} |")
    lines += ['', f'Всего {total} рейсов на игру. В десятой главе «остальное» — это скаковая за $1000.', '',
              '**Что здесь предположение.** Плата по главам, добыча, доход ранчо и сумма на оружие с лошадьми назначены на глаз. '
              'Не учтены гибель людей, лечение, покупка материалов, продажа жеребят и другие заказы. [Опыт](JOURNEY.md#опыт) пока рассчитан на 16 рейсов, его придётся растянуть.', '',
              'Файл собирается командой python3 source/economy_trial.py.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    (ROOT / 'design/PRICES.md').write_text(render(), encoding='utf-8')
    print('design/PRICES.md')
