"""Общая мастерская значков: сетки, материалы, свет, съёмка и отделка. Сами предметы — в соседних файлах."""
import bpy, math, random, os
import numpy as np
from mathutils import Matrix, Vector, noise
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / '.work/icons'
tau = math.tau
MATTE = False  # еда не блестит: по отзыву автора


def rgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c)


# ---------- материалы ----------
class Mat:
    """Короткая запись узлов. Каждый приём возвращает выход узла или число."""
    def __init__(s, name='m'):
        s.m = bpy.data.materials.new(name); s.m.use_nodes = True; s.t = s.m.node_tree
        s.b = next(n for n in s.t.nodes if n.type == 'BSDF_PRINCIPLED'); s.out = next(n for n in s.t.nodes if n.type == 'OUTPUT_MATERIAL')
        s.co = s.new('TexCoord').outputs['Object']

    def new(s, kind): return s.t.nodes.new('ShaderNode' + kind)

    def put(s, sock, val):
        if isinstance(val, bpy.types.NodeSocket): s.t.links.new(val, sock)
        elif isinstance(val, str): sock.default_value = (*rgb(val), 1)
        elif val is not None:
            try: sock.default_value = val
            except (TypeError, ValueError): sock.default_value = (val, val, val, 1) if len(sock.default_value) == 4 else (val, val, val)

    def at(s, stretch=(1, 1, 1), turn=(0, 0, 0), move=(0, 0, 0), co=None):
        n = s.new('Mapping'); s.put(n.inputs['Vector'], co or s.co); n.inputs['Scale'].default_value = stretch; n.inputs['Rotation'].default_value = turn; n.inputs['Location'].default_value = move
        return n.outputs[0]

    def noise(s, scale=4, detail=4, rough=0.55, stretch=None, dist=0, co=None, move=(0, 0, 0)):
        n = s.new('TexNoise'); s.put(n.inputs['Vector'], s.at(stretch or (1, 1, 1), co=co, move=move))
        for k, v in (('Scale', scale), ('Detail', detail), ('Roughness', rough), ('Distortion', dist)): n.inputs[k].default_value = v
        return n.outputs[0]

    def voro(s, scale=6, stretch=None, feature='F1', rand=1, out='Distance', co=None):
        n = s.new('TexVoronoi'); n.feature = feature; s.put(n.inputs['Vector'], s.at(stretch or (1, 1, 1), co=co)); n.inputs['Scale'].default_value = scale; n.inputs['Randomness'].default_value = rand
        return n.outputs[out]

    def xyz(s, co=None):
        n = s.new('SeparateXYZ'); s.put(n.inputs[0], co or s.co); return n.outputs[0], n.outputs[1], n.outputs[2]

    def vec(s, x, y, z):
        n = s.new('CombineXYZ')
        for i, v in enumerate((x, y, z)): s.put(n.inputs[i], v)
        return n.outputs[0]

    def math(s, op, a, b=0.0, c=0.0, clamp=False):
        n = s.new('Math'); n.operation = op; n.use_clamp = clamp
        for i, v in enumerate((a, b, c)): s.put(n.inputs[i], v)
        return n.outputs[0]

    def add(s, a, b): return s.math('ADD', a, b)
    def sub(s, a, b): return s.math('SUBTRACT', a, b)
    def mul(s, a, b): return s.math('MULTIPLY', a, b)
    def inv(s, a): return s.math('SUBTRACT', 1, a)
    def attr(s, name, out='Fac'): n = s.new('Attribute'); n.attribute_name = name; return n.outputs[out]

    def step(s, f, lo, hi, a=0, b=1):
        n = s.new('MapRange'); n.interpolation_type = 'SMOOTHSTEP'; s.put(n.inputs[0], f)
        if lo > hi: lo, hi, a, b = hi, lo, b, a
        for i, v in zip((1, 2, 3, 4), (lo, hi, a, b)): n.inputs[i].default_value = v
        return n.outputs[0]

    def ramp(s, f, *stops):
        n = s.new('ValToRGB'); s.put(n.inputs[0], f); e = n.color_ramp.elements; n.color_ramp.interpolation = 'LINEAR'
        while len(e) < len(stops): e.new(0.5)
        for k, (p, c) in enumerate(stops): e[k].position = p; e[k].color = (*rgb(c), 1) if isinstance(c, str) else (c, c, c, 1)
        return n.outputs[0]

    def mix(s, f, a, b, mode='MIX'):
        n = s.new('Mix'); n.data_type = 'RGBA'; n.blend_type = mode; n.clamp_result = False; s.put(n.inputs[0], f); s.put(n.inputs[6], a); s.put(n.inputs[7], b)
        return n.outputs[2]

    def ao(s, dist=0.4, inside=False): n = s.new('AmbientOcclusion'); n.samples = 6; n.inputs['Distance'].default_value = dist; n.inside = inside; return n.outputs['AO']
    def point(s): return s.new('NewGeometry').outputs['Pointiness']
    def facing(s, blend=0.5): n = s.new('LayerWeight'); n.inputs[0].default_value = blend; return n.outputs['Facing']
    def rand(s): return s.new('ObjectInfo').outputs['Random']

    def edge(s, radius=0.03, lo=0.004, hi=0.09):
        """1 на рёбрах: нормаль скругления отходит от настоящей."""
        b, g, d = s.new('Bevel'), s.new('NewGeometry'), s.new('VectorMath'); b.samples = 6; b.inputs['Radius'].default_value = radius; d.operation = 'DOT_PRODUCT'
        s.put(d.inputs[0], b.outputs[0]); s.put(d.inputs[1], g.outputs['Normal']); return s.step(s.inv(d.outputs['Value']), lo, hi)

    def done(s, base, rough=0.6, metal=0, bump=(), sss=0, sub=None, coat=0, coatr=0.1, spec=0.5, glow=None, glowp=1, alpha=None, ao=0.35, shade='#4A3A44', light=0.25, lit='#FFE2B0', radius=0.025, sheen=0):
        """Отделка одна на всех: во впадинах темнее и холоднее, по рёбрам светлее и теплее."""
        if MATTE and not metal: coat, spec = 0, spec * 0.35; rough = max(rough, 0.55) if isinstance(rough, (int, float)) else s.math('MAXIMUM', rough, 0.5)
        if ao: base = s.mix(1, base, s.ramp(s.ao(ao), (0.05, shade), (0.8, '#FFFFFF')), 'MULTIPLY')
        if light: base = s.mix(s.mul(s.edge(radius), light), base, lit, 'SCREEN' if not metal else 'MIX')
        b = s.b.inputs; s.put(b['Base Color'], base); s.put(b['Roughness'], rough); s.put(b['Metallic'], metal); s.put(b['Specular IOR Level'], spec if metal else spec * 0.5)
        if sss: s.put(b['Subsurface Weight'], sss); b['Subsurface Radius'].default_value = rgb(sub) if sub else (1, 0.35, 0.2); b['Subsurface Scale'].default_value = 0.09
        if coat: s.put(b['Coat Weight'], coat * 0.65 if isinstance(coat, (int, float)) else coat); s.put(b['Coat Roughness'], coatr)
        if sheen: b['Sheen Weight'].default_value = sheen; b['Sheen Roughness'].default_value = 0.4
        if glow: s.put(b['Emission Color'], glow); s.put(b['Emission Strength'], glowp)
        if alpha is not None: s.put(b['Alpha'], alpha)
        last = None
        for h, k in bump:
            n = s.new('Bump'); s.put(n.inputs['Height'], h); n.inputs['Strength'].default_value = min(1, k * 8); n.inputs['Distance'].default_value = k
            if last: s.t.links.new(last, n.inputs['Normal'])
            last = n.outputs[0]
        if last: s.t.links.new(last, b['Normal']); s.t.links.new(last, b['Coat Normal'])
        return s.m


def wood(dark='#5A3218', mid='#8F5A2C', light='#C08A4C', axis=0, heart=(0.3, -0.9), rings=7, rough=0.5, coat=0, wild=0.35, fine=0.35, bump=0.012, seed=0, wear=0.25, ao=0.35, scale=1):
    """Годовые кольца вокруг сердцевины бревна: на торце круги, вдоль доски — разводы."""
    m = Mat('wood'); c = m.xyz(m.at(move=(seed * 3.1, 0, 0))); o = m.xyz(); a, b = [o[i] for i in range(3) if i != axis]; l = c[axis]
    st = [1, 1, 1]; st[axis] = 0.22
    w = m.noise(1.6 * scale, 3, 0.5, tuple(st), move=(seed * 2.7, seed, seed * 1.3)); w2 = m.mul(m.sub(w, 0.5), wild * 2)
    r = m.math('SQRT', m.add(m.math('POWER', m.math('ADD', a, -heart[0]), 2), m.math('POWER', m.math('ADD', b, -heart[1]), 2)))
    band = m.math('FRACT', m.mul(m.add(r, w2), rings)); band = m.math('MULTIPLY', m.step(band, 0, 0.75), m.step(band, 1, 0.86))
    st[axis] = 0.05; fib = m.noise(38 * scale, 3, 0.6, tuple(st)); big = m.noise(1.1 * scale, 3, move=(seed, 0, 0))
    col = m.ramp(m.add(m.mul(band, 0.45), m.mul(big, 0.6)), (0.1, light), (0.5, mid), (0.95, dark)); col = m.mix(m.mul(m.step(fib, 0.5, 0.72), fine), col, dark)
    return m.done(col, m.math('ADD', rough, m.mul(fib, 0.12)), bump=((fib, bump), (band, bump * 0.6)), coat=coat, light=wear, ao=ao)


def metal(dark='#2A2E33', light='#8C949C', rough=0.3, scale=3, rust=0, wear=0.5, bump=0.004, hammer=0, lit='#E8ECEF', engrave=0, inlay=None, stretch=(1, 1, 1), spots='#3A1C0E', rustc='#8E4A22', ao=0.3, lines=9, radius=0.02):
    """Сталь, железо, латунь: потёртые светлые рёбра, разводы, ржавчина, гравировка завитками."""
    m = Mat('metal'); n = m.noise(scale, 5, 0.6, stretch); f = m.noise(scale * 7, 4, 0.6, stretch)
    col = m.ramp(n, (0.3, dark), (0.7, light)); ro = m.add(rough, m.mul(m.sub(f, 0.5), 0.25)); me = 1.0; bumps = [(f, bump)]
    if hammer: bumps.append((m.voro(hammer, feature='SMOOTH_F1'), 0.02))
    if engrave:
        g = m.noise(engrave, 1, 0.4, dist=1.2); k = m.math('FRACT', m.mul(g, lines)); cut = m.math('MULTIPLY', m.step(k, 0.38, 0.45), m.step(k, 0.62, 0.55)); zone = m.step(m.noise(engrave * 0.45, 1), 0.36, 0.44); cut = m.mul(m.mul(cut, zone), 0.85)
        col = m.mix(cut, col, inlay or '#15120F'); bumps.append((m.inv(cut) if not inlay else cut, 0.008))
    if rust:
        r = m.step(m.add(m.noise(scale * 1.3, 8, 0.7, move=(3, 1, 2)), m.mul(m.inv(m.ao(0.25)), 0.25)), 0.62 - rust * 0.3, 0.72 - rust * 0.3)
        rc = m.ramp(m.noise(scale * 5, 6, 0.7), (0.3, spots), (0.55, rustc), (0.75, '#C07A3C')); col = m.mix(r, col, rc); me = m.math('SUBTRACT', 1, m.mul(r, 0.9)); ro = m.math('ADD', ro, m.mul(r, 0.5)); bumps.append((m.mul(r, m.noise(scale * 9, 5)), 0.02))
    return m.done(col, ro, me, bumps, light=wear, lit=lit, ao=ao, shade='#3A3436', radius=radius)


def plain(dark, light, /, rough=0.6, scale=4, bump=0.01, stretch=(1, 1, 1), detail=5, **k):
    m = Mat('plain'); n = m.noise(scale, detail, 0.6, stretch); return m.done(m.ramp(n, (0.28, dark), (0.72, light)), rough, bump=((m.noise(scale * 5, 4, 0.6, stretch), bump),), **k)


def weave(dark, light, /, threads=60, rough=0.9, bump=0.008, a='u', b='v', ratio=1, stripe=None, extra=None, **k):
    """Ткань: нити вдоль и поперёк по развёртке u, v."""
    m = Mat('weave'); u, v = m.attr(a), m.attr(b)
    s1 = m.math('SINE', m.mul(u, threads * tau * ratio)); s2 = m.math('SINE', m.mul(v, threads * tau)); w = m.math('MAXIMUM', s1, s2); w = m.step(w, -0.3, 1)
    n = m.noise(3, 5); col = m.ramp(m.add(m.mul(n, 0.8), m.mul(w, 0.25)), (0.25, dark), (0.8, light))
    if extra: col = extra(m, col, u, v)
    return m.done(col, rough, bump=((w, bump), (n, 0.02)), sheen=0.25, **k)


# ---------- сетки ----------
def mesh(v, f, mat=None, smooth=True, attrs=None, sharp=None, name='o'):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(map(float, p)) for p in v], [], [tuple(map(int, q)) for q in f]); me.update()
    for k, a in (attrs or {}).items():
        a = np.asarray(a, np.float32)
        if a.ndim == 2:
            l = me.color_attributes.new(k, 'FLOAT_COLOR', 'POINT'); c = np.ones((len(a), 4), np.float32); c[:, :a.shape[1]] = a; l.data.foreach_set('color', c.ravel())
        else: me.attributes.new(k, 'FLOAT', 'POINT').data.foreach_set('value', a.ravel())
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    if mat: me.materials.append(mat)
    if smooth:
        me.shade_smooth()
        if sharp: me.set_sharp_from_angle(angle=sharp)
    return o


def faces(nu, nv, cu=False, cv=False, base=0):
    i, j = np.meshgrid(np.arange(nu if cu else nu - 1), np.arange(nv if cv else nv - 1), indexing='ij'); i, j = i.ravel(), j.ravel(); i2, j2 = (i + 1) % nu, (j + 1) % nv
    return np.stack([i * nv + j, i2 * nv + j, i2 * nv + j2, i * nv + j2], 1) + base


def sheet(P, mat, cu=False, cv=False, thick=0, sharp=None, attrs=None):
    """Поверхность из сетки точек P[u, v]; u и v хранятся как развёртка."""
    P = np.asarray(P, float); nu, nv = P.shape[:2]; u, v = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij')
    o = mesh(P.reshape(-1, 3), faces(nu, nv, cu, cv), mat, sharp=sharp, attrs={'u': u.ravel(), 'v': v.ravel(), **(attrs or {})})
    if thick: k = o.modifiers.new('s', 'SOLIDIFY'); k.thickness = thick; k.offset = 0; k.use_rim = True
    return o


def spline(pts, n=40, closed=False):
    """Плавная линия через точки (любая размерность)."""
    p = np.asarray(pts, float); k = len(p)
    if k == 2 and not closed: t = np.linspace(0, 1, n)[:, None]; return p[0] * (1 - t) + p[1] * t
    g = (lambda i: p[i % k]) if closed else (lambda i: 2 * p[0] - p[1] if i < 0 else 2 * p[-1] - p[-2] if i >= k else p[i]); out = []
    for t in (np.arange(n) * k / n if closed else np.linspace(0, k - 1, n)):
        i = min(int(t), k - 1 if closed else k - 2); t -= i; a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2)
        out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out)


def unit(a): return a / np.maximum(np.linalg.norm(a, axis=-1, keepdims=True), 1e-9)


def tube_points(pts, radius, sides=16, n=40, up=(0, 0, 1), smooth=True, shape=None, twist=0):
    """Труба вдоль линии. radius — число, список по длине или список пар (в сторону, вверх). shape(угол, t) — множитель."""
    p = spline(pts, n) if smooth else np.asarray(pts, float); n = len(p); t = np.linspace(0, 1, n); d = unit(np.gradient(p, axis=0))
    if tuple(up) == (0, 0, 1) and np.abs(d[:, 2]).max() > 0.95: up = min(((0, 1, 0), (1, 0, 0), (0, 0, 1)), key=lambda q: np.abs(d @ np.array(q, float)).max())  # иначе сечение переворачивается
    up = np.broadcast_to(np.asarray(up, float), p.shape); side = np.cross(d, up)
    bad = np.linalg.norm(side, axis=1) < 1e-3; side[bad] = np.cross(d[bad], (0.3, 1, 0.2)); side = unit(side); top = np.cross(side, d)
    r = np.asarray(radius, float)
    if r.ndim == 0: r = np.full((n, 2), float(r))
    else:
        if r.ndim == 1: r = np.stack([r, r], 1)
        if len(r) != n: r = spline(r, n)
    a = np.linspace(0, tau, sides, endpoint=False)[None] + (twist * t)[:, None]; k = np.ones((n, sides)) if shape is None else shape(a, t[:, None])
    return p[:, None] + side[:, None] * (np.cos(a) * r[:, :1] * k)[..., None] + top[:, None] * (np.sin(a) * r[:, 1:] * k)[..., None]


def tube(pts, radius, mat, sides=20, n=40, up=(0, 0, 1), smooth=True, shape=None, caps=True, twist=0, sharp=0.9, round=0):
    if round:  # скруглённые концы: радиус сходит на нет по дуге
        p = spline(pts, 400); s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]); L = s[-1]; e = np.concatenate([round * (1 - np.cos(np.linspace(0, math.pi / 2, 9)))[:-1], np.linspace(round, L - round, n), (L - round * (1 - np.cos(np.linspace(math.pi / 2, 0, 9))))[1:]])
        r = np.asarray(radius, float); r = np.full((len(e), 2), float(r)) if r.ndim == 0 else spline(np.stack([r, r], 1) if r.ndim == 1 else r, 400)[np.clip((e / L * 399).astype(int), 0, 399)]
        q = np.minimum(1, np.minimum(e, L - e) / round); r = r * np.sqrt(np.maximum(1 - (1 - q) ** 2, 0.0004))[:, None]; pts = np.stack([np.interp(e, s, p[:, i]) for i in range(3)], 1); radius = r; smooth = False
    P = tube_points(pts, radius, sides, n, up, smooth, shape, twist); nu, nv = P.shape[:2]; v = P.reshape(-1, 3); f = [tuple(q) for q in faces(nu, nv, cv=True)]; uu = np.repeat(np.linspace(0, 1, nu), nv); vv = np.tile(np.arange(nv) / nv, nu)
    if caps: f += [tuple(range(nv))[::-1], tuple((nu - 1) * nv + i for i in range(nv))]
    return mesh(v, f, mat, sharp=sharp, attrs={'u': uu, 'v': vv})


def tubes(lines, mat, sides=5, n=8, tint=None):
    """Много тонких стеблей одной сеткой. lines: [(точки, радиусы)]; tint — случайный оттенок каждого."""
    V, F, T, U = [], [], [], []; b = 0; r = random.Random(3)
    for pts, rad in lines:
        P = tube_points(pts, rad, sides, n); V.append(P.reshape(-1, 3)); F.append(faces(n, sides, cv=True, base=b)); b += n * sides; T += [r.random()] * (n * sides); U.append(np.repeat(np.linspace(0, 1, n), sides))
    return mesh(np.concatenate(V), np.concatenate(F), mat, attrs={'tint': T, 'u': np.concatenate(U)})


def lathe(profile, mat, at=(0, 0, 0), sides=96, n=0, shape=None, sharp=0.7):
    """Тело вращения. n — сгладить профиль сплайном. shape(угол, z, r) — множитель радиуса."""
    p = spline(profile, n) if n else np.asarray(profile, float); a = np.linspace(0, tau, sides, endpoint=False)[None]; r, z = p[:, :1], p[:, 1:2]
    k = 1 if shape is None else shape(a, z, r); P = np.stack([r * np.cos(a) * k, r * np.sin(a) * k, np.broadcast_to(z, (len(p), sides))], -1)
    o = mesh(P.reshape(-1, 3), faces(len(p), sides, cv=True), mat, sharp=sharp, attrs={'u': np.repeat(np.linspace(0, 1, len(p)), sides), 'v': np.tile(np.arange(sides) / sides, len(p))}); o.location = at
    return o


def ball(mat, at=(0, 0, 0), size=1, sub=5, turn=(0, 0, 0)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=1); o = bpy.context.object; o.data.shade_smooth()
    if mat: o.data.materials.append(mat)
    o.matrix_world = place(at, turn, size); return o


def block(size, mat, at=(0, 0, 0), turn=(0, 0, 0), bevel=0.03, seg=3):
    bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object; co = get(o); put(o, co * np.array(size))
    if mat: o.data.materials.append(mat)
    if bevel: k = o.modifiers.new('b', 'BEVEL'); k.width, k.segments = bevel, seg
    o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=3.2 if bevel else 0.5)
    if bevel: w = o.modifiers.new('n', 'WEIGHTED_NORMAL'); w.keep_sharp = True
    o.matrix_world = place(at, turn); return o


def place(at=(0, 0, 0), turn=(0, 0, 0), size=1):
    s = (size,) * 3 if not hasattr(size, '__len__') else size; x, y, z = (math.radians(a) for a in turn)
    return Matrix.Translation(at) @ Matrix.Rotation(z, 4, 'Z') @ Matrix.Rotation(y, 4, 'Y') @ Matrix.Rotation(x, 4, 'X') @ Matrix.Diagonal((*s, 1))


def plate(outline, thick, mat, bevel=0.03, holes=(), smooth=0, y=0, seg=4):
    """Вырезанная пластина в плоскости XZ с круглой фаской."""
    c = bpy.data.curves.new('p', 'CURVE'); c.dimensions, c.fill_mode = '2D', 'BOTH'; c.bevel_depth, c.bevel_resolution, c.extrude, c.offset = bevel, seg, max(0, thick / 2 - bevel), -bevel
    for ring in (outline, *holes):
        p = spline(ring, smooth, True) if smooth and ring is outline else np.asarray(ring, float); s = c.splines.new('POLY'); s.points.add(len(p) - 1); s.use_cyclic_u = True
        for q, a in zip(s.points, p): q.co = (a[0], a[1], 0, 1)
    t = bpy.data.objects.new('t', c); bpy.context.collection.objects.link(t); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(t)
    o = bpy.data.objects.new('plate', me); bpy.context.collection.objects.link(o); me.transform(Matrix.Translation((0, y, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); me.materials.clear(); me.materials.append(mat); me.shade_smooth(); me.set_sharp_from_angle(angle=0.6)
    return o


def get(o): a = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('co', a); return a.reshape(-1, 3)
def put(o, a): o.data.vertices.foreach_set('co', np.asarray(a, np.float64).ravel()); o.data.update(); return o
def normals(o): a = np.empty(len(o.data.vertices) * 3); o.data.vertices.foreach_get('normal', a); return a.reshape(-1, 3)
def setattr_(o, k, a): (o.data.attributes.get(k) or o.data.attributes.new(k, 'FLOAT', 'POINT')).data.foreach_set('value', np.asarray(a, np.float32).ravel())


def fbm(p, scale=1, octaves=4, seed=0, ridge=False):
    """Шум по точкам, примерно от -1 до 1."""
    p = np.asarray(p, float) * scale + seed * 7.31; out = np.zeros(len(p))
    for k in range(octaves):
        a = np.fromiter((noise.noise(q) for q in map(tuple, p * 2 ** k)), float, len(p)); out += (1 - 2 * np.abs(a) * 1.6 if ridge else a) * 0.5 ** k
    return out


def warp(o, amp, scale=1, octaves=4, seed=0, stretch=(1, 1, 1), ridge=False):
    c = get(o); return put(o, c + normals(o) * (fbm(c * np.array(stretch), scale, octaves, seed, ridge) * amp)[:, None])


def solid(o, voxel=0.03, smooth=2):
    """Сплавить всё в одно тело и сгладить."""
    bpy.context.view_layer.objects.active = o
    k = o.modifiers.new('r', 'REMESH'); k.mode, k.voxel_size, k.use_smooth_shade = 'VOXEL', voxel, True
    if smooth: s = o.modifiers.new('s', 'SMOOTH'); s.iterations, s.factor = smooth, 0.5
    bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); mats = list(o.data.materials); o.modifiers.clear(); o.data = me; me.materials.clear()
    for m in mats: me.materials.append(m)
    me.shade_smooth(); return o


def join(*obs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]; bpy.context.view_layer.update(); bpy.ops.object.join(); return bpy.context.object


def bake(o):
    """Применить изменения формы, чтобы править точки дальше."""
    bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data = me; return o


def boulder(mat, size=(1, 1, 1), at=(0, 0, 0), planes=14, seed=0, lo=0.55, hi=0.85, rough=0.03, scale=2.2, turn=(0, 0, 0), sub=6, soft=2, more=()):
    """Колотый камень: шар, стёсанный случайными плоскостями."""
    o = ball(mat, sub=sub); c = get(o); r = random.Random(seed)
    for k in range(planes):
        n = unit(np.array([r.gauss(0, 1) for _ in range(3)])); d = r.uniform(lo, hi); h = c @ n; c -= np.maximum(h - d, 0)[:, None] * n
    for n, d in more: n = unit(np.array(n, float)); h = c @ n; c -= np.maximum(h - d, 0)[:, None] * n
    put(o, c * np.array(size)); solid(o, 0.028 * max(size), soft); warp(o, rough, scale, 5, seed); o.matrix_world = place(at, turn); return o


def group(since, m):
    """Повернуть и сдвинуть всё, что создано после отметки since."""
    bpy.context.view_layer.update()
    for o in list(bpy.context.scene.objects)[since:]: o.matrix_world = m @ o.matrix_world


def mark(): return len(bpy.context.scene.objects)


def leaf(mat, length=1, width=0.3, form=None, at=(0, 0, 0), turn=(0, 0, 0), bend=0.3, fold=0.25, teeth=0, tooth=0.1, wave=0.03, n=60, m=17, lobes=None, seed=0, size=1, path=None):
    """Лист вдоль X: form(t) — полуширина от 0 до 1, зубцы, прожилка вдоль середины."""
    t = np.linspace(0, 1, n); w = (np.sin(np.pi * t ** 0.75) ** 0.9 if form is None else form(t)) * width
    if teeth: f = (t * teeth) % 1; w = w * (1 - tooth * 1.2 + tooth * 2 * (f if not lobes else np.abs(np.sin(np.pi * teeth * t)) ** 0.7))
    s = np.linspace(-1, 1, m); T, S = np.meshgrid(t, s, indexing='ij'); W = w[:, None]
    x = T * length + (0.25 * np.abs(S) * W if teeth else 0); y = S * W; z = np.abs(S) * W * fold - bend * length * T ** 2 + bend * length * T * 0.5 + wave * np.sin(T * 17 + S * 2 + seed) * np.abs(S)
    o = sheet(np.stack([x, y, z], -1), mat, attrs={'side': S.ravel(), 'along': T.ravel()}); o.matrix_world = place(at, turn, size); return o


def leafy(dark='#2F4A1C', light='#6F8F3A', vein='#A9BC6A', veins=9, rough=0.5, sss=0.2, slant=0.55, glow=0.1):
    m = Mat('leaf'); s, t = m.math('ABSOLUTE', m.attr('side')), m.attr('along'); k = m.math('FRACT', m.mul(m.sub(t, m.mul(s, slant / max(veins, 1) * 3)), veins)); d = m.math('ABSOLUTE', m.sub(k, 0.5))
    v = m.math('MAXIMUM', m.mul(m.step(d, 0.09, 0.02), m.step(s, 1, 0.5)), m.step(s, 0.1, 0.03)); n = m.noise(3, 5)
    col = m.ramp(m.add(n, m.mul(d, 0.3)), (0.35, dark), (0.8, light)); col = m.mix(m.mul(v, 0.65), col, vein)
    return m.done(col, rough, sss=sss, sub='#90C040', bump=((m.inv(v), 0.015), (m.mul(d, 2), 0.02)), light=0, ao=0.25, shade='#3A4A2E', glow=col, glowp=glow)


def clump(make, mat, sharp=None):
    """Много мелких частей одной сеткой: make — список (вершины, грани); tint — случайный оттенок каждой."""
    V, F, T = [], [], []; b = 0; r = random.Random(11)
    for v, f in make: V.append(np.asarray(v)); F += [tuple(int(i) + b for i in q) for q in f]; b += len(v); T += [r.random()] * len(v)
    return mesh(np.concatenate(V), F, mat, attrs={'tint': T}, sharp=sharp)


def unit_ball(a=14, b=9):
    th = np.linspace(0, math.pi, b)[:, None]; ph = np.linspace(0, tau, a, endpoint=False)[None]; P = np.stack([np.sin(th) * np.cos(ph), np.sin(th) * np.sin(ph), np.broadcast_to(np.cos(th), (b, a))], -1)
    return P.reshape(-1, 3), faces(b, a, cv=True)


def letters(text, mat, size=0.2, at=(0, 0, 0), bend=0, thick=0.004, squeeze=1):
    """Надпись в плоскости XZ лицом к зрителю, bend — радиус бутылки."""
    c = bpy.data.curves.new('t', 'FONT'); c.body, c.size, c.align_x, c.align_y, c.extrude = text, size, 'CENTER', 'CENTER', thick; t = bpy.data.objects.new('t', c); bpy.context.collection.objects.link(t); bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(t.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(t); o = bpy.data.objects.new('t', me); bpy.context.collection.objects.link(o); me.materials.clear(); me.materials.append(mat)
    v = get(o); x, z, y = v[:, 0] * squeeze, v[:, 1], -v[:, 2]
    if bend: a = x / bend; x, y = np.sin(a) * (bend - y), -np.cos(a) * (bend - y)
    put(o, np.stack([x, y, z], 1)); o.location = at; return o


# ---------- съёмка ----------
def studio(px, samples):
    s = bpy.context.scene; r = s.render; r.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_adaptive_sampling = True; s.cycles.adaptive_threshold = 0.02; s.cycles.use_denoising = True; s.cycles.denoiser = 'OPENIMAGEDENOISE'; s.cycles.denoising_use_gpu = os.environ.get('GPU') == '1'; s.cycles.max_bounces = 6; s.cycles.transparent_max_bounces = 16; s.cycles.sample_clamp_indirect = 4
    if os.environ.get('GPU') == '1':
        try:
            p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'METAL'; p.get_devices()
            for d in p.devices: d.use = d.type == 'METAL'
            s.cycles.device = 'GPU'
        except Exception as e: print('CPU', e)
    r.resolution_x = r.resolution_y = px; r.film_transparent = True; r.image_settings.file_format, r.image_settings.color_mode, r.image_settings.color_depth = 'PNG', 'RGBA', '16'
    s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = 0.1
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; t = w.node_tree; g = t.nodes.new('ShaderNodeTexCoord'); x = t.nodes.new('ShaderNodeSeparateXYZ'); m = t.nodes.new('ShaderNodeMapRange'); c = t.nodes.new('ShaderNodeValToRGB')
    t.links.new(g.outputs['Generated'], x.inputs[0]); t.links.new(x.outputs[1], m.inputs[0]); m.inputs[1].default_value = -1; t.links.new(m.outputs[0], c.inputs[0]); e = c.color_ramp.elements
    for _ in range(3): e.new(0.5)
    for k, (p, q) in enumerate(((0.0, (0.05, 0.035, 0.03)), (0.42, (0.10, 0.09, 0.10)), (0.55, (0.30, 0.33, 0.42)), (0.72, (0.62, 0.66, 0.78)), (1.0, (0.35, 0.40, 0.55)))): e[k].position = p; e[k].color = (*q, 1)
    k = t.nodes.new('ShaderNodeTexNoise'); k.inputs['Scale'].default_value = 1.7; k.inputs['Detail'].default_value = 1; kr = t.nodes.new('ShaderNodeValToRGB'); kr.color_ramp.elements[0].position, kr.color_ramp.elements[1].position = 0.38, 0.62; kr.color_ramp.elements[0].color, kr.color_ramp.elements[1].color = (0.4, 0.39, 0.4, 1), (1.35, 1.3, 1.25, 1); t.links.new(g.outputs['Generated'], k.inputs['Vector']); t.links.new(k.outputs[0], kr.inputs[0]); mu = t.nodes.new('ShaderNodeMix'); mu.data_type, mu.blend_type = 'RGBA', 'MULTIPLY'; mu.inputs[0].default_value = 1; t.links.new(c.outputs[0], mu.inputs[6]); t.links.new(kr.outputs[0], mu.inputs[7])
    t.links.new(mu.outputs[2], t.nodes['Background'].inputs[0]); p = t.nodes.new('ShaderNodeLightPath'); q = t.nodes.new('ShaderNodeMapRange'); t.links.new(p.outputs['Is Glossy Ray'], q.inputs[0]); q.inputs[3].default_value, q.inputs[4].default_value = 0.75, 2.3; t.links.new(q.outputs[0], t.nodes['Background'].inputs[1])  # металлу нужно что отражать


def lamp(at, size, power, colour, shine=True):
    l = bpy.data.lights.new('l', 'AREA'); l.shape, l.size, l.energy, l.color = 'DISK', size, power, rgb(colour); o = bpy.data.objects.new('l', l); bpy.context.collection.objects.link(o); o.location = at; o.rotation_euler = Vector(at).to_track_quat('Z', 'Y').to_euler(); o.visible_glossy = shine; return o


def shoot(make, name, path, fill=0.93):
    """make строит предмет и возвращает (поворот, наклон камеры, крен, есть ли стол)."""
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    for b in (bpy.data.meshes, bpy.data.materials, bpy.data.curves, bpy.data.lights, bpy.data.cameras):
        for x in list(b): b.remove(x)
    s = bpy.context.scene; r = list(make()); turn, tilt, roll, table = r + [0, 24, 0, True][len(r):]
    look = Matrix.Rotation(math.radians(roll), 4, 'Z') @ Matrix.Rotation(math.radians(tilt - 90), 4, 'X') @ Matrix.Rotation(math.radians(turn), 4, 'Z')
    bpy.context.view_layer.update(); things = [o for o in s.objects if o.type == 'MESH']; deps = bpy.context.evaluated_depsgraph_get(); pts = []
    for o in things:
        e = o.evaluated_get(deps); me = e.to_mesh(); a = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', a); M = np.array(o.matrix_world); pts.append(a.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]); e.to_mesh_clear()
    P = np.concatenate(pts); low = P[:, 2].min(); L = np.array(look)[:3, :3]; Q = P @ L.T; mid = (Q.max(0) + Q.min(0)) / 2; half = max((Q.max(0) - Q.min(0))[:2]) / 2; D = 9.0
    for _ in range(4):  # вписать с учётом перспективы
        k = D / (D - (Q[:, 2] - mid[2]) / half); X = (Q[:, :2] - mid[:2]) / half * k[:, None]; c = (X.max(0) + X.min(0)) / 2; mid[:2] += c * half; half *= max(X.max(0) - X.min(0)) / 2
    fit = Matrix.Diagonal((1 / half,) * 3 + (1,)) @ Matrix.Translation(-Vector(mid)) @ look
    for o in things: o.matrix_world = fit @ o.matrix_world
    if table:
        bpy.ops.mesh.primitive_plane_add(size=60 * half, location=(0, 0, low - 0.004 * half)); t = bpy.context.object; t.matrix_world = fit @ t.matrix_world; t.visible_camera = False; m = bpy.data.materials.new('t'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs[0].default_value = (0.10, 0.065, 0.045, 1); m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1; t.data.materials.append(m)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam; cam.location = (0, 0, D); cam.data.angle = 2 * math.atan(1 / fill / D)
    lamp((-3.4, 4.0, 3.6), 1.7, 560, '#FFE6C4'); lamp((-4.2, 2.6, 4.4), 4.5, 130, '#FFE0B8', False); lamp((4.6, 0.6, 3.0), 4, 110, '#9FBCEB', False); lamp((2.6, 2.6, -4.2), 2.2, 420, '#FFDDB0'); lamp((-4.5, -1.0, -1.5), 2.5, 90, '#FFD2A0')
    s.render.filepath = str(path); bpy.ops.render.render(write_still=True)


def glass(tint='#DCE8E4', edge='#5E7A74', centre=0.06, rim=0.85):
    """Прозрачное стекло: сквозь середину виден фон, к краям темнеет, блики остаются."""
    m = Mat('glass'); t = m.t; f = m.facing(0.35); tr, gl, df, m1, m2 = (t.nodes.new('ShaderNode' + k) for k in ('BsdfTransparent', 'BsdfGlossy', 'BsdfDiffuse', 'MixShader', 'MixShader')); gl.inputs['Roughness'].default_value = 0.03; df.inputs[0].default_value = (*rgb(edge), 1)
    gl.inputs[0].default_value = (1, 1, 1, 1); tr.inputs[0].default_value = (1, 1, 1, 1); t.links.new(tr.outputs[0], m1.inputs[1]); t.links.new(df.outputs[0], m1.inputs[2]); t.links.new(m.step(f, 0.25, 1.0, centre, rim), m1.inputs[0]); t.links.new(m1.outputs[0], m2.inputs[1]); t.links.new(gl.outputs[0], m2.inputs[2]); t.links.new(m.step(f, 0.0, 1.0, 0.07, 0.35), m2.inputs[0]); t.links.new(m2.outputs[0], m.out.inputs[0]); return m.m


def liquid(deep, mid, glowing, power=0.35):
    m = Mat('liquid'); f = m.facing(0.4); z = m.attr('u'); n = m.noise(2, 3, dist=1); col = m.ramp(m.add(f, m.mul(n, 0.12)), (0.1, glowing), (0.45, mid), (0.95, deep)); return m.done(col, 0.22, coat=0.25, coatr=0.05, light=0, ao=0, glow=col, glowp=power)


# ---------- отделка ----------
def read(path):
    im = bpy.data.images.load(str(path)); im.colorspace_settings.name = 'Non-Color'; w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im); return a.reshape(h, w, 4)


def write(path, pic):
    im = bpy.data.images.new('x', pic.shape[1], pic.shape[0], alpha=True); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(np.clip(pic, 0, 1).astype(np.float32).ravel()); im.filepath_raw, im.file_format = str(path), 'PNG'; im.save(); bpy.data.images.remove(im)


def blur(a, r):
    k = np.exp(-np.arange(-int(3 * r) - 1, int(3 * r) + 2) ** 2 / (2 * r * r)); k /= k.sum(); h = len(k) // 2
    for ax in (0, 1): a = sum(w * np.roll(a, i - h, ax) for i, w in enumerate(k))
    return a


def brush(pic, r):
    """Мазок кистью: каждая точка берёт цвет самой ровной из восьми сторон (фильтр Кувахары)."""
    a = pic[..., 3:]; c = np.concatenate([pic[..., :3] * a, a, (pic[..., :3] ** 2).sum(-1, keepdims=True) * a], -1); best, out = np.full(a.shape[:2], 9e9), pic[..., :3].copy()
    for k in range(8):
        t = k * math.pi / 4; total = np.zeros_like(c); n = 0
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                if dx * dx + dy * dy <= r * r and dx * math.cos(t) + dy * math.sin(t) >= 0.7 * math.hypot(dx, dy) - 1e-6: total += np.roll(c, (dy, dx), (0, 1)); n += 1
        w = np.maximum(total[..., 3], 1e-6); mean = total[..., :3] / w[..., None]; spread = total[..., 4] / w - (mean ** 2).sum(-1) + (1 - total[..., 3] / n) * 0.02; ok = (spread < best) & (total[..., 3] > 0.5); best[ok] = spread[ok]; out[ok] = mean[ok]
    return out


def finish(pic, size=256, paint=0.55, sat=1.26):
    """Лёгкие мазки, резкость, сочнее цвет, тонкий тёмный край, уменьшение."""
    pic = pic.astype(np.float64); k = pic.shape[0] // size; a = pic[..., 3:]; c = pic[..., :3]
    if paint: c = c * (1 - paint) + brush(pic, k) * paint
    pre = blur(np.concatenate([c * a, a], -1), 1.1 * k); c = c + (c - pre[..., :3] / np.maximum(pre[..., 3:], 1e-3)) * 0.55  # резкость
    pre = blur(np.concatenate([np.clip(c, 0, 1) * a, a], -1), 9 * k); c = c + (c - pre[..., :3] / np.maximum(pre[..., 3:], 1e-3)) * 0.14  # объём
    g = (c * (0.3, 0.59, 0.11)).sum(-1, keepdims=True); c = g + (c - g) * sat; c = np.clip(c, 0, 1); c = c * 0.7 + 0.3 * c * c * (3 - 2 * c); c = np.clip(c * (1 + (g - 0.45) * np.array((0.08, 0.02, -0.10))), 0, 1)
    wide = np.clip(blur(a, 0.55 * k) * 2.2, 0, 1); near = blur(np.concatenate([c * a, a], -1), 1.2 * k); own = near[..., :3] / np.maximum(near[..., 3:], 1e-3) * 0.22 + np.array((0.03, 0.018, 0.012)); al = np.maximum(a, wide * 0.8)
    out = np.concatenate([c * a + own * (al - a), al], -1); out = out.reshape(size, k, size, k, 4).mean((1, 3)); al = out[..., 3:]
    bleed = blur(out, 3); col = np.where(al > 0.004, out[..., :3] / np.maximum(al, 0.004), bleed[..., :3] / np.maximum(bleed[..., 3:], 1e-4)); return np.concatenate([np.clip(col, 0, 1), np.where(al > 0.004, al, 0)], -1)


def glints(pic, n, size=0.075, apart=0.26, seed=0):
    """Искры на самых ярких местах полированного металла."""
    h, w = pic.shape[:2]; g = blur((pic[..., :3].min(-1) * pic[..., 3])[..., None], 1.5)[..., 0]; yy, xx = np.mgrid[0:h, 0:w]; out = pic.copy(); g[: h // 8] = 0
    for i in range(n):
        y, x = np.unravel_index(g.argmax(), g.shape); g[np.hypot(yy - y, xx - x) < apart * w] = 0; r = size * w * (1, 0.75, 0.6, 0.5)[min(i, 3)]; dx, dy = np.abs(xx - x) / r, np.abs(yy - y) / r
        a = np.clip(1.1 * np.exp(-dx * 3.2 - dy * 26) + 1.1 * np.exp(-dy * 3.2 - dx * 26) + 0.9 * np.exp(-np.hypot(dx, dy) ** 2 * 26) - 0.05, 0, 1)[..., None]; al = out[..., 3:]; na = a + al * (1 - a); out[..., :3] = (np.array((1, 0.98, 0.9)) * a + out[..., :3] * al * (1 - a)) / np.maximum(na, 1e-4); out[..., 3:] = na
    return out


def over(pic, a, y, x):
    h, w = a.shape[:2]; d = pic[y:y + h, x:x + w]; d[..., :3] = d[..., :3] * (1 - a[..., 3:]) + a[..., :3] * a[..., 3:]


def shrink(a, n):
    """До n точек со сглаживанием."""
    s = a.shape[0]; m = np.concatenate([a[..., :3] * a[..., 3:], a[..., 3:]], -1); e = np.linspace(0, s, n + 1)
    def ax(m):
        c = np.concatenate([np.zeros((1, *m.shape[1:])), np.cumsum(m, 0)]); i = np.minimum(e.astype(int), s - 1); f = (e - i)[:, None, None]; v = c[i] * (1 - f) + c[i + 1] * f; return np.diff(v, axis=0) * n / s
    m = ax(m); m = ax(m.transpose(1, 0, 2)).transpose(1, 0, 2); return np.concatenate([m[..., :3] / np.maximum(m[..., 3:], 1e-4), m[..., 3:]], -1)


def proof(path, pics, cols=4):
    """Лист для проверки: крупно и рядом в размер игры, на фоне интерфейса."""
    W, H = 256 + 64, 262; rows = -(-len(pics) // cols); pic = np.ones((rows * H, cols * W, 4)); pic[..., :3] = np.array((51, 35, 26)) / 255
    for i, a in enumerate(pics): y, x = (rows - 1 - i // cols) * H, i % cols * W; over(pic, a, y + 3, x); over(pic, shrink(a, 56), y + 30, x + 256); over(pic, shrink(a, 44), y + 110, x + 260)
    write(path, pic)
