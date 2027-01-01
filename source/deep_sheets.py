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


def weave(name, h, tone, steep):
    """Плетение вблизи: серая картинка нитей и её наклон. Цвет даёт сама одежда. Среднюю яркость пишем в means.txt."""
    g = np.clip(0.5 + tone, 0.05, 0.95)
    write(name, np.stack([g, g, g, np.ones_like(g)], -1))
    sx, sy = ((np.roll(h, 1, k) - np.roll(h, -1, k)) * steep for k in (1, 0))
    long = np.sqrt(sx ** 2 + sy ** 2 + 1)
    write(name + '_bumps', np.stack([sx / long * 0.5 + 0.5, sy / long * 0.5 + 0.5, 0.5 / long + 0.5, np.ones_like(g)], -1))
    mean = float(np.mean(((g + 0.055) / 1.055) ** 2.4))
    path = OUT / 'means.txt'
    lines = [s for s in path.read_text().splitlines() if s.split()[0] != name] + [f'{name} ' + ' '.join([f'{mean:.4f}'] * 3)]
    path.write_text('\n'.join(lines) + '\n')


def plain(threads, slub, seed):
    """Простое плетение: нить над нитью. Нити разной толщины, как у домашней ткани."""
    u = (X + noise(seed, 1, 6) * 0.0006) * threads
    v = (Y + noise(seed + 1, 1, 6) * 0.0006) * threads
    over = (np.floor(u) + np.floor(v)) % 2
    a, b = np.abs(np.sin(np.pi * u)), np.abs(np.sin(np.pi * v))
    h = np.where(over > 0, a * (0.55 + 0.45 * b), b * (0.55 + 0.45 * a))
    along = np.where(over > 0, noise(seed + 2, 20, threads, 0.06), noise(seed + 3, 20, threads, 16))  # утолщения идут вдоль своей нити
    return h, (h - h.mean()) * 0.26 + along * slub


def cotton():
    h, tone = plain(128, 0.014, 101)
    weave('Cotton', h, tone, 0.7)


def duck():
    """Парусина: толстые нити, заметные утолщения."""
    h, tone = plain(80, 0.07, 111)
    weave('Duck', h, tone, 1.0)


def goose():
    """Кожа ощипанной птицы и мясо вблизи: бугорки от перьев, тонкие волокна."""
    bumps = np.clip(noise(171, 34, 60) - 0.9, 0, None)
    grain = noise(172, 60, 260, 3) * 0.12 + noise(173, 8, 30) * 0.2
    weave('Goose', bumps * 1.1 + grain, bumps * 0.06 + grain * 0.16 - np.clip(noise(174, 40, 80) - 2.4, 0, 1) * 0.3, 1.1)


def wool():
    """Сукно: косое плетение почти скрыто ворсом, среди волокон светлые и тёмные."""
    twill = np.sin(2 * np.pi * (X * 96 + Y * 96 + noise(121, 2, 8) * 0.12))
    fuzz = noise(122, 60, 260, 2.5, 0.5) + noise(123, 60, 260, 2.5, -0.9)
    weave('Wool', twill * 0.12 + fuzz * 0.16, twill * 0.03 + fuzz * 0.05 + np.clip(noise(124, 50, 160) - 1.9, 0, 1) * 0.16, 0.5)


def easy():
    """Чистая ношеная одежда: широкие пологие волны. Заломов нет."""
    deep('DeepSoft', noise(131, 1, 4) * 0.8 + noise(132, 2, 6, 3, 0.4) * 0.35, even(noise(133, 1, 5)), 7, 0.25, (20, 50))


def prints():
    """Рисунки для платьев, маска в зелёном: цветочки, клетка, полоска."""
    rng = np.random.default_rng(141)
    mask = np.zeros((N, N))
    cells = 6
    for cy in range(cells):
        for cx in range(cells):
            x0, y0 = (cx + 0.5 + 0.5 * (cy % 2) + rng.uniform(-0.08, 0.08)) / cells, (cy + 0.5 + rng.uniform(-0.08, 0.08)) / cells
            dx, dy = (X - x0 + 0.5) % 1 - 0.5, (Y - y0 + 0.5) % 1 - 0.5
            turn = rng.uniform(0, 6.28)
            dx, dy = (dx * np.cos(turn) + dy * np.sin(turn)) * cells, (-dx * np.sin(turn) + dy * np.cos(turn)) * cells
            r, a = np.hypot(dx, dy), np.arctan2(dy, dx)
            petal = 0.13 * (0.62 + 0.38 * np.cos(a * 5))
            flower = np.clip((petal - r) * 60, 0, 1) * np.clip((r - 0.03) * 90, 0, 1)
            stem = np.clip((0.012 - np.abs(dx - 0.25 * (dy + 0.1) ** 2)) * 130, 0, 1) * ((dy < -0.1) & (dy > -0.34))
            leaf = np.clip((0.05 - np.hypot((dx - 0.07) * 0.6, (dy + 0.24) * 1.5)) * 60, 0, 1)
            mask = np.maximum(mask, np.maximum(flower, np.maximum(stem, leaf) * 0.7))
    band = lambda t, n: np.clip((np.sin(2 * np.pi * t * n)) * 9 + 0.5, 0, 1)
    thin = lambda t, n, w: np.clip((w - np.abs((t * n) % 1 - 0.5)) * 60, 0, 1)
    thread = 0.5 + plain(256, 0.03, 142)[1] * 0.5
    for name, m in (('PrintFlowers', mask * 0.8), ('PrintCheck', (band(X, 16) + band(Y, 16)) * 0.33), ('PrintStripe', np.maximum(thin(Y, 16, 0.1) * 0.62, thin(Y + 0.012, 16, 0.02) * 0.5))):
        write(name, np.stack([thread, m, m * 0, m * 0 + 1], -1))


def meat():
    """Сырое мясо: красные волокна, в зелёном — прожилки жира разной толщины."""
    wave = warp(noise(181, 3, 9, 2.2), noise(182, 2, 5) * 22, noise(183, 2, 5) * 22)
    thick = line(wave, 0.1) * np.clip(noise(184, 1, 4) * 0.8 + 0.5, 0, 1)
    thin = line(warp(noise(185, 9, 26, 2), noise(182, 2, 5) * 14, noise(183, 2, 5) * 14), 0.1) * np.clip(noise(186, 2, 6) * 0.9 + 0.2, 0, 1)
    fibre = 0.5 + noise(187, 12, 120, 9) * 0.1 + noise(188, 2, 8) * 0.12
    m = np.clip(np.maximum(thick, thin * 0.75), 0, 1)
    write('PrintMeat', np.stack([np.clip(fibre, 0.1, 0.95), m * 0.85, m * 0, m * 0 + 1], -1))


def hide():
    """Выделанная шкура: пятна, жилки, складки у краёв, царапины."""
    veins = line(warp(noise(40, 3, 9), noise(41, 2, 6) * 20, noise(42, 2, 6) * 20), 0.07)
    h = noise(43, 1, 5) * 0.35 + veins * 0.35 + line(noise(44, 10, 26, 2.5, 0.5), 0.12) * 0.28 + noise(45, 40, 170) * 0.09
    scar = line(noise(46, 2, 5, 5, 0.9), 0.025) * (noise(47, 2, 6) > 0.9)
    deep('DeepHide', h - scar * 0.5, even(noise(48, 1, 5) + noise(49, 6, 40) * 0.6 + veins * 0.5), 7, 0.85)


def boot():
    """Кожа сапог: мелкие поры, поперечные заломы у щиколотки, вытертые гребни, царапины."""
    grain = line(warp(noise(151, 50, 110), noise(152, 10, 40) * 3, noise(153, 10, 40) * 3), 0.16)
    crease = line(warp(noise(154, 4, 13, 4), noise(155, 2, 8) * 8, noise(156, 2, 8) * 8), 0.07) * np.clip(noise(157, 1, 5) + 0.7, 0, 1)
    scar = line(noise(158, 3, 9, 7, 0.7), 0.02) * (noise(159, 2, 8) > 0.8)
    ridge = soft(crease, 7) * 1.6 - crease
    h = -grain * 0.16 + ridge * 0.5 - scar * 0.35 + noise(160, 2, 9) * 0.12
    deep('DeepBoot', h, even(ridge * 1.3 + noise(161, 2, 9) * 0.7 + noise(162, 20, 90) * 0.35), 7, 1.3, (3, 9))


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


for make in (hide, boot, paint, moss, coat, kerchief, cotton, duck, wool, goose, meat, easy, prints):
    if len(sys.argv) < 2 or '--' not in sys.argv or make.__name__ in sys.argv:
        make()
