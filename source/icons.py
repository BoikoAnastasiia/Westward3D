"""Значки предметов: объёмные модели, снятые одним светом и с одного ракурса, с тёмной обводкой.

Запуск: /Applications/Blender.app/Contents/MacOS/Blender -b --python-exit-code 1 --python source/icons.py
Кладёт в unity/Assets/Resources/Icons по картинке 128 на предмет. Новый предмет — новая функция с его именем в списке ALL.
Травы берутся с листа Sprigs, его рисует source/plants_atlas.py.
"""
import bpy, math, random, sys, tempfile, os
import numpy as np
from mathutils import Matrix, Vector
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'unity/Assets/Resources/Icons'
BIG, SIZE, LINE = 512, 128, 9
OUTLINE = (0.03, 0.014, 0.007)
rnd = random.Random(7)


def rgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [((x + 0.055) / 1.055) ** 2.4 if x > 0.04045 else x / 12.92 for x in c]


def paint(dark, light, rough=0.6, scale=4, stretch=(1, 1, 1), metal=0, bump=0.25, glass=0):
    """Два близких цвета пятнами или волокнами, небольшая неровность."""
    m = bpy.data.materials.new('m'); m.use_nodes = True
    t = m.node_tree; b = t.nodes['Principled BSDF']
    at, mp, no, ra, bu = (t.nodes.new(k) for k in ('ShaderNodeTexCoord', 'ShaderNodeMapping', 'ShaderNodeTexNoise', 'ShaderNodeValToRGB', 'ShaderNodeBump'))
    mp.inputs['Scale'].default_value = stretch; no.inputs['Scale'].default_value = scale; no.inputs['Detail'].default_value = 5
    ra.color_ramp.elements[0].position, ra.color_ramp.elements[1].position = 0.28, 0.72
    ra.color_ramp.elements[0].color, ra.color_ramp.elements[1].color = (*rgb(dark), 1), (*rgb(light), 1)
    bu.inputs['Strength'].default_value = bump
    t.links.new(at.outputs['Object'], mp.inputs[0]); t.links.new(mp.outputs[0], no.inputs['Vector'])
    t.links.new(no.outputs[0], ra.inputs[0]); t.links.new(ra.outputs[0], b.inputs['Base Color'])
    t.links.new(no.outputs[0], bu.inputs['Height']); t.links.new(bu.outputs[0], b.inputs['Normal'])
    b.inputs['Roughness'].default_value, b.inputs['Metallic'].default_value = rough, metal
    if not glass:  # как рисует художник: впадины темнее и холоднее, рёбра светлее и теплее
        ao, ed, sub, mul, hi = (t.nodes.new(k) for k in ('ShaderNodeAmbientOcclusion', 'ShaderNodeBevel', 'ShaderNodeVectorMath', 'ShaderNodeMix', 'ShaderNodeMix'))
        ao.inputs['Distance'].default_value = 0.55; ao.samples = 4; ed.inputs['Radius'].default_value = 0.055; ed.samples = 4
        ge, sm, ra2 = t.nodes.new('ShaderNodeNewGeometry'), t.nodes.new('ShaderNodeMath'), t.nodes.new('ShaderNodeValToRGB')
        sub.operation = 'DOT_PRODUCT'; t.links.new(ed.outputs[0], sub.inputs[0]); t.links.new(ge.outputs['Normal'], sub.inputs[1])
        sm.operation = 'SUBTRACT'; sm.inputs[0].default_value = 1; t.links.new(sub.outputs['Value'], sm.inputs[1]); t.links.new(sm.outputs[0], ra2.inputs[0])
        ra2.color_ramp.elements[0].position, ra2.color_ramp.elements[1].position = 0.01, 0.12
        mul.data_type = hi.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1
        sh = t.nodes.new('ShaderNodeValToRGB'); sh.color_ramp.elements[0].color, sh.color_ramp.elements[1].color = (0.3, 0.25, 0.36, 1), (1, 1, 1, 1); sh.color_ramp.elements[1].position = 0.75
        t.links.new(ao.outputs['AO'], sh.inputs[0]); t.links.new(ra.outputs[0], mul.inputs[6]); t.links.new(sh.outputs[0], mul.inputs[7])
        hi.blend_type = 'SCREEN'; hi.inputs[7].default_value = (0.42, 0.33, 0.2, 1); t.links.new(mul.outputs[2], hi.inputs[6]); t.links.new(ra2.outputs[0], hi.inputs[0])
        t.links.new(hi.outputs[2], b.inputs['Base Color'])
    if glass:
        b.inputs['Alpha'].default_value = glass
    return m


def done(o, mat, bevel=0.03, smooth=True):
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    o.data.materials.append(mat)
    if bevel:
        k = o.modifiers.new('b', 'BEVEL'); k.width, k.segments, k.limit_method = bevel, 3, 'ANGLE'
    if smooth:
        bpy.ops.object.shade_smooth_by_angle(angle=0.7)
    return o


def box(at, size, mat, turn=(0, 0, 0), bevel=0.03):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at, rotation=[math.radians(a) for a in turn])
    bpy.context.object.scale = size
    return done(bpy.context.object, mat, bevel)


def rod(a, b, r0, mat, r1=None, bevel=0.02, sides=28):
    a, b = Vector(a), Vector(b)
    bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=r0, radius2=r0 if r1 is None else r1, depth=(b - a).length, location=(a + b) / 2, rotation=(b - a).to_track_quat('Z', 'Y').to_euler())
    return done(bpy.context.object, mat, bevel)


def ball(at, size, mat, rough=0, cut=False, seed=0):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2 if cut else 5, radius=1, location=at)
    o = bpy.context.object; r = random.Random(seed)
    if rough:
        for v in o.data.vertices:
            v.co *= 1 + r.uniform(-rough, rough)
    o.scale = size
    return done(o, mat, 0.03 if cut else 0, not cut)


def turned(profile, mat, at=(0, 0, 0), sides=48):
    """Тело вращения по точкам (радиус, высота)."""
    v, f = [], []
    for r, z in profile:
        v += [(r * math.cos(i * 2 * math.pi / sides), r * math.sin(i * 2 * math.pi / sides), z) for i in range(sides)]
    for k in range(len(profile) - 1):
        f += [(k * sides + i, k * sides + (i + 1) % sides, (k + 1) * sides + (i + 1) % sides, (k + 1) * sides + i) for i in range(sides)]
    me = bpy.data.meshes.new('t'); me.from_pydata(v, [], f); me.update()
    o = bpy.data.objects.new('t', me); bpy.context.collection.objects.link(o); o.location = at
    bpy.context.view_layer.objects.active = o
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True)
    return done(o, mat, 0)


def food():
    meat = paint('#7A3018', '#B5602C', 0.32, 3, bump=0.15); bone = paint('#D9C7A0', '#F6EBD2', 0.5)
    o = ball((0.25, 0, 0.35), (0.95, 0.72, 0.74), meat)
    for v in o.data.vertices:  # к кости окорок сужается
        k = max(0, -v.co.x); v.co.y *= 1 - k * 0.55; v.co.z = v.co.z * (1 - k * 0.5) - k * 0.22; v.co.x *= 1 + k * 0.25
    rod((-0.7, 0, 0.1), (-1.45, 0, -0.16), 0.13, bone); ball((-1.5, -0.12, -0.05), (0.2, 0.2, 0.2), bone); ball((-1.52, 0.08, -0.3), (0.2, 0.2, 0.2), bone)
    return 24, 24


def water():
    p = [(0.0, 1.5)] + [(0.78 * math.sin(a) * (1 - math.cos(a) * 0.0) * (0.5 - 0.5 * math.cos(a)) ** 0.5 * 1.12, 0.1 + 1.35 * math.cos(a) ** 1 if math.cos(a) > 0 else 0.1 + 0.85 * math.cos(a)) for a in [i * math.pi / 30 for i in range(1, 30)]] + [(0.0, -0.75)]
    turned(p, paint('#1E6E94', '#3FA3C4', 0.08, 1.2, bump=0))
    return 0, 8


def wood():
    bark = paint('#4A2F1D', '#8A6040', 0.9, 5, (1, 1, 6), bump=0.9); cut = paint('#C08A4E', '#E6BE82', 0.7, 6); ring = paint('#9A6534', '#A87240', 0.8)
    for x, z in ((-0.43, 0), (0.43, 0), (0, 0.74)):
        rod((x, -0.95, z), (x, 0.95, z), 0.42, bark); rod((x, -0.97, z), (x, -0.9, z), 0.355, cut, bevel=0)
        for r in (0.25, 0.12):
            bpy.ops.mesh.primitive_torus_add(location=(x, -0.97, z), rotation=(math.pi / 2, 0, 0), major_radius=r, minor_radius=0.02); done(bpy.context.object, ring, 0)
    return 32, 24


def board():
    for i, (x, z, a) in enumerate(((-0.1, 0, 4), (0.1, 0.24, -7), (-0.05, 0.48, 9))):
        box((x, 0, z), (2.3, 0.75, 0.19), paint('#A8713A', '#DDAE6C', 0.7, 2.4, (1, 9, 4), bump=0.35), (0, 0, a), 0.025)
        for s in (-1, 1):
            e = Matrix.Rotation(math.radians(a), 4, 'Z') @ Vector((s * 1.0, -0.2, 0)); rod((x + e.x, e.y, z + 0.08), (x + e.x, e.y, z + 0.115), 0.05, paint('#3A3532', '#4E4844', 0.5, metal=0.6), bevel=0)
    return 38, 30


def nails():
    iron = paint('#6E747A', '#B4BBC0', 0.32, 3, metal=0.85, bump=0.1)
    for x, a, y in ((-0.62, -14, 0), (0, 4, -0.15), (0.64, 16, 0)):
        d = Vector((math.sin(math.radians(a)), 0, math.cos(math.radians(a)))); o = Vector((x, y, 0.75))
        rod(o - d * 1.15, o, 0.125, iron, sides=8); rod(o - d * 1.5, o - d * 1.15, 0.005, iron, 0.125, 0, 8); rod(o, o + d * 0.13, 0.3, iron, 0.24)
    return 0, 14


def clay():
    wet = paint('#8A4028', '#C0714C', 0.42, 2.2, bump=0.3)
    for at, s, k in (((-0.05, 0.1, 0.1), (0.95, 0.75, 0.62), 1), ((0.68, -0.35, -0.12), (0.48, 0.44, 0.38), 2), ((-0.78, -0.3, -0.18), (0.36, 0.34, 0.3), 3)):
        o = ball(at, s, wet, 0, seed=k); d = o.modifiers.new('d', 'DISPLACE'); t = bpy.data.textures.new('c', 'CLOUDS'); t.noise_scale = 0.75; d.texture, d.strength = t, 0.42
    return 20, 26


def stone():
    grey = paint('#77706A', '#B4ABA0', 0.85, 2.5, bump=0.5)
    for at, s, k in (((-0.15, 0.15, 0.15), (0.85, 0.7, 0.72), 4), ((0.68, -0.3, -0.16), (0.52, 0.46, 0.42), 9), ((-0.72, -0.42, -0.25), (0.4, 0.36, 0.3), 6)):
        ball(at, s, grey, 0.13, True, k)
    return 15, 24


def strewn(points, make):
    """Много мелких частей одной сеткой: make возвращает вершины и грани."""
    v, f = [], []
    for q in points:
        vs, fs = make(q); n = len(v); v += vs; f += [tuple(n + i for i in g) for g in fs]
    me = bpy.data.meshes.new('s'); me.from_pydata(v, [], f); me.update()
    o = bpy.data.objects.new('s', me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True)
    return o


def hide():
    """Оленья шкура мехом вверх: тёмная спина, рыжие бока, светлый край и белые пятна. Каждая шерстинка — отдельная."""
    half = [(0, 1.5), (0.2, 1.46), (0.27, 1.16), (0.52, 0.98), (1.0, 1.24), (1.22, 1.06), (0.98, 0.62), (0.84, 0.25), (0.84, -0.2), (0.98, -0.52), (1.32, -0.98), (1.1, -1.2), (0.6, -0.98), (0.24, -1.05), (0.13, -1.5), (0, -1.6)]
    ring = [Vector(p) for p in half + [(-x * 0.97, y + 0.02) for x, y in reversed(half[1:-1])]]
    for _ in range(3):  # скруглить углы
        ring = [q for a, b in zip(ring, ring[1:] + ring[:1]) for q in (a * 0.75 + b * 0.25, a * 0.25 + b * 0.75)]
    n, steps = len(ring), 10
    def lift(x, z, t): return -0.13 * (1 - t * t) - 0.06 * math.sin(x * 5 + z * 3) * t + 0.16 * max(0, t - 0.75) * 4 * (0.5 + 0.5 * math.sin(z * 4 + x * 2))
    v = [(p.x * s / steps, lift(p.x * s / steps, p.y * s / steps, s / steps), p.y * s / steps) for s in range(steps + 1) for p in ring]
    o = strewn([0], lambda _: (v, [(s * n + i, s * n + (i + 1) % n, (s + 1) * n + (i + 1) % n, (s + 1) * n + i) for s in range(steps) for i in range(n)]))
    o.modifiers.new('s', 'SOLIDIFY').thickness = 0.09; done(o, paint('#A0683A', '#C48A54', 0.8, 2, bump=0.1), 0)
    spots = [(s * x, z, q) for s in (-1, 1) for x, z, q in ((0.3, 0.72, 0.075), (0.44, 0.44, 0.085), (0.28, 0.2, 0.07), (0.52, 0.08, 0.08), (0.33, -0.16, 0.085), (0.56, -0.32, 0.075), (0.32, -0.52, 0.08), (0.5, -0.72, 0.065))]
    r = random.Random(5); tones = {'spine': ('#6A3A1E', '#85502A'), 'back': ('#A8642F', '#C27C40'), 'side': ('#C4864A', '#DFA566'), 'edge': ('#E8C894', '#FBE8C6'), 'spot': ('#F2E4C8', '#FFF8E8')}; fur = {k: [] for k in tones}
    for i in range(15000):
        k = r.randrange(n); t = math.sqrt(r.random()) if i > 3200 else r.uniform(0.95, 1.02); e = ring[k].lerp(ring[(k + 1) % n], r.random()); p = e * t; across = abs(p.x) + r.uniform(-0.05, 0.05)
        name = 'spot' if any(math.hypot(p.x - x, p.y - z) < q * 1.35 for x, z, q in spots) else 'edge' if t > 0.88 + r.uniform(-0.05, 0.03) else 'spine' if across < 0.1 and abs(p.y) < 1.45 else 'back' if across < 0.34 else 'side'
        d = (Vector((p.x * 0.9, -0.55)) + Vector((r.uniform(-0.25, 0.25), r.uniform(-0.25, 0.25)))).normalized()
        if t > 0.94: d = (d + e.normalized() * 1.2).normalized()
        d *= r.uniform(0.09, 0.16) * (0.75 if name == 'spot' else 1); s1 = Vector((-d.y, d.x)).normalized() * 0.022; y = lift(p.x, p.y, t) - 0.05
        fur[name].append([(p.x - s1.x, y, p.y - s1.y), (p.x + s1.x, y, p.y + s1.y), (p.x + d.x, y - r.uniform(0.03, 0.08), p.y + d.y)])
    for name, c in tones.items(): strewn(fur[name], lambda q: (q, [(0, 1, 2)])).data.materials.append(paint(*c, 0.85, 7, bump=0))
    return -12, 12


def meat():
    """Окорок со срезом: красное мясо, белый жир, круглая кость. Рядом отрезанный ломоть."""
    red = paint('#8E1A18', '#DE4C3C', 0.28, 2, (1, 2.5, 1), bump=0.15); fat = paint('#F0CFA4', '#FFF2DA', 0.4, 2, bump=0.12); bone = paint('#D8BE90', '#FFF4D8', 0.5, 3); core = paint('#A23A2C', '#C85C48', 0.6)
    def cut(at, size, back, turn):
        n = len(bpy.context.scene.objects); o = turned([(0, 0), (0.98, 0), (1.06, 0.07)] + back, fat); turned([(0, -0.03), (0.84, -0.03), (0.87, 0.02)], red)
        turned([(0.17, -0.05), (0.27, -0.05), (0.28, 0)], bone, (-0.3, 0.16, 0)); turned([(0, -0.045), (0.18, -0.045)], core, (-0.3, 0.16, 0))
        for x, y, a, k in ((0.3, 0.36, 24, 0.42), (0.38, -0.02, -12, 0.5), (0.1, -0.44, -34, 0.46)): box((x, y, -0.035), (k, 0.055, 0.04), fat, (0, 0, a), 0.02)
        for q in list(bpy.context.scene.objects)[n:]: q.matrix_world = Matrix.Translation(at) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix.Rotation(math.radians(-90), 4, 'X') @ Matrix.Diagonal((size, size * 0.86, size, 1)) @ q.matrix_world
    cut((0.25, 0, 0.2), 1, [(1.1, 0.5), (0.98, 1.1), (0.6, 1.7), (0.26, 2.0), (0, 2.02)], 0); cut((-0.72, -0.6, -0.18), 0.74, [(1.06, 0.26), (0.98, 0.33), (0, 0.33)], -14)
    rod((0.25, 1.9, 0.2), (0.25, 2.7, 0.24), 0.16, bone, bevel=0.03); ball((0.13, 2.75, 0.3), (0.2, 0.2, 0.2), bone); ball((0.4, 2.75, 0.2), (0.2, 0.2, 0.2), bone)
    return 38, 20


def find():
    """Керосиновый фонарь: вещь, которая украсит дом."""
    brass = paint('#B07A26', '#F0BE56', 0.3, metal=0.55, bump=0.05); glass = paint('#F6C04A', '#FFE9A6', 0.12, 2, bump=0); iron = paint('#3A2F2A', '#5C4B40', 0.5)
    turned([(0, -1.05), (0.72, -1.05), (0.78, -0.95), (0.78, -0.62), (0.62, -0.5), (0.34, -0.42), (0.34, -0.3), (0, -0.3)], brass); turned([(0.34, -0.3), (0.52, -0.05), (0.54, 0.2), (0.38, 0.5), (0.28, 0.6), (0, 0.6)], glass)
    turned([(0.3, 0.55), (0.46, 0.62), (0.46, 0.72), (0.24, 0.86), (0.24, 1.0), (0.34, 1.05), (0, 1.14)], brass)
    for s in (-1, 1):
        pts = [(s * 0.74, -0.75), (s * 0.84, -0.2), (s * 0.8, 0.5), (s * 0.42, 0.82)]
        for a, b in zip(pts, pts[1:]): rod((a[0], 0, a[1]), (b[0], 0, b[1]), 0.055, iron, bevel=0)
    bpy.ops.mesh.primitive_torus_add(location=(0, 0, 0.95), rotation=(math.pi / 2, 0, 0), major_radius=0.5, minor_radius=0.045); done(bpy.context.object, iron, 0)
    return 0, 12


def leaves(at, n, size, dark='#2F6A2C', light='#6FA843', lift=0.5):
    m = paint(dark, light, 0.6, 3)
    for i in range(n):
        a = i * 2 * math.pi / n + 0.3; x, y = math.cos(a), math.sin(a); px, py = -y * 0.22 * size, x * 0.22 * size
        o = strewn([0], lambda _: ([(at[0], at[1], at[2]), (at[0] + x * size * 0.5 + px, at[1] + y * size * 0.5 + py, at[2] + lift * size * 0.6), (at[0] + x * size, at[1] + y * size, at[2] + lift * size * 0.5), (at[0] + x * size * 0.5 - px, at[1] + y * size * 0.5 - py, at[2] + lift * size * 0.6)], [(0, 1, 2, 3)]))
        o.modifiers.new('s', 'SOLIDIFY').thickness = 0.05; done(o, m, 0)


def corn():
    grain = paint('#E09A1E', '#FFD65A', 0.35, 4, bump=0); husk = paint('#4F7A2A', '#9CBF57', 0.7, 3, (1, 1, 0.3))
    def q(i): r, k = i // 16, i % 16; z = -0.9 + r * 0.155; w = 0.46 * max(0.12, 1 - max(0, (r - 7) / 7) ** 2.2); a = (k + (r % 2) * 0.5) * math.pi / 8; return w, a, z
    for i in range(14 * 16):
        w, a, z = q(i); ball((w * math.cos(a), w * math.sin(a), z), (0.1, 0.1, 0.085), grain)
    turned([(0.4, -0.95), (0.42, 0), (0.2, 1.1), (0, 1.25)], grain)
    for a in (-35, 200, 80):
        x, y = math.cos(math.radians(a)), math.sin(math.radians(a)); v = [(x * r - y * w, y * r + x * w, z) for r, z, ww in ((0.1, -1.25, 0.12), (0.56, -0.7, 0.4), (0.72, -0.1, 0.34), (1.0, 0.45, 0.03)) for w in (-ww, ww)]
        o = strewn([0], lambda _: (v, [(k, k + 1, k + 3, k + 2) for k in (0, 2, 4)])); o.modifiers.new('s', 'SOLIDIFY').thickness = 0.05; done(o, husk, 0)
    for o in bpy.context.scene.objects: o.matrix_world = Matrix.Rotation(math.radians(28), 4, 'Y') @ o.matrix_world
    return 0, 8


def beans():
    pod = paint('#4E8A32', '#93C254', 0.5, 2); bean = [paint('#7A2C22', '#B04A36', 0.25, 2, bump=0), paint('#E8D6B4', '#FFF4DC', 0.3, 2, bump=0)]
    for i in range(13): a = i * 2.4; r = 0.24 * math.sqrt(i); ball((r * math.cos(a), r * math.sin(a) * 0.8, 0.16 + 0.3 * (1 - r)), (0.27, 0.17, 0.16), bean[i % 3 == 0]).rotation_euler.z = a * 1.7
    for s in (-1, 1):
        for k in range(7): ball((-0.9 + k * 0.3, s * 0.55 - 0.3, 0.72 + math.sin(k / 6 * math.pi) * 0.2 + s * 0.1), (0.24, 0.15, 0.17), pod)
    return 10, 35


def potato():
    skin = paint('#A8743A', '#DDB070', 0.8, 6, bump=0.35); eye = paint('#6E4722', '#8A5C30', 0.9)
    for at, size, seed in (((-0.45, 0.2, 0), (0.78, 0.6, 0.56), 1), ((0.6, 0.25, -0.05), (0.62, 0.55, 0.5), 2), ((0.12, -0.5, -0.06), (0.72, 0.52, 0.48), 3)):
        ball(at, size, skin); r = random.Random(seed)
        for i in range(5): a, b = r.uniform(-2.6, -0.6), r.uniform(0, 1); ball((at[0] + size[0] * math.cos(a) * math.cos(b), at[1] + size[1] * math.sin(a) * math.cos(b), at[2] + size[2] * math.sin(b)), (0.06, 0.05, 0.04), eye)
    return 0, 28


def tomato():
    red = paint('#B8201A', '#F0503A', 0.15, 1.5, bump=0)
    o = ball((0, 0, 0), (1, 1, 0.8), red)
    for v in o.data.vertices: a = math.atan2(v.co.y, v.co.x); k = math.hypot(v.co.x, v.co.y); v.co.x *= 1 + 0.045 * math.cos(6 * a); v.co.y *= 1 + 0.045 * math.cos(6 * a); v.co.z -= max(0, v.co.z) * 0.4 * max(0, 1 - k * 1.8)
    leaves((0, 0, 0.58), 6, 0.62, lift=0.3); rod((0, 0, 0.55), (0.06, 0, 0.95), 0.07, paint('#3E6E2A', '#5E8E3A'))
    return 0, 30


def carrot():
    orange = paint('#D65A14', '#FF9A3C', 0.5, 3, (1, 1, 6), bump=0.3)
    for x, t in ((-0.42, 8), (0.42, -10)):
        n = len(bpy.context.scene.objects); turned([(0, -1.3), (0.09, -1.15), (0.24, -0.4), (0.35, 0.25), (0.34, 0.45), (0.15, 0.56), (0, 0.55)], orange); leaves((0, 0, 0.5), 7, 0.5, lift=2.4)
        for o in list(bpy.context.scene.objects)[n:]: o.matrix_world = Matrix.Translation((x, 0, 0)) @ Matrix.Rotation(math.radians(t), 4, 'Y') @ o.matrix_world
    return 0, 10


def pumpkin():
    skin = paint('#CF6414', '#FFA23E', 0.45, 2, (1, 1, 0.4), bump=0.1)
    for i in range(10): a = i * math.pi / 5; ball((0.5 * math.cos(a), 0.5 * math.sin(a), 0), (0.5, 0.5, 0.74), skin)
    rod((0, 0, 0.55), (0.14, 0, 1.08), 0.16, paint('#5E6E2C', '#8E9A48', 0.8, 4, (4, 4, 1)), 0.1)
    return 10, 24


def berries():
    for at, c in (((-0.5, -0.1, 0), 0), ((0.5, -0.1, -0.05), 0), ((0, -0.35, 0.1), 1), ((0.02, 0.35, 0.3), 0)):
        m = paint('#4A1230', '#8E2A52', 0.15, 2, bump=0) if c == 0 else paint('#8E1634', '#D63A54', 0.15, 2, bump=0)
        for i in range(40):
            z = 1 - 2 * (i + 0.5) / 40; r = math.sqrt(1 - z * z); a = i * 2.39996; ball((at[0] + 0.4 * r * math.cos(a), at[1] + 0.4 * r * math.sin(a), at[2] + 0.48 * z), (0.125, 0.125, 0.125), m)
    leaves((0, 0.1, 0.62), 4, 0.8, lift=0.5)
    return 0, 24


def mushrooms():
    cap = paint('#7A4320', '#BC7A3E', 0.5, 3, bump=0.15); leg = paint('#DCC9A4', '#F8ECD2', 0.8, 5, (4, 4, 1)); gill = paint('#C8AE7E', '#E6D2A8', 0.9)
    for x, y, k in ((-0.35, 0, 1), (0.62, -0.25, 0.62)):
        turned([(0, -0.9), (0.3, -0.88), (0.33, -0.6), (0.24, 0), (0.24, 0.25)], leg, (x, y, (k - 1) * 0.9)).scale = (k, k, k); turned([(0.2, 0.12), (0.8, 0.1), (0.86, 0.2)], gill, (x, y, (k - 1) * 0.9)).scale = (k, k, k); turned([(0.84, 0.12), (0.88, 0.25), (0.72, 0.6), (0.4, 0.83), (0, 0.9)], cap, (x, y, (k - 1) * 0.9)).scale = (k, k, k)
    return 0, 10


def eggs():
    straw = paint('#B98A3A', '#EBCB78', 0.9, 5); shells = [paint('#D9A47A', '#F2CDA8', 0.5, 2, bump=0.03), paint('#EFE4D2', '#FFFBF2', 0.5, 2, bump=0.03)]
    for i, (x, y) in enumerate(((-0.42, 0.1), (0.42, 0.14), (0, -0.28))):
        o = turned([(0, -0.5)] + [(0.4 * math.sin(a) * (1 - 0.16 * -math.cos(a)), -0.5 * math.cos(a) * (1.25 if a > math.pi / 2 else 1)) for a in [k * math.pi / 20 for k in range(1, 20)]] + [(0, 0.625)], shells[i % 2], (x, y, 0.28)); o.rotation_euler = (0.25, (x * 0.7), 0)
    r = random.Random(3)
    for i in range(130):
        a = r.uniform(0, 6.28); R = r.uniform(0.75, 1.08); t = a + 1.57 + r.uniform(-0.45, 0.45); z = r.uniform(-0.25, 0.12); n = r.uniform(0.3, 0.5); rod((R * math.cos(a) - n * math.cos(t), (R * math.sin(a) - n * math.sin(t)) * 0.9, z), (R * math.cos(a) + n * math.cos(t), (R * math.sin(a) + n * math.sin(t)) * 0.9, z + r.uniform(-0.1, 0.1)), 0.03, straw, bevel=0, sides=5)
    return 0, 30


def metal():
    """Железные балки: три двутавра друг на друге, со срезанными торцами и ржавчиной в углах."""
    iron = paint('#4A545E', '#93A3AE', 0.38, 2.2, metal=0.35, bump=0.15); end = paint('#8FA0AB', '#D5E0E4', 0.3, 3, metal=0.35, bump=0.05); rust = paint('#7A3E1E', '#B8683A', 0.9, 6)
    for x, z in ((-0.5, 0), (0.5, 0), (0, 0.84)):
        for dz in (-0.33, 0.33): box((x, 0, z + dz), (0.86, 2.7, 0.15), iron, bevel=0.03); box((x, -1.36, z + dz), (0.8, 0.05, 0.115), end, bevel=0.01)
        box((x, 0, z), (0.17, 2.66, 0.56), iron, bevel=0.02); box((x, -1.35, z), (0.13, 0.05, 0.54), end, bevel=0.01)
        for y in (-0.9, 0.1, 1.0):
            for s in (-1, 1): rod((x + s * 0.28, y, z + 0.4), (x + s * 0.28, y, z + 0.47), 0.075, rust if y == 0.1 else end, bevel=0.02, sides=12)
    return 34, 24


def brick():
    clay = paint('#8E3B26', '#C4633F', 0.9, 7, bump=0.5)
    box((-0.1, 0, 0), (1.9, 0.92, 0.55), clay, bevel=0.05); box((0.1, 0.05, 0.58), (1.9, 0.92, 0.55), clay, (0, 0, 22), 0.05)
    return 28, 26


STEEL, GRIP = ('#667078', '#A8B2B8'), ('#6A3A1C', '#A8683A')
RUSTY = ('#6E4630', '#98A0A4')


def plate(points, thick, mat, bevel=0.05, y=0):
    """Плоская фигура по точкам сбоку, с толщиной и скруглённым краем: приклад, рама, курок."""
    o = strewn([0], lambda _: ([(x, y, z) for x, z in points], [tuple(range(len(points)))])); k = o.modifiers.new('s', 'SOLIDIFY'); k.thickness, k.offset = thick, 0
    return done(o, mat, bevel)


def curve(points, steps=8):
    """Плавная линия через точки."""
    p = [Vector(q) for q in points]; p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]; out = []
    for a, b, c, d in zip(p, p[1:], p[2:], p[3:]):
        for i in range(steps): t = i / steps; out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [p[-2]]


def swept(line, size, mat, sides=14, y=0):
    """Гнутая палка вдоль линии в плоскости картинки: size(k) даёт толщину вдоль и поперёк."""
    v, f, n = [], [], len(line)
    for i, p in enumerate(line):
        d = (line[min(i + 1, n - 1)] - line[max(i - 1, 0)]).normalized(); w, h = size(i / (n - 1))
        v += [(p.x - d.y * w * math.cos(a), y + h * math.sin(a), p.y + d.x * w * math.cos(a)) for a in (k * 2 * math.pi / sides for k in range(sides))]
    f = [(i * sides + k, i * sides + (k + 1) % sides, (i + 1) * sides + (k + 1) % sides, (i + 1) * sides + k) for i in range(n - 1) for k in range(sides)] + [tuple(range(sides)), tuple(range((n - 1) * sides, n * sides))]
    return done(strewn([0], lambda _: (v, f)), mat, 0)


def turn_all(degrees, move=(0, 0, 0)):
    for o in bpy.context.scene.objects: o.matrix_world = Matrix.Rotation(math.radians(degrees), 4, 'Y') @ Matrix.Translation(move) @ o.matrix_world


def revolver():
    """Большой барабан с канавками, гранёный ствол, латунная скоба и гнутая рукоять."""
    steel = paint(*RUSTY, 0.45, 2.6, metal=0.3, bump=0.25); bright = paint('#7C868C', '#C2CACE', 0.3, 3, metal=0.4, bump=0.05); grip = paint(*GRIP, 0.4, 3, (1, 1, 4)); brass = paint('#A87828', '#EBBB52', 0.32, 3, metal=0.5, bump=0.1); dark = paint('#15110F', '#241C18', 0.9)
    rod((0.35, 0, 0.5), (1.95, 0, 0.5), 0.17, steel, 0.15, sides=8); rod((1.95, 0, 0.5), (1.965, 0, 0.5), 0.085, dark, bevel=0); rod((0.4, 0, 0.24), (1.45, 0, 0.24), 0.085, steel); plate([(1.72, 0.64), (1.86, 0.64), (1.84, 0.8), (1.79, 0.8)], 0.06, bright, 0.01)
    rod((-0.42, 0, 0.36), (0.36, 0, 0.36), 0.42, bright, bevel=0.06)
    for i in range(6):
        a = math.radians(i * 60 + 30); y, z = 0.43 * math.cos(a), 0.36 + 0.43 * math.sin(a); ball((0.08, y, z), (0.34, 0.085, 0.085), dark)
    plate([(-0.75, 0.9), (0.42, 0.9), (0.42, 0.78), (-0.42, 0.78), (-0.44, -0.12), (0.42, -0.12), (0.42, -0.24), (-0.5, -0.24), (-0.98, -0.12), (-0.95, 0.5)], 0.26, steel, 0.04)
    plate([(-0.86, 0.72), (-0.72, 0.9), (-0.86, 1.06), (-1.12, 1.14), (-1.16, 1.06), (-0.98, 0.94), (-0.98, 0.72)], 0.13, bright, 0.03)
    plate([tuple(p) for p in curve([(-0.52, -0.16), (-0.66, -0.5), (-0.98, -1.05), (-1.1, -1.3)], 5)] + [tuple(p) for p in curve([(-1.55, -1.16), (-1.44, -0.8), (-1.16, -0.35), (-0.98, 0.0)], 5)], 0.34, grip, 0.11)
    plate([(-1.08, -1.24), (-1.56, -1.1), (-1.6, -1.2), (-1.12, -1.36)], 0.35, brass, 0.04); rod((-1.08, -0.2, -0.56), (-1.08, -0.14, -0.56), 0.08, brass)
    swept(curve([(0.1, -0.2), (0.12, -0.5), (-0.12, -0.72), (-0.42, -0.66), (-0.62, -0.4)]), lambda k: (0.045, 0.08), brass); swept(curve([(-0.2, -0.2), (-0.16, -0.4), (-0.26, -0.56)]), lambda k: (0.045, 0.05), bright)
    turn_all(-22); return 12, 10


def rifle():
    """Длинное однозарядное ружьё: тонкий ствол, ложа почти до конца, латунные кольца и один курок."""
    steel = paint(*RUSTY, 0.45, 2.6, metal=0.3, bump=0.25); bright = paint('#7C868C', '#C2CACE', 0.3, 3, metal=0.4, bump=0.05); oak = paint('#7A431D', '#BE7A3E', 0.42, 3, (1, 5, 5), bump=0.15); brass = paint('#A87828', '#EBBB52', 0.32, 3, metal=0.5, bump=0.1)
    rod((-0.5, 0, 0.2), (3.1, 0, 0.2), 0.095, steel, 0.075, sides=8); plate([(2.9, 0.26), (3.0, 0.26), (2.98, 0.4), (2.94, 0.4)], 0.04, bright, 0.005); rod((0.5, 0, 0.0), (2.85, 0, 0.03), 0.032, bright)
    plate([(-0.55, 0.16), (2.4, 0.17), (2.42, 0.07), (0.7, -0.05), (-0.1, -0.13), (-0.6, -0.14)], 0.24, oak, 0.05)
    plate([tuple(p) for p in curve([(-0.5, 0.2), (-0.85, 0.16), (-1.2, 0.02), (-1.9, -0.02), (-2.3, -0.06)], 5)] + [tuple(p) for p in curve([(-2.36, -0.64), (-1.7, -0.46), (-1.2, -0.26), (-0.85, -0.18), (-0.5, -0.14)], 5)], 0.27, oak, 0.09)
    plate([(-2.28, -0.04), (-2.38, -0.05), (-2.45, -0.64), (-2.34, -0.66)], 0.28, brass, 0.03)
    for x in (0.75, 1.5, 2.3): rod((x, 0, 0.11), (x + 0.1, 0, 0.11), 0.165, brass, bevel=0.02)
    plate([(-0.66, 0.16), (0.0, 0.16), (-0.02, -0.06), (-0.56, -0.08)], 0.3, bright, 0.04); plate([(-0.4, 0.06), (-0.26, 0.08), (-0.28, 0.34), (-0.16, 0.44), (-0.24, 0.52), (-0.4, 0.44), (-0.56, 0.5), (-0.58, 0.42), (-0.42, 0.3)], 0.08, steel, 0.02, -0.19); rod((-0.33, -0.25, 0.12), (-0.33, -0.16, 0.12), 0.055, brass)
    swept(curve([(-0.1, -0.12), (-0.16, -0.36), (-0.42, -0.4), (-0.66, -0.3), (-0.78, -0.18)]), lambda k: (0.032, 0.06), brass); swept(curve([(-0.36, -0.12), (-0.34, -0.24), (-0.42, -0.32)]), lambda k: (0.03, 0.035), steel)
    turn_all(-42); return 12, 8


def shotgun():
    """Короткая толстая двустволка: два широких дула смотрят на нас, два курка, рядом патроны."""
    steel = paint(*RUSTY, 0.45, 2.6, metal=0.3, bump=0.25); bright = paint('#7C868C', '#C2CACE', 0.3, 3, metal=0.4, bump=0.05); dark = paint('#0C0A09', '#1A1512', 0.9); nut = paint('#54260F', '#8E4A22', 0.4, 3, (1, 5, 5), bump=0.15); brass = paint('#A87828', '#EBBB52', 0.32, 3, metal=0.5, bump=0.1); red = paint('#8E1E18', '#CC3E30', 0.6, 4, bump=0.1)
    for y in (-0.19, 0.19):
        rod((-0.35, y, 0.22), (1.75, y, 0.22), 0.215, steel, 0.19); rod((1.7, y, 0.22), (1.79, y, 0.22), 0.215, bright, bevel=0.03); rod((1.79, y, 0.22), (1.8, y, 0.22), 0.145, dark, bevel=0)
        plate([(-0.5, 0.2), (-0.34, 0.24), (-0.38, 0.5), (-0.28, 0.6), (-0.36, 0.68), (-0.54, 0.58), (-0.74, 0.66), (-0.76, 0.56), (-0.56, 0.44)], 0.1, bright, 0.02, y)
    rod((-0.3, 0, 0.4), (1.72, 0, 0.38), 0.045, steel); ball((1.7, 0, 0.44), (0.05, 0.05, 0.05), brass)
    plate([(-0.25, 0.1), (0.95, 0.12), (0.92, -0.04), (0.7, -0.14), (-0.25, -0.16)], 0.52, nut, 0.1); plate([(-0.9, 0.24), (-0.22, 0.34), (-0.2, -0.2), (-0.8, -0.22)], 0.46, bright, 0.06)
    plate([tuple(p) for p in curve([(-0.8, 0.24), (-1.15, 0.12), (-1.5, 0.0), (-2.2, -0.02)], 5)] + [tuple(p) for p in curve([(-2.3, -0.82), (-1.7, -0.58), (-1.25, -0.34), (-0.8, -0.22)], 5)], 0.38, nut, 0.12); plate([(-2.18, 0.0), (-2.28, -0.01), (-2.4, -0.82), (-2.28, -0.84)], 0.39, dark, 0.03)
    swept(curve([(-0.28, -0.18), (-0.34, -0.46), (-0.62, -0.5), (-0.86, -0.38), (-0.98, -0.26)]), lambda k: (0.045, 0.08), brass)
    for x in (-0.5, -0.66): swept(curve([(x, -0.2), (x + 0.02, -0.32), (x - 0.06, -0.42)]), lambda k: (0.035, 0.04), steel)
    turn_all(-26)
    for x, z, a in ((0.55, -1.0, 66), (1.12, -0.82, 84)):
        d = Vector((math.cos(math.radians(a)), 0, math.sin(math.radians(a)))); o = Vector((x, -0.3, z)); rod(o, o + d * 0.24, 0.17, brass, bevel=0.02); rod(o + d * 0.24, o + d * 0.72, 0.155, red, bevel=0.03)
    return -34, 16


def bow():
    """Охотничий лук: гибкие плечи тоньше к концам, обмотанная рукоять, тугая тетива и стрела с настоящим оперением."""
    wood_ = paint('#6E3E1A', '#C0834A', 0.42, 3, (1.5, 1.5, 4), bump=0.15); string = paint('#E4D8BC', '#FFF8E6'); wrap = paint('#4E2114', '#8A4428', 0.7, 9, bump=0.3); cord = paint('#C9A76A', '#EBD09A', 0.8, 8); shaft = paint('#B98A52', '#E2BC84', 0.6, 3); flint = paint('#565C62', '#A8B0B6', 0.35, 4, bump=0.35); plume = paint('#E6DAC2', '#FFFAEE', 0.8, 9); band = paint('#9E2C20', '#D2503C', 0.8, 6)
    line = curve([(-0.98, 1.86), (-0.72, 1.76), (-0.3, 1.38), (0.12, 0.78), (0.24, 0.26), (0.2, 0), (0.24, -0.26), (0.12, -0.78), (-0.3, -1.38), (-0.72, -1.76), (-0.98, -1.86)], 9)
    swept(line, lambda k: (0.045 + 0.075 * math.sin(k * math.pi) ** 0.8, 0.05 + 0.115 * math.sin(k * math.pi) ** 0.7), wood_)
    def part(a, b, grow, mat): n = len(line) - 1; seg = line[round(a * n):round(b * n) + 1]; swept(seg, lambda k: (0.05 + 0.075 * grow, 0.05 + 0.115 * grow), mat)
    part(0.42, 0.58, 1.35, wrap)
    for k in (0.4, 0.58, 0.22, 0.76, 0.3, 0.68): part(k, k + 0.022, 1.3 if 0.35 < k < 0.6 else 1.12, cord if k in (0.4, 0.58) else band)
    for s in (-1, 1): rod((-0.84, 0, s * 1.8), (-0.86, 0, 0), 0.022, string, bevel=0, sides=8); ball((-0.86, 0, s * 1.8), (0.07, 0.08, 0.05), cord)
    y = -0.16; rod((-1.5, y, -0.02), (1.25, y, -0.02), 0.036, shaft, bevel=0)
    plate([(1.2, 0.02), (1.3, 0.13), (1.72, -0.02), (1.3, -0.17), (1.2, -0.06)], 0.07, flint, 0.02, y); rod((1.06, y, -0.02), (1.24, y, -0.02), 0.052, cord, bevel=0)
    for s in (-1, 1):
        plate([(-0.78, s * 0.03 - 0.02), (-0.92, s * 0.16 - 0.02), (-1.42, s * 0.2 - 0.02), (-1.34, s * 0.03 - 0.02)], 0.03, plume, 0.006, y)
        plate([(-1.02, s * 0.03 - 0.02), (-1.08, s * 0.18 - 0.02), (-1.2, s * 0.19 - 0.02), (-1.14, s * 0.03 - 0.02)], 0.036, band, 0.004, y)
    plate([(-0.8, -0.02), (-0.94, 0.06), (-1.4, 0.08), (-1.36, -0.03)], 0.03, plume, 0.004, y - 0.06)
    turn_all(-34); return 14, 6


def knife():
    steel = paint('#8E989E', '#D6DEE2', 0.25, 2, metal=0.5, bump=0.03); grip = paint(*GRIP, 0.5, 3, (4, 1, 1)); brass = paint('#B98A2E', '#F2C558', 0.3, metal=0.6)
    v = [(0, 0, 0.2), (1.25, 0, 0.2), (1.75, 0, 0.0), (1.35, 0, -0.17), (0, 0, -0.2)]; o = strewn([0], lambda _: (v, [(0, 1, 2, 3, 4)])); o.modifiers.new('s', 'SOLIDIFY').thickness = 0.07; done(o, steel, 0.01)
    box((-0.03, 0, 0), (0.12, 0.2, 0.62), brass); box((-0.55, 0, 0), (0.95, 0.2, 0.3), grip, bevel=0.08)
    for x in (-0.3, -0.55, -0.8): rod((x, -0.13, 0), (x, 0.1, 0), 0.05, brass, bevel=0)
    for o in bpy.context.scene.objects: o.matrix_world = Matrix.Rotation(math.radians(-42), 4, 'Y') @ o.matrix_world
    return 8, 8


def powder_bomb():
    ball((0, 0, 0), (1, 1, 1), paint('#26282C', '#4A4E54', 0.35, 3, bump=0.1)); rod((0.5, 0, 0.72), (0.66, 0, 0.98), 0.25, paint('#55595E', '#7E848A', 0.4, metal=0.3))
    cord = paint('#B08A52', '#E0C088', 0.9); pts = [(0.66, 0.95), (0.78, 1.18), (0.98, 1.24), (1.14, 1.12)]
    for a, b in zip(pts, pts[1:]): rod((a[0], 0, a[1]), (b[0], 0, b[1]), 0.055, cord, bevel=0)
    fire = paint('#FF8A1E', '#FFE45A', 0.5)
    for i in range(8): a = i * math.pi / 4; rod((1.16, -0.05, 1.1), (1.16 + 0.3 * math.cos(a), -0.05, 1.1 + 0.3 * math.sin(a)), 0.07, fire, 0, bevel=0)
    return 0, 10


def leather():
    """Развёрнутый рулон гладкой кожи со строчкой, чтобы не путать с брёвнами."""
    skin = paint('#8E4A1E', '#C98046', 0.35, 2.5, bump=0.1); back = paint('#D9A872', '#EFCB9C', 0.8, 5); thread = paint('#F0DDB4', '#FFF2D6', 0.8)
    rod((-1.0, 0.35, 0.28), (1.0, 0.35, 0.28), 0.42, skin, bevel=0.03); rod((-1.02, 0.35, 0.28), (1.02, 0.35, 0.28), 0.34, back, bevel=0); rod((-1.03, 0.35, 0.28), (1.03, 0.35, 0.28), 0.24, skin, bevel=0); rod((-1.04, 0.35, 0.28), (1.04, 0.35, 0.28), 0.12, back, bevel=0)
    box((0, -0.55, -0.1), (2, 1.9, 0.1), skin, bevel=0.03)
    for i in range(11): box((-0.85 + i * 0.17, -1.36, -0.04), (0.1, 0.035, 0.03), thread, bevel=0)
    for i in range(7):
        for x in (-0.88, 0.88): box((x, -1.25 + i * 0.17, -0.04), (0.035, 0.1, 0.03), thread, bevel=0)
    return 28, 32


def cloth():
    for i, c in enumerate((('#8E2A2A', '#C04A40'), ('#D9CBAE', '#F6ECD6'), ('#2E4E74', '#5A82AC'))):
        box((0, 0, i * 0.42), (1.9 - i * 0.08, 1.3, 0.38), paint(*c, 0.95, 18, (1, 1, 1), bump=0.3), (0, 0, (-4, 5, -2)[i]), 0.16)
    return 28, 26


def bandage():
    linen = paint('#DCCDB0', '#FBF4E4', 0.95, 24, bump=0.4); inner = paint('#B9A888', '#D2C2A2', 0.95)
    rod((0, -0.45, 0.3), (0, 0.45, 0.3), 0.78, linen, bevel=0.05)
    for k in (0.62, 0.46, 0.3, 0.16): bpy.ops.mesh.primitive_torus_add(location=(0, -0.46, 0.3), rotation=(math.pi / 2, 0, 0), major_radius=k, minor_radius=0.025); done(bpy.context.object, inner, 0)
    box((0.85, 0, -0.43), (1.5, 0.88, 0.07), linen, bevel=0.02)
    return 30, 18


def bottle(tint, label, cork=True):
    glass = paint(*tint, 0.08, 1.5, bump=0)
    turned([(0, -1.1), (0.5, -1.1), (0.56, -1.02), (0.56, 0.1), (0.48, 0.34), (0.2, 0.56), (0.18, 0.95), (0.24, 0.97), (0.24, 1.07), (0, 1.07)], glass); rod((0, 0, 1.05), (0, 0, 1.28), 0.15, paint('#A87848', '#D8AC74', 0.9, 8))
    turned([(0.57, -0.72), (0.575, -0.7), (0.575, -0.12), (0.57, -0.1)], paint('#D9C79E', '#F6EACB', 0.9, 6)); return paint(*label, 0.7)


def antidote():
    ink = bottle(('#1F6A48', '#4FB07A'), ('#2E6E3A', '#4E9A52'))
    for a in (0, 90): box((0, -0.58, -0.41), (0.34, 0.03, 0.11), ink, (0, a, 0), 0.01)
    return 0, 8


def whiskey():
    ink = bottle(('#8A3E10', '#D88A30'), ('#6E2A1A', '#9A4028'))
    for z, w in ((-0.28, 0.5), (-0.42, 0.34), (-0.55, 0.5)): box((0, -0.575, z), (w, 0.03, 0.06), ink, bevel=0.005)
    return 0, 8


def medkit():
    skin = paint('#7A4A24', '#AE7440', 0.6, 4, bump=0.2); white = paint('#EFE4D0', '#FFFAF0', 0.8); red = paint('#A82420', '#D8443A', 0.6); brass = paint('#B98A2E', '#F2C558', 0.3, metal=0.6)
    box((0, 0, 0), (1.9, 0.85, 1.25), skin, bevel=0.12); box((0, -0.43, 0.02), (0.86, 0.05, 0.86), white, bevel=0.03)
    for a in (0, 90): box((0, -0.47, 0.02), (0.62, 0.05, 0.2), red, (0, a, 0), 0.01)
    bpy.ops.mesh.primitive_torus_add(location=(0, 0, 0.64), rotation=(math.pi / 2, 0, 0), major_radius=0.36, minor_radius=0.075); done(bpy.context.object, skin, 0)
    for x in (-0.68, 0.68): box((x, -0.43, 0.3), (0.16, 0.06, 0.24), brass)
    return 20, 16


def money():
    gold = paint('#C08A1E', '#FFD85C', 0.25, 2, metal=0.45, bump=0.05); dark = paint('#8E5E10', '#B8841E', 0.4)
    for x, y, n in ((-0.55, 0.1, 5), (0.5, 0.2, 3), (0.1, -0.5, 2)):
        for i in range(n): rod((x + 0.03 * (i % 2), y, i * 0.2), (x + 0.03 * (i % 2), y, i * 0.2 + 0.17), 0.52, gold, bevel=0.03)
        bpy.ops.mesh.primitive_torus_add(location=(x, y, n * 0.2 - 0.02), major_radius=0.38, minor_radius=0.025); done(bpy.context.object, dark, 0); box((x, y, n * 0.2 - 0.02), (0.12, 0.4, 0.04), dark, bevel=0)
    return 12, 34


def flour():
    sack = paint('#C2A470', '#EAD4A4', 0.95, 16, bump=0.4); cord = paint('#7A4A24', '#A86E3C', 0.9); ear = paint('#C8861C', '#F2BE4A', 0.7)
    turned([(0, -1), (0.72, -0.98), (0.84, -0.6), (0.82, 0), (0.62, 0.48), (0.24, 0.7), (0.26, 0.8), (0.48, 1.05), (0.3, 1.0), (0, 0.86)], sack)
    bpy.ops.mesh.primitive_torus_add(location=(0, 0, 0.73), major_radius=0.25, minor_radius=0.06); done(bpy.context.object, cord, 0)
    for z in range(5):
        for s in (-1, 1): ball((s * 0.11, -0.84, -0.5 + z * 0.16), (0.075, 0.05, 0.12), ear).rotation_euler.y = s * 0.5
    rod((0, -0.82, -0.8), (0, -0.84, 0.32), 0.025, ear, bevel=0)
    return 0, 10


def hourglass():
    oak = paint('#7A4A26', '#B2773F', 0.5, 3, bump=0.2); sand = paint('#D08A26', '#F4BE58', 0.9, 12); glass = paint('#CFE3E6', '#EAF4F2', 0.05, bump=0, glass=0.3)
    for z in (-1.1, 1.1):
        rod((0, 0, z - 0.11), (0, 0, z + 0.11), 0.85, oak, bevel=0.06)
    turned([(0.62, -1.0), (0.64, -0.7), (0.42, -0.25), (0.09, 0), (0.42, 0.25), (0.64, 0.7), (0.62, 1.0)], glass)
    turned([(0, -0.98), (0.57, -0.98), (0.56, -0.72), (0, -0.25)], sand); turned([(0, 0.02), (0.36, 0.25), (0.5, 0.5), (0, 0.5)], sand); rod((0, 0, -0.5), (0, 0, 0.05), 0.045, sand, bevel=0)
    for i in range(4):
        a = i * math.pi / 2 + 0.45; rod((0.74 * math.cos(a), 0.74 * math.sin(a), -1), (0.74 * math.cos(a), 0.74 * math.sin(a), 1), 0.07, oak, bevel=0)
    return 0, 14


def home():
    brick = paint('#8E3B26', '#C4633F', 0.85, 5, (1, 1, 3), bump=0.5); roof = paint('#4E3A2A', '#86664A', 0.85, 4, (6, 1, 1), bump=0.6); dark = paint('#33211A', '#4A3022'); lamp = paint('#F2B84A', '#FFD983', 0.5)
    box((0, 0, 0.35), (1.8, 1.3, 1.05), brick)
    for s in (-1, 1):
        box((0, s * 0.43, 1.17), (2.15, 1.22, 0.13), roof, (s * -38, 0, 0))
    for x in (-0.84, 0.84):
        me = bpy.data.meshes.new('g'); me.from_pydata([(x, -0.64, 0.85), (x, 0.64, 0.85), (x, 0, 1.38)], [], [(0, 1, 2)]); o = bpy.data.objects.new('g', me); bpy.context.collection.objects.link(o); me.materials.append(brick)
    box((-0.35, -0.66, 0.24), (0.44, 0.08, 0.82), dark); box((0.42, -0.66, 0.42), (0.46, 0.08, 0.42), lamp); box((0.55, 0.2, 1.6), (0.3, 0.3, 0.6), brick)
    return 30, 20


ALL = [food, water, wood, board, nails, clay, stone, hide, meat, find, hourglass, home,
       corn, beans, potato, tomato, carrot, pumpkin, berries, mushrooms, eggs, metal, brick, revolver, rifle, shotgun, bow, knife, powder_bomb, leather, cloth, bandage, antidote, medkit, whiskey, money, flour]
if os.environ.get('ONLY'):  # для пробы: только названные значки
    ALL = [f for f in ALL if f.__name__ in os.environ['ONLY'].split(',')]
HERBS = {'yarrow': 10, 'herbs': 15, 'jimsonweed': 14}


def to_srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.clip(c, 0, None) ** (1 / 2.4) - 0.055)


def read(path):
    im = bpy.data.images.load(str(path)); im.colorspace_settings.name = 'Non-Color'; w, h = im.size
    a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    return a.reshape(h, w, 4)


def brush(pic, r=5):
    """Мазок кистью (фильтр Кувахары): каждая точка берёт цвет самой ровной из восьми сторон. Шум исчезает, грани остаются."""
    a = pic[..., 3:]; c = np.concatenate([pic[..., :3] * a, a, (pic[..., :3] ** 2).sum(-1, keepdims=True) * a], -1).astype(np.float64); best, out = np.full(a.shape[:2], 9e9), pic[..., :3].copy()
    for k in range(8):
        t = k * math.pi / 4; total = np.zeros_like(c); n = 0
        for dy in range(-r, r + 1):
            for dx in range(-r, r + 1):
                if dx * dx + dy * dy <= r * r and dx * math.cos(t) + dy * math.sin(t) >= 0.7 * math.hypot(dx, dy) - 1e-6: total += np.roll(c, (dy, dx), (0, 1)); n += 1
        w = np.maximum(total[..., 3], 1e-6); mean = total[..., :3] / w[..., None]; spread = total[..., 4] / w - (mean ** 2).sum(-1) + (1 - total[..., 3] / n) * 0.02
        ok = (spread < best) & (total[..., 3] > 0.5); best[ok] = spread[ok]; out[ok] = mean[ok]
    return out


def colours(c):
    """Сочнее и контрастнее: свет тёплый, тень холодная."""
    grey = (c * (0.3, 0.59, 0.11)).sum(-1, keepdims=True); c = grey + (c - grey) * 1.28; c = np.clip(c, 0, 1); k = c * c * (3 - 2 * c); c = c * 0.55 + k * 0.45
    return np.clip(c * (1 + (grey - 0.45) * np.array((0.12, 0.04, -0.14))) * 1.05, 0, 1)


def save(name, pic):
    """Мазки, тонкая обводка тёмным цветом самого предмета, уменьшение вчетверо."""
    pic = pic.copy(); pic[..., :3] = colours(brush(pic)); a = pic[..., 3]; wide, near = np.zeros_like(a), np.zeros_like(pic); r = LINE
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dx * dx + dy * dy <= r * r and (dx * dx + dy * dy > (r - 2) ** 2 or dx == dy == 0):
                b = np.roll(a, (dy, dx), (0, 1)); near[..., :3] += np.roll(pic[..., :3], (dy, dx), (0, 1)) * b[..., None]; near[..., 3] += b; wide = np.maximum(wide, b)
    own = near[..., :3] / np.maximum(near[..., 3:], 1e-4); line = to_srgb(np.array(OUTLINE)) * 0.75 + own * 0.2
    out = np.empty_like(pic); al = np.maximum(wide, a)
    out[..., :3] = (pic[..., :3] * a[..., None] + line * (al - a)[..., None]) / np.maximum(al, 1e-4)[..., None]; out[..., 3] = al
    k = BIG // SIZE; pre = out.copy(); pre[..., :3] *= al[..., None]; small = pre.reshape(SIZE, k, SIZE, k, 4).mean((1, 3)); small[..., :3] = np.where(small[..., 3:] > 0, small[..., :3] / np.maximum(small[..., 3:], 1e-4), to_srgb(np.array(OUTLINE)))
    im = bpy.data.images.new(name, SIZE, SIZE, alpha=True); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(np.clip(small, 0, 1).astype(np.float32).ravel())
    im.filepath_raw, im.file_format = str(OUT / (name + '.png')), 'PNG'; im.save()
    return small


def main():
    OUT.mkdir(parents=True, exist_ok=True); s = bpy.context.scene; shown = []
    for make in ALL:
        bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete()
        turn, tilt = make(); things = list(s.objects)
        look = Matrix.Rotation(math.radians(tilt - 90), 4, 'X') @ Matrix.Rotation(math.radians(turn), 4, 'Z')
        for o in things: o.matrix_world = look @ o.matrix_world
        bpy.context.view_layer.update(); deps = bpy.context.evaluated_depsgraph_get(); pts = []
        for o in things:
            e = o.evaluated_get(deps); pts += [o.matrix_world @ v.co for v in e.to_mesh().vertices]; e.to_mesh_clear()
        x0, x1, y0, y1 = min(p.x for p in pts), max(p.x for p in pts), min(p.y for p in pts), max(p.y for p in pts)
        cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera = cam
        cam.data.type, cam.data.ortho_scale = 'ORTHO', max(x1 - x0, y1 - y0) * BIG / (BIG - 2 * LINE - 10); cam.location = ((x0 + x1) / 2, (y0 + y1) / 2, 10)
        for power, colour, way in ((4.6, '#FFE2B4', (-0.62, 0.8, 0.62)), (0.9, '#7FA6E8', (0.95, -0.25, 0.4)), (2.4, '#FFC98A', (0.55, 0.5, -0.55))):
            l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); s.collection.objects.link(l); l.data.energy, l.data.color, l.data.angle = power, rgb(colour), 0.35; l.rotation_euler = Vector(way).to_track_quat('Z', 'Y').to_euler()
        path = os.path.join(tempfile.gettempdir(), f'westward_icon_{os.getpid()}.png')
        s.render.filepath = path; bpy.ops.render.render(write_still=True); shown.append(save(make.__name__, read(path)))
    sheet = read(ROOT / 'unity/Assets/Photo/Sprigs.png'); cell = sheet.shape[0] // 4
    for name, n in HERBS.items():
        row, col = 3 - n // 4, n % 4; pic = sheet[row * cell:(row + 1) * cell, col * cell:(col + 1) * cell].copy()
        ys, xs = np.where(pic[..., 3] > 0.3); y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max(); y0 += (y1 - y0) // 5  # без нижней части стеблей
        k = (BIG - 2 * LINE - 10) / max(y1 - y0, x1 - x0); big = np.zeros((BIG, BIG, 4), np.float32); g = np.arange(BIG) - BIG / 2
        yy = np.round(g / k + (y0 + y1) / 2).astype(int); xx = np.round(g / k + (x0 + x1) / 2).astype(int)
        ok = ((yy >= y0) & (yy <= y1))[:, None] & ((xx >= x0) & (xx <= x1))[None]; big[:] = pic[np.clip(yy, 0, cell - 1)][:, np.clip(xx, 0, cell - 1)]; big[~ok] = 0
        big[..., :3] = np.clip(big[..., :3] * 1.18, 0, 1); shown.append(save(name, big))
    if '--' in sys.argv:  # лист для просмотра: крупно и в размер игры
        n = 8; rows = -(-len(shown) // n); pic = np.ones((rows * (SIZE + 36), n * SIZE, 4), np.float32); pic[..., :3] = np.array([43, 30, 21]) / 255
        for i, a in enumerate(shown):
            y = (rows - 1 - i // n) * (SIZE + 36); x = i % n * SIZE; tiny = a[:SIZE // 4 * 4].reshape(32, 4, 32, 4, 4).mean((1, 3))
            for img, oy, ox in ((a, 36, 0), (tiny, 2, 48)):
                h, w = img.shape[:2]; d = pic[y + oy:y + oy + h, x + ox:x + ox + w]; d[..., :3] = d[..., :3] * (1 - img[..., 3:]) + img[..., :3] * img[..., 3:]
        im = bpy.data.images.new('sheet', pic.shape[1], pic.shape[0]); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(pic.ravel()); im.filepath_raw, im.file_format = sys.argv[sys.argv.index('--') + 1], 'PNG'; im.save()
    print('ICONS', len(shown))


s = bpy.context.scene
s.render.engine = 'CYCLES'; s.cycles.samples = 16; s.cycles.use_denoising = False
s.render.resolution_x = s.render.resolution_y = BIG; s.render.film_transparent = True
s.render.image_settings.file_format, s.render.image_settings.color_mode = 'PNG', 'RGBA'; s.view_settings.view_transform = 'Standard'
s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; s.world.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.44, 0.58, 1); s.world.node_tree.nodes['Background'].inputs[1].default_value = 0.6
main()
