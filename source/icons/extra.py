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


def book():
    """Толстая книга в потёртой коже: золотые узоры, уголки, лента-закладка."""
    k0 = mark(); W, H, T = 1.5, 2.1, 0.5
    lea = metal('#4E1712', '#8E3226', 0.5, 3, 0, 0.35, 0.02, lit='#C8684A', ao=0.4); m = Mat('cover'); n = m.noise(4, 6, 0.65); lea = m.done(m.ramp(n, (0.28, '#4A1610'), (0.72, '#96382A')), 0.5, bump=((m.noise(26, 4), 0.014), (n, 0.02)), light=0.45, lit='#D0785A', ao=0.4)
    gold = metal('#8A5A18', '#F0C45C', 0.25, 5, 0, 0.5, 0.004, lit='#FFF0B8')
    m = Mat('pages'); z = m.xyz()[1]; lines = m.math('SINE', m.mul(z, 190)); paper = m.done(m.mix(m.mul(m.step(lines, 0.1, 0.9), 0.35), '#E8D8AC', '#A88A58'), 0.9, bump=((lines, 0.01), (m.noise(6, 4), 0.02)), light=0, ao=0.3, sss=0.1)
    for y in (-T / 2, T / 2): block((W, 0.07, H), lea, (0, y, 0), bevel=0.03)
    a = np.linspace(-math.pi / 2, math.pi / 2, 24); R = T / 2 + 0.035; P = np.stack([np.stack([-W / 2 - 0.15 * np.cos(a) + 0.02, R * np.sin(a), np.full(24, h)], 1) for h in np.linspace(-H / 2, H / 2, 40)]); sheet(P, lea, thick=0.05)
    for h in (-0.72, -0.34, 0.34, 0.72): tube([(-W / 2 - 0.16 * math.cos(q) + 0.01, R * math.sin(q), h) for q in a], 0.035, lea, 10, 24)
    block((W - 0.1, T - 0.04, H - 0.12), paper, (-0.03, 0, 0), bevel=0.01)
    y = -T / 2 - 0.045; q = np.linspace(0, tau, 80)
    for w, h, r in ((W - 0.2, H - 0.2, 0.016), (W - 0.32, H - 0.32, 0.01)): tube([(-w / 2, y, -h / 2), (w / 2, y, -h / 2), (w / 2, y, h / 2), (-w / 2, y, h / 2), (-w / 2, y, -h / 2)], r, gold, 8, 4, smooth=False)
    for s, r in ((0.36, 0.02), (0.28, 0.012)): tube(np.c_[s * np.cos(q), np.full(80, y), s * 1.25 * np.sin(q)], r, gold, 8, smooth=False)
    for i in range(8): e = i * tau / 8; tube([(0.05 * math.cos(e), y, 0.06 * math.sin(e)), (0.16 * math.cos(e + 0.35), y - 0.005, 0.2 * math.sin(e + 0.35)), (0.24 * math.cos(e), y, 0.3 * math.sin(e))], [0.022, 0.03, 0.008], gold, 8, 16)
    ball(gold, (0, y, 0), (0.06, 0.03, 0.06), 3)
    for sx in (-1, 1):
        for sz in (-1, 1): plate([(sx * W / 2, sz * H / 2), (sx * (W / 2 - 0.3), sz * H / 2), (sx * (W / 2 - 0.12), sz * (H / 2 - 0.12)), (sx * W / 2, sz * (H / 2 - 0.3))][::sx * sz], 0.05, gold, 0.012, y=y)
    for h in (-0.53, 0, 0.53): tube([(-W / 2 - 0.185 * math.cos(q) + 0.01, (R + 0.02) * math.sin(q), h) for q in a], 0.012, gold, 8, 24)
    rib = plain('#1E3A5A', '#4E7EA8', 0.6, 6, 0.01, light=0.2, sheen=0.3); x = np.array([[0.25, 0, -H / 2 + 0.05], [0.27, -0.05, -H / 2 - 0.16], [0.35, -0.12, -H / 2 - 0.34], [0.33, -0.1, -H / 2 - 0.5]]); c = spline(x, 30); sheet(np.stack([c + (d, 0, 0) for d in np.linspace(-0.07, 0.07, 6)], 1), rib, thick=0.012)
    group(k0, place((0, 0, 0), (4, 0, 24))); return 8, 14


def writing_set():
    """Чернильница, белое перо и исписанный лист с сургучом."""
    k0 = mark(); m = Mat('paper'); n = m.noise(3, 5); paper = m.done(m.ramp(n, (0.25, '#CDB27A'), (0.7, '#F2E4BE')), 0.9, bump=((m.noise(14, 4), 0.01),), light=0.1, ao=0.25, shade='#8A6A3A'); ink = plain('#1A1410', '#3A2A20', 0.8, light=0, ao=0)
    u, v = np.meshgrid(np.linspace(-1, 1, 40), np.linspace(-1, 1, 50)); roll = np.clip(v - 0.72, 0, 1) ** 1.5 * 1.6 + np.clip(-v - 0.78, 0, 1) ** 1.5 * 1.4; sheet(np.stack([u * 0.98 + 0.03 * np.sin(v * 9), v * 1.05, 0.03 + roll + 0.02 * np.sin(u * 3 + v * 2)], -1), paper, thick=0.02)
    r = random.Random(5)
    for i in range(7):
        y = 0.62 - i * 0.19; e = 0.75 if i % 3 != 2 else 0.1; x = np.linspace(-0.78, e, 70); tube(np.c_[x, y + 0.035 * np.sin(x * 46 + i) * (0.5 + 0.5 * np.sin(x * 11 + i * 2)) + 0.012 * np.sin(x * 23), np.full(70, 0.062)], 0.011, ink, 6, smooth=False)
    wax = plain('#6E120E', '#C43A2A', 0.3, 5, 0.01, light=0.3, lit='#FF9A7A', ao=0.3); boulder(wax, (0.2, 0.2, 0.05), (0.62, -0.72, 0.08), 8, 3, 0.85, 0.97, 0.03); lathe([(0, 0.03), (0.1, 0.03), (0.12, 0.05), (0.14, 0.03)], wax, (0.62, -0.72, 0.1), 32)
    group(k0, place((0, 0, 0), (0, 0, -14)))
    k1 = mark(); gl = plain('#0E1A2A', '#2E4A66', 0.08, 2, 0.002, light=0.3, lit='#B8D4EA', ao=0.3, coat=0.6); brass = metal('#8A5A18', '#F0C45C', 0.25, 5, 0, 0.5, lit='#FFF0B8')
    lathe([(0, 0), (0.44, 0), (0.5, 0.05), (0.52, 0.2), (0.46, 0.42), (0.28, 0.58), (0.2, 0.64), (0.2, 0.76), (0.25, 0.8), (0.25, 0.86), (0.17, 0.86), (0.15, 0.6), (0, 0.6)], gl, n=0, shape=lambda a, z, r: 1 + 0.045 * np.cos(a * 8) * (z < 0.5)); lathe([(0.2, 0.66), (0.235, 0.67), (0.235, 0.73), (0.2, 0.74)], brass); group(k1, place((-0.42, 0.22, 0.05), (0, 0, 0)))
    k2 = mark(); white = plain('#C8BFA8', '#FFFBF0', 0.8, 5, 0.01, (1, 1, 1), light=0.2, ao=0.25, shade='#8A8296', sss=0.1); quill = plain('#B09A68', '#F0E2B8', 0.45, light=0.2); path = spline(np.array([(0, 0, 0), (0.06, 0, 0.7), (0.24, 0, 1.45), (0.62, 0, 2.25)]), 60); tube(path, [0.035, 0.034, 0.026, 0.008], quill, 10); L = []
    for s in (-1, 1):
        for i in range(70):
            t = 0.3 + 0.69 * i / 69; b = path[int(t * 59)]; f = math.sin(math.pi * ((i + 3) / 74) ** 0.62) ** 0.75; gap = 0.45 if (i + (9 if s > 0 else 0)) % 23 == 0 else 1; ln = (0.36 if s > 0 else 0.25) * f * gap + 0.03; d = np.array((s * 0.8, 0, 0.62)); L.append(([b, b + d * ln * 0.5 + (0, -0.02, 0), b + d * ln + (0, 0.015 * s, 0.05)], [0.02, 0.02, 0.006]))
    tubes(L, white, 6, 8); group(k2, place((-0.42, 0.22, 0.55), (0, 8, -12))); return 24, 16


ALL = {f.__name__: f for f in (nugget, dust, candles, quilt, wreath, book, writing_set)}
