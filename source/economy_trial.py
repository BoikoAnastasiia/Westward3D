"""Price list and a trial: how many trips a chapter needs before everything in it is bought."""
from pathlib import Path
import json

from ranch_trial import hire_price

ROOT = Path(__file__).resolve().parents[1]
def read(n):
    return json.loads((ROOT / 'data/design' / f'{n}.json').read_text(encoding='utf-8'))


def daily(n, prices, ranch, risk='normal'):
    """Average wage and food of one fighter for a day, of the rank that fits the chapter."""
    low, high = ranch['upkeep']['wage_cents'][prices['trial']['guard_rank'][n - 1] - 1]
    return (low + high) // 2 + ranch['upkeep']['risk_bonus'][risk] + prices['supplies']['food_day']


def order_pay(kind, n, men, days=None, prices=None, ranch=None):
    """What the letter promises. men is the advised number, our real party does not change the pay."""
    prices, ranch = prices or read('prices'), ranch or read('ranch')
    o = prices['orders']
    k = o['kinds'][kind]
    fights = k['fights'] + o['leader_counts_as'] * k.get('leader', False)
    full = men * (k['days'] * daily(n, prices, ranch, k['risk']) + fights * o['danger_cents'][n - 1])
    early = k['days'] - (days or k['days'])
    percent = 100 + max(-o['most_percent'], min(o['most_percent'], early * o['day_percent']))
    return round(full * percent / 10000) * 100


def order_wages(kind, n, party, days, dear=False):
    """Settled once, right after the client pays. dear: the priciest people of the rank with two paid skills."""
    prices, u = read('prices'), read('ranch')['upkeep']
    risk = prices['orders']['kinds'][kind]['risk']
    wage = daily(n, prices, {'upkeep': u}, risk) - prices['supplies']['food_day']
    if dear:
        wage = u['wage_cents'][prices['trial']['guard_rank'][n - 1] - 1][1] + u['risk_bonus'][risk] + u['max_paid_skills'] * u['bonus_per_skill']
    return party * days * wage


def order_left(kind, n, men, party, days=None, dear=False):
    """What stays with the owner. Food comes from the pantry, loot is not counted."""
    days = days or read('prices')['orders']['kinds'][kind]['days']
    return order_pay(kind, n, men, days) - order_wages(kind, n, party, days, dear)


def chapter(n, prices=None, ranch=None, chapters=None):
    """Money of one chapter in cents: ordinary trips and one letter with the boss at the end."""
    prices, ranch, chapters = prices or read('prices'), ranch or read('ranch'), chapters or read('chapters')
    t, i, kinds = prices['trial'], n - 1, prices['orders']['kinds']
    men = t['guards'][i]
    fee, wages, trip = {}, {}, {}
    for kind in (t['order'], 'boss'):
        days = kinds[kind]['days']
        fee[kind] = order_pay(kind, n, men, prices=prices, ranch=ranch)
        cost = men * days * daily(n, prices, ranch, kinds[kind]['risk'])
        wages[kind] = cost - men * days * prices['supplies']['food_day']
        trip[kind] = fee[kind] - cost + t['loot_cents'] + t['ranch_week_cents'][i]
    build = sum(level['cost'].get('money', 0) for b in chapters['buildings'].values()
                for level in b['levels'] if level['chapter'] == n)
    # Two rookies at the start, later one man a chapter falls and we hire another, one rank below the rest.
    hire = 2 * hire_price(ranch, 0, 1) if n == 1 else hire_price(ranch, max(0, t['guard_rank'][i] - 2), n)
    need = build + t['other_cents'][i] + hire
    trips = max(2, 1 - (-max(0, need - trip['boss']) // trip[t['order']]))
    return dict(fee=fee[t['order']], wages=wages[t['order']], trip=trip[t['order']], boss=fee['boss'],
                build=build, other=t['other_cents'][i], hire=hire, trips=trips)


def comeback(plots, ranch=None, homestead=None, food_yield=None):
    """Days of hunting after the whole party died: empty till and pantry, ripe garden, two rookies for a week."""
    ranch, homestead = ranch or read('ranch'), homestead or read('homestead')
    food_yield = food_yield or read('resources')['food_yield']
    r, u, crops = ranch['recovery'], ranch['upkeep'], homestead['garden']['crops']
    rations = 2 * 7 * u['food_per_person_day']
    money = 2 * u['hire_cents']  # wages are paid from the client's money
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
    o, show = p['orders'], 3
    days = (2, 3, 4, 6)
    row = lambda name, cells: f"| {name} | {' | '.join(map(usd, cells))} |"
    lines = ['## Сколько платят за заказ', '',
             '**Решено автором.**', '',
             '- Клиент платит одну сумму за весь поход. Сколько бойцов мы взяли, ему неважно.',
             '- Довели быстрее — платит больше, медленнее — меньше.',
             '- Все расчёты в конце. Довели клиентов — нам приходит плата, и из неё сразу сами выплачиваются деньги бойцам: [ставка](HIRING.md#ставка-за-день) за каждый день пути.',
             '- Пока боец на ранчо, ему не платим. Погибшему тоже: если остальные дошли, его доля остаётся нам.',
             '- Платы всегда хватает рассчитаться с бойцами, даже если взяли четверых и шли долго. Просто нам останется меньше.',
             '- Деньги, найденные по дороге, общие. На ранчо они попадают, когда поход закончен.',
             '- Все погибли — ни платы, ни жалованья, найденное тоже пропало.', '',
             f'**Пример.** Третья глава, семья хочет доехать за 4 дня. Троица обстрелянных бойцов, каждому в среднем $1,15 в день. В таблице — сколько останется нам, когда бойцам уже заплатили:', '',
             '| | За 2 дня | За 3 дня | За 4 дня, в срок | За 6 дней |', '|---|---:|---:|---:|---:|',
             row('**Семья платит**', [order_pay('ordinary', show, 3, d) for d in days])]
    lines += [row(f'Нам, если пошли {word}', [order_left('ordinary', show, 3, party, d) for d in days])
              for party, word in ((2, 'двое'), (3, 'трое'), (4, 'четверо'))]
    lines += ['', 'Еду берём из кладовой заранее, по порции на бойца в день. Меньше бойцов — больше денег нам, но [драться труднее](ENEMIES.md#главы-и-письма).', '',
              '### Сколько платят в разных главах', '',
              'Предложение. Это сумма за заказ, выполненный в срок.', '',
              '| Заказ | Срок, дней | Самое долгое | Боёв | Глава 1 | Глава 3 | Глава 6 | Глава 10 |', '|---|---:|---:|---|---:|---:|---:|---:|']
    for key, k in o['kinds'].items():
        men = k['men'][1] if key != 'ordinary' else 3
        cells = [usd(order_pay(key, n, 2 if n == 1 else men)) if n > 1 or key in ('easy', 'ordinary', 'boss') else '—' for n in (1, 3, 6, 10)]
        lines.append(f"| {k['name']} | {k['days']} | {k['longest']} | {k['fights']}{' и главарь' if key == 'sheriff' else ' и босс' if key == 'boss' else ''} | {' | '.join(cells)} |")
    lines += ['', f"За каждый день быстрее срока +{o['day_percent']}%, за каждый день дольше −{o['day_percent']}%, но не больше {o['most_percent']}% в обе стороны.", '',
              'Проверено: до «самого долгого» срока платы хватает на четверых самых дорогих бойцов обычного для этой главы ранга, в первой главе на троих, больше в доме мест нет. '
              'Если бродить ещё дольше или взять бойцов рангом выше, недостающее платим из своей кассы. Об этом предупреждаем до выхода.', '',
              '**Для расчёта, игроку не показываем.** Сумму игра назначает, когда приходит письмо: чем длиннее и опаснее дорога, тем больше. '
              f"Опасная дорога — это та, куда письмо советует взять больше бойцов. Считаем так: (дни срока × средняя ставка и еда бойца + бои × цена боя) × сколько бойцов советует письмо. Главарь и босс идут за {o['leader_counts_as']} боя. "
              f"Цена боя по главам: {', '.join(usd(c) for c in o['danger_cents'])}."]
    return lines


def render():
    p, ranch = read('prices'), read('ranch')
    guns = read('chapters')
    lines = ['# Цены', '',
             '[Последние решения](DECISIONS.md) · [Ранчо](RANCH.md#что-нужно-для-построек) · [Лошади](LIVESTOCK.md#породы) · [Данные](../data/design/prices.json)', '',
             '**Решено автором.** Цены близки к настоящим ценам эпохи, как в Red Dead Redemption. Самая простая лошадь около $100, чистокровная скаковая около $1000, черепичная крыша $200. '
             'Прежний масштаб, где деньги были в 20 раз мельче, отменён. Остальные числа — предложение.', '',
             '## Что взято из истории', '',
             '| Что | Тогда | У нас |', '|---|---:|---:|',
             f"| День рабочего | около $1 | новичок {'–'.join(usd(c) for c in ranch['upkeep']['wage_cents'][0])} |",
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
              'Считаем, что в главе ходим в обычные заказы на 4 дня, а последним идёт письмо с боссом. Идут двое в первой главе, трое во второй, дальше четверо. «Остаётся» — плата минус деньги бойцам и еда, плюс добыча '
              f"{usd(p['trial']['loot_cents'])} и доход ранчо за это время. «Вещи» — оружие, одежда и лошади главы. «Наём» — двое новичков в начале, потом один новый боец за главу вместо погибшего.", '',
              '| Глава | Платит семья | Бойцам | Остаётся | Письмо с боссом | Постройки | Вещи | Наём | Рейсов |', '|---:|---:|---:|---:|---:|---:|---:|---:|---:|']
    total = 0
    for n in range(1, 11):
        c = chapter(n, p, ranch, guns)
        total += c['trips']
        lines.append(f"| {n} | {usd(c['fee'])} | {usd(round(c['wages'], -2))} | {usd(round(c['trip'], -2))} | {usd(c['boss'])} | "
                     f"{usd(c['build']) if c['build'] else '—'} | {usd(c['other'])} | {usd(c['hire'])} | {c['trips']} |")
    lines += ['', f'Всего {total} рейсов на игру. В десятой главе «вещи» — это скаковая за $1000.', '',
              '**Что здесь предположение.** Плата за опасность по главам, добыча, доход ранчо и сумма на оружие с лошадьми назначены на глаз. '
              'Одна гибель за главу — тоже догадка. Не учтены лечение, покупка материалов, продажа жеребят и другие заказы. [Опыт](JOURNEY.md#опыт) пока рассчитан на 16 рейсов: выживший боец станет асом уже в четвёртой главе.', '',
              '## Если погиб весь отряд', '',
              '**Решено автором.** Хозяин всегда может сам собрать на новый поход: охотой, огородом и продажей. Числа — предложение. '
              'Нужны двое новичков на неделю: $6 за наём и 14 порций еды. Жалованье платим в конце, из денег клиента. Провизию можно вырастить, добыть или купить по $0,55 за порцию.', '',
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
