"""Reputation: what a trip gives and what it opens. A day spent escorting is never idle."""
from dataclasses import dataclass
from pathlib import Path

from economy_trial import BOSS, TYPICAL, chapter, letter, read


def reward(rules, order, days, recommendation=False):
    """Points for delivered clients. Slow trips give nothing at worst, never a loss."""
    early, d = order['days'] - days, rules['delivery']
    base = -(-order['days'] // d['days_per_point']) + d['boss'] * order.get('boss', False)
    change = min(early * rules['early_day'], rules['early_max']) if early > 0 else early * rules['late_day']
    return max(0, base + change) + rules['recommendation'] * recommendation


def agrees(rules, score, rank, ours=False):
    """rank counts from zero. Novices and our former people always agree."""
    return ours or score >= rules['hire_by_rank'][rank]


@dataclass(frozen=True)
class Standing:
    score: int = 0
    idle: int = 0

    def home_day(self, rules, help_neighbours=False):
        score = self.score
        idle = self.idle + 1
        if score < 0:
            if help_neighbours:
                score = min(0, score + rules['local_help'])
            elif idle % rules['days_per_point_recovered'] == 0:
                score += 1
        elif score > 0:
            elapsed = idle - rules['grace_days']
            if elapsed > 0 and elapsed % rules['days_per_point_lost'] == 0:
                score -= 1
        return Standing(score, idle)

    def finish(self, rules, outcome, misconduct=None, points=0):
        # The trial summarises the choice and the final report in one call.
        change = points if outcome == 'delivered' else rules['outcomes'][outcome]
        if outcome == 'fallback_success':
            change = min(change, max(0, -self.score))
        if misconduct is not None:
            change = rules['misconduct'][misconduct] + min(0, change)
        return Standing(max(rules['min'], min(rules['max'], self.score + change)))

    def offers(self, rules, letters, chapter=3):
        gates = rules['thresholds']
        if self.score < gates['ordinary']:
            return {'fallback'}
        offers = {'ordinary'}
        offers.update(c for c in ('courier', 'merchant') if self.score >= gates[c])
        if self.score >= gates['challenge'] and 'family' in letters:
            offers.add('express')
            if 'merchant' in offers:
                offers.add('valuables')
        if self.score >= gates['bank'] and {'express','valuables'} <= letters:
            offers.add('bank')
        return {o for o in offers if chapter >= rules['from_chapter'].get(o, 1)}


HOME = ('furniture', 'floor', 'window', 'wall', 'table', 'yard')
ROMAN = ('I', 'II', 'III', 'IV', 'V', 'VI', 'VII')


def home_shelves(goods, rules):
    """Every kind of home goods is sorted by price and split evenly between the shop steps."""
    steps = list(rules['shop'])
    shelves = {step: {} for step in steps}
    for key in HOME:
        items = sorted(goods['groups'][key]['items'], key=lambda i: i['cents'])
        for n, item in enumerate(items):
            shelves[steps[n * len(steps) // len(items)]].setdefault(key, []).append(item['name'])
    return shelves


def growth(rules, faster):
    """Score at the end of every chapter if each trip is faster or slower by the same number of days."""
    state, scores = Standing(), []
    for n in range(1, 11):
        for order in [TYPICAL] * (chapter(n)['trips'] - 1) + [BOSS]:
            state = state.finish(rules, 'delivered', points=reward(rules, order, order['days'] - faster))
        scores.append(state.score)
    return scores


def sign(n):
    return f'+{n}' if n > 0 else str(n).replace('-', '−')


def need(n):
    return 'Всегда' if n < 0 else sign(n)


def render():
    r, goods = read('reputation'), read('goods')
    shelves = home_shelves(goods, r)
    lines = ['# Репутация', '',
             '[Что решено](STATUS.md) · [Заказы](CONTRACTS.md) · [Наём](HIRING.md) · [Цены](PRICES.md) · [Данные](../data/design/reputation.json)', '',
             '**Решено автором.** Репутация показывает, как о нас говорят люди. Сюжет идёт сам, по боссам, а репутация нужна для трёх вещей:', '',
             '1. **Нанимать сильных.** Крутой боец может сидеть в баре, но не захочет идти к хозяину, которого никто не знает. Новички согласны всегда, их можно растить самим.',
             '2. **Покупать хорошее оружие и одежду.**',
             '3. **Покупать красивое для дома.** Самые красивые вещи продают только при максимальной репутации. Для найма лучших бойцов максимум не нужен.', '',
             f"Начинаем с 0. Ниже {sign(r['min'])} не падает, выше {r['max']} не растёт. Все числа ниже — предложение.", '',
             '## За что растёт', '',
             '**Решено автором.** Чем быстрее довели, тем больше репутации. За скорость ещё и [платят больше](PRICES.md#сколько-платят-за-заказ).', '',
             '| Срок в письме | На 2 дня быстрее | На день быстрее | В срок | На день дольше | На 2 дня дольше |', '|---|---:|---:|---:|---:|---:|']
    for name, k in (('1–2 дня', letter(2, 1)), ('3–4 дня', TYPICAL), ('5–6 дней', letter(6, 3)), ('Письмо с боссом, 4 дня', BOSS)):
        cells = [sign(reward(r, k, k['days'] - early)) if k['days'] > early else '—' for early in (2, 1, 0, -1, -2)]
        lines.append(f"| {name} | {' | '.join(cells)} |")
    lines += ['', 'Довели совсем поздно — будет 0, но не минус. Больше двух дней экономии сверху ничего не добавляют.', '',
              f"За [рекомендацию](CONTRACTS.md) от торгового дома, типографии или банка один раз ещё {sign(r['recommendation'])}.", '',
              '## За что падает', '',
              '| Что случилось | Репутация |', '|---|---:|',
              f"| Погиб весь отряд | {sign(r['outcomes']['wipeout'])} |",
              f"| Клиентов не довели, кто-то из наших вернулся | {sign(r['outcomes']['failed'])} |",
              f"| Помогли банде | {sign(r['misconduct']['aid_bandits'])} |",
              f"| Ограбили обоз или торговца | {sign(r['misconduct']['robbery'])} |", '',
              'Украденная вещь и погибший клиент тоже [уменьшают](COMBAT.md#повозка-клиентов-в-бою) награду. '
              f"Если {r['grace_days']} дней никуда не ходить, потом уходит по одному очку в неделю, но не ниже нуля. "
              'Как выбраться из минуса, написано в [контрактах](CONTRACTS.md#первый-отряд-погиб-что-теперь).', '',
              '## Кого можем нанять', '',
              '| Ранг | Нужна репутация |', '|---|---:|']
    lines += [f'| {ROMAN[n]} | {need(points)} |' for n, points in enumerate(r['hire_by_rank'])]
    lines += ['', f"В баре и на ранчо сильный боец виден, но кнопка «Нанять» не нажимается. Подсказка: «Пока не пойдёт к вам. Нужна репутация {r['hire_by_rank'][4]}, у вас 28».", '',
              'Кто именно пришёл, решают [постройки](HIRING.md#рейтинг-ранчо), а согласится ли он — репутация. Нанятые не уходят, если она упала. '
              'Наш бывший боец из бара согласен при любой репутации, он нас знает.', '',
              '## Оружие и одежда в магазине', '',
              '| Оружие | Нужна репутация |', '|---|---:|']
    lines += [f"| {'★' * (n + 1)} | {need(points)} |" for n, points in enumerate(r['weapon_by_level'])]
    lines += ['', 'Одежда каждого ранга открывается при той же репутации, что и наём бойца этого ранга. Для аса это '
              f"{sign(r['hire_by_rank'][6])}.", '',
              'Оружие и одежда по-прежнему появляются [по ходу игры](ARSENAL.md#уровни-оружия), репутация раньше срока их не откроет. '
              'Мастерской репутация не нужна: сделать самим можно всегда, были бы материалы. Найденное и снятое с врагов тоже наше.', '',
              '## Вещи для дома', '',
              '| Нужна репутация | Что появится, примеры |', '|---:|---|']
    for step, points in r['shop'].items():
        examples = [shelves[step][k][-1] for k in HOME if k in shelves[step]]
        lines.append(f"| {need(points)} | {', '.join([examples[0]] + [x[0].lower() + x[1:] for x in examples[1:]])} |")
    lines += ['', 'Мебель, ковры, шторы, вещи на стену, на стол и во двор разложены по цене: в каждой группе самое дорогое ждёт репутации 100. '
              'Подарки семей и найденное в походе можно ставить сразу. Вещи видно в магазине заранее, на закрытых написано, сколько не хватает. Купленное остаётся, даже если репутация упала.', '',
              '## Кто приходит с заказами', '',
              'Ниже 0 семьи отказывают, остаётся дешёвый рискованный заказ и помощь соседям. '
              f"Обычный гонец приходит с {sign(r['thresholds']['courier'])}, торговец с {sign(r['thresholds']['merchant'])}, банк с {sign(r['thresholds']['bank'])} и двумя рекомендациями.", '',
              '## Скидка', '',
              '**Решено автором.** Чем выше репутация, тем дешевле всё в магазине: '
              + ', '.join(f'с +{k} скидка {v}%' for k, v in read('loot')['trade']['ranch_bonus'].items()) + '. Дешевле базовой цены не покупаем.', '',
              '## Успеваем ли накопить', '',
              'Расчёт без провалов: заказы на 4 дня и одно письмо с боссом в каждой главе. Репутация к концу главы:', '',
              '| Глава | Всегда на день дольше | Всегда в срок | Всегда на день быстрее |', '|---:|---:|---:|---:|']
    lines += [f'| {n} | {a} | {b} | {c} |' for n, (a, b, c) in enumerate(zip(*(growth(r, d) for d in (-1, 0, 1))), 1)]
    lines += ['', 'Кто ходит в срок, получает всё, что нужно для боя, без отдельного накопления. Самое красивое для дома откроется ближе к концу. '
              'Гибель отряда отнимает примерно пять обычных рейсов, поэтому запас есть.', '',
              'Файл собирается командой python3 source/reputation_trial.py.', '']
    return '\n'.join(lines)


if __name__ == '__main__':
    path = Path(__file__).resolve().parents[1] / 'design/REPUTATION.md'
    path.write_text(render(), encoding='utf-8')
    print('design/REPUTATION.md')
