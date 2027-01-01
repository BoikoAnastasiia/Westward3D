"""Материалы, кожа, ткань, деньги, вода."""
from kit import *


def water():
    """Капля: тёмные края, светлое пятно внизу справа, малая капля рядом."""
    m = Mat('water'); x, y, z = m.xyz(); f = m.facing(0.35); glow = m.add(m.mul(x, 0.55), m.mul(z, -0.75)); n = m.noise(1.5, 3, dist=1.5)
    col = m.ramp(f, (0.05, '#3A96C8'), (0.45, '#17639C'), (0.9, '#082648')); col = m.mix(m.mul(m.step(m.add(glow, m.mul(n, 0.35)), 0.25, 0.95), m.step(f, 0.85, 0.25)), col, '#8FE0F0')
    mt = m.done(col, 0.04, coat=1, coatr=0.02, light=0, ao=0, glow=col, glowp=0.28, bump=((n, 0.02),))
    def drop(at, s, turn): a = np.linspace(0, math.pi, 80); k = np.sin(a / 2) ** 1.55; lathe(np.c_[1.02 * np.sin(a) * k, 1.42 * np.cos(a) + 0.1 * np.cos(a) ** 2], mt, sides=120).matrix_world = place(at, turn, s)
    drop((-0.12, 0, 0.2), 1, (0, 4, 0)); drop((1.02, -0.1, -0.72), 0.36, (0, 10, 0)); return 0, 8, 0, False


def log(L, R, seed, bark, cut):
    """Бревно вдоль Y: кора с трещинами, торец с кольцами."""
    nu, nv = 150, 200; u = np.linspace(-L / 2, L / 2, nu); a = np.linspace(0, tau, nv, endpoint=False); U, A = np.meshgrid(u, a, indexing='ij'); q = np.c_[(np.cos(A) * 2.2).ravel(), (U * 0.55).ravel(), (np.sin(A) * 2.2).ravel()]
    r = fbm(q, 1.7, 4, seed, True).reshape(nu, nv); big = fbm(q, 0.5, 2, seed + 4).reshape(nu, nv); k = R * (1 + 0.085 * np.clip(r, -1.2, 1) + 0.08 * big); P = np.stack([np.cos(A) * k, U, np.sin(A) * k], -1); sheet(P, bark, cv=True, attrs={'deep': np.clip(0.32 - r * 0.42, 0, 1).ravel()})
    for e, s in ((0, -1), (-1, 1)):
        rr = np.linspace(0, 1, 60)[:, None, None]; w = P[e] * (1, 0, 1); D = w[None] * rr; D[..., 1] = P[e][0, 1] + s * 0.004 + s * 0.02 * (1 - rr[..., 0] ** 4); sheet(D, cut, cv=True)


def wood_():
    b = Mat('bark'); d = b.attr('deep'); n = b.noise(7, 6, 0.7, stretch=(1, 0.35, 1)); col = b.ramp(b.add(b.mul(d, 0.75), b.mul(n, 0.35)), (0.25, '#A08468'), (0.5, '#7A5C44'), (0.8, '#543A2A'), (1.0, '#22150E')); moss = b.mul(b.step(b.noise(1.6, 6, 0.7, move=(3, 2, 0)), 0.52, 0.66), b.step(b.xyz()[2], 0.05, 0.4)); col = b.mix(b.mul(moss, 0.55), col, '#6E7A34'); bark = b.done(col, 0.9, bump=((n, 0.05),), light=0, ao=0.4)
    for k, (x, z, y) in enumerate(((-0.5, 0, 0.0), (0.5, 0.0, 0.16), (0.02, 0.83, -0.08))):
        c = Mat('end'); X, _, Z = c.xyz(); ang = c.math('ARCTAN2', Z, X); w = c.noise(1.8, 3, move=(k * 3, 0, 0)); r = c.math('SQRT', c.add(c.mul(c.sub(X, 0.05), c.sub(X, 0.05)), c.mul(Z, Z))); band = c.math('FRACT', c.add(c.mul(r, 15), c.mul(w, 2.2))); ring = c.math('MULTIPLY', c.step(band, 0.1, 0.8), c.step(band, 1, 0.9)); crack = c.step(c.math('ABSOLUTE', c.math('SINE', c.add(c.mul(ang, 2.5), c.mul(c.noise(4, 4), 1.6)))), 0.045, 0.0); crack = c.mul(crack, c.step(r, 0.06, 0.16)); u = c.attr('u')
        col = c.ramp(c.add(c.mul(ring, 0.45), c.mul(c.noise(3, 5, move=(k, 0, 0)), 0.5)), (0.2, '#F2D09A'), (0.5, '#D9A566'), (0.85, '#9E642E')); col = c.mix(c.mul(c.step(r, 0.26, 0.05), 0.5), col, '#A8622C'); col = c.mix(c.mul(crack, 0.85), col, '#3A2010'); col = c.mix(c.step(u, 0.9, 0.94), col, '#4A2C1A')
        k0 = mark(); log(2.0, 0.5, k + 1, bark, c.done(col, 0.75, bump=((ring, 0.012), (c.inv(crack), 0.03)), light=0, ao=0.25)); group(k0, place((x, y, z), (0, k * 70, (k - 1) * 3)))
    return 33, 24


def plank(size, mat, at, turn, seed, sag=0.0):
    o = block(size, mat, bevel=0); o = solid(o, 0.022, 3); c = get(o); L, W, T = size; n = fbm(c * (0.5, 3, 3), 1.3, 3, seed); c[:, 1] += np.sign(c[:, 1]) * (np.abs(c[:, 1]) / (W / 2)) ** 4 * 0.03 * fbm(np.c_[c[:, 0], np.sign(c[:, 1]), c[:, 0] * 0], 1.3, 3, seed); g = fbm(c * (0.35, 9, 9), 1, 3, seed + 2)
    c[:, 2] += 0.01 * n + 0.004 * g + sag * (c[:, 0] / L * 2) ** 2; e = np.abs(c[:, 0]) > L / 2 - 0.05; c[e, 0] += 0.05 * fbm(c[e] * (0, 1, 1), 5, 2, seed); put(o, c); o.matrix_world = place(at, turn); return o


def board():
    for k, (at, turn, sz, h) in enumerate((((0.02, 0.06, 0), (0, 0, 5), (2.5, 0.84, 0.2), (0.1, -0.5)), ((0.0, 0.0, 0.25), (0, 1.5, -9), (2.55, 0.8, 0.2), (-0.15, -0.9)), ((-0.04, -0.03, 0.5), (-1, -1, 9), (2.45, 0.82, 0.2), (0.12, -0.35)))): plank(sz, wood('#7A4E26', '#B58450', '#E2C090', 0, h, 7.5, 0.62, seed=k + 1, bump=0.0066, wear=0.35, ao=0.35), at, turn, k + 1, 0.03 * (k - 1))
    iron = metal('#3A302C', '#7A706A', 0.5, rust=0.4)
    for x, y, a in ((-1.02, -0.16, 9), (-1.0, 0.18, 9), (1.02, 0.16, 9), (1.05, -0.2, 9)): v = Matrix.Rotation(math.radians(a), 4, 'Z') @ Vector((x, y, 0)); boulder(iron, (0.065, 0.065, 0.03), (v.x - 0.04, v.y - 0.03, 0.615), 8, int(x * 10), 0.8, 0.95, 0.02, sub=4)
    return 36, 32


def nail(at, turn, size, mat, seed, bend=0.0):
    k0 = mark(); r = random.Random(seed); o = tube([(0, 0, 0), (0.02 * r.random(), 0, 0.7), (bend, 0, 1.4), (bend * 2.3, 0.0, 2.05), (bend * 2.9, 0, 2.3)], [(0.165, 0.15), (0.16, 0.14), (0.14, 0.12), (0.095, 0.07), (0.012, 0.012)], mat, 4, 50, twist=0.1); b = o.modifiers.new('b', 'BEVEL'); b.width, b.segments, b.limit_method, b.angle_limit = 0.025, 3, 'ANGLE', 0.6
    boulder(mat, (0.38, 0.35, 0.15), (0, 0, -0.04), 9, seed, 0.72, 0.92, 0.02, 2, sub=5, soft=3); group(k0, place(at, turn, size))


def nails():
    iron = metal('#4A5058', '#A4ACB6', 0.36, 2.2, 0.12, 0.75, 0.008, lit='#DCE2E8', radius=0.03, lines=9)
    for k, (x, z, y, a, b) in enumerate(((-0.95, 1.5, 0.3, 158, 0.03), (0.98, 1.42, 0.16, 202, -0.05), (-0.32, 1.78, -0.05, 172, 0.0), (0.38, 1.7, -0.22, 189, 0.04), (-1.3, 0.2, -0.5, 112, 0.1))): nail((x, y, z), (0, a, k * 9 - 18), 1.0, iron, k + 3, b)
    return 0, 20, 0, False


def clay():
    """Влажный ком красной глины, срезанный лопатой, и комочки."""
    m = Mat('clay'); n = m.noise(1.7, 5); f = m.noise(8, 7, 0.7); x, y, z = m.xyz(); wet = m.step(m.noise(1.4, 4, move=(2, 5, 1)), 0.48, 0.64); cr = m.step(m.math('ABSOLUTE', m.sub(m.noise(2.3, 4, 0.6, dist=0.6), 0.5)), 0.016, 0.0); cr = m.mul(cr, m.step(m.noise(1.9, 2, move=(5, 0, 3)), 0.42, 0.56)); g = m.math('SINE', m.add(m.mul(x, 34), m.mul(m.noise(2, 3), 9)))  # борозды от лопаты
    col = m.ramp(m.add(m.mul(n, 0.55), m.mul(f, 0.45)), (0.32, '#5A2A1A'), (0.5, '#96503A'), (0.7, '#C98E6C')); col = m.mix(m.mul(wet, 0.45), col, '#5A2618'); col = m.mix(m.mul(cr, 0.7), col, '#34140C'); mt = m.done(col, m.math('SUBTRACT', 0.72, m.mul(wet, 0.4)), bump=((f, 0.05), (g, 0.006), (m.inv(cr), 0.03)), light=0.3, lit='#F0C0A0', ao=0.45, coat=m.mul(wet, 0.25), coatr=0.3, radius=0.04)
    def lump(size, at, seed, turn, more=(), rough=0.07, planes=8): o = boulder(mt, size, at, planes, seed, 0.6, 0.85, rough, 1.9, turn, 6, 1, more); c = get(o); put(o, c + normals(o) * (0.016 * size[0] * fbm(c / size[0], 2.6, 4, seed + 5, True))[:, None])
    lump((1.12, 0.86, 0.95), (-0.14, 0.18, 0.56), 21, (0, 4, 14), (((-0.35, -0.9, 0.25), 0.52), ((0.85, -0.45, 0.2), 0.56), ((0.12, 0.05, 1), 0.6), ((0, 0, -1), 0.6), ((-1, 0.1, 0.25), 0.72)), 0.05, 4)
    for k, (s, at) in enumerate((((0.46, 0.4, 0.38), (0.88, -0.5, 0.2)), ((0.3, 0.26, 0.24), (-0.92, -0.66, 0.13)), ((0.17, 0.14, 0.13), (0.3, -0.92, 0.07)), ((0.13, 0.11, 0.09), (-0.46, -0.98, 0.05)), ((0.1, 0.08, 0.07), (0.56, -1.08, 0.04)), ((0.09, 0.08, 0.06), (1.32, -0.86, 0.04)))): lump(s, at, 31 + k, (15 * k, 0, 50 * k), (), 0.05, 11)
    return 8, 26


def stone():
    m = Mat('rock'); n = m.noise(1.6, 6, 0.6); f = m.noise(11, 6, 0.7); cr = m.step(m.math('ABSOLUTE', m.sub(m.noise(1.9, 5, 0.6, dist=0.8, move=(4, 1, 0)), 0.5)), 0.014, 0.0); col = m.ramp(m.add(m.mul(n, 0.65), m.mul(f, 0.35)), (0.3, '#5A5654'), (0.5, '#8E877E'), (0.72, '#C9BFAE')); col = m.mix(m.mul(m.step(m.noise(2.4, 7, 0.75, move=(7, 0, 2)), 0.56, 0.68), 0.45), col, '#9A7A52'); col = m.mix(m.mul(cr, 0.6), col, '#3A3432'); mt = m.done(col, 0.85, bump=((f, 0.035), (m.inv(cr), 0.02)), light=0.4, lit='#FFF0D4', ao=0.4, radius=0.04)
    for size, at, s, t, lo in (((1.08, 0.86, 0.95), (-0.16, 0.2, 0.68), 4, (0, 0, 10), 0.6), ((0.6, 0.5, 0.5), (0.86, -0.42, 0.36), 9, (10, 0, 50), 0.6), ((0.42, 0.36, 0.34), (-0.88, -0.52, 0.24), 16, (0, 0, 20), 0.6), ((0.17, 0.15, 0.12), (0.12, -0.95, 0.08), 6, (0, 0, 0), 0.6)): boulder(mt, size, at, 16, s, lo, 0.84, 0.045, 2.4, t, 6, 1)
    return 10, 24


def brick():
    m = Mat('brick'); n = m.noise(1.5, 6, 0.65, move=(1, 2, 3)); f = m.noise(14, 6, 0.75); pit = m.step(m.voro(11), 0.16, 0.06); burn = m.step(m.noise(1.1, 4, move=(8, 3, 1)), 0.52, 0.72); col = m.ramp(m.add(m.mul(n, 0.55), m.mul(f, 0.45)), (0.32, '#66301F'), (0.5, '#965038'), (0.7, '#BE8264')); col = m.mix(m.mul(burn, 0.55), col, '#4E1E18'); col = m.mix(m.mul(m.step(f, 0.6, 0.72), 0.4), col, '#E0A884'); col = m.mix(m.mul(pit, 0.6), col, '#4A1A10'); col = m.mix(m.mul(m.step(m.noise(2.2, 7, 0.8, move=(0, 9, 0)), 0.57, 0.66), 0.5), col, '#D8CDBC'); mt = m.done(col, 0.88, bump=((f, 0.03), (m.inv(pit), 0.03)), light=0.3, lit='#F2B088', ao=0.35, radius=0.03)
    def one(at, turn, seed):
        s = np.array((1.95, 0.92, 0.6)); o = solid(block(s, mt, bevel=0), 0.024, 3); c = get(o); q = 1 - np.abs(c) / (s / 2); q = np.sort(q * s / 2, axis=1); edge = np.exp(-(q[:, 0] + q[:, 1]) / 0.07); h = fbm(c, 3.2, 4, seed); c -= normals(o) * (edge * (0.045 + 0.13 * np.clip(h - 0.05, 0, 1)) + 0.014 * fbm(c, 5, 4, seed + 3))[:, None]; put(o, c); o.matrix_world = place(at, turn)
    one((-0.05, 0.5, 0.3), (0, 0, 3), 1); one((0.05, -0.5, 0.3), (0, 0, -3), 2); one((0.02, 0.0, 0.91), (0, 0, 16), 5)
    return 36, 28


def metal_():
    """Железные слитки с клеймом."""
    iron = metal('#7A838D', '#CCD5DE', 0.42, 1.6, 0.1, 0.7, 0.012, lit='#E6EBF0', radius=0.035); inner = metal('#9AA4AE', '#DDE4EA', 0.4, 2, 0, 0.3, 0.005)
    def ingot(at, turn, seed):
        k0 = mark(); s = np.array((2.3, 0.9, 0.58)); o = solid(block(s, iron, bevel=0), 0.024, 4); c = get(o); k = 1 - 0.3 * (c[:, 2] / s[2] + 0.5); kx = 1 - 0.14 * (c[:, 2] / s[2] + 0.5); c[:, 1] *= k; c[:, 0] *= kx
        d = np.maximum(np.abs(c[:, 0]) - 0.78, np.abs(c[:, 1]) - 0.2); pan = np.clip(0.5 - d / 0.05, 0, 1) * (c[:, 2] > 0.1); c[:, 2] -= 0.07 * pan; c += normals(o) * (0.02 * fbm(c, 2.2, 4, seed) - 0.02 * np.clip(fbm(c, 6, 3, seed + 1) - 0.35, 0, 1) * 2)[:, None]; put(o, c)
        t = letters('IRON', inner, 0.32, thick=0.02, squeeze=1.3); t.matrix_world = place((0, 0, s[2] / 2 - 0.055), (-90, 0, 0)); group(k0, place(at, turn))
    ingot((0, 0.5, 0.29), (0, 0, 2), 1); ingot((0.06, -0.52, 0.29), (0, 0, -3), 2); ingot((-0.02, -0.02, 0.88), (0, 0, 9), 3)
    return 34, 30


def hide():
    """Оленья шкура мехом вверх: тёмный хребет, рыжие бока, светлые края, белые пятна, край завёрнут мездрой."""
    half = [(0, 1.85), (0.27, 1.8), (0.36, 1.5), (0.6, 1.28), (1.0, 1.4), (1.34, 1.44), (1.38, 1.2), (1.12, 0.9), (1.02, 0.4), (1.06, -0.2), (1.12, -0.7), (1.36, -1.15), (1.46, -1.45), (1.2, -1.52), (0.86, -1.3), (0.45, -1.42), (0.17, -1.45), (0.1, -1.72), (0, -1.78)]
    ring = spline(half + [(-x * 0.96, y + 0.03) for x, y in reversed(half[1:-1])], 240, True); ring = ring + 0.03 * np.c_[fbm(np.c_[ring, ring[:, 0] * 0], 3, 3, 1), fbm(np.c_[ring, ring[:, 0] * 0], 3, 3, 5)]; n, nr = len(ring), 70; cen = np.array((0, 0.0))
    def lift(x, y, t): return 0.07 * np.sin(x * 3.1 + y * 1.7) + 0.06 * np.sin(y * 3.3 - x * 1.2 + 1) + 0.12 * np.exp(-(x / 0.16) ** 2) + np.clip(t - 0.72, 0, 1) ** 1.5 * 1.3 * (0.35 + 0.65 * np.sin(y * 2.6 + x * 2 + 0.6))
    t = np.linspace(0, 1, nr)[:, None]; P2 = ring[None] * t[..., None]; Z = lift(P2[..., 0], P2[..., 1], t); skin = plain('#A8764C', '#E2BC90', 0.7, 3, 0.02, light=0); sheet(np.concatenate([P2, Z[..., None]], -1), skin, cv=True, thick=0.05)
    r = np.random.default_rng(5); N = 100000; k = r.integers(0, n, N); tt = np.sqrt(r.random(N)); tt[:15000] = r.uniform(0.93, 1.01, 15000); fr = r.random(N)[:, None]; e = ring[k] * (1 - fr) + ring[(k + 1) % n] * fr; p = e * tt[:, None]; x, y = p.T; ac = np.abs(x) + 0.06 * fbm(np.c_[p, x * 0], 4, 2) + r.normal(0, 0.03, N)
    stops = np.array([0, 0.07, 0.2, 0.55, 0.95, 1.4]); cols = np.array([rgb(c) for c in ('#2E160A', '#4A2410', '#824A26', '#A66C3C', '#C6975F', '#EAD2A6')]); C = np.stack([np.interp(ac, stops, cols[:, i]) for i in range(3)], 1); q = np.clip((tt + r.normal(0, 0.025, N) - 0.88) / 0.09, 0, 1)[:, None]; C = C * (1 - q) + np.array(rgb('#F0DDB8')) * q
    q0 = np.random.default_rng(8); spots = [(sd * (0.24 + 0.17 * j + q0.uniform(-0.035, 0.035)), y0 + q0.uniform(-0.07, 0.07), q0.uniform(0.022, 0.04)) for sd in (-1, 1) for j in range(3) for y0 in np.arange(-1.05, 0.75, 0.26) + 0.1 * (j % 2)]; w = np.zeros(N)
    for a, b, c in spots: w = np.maximum(w, np.clip(1.7 - np.hypot(x - a, (y - b) * 0.8) / c, 0, 1))
    w = w[:, None] * 0.75; C = C * (1 - w) + np.array(rgb('#FBF0DC')) * w; C *= r.uniform(0.7, 1.25, N)[:, None]
    d = np.c_[x * 0.9, np.full(N, -0.8)] + r.normal(0, 0.22, (N, 2)); d = unit(d); d = unit(d + (tt > 0.93)[:, None] * unit(e) * 1.1); L = r.uniform(0.1, 0.17, N)[:, None]; side = np.c_[-d[:, 1], d[:, 0]] * 0.0066; z = lift(x, y, tt) + 0.028; up = r.uniform(0.035, 0.075, N); q1, q2 = p + d * L * 0.55, p + d * L; z1, z2 = lift(q1[:, 0], q1[:, 1], np.minimum(tt + 0.03, 1.0)) + 0.03 + up, lift(q2[:, 0], q2[:, 1], np.minimum(tt + 0.05, 1.02)) + 0.03 + up * 0.9
    V = np.stack([np.c_[p - side, z], np.c_[p + side, z], np.c_[q1 + side * 0.8, z1], np.c_[q1 - side * 0.8, z1], np.c_[q2, z2]], 1).reshape(-1, 3); b = np.arange(N)[:, None] * 5; F = [tuple(f) for f in b + np.array((0, 1, 2, 3))] + [tuple(f) for f in b + np.array((3, 2, 4))]; dark = np.array((0.5, 0.5, 0.5, 0.85, 0.85, 1.15, 1.15)); K = np.stack([C * 0.55, C * 0.55, C, C, C * 1.2], 1).reshape(-1, 3)
    m = Mat('fur'); mesh(V, F, m.done(m.attr('hair', 'Color'), 0.62, light=0, ao=0.22, shade='#3A2018', spec=0.35), attrs={'hair': np.clip(K, 0, 1)})
    return -24, 46


def leather():
    """Рулон дублёной кожи с отогнутым краем, перевязан ремешком."""
    def skin(a, b, c, suede=0): m = Mat('hide'); n = m.noise(1.4, 6, 0.6); f = m.noise(30, 4, 0.6); g = m.voro(26, feature='SMOOTH_F1'); cre = m.step(m.math('ABSOLUTE', m.sub(m.noise(2.6, 5, dist=1), 0.5)), 0.03, 0); col = m.ramp(m.add(m.mul(n, 0.75), m.mul(f, 0.25)), (0.3, a), (0.5, b), (0.72, c)); col = m.mix(m.mul(cre, 0.35), col, c); return m.done(col, 0.85 if suede else 0.42, bump=((g, 0.006), (cre, 0.01), (n, 0.03)), light=0.4, lit='#F2C48E', ao=0.35, coat=0 if suede else 0.12, coatr=0.35, radius=0.02)
    out, ins = skin('#4A200C', '#86431C', '#B86E34'), skin('#9A6A3E', '#C89860', '#E6C594', 1); A = np.linspace(0, 2.55 * tau, 150); R = 0.17 + 0.135 * A / tau; cx, cz = 0, 0.52; sp = np.c_[cx - np.sin(A[::1]) * R, cz + np.cos(A) * R]  # спираль кончается внизу рулона
    end = A[-1]; turn = end - math.pi; c, s = math.cos(-turn), math.sin(-turn); q = sp - (0, 0.52); sp = np.c_[q[:, 0] * c - q[:, 1] * s, q[:, 0] * s + q[:, 1] * c] + (0, R[-1]); h = np.linspace(0, 1, 90)[1:, None]; d = np.sign((sp[-1] - sp[-2])[0]); flap = np.c_[sp[-1, 0] + d * h * 1.75, sp[-1, 1] + 0.05 * np.sin(h * 9) * h + 0.22 * h ** 6]; path = np.concatenate([sp, flap]); nu = len(path)
    V = np.linspace(-1, 1, 110); tt = np.linspace(0, 1, nu)[:, None]; wob = fbm(np.c_[tt[:, 0] * 9, tt[:, 0] * 0, tt[:, 0] * 0], 1, 3, 2); wob2 = fbm(np.c_[tt[:, 0] * 9, tt[:, 0] * 0 + 5, tt[:, 0] * 0], 1, 3, 6); fl = np.clip((tt[:, 0] - 0.62) / 0.38, 0, 1); lo, hi = -1.05 - 0.05 * wob - 0.16 * fl * np.sin(fl * 5) + 0.35 * np.clip(fl - 0.8, 0, 1) * 2, 1.05 + 0.05 * wob2 + 0.12 * fl * np.sin(fl * 4 + 1) - 0.35 * np.clip(fl - 0.75, 0, 1) * 2
    Y = lo[:, None] + (hi - lo)[:, None] * (V[None] + 1) / 2; X = np.repeat(path[:, :1], 110, 1); Zz = np.repeat(path[:, 1:], 110, 1); ex = np.clip(fl[:, None] - 0.9, 0, 1) * 10; X = X + d * ex * 0.16 * np.sin(V[None] * 4.3 + 1) + d * ex * 0.05 * np.sin(V[None] * 11); Zz = Zz + 0.05 * fl[:, None] * np.sin(V[None] * 3 + X * 2) + 0.05 * fl[:, None]
    o = sheet(np.stack([X, Y, Zz], -1), ins if d > 0 else out); o.data.materials.append(out if d > 0 else ins); k = o.modifiers.new('s', 'SOLIDIFY'); k.thickness, k.offset, k.material_offset, k.material_offset_rim = 0.045, 0, 1, 0
    rr = R[-1] + 0.04; thong = plain('#2E160A', '#6A3A1C', 0.6, 6, light=0.2)
    for y in (-0.42, -0.34, 0.46, 0.54): tube([(rr * math.cos(a), y + 0.02 * math.sin(a * 2), R[-1] + rr * math.sin(a) * 1.0) for a in np.linspace(0, tau, 30)], (0.03), thong, 10, 80)
    for y in (-0.38, 0.5): boulder(thong, (0.1, 0.09, 0.07), (-0.25, y, 2 * R[-1] - 0.0), 6, 3, 0.8, 0.95, 0.02, sub=4); tubes([([(-0.25, y, 2 * R[-1] + 0.03), (-0.42, y - 0.12, 2 * R[-1] + 0.02), (-0.56, y - 0.12 - 0.1 * e, 2 * R[-1] - 0.2)], [0.028, 0.026, 0.02]) for e in (0, 1)], thong, 8, 14)
    return 32 if d > 0 else -32, 32


def cloth():
    """Стопка сложенной ткани: небелёный лён, красная шерсть, синий ситец в цветочек со свисающим краем."""
    def dots(m, col, u, v): q = m.vec(m.mul(u, 64), m.mul(v, 15), 0); d = m.voro(1, feature='F1', rand=0.25, co=q); col = m.mix(m.step(d, 0.24, 0.19), col, '#E9E2CC'); return m.mix(m.step(d, 0.1, 0.07), col, '#C0583A')
    def bands(m, col, u, v): s = m.math('ABSOLUTE', m.sub(v, 0.1)); s2 = m.math('ABSOLUTE', m.sub(v, 0.16)); return m.mix(m.add(m.step(s, 0.02, 0.016), m.step(s2, 0.012, 0.009)), col, '#3E5E86')
    sets = ((weave('#B8A27A', '#F2E6C8', 150, ratio=4, light=0, extra=bands, ao=0.3), 0.0, 4, 0.115, 0, 1), (weave('#6A3A12', '#C8863A', 130, ratio=4, light=0, ao=0.3), 0.5, 4, 0.11, 2, 2), (weave('#14284E', '#3C6298', 150, ratio=4, light=0, extra=dots, ao=0.3), 0.97, 4, 0.11, -3, 3))
    for mt, z0, n, g, turn, seed in sets:
        W = 1.02; pts = []
        for i in range(n):  # складки змейкой
            z = z0 + 0.06 + i * g; d = 1 if i % 2 == 0 else -1; x = np.linspace(-W + 0.05, W - 0.05, 40) * d; bow = 0.012 * np.sin(x * 4 + i + seed); pts += [(a, z + b) for a, b in zip(x, bow)]; end = d * (W - 0.05) + 0.03 * math.sin(i * 2.3 + seed)
            if i < n - 1: pts += [(end + d * (g / 2 + 0.02) * math.sin(q) * 1.3, z + g / 2 - g / 2 * math.cos(q)) for q in np.linspace(0, math.pi, 12)[1:-1]]
        if seed == 3: d = -1 if n % 2 == 0 else 1; z = pts[-1][1]; x = pts[-1][0]; pts += [(x + d * 0.14 * math.sin(q), z - 0.14 * (1 - math.cos(q))) for q in np.linspace(0, math.pi / 2, 10)[1:]]; x, z = pts[-1]; pts += [(x + d * 0.03 * math.sin(q * 5), z - 0.72 * q) for q in np.linspace(0, 1, 24)[1:]]
        p = np.array(pts); V = np.linspace(0, 1, 90); nu = len(p); tt = np.arange(nu) / nu; Y = -0.78 + 1.56 * V[None] + 0.02 * np.sin(tt[:, None] * 40 + seed) ; X = np.repeat(p[:, :1], 90, 1); Z = np.repeat(p[:, 1:], 90, 1); Z = Z + 0.016 * np.sin(V[None] * 7 + X * 2 + seed) * (Z - z0) * 2; X = X + 0.025 * np.sin(V[None] * 5 + Z * 9 + seed)
        if seed == 3: f = np.clip((tt[:, None] - 0.86) / 0.14, 0, 1); X = X - f * 0.05 * (1 + np.sin(V[None] * 19 + f * 2)); Z = Z - f * 0.07 * np.sin(V[None] * 6)
        o = sheet(np.stack([X, Y, Z], -1), mt, thick=0.088); b = o.modifiers.new('b', 'BEVEL'); b.width, b.segments, b.limit_method, b.angle_limit = 0.032, 3, 'ANGLE', 1.0; o.matrix_world = place((0, 0, 0), (0, 0, turn))
    return 38, 28


def star_sdf(x, y, R, r=0.42, n=5):
    a = (np.arctan2(x, y) + math.pi / n) % (tau / n) - math.pi / n; q = np.hypot(x, y); px, py = q * np.cos(a), np.abs(q * np.sin(a)); ax, ay = R, 0; bx, by = R * r * math.cos(math.pi / n), R * r * math.sin(math.pi / n); return ((px - ax) * (by - ay) - (py - ay) * (bx - ax)) / math.hypot(bx - ax, by - ay)


def coin(mat, at, turn, size=1, side=0, spin=0):
    """Монета с настоящим рельефом: бортик, бусины, звёзды по кругу, в середине звезда в лучах или орёл-щит в венке."""
    nr, na = 90, 360; R = np.linspace(0, 1, nr)[:, None]; A = np.linspace(0, tau, na, endpoint=False)[None]; r = R * np.ones_like(A); x, y = r * np.cos(A), r * np.sin(A); h = np.zeros_like(r); bump = lambda d, w: np.clip(0.5 - d / w, 0, 1)
    h = np.maximum(h, np.clip((r - 0.9) / 0.03, 0, 1)); bead = np.hypot((r - 0.85) / 1, r * (((A * 52 / tau) % 1) - 0.5) * tau / 52); h = np.maximum(h, 0.8 * bump(bead - 0.022, 0.02))
    for k in range(13): a = k * tau / 13 + 0.24; c, s = math.cos(a), math.sin(a); dx, dy = x - 0.7 * c, y - 0.7 * s; h = np.maximum(h, 0.9 * bump(star_sdf(dx * s - dy * c, dx * c + dy * s, 0.09), 0.03))
    if side == 0: sd = star_sdf(x, y, 0.5); h = np.maximum(h, np.clip(-sd / 0.16, 0, 1) * 1.1); ray = bump(np.abs(((A * 20 / tau) % 1) - 0.5) - 0.2, 0.2) * (r > 0.3) * np.clip((0.57 - r) / 0.03, 0, 1) * 0.3; h = np.maximum(h, ray)
    else:
        sh = np.maximum(np.abs(x) - 0.19 * np.clip(1.25 - np.clip(-y, 0, 1) * 3, 0, 1) ** 0.5, np.abs(y) - 0.26); h = np.maximum(h, bump(sh, 0.05) * (0.7 + 0.4 * (np.sin(x * 60) > 0) * (y < 0.08)))
        for s in (-1, 1): wx, wy = s * x - 0.16, y - 0.02; w = np.maximum(np.maximum(-wx, wx - 0.38), np.maximum(-(wy + 0.18 - wx * 0.9), wy - 0.16 - wx * 0.45)); h = np.maximum(h, bump(w, 0.05) * (0.6 + 0.35 * np.sin((wx * 0.5 + wy) * 90)))
        h = np.maximum(h, bump(np.hypot(x - 0.02, y - 0.36) - 0.075, 0.04))
    P = np.stack([x, y, 0.08 + 0.085 * h], -1); rim = [P.reshape(-1, 3)]; H = [h.ravel()]; prof = [(1.012, 0.14), (1.02, 0.12), (1.02, -0.05), (1.0, -0.08)]
    for a, z in prof: reed = 1 - 0.008 * (np.arange(na) % 4 < 2); rim.append(np.c_[a * np.cos(A[0]) * reed, a * np.sin(A[0]) * reed, np.full(na, z)]); H.append(np.full(na, 0.8 if z > 0.1 else 0.5))
    V = np.concatenate(rim); nn = nr + 4; o = mesh(V, [tuple(f) for f in faces(nn, na, cv=True)] + [tuple((nn - 1) * na + i for i in range(na))[::-1]], mat, attrs={'h': np.concatenate(H), 'ang': np.tile(A[0], nn)}, sharp=0.9); o.matrix_world = place(at, turn, size) @ Matrix.Rotation(math.radians(spin), 4, 'Z'); return o


def coinage(dark, mid, light, tarn):
    m = Mat('coin'); n = m.noise(2.2, 5); h = m.attr('h'); col = m.ramp(m.add(m.mul(n, 0.35), m.mul(h, 0.6)), (0.1, dark), (0.4, mid), (0.85, light)); dirt = m.mul(m.inv(m.step(h, 0.0, 0.35)), m.step(n, 0.35, 0.6)); col = m.mix(m.mul(dirt, 0.45), col, tarn); return m.done(col, m.math('SUBTRACT', 0.34, m.mul(h, 0.16)), 1, ((m.noise(24, 3), 0.004),), light=0.5, lit=light, ao=0.22, shade='#5A3A28', radius=0.02)


def money():
    gold, silver = coinage('#C87C18', '#F8BC3C', '#FFE698', '#6A3A08'), coinage('#74767C', '#C2C5CA', '#FFFFFF', '#343234'); r = random.Random(3); T = 0.225
    for k in range(7): coin(gold, (-0.95 + r.uniform(-0.06, 0.06), 0.55 + r.uniform(-0.06, 0.06), 0.08 + k * T), (0, 0, 0), 1, 0, r.uniform(0, 90))
    for k in range(5): coin(silver, (1.1 + r.uniform(-0.07, 0.07), 0.4 + r.uniform(-0.06, 0.06), 0.08 + k * T), (0, 0, 0), 1, 1, 10 + r.uniform(-30, 30))
    coin(gold, (-0.95, -1.0, 0.08), (0, 0, 0), 1, 1, 15); coin(silver, (0.9, -1.35, 0.08), (0, 0, 0), 1, 0, 40); coin(gold, (0.06, -1.5, 0.3), (-4, 9, 0), 0.98, 1, 200); coin(gold, (0.05, -0.62, 0.98), (52, 8, 6), 1.08, 0, 2); coin(silver, (-1.62, -1.5, 0.28), (8, -14, 0), 0.9, 1, 60); coin(gold, (1.6, -0.75, 0.26), (-6, 16, 0), 0.94, 0, 30)
    return 0, 36


ALL = {'water': water, 'wood': wood_, 'board': board, 'nails': nails, 'clay': clay, 'stone': stone, 'brick': brick, 'metal': metal_, 'hide': hide, 'leather': leather, 'cloth': cloth, 'money': money}
