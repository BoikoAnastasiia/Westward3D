"""Horse price from its stats. Example: python3 source/horse_price.py morgan 1 3 0"""
import json
import sys
from pathlib import Path

DATA = json.loads((Path(__file__).resolve().parents[1] / 'data/design/horses.json').read_text(encoding='utf-8'))
STATS = ('load', 'speed', 'spirit')


def price(born, steps=(0, 0, 0)):
    """Shop price in cents: born stats set the price, every trained step adds a share."""
    p = DATA['price']
    value = (p['base'] + p['load_cubed'] * born['load'] ** 3 + p['speed_cubed'] * max(0, born['speed'] - p['speed_from']) ** 3
             + p['spirit'] * max(0, born['spirit'] - p['spirit_from']))
    return round(value * (1 + p['step_percent'] * sum(steps) / 100) / 1000) * 1000


def sale(born, steps=(0, 0, 0), sold=0):
    """Sold is the number of horses sold during the last repeat_sale days."""
    value = price(born, steps) * DATA['price']['sell_percent'] // 100
    for _ in range(sold):
        value = value * DATA['repeat_sale']['percent'] // 100
    return value // 500 * 500


def buttons(steps):
    """Horse card: a fully trained horse can only be sold. Every sale asks to confirm."""
    return ['sell'] if min(steps) >= DATA['max_step'] else ['sell', 'improve']


def trained(born, steps):
    return {k: born[k] + DATA['step'][k] * n for k, n in zip(STATS, steps)}


def cells(speed):
    return speed // 10


def foal(a, b, rng=None):
    """Without rng the breeding pen gives the best of both parents."""
    return {k: rng.choice((a[k], b[k])) if rng else max(a[k], b[k]) for k in STATS}


if __name__ == '__main__':
    chosen = sys.argv[1:2] or DATA['breeds']
    steps = tuple(map(int, sys.argv[2:5])) or (0, 0, 0)
    for key in chosen:
        breed = DATA['breeds'][key]
        now = trained(breed, steps)
        print(f"{breed['name']}: вес {now['load']}, клеток в день {cells(now['speed'])}, сила наскока {now['spirit']}%, "
              f"цена ${price(breed, steps) // 100}, продадим за ${sale(breed, steps) // 100}")
