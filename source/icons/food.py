"""Еда и урожай."""
from kit import *


def crust(seed=0):
    m = Mat('crust'); z = m.attr('score'); n = m.noise(2.5, 6, 0.6, move=(seed, 0, 0)); f = m.noise(14, 5, 0.7)
    col = m.ramp(m.add(m.mul(n, 0.7), m.mul(f, 0.3)), (0.3, '#6A3212'), (0.5, '#A8601F'), (0.72, '#D99A48')); flour = m.mul(m.step(m.noise(5, 7, 0.75, move=(4, seed, 0)), 0.5, 0.68), m.step(m.xyz()[2], 0.25, 0.75))
    col = m.mix(m.mul(flour, 0.6), col, '#F2DEBB'); col = m.mix(z, col, m.ramp(f, (0.3, '#D9A25A'), (0.7, '#F6DDA6')))
    return m.done(col, 0.55, bump=((f, 0.03), (m.noise(40, 3), 0.008)), light=0, sss=0.08, sub='#E0A060')


def crumb():
    m = Mat('crumb'); v = m.voro(9, feature='SMOOTH_F1'); f = m.noise(12, 5); hole = m.step(m.voro(7, feature='F1'), 0.28, 0.12)
    return m.done(m.mix(m.mul(hole, 0.5), m.ramp(f, (0.3, '#E4C48C'), (0.7, '#FBEBC6')), '#B98A4C'), 0.85, bump=((m.inv(hole), 0.05), (v, 0.03)), sss=0.25, sub='#F0C080', light=0)


def glaze(dark, light, /, rough=0.25, **k):
    m = Mat('glaze'); n = m.noise(2, 5); f = m.noise(20, 4); return m.done(m.mix(m.mul(m.step(f, 0.58, 0.7), 0.5), m.ramp(n, (0.3, dark), (0.7, light)), dark), rough, bump=((n, 0.02), (f, 0.004)), coat=0.4, **k)


def food():
    """Круглый хлеб, ломоть и миска похлёбки."""
    def loaf(at, size, turn):
        o = ball(None, sub=7); c = get(o); z = c[:, 2]; c[:, 2] = np.where(z < 0, z * 0.45, z * 0.8); x, y = c[:, 0], c[:, 1]; top = np.clip(c[:, 2] * 1.6, 0, 1)
        s = np.zeros(len(c))
        for a in (-0.5, 0.0, 0.5): w = 0.07 * np.sqrt(np.maximum(1 - (y / 0.75) ** 2, 0)); s = np.maximum(s, np.clip(1 - np.abs(x - a - 0.12 * y + 0.03 * np.sin(y * 9)) / np.maximum(w, 1e-3) * 0.8, 0, 1))
        s = np.minimum(1, s * 1.8) * top; put(o, c); o.data.materials.append(crust()); r = fbm(c, 1.5, 3); c = c + normals(o) * (-0.075 * s + 0.05 * r + 0.02 * fbm(c, 6, 3) + 0.05 * top * (1 - s))[:, None]; put(o, c); setattr_(o, 'score', s * 0.9); o.matrix_world = place(at, (0, 0, turn), size)
    loaf((-0.25, 0.45, 0.42), (1.15, 0.92, 0.95), 24)
    bowl = glaze('#54301C', '#9A5E34'); lathe([(0.0, 0), (0.34, 0), (0.36, 0.05), (0.52, 0.16), (0.66, 0.36), (0.7, 0.55), (0.74, 0.6), (0.69, 0.62), (0.63, 0.55), (0.58, 0.4), (0, 0.38)], bowl, (0.62, -0.72, 0), n=70, shape=lambda a, z, r: 1 + 0.008 * np.sin(a * 3 + z * 9))
    m = Mat('soup'); n = m.noise(4, 6); soup = m.done(m.ramp(n, (0.3, '#7E2E08'), (0.7, '#CC6A18')), 0.12, bump=((n, 0.03),), coat=0.6, light=0); lathe([(0, 0.53), (0.64, 0.53)], soup, (0.62, -0.72, 0))
    r = random.Random(4); cols = [glaze('#8A4A1E', '#C98238', 0.3, sss=0.1), glaze('#4A1E10', '#7E3A20', 0.3), glaze('#D9A648', '#F2D68C', 0.3, sss=0.2), glaze('#46682A', '#7C9C40', 0.3)]
    spots = [(0.05, 0.05, 1, 0.19), (-0.3, 0.12, 0, 0.16), (0.3, 0.2, 2, 0.17), (0.28, -0.2, 0, 0.17), (-0.15, -0.28, 2, 0.17), (-0.02, 0.38, 1, 0.16), (-0.42, -0.14, 1, 0.14), (0.08, -0.45, 3, 0.09), (0.46, 0.0, 3, 0.1), (-0.2, 0.0, 3, 0.08), (0.12, 0.22, 3, 0.08)]
    for k, (x, y, c, s) in enumerate(spots): boulder(cols[c], (s, s * 0.9, s * 0.75), (0.62 + x, -0.72 + y, 0.57), 8, k, 0.6, 0.8, 0.05, 2, (k * 40, 20, k * 70), 4)
    return 0, 32


def meat():
    """Сырой стейк на косточке: срез с жилками жира, белая кромка."""
    ring = spline([(-1.15, -0.1), (-1.02, 0.5), (-0.5, 0.86), (0.15, 0.9), (0.75, 0.72), (1.1, 0.3), (1.12, -0.25), (0.75, -0.62), (0.3, -0.72), (0.0, -1.0), (-0.45, -1.05), (-0.95, -0.72)], 260, True); cen = np.array((0.0, 0.0))
    nr = 90; t = np.linspace(0, 1, nr)[:, None, None]; q = cen + (ring - cen)[None] * t; P2 = q.reshape(-1, 2)
    def seg(p, a, b, w): a, b = np.array(a), np.array(b); h = np.clip(((p - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)[:, None]; return np.linalg.norm(p - a - h * (b - a), axis=1) - w
    wob = 0.03 * fbm(np.c_[P2, P2[:, 0] * 0], 3, 3); d = np.minimum(seg(P2, (-0.98, 0.34), (0.5, 0.18), 0.085), seg(P2, (-0.28, 0.3), (-0.2, -0.55), 0.06)); d = np.minimum(d, seg(P2, (-1.0, 0.36), (-0.75, 0.33), 0.15)) + wob
    edge = np.repeat(1 - np.linspace(0, 1, nr), len(ring)) * 1.0; dist = np.min(np.linalg.norm(P2[:, None] - ring[None, ::2], axis=2), axis=1)
    bone = np.clip(0.5 - d / 0.03, 0, 1); fat = np.clip(0.5 - (dist - 0.075 - 0.06 * fbm(np.c_[P2, P2[:, 0] * 0 + 3], 1.6, 3) - 0.06 * (P2[:, 1] > 0.3)) / 0.025, 0, 1)
    seam = np.abs(fbm(np.c_[P2 * (1, 1.25), P2[:, 0] * 0 + 5], 1.5, 4)); vein = np.clip(1 - seam / 0.05, 0, 1) * 0.9; seam2 = np.abs(fbm(np.c_[P2, P2[:, 0] * 0 + 9], 3.6, 4)); vein = np.maximum(vein, np.clip(1 - seam2 / 0.055, 0, 1) * np.clip(fbm(np.c_[P2, P2[:, 0] * 0 + 1], 1.3, 2) * 3 + 0.5, 0, 1) * 0.75); skirt = np.clip(1 - np.abs(d - 0.05) / 0.04, 0, 1); vein = skirt * 0.8
    hgt = 0.05 * np.sqrt(np.clip(dist / 0.2, 0, 1)) - 0.05 + 0.018 * fbm(np.c_[P2, P2[:, 0] * 0], 2, 3) + 0.012 * bone - 0.003 * vein
    m = Mat('steak'); f = m.noise(5, 6, stretch=(1, 2.5, 1)); g = m.noise(26, 4, stretch=(0.4, 1.6, 1)); red = m.ramp(m.add(m.mul(f, 0.75), m.mul(g, 0.25)), (0.3, '#5A070C'), (0.5, '#96141A'), (0.72, '#C22E2A')); w = m.ramp(f, (0.3, '#E0B07C'), (0.7, '#FBE6C4'))
    l1 = m.step(m.math('ABSOLUTE', m.sub(m.noise(1.5, 5, 0.55, (1, 1.3, 0.01), 0.6, move=(2, 1, 0)), 0.5)), 0.014, 0.002); l2 = m.step(m.math('ABSOLUTE', m.sub(m.noise(3.6, 5, 0.6, (1, 1.2, 0.01), 0.8, move=(7, 3, 0)), 0.5)), 0.022, 0.004); l2 = m.mul(l2, m.step(m.noise(1.7, 2, move=(4, 4, 0)), 0.45, 0.62)); v = m.math('MAXIMUM', m.math('MAXIMUM', l1, m.mul(l2, 0.85)), m.mul(m.attr('vein'), 0.8)); col = m.mix(m.mul(v, 0.9), red, '#F2C0AA'); col = m.mix(m.attr('fat'), col, w); col = m.mix(m.attr('bone'), col, m.ramp(m.noise(16, 4), (0.35, '#C49A74'), (0.6, '#F6E6C8'))); flesh = m.done(col, 0.3, bump=((g, 0.012), (f, 0.02)), sss=0.15, sub='#E04030', coat=0.45, coatr=0.18, light=0)
    th = 0.42; base = len(ring); top = np.c_[P2[:, 0], P2[:, 1], hgt + th]; rings = [top]
    at = {'vein': [vein], 'fat': [fat], 'bone': [bone]}; n = len(ring); nx = unit(ring - cen)
    for k in np.linspace(0, math.pi, 14)[1:]:
        rings.append(np.c_[ring + nx * 0.075 * math.sin(k), np.full(n, th / 2 - 0.05 + (th / 2 + 0.0) * math.cos(k))]); at['vein'].append(np.zeros(n)); at['fat'].append(np.full(n, 0.97)); at['bone'].append(np.clip(1 - np.linalg.norm(ring - np.array((-1.08, 0.35)), axis=1) / 0.25, 0, 1))
    V = np.concatenate(rings); o = mesh(V, faces(nr + 13, n, cv=True), flesh, attrs={k: np.concatenate(v) for k, v in at.items()})
    o.matrix_world = place((0, 0, 0), (30, 0, 0)); return -18, 26, 0


def straw(n=520, seed=2, r0=0.85, r1=1.32, h=0.42):
    r = random.Random(seed); L = []
    for k in range(n):
        a = r.uniform(0, tau); q = r.random(); R = r0 + (r1 - r0) * q; z = h * (q ** 1.5) * r.uniform(0.1, 1.1) - 0.1; s = r.uniform(0.25, 0.75); pts = []; d = r.choice((-1, 1)); tilt = r.uniform(-0.14, 0.16); out = r.uniform(-0.1, 0.22) * r.random()
        for t in (0, 0.5, 1): b = a + d * s * t; pts.append(((R + out * t) * math.cos(b), (R + out * t) * math.sin(b), z + tilt * t + 0.05 * math.sin(t * 3)))
        w = r.uniform(0.012, 0.026); L.append((pts, [w, w, w * 0.6]))
    m = Mat('straw'); t = m.attr('tint'); return tubes(L, m.done(m.ramp(t, (0, '#7A5220'), (0.45, '#B98A3C'), (0.8, '#E0BE6C'), (1, '#F2DDA0')), 0.6, ao=0.25, light=0, shade='#3A2418'), 5, 8)


def eggs():
    straw(620, 2, 0.86, 1.3, 0.5); straw(260, 5, 0.25, 0.95, 0.12); lathe([(0, -0.16), (0.8, -0.14), (1.1, 0.06), (1.18, 0.2), (1.0, 0.16), (0.7, 0.0), (0, -0.05)], plain('#4A3014', '#8A6428', 0.9, 8), n=40)
    for k, (at, turn, dark, light, dot) in enumerate((((-0.42, -0.1, 0.38), (18, -24, 30), '#D9A97E', '#F0CDA6', 0.3), ((0.42, 0.02, 0.4), (10, 26, -10), '#EFE4D0', '#FFFaf0', 0.1), ((0.02, -0.52, 0.34), (-46, 8, 4), '#B87448', '#DB9E6C', 0.55), ((0.02, 0.45, 0.42), (10, 4, 0), '#C88E62', '#E8BD92', 0.3))):
        m = Mat('egg'); s = m.step(m.noise(22, 3, 0.7, move=(k, k, 0)), 0.63, 0.72); col = m.mix(m.mul(s, dot), m.ramp(m.noise(1.6, 3, move=(k, 0, 0)), (0.3, dark), (0.7, light)), '#7A4426')
        t = np.linspace(0, math.pi, 50); lathe(np.c_[0.44 * np.sin(t) * (1 - 0.13 * np.cos(t)), -0.58 * np.cos(t)], m.done(col, 0.38, bump=((m.noise(60, 2), 0.003),), sss=0.2, sub='#FF9060', light=0, ao=0.45)).matrix_world = place(at, turn)
    r = random.Random(9); tubes([([(a := r.uniform(0, tau)) and ((0.95 * math.cos(a)), 0.95 * math.sin(a), 0.2), (0.75 * math.cos(a + 0.3), 0.75 * math.sin(a + 0.3), 0.3), (0.62 * math.cos(a + 0.7), 0.62 * math.sin(a + 0.7), 0.22)], 0.014) for _ in range(36)], plain('#A87C34', '#EFD389', 0.6, light=0))
    return 0, 34


def grain_ear(at, turn, size=1, seed=0, stem=1.3):
    """Колос пшеницы с остями."""
    gold = plain('#9A6420', '#EBC468', 0.45, 7, 0.01, light=0, sss=0.1); k0 = mark(); V, F = unit_ball(10, 8); parts, hair = [], []
    for k in range(20):
        t = k / 20; z = t * 0.95; a = (k % 2) * math.pi + (k // 2 % 2) * 0.9 + seed; w = 0.085 * (1 - 0.45 * t); c = np.array((math.cos(a) * w, math.sin(a) * w, z)); d = unit(np.array((math.cos(a) * 0.45, math.sin(a) * 0.45, 1)))
        M = np.array(Vector(d).to_track_quat('Z', 'Y').to_matrix()); parts.append(((V * (0.062, 0.062, 0.12) * (1 - 0.25 * t)) @ M.T + c, F)); hair.append(([c + d * 0.08, c + d * 0.35, c + d * 0.62 + np.array((0, 0, 0.05))], [0.009, 0.006, 0.002]))
    clump(parts, gold); tubes(hair, gold, 4, 6); tube([(0, 0, 0.9), (0, 0, 0), (0.03, 0, -stem / 2), (0.1, 0, -stem)], 0.022, gold, 8, 20); group(k0, place(at, turn, size))


def flour():
    """Открытый мешок муки, совок и колосья."""
    jute = weave('#9A7A4C', '#DCC394', 190, ratio=0.5, bump=0.008, light=0, ao=0.5); fold = lambda a, z, r: 1 + 0.04 * np.sin(a * 9 + 1.5 * np.sin(z * 4)) * np.clip((z - 0.5) * 2, 0, 1) + 0.03 * np.sin(a * 3 + z * 3) + 0.02 * np.sin(a * 5 - z * 5)
    o = lathe([(0, 0), (0.7, 0.0), (0.88, 0.1), (0.96, 0.42), (0.92, 0.85), (0.82, 1.18), (0.85, 1.34), (0.97, 1.4), (1.03, 1.3), (0.98, 1.17), (0.9, 1.12)], jute, sides=200, n=130, shape=fold); warp(o, 0.05, 1.7, 4, 2)
    white = Mat('flour'); n = white.noise(5, 7, 0.6); fm = white.done(white.ramp(n, (0.3, '#E9DCC4'), (0.65, '#FFFBF0')), 0.95, bump=((n, 0.05), (white.noise(30, 4), 0.01)), sss=0.2, sub='#FFE0C0', light=0, shade='#8C7A74')
    o = lathe([(0, 1.72), (0.18, 1.68), (0.5, 1.5), (0.84, 1.27), (0.9, 1.2)], fm, sides=120, n=60); warp(o, 0.07, 2.4, 5, 4)
    oak = wood('#5E3616', '#9A6430', '#C88F50', 1, (0.1, 0.4), 9); k0 = mark(); tube([(0, 0.05, 0.03), (0, -0.35, 0.06), (0, -0.72, 0.03)], [(0.07, 0.06), (0.05, 0.045), (0.085, 0.07)], oak, 16, 24, round=0.06)
    a = np.linspace(0, math.pi, 30); u = np.linspace(0, 1, 30); A, U = np.meshgrid(a, u, indexing='ij'); W = 0.27 * np.minimum(1, (U * 3.2 + 0.02)) ** 0.5; sheet(np.stack([np.cos(A) * W, 0.72 * U, -np.sin(A) * W * 0.8 * (1 - 0.35 * U) + 0.06], -1), oak, thick=0.045); o = ball(fm, (0, 0.42, 0.05), (0.2, 0.3, 0.12), 5); warp(o, 0.1, 3, 4); group(k0, place((0.32, -0.3, 1.66), (24, 0, 145), 1.05))
    grain_ear((-0.5, -1.06, 0.5), (-6, -12, 0), 0.82, 1, 0.45); grain_ear((-0.3, -1.12, 0.42), (-4, 24, 10), 0.82, 2, 0.4)
    return 0, 26


def corn():
    """Початок с настоящими рядами зёрен, раскрытая обёртка."""
    m = Mat('kern'); t = m.attr('tint'); n = m.noise(9, 3); kern = m.done(m.ramp(m.add(m.mul(t, 0.6), m.mul(n, 0.4)), (0.15, '#E09A10'), (0.5, '#F6BE1C'), (0.85, '#FFE060')), 0.26, sss=0.3, sub='#FFB020', coat=0.3, light=0, ao=0.16, shade='#A85A10'); V, F = unit_ball(12, 9)
    def box(v): return np.sign(v) * np.abs(v) ** 0.72
    def cob(at, turn, size, open_):
        k0 = mark(); K = []; r = random.Random(int(size * 100)); L = 2.3; rad = lambda z: 0.5 * (1 - 0.55 * max(0, z / L - 0.35) ** 1.7 * 1.6) * (1 - 0.25 * max(0, 0.12 - z / L) * 6)
        for row in range(14):
            z = 0.06
            while z < L - 0.03:
                R = rad(z); w = R * tau / 14 * 0.53; h = 0.08 * (0.8 + 0.2 * R / 0.5); a = (row + 0.15 * math.sin(z * 2)) * tau / 14; v = box(V) * (0.1, w * r.uniform(0.94, 1.02), h * 1.04); v = v + (R - 0.01 + r.uniform(-0.006, 0.006), 0, 0); K.append((np.c_[v[:, 0] * math.cos(a) - v[:, 1] * math.sin(a), v[:, 0] * math.sin(a) + v[:, 1] * math.cos(a), v[:, 2] + z], F)); z += h * 1.86
        clump(K, kern); lathe([(0, -0.05), (0.3, 0), (0.44, 0.3), (0.44, 1), (0.32, 1.75), (0.1, 2.25), (0, 2.32)], plain('#A86A10', '#D99A28', 0.5))
        husk = Mat('husk'); s = husk.attr('side'); al = husk.attr('along'); ln = husk.math('ABSOLUTE', husk.math('SINE', husk.mul(s, 24))); n = husk.noise(3, 4)
        hm = husk.done(husk.mix(husk.mul(ln, 0.25), husk.ramp(husk.add(husk.mul(al, 0.55), husk.mul(n, 0.45)), (0.2, '#C9D07A'), (0.5, '#8FAE3E'), (0.85, '#57822A')), '#E6E8A8'), 0.5, bump=((ln, 0.02),), sss=0.25, sub='#A0D040', light=0, shade='#2E3E1E')
        for a, b, ln_, w in open_:
            T = np.linspace(0, 1, 50); S = np.linspace(-1, 1, 21); TT, SS = np.meshgrid(T, S, indexing='ij'); W = w * np.sin(np.pi * np.clip(0.16 + 0.84 * TT, 0, 1)) ** 0.8; ang = a + SS * W / 0.5; R = 0.52 + b * np.maximum(TT - 0.18, 0) ** 1.5 + 0.02 * np.abs(SS) + 0.02 * np.sin(TT * 12 + a * 5); z = -0.22 + ln_ * TT * (1 - 0.2 * b * TT); R = R * np.minimum(1, 0.35 + TT * 4.5)
            sheet(np.stack([R * np.cos(ang), R * np.sin(ang), z], -1), hm, thick=0.018, attrs={'side': SS.ravel(), 'along': TT.ravel()})
        tube([(0, 0, -0.18), (0, 0, -0.34), (0.05, 0, -0.5)], [0.17, 0.11, 0.1], hm, 14, 12); rr = random.Random(5); tubes([([(0, 0, L - 0.05), (rr.uniform(-0.1, 0.1), rr.uniform(-0.1, 0.1), L + 0.15), (rr.uniform(-0.28, 0.28), rr.uniform(-0.28, 0.28), L + rr.uniform(0.15, 0.35))], [0.012, 0.01, 0.005]) for _ in range(40)], plain('#8A4A1A', '#D9A050', 0.5, light=0)); group(k0, place(at, turn, size))
    cob((0.1, 0, 0), (0, 0, 0), 1, ((-2.9, 0.75, 1.9, 0.5), (-0.25, 0.8, 1.9, 0.5), (1.5, 0.4, 1.9, 0.6), (-2.2, 0.35, 1.15, 0.45), (-1.0, 0.4, 1.0, 0.42)))
    return 0, 12, -32, False


def beans():
    """Раскрытый стручок и горка пёстрой фасоли."""
    V, F = unit_ball(28, 20)
    def bean(k=1.0): v = V * (0.3, 0.17, 0.17); v = np.c_[v[:, 0], v[:, 1], v[:, 2] - 0.9 * v[:, 0] ** 2 + 0.03]; v[:, 2] += 0.05 * np.exp(-(v[:, 0] / 0.09) ** 2) * (V[:, 2] < 0); return v * k
    m = Mat('bean'); t = m.attr('tint'); base = m.ramp(t, (0, '#C98E62'), (0.3, '#E9CBA4'), (0.62, '#DDAE82'), (0.66, '#7A2018'), (0.85, '#9C3424'), (1, '#5A1612')); s = m.step(m.noise(9, 4, 0.7, stretch=(1, 1, 1.4)), 0.54, 0.6); pale = m.step(t, 0.66, 0.64)
    dry = m.done(m.mix(m.mul(s, pale), base, '#7A3420'), 0.24, coat=0.35, sss=0.08, light=0, ao=0.3, shade='#3A2420'); r = random.Random(12); B = []
    pos = [(x * 0.44 + (y % 2) * 0.22 + r.uniform(-0.05, 0.05), y * 0.33 + r.uniform(-0.04, 0.04), 0.1) for x in range(-3, 4) for y in range(-2, 3) if (x * 0.44 / 1.35) ** 2 + (y * 0.33 / 0.8) ** 2 < 1] + [(x * 0.42 + 0.2 * (y % 2) + r.uniform(-0.05, 0.05), y * 0.33 + 0.1, 0.33) for x in range(-2, 2) for y in range(-1, 2)] + [(x * 0.4 + 0.05, r.uniform(-0.1, 0.25), 0.54) for x in range(-1, 2)] + [(-0.1, 0.1, 0.72)]
    for p in pos: M = np.array(place((0, 0, 0), (r.uniform(-50, 50), r.uniform(-22, 22), r.uniform(0, 360))))[:3, :3]; B.append((bean(r.uniform(0.9, 1.08)) @ M.T + p, F))
    for p, q in (((1.45, -0.72, 0.08), 30), ((-1.2, -0.95, 0.08), 150), ((0.55, -1.12, 0.08), 80)): M = np.array(place((0, 0, 0), (20, 0, q)))[:3, :3]; B.append((bean() @ M.T + np.array(p), F))
    clump(B, dry)
    k0 = mark(); T = np.linspace(0, 1, 90); S = np.linspace(-1, 1, 25); TT, SS = np.meshgrid(T, S, indexing='ij'); L = 3.1; W = np.minimum(1, np.minimum(TT * 7, (1 - TT) * 6)) ** 0.6 * (1 + 0.1 * np.cos((TT * 7 - 0.5) * tau)); xs = (TT - 0.5) * L
    pod = Mat('pod'); n = pod.noise(3, 5); ln = pod.noise(14, 4, stretch=(0.15, 1, 1)); skin = pod.done(pod.ramp(pod.add(pod.mul(n, 0.7), pod.mul(ln, 0.3)), (0.3, '#4E7422'), (0.55, '#84A83A'), (0.78, '#C4CC6A')), 0.4, bump=((ln, 0.015),), sss=0.3, sub='#A0D040', light=0.2, ao=0.3, shade='#2A3A1A', radius=0.015)
    for s, op in ((1, 0.55), (-1, 0.35)):  # две створки, раскрытые как лодочка
        a = np.pi * (0.5 + 0.5 * SS) * 0.5; y = s * (0.03 + 0.23 * W * np.sin(a) * (1 + op * 0.45)); z = -0.27 * W * np.cos(a) * (1 - 0.15 * op) + 0.02 * np.sin(a) ** 6; sheet(np.stack([xs, y, z + 0.16 * (xs / 1.5) ** 2], -1), skin, thick=0.035)
    fresh = Mat('fresh'); fm = fresh.done(fresh.ramp(fresh.noise(3, 4), (0.3, '#B9C46A'), (0.7, '#EEF0BE')), 0.25, sss=0.35, sub='#C0E060', coat=0.4, light=0, ao=0.25, shade='#4A5A24')
    for k in range(6): x = (k + 0.5) / 6 * 2.62 - 1.31; clump([(bean(0.74 * (1 - 0.18 * abs(x) / 1.3)) * (1.22, 1.15, 1.1) + (x, 0, -0.05 + 0.16 * (x / 1.5) ** 2), F)], fm)
    tube([(-1.52, 0, 0.17), (-1.68, 0, 0.26), (-1.78, 0.02, 0.42)], [0.06, 0.035, 0.045], skin, 10, 14); tube([(1.53, 0, 0.17), (1.68, 0, 0.27), (1.74, 0, 0.36)], [0.04, 0.02, 0.006], skin, 10, 14); group(k0, place((-0.1, -0.35, 0.95), (28, -16, 14), 0.98))
    return 0, 34


def potato():
    """Две целых картофелины и половинка со светлым срезом."""
    m = Mat('peel'); n = m.noise(2.4, 6, 0.65); f = m.noise(16, 5, 0.7); dirt = m.step(m.noise(3, 7, 0.75, move=(5, 0, 0)), 0.55, 0.72); dot = m.step(m.voro(13), 0.13, 0.07); col = m.ramp(m.add(m.mul(n, 0.7), m.mul(f, 0.3)), (0.3, '#7E4E22'), (0.5, '#AE7A3C'), (0.72, '#D2A25C')); col = m.mix(m.mul(dirt, 0.55), col, '#5E3A1E'); col = m.mix(m.mul(dot, 0.6), col, '#6A4220'); peel = m.done(m.mix(m.mul(m.attr('eye'), 0.7), col, '#4E2E16'), 0.55, bump=((f, 0.018), (dot, 0.01)), sss=0.06, light=0, ao=0.45)
    def tater(at, size, turn, seed, cut=None):
        o = ball(peel, sub=6); c = get(o); d = unit(c); r = random.Random(seed); e = np.zeros(len(c)); k = 1 + 0.16 * fbm(d, 0.9, 2, seed)
        for _ in range(8): q = unit(np.array([r.gauss(0, 1) for _ in range(3)])); w = np.linalg.norm((d - q) * (1, 1, 1.0), axis=1); e = np.maximum(e, np.exp(-(w / 0.07) ** 2)); k -= 0.055 * np.exp(-(w / 0.09) ** 2) - 0.02 * np.exp(-((w - 0.17) / 0.05) ** 2)
        c = d * k[:, None] * np.array(size)
        if cut: h = c[:, 0]; c[:, 0] = np.minimum(h, cut)
        put(o, c); setattr_(o, 'eye', e * (c[:, 0] < (cut or 9) - 1e-4)); o.matrix_world = place(at, turn)
        if cut:
            fl = Mat('flesh'); n = fl.noise(3, 4); rim = fl.step(fl.attr('u'), 0.86, 0.93); rim2 = fl.step(fl.attr('u'), 0.965, 0.99); fm = fl.done(fl.mix(rim2, fl.mix(fl.mul(rim, 0.5), fl.ramp(n, (0.3, '#F0D68A'), (0.7, '#FFF1BE')), '#D9B25A'), '#9A6A34'), 0.28, bump=((fl.noise(20, 4), 0.008),), sss=0.35, sub='#FFD060', coat=0.35, light=0, ao=0)
            a = np.linspace(0, tau, 120, endpoint=False); q = np.c_[np.sqrt(1 - (cut / size[0]) ** 2) * np.cos(a), np.sqrt(1 - (cut / size[0]) ** 2) * np.sin(a)]; dd = np.c_[np.full(120, cut / size[0]), q]; k = 1 + 0.16 * fbm(dd, 0.9, 2, seed); ring = dd * k[:, None] * np.array(size) * 1.0; R = np.linspace(0, 1, 40)[:, None, None]; P = ring[None] * R; P[..., 0] = cut + 0.004 + 0.012 * (1 - R[..., 0] ** 6); s = sheet(P, fm, cv=True); s.matrix_world = o.matrix_world
    tater((-0.5, 0.35, 0.55), (0.95, 0.66, 0.62), (10, -8, 24), 3); tater((0.78, 0.25, 0.48), (0.78, 0.58, 0.55), (0, 6, -28), 8); tater((0.12, -0.72, 0.48), (0.8, 0.56, 0.54), (0, -14, -58), 5, 0.18)
    return 0, 28


def calyx(at, size=1, seed=0, tone=('#3A5A1C', '#86A83E')):
    g = leafy(*tone, '#B4C870', 5, 0.5); r = random.Random(seed); k0 = mark()
    for k in range(5): leaf(g, r.uniform(0.5, 0.68), 0.1, lambda t: np.sin(np.pi * np.clip(t * 0.85 + 0.15, 0, 1)) ** 0.8, (0, 0, 0), (r.uniform(-12, 12), r.uniform(-14, 4), k * 72 + r.uniform(-12, 12)), r.uniform(-0.3, 0.45), 0.35, seed=k)
    tube([(0, 0, -0.03), (0.02, 0, 0.14), (0.1, 0.03, 0.3)], [0.06, 0.045, 0.06], g, 10, 14); group(k0, place(at, (0, 0, 0), size))


def tomato():
    """Два помидора и половинка."""
    m = Mat('tom'); n = m.noise(1.3, 3); st = m.step(m.xyz()[2], 0.15, 0.62); col = m.ramp(n, (0.3, '#8A0A05'), (0.5, '#BE1607'), (0.72, '#D82E0C')); col = m.mix(m.mul(st, 0.45), col, '#E8701E'); skin = m.done(col, 0.16, bump=((m.noise(2.5, 3), 0.02),), sss=0.18, sub='#FF3010', coat=0.5, coatr=0.06, light=0, ao=0.5, shade='#4A1420')
    lobes = lambda k, s: (lambda a, z, r: 1 + 0.035 * np.sin(a * k + s) * np.clip(z + 0.5, 0, 1) + 0.015 * np.sin(a * 3 + s * 2)); th = np.linspace(0.0, math.pi, 90); r = np.sin(th) ** 0.82; z = 0.78 * np.cos(th) - 0.2 * np.exp(-(r / 0.3) ** 2) * (np.cos(th) > 0) + 0.08 * np.exp(-(r / 0.25) ** 2) * (np.cos(th) < 0); prof = np.c_[r, z]
    for at, turn, s, k in (((-0.5, 0.35, 0.72), (6, -14, 20), 0.96, 5), ((0.85, 0.5, 0.6), (-4, 16, 70), 0.8, 6)): k0 = mark(); lathe(prof, skin, shape=lobes(k, k), sides=140); calyx((0, 0, 0.62), 1.4, k); group(k0, place(at, turn, s))
    k0 = mark(); low = prof[z < 0.0]; low[0, 1] = 0; lathe(low, skin, shape=lobes(5, 2), sides=140)
    nr, na = 110, 300; R = np.linspace(0, 1, nr)[:, None]; A = np.linspace(0, tau, na, endpoint=False)[None]; rim = 1 + 0.035 * np.sin(A * 5 + 2) * 0.5 + 0.015 * np.sin(A * 3 + 4); R2 = R * np.ones_like(A); P = np.stack([R * np.cos(A) * rim * 0.995, R * np.sin(A) * rim * 0.995, 0 * R2], -1); q = P.reshape(-1, 3); nz = fbm(q, 2.2, 3).reshape(nr, na)
    f = (A * 5 / tau + 0.08 * np.sin(R * 5) + 0.05 * nz) % 1; sep = np.minimum(f, 1 - f) * R2 * 1.25; gel = np.clip((sep - 0.085) / 0.03, 0, 1) * np.clip((0.82 - R2 + 0.03 * nz) / 0.03, 0, 1) * np.clip((R2 - 0.3 - 0.04 * nz) / 0.03, 0, 1); seeds = np.zeros((nr, na)); rr = random.Random(3)
    for i in range(5):
        for j in range(8): a = (i + 0.5 + rr.uniform(-0.3, 0.3)) / 5 * tau; b = rr.uniform(0.42, 0.76); x, y = b * math.cos(a), b * math.sin(a); ca, sa = math.cos(a), math.sin(a); dx, dy = P[..., 0] - x, P[..., 1] - y; seeds = np.maximum(seeds, np.clip(1.6 - np.hypot((dx * ca + dy * sa) / 0.055, (dy * ca - dx * sa) / 0.032), 0, 1))
    seeds *= gel; P[..., 2] = -0.045 * gel + 0.05 * np.minimum(seeds, 1) + 0.008 * nz; c = Mat('cut'); n = c.noise(6, 5); col = c.ramp(n, (0.3, '#C8301C'), (0.7, '#E5623C')); col = c.mix(c.mul(c.step(c.attr('u'), 0.28, 0.1), 0.6), col, '#F2B088'); col = c.mix(c.attr('gel'), col, c.ramp(n, (0.3, '#A81C08'), (0.7, '#DC5016'))); col = c.mix(c.attr('seed'), col, '#F5D98E'); col = c.mix(c.step(c.attr('u'), 0.95, 0.98), col, '#B81A0C')
    sheet(P, c.done(col, c.mix(c.attr('gel'), 0.28, 0.07), sss=0.25, sub='#FF4020', coat=0.6, coatr=0.05, light=0, ao=0.1, shade='#7A2018'), cv=True, attrs={'gel': gel.ravel(), 'seed': np.minimum(seeds, 1).ravel()}); group(k0, place((0.15, -0.78, 0.42), (62, 0, -10), 0.82))
    return 0, 24


def carrot():
    """Пучок из трёх морковок с ажурной ботвой."""
    m = Mat('car'); n = m.noise(3, 4); rg = m.noise(9, 4, 0.7, stretch=(0.35, 0.35, 2.2)); cut = m.step(rg, 0.6, 0.68); z = m.xyz()[2]; col = m.ramp(m.add(m.mul(n, 0.6), m.mul(rg, 0.4)), (0.3, '#B84A0A'), (0.5, '#E4701A'), (0.72, '#F7963A')); col = m.mix(m.mul(cut, 0.5), col, '#8E3A0C'); col = m.mix(m.step(z, 1.02, 1.2), col, '#7E7A2A'); skin = m.done(col, 0.34, bump=((m.inv(cut), 0.02), (rg, 0.012)), sss=0.18, sub='#FF7010', coat=0.25, light=0, ao=0.4, shade='#4A1C20')
    g = leafy('#86B83C', '#D4EC74', '#E8F8A8', 1, 0.5, 0.6); stem = plain('#5A8228', '#A5C25A', 0.45, 3, light=0); r = random.Random(2)
    for k, (x, y, a, s, ln) in enumerate(((-0.42, 0.1, -13, 1, 1), (0.5, 0.12, 15, 0.95, 0.96), (0.03, -0.3, 2, 1.08, 1.1))):
        k0 = mark(); o = lathe([(0, 1.16), (0.12, 1.17), (0.3, 1.1), (0.4, 0.9), (0.39, 0.6), (0.32, 0.1), (0.24, -0.4), (0.14, -0.9), (0.05, -1.3), (0.012, -1.6)], skin, sides=90, n=150, shape=lambda a, z, r, k=k: 1 + 0.04 * np.sin(z * 23 + 2 * np.sin(a + k)) * np.sin(a * 2 + z * 3) + 0.03 * np.sin(a * 3 + k)); c = get(o); c[:, 0] += 0.07 * np.sin(c[:, 2] * 1.6 + k * 2); put(o, c)
        tubes([([(0.3 * math.cos(q), 0.3 * math.sin(q), zz), (0.42 * math.cos(q), 0.42 * math.sin(q), zz - 0.06)], [0.008, 0.002]) for q, zz in [(r.uniform(3.3, 6), r.uniform(-0.3, 0.6)) for _ in range(6)]], skin, 4, 4)
        for j in range(4):  # черешки с перистыми листьями
            q = j * tau / 4 + r.uniform(-0.3, 0.3); e = r.uniform(0.45, 0.8); h = r.uniform(0.95, 1.3); p = spline([(0.05 * math.cos(q), 0.05 * math.sin(q), 1.1), (0.2 * e * math.cos(q), 0.2 * e * math.sin(q), 1.5), (e * math.cos(q) * 0.9, e * math.sin(q) * 0.7, 1.1 + h)], 24); tube(p, np.linspace(0.034, 0.01, 24), stem, 8, smooth=False)
            for i in range(7, 24, 3):
                for sd in (-1, 1):
                    w = 0.38 * math.sin(math.pi * (i - 5) / 19.5) + 0.08; d = unit(p[i] - p[i - 1]); leaf(g, w * 1.3, w * 0.5, None, p[i], (r.uniform(-30, 30), -35 - r.uniform(0, 20), math.degrees(math.atan2(d[1], d[0])) + sd * 75 + r.uniform(-15, 15)), 0.3, 0.2, teeth=4, tooth=0.45, n=18, m=5)
        group(k0, place((x, y, 0), (-4, a, r.uniform(0, 90) * 0), (s, s, s * ln * 0.86)))
    twine = plain('#8A6A3A', '#D9BC84', 0.9, 20, 0.02)
    for z in (1.06, 1.13, 1.2): tube([(0.34 * math.cos(q) * 1.1 + 0.03, 0.27 * math.sin(q) - 0.02, z + 0.03 * math.sin(q + z * 9)) for q in np.linspace(0, tau, 24)], 0.032, twine, 8, 60)
    return 0, 10, 24, False


def pumpkin():
    """Тыква: глубокие дольки, сухая плодоножка, усик и лист."""
    m = Mat('pump'); n = m.noise(1.8, 5); g = m.attr('groove'); f = m.noise(8, 5, 0.65); col = m.ramp(m.add(m.mul(n, 0.65), m.mul(f, 0.35)), (0.3, '#B85404'), (0.52, '#E07E0E'), (0.75, '#F2AA30')); col = m.mix(m.mul(g, 0.6), col, '#8A3206'); col = m.mix(m.mul(m.step(f, 0.6, 0.7), 0.25), col, '#FFD48A'); sk = m.done(col, 0.36, bump=((f, 0.015), (m.noise(30, 3), 0.004)), sss=0.14, sub='#FF8010', coat=0.22, light=0, ao=0.5, shade='#4E1E1E')
    N = 11; th = np.linspace(0, math.pi, 120); r = np.sin(th) ** 0.75 * 1.2; z = 0.86 * np.cos(th) - 0.26 * np.exp(-(r / 0.42) ** 2) * (th < 1.6) + 0.12 * np.exp(-(r / 0.4) ** 2) * (th > 1.6); A = np.linspace(0, tau, 330, endpoint=False)[None]; A2 = A + 0.07 * np.sin(A * 2 + 1) + 0.04 * np.sin(A * 5); gr = np.abs(np.cos(A2 * N / 2)); dip = (1 - gr) ** 2.2
    k = 1 - 0.17 * dip + 0.03 * np.sin(A * 3 + 1); R = r[:, None] * k; Z = z[:, None] * (1 - 0.06 * dip) + 0.03 * np.sin(A * 2); o = sheet(np.stack([R * np.cos(A), R * np.sin(A), Z], -1), sk, cv=True, attrs={'groove': np.broadcast_to(dip ** 0.8 * 1.3, (120, 330)).ravel()}); warp(o, 0.03, 1.4, 3, 2)
    st = Mat('stem'); n = st.noise(9, 5, stretch=(1, 1, 0.25)); sm = st.done(st.ramp(n, (0.3, '#4A4A1E'), (0.55, '#8A8440'), (0.75, '#C4B878')), 0.75, bump=((n, 0.04),), light=0.15); tube([(0, 0, 0.5), (0.01, 0, 0.78), (0.06, -0.03, 1.02), (0.22, -0.08, 1.24), (0.4, -0.1, 1.32)], [0.3, 0.16, 0.115, 0.11, 0.15], sm, 60, 50, shape=lambda a, t: 1 + 0.17 * np.cos(a * 5), twist=1.2)
    lf = leafy('#33501E', '#7C9A3C', '#B8C878', 6, 0.55); leaf(lf, 1.15, 0.6, lambda t: (np.sin(np.pi * t ** 0.6) ** 0.6) * (1 - 0.18 * np.abs(np.sin(t * 9))), (0.18, -0.15, 0.92), (0, 14, -22), 0.55, 0.16, teeth=11, tooth=0.05, wave=0.05, n=90, m=25)
    t = np.linspace(0, 1, 90); tube(np.c_[-0.1 - 0.75 * t + 0.09 * np.cos(t * 30) * t, -0.2 - 0.6 * t, 0.86 + 0.35 * np.sin(t * 2.6) - 0.35 * t * t + 0.09 * np.sin(t * 30) * t], np.linspace(0.028, 0.01, 90), plain('#5A7A28', '#9CB658', 0.5, light=0), 8, smooth=False)
    return 10, 24


def berries():
    """Три ежевики и лист."""
    V, F = unit_ball(16, 11)
    def mat(dark, mid, light, sub): m = Mat('dr'); t = m.attr('tint'); n = m.noise(4, 3); return m.done(m.ramp(m.add(m.mul(t, 0.55), m.mul(n, 0.45)), (0.2, dark), (0.5, mid), (0.85, light)), 0.14, sss=0.25, sub=sub, coat=0.6, coatr=0.05, light=0, ao=0.14, shade='#3A1030')
    black, red = mat('#170612', '#3A1030', '#6A2048', '#A02060'), mat('#5E0618', '#A61230', '#DC3A48', '#FF2040'); cup = leafy('#4A6A24', '#98B44C', '#C4D480', 3, 0.5)
    def berry(at, turn, size, mt, seed):
        k0 = mark(); r = random.Random(seed); K = []; H = 1.5
        for i, z in enumerate(np.linspace(0.06, H - 0.12, 8)):
            R = 0.52 * math.sqrt(max(0.05, 1 - (max(0, z - 0.42) / (H - 0.42)) ** 2.2)) * min(1, 0.8 + z * 0.5); n = max(4, int(R * tau / 0.27))
            for j in range(n): a = (j + 0.5 * (i % 2) + r.uniform(-0.1, 0.1)) * tau / n; s = r.uniform(0.135, 0.165); K.append((V * (s, s, s * 1.02) + (R * math.cos(a), R * math.sin(a), z + r.uniform(-0.02, 0.02)), F))
        K.append((V * 0.15 + (0, 0, H - 0.04), F)); clump(K, mt); lathe([(0, 0), (0.42, 0.05), (0.45, 0.5), (0.3, 1.1), (0, 1.35)], mt); rr = random.Random(seed)
        tubes([((lambda a, z, R: [(R * math.cos(a), R * math.sin(a), z), ((R + 0.07) * math.cos(a), (R + 0.07) * math.sin(a), z + 0.04)])(rr.uniform(0, tau), rr.uniform(0.2, 1.1), 0.62), [0.006, 0.003]) for _ in range(30)], plain('#8A6030', '#D9B070', light=0), 4, 3)
        for q in range(5): leaf(cup, 0.52, 0.13, None, (0, 0, -0.06), (0, 6, q * 72 + 20), 0.3, 0.2, n=24, m=7)
        tube([(0, 0, 0), (0.02, 0, -0.25), (0.1, 0, -0.5)], [0.07, 0.04, 0.045], cup, 10, 12); group(k0, place(at, turn, size))
    berry((-0.28, 0.25, 1.05), (150, 0, -38), 1.06, black, 1); berry((0.42, 0.3, 1.0), (140, 0, 44), 0.98, red, 2); berry((0.12, -0.35, 0.72), (118, 0, 4), 0.98, black, 3)
    lf = leafy('#2C4E20', '#6E9440', '#B0C878', 7, 0.5)
    for at, turn, L in (((0.15, 0.4, 1.0), (15, -12, 24), 1.35), ((0.0, 0.4, 1.05), (-15, -14, 150), 1.35), ((0.05, 0.5, 1.1), (0, -60, 84), 0.9)): leaf(lf, L, L * 0.36, lambda t: np.sin(np.pi * t ** 0.7) ** 0.75, at, turn, 0.5, 0.28, teeth=13, tooth=0.09, n=130, m=19)
    return 0, 26


def mushrooms():
    """Три гриба: шляпка сверху, пластинки снизу, клочок мха."""
    m = Mat('cap'); n = m.noise(2.2, 5); f = m.noise(12, 5, 0.65, stretch=(1, 1, 0.5)); u = m.attr('u'); col = m.ramp(m.add(m.add(m.mul(n, 0.5), m.mul(f, 0.25)), m.mul(u, 0.3)), (0.3, '#4A2A14'), (0.55, '#86552C'), (0.85, '#CFA468')); sc = m.step(m.noise(20, 4, 0.7), 0.56, 0.66); col = m.mix(m.mul(sc, 0.45), col, '#4A200C'); cap = m.done(col, 0.5, bump=((f, 0.014),), sss=0.12, sub='#D08040', coat=0.1, light=0, ao=0.45)
    g = Mat('gill'); gl = g.math('ABSOLUTE', g.math('SINE', g.mul(g.attr('v'), 70 * math.pi))); gill = g.done(g.ramp(gl, (0.1, '#8A6040'), (0.8, '#F2DCB6')), 0.7, bump=((gl, 0.05),), sss=0.2, sub='#E0A070', light=0, ao=0.6)
    s = Mat('stalk'); n = s.noise(6, 5, stretch=(1.6, 1.6, 0.25)); z = s.xyz()[2]; stalk = s.done(s.mix(s.step(z, 0.3, 0.0), s.ramp(n, (0.3, '#D0B48E'), (0.7, '#FBF0DA')), '#8A6238'), 0.65, bump=((n, 0.03),), sss=0.2, sub='#F0C090', light=0, ao=0.5)
    def shroom(at, turn, size, flat, seed):
        k0 = mark(); R = 0.85; w = lambda a, z, r: 1 + 0.05 * np.sin(a * 2 + seed) * r + 0.03 * np.sin(a * 5 + seed * 2) * r
        lathe([(0, 1.0 + 0.62 * flat), (0.3, 1.0 + 0.58 * flat), (0.62, 1.0 + 0.36 * flat), (0.82, 1.0 + 0.08 * flat), (R, 0.93), (0.8, 0.87), (0.74, 0.88)], cap, n=80, shape=w, sides=140); lathe([(0.77, 0.885), (0.5, 0.93), (0.16, 0.9)], gill, n=20, shape=w, sides=280)
        o = tube([(0.06, 0, 0), (0.02, 0.0, 0.35), (-0.02, 0, 0.7), (0, 0, 1.0)], [0.27, 0.2, 0.165, 0.19], stalk, 40, 50); warp(o, 0.03, 3, 3, seed); lathe([(0.17, 0.72), (0.27, 0.62), (0.31, 0.57), (0.25, 0.6), (0.17, 0.66)], stalk, n=24, shape=lambda a, z, r: 1 + 0.06 * np.sin(a * 7 + seed)); group(k0, place(at, turn, size))
    shroom((-0.25, 0.15, 0), (-10, -8, 0), 1.25, 0.95, 1); shroom((0.6, -0.1, 0), (-26, 30, 0), 0.95, 0.8, 3); shroom((-0.78, -0.35, 0), (-6, -14, 0), 0.62, 1.2, 5)
    r = random.Random(4); moss = Mat('moss'); mm = moss.done(moss.ramp(moss.attr('tint'), (0, '#33481A'), (0.6, '#6E8A2C'), (1, '#AEB850')), 0.7, light=0, sss=0.1, ao=0.2, shade='#2A3018')
    L = []
    for _ in range(700): a = r.uniform(0, tau); q = math.sqrt(r.random()); x, y = 1.0 * q * math.cos(a), 0.55 * q * math.sin(a) - 0.1; h = 0.24 * (1.1 - q) + 0.06; L.append(([(x, y, 0), (x + r.uniform(-0.06, 0.06), y + r.uniform(-0.06, 0.06), h * 0.6), (x + r.uniform(-0.12, 0.12), y + r.uniform(-0.12, 0.12), h)], [0.022, 0.018, 0.004]))
    tubes(L, mm, 4, 5); o = ball(plain('#3A2A18', '#5E5A24', 0.9, 6), (0, -0.1, -0.02), (0.95, 0.5, 0.1))
    return 0, 12


def onion():
    """Две золотистые луковицы и одна красная: тонкая шелуха с прожилками, сухая шейка."""
    def skin(dark, mid, light, seed):
        m = Mat('onion'); v = m.attr('v'); ln = m.math('ABSOLUTE', m.math('SINE', m.mul(v, 26 * math.pi))); n = m.noise(2.2, 5, move=(seed, 0, 0)); f = m.noise(9, 5, 0.6, stretch=(2, 2, 0.4)); col = m.ramp(m.add(m.mul(n, 0.7), m.mul(f, 0.3)), (0.3, dark), (0.5, mid), (0.74, light)); col = m.mix(m.mul(m.step(ln, 0.25, 0.0), 0.6), col, dark); return m.done(col, 0.28, bump=((ln, 0.012), (f, 0.006)), sss=0.15, sub='#FF9040', coat=0.35, light=0, ao=0.45)
    th = np.linspace(0.04, math.pi, 90); R = np.sin(th) ** 0.9; z = 0.84 * np.cos(th); R = np.maximum(R * (1 - 0.22 * np.clip((z - 0.25) / 0.6, 0, 1) ** 2), 0.09); prof = [(0.05, 1.38), (0.1, 1.2), (0.09, 1.02)] + list(zip(R, z)); straw1 = plain('#9A6A30', '#E6C88C', 0.8, 9)
    for k, (at, turn, s, tone) in enumerate((((-0.55, 0.4, 0.84), (4, -12, 20), 1.0, ('#8A4A12', '#C9822C', '#EDBE68')), ((0.72, 0.42, 0.78), (-6, 20, 90), 0.92, ('#4A0E28', '#8C2448', '#C76484')), ((0.05, -0.62, 0.7), (16, -34, 10), 0.84, ('#96521A', '#D69038', '#F4CC7C')))):
        k0 = mark(); lathe(prof, skin(*tone, k), sides=180, shape=lambda a, z, r, k=k: 1 + 0.02 * np.sin(a * 3 + k) + 0.012 * np.sin(a * 11 + k * 2)); r = random.Random(k); tubes([([(0.05 * math.cos(a), 0.05 * math.sin(a), 1.3), (0.1 * math.cos(a), 0.1 * math.sin(a), 1.48), (0.2 * math.cos(a), 0.2 * math.sin(a), 1.6)], [0.022, 0.015, 0.004]) for a in (r.uniform(0, tau) for _ in range(12))], straw1, 4, 5)
        tubes([([(0.03 * math.cos(a), 0.03 * math.sin(a), -0.82), (0.14 * math.cos(a), 0.14 * math.sin(a), -0.98), (0.22 * math.cos(a + 0.5), 0.22 * math.sin(a + 0.5), -1.04)], [0.012, 0.009, 0.003]) for a in (r.uniform(0, tau) for _ in range(40))], straw1, 4, 4); group(k0, place(at, turn, s))
    return 0, 22


def cabbage():
    """Кочан: плотные листья с белыми жилками, наружные отогнуты."""
    g = leafy('#4E7A3A', '#A9CC78', '#EEF4D0', 7, 0.45, sss=0.2, glow=0.06); k0 = mark(); core = ball(plain('#8FB45E', '#D4E6A4', 0.45, 3, sss=0.2), (0, 0, 0.95), (0.9, 0.88, 0.84)); warp(core, 0.05, 2, 4, 3)
    wide = lambda t: np.sin(np.pi * np.clip(t * 0.86 + 0.07, 0, 1)) ** 0.5
    def wrap(a0, lean, size, seed, out):
        # лист лежит на шаре: снизу вверх, край волнистый
        nu, nv = 60, 70; u = np.linspace(0, 1, nu)[:, None]; v = np.linspace(-1, 1, nv)[None]; w = wide(u) * 0.95; th = math.pi - 0.35 - u * lean; ph = a0 + v * w / np.maximum(np.sin(th), 0.35); curl = out * np.clip(u - 0.45, 0, 1) ** 2 * 2 + 0.12 * np.abs(v) ** 3 * out; R = size + curl + 0.035 * np.sin(v * 13 + seed) * np.abs(v) ** 2 + 0.03 * np.sin(u * 9 + seed) * np.abs(v); P = np.stack([R * np.sin(th) * np.cos(ph), R * np.sin(th) * np.sin(ph), 0.95 + 0.95 * R * np.cos(th)], -1)
        m = Mat('wrap'); a, b = m.attr('cu'), m.attr('cv'); ab = m.math('ABSOLUTE', b); rib = m.step(ab, 0.09, 0.02); side = m.step(m.math('ABSOLUTE', m.math('SINE', m.mul(m.sub(m.mul(a, 1.3), m.mul(ab, 0.7)), 6 * math.pi))), 0.16, 0.0); vein = m.math('MAXIMUM', rib, m.mul(side, 0.6)); n = m.noise(3, 5, move=(seed, 0, 0)); col = m.ramp(n, (0.3, '#5E8C3E' if out > 0.25 else '#7FAA50'), (0.7, '#A6CC6C' if out > 0.25 else '#C6E08E')); col = m.mix(m.mul(vein, 0.75), col, '#F0F6D8'); mt = m.done(col, 0.42, bump=((vein, 0.05), (n, 0.02)), sss=0.2, sub='#C0E060', coat=0.15, light=0, ao=0.5, shade='#2C4A20')
        sheet(P, mt, thick=0.03, attrs={'cu': np.broadcast_to(u, (nu, nv)).ravel(), 'cv': np.broadcast_to(v, (nu, nv)).ravel()})
    for k, (a, lean, size, out) in enumerate(((-1.5, 2.5, 0.95, 0.02), (-2.6, 2.3, 0.98, 0.08), (-0.4, 2.35, 0.98, 0.08), (1.6, 2.4, 0.98, 0.05), (-2.0, 1.55, 1.04, 0.5), (-0.95, 1.5, 1.05, 0.55), (0.2, 1.7, 1.04, 0.5), (-3.2, 1.7, 1.04, 0.5), (1.4, 1.9, 1.04, 0.4))): wrap(a, lean, size, k * 1.7, out)
    group(k0, place((0, 0, 0), (8, -6, 0))); return 0, 24


def beet():
    """Пучок свёклы с ботвой и половинка с кольцами."""
    m = Mat('beet'); n = m.noise(2, 5); f = m.noise(12, 5, 0.65, stretch=(1, 1, 2.5)); col = m.ramp(m.add(m.mul(n, 0.6), m.mul(f, 0.4)), (0.3, '#3A0A1E'), (0.5, '#6E1638'), (0.74, '#A03A5A')); col = m.mix(m.mul(m.step(f, 0.6, 0.72), 0.35), col, '#7A5238'); skin = m.done(col, 0.5, bump=((f, 0.02), (n, 0.02)), sss=0.1, sub='#FF3060', light=0, ao=0.45)
    th = np.linspace(0.15, 2.7, 70); prof = list(zip(np.sin(th) ** 0.9 * 0.98, 0.9 * np.cos(th))) + [(0.3, -0.98), (0.14, -1.2), (0.06, -1.5), (0.02, -1.85)]; stem = plain('#7A1232', '#C4385A', 0.35, 6, coat=0.3); lf = leafy('#2E5A26', '#6E9A44', '#B8325A', 7, 0.45)
    for k, (at, turn, s) in enumerate((((-0.6, 0.35, 0.3), (-8, 14, 0), 0.82), ((0.45, 0.5, 0.25), (-4, -12, 50), 0.78))):
        k0 = mark(); lathe(prof, skin, sides=140, shape=lambda a, z, r, k=k: 1 + 0.03 * np.sin(a * 2 + k) + 0.015 * np.sin(z * 22 + a)); r = random.Random(k)
        for j in range(5):
            a = j * tau / 5 + k; L = r.uniform(1.0, 1.25); o = (0.42 * math.cos(a), 0.42 * math.sin(a)); tube([(0.08 * math.cos(a), 0.08 * math.sin(a), 0.82), (0.16 * math.cos(a), 0.16 * math.sin(a), 1.25), (o[0], o[1], 1.55)], [0.07, 0.055, 0.04], stem, 10, 14); leaf(lf, L, L * 0.3, lambda t: np.sin(np.pi * t ** 0.75) ** 0.7, (o[0] * 0.95, o[1] * 0.95, 1.5), (0, -58, math.degrees(a)), 0.45, 0.25, wave=0.06, n=70, m=17, seed=j)
        group(k0, place(at, turn, s))
    k0 = mark(); low = [(0.0, 0.0)] + [(a, b) for a, b in prof if b < 0]; lathe(low, skin, sides=120); nr, na = 90, 160; R = np.linspace(0, 1, nr)[:, None]; A = np.linspace(0, tau, na, endpoint=False)[None]; P = np.stack([0.975 * R * np.cos(A), 0.975 * R * np.sin(A), 0.015 + 0.01 * np.sin(R * 40) * np.ones_like(A)], -1); c = Mat('rings'); u = c.attr('q'); nn = c.noise(5, 4); ring = c.math('ABSOLUTE', c.math('SINE', c.add(c.mul(u, 5 * math.pi), c.mul(nn, 0.9)))); col = c.mix(ring, '#C4406A', '#6A0E34'); col = c.mix(c.step(u, 0.94, 1.0), col, '#3A0A1E'); sheet(P, c.done(col, 0.2, bump=((ring, 0.01),), sss=0.2, sub='#FF2060', coat=0.5, light=0, ao=0.1), cv=True, attrs={'q': np.broadcast_to(R, (nr, na)).ravel()}); group(k0, place((0.1, -0.72, 0.1), (60, 0, 12), 0.74)); return 0, 20


def chicken():
    """Ощипанная тушка на доске, ножки вверх."""
    from kit import wood
    m = Mat('skin'); n = m.noise(2.2, 5); v = m.voro(26, feature='SMOOTH_F1'); col = m.ramp(n, (0.3, '#D08E5C'), (0.5, '#EDBE8C'), (0.75, '#FADFB6')); pores = m.step(v, 0.22, 0.05); col = m.mix(m.mul(pores, 0.25), col, '#C87A4E'); skin = m.done(col, 0.38, bump=((pores, 0.012), (n, 0.02)), sss=0.3, sub='#FF8050', coat=0.25, light=0, ao=0.5, shade='#7A3420'); bone = plain('#C8A070', '#FFF0D0', 0.4, 5)
    k0 = mark(); body = ball(None, sub=7); c = get(body); x, y, z = c.T; w = 1 - 0.3 * np.clip(x, 0, 1) ** 2 - 0.25 * np.clip(-x, 0, 1); c = np.c_[x * 1.3, y * 0.95 * w, z * 0.78 * w + 0.16 * np.exp(-((y / 0.3) ** 2)) * np.clip(z, 0, 1)]; put(body, c); body.data.materials.append(skin)
    for s in (-1, 1):
        o = tube([(0.25, s * 0.78, 0.05), (0.68, s * 0.84, 0.36), (1.05, s * 0.66, 0.34)], [0.4, 0.43, 0.25], skin, 40, 40, round=1); warp(o, 0.03, 3, 3, 4)
        o = tube([(1.0, s * 0.68, 0.34), (1.35, s * 0.5, 0.6), (1.68, s * 0.36, 0.86)], [0.25, 0.22, 0.1], skin, 36, 40, round=1); ball(bone, (1.74, s * 0.34 - 0.04, 0.92), 0.11); ball(bone, (1.76, s * 0.34 + 0.06, 0.88), 0.1)
        o = tube([(-0.72, s * 0.66, 0.05), (-0.3, s * 0.98, -0.02), (0.1, s * 0.96, 0.12), (-0.2, s * 1.04, 0.3)], [0.2, 0.17, 0.14, 0.08], skin, 30, 40, round=1)
    tw = plain('#B89A64', '#F0DEB0', 0.9, 9); tube([(1.45, -0.46, 0.66), (1.5, 0, 0.9), (1.45, 0.46, 0.66), (1.56, 0, 0.72)], 0.028, tw, 8, 60); group(k0, place((0, 0, 0.82), (0, 6, -38), 0.92))
    block((3.1, 1.9, 0.16), wood('#5A3218', '#9A6230', '#D09A58'), (0, 0, -0.06), (0, 0, -20), 0.06); lf = leafy('#2A5020', '#6E9A40', '#B0C878', 5, 0.45)
    for k in range(5): leaf(lf, 0.55, 0.2, None, (-0.75 + k * 0.07, -0.85 - k * 0.05, 0.06), (0, -14 - k * 6, 200 + k * 34), 0.3, 0.25, teeth=6, tooth=0.15, seed=k)
    return -8, 34


def bacon():
    """Брусок копчёной грудинки и три ломтика."""
    def meaty():
        m = Mat('bacon'); x, y, z = m.xyz(); n = m.noise(1.6, 4, 0.55, stretch=(0.5, 1, 1)); f = m.noise(14, 5, stretch=(0.3, 1, 2)); q = m.add(z, m.mul(m.sub(n, 0.5), 0.5)); s = m.math('SINE', m.mul(q, 11.5)); fat = m.step(s, -0.05, 0.25); red = m.ramp(f, (0.3, '#6E1410'), (0.7, '#B8402C')); col = m.mix(fat, red, m.ramp(f, (0.3, '#EBC294'), (0.7, '#FFEBCC'))); return m.done(col, 0.32, bump=((f, 0.01), (fat, 0.02)), sss=0.2, sub='#FF6040', coat=0.35, light=0, ao=0.35)
    meat1 = meaty(); rind = plain('#5A2812', '#A8602A', 0.5, 5, bump=0.03); k0 = mark(); block((1.9, 1.0, 0.95), meat1, (0, 0, 0), bevel=0.1, seg=5); o = block((1.93, 1.03, 0.12), rind, (0, 0, 0.47), bevel=0.05, seg=4); group(k0, place((0.1, 0.55, 0.62), (0, 0, 16)))
    for k, (x, y, t) in enumerate(((-0.9, -0.35, 0), (-0.25, -0.62, 0.9), (0.45, -0.85, 1.9))):
        nu, nv = 120, 30; u = np.linspace(-1, 1, nu)[:, None]; v = np.linspace(0, 1, nv)[None]; P = np.stack([np.broadcast_to(u * 1.0, (nu, nv)), 0.1 * np.sin(u * 5 + t) + 0.12 * (v - 0.5) * np.sin(u * 4 + t * 2), (v - 0.5) * 0.85 + 0.04 * np.sin(u * 7 + t)], -1); o = sheet(P, meat1, thick=0.06); o.matrix_world = place((x * 0.5, y - 0.12, 0.22 + k * 0.02), (-58, 0, 16 - k * 5), 0.95)
    return 0, 30


def tin(at, height, radius, label, title, small, seed=0, band='#F2E4C0', ink='#3A1A10', fruit=None):
    k0 = mark(); steel = metal('#6E726E', '#C9CCC4', 0.28, wear=0.3, ao=0.25); R, H = radius, height
    lathe([(0, 0.03), (R * 0.9, 0.03), (R * 0.93, 0), (R * 1.02, 0), (R * 1.02, 0.06), (R, 0.08), (R, H * 0.3), (R, H - 0.08), (R * 1.02, H - 0.06), (R * 1.02, H), (R * 0.95, H), (R * 0.92, H - 0.05), (R * 0.6, H - 0.05), (R * 0.56, H - 0.03), (R * 0.5, H - 0.05), (0, H - 0.05)], steel, sides=140); ball(metal('#55564E', '#9A9A90', 0.5), (0.05, 0, H - 0.05), (0.13, 0.13, 0.02))
    m = Mat('paper'); z = m.xyz()[2]; n = m.noise(3, 6, 0.65, move=(seed, 0, 0)); f = m.noise(30, 3); dark, light = label; col = m.ramp(n, (0.3, dark), (0.7, light)); edge = m.math('MAXIMUM', m.step(z, H * 0.16, H * 0.15), m.step(z, H * 0.84, H * 0.85)); col = m.mix(edge, col, m.ramp(n, (0.3, '#C79A3C'), (0.7, '#EBCB74'))); mid = m.mul(m.step(z, H * 0.34, H * 0.345), m.step(z, H * 0.66, H * 0.655)); col = m.mix(m.mul(mid, 0.95), col, m.ramp(n, (0.3, '#DCC592'), (0.7, band))); col = m.mix(m.mul(m.step(n, 0.62, 0.74), 0.25), col, '#7A5A34'); lathe([(R * 1.008, H * 0.1), (R * 1.012, H * 0.5), (R * 1.008, H * 0.9)], m.done(col, 0.6, bump=((f, 0.003), (n, 0.006)), light=0, ao=0.3), sides=140)
    pen = plain(ink, ink, 0.6, light=0); letters(title, pen, H * 0.17, (0, 0, H * 0.5), R * 1.02, squeeze=0.95); letters(small, plain('#F6E8C4', '#FFF6DC', 0.6, light=0), H * 0.085, (0, 0, H * 0.75), R * 1.02); group(k0, place(at, (0, 0, seed * 9 - 6))); return k0


def canned_peaches():
    """Жестянка персиков с этикеткой и половинки рядом."""
    tin((0, 0.35, 0), 2.1, 0.86, ('#B8481C', '#E88A3C'), 'PEACHES', 'YELLOW CLING', 1); m = Mat('peach'); n = m.noise(2.4, 5); z = m.xyz()[2]; col = m.ramp(n, (0.3, '#E07A18'), (0.7, '#FFC04C')); flesh = m.done(col, 0.14, bump=((n, 0.02),), sss=0.35, sub='#FF9020', coat=0.7, coatr=0.05, light=0, ao=0.3, shade='#A04010'); pit = plain('#A82E14', '#D8602A', 0.25, 8, coat=0.5)
    for at, turn, s in (((0.62, -0.78, 0.34), (30, -14, -20), 0.56), ((1.15, -0.2, 0.42), (150, 24, 30), 0.5)): k0 = mark(); lathe([(0, -0.8), (0.5, -0.72), (0.86, -0.42), (1, 0), (0.96, 0.07), (0.85, 0.09), (0.5, 0.08), (0.38, 0.02), (0.26, -0.14), (0, -0.2)], flesh, n=60, sides=90); lathe([(0.37, 0.025), (0.25, -0.13), (0, -0.185)], pit, n=20, sides=60); group(k0, place(at, turn, s))
    return 0, 16


def canned_beans():
    """Две жестянки фасоли, россыпь зёрен."""
    tin((-0.45, 0.45, 0), 1.9, 0.76, ('#2C4A34', '#56805A'), 'BEANS', 'BOSTON BAKED', 0); tin((0.72, 0.1, 0), 1.45, 0.66, ('#7A1C1C', '#B8403A'), 'BEANS', 'WITH PORK', 2); b = plain('#5A1A10', '#B0543A', 0.22, 5, coat=0.5); r = random.Random(5)
    for k in range(13): boulder(b, (0.17, 0.11, 0.1), (r.uniform(-1.0, 0.7), r.uniform(-0.95, -0.55), 0.09 + 0.05 * (k % 2)), 5, k, 0.85, 0.95, 0.01, 2, (r.uniform(-20, 20), r.uniform(-20, 20), r.uniform(0, 180)), 4)
    return 0, 16


def sardines():
    """Плоская жестянка с отогнутой крышкой, в масле лежат рыбки."""
    steel = metal('#6E7274', '#D6D8D2', 0.25, wear=0.3, ao=0.25); a = np.linspace(0, tau, 160, endpoint=False); sq = lambda w, d, p=4.5: np.c_[w * np.sign(np.cos(a)) * np.abs(np.cos(a)) ** (2 / p), d * np.sign(np.sin(a)) * np.abs(np.sin(a)) ** (2 / p)]; W, D = 1.45, 0.95
    rows = [np.c_[sq(W * k, D * k), np.full(160, z)] for k, z in ((0.001, 0), (0.94, 0), (1, 0.05), (1, 0.5), (1.04, 0.52), (1.04, 0.57), (0.985, 0.57), (0.97, 0.52), (0.95, 0.1), (0.001, 0.1))]; sheet(np.stack(rows), steel, cv=True, sharp=0.6); m = Mat('oil'); sheet(np.stack([np.c_[sq(W * k, D * k), np.full(160, 0.34)] for k in (0.001, 0.5, 0.965)]), m.done(m.ramp(m.noise(3, 3), (0.3, '#A8741C'), (0.7, '#DDB04A')), 0.06, coat=0.8, coatr=0.03, light=0, ao=0.1), cv=True)
    f = Mat('fish'); x, y, z = f.xyz(); n = f.noise(7, 5, stretch=(0.3, 1, 1)); v = f.voro(15, feature='F1'); col = f.ramp(f.add(z, f.mul(n, 0.12)), (0.30, '#F4EDD8'), (0.44, '#C9CDC8'), (0.52, '#5E7684'), (0.62, '#26384A')); skin = f.done(col, 0.18, bump=((v, 0.012),), metallic=0.25, coat=0.6, light=0, ao=0.4) if 'metallic' in Mat.done.__code__.co_varnames else f.done(col, 0.16, bump=((v, 0.012),), coat=0.7, light=0, ao=0.4)
    for k in range(6): yy = -0.72 + k * 0.29; tube([(-1.25, yy, 0.38), (-0.9, yy, 0.41), (0, yy + 0.02, 0.43), (0.8, yy, 0.4), (1.25, yy, 0.37)], [0.1, 0.17, 0.19, 0.13, 0.05], skin, 30, 70, round=1, shape=None)
    nu, nv = 70, 24; u = np.linspace(0, 1, nu)[:, None]; v = np.linspace(-1, 1, nv)[None]; ang = np.maximum(u - 0.25, 0) * 6.2; rad = 0.34; yy = np.where(u < 0.25, 0, 0) + 0; P = np.stack([np.broadcast_to(v * W * 0.97, (nu, nv)), D * 1.0 - 0.02 - rad * np.sin(ang) * (1 - 0.35 * u) * np.ones_like(v) + 0.0, 0.58 + np.minimum(u, 0.25) * 1.6 + rad * (1 - np.cos(ang)) * (1 - 0.35 * u) * np.ones_like(v)], -1); lid = Mat('lid'); n = lid.noise(3, 5); col = lid.ramp(n, (0.3, '#8E2A1C'), (0.7, '#CF5A34')); ed = lid.step(lid.math('ABSOLUTE', lid.attr('w')), 0.84, 0.86); sheet(P, lid.done(lid.mix(ed, col, '#E8C66C'), 0.35, coat=0.3, light=0, ao=0.3), thick=0.03, attrs={'w': np.broadcast_to(v, (nu, nv)).ravel()}); tube([(1.1, D - 0.1, 0.98), (1.75, D - 0.1, 1.0)], 0.05, steel, 12, 10); k0 = mark(); lathe([(0.13, -0.03), (0.2, 0), (0.13, 0.03), (0.13, -0.03)], steel); group(k0, place((1.8, D - 0.1, 1.0), (90, 0, 0)))
    return -16, 40


def jar(at, height, radius, inside, lid, label=None):
    k0 = mark(); R, H = radius, height; inside(R * 0.95, H); lathe([(0, 0), (R * 0.92, 0), (R, 0.08), (R, H * 0.78), (R * 0.93, H * 0.88), (R * 0.8, H * 0.94), (R * 0.8, H)], glass('#E4EEE8', '#7E988E', 0.03, 0.6), sides=120, n=60)
    if label: a = np.linspace(-0.62, 0.62, 50)[:, None]; z = np.linspace(H * 0.2, H * 0.62, 20)[None]; P = np.stack([R * 1.015 * np.sin(a) * np.ones_like(z), -R * 1.015 * np.cos(a) * np.ones_like(z), z * np.ones_like(a)], -1); sheet(P, plain('#D8C090', '#FAEECB', 0.7, 4, light=0), thick=0.01); letters(label, plain('#4A1A18', '#4A1A18', 0.7, light=0), H * 0.19, (0, 0, H * 0.41), R * 1.04)
    lid(R, H); group(k0, place(at))


def jam():
    """Баночка ягодного варенья под тряпичной крышкой, ягоды и ложка."""
    def inside(R, H):
        m = Mat('jam'); n = m.noise(4, 5); v = m.voro(5, feature='SMOOTH_F1'); col = m.ramp(m.add(m.mul(n, 0.5), m.mul(v, 0.5)), (0.25, '#3E0412'), (0.5, '#8C0E24'), (0.8, '#D4304A')); lathe([(0, 0.06), (R * 0.95, 0.07), (R, 0.14), (R, H * 0.77), (R * 0.9, H * 0.85), (0, H * 0.85)], m.done(col, 0.12, bump=((v, 0.04),), coat=0.6, light=0, ao=0.1, sss=0.2, sub='#FF2040'), sides=100, n=60)
    def lid(R, H):
        m = Mat('check'); x, y, z = m.xyz(); a = m.step(m.math('SINE', m.mul(x, 17)), -0.1, 0.1); b = m.step(m.math('SINE', m.mul(y, 17)), -0.1, 0.1); col = m.mix(m.mul(m.add(a, b), 0.5), '#F6ECD6', '#B8241E'); cloth = m.done(col, 0.9, bump=((m.noise(60, 2), 0.006),), light=0, ao=0.4); w = lambda a, z, r: 1 + 0.07 * np.sin(a * 14) * np.clip((H * 0.95 - z) * 6, 0, 1); lathe([(0, H + 0.1), (R * 0.6, H + 0.09), (R * 0.8, H + 0.04), (R * 0.86, H - 0.02), (R * 0.85, H * 0.93), (R * 1.02, H * 0.84), (R * 1.16, H * 0.74)], cloth, sides=200, n=80, shape=w); lathe([(R * 0.86, H * 0.955), (R * 0.9, H * 0.935), (R * 0.86, H * 0.915)], plain('#8A6430', '#DDBE80', 0.9, 12), sides=100)
    jar((0, 0.3, 0), 1.9, 0.84, inside, lid, 'JAM'); red = plain('#8A0A1C', '#E0304A', 0.16, 4, coat=0.7, sss=0.2, sub='#FF4060'); dark = plain('#1E0A26', '#5A2A60', 0.2, 4, coat=0.6)
    for k, (x, y, s) in enumerate(((-0.95, -0.55, 0.2), (-0.62, -0.78, 0.22), (-1.15, -0.2, 0.18), (0.7, -0.75, 0.2), (1.02, -0.5, 0.21), (-0.3, -0.95, 0.17))): ball(red if k % 2 else dark, (x, y, s * 0.9), s); calyx((x, y, s * 1.7), 0.3, k)
    return 0, 18


def pickles():
    """Банка солёных огурцов с укропом."""
    m = Mat('cuke'); n = m.noise(3, 5); ln = m.math('SINE', m.mul(m.attr('v'), 14 * math.pi)); col = m.ramp(m.add(n, m.mul(ln, 0.12)), (0.3, '#3E5A1C'), (0.55, '#7E9636'), (0.8, '#C4CC6C')); skin = m.done(col, 0.25, bump=((m.voro(7, feature='SMOOTH_F1'), 0.04),), coat=0.5, light=0, ao=0.35, sss=0.15, sub='#C0E040')
    def cuke(a, b, r, seed): a, b = np.array(a, float), np.array(b, float); mid = (a + b) / 2 + (0.05, -0.04, 0); o = tube([a, a + (b - a) * 0.1, mid, b - (b - a) * 0.1, b], [r * 0.45, r * 0.85, r, r * 0.85, r * 0.4], skin, 40, 60, round=1); warp(o, 0.03, 5, 3, seed)
    def inside(R, H):
        lathe([(0, 0.06), (R, 0.1), (R, H * 0.8), (0, H * 0.8)], liquid('#7E8A30', '#B8BE60', '#DCDC90', 0.1), sides=60) if False else None
        for k in range(9): a = k * tau / 9; cuke((R * 0.72 * math.cos(a), R * 0.72 * math.sin(a), 0.14), (R * 0.7 * math.cos(a + 0.12), R * 0.7 * math.sin(a + 0.12), H * 0.8), 0.24, k)
        ball(plain('#4A5A20', '#8A9A44', 0.5, 3), (0, 0, H * 0.42), (R * 0.6, R * 0.6, H * 0.36)); dill = plain('#2E4A14', '#7A9A3C', 0.6, 9, light=0); r = random.Random(2); L = []
        for k in range(160): a = r.uniform(-2.9, -0.2); z = r.uniform(0.3, H * 0.8); q = R * 0.985; L.append(([(q * math.cos(a), q * math.sin(a), z), (q * math.cos(a + 0.05), q * math.sin(a + 0.05), z + 0.06), (q * math.cos(a + r.uniform(-0.1, 0.16)), q * math.sin(a + 0.1), z + 0.13)], [0.009, 0.008, 0.003]))
        tubes(L, dill, 4, 4)
    def lid(R, H): lathe([(0, H + 0.1), (R * 0.8, H + 0.1), (R * 0.88, H + 0.06), (R * 0.88, H - 0.1), (R * 0.82, H - 0.12)], metal('#7A5A24', '#D8B460', 0.3, wear=0.3), sides=120, shape=lambda a, z, r: 1 + 0.008 * np.sin(a * 40)); 
    jar((0, 0.3, 0), 2.15, 0.9, inside, lid); cuke((-1.05, -0.75, 0.24), (0.1, -0.98, 0.26), 0.25, 20); k0 = mark(); cuke((0, 0, -0.5), (0, 0, 0.1), 0.25, 21); group(k0, place((0.75, -0.8, 0.26), (70, 0, 40))); return 0, 16


ALL = {f.__name__: f for f in (food, meat, eggs, flour, corn, beans, potato, tomato, carrot, pumpkin, berries, mushrooms, onion, cabbage, beet, chicken, bacon, canned_peaches, canned_beans, sardines, jam, pickles)}
