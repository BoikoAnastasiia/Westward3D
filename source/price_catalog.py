"""One base price for every thing in the game. Trader factors are kept apart."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[1]
# These resource entries are priced below as animals, crops, weapons or horses.
ELSEWHERE = {'nugget', 'money', 'hide', 'feathers', 'antler', 'meat', 'eggs', 'horse', 'bow', 'ram_horn'}


def read(n):
    return json.loads((ROOT / 'data/design' / f'{n}.json').read_text(encoding='utf-8'))


def base_prices():
    """Базовая цена каждой вещи городских лавок в центах, оружие и шкура самые простые."""
    goods, loot, prices = read('goods'), read('loot'), read('prices')
    own = dict(goods['priced'])
    own.update({k: v['price_cents'] for k, v in loot['materials'].items()})
    own.update(loot['herbs']['sale_cents'])
    own.update({k: v['sale_cents'] for k, v in read('homestead')['garden']['crops'].items()})
    own.update({k: v['cents'][0] for k, v in prices['weapons'].items()})
    own.update(whiskey=read('combat')['healing']['whiskey']['cents'], hide=loot['animals']['deer']['hide_cents'],
               powder_bomb=next(x['cents'] for x in goods['groups']['gear']['items'] if x['name'] == 'Пороховая бомба'))
    return own


def usd(cents):
    return ('$' + f'{cents / 100:.2f}').replace('.00', '').replace('.', ',')


def sections():
    """Pairs of a heading and its (name, cents) rows, collected from all design files."""
    goods, loot, prices, res, home = read('goods'), read('loot'), read('prices'), read('resources')['items'], read('homestead')['garden']
    trees = read('homestead')['orchard']['trees']
    ranch, combat, outfit, horses = read('ranch'), read('combat'), read('outfit'), read('horses')
    own = dict(goods['priced'])
    own.update({k: v['price_cents'] for k, v in loot['materials'].items()})
    own.update({f'balm_{i}': c for i, c in enumerate(combat['healing']['balm_cents'], 1)})
    own.update(loot['herbs']['sale_cents'], healing_root=loot['healing_root_cents'], whiskey=combat['healing']['whiskey']['cents'])
    skip = ELSEWHERE | set(home['crops']) | set(trees)
    missing = set(res) - set(own) - skip
    if missing:
        raise ValueError(f'Нет цены: {sorted(missing)}')

    out, groups = [], {}
    for key, item in res.items():
        if key not in skip:
            groups.setdefault(item['group'], []).append((item['name'], own[key]))
    out += [(name, rows) for name, rows in groups.items()]
    crops = [(res[k]['name'], c['sale_cents']) for k, c in home['crops'].items()]
    crops += [(c['name'], c['sale_cents']) for c in home['rare_crops'].values() if 'sale_cents' in c]
    out.append(('Урожай с одной секции', crops))
    out.append(('Фрукты с одного дерева', [(res[k]['name'], c['sale_cents']) for k, c in trees.items()]))
    out.append(('Мясо и яйца', [('Мясо, порция', own['meat']), ('Яйца, пять штук', own['eggs'])]))
    animals = loot['animals'].values()
    out.append(('Шкуры', [('Шкура: ' + a['name'].lower(), a['hide_cents']) for a in animals if a['hide_cents']]))
    out.append(('Трофеи', [(f"{a['trophy']}: {a['name'].lower()}", a['trophy_cents']) for a in animals if a['trophy']]))
    guns = []
    for key, w in prices['weapons'].items():
        guns += list(zip(combat['models'][key], w['cents'], strict=True))
    out.append(('Оружие', guns))
    out.append(('Одежда', list(zip(outfit['levels'], prices['outfit_levels']))))
    from horse_price import price
    out.append(('Лошади без обучения', [(b['name'], price(b)) for b in horses['breeds'].values()]))
    out += [(g['name'], [(i['name'], i['cents']) for i in g['items']]) for g in goods['groups'].values()]
    return out


def improvements():
    """Workshop recipes next to the town price."""
    from craft_table import outfits
    c, p, res, outfit = read('crafting') | read('recipes')['upgrades'] | {'outfit_levels': outfits()}, read('prices'), read('resources')['items'], read('outfit')
    name = lambda k: 'Раствор от огня' if k == 'fire_solution' else res[k]['name']
    cost = lambda need: ', '.join(f'{name(k).lower()} {n}' for k, n in need.items())
    w = c['weapon_upgrades']
    lines = ['## Улучшение оружия', '',
             '**Решено автором.** У любого оружия два улучшения: урон и меткость, каждое ставим один раз. Цена зависит от [уровня оружия](ARSENAL.md#уровни-оружия). Делаем в мастерской из материалов или платим мастеру в городе. Количество и цены — предложение.', '',
             '| Уровень оружия | ' + ' | '.join(x['name'] for x in w.values()) + ' | В городе, любое оружие |', '|---|---|---|---|---:|']
    lines += [f"| {'★' * (n + 1)} | " + ' | '.join(cost(x['by_level'][n]) for x in w.values()) + f" | {usd(cents)} |" for n, cents in enumerate(p['weapon_steps'])]
    strings = '; '.join(f"{'★' * n} {cost(x)}" for n, x in enumerate(w['bow']['string_for_damage'], 1))
    lines += ['', f'**Тетива, решено автором.** Лук на урон улучшаем новой тетивой, поэтому к материалам добавляются кишки: {strings}. Для меткости лука они не нужны.']
    lines += ['', 'Столько стоит одно улучшение, на урон или на меткость.', '',
              'Работа мастера стоит одинаково везде, коэффициент на неё не действует. Город делает только то, что уже [открыто](CHAPTERS.md) по игре.', '',
              '**Откуда металл, решено автором.** Находим куски железной руды у воды и на холмах, как грибы и ягоды. Разбираем старое оружие. Покупаем. '
              'Руду для простоты сразу считаем металлом. Комки болотной руды правда лежат у поверхности: [Penn State](https://www.engr.psu.edu/MTAH/articles/iron_beginnings.htm).', '',
              '| Что разбираем | Металл |', '|---|---:|']
    lines += [f'| {k} | {n} |' for k, n in c['dismantle'].items()]
    lines += ['', '## Одежда: что нужно', '',
              '**Решено автором.** Одежду и её улучшения делаем дома из кожи и ткани или покупаем за деньги в городе. Количество — предложение.', '',
              '| Комплект | Дома | Базовая цена |', '|---|---|---:|']
    lines += [f"| {n} | {cost(need)} | {usd(cents)} |"
              for n, need, cents in zip(outfit['levels'], c['outfit_levels'], p['outfit_levels'])]
    lines += ['', '**Улучшаем одежду.** Три улучшения, каждое один раз. Прочность для лучшей одежды требует более редких материалов, у остальных рецепт всегда один.', '',
              '| Прочность для | Дома | В городе |', '|---|---|---:|']
    lines += [f"| {n} | {cost(need)} | {usd(cents)} |" for n, need, cents in zip(outfit['levels'], c['outfit_armor_by_level'], p['outfit_armor'], strict=True)]
    lines += ['', '| Другое улучшение, любая одежда | Дома | В городе |', '|---|---|---:|']
    lines += [f"| {u['name']} | {cost(u['cost'])} | {usd(p['outfit_upgrade'])} |" for u in c['outfit_upgrades']]
    lines += ['', '**Решено автором.** Шьём и улучшаем сразу, ждать не надо.', '',
              '## Своё и покупное', '',
              '**Решено автором.** Цена у вещи одна, неважно, сделали мы её или купили. Чтобы нельзя было без конца покупать материалы, делать и продавать, материалы на вещь стоят не меньше самой вещи. '
              'Поэтому шить из покупной кожи невыгодно, а из своей, с охоты и с врагов, выгодно: за комплект не платим. Количество материалов — предложение.', '',
              'Улучшения цену вещи при продаже не поднимают.', '',
              '## Одежда с врагов: что внутри', '',
              '| Что разбираем | Получаем |', '|---|---|']
    lines += [f"| {n} | {cost(s)} |" for n, s in zip(outfit['levels'], c['trophy_outfit']['scrap'])]
    lines += ['', 'Шесть таких комплектов дают кожу примерно на один новый. С четвёртого уровня есть ещё металл. Подробнее в [одежде](OUTFIT.md#одежда-с-врагов).']
    return lines


def find_value():
    """Average price of one found valuable."""
    groups = [g for g in read('goods')['groups'].values() if 'chance_percent' in g]
    return sum(g['chance_percent'] / 100 * sum(i['cents'] for i in g['items']) / len(g['items']) for g in groups)


def render():
    data, t = sections(), read('loot')['trade']
    s, b = t['price_percent'], t['buy_percent']
    total = sum(len(rows) for _, rows in data)
    lines = ['# Все предметы и цены', '',
             '[История цен и заработок](PRICES.md) · [Добыча](LOOT.md) · [Дом](HOME.md) · [Данные](../data/design/goods.json)', '',
             f'**Решено автором.** У каждой вещи одна базовая цена. Здесь нет отдельных цен «купить» и «продать»: за сколько вещь купят или продадут, решает коэффициент места. Сейчас в списке {total} предметов, он будет расти. Сами цены — предложение.', '',
             '## Коэффициенты', '',
             '| Где | Продаём за | Покупаем за |', '|---|---:|---:|',
             f"| Ранчо, торгует хозяин | {s['ranch']}% | {b['ranch']}% |",
             f"| Деревня в походе, торгуют наёмники | {s['village']}% | {b['village']}% |",
             f"| Бродячий торговец | {s['peddler']}% | {b['peddler']}% |", '',
             '**Решено автором:** 90% на ранчо, и там выгоднее и продавать, и покупать. Коэффициент один для всех вещей, лошади тоже по нему. '
             'Для деревни автор назвал тоже 90%, но раньше решили, что там дешевле, чем на ранчо. Пока стоит 80%, это надо подтвердить. Покупка и торговец — предложение.', '',
             f"**Кабинет улучшает торговлю везде.** Автор хочет, чтобы одна из построек делала сделки выгоднее на ранчо и в походе. Предлагаем [кабинет](RANCH.md#короткий-список-построек): второй и третий уровень дают по {t['office_step']} пункта, то есть продаём дороже и покупаем дешевле. Репутация добавляет сверху.", '',
             f"Дороже {t['sell_max']}% не продаём и дешевле {t['buy_min']}% не покупаем, как бы ни выросли бонусы. **Решено автором:** покупаем всегда дороже, чем продаём.", '',
             'Пример. Медвежья шкура стоит $20,40. На ранчо получим $18,36, в деревне $16,32, у торговца $12,24.', '',
             '**Патронов, стрел и верёвки в списке нет, решено автором.** Они всегда с собой и не кончаются. Перезарядка в бою остаётся. **Семена не продаются:** [находим их рядом с ранчо](OUTINGS.md#игра-помогает-когда-туго), и культура открыта навсегда.', '',
             '## Продать или оставить', '',
             '**Решено автором.** Перед каждой продажей игра спрашивает «Точно продать?», показывает вещь и сумму. Если продаём кучкой, вопрос один на всю кучку.', '',
             'Из похода отряд приносит находки. Часы и украшения нам не нужны, их продаём. Вазу, ковёр или кресло можно поставить дома, убрать в сундук или продать. Надоели шторы — купили новые, старые продали. Вещи для дома [меняют только вид](HOME.md).', '',
             '## Содержание', '']
    slug = lambda n: ''.join(ch for ch in n.lower().replace(' ', '-') if ch.isalnum() or ch in '-_')
    lines += [f'- [{name}](#{slug(name)}), {len(rows)}' for name, rows in data]
    lines += ['- [Улучшение оружия](#улучшение-оружия)', '- [Одежда: что нужно](#одежда-что-нужно)']
    for name, rows in data:
        lines += ['', f'## {name}', '', '| Предмет | Цена |', '|---|---:|']
        lines += [f"| {n} | {usd(c) if c else 'Бесплатно'} |" for n, c in rows]
    lines += ['', *improvements(), '', '## Откуда цены', '',
              '| Что | Тогда | Источник |', '|---|---|---|',
              '| Медведь | $7–10 обычно, $20 в 1875 году. Туша со шкурой $25–35 | [Отчёт Миннесоты](https://www.lrl.mn.gov/docs/2007/other/070554.pdf), [записки охотника Вудкока](https://www.gutenberg.org/files/34063/34063-h/34063-h.htm) |',
              '| Олень | $0,75 за шкуру оптом в 1859 году. Мясо 10 центов за фунт | [Меховой счёт, Индиана](https://scholarworks.iu.edu/journals/index.php/imh/article/download/5551/4824), Вудкок |',
              '| Выдра | $8 за лучшую в 1859 году | Тот же счёт |',
              '| Бизон | $2–3,50 за сырую шкуру, $8,50–16,50 за выделанную накидку | [Шкуры](https://allaboutbison.com/bison-in-history/1800s/1874-2/), [накидки](https://great-american-adventures.com/how-did-the-buffalo-hunters-use-their-horses/) |',
              '| Волк, койот | $1,25–1,75 и $0,75 около 1875 года | [Техас, газета 1878 года](https://allaboutbison.com/bison-in-history/1800s/1878-2/) |',
              '| Часы | Серебряные от $16, золотые около $65 в 1872 году | [Прейскурант Уолтем](https://pocketwatchdatabase.com/guide/company/waltham/catalogs/howard-and-co-price-list-of-waltham-watches-1872/8) |',
              '| Гостиный гарнитур | $45 обычная цена в 1897 году | [True West](https://truewestmagazine.com/?p=37852) |',
              '| Ковры | Шерстяной 22–55 центов за ярд, брюссельский 75, 1887 год | [Газета Уэйко](https://texashistory.unt.edu/ark:/67531/metapth113566/m1/1/) |',
              '| Апельсины | $20–25 за тысячу, Лос-Анджелес | [Джон Мьюр](https://vault.sierraclub.org/john_muir_exhibit/writings/steep_trails/chapter_10.html) |',
              '| Одежда | Костюм $10, сапоги $7, на заказ $15 | [True West](https://truewestmagazine.com/?p=43596) |',
              '| Стул, фонарь, печка | $1,25, $1 и $25 | [Список цен 1870 года](https://www.answers.com/social-issues/What_did_things_cost_in_1870) |', '',
              'Медведь из Миннесоты, часы, гарнитур, ковры, стул и печка известны нам по выдержкам из поиска, сами страницы открыть не удалось. Цена костюма взята с форума. Наш лучший комплект дороже настоящей одежды: он защищает в бою, как доспех. Сырая шкура дешевле выделанной вещи, например медвежьей шкуры на пол. Бизон у нас по цене выделанной накидки. Остальные цены назначены рядом с этими.', '',
              'Файл собирается командой python3 source/price_catalog.py.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    (ROOT / 'design/CATALOG.md').write_text(render(), encoding='utf-8')
    print(sum(len(rows) for _, rows in sections()), 'предметов, средняя находка', usd(find_value()))
