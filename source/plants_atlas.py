"""Лепит ветки, листья и цветы и снимает их на один лист для Unity. Чужих картинок нет.

blender -b --python source/plants_atlas.py
Кладёт в unity/Assets/Photo лист Sprigs.png и рябь воды Ripples_bumps.png.
Клетки 4 на 4, порядок в CELLS, стебель растёт от нижнего края клетки.
"""
import math
import random
from pathlib import Path

import bpy
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
PHOTO = ROOT / 'unity/Assets/Photo'
SIZE = 2048
CELLS = ['fir', 'pine', 'juniper', 'aspen', 'cottonwood', 'sage', 'ceanothus', 'rabbitbrush',
         'poppy', 'lupine', 'yarrow', 'paintbrush', 'clarkia', 'dry_grass', 'datura', 'monardella']
rnd = random.Random(7)
V, F, C = [], [], []
at = [0.0, 0.0]


def rgb(hex_, k=1.0):
    c = [int(hex_[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [min(1, (x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4) * k) for x in c]


def mix(a, b, t):
    return [x + (y - x) * t for x, y in zip(a, b)]


def add(a, b, k=1.0):
    return [x + y * k for x, y in zip(a, b)]


def unit(a):
    n = math.sqrt(sum(x * x for x in a)) or 1
    return [x / n for x in a]


def cross(a, b):
    return [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]]


def way(angle, rise=0.0):
    """Ноль — вверх по листу, плюс — вправо."""
    return [math.sin(angle) * math.cos(rise), math.cos(angle) * math.cos(rise), math.sin(rise)]


PROFILE = {'needle': [0.5, 1, 1, 0.9, 0.6, 0.05], 'oval': [0.1, 0.75, 1, 0.9, 0.55, 0.02], 'round': [0.15, 0.9, 1.05, 1, 0.7, 0.1],
           'heart': [0.2, 1.1, 1, 0.72, 0.38, 0.02], 'petal': [0.2, 0.5, 0.82, 1.02, 0.95, 0.45], 'lance': [0.3, 0.9, 1, 0.7, 0.35, 0.02]}


def leaf(o, d, length, wide, root, tip, shape='oval', roll=0.0, curl=0.0, fold=0.25):
    d = unit(d)
    side = unit(cross(d, [0, 0, 1]))
    up = cross(side, d)
    side, up = add([x * math.cos(roll) for x in side], up, math.sin(roll)), add([x * math.cos(roll) for x in up], side, -math.sin(roll))
    first, prof, tone = len(V), PROFILE[shape], rnd.uniform(0.82, 1.15)
    for i, w in enumerate(prof):
        t = i / (len(prof) - 1)
        mid = add(add(o, d, length * t), up, curl * length * t * t)
        col = [x * tone for x in mix(root, tip, t)]
        for s in (-1, 0, 1):
            V.append(add(add(mid, side, s * w * wide / 2), up, abs(s) * fold * w * wide / 2))
            C.append([min(1, x * (1.16 if s == 0 else 1 if s > 0 else 0.86)) for x in col])
    for i in range(len(prof) - 1):
        for s in (0, 1):
            a = first + i * 3 + s
            F.append((a, a + 1, a + 4, a + 3))


def stem(points, thick, thin, col, sides=6):
    first = len(V)
    for i, p in enumerate(points):
        q, r = points[min(i + 1, len(points) - 1)], points[max(i - 1, 0)]
        d = unit(add(q, r, -1))
        x = unit(cross(d, [0, 0, 1]))
        y = cross(x, d)
        w = thick + (thin - thick) * i / (len(points) - 1)
        for k in range(sides):
            a = k * 2 * math.pi / sides
            V.append(add(add(p, x, math.cos(a) * w), y, math.sin(a) * w))
            C.append([v * rnd.uniform(0.85, 1.1) for v in col])
    for i in range(len(points) - 1):
        for k in range(sides):
            a, b = first + i * sides + k, first + i * sides + (k + 1) % sides
            F.append((a, b, b + sides, a + sides))


def line(o, angle, length, bend=0.0, n=8, rise=0.0):
    pts, p, a = [o], o, angle
    for _ in range(n):
        p = add(p, way(a, rise), length / n)
        a += bend / n
        pts.append(p)
    return pts


def along(pts, t):
    f = min(t, 0.9999) * (len(pts) - 1)
    i = int(f)
    return [a + (b - a) * (f - i) for a, b in zip(pts[i], pts[i + 1])], math.atan2(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1])


def base(x=0.5, y=0.015):
    return [at[0] + x, at[1] + y, 0.0]


def needles(pts, count, length, wide, dark, light, spread=0.95, start=0.04):
    for i in range(count):
        t = start + (1 - start) * i / count
        o, a = along(pts, t)
        for s in (-1, 1):
            b = a + s * rnd.uniform(spread * 0.75, spread * 1.2)
            leaf(o, way(b, rnd.uniform(-0.25, 0.7)), length * rnd.uniform(0.8, 1.15), wide, dark, light, 'needle', rnd.uniform(-0.5, 0.5), 0.05)


def fir():
    dark, light, bark = rgb('#2C4A38'), rgb('#6F8F5E'), rgb('#6B4A35')
    main = line(base(), 0, 0.95, 0.06, 12)
    for i in range(11):
        t = 0.05 + i * 0.083
        for s in (-1, 1):
            o, a = along(main, t + rnd.uniform(0, 0.02))
            size = 0.44 * math.sin(math.pi * (t * 0.82 + 0.16)) * rnd.uniform(0.72, 1.16)
            twig = line(add(o, [0, 0, rnd.uniform(-0.04, 0.03)]), a + s * rnd.uniform(0.78, 1.0), size, -s * 0.35)
            stem(twig, 0.0035, 0.0015, bark, 4)
            needles(twig, int(12 + size * 110), 0.036, 0.0062, dark, mix(light, rgb('#93A86C'), t * 0.5))
            if size > 0.24:
                for u in (0.5,):
                    for z in (-1, 1):
                        p, b = along(twig, u + rnd.uniform(-0.05, 0.05))
                        small = line(p, b + z * 0.7, size * 0.34, 0)
                        needles(small, 15, 0.032, 0.006, dark, light)
    stem(main, 0.009, 0.003, bark)
    needles(main, 70, 0.04, 0.0065, dark, light, 0.8, 0.1)


def pine():
    dark, light, bark = rgb('#3A5530'), rgb('#90A65C'), rgb('#7A5138')
    main = line(base(), 0, 0.6, 0.15)
    ends = [(main, 1.0)]
    for i, t in enumerate((0.3, 0.45, 0.6, 0.72, 0.85)):
        o, a = along(main, t)
        s = -1 if i % 2 else 1
        twig = line(o, a + s * 0.85, 0.36 - t * 0.14, -s * 0.5)
        stem(twig, 0.008, 0.005, bark)
        ends.append((twig, 1.0))
        ends.append((twig, 0.6))
    stem(main, 0.013, 0.007, bark)
    for pts, t in ends:
        o, a = along(pts, t)
        for i in range(95):
            b = a + rnd.gauss(0, 0.95)
            L = rnd.uniform(0.15, 0.235) * (1.05 - 0.14 * abs(b - a))
            leaf(add(o, [rnd.uniform(-0.018, 0.018), rnd.uniform(-0.03, 0.02), rnd.uniform(0, 0.05)]), way(b, rnd.uniform(-0.2, 1.0)), L, 0.0052, dark, mix(light, rgb('#A9B36A'), rnd.random() * 0.5), 'needle', 0, rnd.uniform(-0.15, 0.1))
        for i in range(5):
            leaf(add(o, way(a, 0.5), 0.01), way(a + rnd.uniform(-0.3, 0.3), 0.6), 0.05, 0.014, rgb('#8A5A38'), rgb('#C79A62'), 'oval')


def spray(o, a, size, depth, dark, light, wide):
    pts = line(o, a, size, rnd.uniform(-0.5, 0.5), 5, rnd.uniform(-0.1, 0.25))
    for i in range(6):
        p, b = along(pts, i / 6)
        leaf(p, way(b, 0.2), size * 0.3, wide, dark, light, 'oval', rnd.uniform(-0.4, 0.4), 0, 0.5)
    if depth:
        for i in range(5):
            p, b = along(pts, 0.2 + i * 0.17)
            spray(p, b + (1 if i % 2 else -1) * rnd.uniform(0.5, 0.8), size * 0.58, depth - 1, dark, light, wide * 0.9)


def juniper():
    dark, light, bark = rgb('#44573F'), rgb('#9DAA80'), rgb('#8A7361')
    leafy('oval', 0.5, 0.034, dark, light, bark, 7, 13, 0.1, (0.5, 0.84), '#7E9168')
    for i in range(26):
        o = [at[0] + rnd.uniform(0.25, 0.75), at[1] + rnd.uniform(0.3, 0.58), 0.12]
        for k in range(5):
            leaf(o, way(k * 1.257, 0.3), 0.009, 0.011, rgb('#4C5C80'), rgb('#8E9DB8'), 'round')


def leafy(shape, wide, size, dark, light, bark, twigs, per, droop=0.5, reach=(0.45, 0.85), gold=None):
    for i in range(twigs):
        a = (i - (twigs - 1) / 2) * (1.9 / twigs) + rnd.uniform(-0.1, 0.1)
        pts = line(add(base(), [0, 0, rnd.uniform(-0.1, 0.1)]), a, rnd.uniform(*reach) * (1 - abs(a) * 0.22), rnd.uniform(-0.5, 0.5))
        stem(pts, 0.006, 0.002, bark, 5)
        for k in range(per):
            t = 0.16 + 0.84 * k / per
            o, b = along(pts, t)
            d = way(b + (1 if k % 2 else -1) * rnd.uniform(0.5, 1.5), rnd.uniform(-0.3, 0.8))
            # Веточка в сторону, на ней три-пять листьев. Каждый смотрит по-своему.
            side = line(o, math.atan2(d[0], d[1]), size * rnd.uniform(0.9, 2.6), rnd.uniform(-0.6, 0.6), 4, d[2] * 0.5)
            stem(side, 0.0022, 0.0012, bark, 3)
            for j in range(rnd.randint(3, 5)):
                q, c = along(side, 1 - j * 0.24)
                e = way(c + (1 if j % 2 else -1) * rnd.uniform(0.2, 1.3), rnd.uniform(-0.3, 0.9))
                p = add(q, e, size * 0.3)
                stem([q, add(q, e, size * 0.15), p], 0.0013, 0.001, light, 3)
                hang = unit(add(e, [0, -1, 0], rnd.uniform(0, droop)))
                tip = mix(light, rgb(gold), rnd.random()) if gold else light
                leaf(p, hang, size * rnd.uniform(0.7, 1.2), size * wide * rnd.uniform(0.75, 1.1), mix(dark, tip, rnd.random() * 0.5), tip, shape, rnd.uniform(-0.9, 0.9), rnd.uniform(-0.3, 0.1))


def aspen():
    leafy('round', 0.95, 0.05, rgb('#A8701C'), rgb('#F4CC52'), rgb('#9A8C70'), 6, 10, 0.9, (0.55, 0.88), '#D99A2C')


def cottonwood():
    leafy('heart', 0.9, 0.058, rgb('#3F5626'), rgb('#A9BA58'), rgb('#8B7B60'), 6, 10, 0.8, (0.55, 0.85), '#86994A')


def sage():
    for i in range(26):
        a = (i - 12.5) * 0.075 + rnd.uniform(-0.06, 0.06)
        pts = line(add(base(0.5 + a * 0.06), [0, 0, rnd.uniform(-0.1, 0.1)]), a, rnd.uniform(0.5, 0.9) * (1 - abs(a) * 0.15), rnd.uniform(-0.25, 0.25))
        stem(pts, 0.005, 0.0015, rgb('#8D7D68'), 4)
        for k in range(26):
            o, b = along(pts, 0.3 + 0.7 * k / 26)
            leaf(o, way(b + rnd.uniform(-0.9, 0.9), rnd.uniform(0, 0.7)), rnd.uniform(0.03, 0.05), 0.011, rgb('#8A9478'), rgb('#CDD2B4'), 'petal', rnd.uniform(-0.6, 0.6))


def ceanothus():
    leafy('oval', 0.55, 0.045, rgb('#34492A'), rgb('#86A055'), rgb('#7A5F4A'), 11, 14, 0.2, (0.5, 0.86), '#6E8A48')
    for i in range(11):
        a = (i - 5) * 0.15
        o = [at[0] + 0.5 + math.sin(a) * 0.55, at[1] + math.cos(a) * rnd.uniform(0.5, 0.66), 0.16]
        for k in range(70):
            t = rnd.random()
            p = add(o, [rnd.gauss(0, 0.014) * (1.3 - t), t * 0.1, rnd.uniform(0, 0.03)])
            leaf(p, way(rnd.uniform(-3, 3), rnd.uniform(0, 1)), 0.011, 0.01, rgb('#6F7FC0'), rgb('#AFBCE6'), 'round')


def rabbitbrush():
    for i in range(22):
        a = (i - 10.5) * 0.085 + rnd.uniform(-0.06, 0.06)
        pts = line(add(base(), [0, 0, rnd.uniform(-0.1, 0.1)]), a, rnd.uniform(0.62, 0.86) * (1 - abs(a) * 0.14), rnd.uniform(-0.2, 0.2))
        stem(pts, 0.0045, 0.002, rgb('#8C9468'), 4)
        for k in range(22):
            o, b = along(pts, 0.2 + 0.7 * k / 22)
            leaf(o, way(b + rnd.uniform(-0.7, 0.7), rnd.uniform(0, 0.5)), rnd.uniform(0.045, 0.07), 0.006, rgb('#7C8A58'), rgb('#AAB57E'), 'needle')
        o, b = along(pts, 1)
        for k in range(46):
            leaf(add(o, [rnd.gauss(0, 0.022), rnd.gauss(0, 0.013), rnd.uniform(0, 0.03)]), way(rnd.gauss(0, 0.9), rnd.uniform(0.1, 0.9)), 0.022, 0.008, rgb('#B98A1E'), rgb('#F6D24A'), 'petal')


def flower(o, petals, length, wide, root, tip, look=0.5, shape='petal', turn=0.0, curl=0.2, heart=None, size=0.006):
    """Венчик, повёрнутый к нам на look: 1 — прямо в лицо, 0 — сбоку."""
    for k in range(petals):
        a = turn + k * 2 * math.pi / petals
        d = [math.cos(a), math.sin(a) * (0.35 + 0.65 * look) + (1 - look) * 0.9, 0.25 + 0.3 * math.sin(a)]
        leaf(o, d, length * rnd.uniform(0.92, 1.06), wide, root, tip, shape, 0, curl)
    if heart:
        for k in range(14):
            leaf(add(o, [0, 0, 0.012]), way(rnd.uniform(-3.1, 3.1), rnd.uniform(0.3, 1.4)), size * 2, size * 0.7, heart, heart, 'oval')


def ferny(o, a, size, dark, light):
    pts = line(o, a, size, rnd.uniform(-0.6, 0.6))
    stem(pts, 0.0022, 0.001, light, 3)
    for k in range(13):
        p, b = along(pts, 0.25 + 0.75 * k / 13)
        for s in (-1, 1):
            leaf(p, way(b + s * 0.7, rnd.uniform(0, 0.4)), size * 0.2 * (1.25 - k / 13), 0.006, dark, light, 'needle')


def poppy():
    for i in range(24):
        ferny(add(base(0.5 + rnd.uniform(-0.06, 0.06)), [0, 0, -0.05]), rnd.uniform(-1.25, 1.25), rnd.uniform(0.22, 0.42), rgb('#5F7A62'), rgb('#A3B89A'))
    for i, a in enumerate((-0.55, -0.32, -0.12, 0.08, 0.27, 0.5, 0.0)):
        L = (0.62, 0.74, 0.58, 0.84, 0.66, 0.6, 0.44)[i]
        pts = line(base(0.5 + a * 0.1), a * 0.8, L, a * 0.5)
        stem(pts, 0.0035, 0.0028, rgb('#8FA47C'), 5)
        o, _ = along(pts, 1)
        if i == 6:
            leaf(o, way(0.1, 0), 0.075, 0.022, rgb('#D9701A'), rgb('#F39A2A'), 'lance')
            continue
        flower(add(o, [0, 0, 0.05]), 4, 0.086, 0.1, rgb('#D95F10'), rgb('#FFA425'), (0.9, 0.35, 0.7, 0.55, 0.3, 0.95)[i], turn=rnd.random(), heart=rgb('#F7C64A'))


def lupine():
    for i in range(15):
        a = rnd.uniform(-1.2, 1.2)
        pts = line(add(base(0.5 + rnd.uniform(-0.05, 0.05)), [0, 0, -0.04]), a, rnd.uniform(0.16, 0.38), -a * 0.3)
        stem(pts, 0.003, 0.0025, rgb('#7C8F60'), 4)
        o, _ = along(pts, 1)
        for k in range(8):
            leaf(o, way(k * 0.785 + 0.2, 0.3), rnd.uniform(0.06, 0.085), 0.02, rgb('#567046'), rgb('#9DB07E'), 'lance')
    for a, L in ((-0.3, 0.72), (0.02, 0.94), (0.26, 0.8), (-0.12, 0.62)):
        pts = line(base(0.5 + a * 0.12), a, L, -a * 0.6, 10)
        stem(pts, 0.0045, 0.002, rgb('#7C8F60'), 5)
        for k in range(21):
            t = 0.42 + 0.57 * k / 21
            o, b = along(pts, t)
            size = 0.036 * (1.12 - (t - 0.42) * 1.3)
            for q in range(6):
                d = way(b + (q - 2.5) * 0.62, rnd.uniform(-0.1, 0.9))
                leaf(add(o, d, size * 0.25), d, size, size * 0.62, rgb('#4C3E9C'), rgb('#8C86DC') if rnd.random() > 0.3 else rgb('#D9D0F0'), 'round', rnd.uniform(-0.5, 0.5), 0.3)


def yarrow():
    for i in range(20):
        ferny(add(base(0.5 + rnd.uniform(-0.05, 0.05)), [0, 0, -0.05]), rnd.uniform(-1.2, 1.2), rnd.uniform(0.25, 0.5), rgb('#5A7048'), rgb('#9DB07C'))
    for a, L in ((-0.34, 0.66), (-0.1, 0.86), (0.2, 0.76), (0.42, 0.56)):
        pts = line(base(0.5 + a * 0.1), a, L * 0.86, -a * 0.5)
        stem(pts, 0.0045, 0.0035, rgb('#8C9A70'), 5)
        o, b = along(pts, 1)
        for k in range(15):
            x = (k - 7) / 7
            p = add(o, [x * 0.115, 0.075 - abs(x) * 0.02 + rnd.uniform(-0.008, 0.008), rnd.uniform(0, 0.05)])
            stem([o, [(u + v) / 2 for u, v in zip(o, p)], p], 0.0018, 0.0012, rgb('#8C9A70'), 3)
            for q in range(7):
                flower(add(p, [rnd.uniform(-0.016, 0.016), rnd.uniform(-0.01, 0.01), 0.02]), 5, 0.011, 0.01, rgb('#E8E2CE'), rgb('#FFFCF2'), 0.5, 'round', rnd.random(), 0, rgb('#D8C06A'), 0.002)


def paintbrush():
    for a, L in ((-0.42, 0.56), (-0.2, 0.78), (0.0, 0.92), (0.2, 0.72), (0.4, 0.6), (-0.05, 0.5)):
        pts = line(base(0.5 + a * 0.14), a * 0.8, L, -a * 0.3)
        stem(pts, 0.005, 0.003, rgb('#7E6A4A'), 5)
        for k in range(20):
            o, b = along(pts, 0.1 + 0.55 * k / 20)
            leaf(o, way(b + (1 if k % 2 else -1) * rnd.uniform(0.4, 0.8), rnd.uniform(0, 0.4)), 0.075, 0.011, rgb('#63764A'), rgb('#9AA76C'), 'lance')
        for k in range(44):
            o, b = along(pts, 0.64 + 0.35 * k / 44)
            leaf(o, way(b + rnd.uniform(-0.85, 0.85), rnd.uniform(-0.1, 0.7)), rnd.uniform(0.05, 0.075), 0.015, rgb('#A82A18'), rgb('#F0562E') if k % 4 else rgb('#F7A24C'), 'petal')


def clarkia():
    for i, (a, L) in enumerate(((-0.5, 0.6), (-0.28, 0.78), (-0.08, 0.64), (0.1, 0.9), (0.3, 0.7), (0.5, 0.54))):
        pts = line(base(0.5 + a * 0.12), a * 0.85, L, a * 0.2)
        stem(pts, 0.0038, 0.0025, rgb('#9A7A5A'), 5)
        for k in range(12):
            o, b = along(pts, 0.1 + 0.8 * k / 12)
            leaf(o, way(b + (1 if k % 2 else -1) * 0.6, 0.2), 0.07, 0.01, rgb('#6A8050'), rgb('#A0B076'), 'lance')
        for t, k in ((1, 1.0), (0.78, 0.8)):
            o, _ = along(pts, t)
            flower(add(o, [0, 0, 0.06]), 4, 0.07 * k, 0.082 * k, rgb('#A83268'), rgb('#F3A6C4'), (0.9, 0.5, 0.75, 0.6, 0.4, 0.9)[i], turn=rnd.random(), heart=rgb('#F2E6C0'), size=0.004)


def dry_grass():
    for i in range(95):
        a = rnd.gauss(0, 0.34)
        L = rnd.uniform(0.4, 0.95)
        pts = line(add(base(0.5 + rnd.uniform(-0.08, 0.08)), [0, 0, rnd.uniform(-0.1, 0.1)]), a * 0.6, L, a * 1.3, 7)
        for k in range(len(pts) - 1):
            leaf(pts[k], add(pts[k + 1], pts[k], -1), L / 6, 0.008 * (1.1 - k / 8), mix(rgb('#8E8448'), rgb('#CDB36E'), k / 7), mix(rgb('#9A8C4C'), rgb('#DCC486'), k / 6), 'needle')
        if i % 3 == 0:
            for k in range(16):
                o, b = along(pts, 0.78 + 0.22 * k / 16)
                leaf(o, way(b + rnd.uniform(-0.5, 0.5), 0.3), 0.03, 0.008, rgb('#B3935A'), rgb('#EAD6A0'), 'lance')


def datura():
    for i in range(19):
        a = rnd.uniform(-1.35, 1.35)
        pts = line(add(base(0.5 + rnd.uniform(-0.05, 0.05)), [0, 0, rnd.uniform(-0.1, 0)]), a, rnd.uniform(0.2, 0.55), -a * 0.2)
        stem(pts, 0.006, 0.003, rgb('#7C7A62'), 5)
        o, b = along(pts, 1)
        leaf(add(o, [0, 0, rnd.uniform(0, 0.06)]), way(b + rnd.uniform(-0.5, 0.5), 0.35), rnd.uniform(0.17, 0.25), rnd.uniform(0.11, 0.15), rgb('#4E6848'), rgb('#8DA078'), 'heart', rnd.uniform(-0.5, 0.5), -0.2)
    for x, y, look in ((0.3, 0.52, 0.9), (0.62, 0.68, 0.7), (0.5, 0.36, 0.95), (0.76, 0.42, 0.6)):
        o = [at[0] + x, at[1] + y, 0.14]
        stem([add(o, [0, -0.13, -0.06]), add(o, [0, -0.05, -0.02]), o], 0.01, 0.022, rgb('#C9CDA8'), 8)
        flower(o, 5, 0.085, 0.105, rgb('#DCD8C4'), rgb('#FFFDF6'), look, 'petal', 0.3, 0.1, rgb('#E7E2B4'), 0.005)


def monardella():
    for a, L in ((-0.5, 0.56), (-0.3, 0.74), (-0.08, 0.86), (0.12, 0.7), (0.32, 0.8), (0.52, 0.58), (0.0, 0.5)):
        pts = line(base(0.5 + a * 0.12), a * 0.85, L, a * 0.15)
        stem(pts, 0.0045, 0.003, rgb('#8A6A58'), 5)
        for k in range(16):
            o, b = along(pts, 0.1 + 0.8 * k / 16)
            leaf(o, way(b + (1 if k % 2 else -1) * 0.95, 0.3), 0.062, 0.027, rgb('#587048'), rgb('#9DB486'), 'oval')
        o, _ = along(pts, 1)
        for k in range(75):
            leaf(add(o, [0, 0, 0.03]), way(rnd.uniform(-2.0, 2.0), rnd.uniform(0, 1.2)), rnd.uniform(0.035, 0.058), 0.007, rgb('#7C4C94'), rgb('#D6A4E0'), 'petal')


def scene():
    for i, name in enumerate(CELLS):
        at[0], at[1] = i % 4, 3 - i // 4
        first = len(V)
        globals()[name]()
        # Растение целиком помещается в клетку и не залезает на соседнюю.
        wide = max(abs(p[0] - at[0] - 0.5) for p in V[first:])
        tall = max(p[1] for p in V[first:]) - at[1]
        kx, ky = min(1, 0.485 / wide), min(1, 0.985 / tall)
        for p in V[first:]:
            p[0] = at[0] + 0.5 + (p[0] - at[0] - 0.5) * kx
            p[1] = at[1] + max(0.002, (p[1] - at[1]) * ky)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    me = bpy.data.meshes.new('sprigs')
    me.from_pydata(V, [], F)
    layer = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    layer.data.foreach_set('color', np.array([c + [1] for c in C], np.float32).ravel())
    me.polygons.foreach_set('use_smooth', np.ones(len(F), bool))
    o = bpy.data.objects.new('sprigs', me)
    s = bpy.context.scene
    s.collection.objects.link(o)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    cam.data.type, cam.data.ortho_scale = 'ORTHO', 4
    cam.location = (2, 2, 5)
    s.collection.objects.link(cam)
    s.camera = cam
    s.render.engine = 'CYCLES'
    s.cycles.samples, s.cycles.use_denoising = 24, False
    s.render.resolution_x = s.render.resolution_y = SIZE
    s.render.film_transparent = True
    s.render.image_settings.file_format, s.render.image_settings.color_mode, s.render.image_settings.color_depth = 'OPEN_EXR', 'RGBA', '16'
    mat = bpy.data.materials.new('m')
    mat.use_nodes = True
    me.materials.append(mat)
    t = mat.node_tree
    t.nodes.clear()
    out, glow = t.nodes.new('ShaderNodeOutputMaterial'), t.nodes.new('ShaderNodeEmission')
    t.links.new(glow.outputs[0], out.inputs[0])
    col, ao, mul = t.nodes.new('ShaderNodeVertexColor'), t.nodes.new('ShaderNodeAmbientOcclusion'), t.nodes.new('ShaderNodeMixRGB')
    col.layer_name, ao.samples, mul.blend_type = 'Col', 6, 'MULTIPLY'
    ao.inputs['Distance'].default_value, mul.inputs[0].default_value = 0.09, 0.75
    t.links.new(col.outputs[0], mul.inputs[1])
    t.links.new(ao.outputs['Color'], mul.inputs[2])
    t.links.new(mul.outputs[0], glow.inputs[0])
    return s, t, glow


def shot(s, name):
    path = str(Path(bpy.app.tempdir) / (name + '.exr'))
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path)
    im.colorspace_settings.name = 'Non-Color'
    px = np.empty(SIZE * SIZE * 4, np.float32)
    im.pixels.foreach_get(px)
    return px.reshape(SIZE, SIZE, 4)


def grown(px):
    """Цвет продолжается за край листа, чтобы вдали не было тёмной каймы."""
    a = px[..., 3:4]
    c = px[..., :3] / np.maximum(a, 1e-3)
    known = (a > 0.3).astype(np.float32)
    c = c * known
    for step in (1, 1, 2, 2, 4, 4, 8, 8, 16):
        total, weight = c * known, known.copy()
        for axis in (0, 1):
            for z in (-step, step):
                total += np.roll(c * known, z, axis)
                weight += np.roll(known, z, axis)
        c = np.where(known > 0, c, total / np.maximum(weight, 1))
        known = np.where(known > 0, known, (weight > 0).astype(np.float32))
    return c, a


def write(px, name):
    h, w = px.shape[:2]
    im = bpy.data.images.new(name, w, h, alpha=px.shape[2] == 4)
    im.colorspace_settings.name = 'Non-Color'
    im.alpha_mode = 'CHANNEL_PACKED'
    if px.shape[2] == 3:
        px = np.concatenate([px, np.ones((h, w, 1), np.float32)], 2)
    im.pixels.foreach_set(np.clip(px, 0, 1).astype(np.float32).ravel())
    im.file_format = 'PNG'
    im.save(filepath=str(PHOTO / name))


def ripples(n=512):
    """Бесшовная рябь: сумма волн разной длины."""
    r = np.random.default_rng(5)
    f = np.fft.fftfreq(n) * n
    k = np.hypot(*np.meshgrid(f, f))
    k[0, 0] = 1
    wave = np.fft.ifft2(np.fft.fft2(r.normal(size=(n, n))) * np.where((k > 2.5) & (k < 70), k ** -1.75, 0)).real
    wave = np.abs(wave / wave.std())  # острые гребни, плавные впадины
    wave = 1 - np.minimum(wave, 2.5) / 2.5
    soft = np.fft.ifft2(np.fft.fft2(wave) * np.exp(-(k / 75) ** 2)).real
    dx, dy = (np.roll(soft, 1, 1) - np.roll(soft, -1, 1)) * 9, (np.roll(soft, 1, 0) - np.roll(soft, -1, 0)) * 9
    size = np.sqrt(dx * dx + dy * dy + 1)
    write(np.dstack([dx / size * 0.5 + 0.5, dy / size * 0.5 + 0.5, soft]).astype(np.float32), 'Ripples_bumps.png')


if __name__ == '__main__':
    ripples()
    s, t, glow = scene()
    c, a = grown(shot(s, 'colour'))
    srgb = np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - 0.055)
    write(np.concatenate([srgb, a], 2), 'Sprigs.png')
    print('SPRIGS', len(F), 'faces')
