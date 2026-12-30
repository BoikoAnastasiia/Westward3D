"""Price list and a trial: how many trips a chapter needs before everything in it is bought."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[1]
def read(n):
    return json.loads((ROOT / 'data/design' / f'{n}.json').read_text(encoding='utf-8'))


def daily(n, prices, ranch):
    """Wage and food of one fighter for a day, of the rank that fits the chapter."""
    rank = prices['trial']['guard_rank'][n - 1]
    return ranch['upkeep']['base_travel_cents'] + ranch['upkeep']['level_bonus'][rank - 1] + prices['supplies']['food_day']


def order_pay(kind, n, men, days=None, prices=None, ranch=None):
    """What the letter promises. men is the advised number, our real party does not change the pay."""
    prices, ranch = prices or read('prices'), ranch or read('ranch')
    o = prices['orders']
    k = o['kinds'][kind]
    fights = k['fights'] + o['leader_counts_as'] * k.get('leader', False)
    full = men * (k['days'] * daily(n, prices, ranch) + fights * o['danger_cents'][n - 1])
    early = k['days'] - (days or k['days'])
    percent = (min(100 + early * o['early_day_percent'], 100 + o['early_max_percent']) if early > 0
               else max(100 + early * o['late_day_percent'], o['late_floor_percent']))
    return round(full * percent / 10000) * 100


def order_profit(kind, n, men, party, days=None):
    """Pay minus wages and food of the people who really went. Loot is not counted."""
    prices, ranch = read('prices'), read('ranch')
    days = days or prices['orders']['kinds'][kind]['days']
    return order_pay(kind, n, men, days) - party * days * daily(n, prices, ranch)


def chapter(n, prices=None, ranch=None, chapters=None):
    """Money of one chapter in cents. Fights, deaths and side orders are not counted."""
    prices, ranch, chapters = prices or read('prices'), ranch or read('ranch'), chapters or read('chapters')
    t, i = prices['trial'], n - 1
    men, days = t['guards'][i], prices['orders']['kinds'][t['order']]['days']
    fee = order_pay(t['order'], n, men, prices=prices, ranch=ranch)
    trip = fee - men * days * daily(n, prices, ranch) + t['loot_cents'] + t['ranch_week_cents'][i]
    build = sum(level['cost'].get('money', 0) for b in chapters['buildings'].values()
                for level in b['levels'] if level['chapter'] == n)
    need = build + t['other_cents'][i]
    return dict(fee=fee, trip=trip, build=build, other=t['other_cents'][i], trips=-(-need // trip))


def comeback(plots, ranch=None, homestead=None, food_yield=None):
    """Days of hunting after the whole party died: empty till and pantry, ripe garden, two rookies for a week."""
    ranch, homestead = ranch or read('ranch'), homestead or read('homestead')
    food_yield = food_yield or read('resources')['food_yield']
    r, u, crops = ranch['recovery'], ranch['upkeep'], homestead['garden']['crops']
    rations = 2 * 7 * u['food_per_person_day']
    money = 2 * u['hire_cents'] + 2 * 7 * u['base_travel_cents']
    trade = read('loot')['trade']
    price = ranch['quote_trial']['food_value_cents'] * trade['buy_percent']['ranch'] / 100
    for day in range(30):
        for potatoes in range(plots + 1):
            food = potatoes * food_yield['potato'] - day * r['owner_food_per_active_day']
            meat = day * r['hunt_meat']
            cash = (plots - potatoes) * crops['melon']['sale_cents'] * trade['price_percent']['ranch'] / 100 + day * r['hunt_hides'] * r['hide_price_cents']
            eaten = min(meat, max(0, rations - food))
            short = max(0, rations - food - eaten)
            if cash + (meat - eaten) * r['meat_price_cents'] - short * price >= money:
                return day
    raise ValueError('Не выбраться')


def usd(cents):
    return ('$' + f'{cents / 100:.2f}').replace('.00', '').replace('.', ',')


def order_lines():
    p, ranch = read('prices'), read('ranch')
    o = p['orders']
    day = lambda n: usd(daily(n, p, ranch))
    show = 3
    lines = ['## Сколько платят за заказ', '',
             '**Решено автором.** Оплата зависит от заказа. Довели быстрее — платят больше, медленнее — меньше. В письме сказано, сколько людей советуют взять. '
             'Пришли вдвоём вместо троих — сложнее, но плата та же, и делим её мы сами: каждому наёмнику идут деньги, еда и вода за каждый день. Формула и числа — предложение.', '',
             '**Плата = люди × (дни × расходы на человека + бои × плата за опасность) × скорость**', '',
             '- **Люди** — сколько советует письмо, а не сколько мы взяли.',
             f'- **Дни** — обычный срок из письма. Расходы на человека за день: от {day(1)} в первой главе до {day(10)} в последней.',
             f"- **Бои** — сколько ждём по дороге. Главарь и босс считаются за {o['leader_counts_as']}.",
             f"- **Плата за опасность** растёт по главам: {', '.join(usd(c) for c in o['danger_cents'])}.",
             f"- **Скорость.** За каждый день раньше срока +{o['early_day_percent']}%, но не больше +{o['early_max_percent']}%. За каждый день позже −{o['late_day_percent']}%, но половину платят всегда.", '',
             '| Заказ | Дней | Боёв | Советуют людей | Глава 1 | Глава 3 | Глава 6 | Глава 10 |', '|---|---:|---|---:|---:|---:|---:|---:|']
    for key, k in o['kinds'].items():
        men = k['men'][1] if key != 'ordinary' else 3
        cells = [usd(order_pay(key, n, 2 if n == 1 else men)) if n > 1 or key in ('easy', 'ordinary', 'boss') else '—' for n in (1, 3, 6, 10)]
        lines.append(f"| {k['name']} | {k['days']} | {k['fights']}{' и главарь' if key == 'sheriff' else ' и босс' if key == 'boss' else ''} | {men} | {' | '.join(cells)} |")
    lines += ['', 'В первой главе всего три места в доме, поэтому любой заказ рассчитан на двоих.', '',
              f'**Пример.** Глава {show}, обычный заказ: советуют троих, срок 4 дня. Сколько останется нам после жалованья и еды, без добычи:', '',
              '| Взяли | За 2 дня | За 3 дня | За 4 дня, в срок | За 6 дней |', '|---|---:|---:|---:|---:|',
              '| Заказчик платит | ' + ' | '.join(usd(order_pay('ordinary', show, 3, d)) for d in (2, 3, 4, 6)) + ' |']
    for party, word in ((2, 'Двоих, труднее'), (3, 'Троих, как советуют'), (4, 'Четверых, легче')):
        lines.append(f"| {word} | " + ' | '.join(usd(order_profit('ordinary', show, 3, party, d)) for d in (2, 3, 4, 6)) + ' |')
    return lines + ['', 'Двое получают больше, но против 2–3 врагов побеждают [гораздо реже](ENEMIES.md#главы-и-письма). Обход по сёлам почти без боёв, зато и заработок меньше.']


def render():
    p, ranch = read('prices'), read('ranch')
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
             f"| Револьвер Кольт 1873 года | $17 | {usd(p['weapons']['revolver']['cents'][2])}, лучший {usd(p['weapons']['revolver']['cents'][3])} |",
             f"| Простая дульнозарядная винтовка | $8–16 | {usd(p['weapons']['rifle']['cents'][1])} |",
             f"| Винчестер 1873 года | около $50 | {usd(p['weapons']['rifle']['cents'][3])}, наша лучшая винтовка |",
             f"| Хорошее ружьё, заряжается с казны | $60 | {usd(p['weapons']['shotgun']['cents'][3])} |",
             '| Небольшой каркасный дом | $500 | второй этаж $800 |', '',
             'Источники: [цены на Диком Западе](https://www.hhhistory.com/2018/06/what-things-cost-in-old-west.html), '
             '[Винчестер 1873 года](https://live.rockislandauction.com/riac-blog/the-rifle-that-won-the-west-winchester-model-1873), '
             '[Библиотека Ла-Кросса](https://archives.lacrosselibrary.org/blog/sawmills-nails-and-immigrants/), '
             '[цены и заработки 1870-х](https://libraryguides.missouri.edu/pricesandwages/1870-1879). '
             'Первые два — популярные пересказы, цены приблизительные. Надёжной цены мустанга и першерона не нашли.', '',
             'Цены всех вещей — в [каталоге](CATALOG.md): у каждой одна базовая цена.', '',
              *order_lines(), '',
              '## Хватает ли заработка', '',
              'Расчёт обычного семейного заказа на 4 дня с [оплатой по формуле](#сколько-платят-за-заказ). Прибыль — это плата заказчика минус жалованье и еда, плюс добыча '
              f"{usd(p['trial']['loot_cents'])} и доход ранчо за это время. «Остальное» — оружие, одежда и лошади главы.", '',
              '| Глава | Платит семья | Прибыль рейса | Постройки | Остальное | Рейсов |', '|---:|---:|---:|---:|---:|---:|']
    total = 0
    for n in range(1, 11):
        c = chapter(n, p, ranch, guns)
        total += c['trips']
        lines.append(f"| {n} | {usd(c['fee'])} | {usd(round(c['trip'], -2))} | "
                     f"{usd(c['build']) if c['build'] else '—'} | {usd(c['other'])} | {c['trips']} |")
    lines += ['', f'Всего {total} рейсов на игру. В десятой главе «остальное» — это скаковая за $1000.', '',
              '**Что здесь предположение.** Плата за опасность по главам, добыча, доход ранчо и сумма на оружие с лошадьми назначены на глаз. '
              'Не учтены гибель людей, лечение, покупка материалов, продажа жеребят и другие заказы. [Опыт](JOURNEY.md#опыт) пока рассчитан на 16 рейсов: выживший боец станет асом уже в четвёртой главе.', '',
              '## Если погиб весь отряд', '',
              '**Решено автором.** Хозяин всегда может сам собрать на новый поход: охотой, огородом и продажей. Числа — предложение. '
              'Нужны двое новичков на неделю: $6 за наём, $14 жалованья и 14 порций еды. Провизию можно вырастить, добыть или купить по $0,55 за порцию.', '',
              'Худший случай: касса и кладовая пустые. Каждый удачный день охоты приносит оленя — 4 порции мяса, шкуру и рога на $4.', '',
              '| Готовых грядок | Дней охоты до нового похода |', '|---:|---:|']
    lines += [f"| {n or 'Нет'} | {comeback(n) or 'Сразу'} |" for n in (0, 4, 9, 16)]
    lines += ['', 'Считаем, что дыню уже нашли, а урожай созрел: картофель идёт в провизию, дыню продаём. Одна проданная лошадь, даже мустанг за $90, оплачивает поход сразу. '
              'Продажа и покупка посчитаны с коэффициентами ранчо. Неудачные дни охоты не учтены.', '',
              'Файл собирается командой python3 source/economy_trial.py.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    (ROOT / 'design/PRICES.md').write_text(render(), encoding='utf-8')
    print('design/PRICES.md')
