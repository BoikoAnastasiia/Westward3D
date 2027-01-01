"""Оружие: пять видов по четыре уровня. Форма вида одна, уровень виден по металлу, дереву и отделке."""
from kit import *


def finish_of(k):
    """Сталь, дерево, фурнитура, рукоять для уровня 0…3; 9 — доводка в мастерской."""
    if k == 0: return dict(steel=metal('#5A534C', '#A09488', 0.5, 2.4, 0.42, 0.45, 0.012, lit='#CDB8A0', rustc='#70452A', spots='#2E1A10'), wood=wood('#2E2018', '#5E4632', '#8E7456', 0, (0.1, -0.6), 9, 0.85, wear=0.3, bump=0.02), fit=metal('#4A4038', '#86786A', 0.6, 3, 0.5, 0.3, 0.012, lit='#B8A08A', rustc='#6A4026', spots='#2A180E'))
    if k == 1: return dict(steel=metal('#2C3646', '#6C7C92', 0.3, 2, 0, 0.7, 0.003, lit='#C8D6E6'), wood=wood('#4A2A16', '#7E5230', '#A87A4C', 0, (0.1, -0.7), 7, 0.55, wear=0.2), fit=metal('#3A4048', '#8A929A', 0.34, 2, 0, 0.6))
    if k == 2: return dict(steel=metal('#98A8BC', '#EAF2FC', 0.17, 2, 0, 0.9, 0.002, lit='#F4FAFF'), wood=wood('#4A1408', '#8E3A16', '#C8702E', 0, (0.15, -0.5), 9, 0.3, coat=0.7, wild=0.7, wear=0.2), fit=metal('#A06A1C', '#F0C258', 0.18, 2, 0, 0.8, 0.003, lit='#FFF0B0'))
    if k == 9: return dict(steel=metal('#6E7C8E', '#D2DEEC', 0.12, 2, 0, 1, 0.002, lit='#FFFFFF'), wood=wood('#4A2A16', '#7E5230', '#A87A4C', 0, (0.1, -0.7), 7, 0.35, coat=0.5, wear=0.2), fit=metal('#A06A1C', '#F0C258', 0.18, 2, 0, 0.8, 0.003, lit='#FFF0B0'))
    return dict(steel=metal('#C4C6CC', '#FFFFFF', 0.2, 2, 0, 0.9, 0.002, lit='#FFFFFF'), wood=wood('#2A0E06', '#7A3A16', '#D89A48', 0, (0.1, -0.3), 7, 0.22, coat=1, wild=1.5, wear=0.2), fit=metal('#B87818', '#FFD870', 0.16, 2, 0, 0.9, 0.003, lit='#FFF6C8'), plainsteel=metal('#B4B8C0', '#FFFFFF', 0.16, 2, 0, 0.9, 0.002, lit='#FFFFFF'))


def ivory(): m = Mat('ivory'); n = m.noise(2, 4, stretch=(0.3, 1, 1)); l = m.noise(16, 3, stretch=(0.08, 1, 1)); return m.done(m.ramp(m.add(m.mul(n, 0.6), m.mul(l, 0.4)), (0.3, '#CDA870'), (0.5, '#F0DEB4'), (0.7, '#FFF8E4')), 0.25, sss=0.25, sub='#FFC890', coat=0.6, light=0.1, ao=0.3, bump=((l, 0.004),))
def twine(a='#6E5432', b='#C8A874'): return plain(a, b, 0.9, 16, 0.02, light=0, ao=0.12)
def hole(): return plain('#050505', '#0C0B0B', 0.7, light=0, ao=0)


def barrel(x0, x1, r, mat, y=0, z=0, bore=0.55, sides=48, r1=None, sharp=0.5):
    """Ствол вдоль X с настоящим каналом."""
    r1 = r1 or r; L = x1 - x0; o = lathe([(0, 0), (r, 0), (r1, L - 0.02), (r1 * 0.96, L), (r1 * bore, L), (r1 * bore, L - 0.5)], mat, sides=sides, sharp=sharp); q = lathe([(r1 * bore * 0.99, L - 0.42), (0, L - 0.42)], hole(), sides=24)
    t = place((x0, y, z), (0, 90, 0)) @ Matrix.Rotation(math.pi / max(sides, 1) if sides < 12 else 0, 4, 'Z')
    for a in (o, q): a.matrix_world = t
    if sides < 12: b = o.modifiers.new('b', 'BEVEL'); b.width, b.segments, b.limit_method, b.angle_limit = 0.012, 2, 'ANGLE', 0.5
    return o


def ring(x, ry, rz, mat, y=0, z=0, w=0.05, t=0.02, n=60):
    """Ложевое кольцо вокруг ствола и цевья."""
    a = np.linspace(0, tau, n, endpoint=False); pr = [(-w, 0), (-w, t), (-w * 0.6, t * 1.5), (w * 0.6, t * 1.5), (w, t), (w, 0)]; P = np.array([[(x + dx, y + math.cos(q) * (ry + dr), z + math.sin(q) * (rz + dr)) for q in a] for dx, dr in pr]); return sheet(P, mat, cv=True, sharp=0.6)


def wrap(pts, r, mat, w=0.03, turns=10, seed=0, flat=1):
    """Обмотка: виток за витком вокруг линии; r — пара (в плоскости, поперёк)."""
    p = spline(pts, turns * 26); d = unit(np.gradient(p, axis=0)); up = np.array((0, 1, 0.0)); s = unit(np.cross(d, up)); a = np.linspace(0, turns * tau, len(p)); R = np.asarray(r, float); R = spline(R, len(p)) if R.ndim == 2 else np.tile(R, (len(p), 1)); k = 1 + 0.03 * np.sin(a * 0.37 + seed); q = p + s * (np.cos(a) * R[:, 0] * k)[:, None] + up * (np.sin(a) * R[:, 1] * k)[:, None]; return tube(q, [(w, w * flat)] * len(q), mat, 8, smooth=False)


def scrolls(rows, y, mat, w=0.011, slope=0):
    """Настоящие завитки: спирали с листком, положенные на плоскость. rows: (x, z, радиус, направление, начальный угол)."""
    L = []
    for x, z, r, d, a0 in rows:
        t = np.linspace(0, 1, 30); R = r * (1 - 0.86 * t ** 0.8); a = math.radians(a0) + d * t * 1.55 * tau; c = np.c_[x + R * np.cos(a), np.full(30, y) + slope * (x + R * np.cos(a)), z + R * np.sin(a)]; L.append((c, np.linspace(w * 1.1, w * 0.7, 30)))
        for u in (4, 9): n = unit(c[u] - (x, y, z)); g = unit(c[u + 1] - c[u]); L.append((np.array([c[u], c[u] + (n * 0.6 + g) * r * 0.16, c[u] + (n * 0.9 + g * 0.9) * r * 0.3]), [w * 0.8, w, w * 0.3]))
    if len(rows) > 3:  # лоза между завитками
        xs = [r[0] for r in rows]; x = np.linspace(xs[0] - 0.1, xs[-1] + 0.1, 80); st = xs[1] - xs[0]; amp = rows[0][2] * 1.15; L.append((np.c_[x, np.full(80, y), rows[0][1] + amp * np.cos((x - xs[0]) / st * math.pi)], np.full(30, w * 0.8)))
    V = []
    for p, q in L: V.append(tube(spline(p, 30), spline(np.asarray(q)[:, None], 30)[:, 0], mat, 8, smooth=False))
    return V


def screw(x, z, y, mat, r=0.04): o = lathe([(0, 0.03), (r * 0.8, 0.028), (r, 0.012), (r, -0.03)], mat, sides=24); o.matrix_world = place((x, y, z), (90, 0, 0)); return o


def revolver_(k):
    F = finish_of(k); st, wd, ft = F['steel'], F['wood'], F['fit']; smooth = F.get('plainsteel', st); heavy = k == 9; R = 0.215 if heavy else 0.16
    barrel(0.34, 2.15 if heavy else 2.05, R, st, sides=8 if k in (3, 9) else 48); tube([(0.4, -0.09, -0.245 - (R - 0.16)), (1.45, -0.09, -0.235 - (R - 0.16))], 0.065, st, 20, 10, round=0.05)
    plate([(1.82, R - 0.02), (2.0, R - 0.02), (1.98, R + 0.13), (1.9, R + 0.14)], 0.05, ft if k in (2, 3, 9) else st, 0.012)
    plate([(0.38, 0.24), (0.44, 0.17), (0.45, -0.1), (0.45, -0.36), (0.38, -0.47), (0.1, -0.52), (-0.3, -0.545), (-0.72, -0.53), (-0.98, -0.5), (-1.2, -0.44), (-1.3, -0.3), (-1.24, -0.1), (-1.08, 0.08), (-0.94, 0.22), (-0.72, 0.28), (-0.2, 0.275), (0.2, 0.26)], 0.34, st, 0.05, ([(-0.52, 0.17), (0.3, 0.17), (0.3, -0.42), (-0.52, -0.42)],), smooth=140)
    a = np.linspace(0, tau, 180, endpoint=False); u = np.linspace(0, 1, 50); A, U = np.meshgrid(a, u); fl = np.clip(np.cos(A * 6 + math.pi) - 0.35, 0, 1) / 0.65; rr = 0.37 * (1 - 0.17 * fl * np.clip((U - 0.38) / 0.16, 0, 1)) * (1 - 0.06 * np.clip((U - 0.93) / 0.07, 0, 1)); P = np.stack([-0.5 + 0.77 * U, np.cos(A) * rr, -0.125 + np.sin(A) * rr], -1); P = np.concatenate([[np.broadcast_to((-0.5, 0, -0.125), (180, 3))], P, [np.broadcast_to((0.27, 0, -0.125), (180, 3))]]); sheet(P, smooth if k != 3 else st, cv=True, sharp=0.6)
    if k in (2, 3): ring(-0.42, 0.37, 0.37, ft, 0, -0.125, 0.03, 0.006)
    for q in range(6): s = q * tau / 6 + 0.26; boulder(hole(), (0.035, 0.03, 0.03), (-0.4, math.cos(s) * 0.365, -0.125 + math.sin(s) * 0.365), 3, 1, 0.9, 1, 0, sub=3) if k != 3 else None
    plate([(-0.98, 0.12), (-0.82, 0.2), (-0.84, 0.38), (-0.98, 0.52), (-1.2, 0.58), (-1.24, 0.52), (-1.08, 0.42), (-1.06, 0.25)], 0.12, smooth, 0.03, smooth=60)
    tube([(0.12, 0, -0.5), (0.08, 0, -0.78), (-0.16, 0, -0.95), (-0.45, 0, -0.9), (-0.6, 0, -0.7), (-0.66, 0, -0.5)], [(0.032, 0.085)] * 6, ft, 18, 50, up=(0, 1, 0)); tube([(-0.28, 0, -0.5), (-0.3, 0, -0.64), (-0.22, 0, -0.78)], [(0.045, 0.05), (0.035, 0.045), (0.02, 0.035)], smooth, 12, 16, up=(0, 1, 0))
    g = [(-0.98, 0, -0.12), (-1.14, 0, -0.45), (-1.27, 0, -0.85), (-1.45, 0, -1.25), (-1.62, 0, -1.5)]; tube(g, [(0.24, 0.1), (0.25, 0.1), (0.245, 0.1), (0.285, 0.1), (0.315, 0.1)], ft if k in (2, 3) else st, 30, 50, up=(0, 1, 0), round=0.05); grip = ivory() if k == 3 else wd; tube([(-1.02, 0, -0.2)] + g[1:4] + [(-1.61, 0, -1.485)], [(0.2, 0.17), (0.215, 0.185), (0.205, 0.19), (0.25, 0.2), (0.27, 0.19)], grip, 36, 60, up=(0, 1, 0), round=0.07)
    for x, z in ((-0.78, -0.02), (-0.62, -0.47), (0.36, -0.36), (-0.85, -0.3)): screw(x, z, -0.16, ft if k in (2, 3, 9) else st)
    if k == 0: wrap(g[1:4], [(0.25, 0.215), (0.245, 0.215), (0.28, 0.225)], twine(), 0.032, 11)
    else: screw(-1.3, -0.88, -0.185, ft, 0.05)
    if k == 3: o = plate([(math.sin(i * math.pi / 5) * (0.1 if i % 2 else 0.04) * -1, math.cos(i * math.pi / 5) * (0.1 if i % 2 else 0.04) * -1) for i in range(10)], 0.03, ft, 0.008); o.location = (-1.36, -0.2, -1.1)
    if k == 3: scrolls([(-0.86, -0.2, 0.17, 1, 200), (-0.74, 0.1, 0.11, -1, 120), (0.37, -0.12, 0.05, 1, 90)], -0.178, ft, 0.015); scrolls([(0.62 + 0.2 * i, 0.0, 0.05, 1 if i % 2 else -1, 90 * (1 if i % 2 else -1)) for i in range(6)], -0.152, ft, 0.01); ring(1.94, 0.15, 0.15, ft, w=0.03, t=0.012); ring(0.42, 0.15, 0.15, ft, w=0.03, t=0.012)
    if heavy:
        for x in (0.5, 2.0): ring(x, R, R, ft, w=0.035, t=0.012)
    return -14, 10, 24, False


def gunstock(mat, pts, rad, n=90): return tube(pts, rad, mat, 40, n, up=(0, 1, 0), round=0.03)


def rifle_(k):
    F = finish_of(k); st, wd, ft = F['steel'], F['wood'], F['fit']; sm = F.get('plainsteel', st); z = 0.13; k0 = mark()
    gunstock(wd, [(-2.35, 0, -0.52), (-1.9, 0, -0.42), (-1.35, 0, -0.24), (-0.95, 0, -0.1), (-0.45, 0, -0.06), (0.3, 0, -0.03), (1.0, 0, 0.0), (1.55, 0, 0.02)], [(0.36, 0.14), (0.31, 0.15), (0.205, 0.13), (0.145, 0.115), (0.23, 0.16), (0.18, 0.155), (0.155, 0.14), (0.13, 0.125)])
    barrel(-0.62, 2.45, 0.145, st, z=z, sides=8, r1=0.125); tube([(0.2, 0, -0.135), (2.3, 0, -0.03)], 0.028, ft if k else wd, 10, 6); tube([(-2.43, 0, -0.545), (-2.33, 0, -0.515)], [(0.37, 0.15), (0.37, 0.155)], ft, 40, 12, up=(0, 1, 0), round=0.03)
    for x, rz in ((0.35, 0.215), (0.98, 0.2), (1.5, 0.185)): ring(x, 0.165, rz, ft, 0, 0.06, 0.045, 0.016)
    plate([(-1.0, -0.06), (-0.85, 0.07), (-0.4, 0.09), (0.1, 0.04), (0.14, -0.04), (-0.1, -0.13), (-0.6, -0.2), (-0.9, -0.17)], 0.08, st, 0.025, smooth=70, y=-0.16); plate([(-0.5, -0.04), (-0.38, -0.05), (-0.32, 0.12), (-0.22, 0.24), (-0.24, 0.32), (-0.36, 0.3), (-0.46, 0.42), (-0.62, 0.47), (-0.64, 0.42), (-0.52, 0.34), (-0.48, 0.16)], 0.1, sm, 0.025, smooth=70, y=-0.24); boulder(sm, (0.07, 0.07, 0.09), (-0.2, -0.17, 0.2), 4, 2, 0.9, 0.97, 0, sub=4); screw(-0.44, 0.02, -0.29, ft, 0.045)
    tube([(0.02, 0, -0.22), (-0.04, 0, -0.4), (-0.24, 0, -0.52), (-0.5, 0, -0.49), (-0.66, 0, -0.36), (-0.86, 0, -0.32), (-1.02, 0, -0.34)], [(0.024, 0.075)] * 7, ft, 16, 50, up=(0, 1, 0)); tube([(-0.34, 0, -0.24), (-0.38, 0, -0.34), (-0.33, 0, -0.44)], 0.032, sm, 10, 14)
    plate([(2.24, z + 0.1), (2.36, z + 0.1), (2.34, z + 0.22), (2.28, z + 0.22)], 0.045, ft, 0.01); plate([(0.35, z + 0.12), (0.72, z + 0.12), (0.66, z + 0.17), (0.48, z + 0.19), (0.44, z + 0.29), (0.38, z + 0.29)], 0.12, sm, 0.015)
    if k == 0: wrap([(-1.2, 0, -0.18), (-0.95, 0, -0.1), (-0.78, 0, -0.075)], [(0.19, 0.145), (0.155, 0.13), (0.19, 0.145)], twine(), 0.03, 9); wrap([(0.62, 0, 0.05), (0.78, 0, 0.05)], (0.21, 0.165), twine(), 0.028, 4)
    if k >= 2: o = plate([(0, 0.13), (0.14, 0.1), (0.24, 0.0), (0.14, -0.1), (0, -0.13), (-0.14, -0.1), (-0.24, 0), (-0.14, 0.1)], 0.03, ft, 0.01, smooth=60, y=0); o.matrix_world = place((-1.88, -0.148, -0.43), (0, 14, 0))
    if k == 3:
        for x in (-0.5, 2.3, 1.8): ring(x, 0.135, 0.135, ft, 0, z, 0.03, 0.006)
        scrolls([(-0.78, -0.04, 0.075, 1, 180), (-0.62, -0.06, 0.06, -1, 60), (-0.1, -0.02, 0.07, -1, 0)], -0.205, ft, 0.011); scrolls([(0.0 + 0.24 * i, z, 0.05, 1 if i % 2 else -1, 90 * (1 if i % 2 else -1)) for i in range(9)], -0.136, ft, 0.011); scrolls([(-1.5, -0.3, 0.09, -1, 0), (-2.18, -0.52, 0.1, 1, 180)], -0.15, ft, 0.012)
        for s in (1, -1): tube([(-1.45 - 0.5 * t, -0.155 + 0.02 * abs(t - 0.5), -0.27 - 0.18 * t + s * 0.13 * math.sin(math.pi * t)) for t in np.linspace(0, 1, 20)], 0.01, ft, 6, smooth=False)
    group(k0, place((0, 0, 0), (0, 0, 0), (0.9, 1.15, 1.15))); return -14, 12, 41, False


def shell(at, turn, size=1, mat=None):
    """Латунная гильза 1870-х с пыжом."""
    br = metal('#9A6418', '#F2C862', 0.22, 2, 0, 0.7, 0.003, lit='#FFF0B4'); k0 = mark(); lathe([(0, 0), (0.3, 0), (0.33, 0.03), (0.33, 0.09), (0.27, 0.12), (0.265, 1.1), (0.25, 1.13), (0.23, 1.13), (0.23, 1.06)], br, sides=70, sharp=0.5); lathe([(0.232, 1.05), (0.1, 1.07), (0, 1.07)], plain('#8E6E44', '#D8BC88', 0.9, 6, light=0), sides=40); lathe([(0, -0.01), (0.1, -0.012), (0.11, 0.0)], metal('#7A4A18', '#C88848', 0.3), sides=30); group(k0, place(at, turn, size))


def shotgun_(k):
    F = finish_of(k); st, wd, ft = F['steel'], F['wood'], F['fit']; sm = F.get('plainsteel', st); z = 0.13; w = 0.19
    gunstock(wd, [(-2.1, 0, -0.62), (-1.7, 0, -0.5), (-1.2, 0, -0.28), (-0.85, 0, -0.1), (-0.5, 0, 0.0)], [(0.4, 0.18), (0.36, 0.19), (0.25, 0.17), (0.185, 0.16), (0.22, 0.22)]); tube([(-2.2, 0, -0.655), (-2.08, 0, -0.61)], [(0.41, 0.195), (0.41, 0.2)], ft, 40, 12, up=(0, 1, 0), round=0.035)
    for s in (-1, 1): barrel(-0.28, 1.75, w * 1.02, st, y=s * w, z=z, bore=0.76, r1=w * 0.95)
    tube([(-0.25, 0, z + 0.16), (1.72, 0, z + 0.14)], [(0.05, 0.05)] * 2, st, 12, 8); ball(ft, (1.62, 0, z + 0.22), 0.045, 3); tube([(0.1, 0, -0.06), (0.5, 0, -0.07), (0.95, 0, 0.0)], [(0.17, 0.27), (0.16, 0.26), (0.08, 0.18)], wd, 30, 40, up=(0, 1, 0), round=0.1)
    plate([(-0.62, 0.16), (-0.5, 0.27), (-0.26, 0.31), (-0.1, 0.2), (-0.02, -0.02), (-0.1, -0.2), (-0.5, -0.24), (-0.75, -0.15), (-0.8, 0.0)], 0.62, st, 0.07, smooth=80)
    for s in (-1, 1): plate([(-0.5, 0.05), (-0.36, 0.05), (-0.34, 0.25), (-0.24, 0.36), (-0.27, 0.43), (-0.4, 0.41), (-0.52, 0.54), (-0.72, 0.6), (-0.73, 0.54), (-0.6, 0.45), (-0.52, 0.28)], 0.12, sm, 0.03, smooth=70, y=s * 0.36); screw(-0.43, 0.1, -0.44 if s < 0 else 0.44, ft, 0.05)
    tube([(0.0, 0, -0.18), (-0.04, 0, -0.4), (-0.25, 0, -0.56), (-0.55, 0, -0.53), (-0.72, 0, -0.38), (-0.95, 0, -0.3)], [(0.026, 0.085)] * 6, ft, 16, 50, up=(0, 1, 0))
    for x in (-0.28, -0.46): tube([(x, 0, -0.2), (x - 0.05, 0, -0.34), (x + 0.02, 0, -0.46)], 0.034, sm, 10, 14)
    if k == 0: wrap([(-1.15, 0, -0.26), (-0.9, 0, -0.12), (-0.78, 0, -0.07)], [(0.25, 0.19), (0.205, 0.18), (0.21, 0.19)], twine(), 0.034, 9); wrap([(1.1, 0, z), (1.3, 0, z)], (0.215, 0.405), twine(), 0.032, 5)
    if k == 3:
        for x in (0.1, 1.25):
            for s in (-1, 1): ring(x, w, w, ft, s * w, z, 0.04, 0.006)
    if k == 3: scrolls([(-0.62, 0.0, 0.085, 1, 180), (-0.22, 0.02, 0.1, -1, 0), (-0.24, -0.13, 0.05, 1, 90)], -0.315, ft, 0.014); scrolls([(0.3 + 0.2 * i, z + 0.03, 0.055, 1 if i % 2 else -1, 90 * (1 if i % 2 else -1)) for i in range(5)], -0.385, ft, 0.012); scrolls([(-1.3, -0.34, 0.1, -1, 0), (-1.92, -0.6, 0.11, 1, 180)], -0.19, ft, 0.014)
    if k >= 2: o = plate([(0, 0.12), (0.18, 0.0), (0, -0.12), (-0.18, 0)], 0.03, ft, 0.01, smooth=50); o.matrix_world = place((-1.62, -0.19, -0.47), (0, 18, 0))
    look = lambda turn, tilt, roll: Matrix.Rotation(math.radians(roll), 4, 'Z') @ Matrix.Rotation(math.radians(tilt - 90), 4, 'X') @ Matrix.Rotation(math.radians(turn), 4, 'Z')
    view = (-34, 24, 30); k0 = mark(); shell((0, 0, 0), (0, 0, 0), 0.78); shell((0.5, -0.55, 0.22), (0, 90, 28), 0.78); group(k0, look(*view).inverted() @ Matrix.Translation((0.55, -1.25, 0.9)) @ look(0, 24, 0)); return (*view, False)


def feather(at, turn, size, a, b, n=60):
    """Оперение стрелы: бородки, скошенный край."""
    m = Mat('feather'); t, s = m.attr('along'), m.attr('side'); l = m.math('ABSOLUTE', m.math('SINE', m.mul(m.sub(t, m.mul(s, 0.25)), 110))); col = m.mix(m.step(m.math('ABSOLUTE', m.sub(t, 0.55)), 0.2, 0.17), m.ramp(l, (0.1, a[0]), (0.8, a[1])), m.ramp(l, (0.1, b[0]), (0.8, b[1]))); mt = m.done(col, 0.7, bump=((l, 0.01),), light=0, ao=0.1, sss=0.15, sub='#FFE0C0')
    T, S = np.meshgrid(np.linspace(0, 1, n), np.linspace(0, 1, 9), indexing='ij'); h = 0.19 * np.minimum(1, (1 - T) * 1.5 + 0.02) ** 0.7 * np.minimum(1, T * 7 + 0.25); notch = 1 - 0.25 * (np.abs(T - 0.36) < 0.012) - 0.2 * (np.abs(T - 0.72) < 0.01); o = sheet(np.stack([-T * 0.0 + 0.72 * T - S * h * 0.55, 0.012 * np.sin(T * 12) * S, 0.03 + S * h * notch], -1), mt, thick=0.008, attrs={'side': S.ravel(), 'along': T.ravel()}); o.matrix_world = place(at, turn, size); return o


def arrow(k, at, turn, size=1):
    k0 = mark(); L = 3.3; sh = wood('#6A4826', '#B08850', '#DCC08A', 0, (0.0, 0.1), 20, 0.5) if k else wood('#3E2A1A', '#7A5A3A', '#A88660', 0, (0.0, 0.1), 20, 0.8); p = [(0, 0, 0), (L * 0.33, 0, 0.03 if k == 0 else 0), (L * 0.66, 0, -0.02 if k == 0 else 0), (L, 0, 0)]; tube(p, 0.037, sh, 14, 40, round=0.02)
    A = [(('#6A5A4A', '#A8987E'), ('#3A2E26', '#6A584A')), (('#CFC4B0', '#FBF6EA'), ('#8A2418', '#C8402C')), (('#CFC4B0', '#FFFAF0'), ('#1E3A5E', '#3E6A9A')), (('#3A2418', '#7A5232'), ('#E8DCC4', '#FFFDF6'))][k]
    for q in (0, 120, 240): feather((0.1, 0, 0), (q + 20, 0, 0), 1.15, *A)
    sin = twine('#9A7A50', '#E8D2A4') if k < 3 else metal('#B87818', '#FFD870', 0.2); wrap([(0.93, 0, 0), (1.06, 0, 0)], (0.05, 0.05), sin, 0.016, 5); wrap([(0.04, 0, 0), (0.14, 0, 0)], (0.05, 0.05), sin, 0.016, 4); wrap([(L - 0.2, 0, 0), (L + 0.02, 0, 0)], (0.055, 0.055), sin, 0.018, 7)
    if k == 0: st = plain('#4A4C50', '#A8A298', 0.35, 5, 0.03, light=0.4); o = boulder(st, (0.34, 0.06, 0.18), (L + 0.24, 0, 0), 40, 4, 0.75, 0.98, 0.05, 3); c = get(o); c[:, 2] *= np.clip(1.15 - (c[:, 0] + 0.34) / 0.68, 0.05, 1); put(o, c)
    else:
        mt = plain(*(('#8E98A2', '#CFD7DF') if k == 1 else ('#AEBBCB', '#F4F9FF') if k == 2 else ('#D8D8DC', '#FFFFFF')), 0.3, 3, 0.003, metal=0.55, light=0.5, lit='#FFFFFF'); W = [0, 0.17, 0.22, 0.24][k]; H = [0, 0.55, 0.68, 0.72][k]; X0 = L - 0.06; pts = [(0, 0.03), (0.1, 0.035), (0.02, W), (H, 0), (0.02, -W), (0.1, -0.035), (0, -0.03)]; T = np.linspace(0, 1, 30)[:, None]; S = np.linspace(-1, 1, 21)[None]; w = W * (1 - T ** 1.45) * (0.82 + 0.18 * np.cos(T * 3)) + 0.001; x = X0 + 0.05 + H * T - 0.2 * np.abs(S) ** 1.6 * (1 - T) ** 2.5
        for s in (-1, 1): sheet(np.stack([x * np.ones_like(S), s * 0.035 * (1 - np.abs(S)) * (1 - T * 0.8), w * S], -1), mt, sharp=0.2)
    group(k0, place(at, turn, size))


def bow_(k):
    """Изогнутый лук: плечи с обратным загибом, обмотка, тетива и две стрелы."""
    up = [(0.12, 0), (0.13, 0.35), (0.16, 0.75), (0.06, 1.25), (-0.27, 1.75), (-0.66, 2.1), (-0.86, 2.3), (-0.86, 2.5), (-0.68, 2.66)]; rad = [(0.125, 0.125), (0.12, 0.13), (0.095, 0.19), (0.088, 0.185), (0.08, 0.165), (0.07, 0.135), (0.062, 0.11), (0.056, 0.09), (0.05, 0.075)]; pts = np.array([(x, 0, -z) for x, z in up[:0:-1]] + [(x, 0, z) for x, z in up]); R = np.array(rad[:0:-1] + rad) * (0.9, 1.35)
    if k == 0: r = np.random.default_rng(3); pts[:, 0] += r.uniform(-0.07, 0.07, len(pts)); pts[:, 2] += r.uniform(-0.04, 0.04, len(pts)); R = R * r.uniform(1.05, 1.3, (len(R), 1)); R[:, 1] = R[:, 0] * 1.05
    mat = [wood('#2E1E12', '#6A4A2E', '#9A7A54', 2, (0.1, 0.1), 12, 0.85, bump=0.03, wear=0.3), wood('#8A6236', '#C69E66', '#EBD2A0', 2, (0.3, 0.3), 9, 0.5, wear=0.2), wood('#3E1A0A', '#8A4A1E', '#C4803E', 2, (0.3, 0.3), 10, 0.28, coat=0.7, wild=0.6, wear=0.2), wood('#8A5410', '#D89A2C', '#FFD768', 2, (0.3, 0.3), 8, 0.2, coat=1, wild=0.9, wear=0.3)][k]
    o = tube(pts, R, mat, 32, 260, up=(0, 1, 0), round=0.06)
    if k == 0:
        warp(o, 0.03, 4, 3, 2)
        for i, (t, s) in enumerate(((0.62, 1), (0.3, 1), (0.8, -1))): p = spline(pts, 100)[int(t * 99)]; boulder(mat, (0.1, 0.09, 0.09), (p[0] + s * 0.09, -0.03, p[2]), 6, i, 0.75, 0.95, 0.05, sub=4)
    line = spline(pts, 400); rr = spline(R, 400); at = lambda a, b: (line[int(a * 399):int(b * 399)], rr[int(a * 399):int(b * 399)]); leather = plain(*(('#3A2214', '#7A5232') if k == 0 else ('#4A2412', '#8E5230') if k == 1 else ('#3E140A', '#8E3A1E') if k == 2 else ('#F0E2C4', '#FFFAEC')), 0.6, 9, 0.02, light=0.2); sinew = twine('#A8885A', '#F0DCB0') if k else twine()
    def bind(a, b, m, w, turns, pad=0.01): q, e = at(a, b); wrap(q[::4], e[::4] + pad, m, w, turns)
    bind(0.435, 0.565, leather, 0.05, 11, 0.015)
    for a, b in ((0.42, 0.435), (0.565, 0.58)): bind(a, b, sinew if k < 2 else metal('#B87818', '#FFD870', 0.2), 0.022, 3, 0.03)
    for a in ((0.3, 0.7) if k == 0 else (0.2, 0.33, 0.67, 0.8)): bind(a - 0.016, a + 0.016, sinew, 0.02, 7)
    if k >= 2:
        fm = metal('#A06A1C', '#F0C258', 0.18, lit='#FFF0B0') if k == 2 else metal('#B87818', '#FFD870', 0.16, lit='#FFF6C8'); horn = plain('#1A1210', '#4A3628', 0.25, 4, coat=0.7, light=0.2) if k == 2 else ivory()
        for a, b in ((0.0, 0.055), (0.945, 1.0)): q, e = at(a, b); tube(q, e + 0.012, horn, 24, smooth=False, up=(0, 1, 0), round=0)
        for a in (0.062, 0.938) + ((0.26, 0.74) if k == 3 else ()): bind(a - 0.006, a + 0.006, fm, 0.022, 2, 0.006)
    if k == 3:  # бусы и перья у рукояти
        bd = [plain('#1E6A7A', '#46B0BE', 0.3, coat=0.5, light=0), plain('#8E1E14', '#D0402A', 0.3, coat=0.5, light=0), plain('#E8DCC0', '#FFFFF4', 0.3, light=0)]
        for j, x in enumerate((0.24, 0.34)):
            for i in range(7): ball(bd[(i + j) % 3], (x + 0.01 * i, -0.16, 0.5 - 0.085 * i - 0.05 * j), 0.045, 3)
            feather((x + 0.07, -0.16, -0.08 - 0.05 * j), (0, 75 + j * 14, 0), 1.0, ('#3A2418', '#6A4A30'), ('#E8DCC4', '#FFFDF6'))
    n0, n1 = line[int(0.06 * 399)], line[int(0.94 * 399)]; off = np.array((-0.075, 0, 0)); tube([n0 + off, (n0 + n1) / 2 + off, n1 + off], 0.02, twine('#B8A684', '#FFF6E0'), 8, 30)
    for e in (n0, n1): wrap([e - (0, 0, 0.05), e + (0, 0, 0.05)], (0.085, 0.12), twine('#B8A684', '#FFF6E0'), 0.018, 4)
    wrap([(n0 + n1) / 2 + off - (0, 0, 0.14), (n0 + n1) / 2 + off + (0, 0, 0.14)], (0.022, 0.022), sinew, 0.014, 9)
    arrow(k, (-1.95, -0.3, 0.52), (0, 10, 0), 1.12); arrow(k, (-1.9, -0.22, -0.72), (0, -9, 0), 1.12); return 24, 8, -42, False


def knife_(k):
    """Боуи: настоящий спуск к лезвию, скос обуха, крестовина, рукоять."""
    F = finish_of(k); n, m = 240, 46; x = np.linspace(0, 1, n); L = 2.75; top = np.where(x < 0.62, 0.3 + 0.02 * np.sin(x * 4), 0.3 - 0.33 * np.clip((x - 0.62) / 0.38, 0, 1) ** 1.25 + 0.0) ; top = np.where(x < 0.62, 0.315, 0.315 - 0.3 * ((x - 0.62) / 0.38) ** 0.85 * (0.55 + 0.45 * (x - 0.62) / 0.38)); low = -0.33 - 0.035 * np.sin(np.clip(x / 0.8, 0, 1) * math.pi) + 0.345 * np.clip((x - 0.66) / 0.34, 0, 1) ** 2.3; low = np.where(x < 0.055, -0.26, low)
    if k == 0: r = fbm(np.c_[x * 20, x * 0, x * 0], 1, 3, 2); low = low + 0.012 * r + 0.05 * np.exp(-((x - 0.37) / 0.012) ** 2) + 0.035 * np.exp(-((x - 0.55) / 0.008) ** 2) + 0.03 * np.exp(-((x - 0.72) / 0.01) ** 2)
    s = np.linspace(0, 1, m)[None]; X = np.repeat(x[:, None] * L, m, 1); Z = low[:, None] + (top - low)[:, None] * s; h = (top - low)[:, None]; d = h * s; bev = np.minimum(0.3, h * 0.55); T = 0.062 * np.clip(d / np.maximum(bev, 1e-4), 0, 1); dt = h * (1 - s); swedge = np.clip((x[:, None] - 0.6) / 0.05, 0, 1); T = np.minimum(T, 0.062 * (1 - swedge) + swedge * np.clip(dt / 0.1, 0.05, 1) * 0.062); T = T * np.clip((1 - x[:, None]) * 14, 0.02, 1)
    if k >= 2: fz = np.clip(0.5 - (np.abs(Z - 0.2) - 0.045) / 0.02, 0, 1) * np.clip((x[:, None] - 0.05) / 0.01, 0, 1) * np.clip((0.6 - x[:, None]) / 0.02, 0, 1); T = T - 0.02 * fz
    sm = F['steel'] if k < 1 else blade(k); flat = (d > bev * 0.98).astype(float)
    for q in (-1, 1): sheet(np.stack([X, q * T, Z], -1), sm, sharp=0.1, attrs={'flat': flat.ravel(), 'lx': (X / L).ravel(), 'lz': s.repeat(n, 0).ravel()})
    a = np.stack([np.stack([X[:, -1], -T[:, -1], Z[:, -1]], -1), np.stack([X[:, -1], T[:, -1], Z[:, -1]], -1)], 1); sheet(a, sm)
    ft = F['fit'] if k != 3 else metal('#A8AAB0', '#FFFFFF', 0.16, 2, 0, 0.9, 0.002, lit='#FFFFFF'); c = 0.1 if k else 0.03; tube([(-0.02 + c, 0, 0.6), (-0.05, 0, 0.42), (-0.06, 0, 0), (-0.05, 0, -0.44), (-0.02 - c, 0, -0.64)], [(0.085, 0.1), (0.075, 0.12), (0.09, 0.16), (0.075, 0.12), (0.085, 0.1)], ft, 24, 60, up=(0, 1, 0), round=0.06)
    if k:
        for z in (0.62, -0.66): ball(ft, (c * (1 if z > 0 else -1) - 0.02, 0, z), 0.11, 4)
    g = [(-0.12, 0, 0), (-0.5, 0, 0.02), (-0.95, 0, 0.02), (-1.35, 0, -0.03), (-1.62, 0, -0.07)]; gr = [(0.18, 0.13), (0.215, 0.15), (0.19, 0.145), (0.22, 0.15), (0.25, 0.15)]; tube(g, gr, ivory() if k == 3 else F['wood'], 36, 60, up=(0, 1, 0), round=0.05)
    if k == 0: wrap(g[:4], np.array(gr[:4]) + 0.012, twine(), 0.04, 16)
    else:
        tube([(-1.58, 0, -0.065), (-1.74, 0, -0.09)], [(0.265, 0.165), (0.235, 0.15)], ft, 36, 20, up=(0, 1, 0), round=0.05)
        for x_ in (-0.4, -0.85, -1.3): screw(x_, 0.0 if x_ > -1.2 else -0.03, -0.15, ft if k != 3 else metal('#B87818', '#FFD870', 0.16), 0.055)
        wrap([(-0.14, 0, 0), (-0.2, 0, 0)], (0.19, 0.14), ft, 0.025, 2)
    if k == 3: gg = metal('#B87818', '#FFD870', 0.16, lit='#FFF6C8'); scrolls([(0.3 + 0.235 * i, 0.19, 0.075, 1 if i % 2 else -1, 90 * (1 if i % 2 else -1)) for i in range(6)], -0.046, gg, 0.013); tube([(0.16, -0.046, 0.285), (1.62, -0.046, 0.285)], 0.009, gg, 6, 10); tube([(0.16, -0.06, 0.09), (1.62, -0.06, 0.09)], 0.009, gg, 6, 10)
    if k >= 2: gd = metal('#B87818', '#FFD870', 0.16); wrap([(-1.5, 0, -0.055), (-1.56, 0, -0.06)], (0.235, 0.155), gd, 0.022, 2)
    return 8, 6, 43, False


def blade(k):
    """Полированный клинок: косые полосы света по плоскости, спуск матовее."""
    m = Mat('blade'); f, lx, lz = m.attr('flat'), m.attr('lx'), m.attr('lz'); gr = m.noise(26, 3, 0.6, stretch=(1.6, 1, 0.12)); q = m.add(m.add(m.mul(lx, 2.3), m.mul(lz, -0.42)), m.mul(m.noise(0.9, 2), 0.5)); band = m.math('ABSOLUTE', m.math('SINE', m.mul(q, 3.1))); c = (('#59636F', '#8E99A6', '#DCE3EA'), ('#66768C', '#A9B8CA', '#FFFFFF'), ('#8490A0', '#C4CEDA', '#FFFFFF'))[k - 1]
    col = m.ramp(m.add(m.mul(band, 0.85), m.mul(gr, 0.15)), (0.15, c[0]), (0.5, c[1]), (0.92, c[2])); bev = m.ramp(m.add(m.mul(lx, 0.5), m.mul(gr, 0.5)), (0.3, '#A8B2BE'), (0.7, '#F6FAFF')); col = m.mix(f, bev, col); return m.done(col, m.add(m.mul(m.inv(f), 0.12), 0.34 if k == 1 else 0.26), 0.75, [(gr, 0.002)], light=0.8, lit='#FFFFFF', ao=0.2, radius=0.012)


LEVELS = ('', '_standard', '_fine', '_master')
ALL = {kind + s: (lambda f=f, k=k: f(k)) for kind, f in (('revolver', revolver_), ('rifle', rifle_), ('shotgun', shotgun_), ('bow', bow_), ('knife', knife_)) for k, s in enumerate(LEVELS)}
ALL['revolver_tuned'] = lambda: revolver_(9)
