"""Outings near the ranch and the way back from zero. Generates design/OUTINGS.md."""
from random import Random
from statistics import median

from economy_trial import TYPICAL, order_pay
from loot_table import hide_chance, spoiled_hide
from price_catalog import ROOT, read, usd

O, LOOT, RANCH = read('outings'), read('loot'), read('ranch')
CROPS = read('homestead')['garden']['crops']
ITEMS = read('resources')['items']
PRICED = read('goods')['priced']


def next_place(rng, last=None):
    """The player chooses. The trial walks around at random and never goes twice in a row to the same place."""
    return rng.choice([k for k in O['places'] if k != last])


def outing(rng, place, chapter=1, known=(), poor=False):
    """One day: a beast, one find and maybe seeds of a crop we do not grow yet."""
    p, c = O['places'][place], O['crops']
    beasts = O['rescue']['beasts'] if poor else [b for b in p['beasts'] if O['late_beasts'].get(b, 1) <= chapter]
    find = rng.choice(list(p['finds']))
    new, seed = [k for k in CROPS if k not in known], None
    chance = c['seed_percent_old_farm'] if place == 'old_farm' else c['seed_percent']
    if new and (len(known) < c['sure_until_known'] or rng.random() * 100 < chance):
        seed = c['first_find'] if c['first_find'] in new else rng.choice(new)
    return dict(beast=rng.choice(beasts), find=(find, p['finds'][find]), seed=seed)


def back_on_feet(rng):
    """Days from an empty till, pantry and garden to two rookies sent for a week."""
    r, u = RANCH['recovery'], RANCH['upkeep']
    sell = LOOT['trade']['price_percent']['ranch'] / 100
    buy = RANCH['quote_trial']['food_value_cents'] * LOOT['trade']['buy_percent']['ranch'] / 100
    rations, need = 2 * 7 * u['food_per_person_day'], 2 * u['hire_cents']
    food = cash = 0
    place = None
    for day in range(1, 60):
        place = next_place(rng, place)
        got = outing(rng, place, known=O['crops']['known_at_start'], poor=True)
        beast, (find, n) = LOOT['animals'][got['beast']], got['find']
        food += beast['meat'] * r['food_per_meat'] - r['owner_food_per_active_day']
        h = LOOT['hunting']
        whole = rng.random() * 100 < hide_chance(h['owner_skill'], h['owner_weapon'])
        cash += (beast['hide_cents'] if whole else spoiled_hide(LOOT, got['beast'])['cents']) * sell
        cash += beast['trophy_cents'] * sell * (rng.random() * 100 < h['trophy_percent'][h['owner_skill']])
        if find in ('berries', 'mushrooms', 'yarrow'):
            cash += (LOOT['herbs']['sale_cents'].get(find) or PRICED[find]) * n * sell
        extra, short = max(0, food - rations), max(0, rations - food)
        if cash + extra * r['meat_price_cents'] - short * buy >= need:
            return day
    raise ValueError('Не выбраться')


def all_crops(rng):
    known, days, place = list(O['crops']['known_at_start']), 0, None
    while len(known) < len(CROPS):
        days += 1
        place = next_place(rng, place)
        got = outing(rng, place, known=known)
        known += [got['seed']] if got['seed'] else []
    return days


def summary(trials=2000):
    back = [back_on_feet(Random(i)) for i in range(trials)]
    crops = [all_crops(Random(i)) for i in range(trials)]
    return dict(back=round(median(back)), crops=round(median(crops)))


def render():
    s, c, fee = summary(), O['crops'], [order_pay(TYPICAL, n, m) for n, m in ((1, 2), (10, 4))]
    names = lambda ids: ', '.join(ITEMS[k]['name'].lower() for k in ids)
    beasts = lambda ids: ', '.join(LOOT['animals'][k]['name'].split(',')[0].lower() for k in ids)
    lines = ['# Деньги и вылазки рядом с ранчо', '',
             '[Ранчо](RANCH.md) · [Огород](HOMESTEAD.md) · [Добыча](LOOT.md) · [Цены](CATALOG.md) · [Данные](../data/design/outings.json)', '',
             '## Откуда деньги', '',
             '**Решено автором.** Деньги не сыплются ниоткуда, игрок всегда видит, за что их получил. Разориться насовсем нельзя: хозяин в любой момент может заработать сам.', '',
             '| Откуда | За что |', '|---|---|',
             '| Походы | Клиент платит, когда мы его довезли |',
             '| Босс | Забираем деньги, которые у него с собой |',
             '| Сундуки и находки в пути | Деньги, часы, украшения, оружие |',
             '| Охота | Мясо, шкуры, рога, когти |',
             '| Огород и сад | Овощи и фрукты |',
             '| Курятник | Яйца и куры |',
             '| Конюшня | Жеребята, пойманные и обученные лошади |', '',
             'Каждая продажа и оплата появляется строкой: «Семья Миллер, $48», «Шкура оленя, $2,58».', '',
             f"**Сколько у босса, предложение.** Столько же, сколько в этой главе платит одна семья: от {usd(fee[0])} в начале до {usd(fee[-1])} в конце.", '',
             '**Чем дальше, тем легче отыграться, решено автором.** Сами цены не растут. Но есть что продать дороже: лошади, жеребята, полный курятник, сад. '
             f"И за всё дают больше: с репутацией и новым кабинетом вместо {LOOT['trade']['price_percent']['ranch']}% получаем до {LOOT['trade']['sell_max']}% цены.", '',
             '## Вылазка рядом с ранчо', '',
             '**Решено автором.** В игре две большие части, и обе должны быть интересными: сопровождение и ранчо с небольшим фармом. Вылазка — главное занятие на ранчо.', '',
             f"- Куда идти, выбираем сами. Рядом с ранчо {len(O['places'])} мест.",
             '- Заранее видим, за каким зверем идём.',
             '- Карта места каждый раз новая, а по дороге что-нибудь находим, например семена дикой морковки.',
             '- **Заяц есть с самого начала.** Он мирный, и на нём можно понемногу заработать: порция мяса, шкурка за $0,49 или одна кожа. Попасть в него трудно, поэтому это долго.', '',
             'Прежнее решение, где место выпадало само, автор пересмотрела.', '',
             '### Охота по следам', '',
             '**Решено автором.** В походе дерёмся, а дома выслеживаем.', '',
             '1. Утром на карте вокруг ранчо видны следы: у ручья олень, на холмах пума, на лугу зайцы.',
             '2. За день успеваем пойти только по одному следу. Остальные звери к вечеру уходят, завтра следы будут другие.',
             '3. На месте подкрадываемся по ходам, против ветра и за кустами. Спугнули — зверь убежал.',
             '4. На опасного зверя берём [помощника](#хозяин-и-помощник).', '',
             'Сколько следов видно за утро и как далеко зверь слышит и чует, подберём, когда будем делать охоту в игре.', '',
             '| Место | Кого можно встретить | Что можно найти |', '|---|---|---|']
    lines += [f"| {p['name']} | {beasts(p['beasts'])} | {names(p['finds'])} |" for p in O['places'].values()]
    lines += ['', 'За вылазку встречаем одного зверя или стаю и находим что-то одно из списка. Медведь, пума и вапити приходят только с третьей главы, гремучая змея после ядовитого босса. От опасного зверя можно уйти. '
              'Хозяин не погибает: если его свалили, он пропускает два дня.', '',
              '## Хозяин и помощник', '',
              '**Решено автором.** Хозяин уже старый и всегда живёт на ранчо, в походы не ходит. Ранга у него нет, он не прокачивается и одежду не меняет. На сильного зверя он берёт помощника или посылает его одного.', '',
              'Предложение, числа пробные:', '',
              '- Хозяин всегда как боец второго ранга с винтовкой, выживание 5. Мелкого зверя, оленя, волка и свинью берёт сам.',
              '- Помощник — любой свободный здоровый наёмник. На этот день он занят. Дерётся по обычным правилам, может получить травму.',
              '- За вылазку на опасного зверя помощнику платим [ставку за день](HIRING.md#ставка-за-день), как за любой бой.',
              '- Послать помощника одного — это [местная охота](HIRING.md#местная-охота). Если зверь опасный, бой играем сами.', '',
              'Сколько побед из 100, по 200 боёв:', '',
              '| Зверь | Хозяин один | С бойцом второго ранга | С профессионалом |', '|---|---:|---:|---:|',
              '| Волк, рысь | 100 | 100 | 100 |', '| Олень, свинья | 96 | 100 | 100 |', '| Вапити | 41 | 100 | 100 |',
              '| Медведь | 4 | 84 | 99 |', '| Пума | 1 | 78 | 100 |', '',
              '- Помощник получает за опасного зверя [обычный опыт](JOURNEY.md#опыт), он маленький. Прокачаться дома на зверях не выйдет.', '',
              '## Игра помогает, когда туго', '',
              '**Решено автором:** если на огороде мало что можно посадить, находим семена. **Предложение:** как именно это работает.', '',
              f"- **Мало овощей.** Сначала открыты только {' и '.join(ITEMS[k]['name'].lower() for k in c['known_at_start'])}. Пока видов меньше пяти, семена находим в каждой вылазке, первой будет дикая морковь. Дальше иногда, чаще на заброшенной ферме.",
              '- **Нашли — открыли навсегда.** Семена не копим и не покупаем. Нашли морковь — сажаем её сколько угодно и бесплатно.',
              '- **Нет денег на двух новичков.** Навстречу обязательно выйдет олень или свинья: это мясо и шкура на продажу.', '',
              'Игроку об этой помощи не говорим.', '',
              '**Правда ли это.** Дикая морковь в Америке росла, её завезли из Европы. Корень у неё тонкий и жёсткий, поэтому огородная морковь из неё — игровая условность. А на брошенной ферме семена огородных овощей найти вполне можно.', '',
              '## Проверка: начинаем с нуля', '',
              f"Касса, кладовая и огород пустые, постройки не помогают. Нужны двое новичков на неделю: $6 за наём и 14 порций еды, жалованье потом заплатит клиент. Это примерно {s['back']} дней вылазок. "
              'Считаем, что каждая охота удачная. С огородом быстрее, см. [расчёт](PRICES.md#если-погиб-весь-отряд).', '',
              f"Все {len(CROPS)} обычных овощей открываются примерно за {s['crops']} вылазок.", '',
              'Файл собирается командой python3 source/outing_trial.py.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    (ROOT / 'design/OUTINGS.md').write_text(render(), encoding='utf-8')
    print('design/OUTINGS.md', summary())
