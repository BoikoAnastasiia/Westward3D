"""One base price for every thing in the game. Trader factors are kept apart."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[1]
# These resource entries are priced below as animals, crops, weapons or horses.
ELSEWHERE = {'money', 'hide', 'feathers', 'antler', 'meat', 'eggs', 'seed', 'horse', 'bow'}


def read(n):
    return json.loads((ROOT / 'data/design' / f'{n}.json').read_text(encoding='utf-8'))


def usd(cents):
    return ('$' + f'{cents / 100:.2f}').replace('.00', '').replace('.', ',')


def sections():
    """Pairs of a heading and its (name, cents) rows, collected from all design files."""
    goods, loot, prices, res, home = read('goods'), read('loot'), read('prices'), read('resources')['items'], read('homestead')['garden']
    ranch, combat, outfit, horses = read('ranch'), read('combat'), read('outfit'), read('horses')
    own = dict(goods['priced'])
    own.update({k: v['price_cents'] for k, v in loot['materials'].items()})
    own.update({f'balm_{i}': c for i, c in enumerate(combat['healing']['balm_cents'], 1)})
    own.update(loot['herbs']['sale_cents'], healing_root=loot['healing_root_cents'], whiskey=combat['healing']['whiskey']['cents'])
    skip = ELSEWHERE | set(home['crops'])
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
    out.append(('Семена на одну секцию', [('Семена: ' + res[k]['name'].lower(), c['seed_cents']) for k, c in home['crops'].items()]))
    out.append(('Еда с ранчо и охоты', [('Мясо, порция', ranch['recovery']['meat_price_cents']), ('Яйца, пять штук', ranch['poultry']['batch_price_cents'])]))
    animals = loot['animals'].values()
    out.append(('Шкуры', [('Шкура: ' + a['name'].lower(), a['hide_cents']) for a in animals if a['hide_cents']]))
    out.append(('Трофеи', [(f"{a['trophy']}: {a['name'].lower()}", a['trophy_cents']) for a in animals if a['trophy']]))
    guns = []
    for key, w in prices['weapons'].items():
        guns += [(name if key in ('bow', 'knife') else f"{w['name']} «{name}»", c) for name, c in zip(combat['models'][key], w['cents'])]
    made = {'club': 'Дубинка', 'axe': 'Топор', 'whip': 'Хлыст', 'machete': 'Зубчатый тесак', 'sabre': 'Сабля', 'maul': 'Кувалда'}
    out.append(('Оружие', guns + [(made[k], c) for k, c in prices['made_weapons'].items()]))
    parts = {'aim': 'меткость', 'damage': 'урон', 'special': 'особое'}
    out.append(('Улучшения оружия', [(f'Улучшение: {parts[k]}', c) for k, c in prices['weapon_upgrades'].items()]))
    out.append(('Одежда', list(zip(outfit['levels'], prices['outfit_levels']))))
    out.append(('Одно улучшение одежды', [(f'Для комплекта: {n.lower()}', c * prices['outfit_upgrade_percent'] // 100)
                                          for n, c in zip(outfit['levels'], prices['outfit_levels'])]))
    from horse_price import price
    out.append(('Лошади без обучения', [(b['name'], price(b)) for b in horses['breeds'].values()]))
    out += [(g['name'], [(i['name'], i['cents']) for i in g['items']]) for g in goods['groups'].values()]
    return out


def find_value():
    """Average price of one found valuable."""
    groups = [g for g in read('goods')['groups'].values() if 'chance_percent' in g]
    return sum(g['chance_percent'] / 100 * sum(i['cents'] for i in g['items']) / len(g['items']) for g in groups)


def render():
    data = sections()
    total = sum(len(rows) for _, rows in data)
    lines = ['# Все предметы и цены', '',
             '[История цен и заработок](PRICES.md) · [Добыча](LOOT.md) · [Дом](HOME.md) · [Данные](../data/design/goods.json)', '',
             f'**Решено автором.** У каждой вещи одна базовая цена. Здесь нет отдельных цен «купить» и «продать»: за сколько вещь купят или продадут, решает коэффициент места. Сейчас в списке {total} предметов, он будет расти. Сами цены — предложение.', '',
             '## Коэффициенты', '',
             '| Где | Продаём мы | Покупаем мы |', '|---|---|---|',
             '| Ранчо, торгует хозяин | Дороже всего | Обсудим |',
             '| Деревня в походе, торгуют наёмники | Дешевле, чем на ранчо | Обсудим |',
             '| Бродячий торговец | Свой коэффициент | Обсудим |', '',
             '**Решено автором:** на ранчо коэффициент продажи самый высокий, в деревнях ниже. Числа обсудим отдельно. Скидки и доли в других документах — прежний черновик.', '',
             '## Продать или оставить', '',
             '**Решено автором.** Перед каждой продажей игра спрашивает «Точно продать?», показывает вещь и сумму. Если продаём кучкой, вопрос один на всю кучку.', '',
             'Из похода отряд приносит находки. Часы и украшения нам не нужны, их продаём. Вазу, ковёр или кресло можно поставить дома, убрать в сундук или продать. Надоели шторы — купили новые, старые продали. Вещи для дома [меняют только вид](HOME.md).', '',
             '## Содержание', '']
    slug = lambda n: ''.join(ch for ch in n.lower().replace(' ', '-') if ch.isalnum() or ch in '-_')
    lines += [f'- [{name}](#{slug(name)}), {len(rows)}' for name, rows in data]
    for name, rows in data:
        lines += ['', f'## {name}', '', '| Предмет | Цена |', '|---|---:|']
        lines += [f"| {n} | {usd(c) if c else 'Бесплатно'} |" for n, c in rows]
    lines += ['', '## Откуда цены', '',
              '| Что | Тогда | Источник |', '|---|---|---|',
              '| Медведь | $7–10 обычно, $20 в 1875 году. Туша со шкурой $25–35 | [Отчёт Миннесоты](https://www.lrl.mn.gov/docs/2007/other/070554.pdf), [записки охотника Вудкока](https://www.gutenberg.org/files/34063/34063-h/34063-h.htm) |',
              '| Олень | $0,75 за шкуру оптом в 1859 году. Мясо 10 центов за фунт | [Меховой счёт, Индиана](https://scholarworks.iu.edu/journals/index.php/imh/article/download/5551/4824), Вудкок |',
              '| Выдра | $8 за лучшую в 1859 году | Тот же счёт |',
              '| Бизон | $2–3,50 за сырую шкуру, $8,50–16,50 за выделанную накидку | [Шкуры](https://allaboutbison.com/bison-in-history/1800s/1874-2/), [накидки](https://great-american-adventures.com/how-did-the-buffalo-hunters-use-their-horses/) |',
              '| Волк, койот | $1,25–1,75 и $0,75 около 1875 года | [Техас, газета 1878 года](https://allaboutbison.com/bison-in-history/1800s/1878-2/) |',
              '| Часы | Серебряные от $16, золотые около $65 в 1872 году | [Прейскурант Уолтем](https://pocketwatchdatabase.com/guide/company/waltham/catalogs/howard-and-co-price-list-of-waltham-watches-1872/8) |',
              '| Гостиный гарнитур | $45 обычная цена в 1897 году | [True West](https://truewestmagazine.com/?p=37852) |',
              '| Ковры | Шерстяной 22–55 центов за ярд, брюссельский 75, 1887 год | [Газета Уэйко](https://texashistory.unt.edu/ark:/67531/metapth113566/m1/1/) |',
              '| Стул, фонарь, печка | $1,25, $1 и $25 | [Список цен 1870 года](https://www.answers.com/social-issues/What_did_things_cost_in_1870) |', '',
              'Медведь из Миннесоты, часы, гарнитур, ковры, стул и печка известны нам по выдержкам из поиска, сами страницы открыть не удалось. Шкуры сырые, поэтому дешёвые: дороже стоит выделанная вещь, например медвежья шкура на пол. Остальные цены назначены рядом с этими.', '',
              'Файл собирается командой python3 source/price_catalog.py.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    (ROOT / 'design/CATALOG.md').write_text(render(), encoding='utf-8')
    print(sum(len(rows) for _, rows in sections()), 'предметов, средняя находка', usd(find_value()))
