"""Глубокие слои материалов: складки, шерсть, кожа, старая краска, мох, рисунок платка. Всё считается здесь, без чужих снимков.

blender -b --python source/deep_sheets.py
Кладёт в unity/Assets/Photo картинки Deep*.png: красный и зелёный — наклон, синий — свет в углублениях, прозрачность — маска (поровну от 0 до 1,
так что порог 0.3 закрывает ровно 30 % поверхности). Coat.png: красный — волос, зелёный — яблоки и пыль.
"""
import sys
from pathlib import Path

import bpy
import numpy as np

OUT = Path(__file__).resolve().parents[1] / 'unity/Assets/Photo'
N = 1024
fx = np.fft.fftfreq(N) * N
FX, FY = np.meshgrid(fx, fx)
Y, X = np.mgrid[0:N, 0:N] / N


def noise(seed, low, high, stretch=1.0, turn=0.0):
    """Бесшовный шум: от low до high волн на картинку. stretch > 1 тянет его вдоль x."""
    rng = np.random.default_rng(seed)
    c, s = np.cos(turn), np.sin(turn)
    u, v = FX * c + FY * s, -FX * s + FY * c
    f = np.hypot(u * stretch, v)
    band = np.exp(-(f / high) ** 4) * (1 - np.exp(-(f / max(low, 0.01)) ** 4))
    a = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) * band))
    return (a - a.mean()) / (a.std() + 1e-9)


def soft(a, size):
    return np.real(np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * size / N) ** 2 * (FX ** 2 + FY ** 2))))


def even(a):
    """Делает значения равномерными от 0 до 1."""
    r = np.empty(a.size, np.float64)
    r[np.argsort(a, axis=None)] = np.linspace(0, 1, a.size)
    return r.reshape(a.shape)


def line(a, wide):
    """Тонкие длинные линии там, где шум проходит через ноль."""
    return np.exp(-(a / wide) ** 2)


def warp(a, dx, dy):
    iy = (Y * N + dy).astype(int) % N
    ix = (X * N + dx).astype(int) % N
    return a[iy, ix]


def write(name, px):
    im = bpy.data.images.new(name, N, N, alpha=True)
    im.colorspace_settings.name = 'Non-Color'
    im.alpha_mode = 'CHANNEL_PACKED'
    im.pixels.foreach_set(np.clip(px, 0, 1).astype(np.float32).ravel())
    im.file_format = 'PNG'
    im.save(filepath=str(OUT / (name + '.png')))
    print('SHEET', name, np.round(px.reshape(-1, 4).mean(0), 3), np.round(px.reshape(-1, 4).std(0), 3))


def deep(name, h, mask, steep, dark, sizes=(4, 14)):
    """h — высота. steep — крутизна, dark — насколько темно в углублениях."""
    sx = (np.roll(h, 1, 1) - np.roll(h, -1, 1)) * steep
    sy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * steep
    hollow = sum(np.clip(soft(h, s) - h, 0, None) for s in sizes)
    px = np.stack([np.tanh(sx) * 0.5 + 0.5, np.tanh(sy) * 0.5 + 0.5, 1 - np.clip(hollow * dark, 0, 0.85), mask], -1)
    write(name, px)


def folds():
    """Ткань, которую носили: мягкие волны, заломы и мелкая помятость."""
    wave = noise(1, 1, 5)
    bend = noise(2, 1, 4) * 26, noise(3, 1, 4) * 26
    where = np.clip(noise(4, 1, 3) * 0.6 + 0.6, 0, 1)
    h = wave * 0.5
    for i, (turn, s) in enumerate(((0.3, 7), (1.3, 6), (-0.8, 6), (0.9, 8))):  # длинные заломы, не петли
        r = warp(noise(10 + i, 2, 9, s, turn), *bend)
        h += line(r, 0.34) * np.clip(noise(20 + i, 1, 4) * 0.8 + 0.1, 0, 1) * 0.8
    h += noise(30, 5, 16, 3, 0.6) * where * 0.09 + noise(31, 12, 40) * 0.035
    deep('DeepFolds', h, even(noise(5, 1, 4) + noise(6, 4, 30) * 0.5 - h * 0.35), 11, 0.75)


def hide():
    """Выделанная шкура: пятна, жилки, складки у краёв, царапины."""
    veins = line(warp(noise(40, 3, 9), noise(41, 2, 6) * 20, noise(42, 2, 6) * 20), 0.07)
    h = noise(43, 1, 5) * 0.35 + veins * 0.35 + line(noise(44, 10, 26, 2.5, 0.5), 0.12) * 0.28 + noise(45, 40, 170) * 0.09
    scar = line(noise(46, 2, 5, 5, 0.9), 0.025) * (noise(47, 2, 6) > 0.9)
    deep('DeepHide', h - scar * 0.5, even(noise(48, 1, 5) + noise(49, 6, 40) * 0.6 + veins * 0.5), 7, 0.85)


def paint():
    """Старая краска: трещины вдоль доски и поперёк, чешуйки. Волокно идёт вдоль x."""
    along = line(noise(60, 8, 40, 7), 0.09) * np.clip(noise(61, 1, 6) + 0.6, 0, 1)
    cells = line(warp(noise(62, 12, 42, 1.8), noise(63, 4, 12) * 5, noise(64, 4, 12) * 5), 0.11) * np.clip(noise(65, 1, 5) + 0.2, 0, 1)
    crack = np.clip(along + cells, 0, 1)
    wear = noise(66, 1, 6, 2.2) + noise(67, 7, 34, 3) * 0.8 + noise(68, 30, 160, 2.5) * 0.45 + crack * 0.5
    deep('DeepPaint', noise(69, 2, 12, 3) * 0.12 - crack * 0.55 + soft(crack, 5) * 0.5, even(wear), 7, 1.5, (3, 8))


def moss():
    """Мох, гниль и рыхлое дерево."""
    clumps = noise(70, 3, 12) + noise(71, 12, 50) * 0.7
    h = np.clip(clumps, 0, None) * 0.35 + noise(72, 50, 200) * 0.14
    deep('DeepMoss', h, even(noise(73, 1, 5) + clumps * 0.8), 6, 1.0, (3, 9))


def coat():
    """Шерсть лошади: волос к волосу, пряди, завитки, яблоки на крупе. Волос лежит вдоль x."""
    dx, dy = noise(80, 1, 4) * 16, noise(81, 1, 4) * 16
    fine = warp(noise(82, 60, 330, 9, 0.05), dx, dy)
    hair = warp(noise(83, 26, 130, 6, -0.06), dx, dy)
    tuft = warp(noise(84, 7, 30, 3), dx, dy)
    r = 0.5 + 0.085 * fine + 0.1 * hair + 0.085 * tuft
    g = even(noise(85, 5, 10) + noise(86, 1, 4) * 0.6 + noise(87, 20, 80) * 0.14)
    write('Coat', np.stack([r, g, r, np.ones_like(r)], -1))


def kerchief():
    """Набивной платок: зелёный канал — белый рисунок. Ромбы, огурцы из точек, горошек."""
    g = np.zeros((N, N))
    dots = []
    for a in range(4):
        for b in range(4):
            cx, cy = (a + 0.5 + (b % 2) * 0.5) / 4, (b + 0.5) / 4
            way = 1 if (a + b) % 2 else -1
            for t in np.linspace(0, 1, 26):  # завиток
                k = t * 2 * np.pi
                r = 0.062 * (1 - 0.42 * t)
                dots.append((cx + way * r * np.cos(k), cy + r * np.sin(k) * 1.25 + 0.02 * t, 0.0062 * (1 - 0.3 * t)))
            for t in range(6):
                k = t * np.pi / 3
                dots.append((cx + 0.02 * np.cos(k), cy + 0.02 * np.sin(k), 0.0065))
            dots.append((cx, cy, 0.009))
            for t in range(4):
                k = t * np.pi / 2 + np.pi / 4
                dots.append((cx + 0.125 + 0.018 * np.cos(k), cy + 0.018 * np.sin(k), 0.008))
    for cx, cy, r in dots:
        d = np.hypot((X - cx + 0.5) % 1 - 0.5, (Y - cy + 0.5) % 1 - 0.5)
        g = np.maximum(g, np.clip((r - d) * N / 1.5 + 0.5, 0, 1))
    g *= np.clip(0.78 + noise(90, 20, 120) * 0.16 + noise(91, 2, 8) * 0.14, 0, 1)
    step = 8  # нитки, одна над другой
    a, b = (X * N % step) / step * 2 - 1, (Y * N % step) / step * 2 - 1
    over = ((X * N // step + Y * N // step) % 2) == 0
    v = 0.5 + 0.13 * (np.where(over, 1 - a * a, 1 - b * b) - 0.6) + noise(92, 1, 9) * 0.05 + noise(93, 20, 120) * 0.03
    write('Kerchief', np.stack([v, g, v, np.ones_like(g)], -1))


for make in (folds, hide, paint, moss, coat, kerchief):
    if len(sys.argv) < 2 or '--' not in sys.argv or make.__name__ in sys.argv:
        make()
