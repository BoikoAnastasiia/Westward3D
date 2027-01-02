"""Макет нового Кампо из простых коробок, как его увидит камера игры. blender -b --python source/town_model.py [-- turn ...]
Пишет design/TOWN_PLAN*.png и печатает, какая доля каждого фасада видна."""
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'source'))
import town_map as plan

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
looks = {}


def look(hex1, glow=0.0):
    if (hex1, glow) not in looks:
        m = bpy.data.materials.new(hex1)
        m.use_nodes = True
        rgb = [((int(hex1[i:i + 2], 16) / 255 + 0.055) / 1.055) ** 2.4 for i in (1, 3, 5)]
        b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = (*rgb, 1)
        b.inputs['Roughness'].default_value = 0.95
        b.inputs['Emission Color'].default_value = (*rgb, 1)
        b.inputs['Emission Strength'].default_value = glow
        looks[hex1, glow] = m
    return looks[hex1, glow]


def solid(name, verts, faces, hex1):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.materials.append(look(hex1))
    o = bpy.data.objects.new(name, me)
    scene.collection.objects.link(o)
    return o


def box(name, x, z, y, wide, deep, tall, hex1):
    """x середина, z ближний край, y низ. В Blender вверх идёт третья ось."""
    a, b = x - wide / 2, x + wide / 2
    v = [(p, q, r) for r in (y, y + tall) for p, q in ((a, z), (b, z), (b, z + deep), (a, z + deep))]
    return solid(name, v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], hex1)


def roof(name, x, z, y, wide, deep, tall, hex1, over=0.35):
    a, b = x - wide / 2 - over, x + wide / 2 + over
    return solid(name, [(a, z, y), (b, z, y), (x, z, y + tall), (a, z + deep, y), (b, z + deep, y), (x, z + deep, y + tall)], [(0, 1, 2), (5, 4, 3), (0, 2, 5, 3), (2, 1, 4, 5), (1, 0, 3, 4)], hex1)


def label(text, x, z, y, size, turn):
    c = bpy.data.curves.new(text, 'FONT')
    c.body, c.size, c.align_x, c.align_y = text, size, 'CENTER', 'CENTER'
    c.offset = 0.012
    c.materials.append(look('#FFFFFF', 1.3))
    o = bpy.data.objects.new('label', c)
    o.location, o.rotation_euler = (x, z, y), (math.radians(50), 0, math.radians(-turn))
    scene.collection.objects.link(o)
    back = bpy.data.objects.new('label', c.copy())
    back.data.materials.clear()
    back.data.materials.append(look('#1C130C'))
    back.data.offset = 0.085
    back.location, back.rotation_euler = o.location + Vector((0, 0.06, -0.05)), o.rotation_euler
    scene.collection.objects.link(back)
    o.visible_shadow = back.visible_shadow = False


turns = [float(a) for a in sys.argv[sys.argv.index('--') + 1:]] if '--' in sys.argv else [0, 30, -30]
# земля со ступенями холма
zs = [-60, 20] + [20 + i for i in range(1, 75)] + [120]
grid = [(x, z, plan.height(z)) for z in zs for x in (-140, 140)]
solid('земля', grid, [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(len(zs) - 1)], '#B5AE78')
for z, wide in plan.STREETS:
    a, b = z - wide / 2, z + wide / 2
    steps = [a + (b - a) * i / 8 for i in range(9)]
    solid('дорога', [(x, s, plan.height(s) + 0.05) for s in steps for x in (-140, 140)], [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(8)], '#A9714A')
for x, wide, a, b in plan.LANES:
    solid('переулок', [(x + d * wide / 2, s1, plan.height(s1) + 0.06) for s1 in range(a, b + 1) for d in (-1, 1)], [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(b - a)], '#A9714A')
for i in range(-2, 3):
    box('колея', 0, plan.STREETS[0][0] + i * 1.9, 0.06, 280, 0.28, 0.02, '#8E5C3B')
fronts, names = [], []
for _, name, x, z, wide, deep, floors, porch, kind, _, _ in plan.houses():
    if kind == 'ruin':  # обугленный остов: низкие стены, печная труба, упавшие балки
        y = plan.height(z)
        box('гарь', x, z - 0.5, y - 0.9, wide + 1, deep + 1, 1, '#2A2624')
        for a, b, w, d, t in ((x - wide / 2, z, 0.2, deep, 2.2), (x + wide / 2, z + 2, 0.2, deep - 2, 1.3), (x, z + deep, wide, 0.2, 1.7)):
            box('стена', a, b, y, w, d, t, '#332C28')
        box('труба', x + 1.5, z + deep - 1.4, y, 1.2, 1, 5.2, '#7A4A3A')
        names.append((name, x, z, y + 6.4))
        continue
    y, wall, tall, main = plan.height(z + 0.5), plan.COLOUR[kind], 3.5 * floors + 0.3, kind != 'home' and name not in ('Церковь', 'Школа')
    base = box(name, x, z, y - 1, wide - 0.08, deep, tall + 1, wall)
    box('стена', x, z + 0.06, y - 1, wide - 0.02, deep, tall + 0.9, '#8A6B4E')
    roof('крыша', x, z + (0.3 if main else -0.4), y + tall - 0.05, wide - (0.7 if main else 0), deep, wide * (0.2 if main else 0.42), '#6E5A48', 0 if main else 0.35)
    if main:  # ложный фасад выше крыши, карниз и вывеска
        box('фасад', x, z - 0.1, y + tall - 0.1, wide - 0.08, 0.25, 1.9 if floors == 1 else 1.5, wall)
        box('карниз', x, z - 0.3, y + tall + (1.8 if floors == 1 else 1.4), wide, 0.5, 0.18, '#F0E6CE')
    if name in ('Церковь', 'Школа'):
        big = name == 'Церковь'
        box('башня', x, z + 0.4, y + tall, 2.2 if big else 1.4, 2.2 if big else 1.4, 5.5 if big else 3.6, '#F0E6CE')
        s, t, top = (1.3, 5, 5.5) if big else (0.9, 1.4, 3.6)
        q = z + 0.4 + (1.1 if big else 0.7)
        solid('шпиль', [(x - s, q - s, y + tall + top), (x + s, q - s, y + tall + top), (x + s, q + s, y + tall + top), (x - s, q + s, y + tall + top), (x, q, y + tall + top + t)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], '#5B6670')
    for f in range(floors):  # окна и двери
        n = max(2, round(wide / 2.6))
        for i in range(n):
            at, door = x + (i + 0.5 - n / 2) * wide / n, f == 0 and i == n // 2
            box('рама', at, z - 0.06, y + f * 3.5 + (0.1 if door else 0.9), 1.35, 0.1, 2.6 if door else 1.8, '#F0E6CE')
            box('окно', at, z - 0.1, y + f * 3.5 + (0.1 if door else 1.02), 1.05, 0.1, 2.45 if door else 1.55, '#5B3A24' if door else '#33414A')
    box('тротуар', x, z - 2.4, y - 1, wide, 2.4, 1.18, '#9A805F')
    if porch:
        up = 3.35
        solid('навес', [(x - wide / 2, z - 2.5, y + up - 0.35), (x + wide / 2, z - 2.5, y + up - 0.35), (x + wide / 2, z, y + up), (x - wide / 2, z, y + up)], [(0, 1, 2, 3)], '#7A6450')
        for i in range(4):
            box('столб', x - wide / 2 + 0.2 + i * (wide - 0.4) / 3, z - 2.4, y, 0.16, 0.16, up + (2.9 if porch == 'balcony' else -0.3), '#E6DCC4')
        if porch == 'balcony':
            box('балкон', x, z - 2.5, y + up, wide, 2.5, 0.16, '#9A805F')
            box('перила', x, z - 2.5, y + up + 0.95, wide, 0.1, 0.1, '#F0E6CE')
            for i in range(int(wide / 0.45)):
                box('балясина', x - wide / 2 + 0.2 + i * 0.45, z - 2.48, y + up, 0.07, 0.07, 1, '#F0E6CE')
            solid('навес', [(x - wide / 2, z - 2.5, y + up + 2.75), (x + wide / 2, z - 2.5, y + up + 2.75), (x + wide / 2, z, y + up + 3.1), (x - wide / 2, z, y + up + 3.1)], [(0, 1, 2, 3)], '#7A6450')
    if kind != 'home':
        names.append((name, x, z - (0.5 if main else 1.5), y + tall + (2.9 if main else 1.6)))
        fronts.append((name, x, z - 0.15, y, wide, tall + (1.5 if main else 0)))
    if z < 20 or kind == 'home':  # изнанка: сарай, уборная, дрова
        box('сарай', x - wide * 0.2, z + deep + 0.1, y - 1, 2.6, 2.2, 3.2, '#7D6149')
        box('уборная', x + wide * 0.3, z + deep + 2, plan.height(z + deep + 2) - 0.5, 1.2, 1.2, 2.7, '#8A6B4E')
for _, name, x, z, wide, deep, kind in plan.NEAR:
    c, near = plan.COLOUR[kind], z - deep / 2
    if name in ('Конюшня', 'Станция', 'Склад грузов', 'Сеновал'):
        tall = 3.2
        box(name, x, near, 0, wide, deep, tall, c)
        roof('крыша', x, near - 0.5, tall, wide, deep + 1, 1.5, '#6E5A48')
        if name == 'Станция':
            box('перрон', x, near - 2.6, 0, wide + 8, 2.6, 0.7, '#9A805F')
    elif name == 'Загон':
        for a, b, w, d in ((x, near, wide, 0.12), (x, near + deep, wide, 0.12), (x - wide / 2, near, 0.12, deep), (x + wide / 2, near, 0.12, deep)):
            for h in (0.5, 1.1):
                box('жердь', a, b, h, w, d, 0.12, '#8A6B4E')
    elif name == 'Большой базар':
        for i, cloth in enumerate(('#B5533F', '#5E7F58', '#C9963F', '#5B7A94', '#A9573C', '#CFC3A2') * 2):
            at, near = x + (i % 6 - 2.5) * 5, z - deep / 2 + (i // 6) * 6.5
            box('прилавок', at, near + 0.6, 0, 3.6, 1.2, 1, '#8A6B4E')
            solid('тент', [(at - 2, near, 2.3), (at + 2, near, 2.3), (at + 2, near + 2.6, 2.9), (at - 2, near + 2.6, 2.9)], [(0, 1, 2, 3)], cloth)
    else:
        tall = 5 if name == 'Водокачка' else 0.9
        box(name, x, near + 0.7, 0, 1.7, 1.7, tall, '#8B867C')
        roof('крыша', x, near + 0.6, tall + 1.3, 2.2, 1.9, 0.8, '#6E5A48')
    names.append((name, x, z, {'Загон': 2, 'Колодец': 3.9, 'Большой базар': 4}.get(name, 6)))
for s in (-0.72, 0.72):
    box('рельс', 0, plan.TRACK + s, 0.16, 280, 0.1, 0.14, '#4E4A46')
for i in range(-90, 90):
    box('шпала', i * 0.8, plan.TRACK - 1.2, 0.04, 0.26, 2.5, 0.12, '#6B513B')


def team(x, z, way, pairs, body, tall, hex1):
    box('кузов', x, z, 0.75, body, 1.5, tall, hex1)
    for a in (-0.32, 0.32):
        for d in (-0.05, 1.45):
            bpy.ops.mesh.primitive_cylinder_add(vertices=14, radius=0.62, depth=0.1, location=(x + a * body, z + d, 0.66), rotation=(math.pi / 2, 0, 0))
            bpy.context.object.data.materials.append(look('#4A3526'))
    for i in range(pairs):
        for d in (0.1, 0.95):
            at = x + way * (body / 2 + 1.6 + i * 2.5)
            box('лошадь', at, z + d, 0.9, 1.6, 0.45, 0.75, '#6B4630')
            box('шея', at + way * 0.85, z + d + 0.1, 1.3, 0.4, 0.25, 1, '#6B4630')
            for leg in (-0.65, 0.65):
                box('ноги', at + leg, z + d + 0.05, 0, 0.16, 0.35, 0.95, '#4A3022')


team(1, 2.2, -1, 2, 2.7, 1.5, '#7E2F26')     # дилижанс у отеля
team(-28, -3.6, 1, 1, 3.4, 0.7, '#8A6B4E')   # телега
team(24, -4.2, -1, 1, 1.9, 1.3, '#2C2622')   # коляска
import random
rnd = random.Random(7)
for i in range(46):  # люди
    x, z = (rnd.uniform(-38, 40), rnd.choice((7.9, 8.2, -7.5, -9.5, 3, 30, 31, -13.5)))
    y = plan.height(z) + (0.18 if 7 < z < 9 else 0)
    wide = rnd.random() < 0.4
    bpy.ops.mesh.primitive_cone_add(vertices=10, radius1=0.5 if wide else 0.27, radius2=0.2, depth=1.45, location=(x, z, y + 0.73))
    bpy.context.object.data.materials.append(look(rnd.choice(('#2E2A28', '#4A382B', '#6E4650', '#4F6B7C', '#3A3F4A'))))
    bpy.ops.mesh.primitive_uv_sphere_add(segments=8, ring_count=6, radius=0.17, location=(x, z, y + 1.6))
    bpy.context.object.data.materials.append(look('#C99A78'))
for i in range(60):  # деревья на холме и хижины вдали
    x, z = rnd.uniform(-80, 80), rnd.uniform(66, 100)
    y = plan.height(z)
    if i < 14:
        box('хижина', x, z, y - 1, 4.5, 4, 3.4, '#8A6B4E')
        roof('крыша', x, z - 0.3, y + 2.4, 4.5, 4.6, 1.6, '#6E5A48')
    else:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=rnd.uniform(1.3, 2.4), location=(x, z, y + 2.4))
        bpy.context.object.data.materials.append(look('#6F7B47'))

sun = bpy.data.objects.new('солнце', bpy.data.lights.new('солнце', 'SUN'))
sun.data.energy, sun.data.angle, sun.data.color = 2.5, 0.02, (1, 0.9, 0.76)
sun.rotation_euler = (math.radians(42), math.radians(-28), math.radians(18))
scene.collection.objects.link(sun)
world = bpy.data.worlds.new('небо')
world.use_nodes = True
world.node_tree.nodes['Background'].inputs[0].default_value = (0.55, 0.66, 0.8, 1)
world.node_tree.nodes['Background'].inputs[1].default_value = 0.6
scene.world = world
cam = bpy.data.objects.new('глаз', bpy.data.cameras.new('глаз'))
scene.collection.objects.link(cam)
scene.camera = cam
cam.data.sensor_fit, cam.data.angle_y, cam.data.clip_end = 'VERTICAL', math.radians(34), 400
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x, scene.render.resolution_y = 2000, 1250
scene.view_settings.view_transform = 'Standard'
TILT, FAR, LOOK = math.radians(36), 94, Vector((0, 13, 0))
for turn in turns:
    a = math.radians(turn)
    way = Vector((math.sin(a) * math.cos(TILT), math.cos(a) * math.cos(TILT), -math.sin(TILT)))
    cam.location = LOOK - way * FAR
    cam.rotation_euler = (math.pi / 2 - TILT, 0, -a)
    bpy.context.view_layer.update()
    deps, worst = bpy.context.evaluated_depsgraph_get(), []
    for name, x, z, y, wide, tall in fronts:
        seen = total = 0
        for i in range(9):
            for j in range(7):
                p = Vector((x + (i - 4) / 9 * wide, z, y + 0.3 + (tall - 0.5) * j / 6))
                d = p - cam.location
                hit, at, *_ , o, _ = scene.ray_cast(deps, cam.location, d.normalized(), distance=d.length + 1)
                total += 1
                # свои навес, столбы и балкон не считаются помехой: они в трёх метрах от фасада
                seen += not hit or (at - p).length < 3.9
        worst.append((round(100 * seen / total), name))
    print('VISIBLE turn', turn, sorted(worst))
    for o in [o for o in scene.objects if o.name.startswith('label')]:
        bpy.data.objects.remove(o)
    for name, x, z, y in names:
        label(name, x, z, y, 1.45, turn)
    scene.render.filepath = str(ROOT / 'design' / ('TOWN_PLAN' + {0: '', 30: '_LEFT', -30: '_RIGHT'}.get(turn, '_X') + '.png'))
    bpy.ops.render.render(write_still=True)
