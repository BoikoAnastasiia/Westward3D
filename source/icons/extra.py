"""Добавленные товары: самородки, золотой песок, свечи, лоскутное одеяло, венок."""
from kit import *
from kitbag import petal, spin


def nugget():
    """Три самородка и щепоть золотого песка."""
    m = metal('#B06A14', '#F8C044', 0.26, 2.2, 0, 0.6, 0.012, lit='#FFEFB0', ao=0.35, radius=0.03)
    for size, at, s, t in (((1.0, 0.72, 0.72), (-0.2, 0.25, 0.5), 12, (0, 8, 15)), ((0.5, 0.42, 0.38), (0.9, -0.3, 0.27), 7, (10, 0, 50)), ((0.38, 0.3, 0.27), (-0.85, -0.6, 0.19), 19, (0, 10, 100))):
        o = boulder(m, size, at, 9, s, 0.6, 0.9, 0.16 * size[0], 1.7 / size[0] ** 0.5, t, 6, 4); c = get(o); put(o, c - normals(o) * (0.05 * size[0] * np.clip(fbm(c / size[0], 3.4, 3, s), 0, 1))[:, None])
    r = np.random.default_rng(4); V, F = unit_ball(7, 5); D = []
    for _ in range(420): a, q = r.uniform(0, tau), r.random() ** 0.7; s = r.uniform(0.016, 0.045); D.append((V * s * r.uniform(0.6, 1.2, (len(V), 1)) + (0.2 + 0.62 * q * math.cos(a), -0.88 + 0.3 * q * math.sin(a), 0.14 * (1 - q) ** 1.5 * r.random() + 0.02), F))
    clump(D, m, 0.3); return 0, 26


def dust():
    """Развязанный кожаный мешочек на боку, из него высыпается золотой песок."""
    lt = Mat('pouch'); n = lt.noise(1.8, 6, 0.6); f = lt.voro(26, feature='SMOOTH_F1'); skin = lt.done(lt.ramp(n, (0.3, '#5A3218'), (0.5, '#94602F'), (0.72, '#C4905A')), 0.7, bump=((f, 0.006), (n, 0.03)), light=0.25, lit='#F0C890', ao=0.45, radius=0.03); k0 = mark()
    fold = lambda a, z, r: 1 + (0.085 * np.sin(a * 9 + 0.6 * np.sin(a * 2)) * np.exp(-((z - 1.3) / 0.3) ** 2) + 0.05 * np.sin(a * 9 + 1) * np.clip(z - 1.4, 0, 1)) + 0.04 * np.sin(a * 3 + z * 2)
    o = lathe([(0, 0), (0.45, 0.02), (0.74, 0.2), (0.82, 0.55), (0.7, 0.95), (0.48, 1.25), (0.46, 1.38), (0.6, 1.62), (0.7, 1.74), (0.66, 1.75), (0.55, 1.6), (0.4, 1.38), (0.42, 1.2)], skin, n=150, sides=180, shape=fold); warp(o, 0.05, 1.5, 3, 3)
    group(k0, place((-0.75, 0.35, 0.72), (0, 0, 0)) @ Matrix.Rotation(math.radians(-28), 4, 'Z') @ Matrix.Rotation(math.radians(98), 4, 'Y'))
    m = Mat('golddust'); g = m.noise(34, 3, 0.7); col = m.ramp(m.add(m.mul(g, 0.7), m.mul(m.noise(3, 4), 0.3)), (0.32, '#A86410'), (0.5, '#EDB036'), (0.68, '#FFE48E')); gd = m.done(col, 0.34, 0.85, ((g, 0.035),), light=0, ao=0.25, shade='#5A3A20')
    c = np.array((0.8, -0.5)); nr, na = 60, 140; R = np.linspace(0, 1, nr)[:, None]; A = np.linspace(0, tau, na, endpoint=False)[None]; e = 1 + 0.1 * np.sin(A * 3 + 1) + 0.05 * np.sin(A * 7); x = R * e * (0.95 * np.cos(A)); y = R * e * 0.68 * np.sin(A); z = 0.44 * (1 - R) ** 0.8 * (1 + 0.5 * R) * np.ones_like(A); q = -math.radians(28); o = sheet(np.stack([c[0] + x * math.cos(q) - y * math.sin(q) - 0.12, c[1] + x * math.sin(q) + y * math.cos(q) + 0.12, z], -1), gd, cv=True); warp(o, 0.035, 4, 3, 2)
    ball(gd, (0.24, -0.17, 0.5), (0.42, 0.36, 0.3), 5); r = np.random.default_rng(6); V, F = unit_ball(7, 5); D = []
    for _ in range(620): a, w = r.uniform(0, tau), r.random() ** 0.5 * 1.25; s = r.uniform(0.012, 0.04); h = 0.44 * max(0, 1 - w) ** 0.8 * (1 + 0.5 * w); D.append((V * s * r.uniform(0.6, 1.2, (len(V), 1)) + (c[0] - 0.12 + 0.95 * w * math.cos(a), c[1] + 0.12 + 0.68 * w * math.sin(a), h + 0.02), F))
    clump(D, metal('#C07C18', '#FFD060', 0.24, lit='#FFF0B4', ao=0.1), 0.3); th = plain('#2E160A', '#7A4A26', 0.7, 8, light=0.2); tube([(-0.35, -0.5, 0.1), (-0.5, -0.9, 0.04), (-0.15, -1.15, 0.04), (0.1, -0.98, 0.05), (-0.12, -0.82, 0.07), (-0.4, -1.12, 0.05), (-0.85, -1.02, 0.04)], 0.04, th, 10, 90, round=0.03); return 0, 30


def candles():
    """Три восковые свечи под бечёвкой, средняя горит."""
    m = Mat('wax'); n = m.noise(2, 5); z = m.xyz()[2]; col = m.ramp(n, (0.3, '#C88A34'), (0.7, '#EFC878')); g = m.mul(m.step(z, 1.1, 2.1), m.attr('lit')); wax = m.done(m.mix(m.mul(g, 0.5), col, '#FFE0A0'), 0.5, sss=0.35, sub='#FFA040', light=0.1, lit='#FFE8B8', ao=0.35, bump=((m.noise(9, 4), 0.01),), glow='#FFA040', glowp=m.mul(g, 0.45)); wick = plain('#1A100A', '#4A3424', 0.9, light=0)
    f = Mat('flame'); u = f.attr('u'); fl = f.done('#FFB040', 0.9, glow=f.ramp(u, (0, '#FF7A18'), (0.3, '#FFC850'), (0.7, '#FFF0B0'), (1, '#FFA830')), glowp=3.2, light=0, ao=0)
    for k, (x, y, h, a) in enumerate(((-0.37, 0.1, 1.95, -3), (0.37, 0.12, 1.7, 3), (0.0, -0.34, 2.25, 0))):
        k0 = mark(); R = 0.36; o = lathe([(0, 0), (R - 0.03, 0), (R, 0.04), (R, h * 0.5), (R * 0.95, h - 0.08), (R * 0.88, h), (R * 0.7, h + 0.01), (R * 0.45, h - 0.05), (0, h - 0.06)], wax, n=120, shape=lambda q, z, r: 1 + 0.02 * np.sin(q * 3 + k) + 0.012 * np.sin(z * 5 + q)); setattr_(o, 'lit', np.full(len(o.data.vertices), float(k == 2)))
        for i, (q, d) in enumerate(((3.9, 0.55), (4.6, 0.85), (5.5, 0.4))): q += k * 0.5; e = R * 0.95; tr = tube([(e * 0.85 * math.cos(q), e * 0.85 * math.sin(q), h), (e * math.cos(q), e * math.sin(q), h - 0.1), (R * 1.01 * math.cos(q), R * 1.01 * math.sin(q), h - d * 0.8)], [0.05, 0.05, 0.065], wax, 14, 24, round=0.05); setattr_(tr, 'lit', np.full(len(tr.data.vertices), float(k == 2)))
        tube([(0, 0, h - 0.1), (0.01, 0, h + 0.08), (0.05, 0, h + 0.2)], 0.022, wick, 8, 12)
        if k == 2: o = lathe([(0, 0), (0.07, 0.04), (0.125, 0.17), (0.1, 0.36), (0.045, 0.54), (0, 0.68)], fl, (0.03, 0, h + 0.08), n=50)
        group(k0, place((x, y, 0), (0, a, 0)))
    tw = plain('#7A5A30', '#D8BC84', 0.9, 20, 0.02, light=0, ao=0.15); a = np.linspace(0, tau, 40, endpoint=False); ring_ = np.array([max(((c[0] * math.cos(q) + c[1] * math.sin(q)) + 0.4) for c in ((-0.37, 0.1), (0.37, 0.12), (0, -0.34))) for q in a])
    for z in (0.78, 0.86, 0.94): p = np.c_[ring_ * np.cos(a), ring_ * np.sin(a), z + 0.015 * np.sin(a * 2 + z * 30)]; tube(spline(p, 120, True).tolist() + [p[0].tolist()], 0.042, tw, 10, smooth=False)
    c = (0.05, -0.78, 0.88); boulder(tw, (0.09, 0.07, 0.08), c, 4, 2, 0.8, 0.95, 0.02, sub=4)
    for s in (-1, 1): tube([c, (c[0] + s * 0.2, -0.84, 1.04), (c[0] + s * 0.34, -0.82, 0.9), (c[0] + s * 0.16, -0.84, 0.84), c], 0.03, tw, 8, 40); tube([c, (c[0] + s * 0.1, -0.84, 0.66), (c[0] + s * 0.17, -0.82, 0.42)], 0.03, tw, 8, 16)
    l = bpy.data.lights.new('fire', 'POINT'); l.energy, l.color, l.shadow_soft_size = 12, rgb('#FFA040'), 0.12; q = bpy.data.objects.new('fire', l); bpy.context.collection.objects.link(q); q.location = (0, -0.75, 2.65); return 0, 16


def quilt():
    """Сложенное лоскутное одеяло: простёганные квадраты четырёх цветов."""
    W, n, g = 1.05, 4, 0.27; pts = []
    for i in range(n):
        d = 1 if i % 2 == 0 else -1; x = np.linspace(-W, W, 60) * d; z = 0.12 + i * g; pts += [(a, z + 0.015 * math.sin(a * 3 + i)) for a in x]
        if i < n - 1: pts += [(d * (W + 0.17 * math.sin(q)), z + g / 2 - g / 2 * math.cos(q)) for q in np.linspace(0, math.pi, 16)[1:-1]]
    p = np.array(pts); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; L = s[-1]; p = np.stack([np.interp(np.linspace(0, L, 420), s, p[:, i]) for i in (0, 1)], 1); nv = 100; v = np.linspace(0, 1, nv); D = 1.7; cell = D / 5; S = np.linspace(0, L, 420)[:, None] / cell; T = v[None] * 5
    puff = (np.abs(np.sin(S * math.pi)) * np.abs(np.sin(T * math.pi))) ** 0.45; t = np.gradient(p, axis=0); nr = unit(np.c_[-t[:, 1], t[:, 0]])
    m = Mat('patch'); cu, cv = m.mul(m.attr('cu'), 1), m.mul(m.attr('cv'), 1); fu, fv = m.math('FLOOR', cu), m.math('FLOOR', cv); k = m.math('FLOORED_MODULO', m.add(fu, m.mul(fv, 2.0)), 5); ra = m.ramp(m.math('DIVIDE', k, 5), (0, '#8E2A22'), (0.18, '#E8D9B4'), (0.38, '#2E4C7A'), (0.58, '#C48A34'), (0.78, '#EADFC4')); ra.node.color_ramp.interpolation = 'CONSTANT'
    eu, ev = (m.math('ABSOLUTE', m.sub(m.math('FRACT', q), 0.5)) for q in (cu, cv)); seam = m.step(m.math('MAXIMUM', eu, ev), 0.46, 0.495); dot = m.step(m.voro(1, rand=0.2, co=m.vec(m.mul(cu, 5), m.mul(cv, 5), 0)), 0.22, 0.15); odd = m.step(m.math('FLOORED_MODULO', m.add(fu, fv), 2), 0.4, 0.6); col = m.mix(m.mul(m.mul(dot, odd), 0.55), ra, '#F4E8CC'); stitch = m.mul(m.step(m.math('ABSOLUTE', m.sub(m.math('MAXIMUM', eu, ev), 0.4)), 0.012, 0.005), m.step(m.math('SINE', m.mul(m.add(cu, cv), 75)), -0.1, 0.2)); col = m.mix(m.mul(stitch, 0.8), col, '#FFF6E0'); col = m.mix(m.mul(seam, 0.6), col, '#3A2418'); th = m.math('SINE', m.mul(m.add(cu, cv), 190)); cloth = m.done(col, 0.92, bump=((m.noise(4, 5), 0.03), (th, 0.003)), light=0, ao=0.35, shade='#4A3434', sheen=0.2)
    def side(e): q = p[:, None] + nr[:, None] * (e * (0.065 + 0.055 * puff))[..., None]; return np.stack([q[..., 0], (v[None] - 0.5) * D + 0.012 * np.sin(S * 2), q[..., 1]], -1)
    A, B = side(1), side(-1); uu, vv = np.broadcast_to(S, (420, nv)), np.broadcast_to(T, (420, nv)); j = np.linspace(0, math.pi, 9)[1:-1]
    def edge(a, b, out): mid, h = (a + b) / 2, (a - b) / 2; return [mid + h * math.cos(q) + np.array(out) * 0.07 * math.sin(q) for q in j]
    X = np.stack([*A.transpose(1, 0, 2), *edge(A[:, -1], B[:, -1], (0, 1, 0)), *B[:, ::-1].transpose(1, 0, 2), *edge(B[:, 0], A[:, 0], (0, -1, 0))], 1); ccv = np.concatenate([vv, np.full((420, 7), 4.99), vv[:, ::-1], np.full((420, 7), 0.01)], 1); ccu = np.broadcast_to(S, ccv.shape); sheet(X, cloth, cv=True, attrs={'cu': ccu.ravel(), 'cv': ccv.ravel()})
    for i in (0, -1): mesh(X[i], [tuple(range(X.shape[1]))], cloth, attrs={'cu': ccu[i], 'cv': ccv[i]})
    return 36, 32


def wreath():
    """Венок: лоза, сухие цветы, лаванда."""
    r = random.Random(8); vine = plain('#4A3220', '#A07C50', 0.85, 8, 0.02, light=0.1, ao=0.2); R = 1.0; a = np.linspace(0, tau, 120)
    for k in range(9): f, h = r.uniform(0, tau), r.uniform(3, 6) // 1; tube(np.c_[(R + 0.1 * np.cos(a * h + f)) * np.cos(a), 0.1 * np.sin(a * h + f), (R + 0.1 * np.cos(a * h + f)) * np.sin(a)], r.uniform(0.022, 0.038), vine, 8, smooth=False)
    lf = [leafy(*c, 5, 0.6, 0.1) for c in (('#5A6A3E', '#9AA870', '#C0C898'), ('#6E6440', '#B0A26A', '#D0C494'))]; form = lambda t: np.sin(np.pi * t ** 0.8) ** 0.8
    def spot(q, dr=0, y=-0.12): return np.array(((R + dr) * math.cos(q), y, (R + dr) * math.sin(q)))
    for i in range(64): q = i * tau / 64 + r.uniform(-0.05, 0.05); o = r.choice((-1, 1)); an = math.degrees(q) + 90 + o * r.uniform(15, 55); leaf(r.choice(lf), r.uniform(0.32, 0.48), 0.085, form, spot(q, r.uniform(-0.08, 0.08), r.uniform(-0.14, -0.04)), (80 + r.uniform(-20, 20), -an, 0), 0.3 * o, 0.25, n=24, m=7)
    V, F = unit_ball(8, 6); B, S = [], []
    for i in range(22):  # веточки лаванды веером по ходу венка
        q = i * tau / 22 + r.uniform(-0.08, 0.08); o = 1 if i % 2 else -1; an = q + math.pi / 2 - o * r.uniform(0.35, 0.75); d = np.array((math.cos(an), -0.12, math.sin(an))); b = spot(q, 0, -0.14); ln = r.uniform(0.5, 0.66); S.append(([b, b + d * ln], [0.014, 0.01]))
        for j in range(18): t = 0.42 + 0.58 * j / 17; w = 0.05 * math.sin(math.pi * (j + 2) / 20); e = j * 2.4; side = np.array((-d[2], 0, d[0])); B.append((V * (0.036, 0.036, 0.042) * r.uniform(0.8, 1.15) + b + d * ln * t + side * w * math.cos(e) + np.array((0, w * math.sin(e), 0)), F))
    tubes(S, plain('#6A7A4A', '#A4AE78', 0.6, light=0), 6, 4); lav = Mat('lav'); clump(B, lav.done(lav.ramp(lav.attr('tint'), (0, '#54407E'), (0.5, '#8068AE'), (1, '#B4A0D4')), 0.7, light=0, ao=0.12, shade='#3A2C50'))
    pv, pf = petal(0.05, 0.19, 0.14); cols = (('#9A4A20', '#D88A48'), ('#C89030', '#F0CC74'), ('#D8C8A4', '#FFF4DC'), ('#8E3A34', '#C8746A')); P = [[] for _ in cols]; H = []
    for i in range(15):
        q = i * tau / 15 + r.uniform(-0.07, 0.07); c = spot(q, r.uniform(-0.09, 0.09), -0.22 - 0.04 * r.random()); M = np.array(place((0, 0, 0), (r.uniform(70, 108), r.uniform(-22, 22), 0)))[:3, :3]; s = r.uniform(0.85, 1.25)
        for ring_, (cnt, k, up) in enumerate(((13, 1, -4), (10, 0.78, -26), (7, 0.55, -48))):
            for j in range(cnt): P[i % 4].append((spin(spin(pv * s * k, 0, up + r.uniform(-7, 7), 0), 0, 0, j * 360 / cnt + ring_ * 15 + r.uniform(-5, 5)) @ M.T + c, pf))
        H.append((V * (0.06, 0.06, 0.05) * s + (M @ np.array((0, 0, 0.03))) + c, F))
    for l, c in zip(P, cols): clump(l, plain(*c, 0.8, 5, light=0, ao=0.14, sss=0.1))
    clump(H, plain('#5A3A18', '#A87830', 0.9, 18, 0.03, light=0)); return 0, 10, 0, False


ALL = {f.__name__: f for f in (nugget, dust, candles, quilt, wreath)}
