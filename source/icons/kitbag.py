"""Травы, лекарства, припасы и находки."""
from kit import *


def umbel_ball(a=12, b=8): return unit_ball(a, b)


def petal(w, l, cup=0.25, n=7, m=5):
    """Лепесток вдоль X: вершины и грани."""
    t, s = np.meshgrid(np.linspace(0, 1, n), np.linspace(-1, 1, m), indexing='ij'); k = w * np.sin(np.pi * np.clip(t * 0.8 + 0.12, 0, 1)) ** 0.6; return np.stack([t * l, s * k, cup * l * t ** 2 + 0.25 * k * s ** 2], -1).reshape(-1, 3), faces(n, m)


def spin(v, *turn): return v @ np.array(place((0, 0, 0), turn))[:3, :3].T


def yarrow():
    """Плоский белый зонтик и перистый лист."""
    r = random.Random(4); g = plain('#4E6E2C', '#9AB45A', 0.5, 4, light=0); P, D, L = [], [], []; pv, pf = petal(0.07, 0.125, 0.06); V, F = unit_ball(8, 6); hubs = []
    for i in range(84):  # цветки по спирали на пологом куполе
        q = math.sqrt((i + 0.5) / 84); a = i * 2.39996; x, y = 1.12 * q * math.cos(a) + r.uniform(-0.03, 0.03), 1.12 * q * math.sin(a) * 0.92 + r.uniform(-0.03, 0.03); z = 1.0 + 0.26 * (1 - q * q) + r.uniform(-0.03, 0.03); c = np.array((x, y, z)); tx, ty = r.uniform(-14, 14) - y * 16, r.uniform(-14, 14) + x * 16; s = r.uniform(0.95, 1.2)
        for k in range(5): P.append((spin(spin(pv * s, 0, -6, k * 72 + i * 31), tx, ty, 0) + c, pf))
        for k in range(6): D.append((V * 0.02 * s + c + spin(np.array([[0.04 * s * math.cos(k * 1.05), 0.04 * s * math.sin(k * 1.05), 0.035]]), tx, ty, 0), F))
        h = (0.55 * x, 0.55 * y, 0.62); L.append(([c - (0, 0, 0.0), (0.85 * x, 0.85 * y, z - 0.16), h], [0.016, 0.02, 0.026])); hubs.append(h)
    for h in hubs[::4]: L.append(([h, (h[0] * 0.5, h[1] * 0.5, 0.35), (0, 0, -0.02)], [0.03, 0.036, 0.045]))
    w = Mat('white'); clump(P, w.done(w.ramp(w.attr('tint'), (0, '#E6E0D0'), (1, '#FFFFFA')), 0.55, sss=0.3, sub='#FFF0D0', light=0, ao=0.16, shade='#8E8A7A')); clump(D, plain('#D8BC7A', '#F8ECC0', 0.6, light=0, ao=0.1)); tubes(L, g, 7, 10); tube([(0, 0, 0.12), (0.02, 0, -0.5), (-0.02, 0, -1.3)], [0.06, 0.062, 0.07], g, 14, 24, round=0.03)
    fm = Mat('fern'); n = fm.add(fm.mul(fm.attr('tint'), 0.5), fm.mul(fm.attr('u'), 0.5)); col = fm.ramp(n, (0.1, '#4E7E34'), (0.55, '#86B254'), (1, '#C2DC92')); fern = fm.done(col, 0.5, sss=0.15, sub='#90C040', light=0, ao=0.12, shade='#3A5A2E', glow=col, glowp=0.1)
    for at, a0, sd0, S in (((0.02, -0.05, -1.1), 8, 1, 1.12), ((0.0, 0.0, -0.78), 14, -1, 0.82)):  # дважды перистый лист: тонкие пёрышки на тонких пёрышках
        k0 = mark(); p = spline([(0, 0, 0), (0.5, 0, 0.08), (1.0, 0, 0.3), (1.42, 0, 0.72)], 40); tube(p, np.linspace(0.04, 0.014, 40), g, 8, smooth=False); T = []
        for i in range(5, 40, 3):
            l = 0.4 * math.sin(math.pi * (i - 2) / 41) ** 0.7 + 0.07; d = unit(p[i] - p[i - 1]); nr = np.array((-d[2], 0, d[0]))
            for sd in (-1, 1):
                v = unit(d * 0.5 + nr * sd); w = np.array((-v[2], 0, v[0])); q = np.array([p[i] + v * l * t + d * 0.1 * l * t * t + np.array((0, -0.07 * math.sin(t * 2.2), 0)) for t in np.linspace(0, 1, 9)]); T.append((q, np.linspace(0.02, 0.008, 9)))
                for j in range(2, 9, 2):
                    z = 0.15 * l / 0.4 * math.sin(math.pi * (j + 1.2) / 11)
                    for e in (-1, 1): h = v * 0.75 + w * e; T.append(([q[j], q[j] + h * z * 0.55, q[j] + h * z + v * 0.02], [0.012, 0.02, 0.004]))
        tubes(T, fern, 6, 9); group(k0, place(at, (0, -a0, 0 if sd0 > 0 else 180), S))
    return 0, 26, -4, False


def herbs():
    """Горная мята: фиолетовая кудрявая головка и зубчатые листья."""
    r = random.Random(7); st = plain('#5E4A3A', '#8E8A4A', 0.5, 4, light=0); V, F = unit_ball(10, 7); C, P, S = [], [], []; pv, pf = petal(0.045, 0.3, -0.22, 9, 5)
    for i in range(120):
        q = (i + 0.5) / 120; ph = math.acos(1 - 1.35 * q); a = i * 2.39996; d = np.array((math.sin(ph) * math.cos(a), math.sin(ph) * math.sin(a), math.cos(ph))); M = np.array(Vector(d).to_track_quat('X', 'Z').to_matrix()); b = d * (0.5, 0.5, 0.38); C.append(((V * (0.17, 0.045, 0.045)) @ M.T + b, F)); ln = r.uniform(0.26, 0.42); tip = b + d * ln + np.array((0, 0, r.uniform(-0.02, 0.05)))
        S.append(([b, b + d * ln * 0.6, tip], [0.022, 0.028, 0.045]))
        for k in range(5): P.append((spin(spin(pv * r.uniform(0.8, 1.15), 0, -55 + r.uniform(-14, 14), 0), k * 72 + r.uniform(-16, 16), 0, 0) @ M.T + tip, pf))
        S.append(([tip, tip + d * 0.2], [0.008, 0.01]))
    v = Mat('violet'); t = v.attr('tint'); vio = v.done(v.ramp(t, (0, '#6E3E9E'), (0.5, '#9A62C8'), (1, '#D0A4EC')), 0.5, sss=0.25, sub='#C080FF', light=0, ao=0.22, shade='#3A2058'); clump(P, vio); tubes(S, vio, 6, 5); clump(C, plain('#5A2E5E', '#8E6A7A', 0.6, light=0, ao=0.2)); tube([(0, 0, 0), (0.02, 0, -0.9), (-0.06, 0, -1.75)], [0.07, 0.06, 0.065], st, 14, 30)
    lf = leafy('#2E6A2E', '#7CB050', '#BCDC90', 7, 0.45); form = lambda t: np.sin(np.pi * t ** 0.8) ** 0.8
    for q in range(6): leaf(lf, 0.62, 0.22, form, (0, 0, -0.16), (0, 12, q * 60 + 15), 0.35, 0.2, teeth=6, tooth=0.05, n=50, m=11)
    for at, turn, L in (((0.03, -0.04, -1.25), (62, -26, -12), 1.75), ((-0.03, -0.04, -1.25), (62, -152, 12), 1.5), ((-0.02, 0.1, -0.7), (55, -34, 10), 1.05)): leaf(lf, L, L * 0.33, form, at, turn, 0.3 if turn[1] > -90 else -0.3, 0.16, teeth=11, tooth=0.13, n=150, m=21, wave=0.02)
    return 0, 24, -8, False


def jimsonweed():
    """Дурман: большой белый граммофончик с лиловым зевом, рваный лист, колючая коробочка."""
    nu, nv = 90, 200; u = np.linspace(0, 1, nu)[:, None]; A = np.linspace(0, tau, nv, endpoint=False)[None]; five = np.abs(((A * 5 / tau) % 1) - 0.5) * 2; lobe = np.exp(-((1 - five) / 0.16) ** 2); R = 0.1 + 0.13 * u + 0.95 * np.clip((u - 0.42) / 0.58, 0, 1) ** 2.3; R = R * (1 - 0.045 * (1 - five) * np.clip(u * 2 - 0.5, 0, 1) + 0.02 * np.sin(A * 10) * u) + 0.2 * lobe * np.clip((u - 0.9) / 0.1, 0, 1) ** 2
    Z = 2.1 * u - 0.5 * np.clip((u - 0.8) / 0.2, 0, 1) ** 2.2 * 0.75 + 0.05 * np.sin(A * 5) * u ** 4; P = np.stack([R * np.cos(A), R * np.sin(A), Z * np.ones_like(A)], -1); w = Mat('bloom'); uu, vv = w.attr('u'), w.attr('v'); rib = w.step(w.math('ABSOLUTE', w.sub(w.math('FRACT', w.mul(vv, 5)), 0.5)), 0.42, 0.5); n = w.noise(3, 4)
    back = w.new('NewGeometry').outputs['Backfacing']; col = w.ramp(w.add(uu, w.mul(w.sub(n, 0.5), 0.14)), (0.25, '#2E1248'), (0.5, '#6A3A96'), (0.7, '#B48AD4'), (0.84, '#F0E4F8'), (0.97, '#DCBEEC')); col = w.mix(w.mul(rib, 0.45), col, '#9A70BC'); k0 = mark(); bloom = w.done(col, 0.5, sss=0.3, sub='#E0C0FF', light=0, ao=0.5, shade='#6A5A8A', glow=col, glowp=0.12, bump=((rib, 0.02), (w.math('SINE', w.mul(vv, 250)), 0.006))); sheet(P, bloom, cv=True, thick=0.012)
    gr = plain('#5E7A3A', '#A4B866', 0.5, 4, light=0, sss=0.1); lathe([(0.0, -0.05), (0.13, 0.0), (0.19, 0.2), (0.2, 0.6), (0.24, 0.85), (0.22, 0.9)], gr, n=30, shape=lambda a, z, r: 1 + 0.08 * np.abs(np.cos(a * 2.5))); tube([(0, 0, 0), (0, 0, -0.3), (-0.1, 0, -0.65)], [0.07, 0.06, 0.07], gr, 12, 14); rr = random.Random(2); tubes([([(0, 0, 0.9), (0.05 * math.cos(a), 0.05 * math.sin(a), 1.5), (0.1 * math.cos(a), 0.1 * math.sin(a), 1.78)], [0.012, 0.012, 0.035]) for a in np.arange(5) * tau / 5], plain('#D8C88A', '#FFF6D0', light=0), 6, 10); [ball(plain('#D8B85A', '#FFF0B0', light=0), (0.1 * math.cos(a), 0.1 * math.sin(a), 1.8), (0.04, 0.04, 0.075), 3) for a in np.arange(5) * tau / 5]; group(k0, place((0.1, 0.1, 0.0), (50, 22, 0), 1.0))
    lf = leafy('#3A6A34', '#86AC58', '#CCE0A4', 5, 0.5, 0.3); jag = lambda t: np.sin(np.pi * t ** 0.72) ** 0.7 * (0.62 + 0.5 * np.minimum(((t * 5.2) % 1) / 0.72, (1 - (t * 5.2) % 1) / 0.28) ** 1.3)
    leaf(lf, 2.1, 0.72, jag, (0.05, 0.35, -0.5), (70, -158, 0), -0.25, 0.14, n=220, m=25, wave=0.03); leaf(lf, 1.9, 0.66, jag, (0.05, 0.5, -0.5), (70, 22, 0), 0.25, 0.14, n=220, m=25, wave=0.03)
    pod = plain('#5E7A34', '#A8BC60', 0.5, 4, light=0, ao=0.3, sss=0.1); k0 = mark(); ball(pod, size=(0.36, 0.36, 0.42), sub=5); L = []
    for i in range(110): z = 1 - 2 * (i + 0.5) / 110; a = i * 2.39996; d = np.array((math.sqrt(1 - z * z) * math.cos(a), math.sqrt(1 - z * z) * math.sin(a), z)); b = d * (0.34, 0.34, 0.4); L.append(([b, b + d * 0.1, b + d * 0.21], [0.034, 0.016, 0.002]))
    tubes(L, pod, 6, 5); tube([(0, 0, -0.35), (0, 0, -0.7)], 0.05, pod, 10, 8); group(k0, place((0.78, -0.6, -0.72), (0, 20, 0), 1.15)); return 0, 20, 0, False


def bandage():
    """Рулон льняного бинта с отмотанным концом, за ним второй."""
    lin = weave('#DCCBAA', '#FFFAF0', 30, ratio=34, light=0, ao=0.1, shade='#C8A888', bump=0.004, sss=0.2, sub='#FFE0B0', glow='#FFE4BC', glowp=0.07); n = 9
    def roll(at, turn, size, tail, hw=0.52):
        k0 = mark(); A = np.linspace(0, n * tau, 620); R = 0.1 + 0.078 * A / tau + 0.008 * np.sin(A * 1.7); p = np.c_[np.sin(A) * R, -np.cos(A) * R]
        if tail: h = np.linspace(0, 1, 120)[1:, None]; q = np.c_[p[-1, 0] + 1.75 * h, p[-1, 1] + 0.1 * np.sin(h * 7.5) * h ** 0.5 + 0.02 * h]; p = np.concatenate([p, q])
        V = np.linspace(-1, 1, 40); nu = len(p); X = np.repeat(p[:, :1], 40, 1); Z = np.repeat(p[:, 1:], 40, 1); i = np.arange(nu)[:, None]; Y = V[None] * hw + 0.016 * np.sin(i * 0.05 + 1) + 0.008 * np.sin(i * 0.31); f = np.clip((i - 620) / 118, 0, 1); Z = Z + 0.07 * f * np.sin(V[None] * 2.5 + f * 4); X = X + 0.05 * (f > 0.98) * np.sin(V[None] * 25); sheet(np.stack([X, Y, Z], -1), lin, thick=0.056)
        if tail:
            r = random.Random(1); e = np.stack([X, Y, Z], -1)[-1]; tubes([([e[j], e[j] + (r.uniform(0.05, 0.1), r.uniform(-0.03, 0.03), -0.01), e[j] + (r.uniform(0.1, 0.2), r.uniform(-0.05, 0.05), -0.05)], [0.01, 0.008, 0.004]) for j in range(0, 40)], plain('#D8CAB0', '#FFF8E8', light=0), 4, 5)
        group(k0, place(at, turn, size))
    roll((-0.25, 0, 0.82), (0, 0, 0), 1, True); roll((0.95, 1.0, 0.5), (90, 0, 0), 0.72, False, 0.6); return 30, 24


def cork(r0, r1, h, at):
    m = Mat('cork'); n = m.noise(6, 5); pit = m.step(m.voro(9, rand=1), 0.22, 0.1); c = m.done(m.mix(m.mul(pit, 0.6), m.ramp(n, (0.3, '#A87646'), (0.7, '#E2B984')), '#5E3A1E'), 0.9, bump=((m.inv(pit), 0.03), (n, 0.02)), light=0.1); return lathe([(0, 0), (r0, 0), (r1, h - 0.03), (r1 - 0.03, h), (0, h)], c, at)


def paper(w0=0.5): m = Mat('paper'); n = m.noise(2.5, 6, 0.65); e = m.math('MINIMUM', m.math('MINIMUM', m.attr('u'), m.inv(m.attr('u'))), m.math('MINIMUM', m.attr('v'), m.inv(m.attr('v')))); col = m.ramp(n, (0.3, '#D2B483'), (0.65, '#F4E4BE')); col = m.mix(m.mul(m.step(m.add(e, m.mul(n, 0.05)), 0.09, 0.02), 0.6), col, '#8E6234'); return m.done(col, 0.8, bump=((n, 0.01),), light=0, ao=0.1)


def label(R, z0, z1, half, seed=0, at=(0, 0, 0)):
    a, z = np.linspace(-half, half, 70), np.linspace(z0, z1, 50); A, Z = np.meshgrid(a, z, indexing='ij'); Z = Z + 0.012 * np.sin(A * 9 + seed); o = sheet(np.stack([np.sin(A) * R, -np.cos(A) * R, Z], -1), paper(), thick=0.012); o.location = at; return o


def bands(R, zs, half, mat, t=0.012, at=(0, 0, 0)):
    for z, w in zs: a = np.linspace(-half, half, 50); A, Z = np.meshgrid(a, (z - w, z + w), indexing='ij'); o = sheet(np.stack([np.sin(A) * R, -np.cos(A) * R, Z], -1), mat, thick=t); o.location = at


def antidote():
    """Аптечная склянка кобальтового стекла с пробкой, этикетка и верёвочка."""
    R = 0.78; rib = lambda a, z, r: 1 + 0.018 * np.cos(a * 30) * np.clip((z - 0.1) * 8, 0, 1) * np.clip((1.2 - z) * 8, 0, 1) * (np.cos(a + math.pi / 2) < 0.45); prof = [(0, 0.02), (0.6, 0), (0.74, 0.05), (R, 0.16), (R, 0.6), (R, 1.15), (0.74, 1.36), (0.52, 1.55), (0.3, 1.68), (0.25, 1.82), (0.25, 2.08), (0.26, 2.12)]
    blue = glass('#3A7AE0', '#1A4EB8', 0.42, 0.97); liq = liquid('#020A2E', '#0A3490', '#2E86E8', 0.25); q = spline(prof, 160); q = q[q[:, 1] < 1.2]; lathe(np.r_[np.c_[np.maximum(q[:, 0] - 0.04, 0), q[:, 1] + 0.03], [(0.68, 1.24), (0, 1.22)]], liq, sides=128, sharp=1)
    lathe(prof, blue, n=140, shape=rib, sides=240, sharp=2); lathe([(0.25, 2.05), (0.37, 2.08), (0.39, 2.16), (0.36, 2.24), (0.27, 2.25)], blue, n=30); cork(0.21, 0.25, 0.34, (0, 0, 2.18)); label(R + 0.012, 0.28, 1.06, 0.86); ink = plain('#16264E', '#1E3468', 0.8, light=0, ao=0); letters('ANTIDOTE', ink, 0.245, (0, 0, 0.82), R + 0.02, squeeze=0.95); bands(R + 0.02, ((0.98, 0.012), (0.36, 0.012), (0.67, 0.008)), 0.76, ink, 0.006)
    k0 = mark()  # змея вокруг чаши нарисована на этикетке
    t = np.linspace(0, 1, 60); pts = np.c_[0.085 * np.sin(t * 13) * (1 - 0.3 * t), t * 0, 0.4 + 0.25 * t]; rod = np.c_[t * 0, t * 0, 0.385 + 0.27 * t]
    for q, w in ((pts, 0.013), (rod, 0.011)): a = q[:, 0] / R; tube(np.c_[np.sin(a) * (R + 0.02), -np.cos(a) * (R + 0.02), q[:, 2]], w, ink, 8, smooth=False)
    tw = plain('#9A7A4A', '#E2C894', 0.9, 20, 0.02)
    for z in (1.76, 1.82, 1.88): tube([(0.275 * math.cos(a), 0.275 * math.sin(a), z + 0.015 * math.sin(a)) for a in np.linspace(0, tau, 24)], 0.03, tw, 8, 60)
    tubes([([(0.05, -0.28, 1.82), (0.2 + e * 0.1, -0.42, 1.72), (0.34 + e * 0.12, -0.62, 1.42 - e * 0.1)], [0.026, 0.022, 0.02]) for e in (0, 1)], tw, 7, 14); return 8, 18


def whiskey():
    """Прозрачная бутылка с янтарным виски, уровень виден, рядом стопка."""
    R = 0.7; prof = [(0, 0.03), (0.56, 0), (0.65, 0.04), (R, 0.14), (R, 0.8), (R, 1.4), (0.65, 1.66), (0.46, 1.87), (0.24, 2.05), (0.185, 2.25), (0.175, 2.6), (0.18, 2.72)]; g = glass(); lathe(prof, g, n=160, sides=128, sharp=2); lathe([(0.18, 2.66), (0.26, 2.68), (0.275, 2.76), (0.25, 2.84), (0.17, 2.85)], g, n=30, sharp=2); cork(0.15, 0.2, 0.34, (0, 0, 2.74))
    amber = liquid('#2A1002', '#7A3E0A', '#C07C20', 0.2); q = spline(prof, 160); q = q[q[:, 1] < 1.5]; lathe(np.r_[np.c_[np.maximum(q[:, 0] - 0.035, 0), q[:, 1] + 0.03], [(0.64, 1.54), (0.6, 1.52), (0.0, 1.52)]], amber, sides=128, sharp=1)
    label(R + 0.01, 0.4, 1.22, 1.0, 2); ink = plain('#3A1608', '#54220E', 0.8, light=0, ao=0); red = plain('#7A1E12', '#A03020', 0.8, light=0, ao=0); letters('OLD WAGON', ink, 0.15, (0, 0, 1.06), R + 0.018, squeeze=1.0); letters('WHISKEY', red, 0.27, (0, 0, 0.84), R + 0.018, squeeze=0.95); letters('KENTUCKY', ink, 0.1, (0, 0, 0.64), R + 0.018, squeeze=1.3); bands(R + 0.016, ((1.17, 0.012), (0.45, 0.012), (0.55, 0.03)), 0.9, ink, 0.005)
    c = (0.92, -0.72, 0); lathe([(0, 0.0), (0.27, 0), (0.29, 0.06), (0.335, 0.5), (0.35, 0.66), (0.325, 0.665), (0.3, 0.5), (0.26, 0.14), (0, 0.12)], g, c, n=60, sides=90, sharp=2); lathe([(0, 0.14), (0.25, 0.14), (0.285, 0.44), (0.27, 0.43), (0, 0.43)], amber, c, sides=90, sharp=1); return 0, 16


def medkit():
    """Кожаный саквояжик с белой накладкой и красным крестом."""
    def skin(a, b, c): m = Mat('case'); n = m.noise(1.3, 6, 0.6); f = m.voro(34, feature='SMOOTH_F1'); col = m.ramp(n, (0.3, a), (0.5, b), (0.72, c)); return m.done(col, 0.4, bump=((f, 0.006), (n, 0.02)), coat=0.2, coatr=0.25, light=0.55, lit='#D89A5E', ao=0.35, radius=0.05)
    case, strap = skin('#4A200E', '#7E3E1A', '#A85E2C'), skin('#241008', '#45200F', '#6E3A1C'); brass = metal('#8A5A1E', '#E6B656', 0.25, 3, lit='#FFE9A8', wear=0.8)
    for z, h in ((0.55, 1.1), (1.34, 0.42)): o = solid(block((2.3, 0.95, h), case, (0, 0, 0), bevel=0), 0.03, 9); c = get(o); c[:, 1] += np.sign(c[:, 1]) * 0.05 * np.clip(1 - (c[:, 0] / 1.15) ** 2, 0, 1); c[:, 2] += (c[:, 2] > 0) * (z > 1) * 0.1 * (1 - (c[:, 0] / 1.15) ** 2); put(o, c); o.location = (0, 0, z)
    block((2.24, 0.9, 0.08), strap, (0, 0, 1.12), bevel=0.02)
    for x in (-0.84, 0.84):
        pts = [(x, -0.3, 1.62), (x, -0.49, 1.57), (x, -0.535, 1.4), (x, -0.545, 0.9), (x, -0.535, 0.45)]; tube(pts, [(0.11, 0.025)] * 2, strap, 24, 60, up=(0, -1, 0.3)); plate([(x - 0.17, 0.82), (x + 0.17, 0.82), (x + 0.17, 1.14), (x - 0.17, 1.14)], 0.05, brass, 0.02, ([(x - 0.1, 0.89), (x + 0.1, 0.89), (x + 0.1, 1.07), (x - 0.1, 1.07)],), y=-0.58); tube([(x, -0.6, 0.88), (x, -0.6, 1.1)], 0.025, brass, 10, 8)
    for x in (-1, 1):
        for z in (0.1, 1.5): boulder(brass, (0.16, 0.1, 0.15), (x * 1.08, -0.44, z), 5, 3, 0.85, 0.97, 0.01, sub=5, soft=5)
    tube([(-0.5, 0, 1.56), (-0.5, 0, 1.78), (-0.36, 0, 1.98), (0, 0, 2.05), (0.36, 0, 1.98), (0.5, 0, 1.78), (0.5, 0, 1.56)], [(0.1, 0.05), (0.09, 0.05), (0.13, 0.075), (0.14, 0.08), (0.13, 0.075), (0.09, 0.05), (0.1, 0.05)], strap, 24, 70, up=(0, 1, 0))
    for x in (-0.5, 0.5): boulder(brass, (0.13, 0.15, 0.06), (x, 0, 1.63), 4, 5, 0.9, 0.97, 0.005, sub=5)
    linen = weave('#D6C6A6', '#FFF9EA', 60, light=0.1, ao=0.15, a='gx', b='gz'); cx, cz, h = 0, 0.68, 0.47; o = solid(block((1.08, 0.07, 1.0), linen, bevel=0), 0.02, 4); c = get(o); setattr_(o, 'gx', c[:, 0]); setattr_(o, 'gz', c[:, 2]); o.location = (0, -0.535, cz)
    a, b = 0.13, 0.37; cr = [(-a, -b), (a, -b), (a, -a), (b, -a), (b, a), (a, a), (a, b), (-a, b), (-a, a), (-b, a), (-b, -a), (-a, -a)]; plate([(x, z + cz) for x, z in cr], 0.06, plain('#8E0E0E', '#D02A20', 0.6, 3, 0.01, light=0.2, lit='#FF9080', ao=0.1), 0.02, y=-0.57); return 24, 22


def powder_bomb():
    """Самодельная бомба: чугунный шар в верёвочной оплётке, пробка на смоле, тлеющий фитиль."""
    iron = metal('#24262A', '#565C62', 0.45, 1.8, 0.16, 0.3, 0.02, lit='#D0D6DC', hammer=5, ao=0.4); rope = lambda a, t: 1 + 0.22 * np.abs(np.sin(a * 1.5)); hemp = plain('#7A5A30', '#D8B67A', 0.9, 14, 0.03, light=0, ao=0.25)
    o = ball(iron, sub=6); warp(o, 0.02, 2.2, 4, 3); c = get(o); c *= (1 + 0.012 * np.exp(-(c[:, 1] / 0.02) ** 2))[:, None]; put(o, c)
    def ring(n, w=0.07, off=0.0, tilt=0.0):  # виток по окружности с нормалью n
        n = unit(np.array(n, float)); u = unit(np.cross(n, (0.3, 0.2, 1))); v = np.cross(n, u); k = math.sqrt(1 - off * off); a = np.linspace(0, tau, 120); p = n * off + (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v) * k; tube(p * 1.03, w, hemp, 18, smooth=False, shape=rope, twist=46)
    ring((1, 0.25, 0.1)); ring((0.93, 0.25, 0.1), off=0.13); ring((0.1, 0.15, 1), off=-0.05); ring((0.1, 0.15, 1), off=0.1)
    boulder(hemp, (0.17, 0.12, 0.15), (-0.2, -1.03, 0.1), 5, 2, 0.8, 0.95, 0.03, sub=5); lathe([(0.3, 0.9), (0.34, 1.0), (0.32, 1.12), (0.25, 1.15)], iron, n=24); cork(0.24, 0.26, 0.22, (0, 0, 1.06)); tar = plain('#0E0A08', '#2A1A12', 0.25, 4, 0.03, coat=0.5, light=0.1); o = lathe([(0.0, 1.3), (0.16, 1.3), (0.27, 1.24), (0.3, 1.14)], tar, n=20, shape=lambda a, z, r: 1 + 0.1 * np.sin(a * 5) * (z < 1.28))
    f = [(0, 0, 1.25), (0.02, 0, 1.48), (0.2, -0.05, 1.68), (0.48, -0.1, 1.66), (0.72, -0.1, 1.72), (0.86, -0.08, 1.92)]; tube(f, 0.055, hemp, 18, 90, shape=rope, twist=30); tip = np.array(f[-1]); e = Mat('ember'); n = e.noise(9, 4); em = e.done(e.ramp(n, (0.35, '#5A1404'), (0.5, '#FF5A10'), (0.68, '#FFE08A')), 0.9, glow=e.ramp(n, (0.35, '#701000'), (0.5, '#FF6A18'), (0.7, '#FFE8A0')), glowp=3.5, light=0, ao=0); o = ball(em, tip, (0.1, 0.1, 0.13), 4); hot = Mat('spark'); h = hot.done('#FFD070', 0.9, glow=hot.ramp(hot.attr('u'), (0, '#FFE08A'), (0.4, '#FF9A20'), (1, '#E84A08')), glowp=2.2, light=0, ao=0); r = random.Random(6); S = []
    for _ in range(26): d = unit(np.array((r.gauss(0.1, 1), r.gauss(-0.2, 0.7), r.gauss(0.55, 0.9)))); l = r.uniform(0.16, 0.5); b = tip + d * r.uniform(0.06, 0.16); S.append(([b, b + d * l * 0.5 + (0, 0, 0.0), b + d * l - (0, 0, 0.07 * l)], [0.022, 0.016, 0.004]))
    tubes(S, h, 5, 6); l = bpy.data.lights.new('fire', 'POINT'); l.energy, l.color, l.shadow_soft_size = 14, rgb('#FF9A40'), 0.1; q = bpy.data.objects.new('fire', l); bpy.context.collection.objects.link(q); q.location = tip + (0, -0.15, 0.1); return 0, 20


def find():
    """Старый фонарь из чернёной латуни, внутри тёплый огонёк."""
    br = metal('#5E4424', '#C89A50', 0.34, 2.2, lit='#FFE2A0', wear=0.7, rust=0.06, rustc='#4E6A52', spots='#2A2A1E'); ir = metal('#4A4644', '#9A948C', 0.42, 3, 0.15, lit='#E0DCD4')
    lathe([(0, 0), (0.74, 0), (0.8, 0.05), (0.78, 0.14), (0.72, 0.2), (0.72, 0.46), (0.68, 0.56), (0.5, 0.64), (0.36, 0.68), (0.34, 0.84), (0.42, 0.88), (0.42, 0.95), (0, 0.95)], br, n=0, sides=120, sharp=0.5); lathe([(0.3, 2.06), (0.46, 2.1), (0.48, 2.2), (0.34, 2.28), (0.3, 2.5), (0.38, 2.54), (0.52, 2.62), (0.5, 2.68), (0.3, 2.78), (0.12, 2.86), (0, 2.88)], br, n=0, sides=120, sharp=0.5)
    a = glass('#FFE8C0', '#8A6A3A', 0.16, 0.8); lathe([(0.37, 0.94), (0.5, 1.1), (0.6, 1.4), (0.56, 1.72), (0.42, 1.98), (0.36, 2.1)], a, n=60, sharp=2); fl = Mat('flame'); u = fl.xyz()[2]; ff = fl.done('#FFB040', 0.9, glow=fl.ramp(fl.step(u, 1.0, 1.75), (0, '#FF7A18'), (0.35, '#FFD060'), (0.7, '#FFF4C0'), (1, '#FFB040')), glowp=4.5, light=0, ao=0); lathe([(0.0, 1.0), (0.1, 1.05), (0.16, 1.22), (0.12, 1.45), (0.05, 1.65), (0, 1.78)], ff, n=40); lathe([(0, 0.95), (0.12, 0.95), (0.1, 1.05), (0, 1.06)], br)
    w = Mat('warm'); e = w.new('Emission'); tr = w.new('BsdfTransparent'); mx = w.new('MixShader'); e.inputs[0].default_value = (*rgb('#FF9A30'), 1); e.inputs[1].default_value = 1.6; w.t.links.new(w.step(w.facing(0.5), 0.75, 0.0, 0, 0.5), mx.inputs[0]); w.t.links.new(tr.outputs[0], mx.inputs[1]); w.t.links.new(e.outputs[0], mx.inputs[2]); w.t.links.new(mx.outputs[0], w.out.inputs[0]); o = ball(w.m, (0, 0, 1.45), (0.5, 0.5, 0.58), 5); o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
    for s in (-1, 1): tube([(s * 0.66, 0, 0.3), (s * 0.86, 0, 0.42), (s * 0.9, 0, 0.9), (s * 0.9, 0, 1.8), (s * 0.84, 0, 2.3), (s * 0.5, 0, 2.48), (s * 0.3, 0, 2.5)], 0.075, br, 18, 90); tube([(s * 0.9, -0.1, 1.9), (s * 0.9, 0.1, 1.9)], 0.06, ir, 12, 6)
    tube([(-0.9, 0, 1.9), (-1.0, 0, 2.3), (-0.8, 0, 2.9), (-0.35, 0, 3.22), (0.35, 0, 3.22), (0.8, 0, 2.9), (1.0, 0, 2.3), (0.9, 0, 1.9)], 0.035, ir, 10, 90); tube([(-0.3, 0, 3.235), (0.3, 0, 3.235)], [0.075, 0.09, 0.075], wood('#4A2410', '#84481E', '#B87436', 0, (0, 0.2), 14), 16, 20)
    for z in (1.28, 1.66): tube([((0.64 if z < 1.5 else 0.6) * math.cos(q), (0.64 if z < 1.5 else 0.6) * math.sin(q), z) for q in np.linspace(0, tau, 50)], 0.02, ir, 8, 120)
    l = bpy.data.lights.new('fire', 'POINT'); l.energy, l.color, l.shadow_soft_size = 30, rgb('#FFA040'), 0.15; q = bpy.data.objects.new('fire', l); bpy.context.collection.objects.link(q); q.location = (0, -0.3, 1.4); return -14, 14


def hourglass():
    """Песочные часы: точёное дерево, стекло, золотой песок."""
    oak = wood('#3E1C0C', '#7E4420', '#B87640', 2, (0.2, -0.5), 9, 0.35, coat=0.3, wear=0.4); cap = wood('#3E1C0C', '#7E4420', '#B87640', 0, (0.1, -0.7), 9, 0.35, coat=0.3, wear=0.4); s = Mat('sand'); n = s.noise(40, 3); sand = s.done(s.ramp(s.add(s.mul(n, 0.5), s.mul(s.noise(3, 4), 0.5)), (0.3, '#C08434'), (0.7, '#F8D488')), 0.9, bump=((n, 0.01),), light=0, ao=0.2, glow='#D89A40', glowp=0.12)
    for z, d in ((0, 1), (3.0, -1)): lathe([(0, z), (0.92, z), (1.0, z + d * 0.05), (1.0, z + d * 0.15), (0.94, z + d * 0.2), (0.86, z + d * 0.22), (0.86, z + d * 0.28), (0.7, z + d * 0.31), (0, z + d * 0.31)], cap, sides=120, sharp=0.5)
    g = glass('#E8F0EE', '#7E9690', 0.07, 0.8); pr = [(0.5, 0.3), (0.66, 0.46), (0.68, 0.78), (0.5, 1.16), (0.2, 1.42), (0.085, 1.5), (0.2, 1.58), (0.5, 1.84), (0.68, 2.22), (0.66, 2.54), (0.5, 2.7)]; lathe(pr, g, n=120, sharp=2); q = spline(pr, 200); q[:, 0] -= 0.03
    lo = q[q[:, 1] < 0.72]; lathe(np.r_[[(0, 0.33)], lo, [(0.45, 0.86), (0.2, 1.02), (0.05, 1.1), (0, 1.11)]], sand, sides=90, sharp=2); up = q[(q[:, 1] > 1.52) & (q[:, 1] < 2.02)]; lathe(np.r_[[(0, 1.5)], up, [(0.4, 1.99), (0.12, 1.9), (0, 1.86)]], sand, sides=90, sharp=2); tube([(0, 0, 1.52), (0, 0, 1.05)], 0.018, sand, 8, 6)
    for k in range(4): a = k * tau / 4 + 0.5; lathe([(0.07, 0.3), (0.1, 0.36), (0.06, 0.44), (0.085, 0.7), (0.1, 1.1), (0.065, 1.36), (0.12, 1.5), (0.065, 1.64), (0.1, 1.9), (0.085, 2.3), (0.06, 2.56), (0.1, 2.64), (0.07, 2.7)], oak, (0.82 * math.cos(a), 0.82 * math.sin(a), 0), n=90, sides=24)
    return 0, 14


def home():
    """Кирпичный дом под дранкой, крыльцо, труба, тёплые окна."""
    b = Mat('wall'); x, y, z = b.xyz(); t = b.new('TexBrick'); b.put(t.inputs['Vector'], b.vec(b.add(x, y), z, 0)); t.inputs['Scale'].default_value = 3.6; t.inputs['Mortar Size'].default_value = 0.03; t.inputs['Color1'].default_value = (*rgb('#8E4028'), 1); t.inputs['Color2'].default_value = (*rgb('#BC6A44'), 1); t.inputs['Mortar'].default_value = (*rgb('#C8AC88'), 1); col = b.mix(b.mul(b.step(b.noise(2, 5), 0.45, 0.7), 0.4), t.outputs[0], '#6A2C1C'); wall = b.done(col, 0.9, bump=((b.inv(t.outputs['Fac']), 0.03), (b.noise(12, 4), 0.02)), light=0.25, lit='#F0B890', ao=0.5)
    tm = wood('#3E2414', '#6E4628', '#A0744A', 2, (0.2, 0.3), 9); sh = Mat('shingle'); q = sh.attr('tint'); n = sh.noise(12, 4, stretch=(4, 0.5, 0.5)); roof = sh.done(sh.ramp(sh.add(sh.mul(q, 0.75), sh.mul(n, 0.3)), (0.15, '#4A3426'), (0.5, '#7E5E44'), (0.9, '#B8946C')), 0.85, bump=((n, 0.02),), light=0.15, ao=0.3); warm = Mat('lamp'); g = warm.ramp(warm.noise(1.5, 2), (0.3, '#FF9A30'), (0.7, '#FFE08A')); lit = warm.done(g, 0.4, glow=g, glowp=1.6, light=0, ao=0); dark = plain('#2A140C', '#4A2414', 0.6, 3, 0.02)
    W, D, H, top = 2.5, 1.7, 1.25, 2.15; block((W, D, H), wall, (0, 0, H / 2), bevel=0.02)
    for s in (-1, 1): o = plate([(-D / 2, H - 0.05), (D / 2, H - 0.05), (0, top)], 0.12, wall, 0.01); o.matrix_world = place((s * (W / 2 - 0.06), 0, 0), (0, 0, 90))
    r = random.Random(5); V = []; sl = math.atan2(top - H, D / 2); ln = math.hypot(top - H, D / 2) + 0.3; F = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]; cb = np.array([(i, j, k) for i in (-0.5, 0.5) for j in (-0.5, 0.5) for k in (-0.5, 0.5)])
    def shingles(ax, width, length, rows, M):
        for i in range(rows):
            x = -width / 2 + (i % 2) * 0.06
            while x < width / 2: w = r.uniform(0.11, 0.2); p = cb * (w - 0.012, length / rows * 1.5, 0.05) @ np.array(place((0, 0, 0), (r.uniform(4, 8), r.uniform(-2, 2), r.uniform(-2, 2))))[:3, :3].T + (x + w / 2, -(i + 0.5) * length / rows + r.uniform(-0.02, 0.02), r.uniform(0, 0.02)); V.append((p @ np.array(M)[:3, :3].T + np.array(M)[:3, 3], F)); x += w
    for s in (0, 180): shingles(0, W + 0.4, ln, 8, place((0, 0, 0), (0, 0, s)) @ place((0, 0, top + 0.06), (math.degrees(sl), 0, 0)))
    shingles(0, 1.5, 0.75, 4, place((0.0, -D / 2 - 0.0, H + 0.03), (20, 0, 0))); o = clump(V, roof); o.data.shade_flat(); tube([(-W / 2 - 0.2, 0, top + 0.1), (W / 2 + 0.2, 0, top + 0.1)], 0.07, tm, 10, 10)
    for x in (-0.66, 0.66): block((0.1, 0.1, 1.05), tm, (x, -D / 2 - 0.62, 0.53), bevel=0.015)
    block((1.5, 0.1, 0.1), tm, (0, -D / 2 - 0.62, 1.05), bevel=0.015); block((1.55, 0.8, 0.12), wood('#4E3420', '#85603E', '#B08A5E', 0, (-3, 2), 5), (0, -D / 2 - 0.35, 0.05), bevel=0.02); block((0.52, 0.08, 0.95), dark, (0, -D / 2, 0.56), bevel=0.02); block((0.62, 0.06, 1.02), tm, (0, -D / 2, 0.58), bevel=0.01)
    def window(M):
        k0 = mark(); block((0.44, 0.05, 0.5), lit, (0, 0, 0), bevel=0)
        for a in ((0.56, 0.1, 0.07, 0, 0.27), (0.6, 0.14, 0.08, 0, -0.28), (0.07, 0.1, 0.56, -0.24, 0), (0.07, 0.1, 0.56, 0.24, 0), (0.035, 0.08, 0.5, 0, 0), (0.44, 0.08, 0.035, 0, 0.03)): block(a[:3], tm, (a[3], -0.01, a[4]), bevel=0.01)
        group(k0, M)
    for x in (-0.92, 0.92): window(place((x, -D / 2, 0.68)))
    window(place((-W / 2, 0, 0.72), (0, 0, -90))); block((0.42, 0.42, 1.2), wall, (0.72, 0.28, 2.0), bevel=0.015); block((0.52, 0.52, 0.12), wall, (0.72, 0.28, 2.58), bevel=0.02)
    gr = Mat('grass'); gm = gr.done(gr.ramp(gr.attr('tint'), (0, '#4A5A22'), (1, '#A8AC50')), 0.8, light=0, ao=0.2); L = []
    for _ in range(420): s = r.choice((0, 1, 2)); x, y = (r.uniform(-1.4, -0.75) if r.random() < 0.5 else r.uniform(0.75, 1.4), r.uniform(-1.05, -0.88)) if s < 2 else (-W / 2 - r.uniform(0.03, 0.2), r.uniform(-0.9, 0.85)); h = r.uniform(0.08, 0.24); L.append(([(x, y, 0), (x + r.uniform(-0.06, 0.06), y - r.uniform(0, 0.08), h)], [0.02, 0.004]))
    tubes(L, gm, 4, 4); return 32, 24


ALL = {f.__name__: f for f in (yarrow, herbs, jimsonweed, bandage, antidote, medkit, whiskey, powder_bomb, find, hourglass, home)}
