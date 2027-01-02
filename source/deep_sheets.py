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


def rock(seed, turn=0):
    """Зерно настоящего камня со снимка rock_face_03 (Poly Haven, CC0): только светлота, без цвета."""
    im = bpy.data.images.load(str(OUT.parents[2] / '.work/polyhaven/rock_face_03/Diffuse.jpg'), check_existing=True)
    im.colorspace_settings.name = 'Non-Color'
    w, h = im.size
    a = np.empty(w * h * 4, np.float32)
    im.pixels.foreach_get(a)
    a = a.reshape(h, w, 4)[..., :3].mean(-1)
    a = np.rot90(a[:min(w, h), :min(w, h)], turn)
    k = len(a) // N
    a = a[:N * k, :N * k].reshape(N, k, N, k).mean((1, 3)) if k > 1 else a[:N, :N]
    a = np.roll(a, seed * 211 % N, 0)
    return (a - soft(a, 60)) / (a.std() + 1e-9)


def stones(seed, many, squash=1.0, lloyd=2, odd=0.0):
    """Бесшовная россыпь камней: для каждой точки номер камня, расстояние до шва и место внутри камня."""
    rng = np.random.default_rng(seed)
    pts = rng.random((many, 2))
    gy, gx = np.mgrid[0:96, 0:96] / 96
    far = lambda px, py: np.hypot((px[..., None] - pts[:, 0] + 0.5) % 1 - 0.5, ((py[..., None] - pts[:, 1] + 0.5) % 1 - 0.5) * squash)
    for _ in range(lloyd):  # камни расходятся, чтобы не было совсем узких
        who = far(gx, gy).argmin(-1)
        for i in range(many):
            m = who == i
            if m.any():
                dx, dy = (gx[m] - pts[i, 0] + 0.5) % 1 - 0.5, (gy[m] - pts[i, 1] + 0.5) % 1 - 0.5
                pts[i] = (pts[i] + [dx.mean(), dy.mean()]) % 1
    grow = rng.random(many) ** 2 * odd / np.sqrt(many)  # одни камни крупнее соседей
    wx, wy = X + noise(seed + 1, 3, 12) * 0.0035, Y + noise(seed + 2, 3, 12) * 0.0035  # края неровные, колотые
    who, edge = np.zeros((N, N), int), np.zeros((N, N))
    for row in range(0, N, 32):
        d = far(wx[row:row + 32], wy[row:row + 32]) - grow
        two = np.argpartition(d, 1, -1)[..., :2]
        a, b = (np.take_along_axis(d, two[..., i:i + 1], -1)[..., 0] for i in (0, 1))
        who[row:row + 32] = np.where(a < b, two[..., 0], two[..., 1])
        edge[row:row + 32] = np.abs(b - a)
    return who, edge, pts, rng


def cobble():
    """Камни под ногами на базаре: плоские, стёртые, разной величины. Синий — светлота камня, прозрачность — высота, в швах ноль."""
    who, edge, pts, rng = stones(301, 120, 1.2, 1, 0.9)
    many = len(pts)
    size = np.bincount(who.ravel(), minlength=many) / N / N * many
    body = soft((edge > 0.011 + 0.012 * rng.random(many)[who]) * 1.0, 8)  # углы стёрты сапогами и колёсами
    body += noise(313, 20, 70) * 0.02
    up = np.clip((body - 0.50) / 0.26, 0, 1)
    up = up * up * (3 - 2 * up)
    lift = rng.random(many) * 0.5 + 0.5 * np.clip(size, 0.4, 1.3) / 1.3
    dx, dy = (X - pts[who, 0] + 0.5) % 1 - 0.5, (Y - pts[who, 1] + 0.5) % 1 - 0.5
    a, b = rng.normal(0, 1, many), rng.normal(0, 1, many)
    grain = rock(1) * 0.6 + rock(5, 1) * 0.4
    chips = np.clip(noise(310, 10, 40), 0.9, 3) - 0.9
    h = up * (0.35 + 0.65 * lift[who] + (dx * a[who] + dy * b[who]) * 1.6 - chips * 0.10) + grain * 0.022 * up + noise(311, 40, 200) * 0.012
    sx, sy = ((np.roll(h, 1, k) - np.roll(h, -1, k)) * 9 for k in (1, 0))
    tone = 0.30 * (1 - up) + up * (0.66 + 0.26 * (rng.random(many)[who] - 0.5)) * (1 + 0.11 * grain + 0.06 * noise(312, 2, 9))
    write('DeepCobble', np.stack([np.tanh(sx) * 0.5 + 0.5, np.tanh(sy) * 0.5 + 0.5, tone, np.clip(h * 0.8, 0, 1)], -1))


def gravel():
    """Щебень под шпалами: острые камни 3–7 см в три слоя, верхние лежат на нижних."""
    h, tone = np.zeros((N, N)), np.full((N, N), 0.3)
    for n, (many, base) in enumerate(((1500, 0.0), (900, 0.28), (420, 0.55))):
        who, edge, pts, rng = stones(330 + n * 7, many, 1, 1)
        k = 1 / np.sqrt(many)
        here = rng.random(many) < (1, 0.62, 0.34)[n]
        dx, dy = ((X - pts[who, 0] + 0.5) % 1 - 0.5) / k, ((Y - pts[who, 1] + 0.5) % 1 - 0.5) / k
        a, b = rng.normal(0, 0.28, many), rng.normal(0, 0.28, many)
        body = np.clip((edge / k - 0.10) / 0.22, 0, 1) * 0.32 + base + dx * a[who] * 0.5 + dy * b[who] * 0.5 + rng.random(many)[who] * 0.12
        top = here[who] & (edge / k > 0.10) & (body > h)
        h = np.where(top, body, h)
        tone = np.where(top, 0.36 + 0.42 * rng.random(many)[who], tone * (0.8 if n else 1))
    g = np.clip(tone * (1 + 0.16 * rock(3)), 0.05, 0.98)
    sx, sy = ((np.roll(h, 1, k) - np.roll(h, -1, k)) * 5 for k in (1, 0))
    shade = 1 - np.clip(np.clip(soft(h, 7) - h, 0, None) * 2.6, 0, 0.75)
    write('DeepGravel', np.stack([np.tanh(sx) * 0.5 + 0.5, np.tanh(sy) * 0.5 + 0.5, shade * (0.45 + 0.9 * g), g], -1))


def sail():
    """Парусина, которая годами висит на улице: мелкие заломы, узелки пряжи, высохшие потёки с тёмной каймой."""
    way = (X + noise(361, 1, 3) * 0.004, Y + noise(362, 1, 3) * 0.004)
    crease = sum(np.exp(-np.abs((way[k] - at + 0.5) % 1 - 0.5) / 0.006) * m for k, at, m in ((0, 0.13, 1), (0, 0.63, 0.7), (1, 0.31, 0.9), (1, 0.82, 0.6)))
    crumple = soft(np.abs(noise(370, 1, 7, 3.2, 0.25)), 3) * 0.5 + soft(np.abs(noise(371, 2, 12, 4, 1.5)), 2) * 0.25
    yarn = np.clip(noise(372, 60, 400, 0.05), 1.1, 4) * 0.10 + np.clip(noise(373, 60, 400, 20), 1.1, 4) * 0.10
    h = crease * 0.35 * (0.6 + 0.3 * noise(363, 2, 9)) + crumple * 0.7 + yarn * 0.6
    water = noise(374, 1, 5) + noise(375, 5, 26) * 0.22
    ring = np.clip(line(water - 0.75, 0.07) * 0.7 + (water > 0.75) * 0.22 + line(water - 1.5, 0.05) * 0.5, 0, 1)
    deep('DeepSail', h, np.clip(0.42 + 0.5 * ring + yarn * 0.5 + 0.05 * noise(376, 20, 160), 0, 1), 3.2, 2.2, (3, 12))


def pelt():
    """Летняя шерсть лошади: короткий волос ровной прядью, без крупных пятен. Зелёный — едва заметные яблоки."""
    a = noise(380, 26, 260, 7) * 0.62 + noise(381, 60, 420, 9, 0.12) * 0.38
    dots = soft((noise(382, 9, 15) > 1.0) * 1.0, 9)
    write('Coat', np.stack([np.clip(0.5 + a * 0.13, 0, 1), np.clip(0.42 + dots * 0.22 + noise(383, 1, 4) * 0.05, 0, 1), np.full((N, N), 0.5), np.ones((N, N))], -1))


def skin():
    """Лицо поверх снимка кожи, развёртка людей MakeHuman: красный — кровь под кожей (щёки, нос, уши), зелёный — щетина по волоску,
    синий — тень во впадинах, прозрачность — загар, веснушки и пыль. Поры лежат отдельным бесшовным листом."""
    def ball(x, y, rx, ry, hard=1.0):
        return np.exp(-(((X - x) / rx) ** 2 + ((Y - y) / ry) ** 2) * hard)
    mid = 0.4835  # строки листа идут снизу вверх
    d = np.abs(Y - mid) + noise(401, 1, 5) * 0.0012
    wave = noise(402, 3, 20) * 0.18
    def two(x, off, rx, ry):
        return ball(x, mid - off, rx, ry) + ball(x, mid + off, rx, ry)
    blood = two(0.872, 0.052, 0.022, 0.026) * 0.85 + ball(0.871, mid, 0.016, 0.017) * 0.95 + two(0.845, 0.141, 0.030, 0.024) * 0.9 + ball(0.936, mid, 0.012, 0.016) * 0.35 + two(0.846, 0.036, 0.007, 0.016) * 0.35
    lips = ball(0.910, mid, 0.0095, 0.024, 1.6)
    blood = np.clip(blood * (1 + wave) + lips * 0.5, 0, 1)
    # Щетина: бакенбарды от уха, челюсть, подбородок и усы. Вокруг губ и под глазами чисто.
    edge = 0.893 - 0.040 * np.clip((d - 0.03) / 0.09, 0, 1) ** 1.2
    zone = np.clip((X - edge) / 0.014, 0, 1) * np.clip((0.978 - X) / 0.022, 0, 1) * np.clip((0.142 - d) / 0.02, 0, 1)
    tash = np.clip((X - 0.886) / 0.005, 0, 1) * np.clip((0.903 - X) / 0.004, 0, 1) * np.clip((0.036 - d) / 0.008, 0, 1)
    zone = np.clip(np.maximum(zone, tash) - lips * 1.6, 0, 1)
    hairs = np.clip(noise(403, 130, 420, 2.2) * 0.55 + 0.42, 0, 1)
    stubble = zone * (0.42 + 0.58 * hairs) * np.clip(0.92 + noise(404, 4, 16) * 0.16, 0, 1)
    hollow = two(0.826, 0.034, 0.008, 0.019) * 0.55 + two(0.843, 0.018, 0.011, 0.007) * 0.45 + two(0.881, 0.018, 0.006, 0.005) * 0.7 + ball(0.9225, mid, 0.004, 0.017) * 0.55 + two(0.910, 0.027, 0.004, 0.004) * 0.6
    hollow += np.exp(-((X - 0.9100) / 0.0016) ** 2) * (d < 0.024) * 0.5 + two(0.900, 0.072, 0.022, 0.016) * 0.30 + np.clip((X - 0.965) / 0.02, 0, 1) * (d < 0.15) * 0.45
    spots = np.clip(soft((noise(405, 60, 130) > 2.0) * 1.0, 1.5) * 1.6, 0, 1) * (two(0.868, 0.045, 0.026, 0.035) + ball(0.865, mid, 0.02, 0.03))
    tan = np.clip((X - 0.800) / 0.03, 0, 1) * 0.30 * (d < 0.2) * (1 + noise(406, 2, 9) * 0.35)
    alpha = np.clip(spots * 0.75 + tan, 0, 1)
    here = (X > 0.66) & (Y > 0.13) & (Y < 0.84)
    keep = soft(here * 1.0, 4)[..., None]
    sheet = np.stack([blood, stubble, np.clip(hollow, 0, 1), alpha], -1) * keep
    write('DeepFace', np.clip(sheet, 0, 1))
    pits = np.clip(-noise(410, 50, 150), 0.6, 3) - 0.6
    creases = line(noise(411, 14, 60, 1.6), 0.10) * 0.5 + line(noise(412, 14, 60, 1.6, 1.2), 0.10) * 0.4
    deep('DeepPores', -(pits * 0.7 + creases), np.clip(0.5 + noise(413, 3, 20) * 0.15, 0, 1), 2.2, 1.0, (2, 6))


for make in (skin, hide, boot, paint, moss, kerchief, cotton, duck, wool, goose, meat, easy, prints, cobble, gravel, sail, pelt):
    if len(sys.argv) < 2 or '--' not in sys.argv or make.__name__ in sys.argv:
        make()
