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
BIG, SIZE, LINE = 512, 128, 13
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
    ra.color_ramp.elements[0].position, ra.color_ramp.elements[1].position = 0.35, 0.65
    ra.color_ramp.elements[0].color, ra.color_ramp.elements[1].color = (*rgb(dark), 1), (*rgb(light), 1)
    bu.inputs['Strength'].default_value = bump
    t.links.new(at.outputs['Object'], mp.inputs[0]); t.links.new(mp.outputs[0], no.inputs['Vector'])
    t.links.new(no.outputs[0], ra.inputs[0]); t.links.new(ra.outputs[0], b.inputs['Base Color'])
    t.links.new(no.outputs[0], bu.inputs['Height']); t.links.new(bu.outputs[0], b.inputs['Normal'])
    b.inputs['Roughness'].default_value, b.inputs['Metallic'].default_value = rough, metal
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


def hide():
    half = [(0, 1.15), (0.28, 1.12), (0.36, 0.85), (0.95, 1.2), (1.18, 1.0), (0.78, 0.5), (0.72, 0), (0.82, -0.5), (1.2, -0.95), (0.95, -1.18), (0.45, -0.9), (0.12, -0.95), (0.08, -1.4), (0, -1.42)]
    ring = half + [(-x, y) for x, y in reversed(half[1:-1])]
    for k, (size, lift, mat) in enumerate(((1, 0, paint('#6E4526', '#A9713F', 0.9, 7, (2, 1, 1), bump=0.7)), (0.72, -0.05, paint('#B98A58', '#DDB885', 0.9, 7, (2, 1, 1), bump=0.6)))):
        me = bpy.data.meshes.new('h'); me.from_pydata([(x * size, lift + 0.1 * math.sin(x * 2.4), y * size) for x, y in ring], [], [tuple(range(len(ring)))]); me.update()
        o = bpy.data.objects.new('h', me); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o
        for x in bpy.context.selected_objects: x.select_set(False)
        o.select_set(True); s = o.modifiers.new('s', 'SOLIDIFY'); s.thickness = 0.1; done(o, mat, 0.03)
    return -14, 6


def find():
    oak = paint('#7A4A26', '#B2773F', 0.6, 3, (1, 6, 6), bump=0.3); brass = paint('#B98A2E', '#F2C558', 0.28, metal=0.7)
    box((0, 0, 0.33), (1.9, 1.15, 0.91), oak, bevel=0.01)
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.575, depth=1.86, location=(0, 0, 0.74), rotation=(0, math.pi / 2, 0)); done(bpy.context.object, oak)
    for x in (-0.72, 0.72):
        box((x, 0, 0.31), (0.2, 1.21, 0.9), brass); bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.605, depth=0.2, location=(x, 0, 0.74), rotation=(0, math.pi / 2, 0)); done(bpy.context.object, brass)
    box((0, -0.62, 0.68), (0.36, 0.1, 0.42), brass)
    return 28, 20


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


ALL = [food, water, wood, board, nails, clay, stone, hide, find, hourglass, home]
HERBS = {'yarrow': 10, 'herbs': 15, 'jimsonweed': 14}


def to_srgb(c):
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.clip(c, 0, None) ** (1 / 2.4) - 0.055)


def read(path):
    im = bpy.data.images.load(str(path)); im.colorspace_settings.name = 'Non-Color'; w, h = im.size
    a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    return a.reshape(h, w, 4)


def save(name, pic):
    """Обводка, мягкая тень к низу, уменьшение вчетверо."""
    a = pic[..., 3]; wide = np.zeros_like(a); r = LINE
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dx * dx + dy * dy <= r * r and (dx * dx + dy * dy > (r - 2) ** 2 or dx == dy == 0):
                wide = np.maximum(wide, np.roll(a, (dy, dx), (0, 1)))
    out = np.empty_like(pic); line = to_srgb(np.array(OUTLINE)); al = np.maximum(wide, a)
    out[..., :3] = np.where(al[..., None] > 0, (pic[..., :3] * a[..., None] + line * (al - a)[..., None]) / np.maximum(al, 1e-4)[..., None], line); out[..., 3] = al
    k = BIG // SIZE; pre = out.copy(); pre[..., :3] *= al[..., None]; small = pre.reshape(SIZE, k, SIZE, k, 4).mean((1, 3)); small[..., :3] = np.where(small[..., 3:] > 0, small[..., :3] / np.maximum(small[..., 3:], 1e-4), line)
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
        for power, colour, way in ((3.6, '#FFE9C8', (-0.55, 0.75, 0.75)), (1.1, '#9FC0E8', (0.9, 0.1, 0.5)), (1.5, '#FFD29A', (0.5, 0.6, -0.5))):
            l = bpy.data.objects.new('l', bpy.data.lights.new('l', 'SUN')); s.collection.objects.link(l); l.data.energy, l.data.color, l.data.angle = power, rgb(colour), 0.35; l.rotation_euler = Vector(way).to_track_quat('Z', 'Y').to_euler()
        path = os.path.join(tempfile.gettempdir(), 'westward_icon.png')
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
        n = 5; rows = -(-len(shown) // n); pic = np.ones((rows * (SIZE + 36), n * SIZE, 4), np.float32); pic[..., :3] = np.array([43, 30, 21]) / 255
        for i, a in enumerate(shown):
            y = (rows - 1 - i // n) * (SIZE + 36); x = i % n * SIZE; tiny = a[:SIZE // 4 * 4].reshape(32, 4, 32, 4, 4).mean((1, 3))
            for img, oy, ox in ((a, 36, 0), (tiny, 2, 48)):
                h, w = img.shape[:2]; d = pic[y + oy:y + oy + h, x + ox:x + ox + w]; d[..., :3] = d[..., :3] * (1 - img[..., 3:]) + img[..., :3] * img[..., 3:]
        im = bpy.data.images.new('sheet', pic.shape[1], pic.shape[0]); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(pic.ravel()); im.filepath_raw, im.file_format = sys.argv[sys.argv.index('--') + 1], 'PNG'; im.save()
    print('ICONS', len(shown))


s = bpy.context.scene
s.render.engine = 'CYCLES'; s.cycles.samples = 48; s.cycles.use_denoising = False
s.render.resolution_x = s.render.resolution_y = BIG; s.render.film_transparent = True
s.render.image_settings.file_format, s.render.image_settings.color_mode = 'PNG', 'RGBA'; s.view_settings.view_transform = 'Standard'
s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; s.world.node_tree.nodes['Background'].inputs[0].default_value = (0.55, 0.5, 0.48, 1); s.world.node_tree.nodes['Background'].inputs[1].default_value = 0.75
main()
