"""Задний план: две нарисованные полосы, дальние горы со столовыми скалами и ближние холмы.
Запуск: /Applications/Blender.app/Contents/MacOS/Blender -b --python source/backdrop.py
Пишет unity/Assets/Backdrop/Far.png и Hills.png. Полоса охватывает 180 градусов, внизу земля, прозрачное — небо. Поставлена в Sky.shader."""
import bpy, numpy as np
from pathlib import Path

OUT = Path(__file__).parents[1] / 'unity/Assets/Backdrop'
W, H = 6144, 768
rng = np.random.default_rng(7)


def noise(x, y, seed):
    """Гладкий шум, по x без шва не нужен: полоса зеркалится."""
    t = np.random.default_rng(seed).random((256, 1024)).astype(np.float32)
    xi, yi = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - xi, y - yi
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    g = lambda a, b: t[(yi + b) % 256, (xi + a) % 1024]
    return (g(0, 0) * (1 - fx) + g(1, 0) * fx) * (1 - fy) + (g(0, 1) * (1 - fx) + g(1, 1) * fx) * fy


def fbm(x, y, seed, n=5, ridge=False):
    s, a, k = 0, 0.5, 0
    for i in range(n):
        v = noise(x * 2 ** i, y * 2 ** i, seed + i)
        s = s + a * ((1 - np.abs(v * 2 - 1)) if ridge else v)
        k += a
        a *= 0.5
    return s / k


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def rgb(h):
    return np.array([(int(h[i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5)], np.float32)


X, Y = np.meshgrid(np.arange(W, dtype=np.float32) / W * 24, 1 - (np.arange(H, dtype=np.float32) + 0.5) / H)  # x: 24 шага на полосу, y: 0 внизу, 1 вверху


def over(img, colour, top, soft=1.6):
    """Кладёт слой ниже линии top поверх уже нарисованного."""
    a = np.clip((top - Y) * H / soft + 0.5, 0, 1)[..., None]
    img[..., :3] = img[..., :3] * (1 - a) + colour * a
    img[..., 3:] = img[..., 3:] * (1 - a) + a


def lit(h, k):
    """Свет слева: склон, который смотрит на солнце, светлее."""
    d = np.gradient(h, axis=1)
    return np.clip(0.5 + d * k, 0, 1)


def mix(a, b, t):
    return a * (1 - t[..., None]) + b * t[..., None]


def eroded(x, y, seed, n=7):
    """Хребты с промоинами: чем круче склон крупного шума, тем меньше на нём мелкого."""
    s, a, gx, gy = 0, 1, 0, 0
    for i in range(n):
        e = 0.02
        f = lambda u, v: noise(u, v, seed + i)
        v0 = f(x, y)
        gx, gy = gx + (f(x + e, y) - v0) / e * 0.5, gy + (f(x, y + e) - v0) / e * 0.5
        s = s + a * (1 - np.sqrt((v0 * 2 - 1) ** 2 + 0.004)) / (1 + 0.5 * (gx * gx + gy * gy))
        a *= 0.52
        x, y = (x * 0.8 - y * 0.6) * 2.03, (x * 0.6 + y * 0.8) * 2.03
    return s


def scene():
    """Дальний план построен объёмом и снят круговой камерой, поэтому свет и тени на скалах настоящие."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    na, nr = 3000, 620
    ang = np.linspace(-np.pi / 2 - 0.02, np.pi / 2 + 0.02, na, dtype=np.float32)
    r = 9 * (60 / 9) ** np.linspace(0, 1, nr, dtype=np.float32)   # километры
    A, R = np.meshgrid(ang, r)
    x, y = np.sin(A) * R + 80, np.cos(A) * R + 80
    ground = 0.10 * fbm(x / 3, y / 3, 3, 5)
    # Столовые скалы: 10–24 км
    n = fbm(x / 5.2, y / 5.2, 90, 2) + 0.05 * (fbm(x * 1.6, y * 1.6, 95, 5) - 0.5) + 0.025 * (fbm(x * 6, y * 6, 97, 4, True) - 0.5)
    here = step(10, 12, R) * step(27, 23, R)
    lip = 0.60
    cap = step(lip, lip + 0.006, n) * 0.50 + step(lip + 0.045, lip + 0.051, n) * 0.32
    foot = step(lip - 0.13, lip + 0.004, n) ** 1.5 * 0.55 * (0.82 + 0.36 * fbm(x * 3.2, y * 3.2, 101, 5, True))
    mesa = (foot + cap * (0.97 + 0.06 * fbm(x * 2, y * 2, 99, 4))) * here * 1.25
    # Хребты за ними: 28–60 км
    back = step(25, 44, R) * eroded(x / 9, y / 9, 120) * (1.0 + 2.6 * noise(x / 16, y / 16, 130)) * 1.5
    z = ground + mesa + back
    v = np.stack([np.sin(A) * R, np.cos(A) * R, z], -1).reshape(-1, 3)
    i = np.arange(na * nr).reshape(nr, na)
    f = np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], -1).reshape(-1, 4)
    me = bpy.data.meshes.new('Земля')
    me.vertices.add(len(v)); me.vertices.foreach_set('co', v.ravel())
    me.loops.add(f.size); me.loops.foreach_set('vertex_index', f.ravel())
    me.polygons.add(len(f)); me.polygons.foreach_set('loop_start', np.arange(len(f)) * 4); me.polygons.foreach_set('loop_total', np.full(len(f), 4))
    me.update()
    # Цвет: слои камня по высоте, осыпь, кусты на плоском, серые хребты вдали
    gz = np.gradient(z, axis=1) / (np.gradient(A, axis=1) * R + 1e-9)
    gr = np.gradient(z, axis=0) / np.gradient(R, axis=0)
    flat = 1 / np.sqrt(1 + gz ** 2 + gr ** 2)
    rock = np.broadcast_to(rgb('#B4663F'), x.shape + (3,))
    soil = mix(rgb('#B98C62'), rgb('#7E7A4C'), step(0.45, 0.6, fbm(x * 2.2, y * 2.2, 150, 5)))
    bare = step(0.97, 0.86, flat) * step(29, 25, R)
    col = mix(soil, rock, bare)
    grey = mix(rgb('#8E7B70'), rgb('#A89484'), fbm(x * 0.7, y * 0.7, 160, 4))
    grey = mix(grey, rgb('#5F6350'), step(0.5, 0.65, fbm(x * 1.4, y * 1.4, 165, 5)) * 0.6)
    col = mix(col, grey, step(25, 29, R))
    far1 = mix(col, np.array([0.40, 0.45, 0.55], np.float32), np.clip((R - 12) / 75, 0, 1))   # лёгкая дымка между слоями, остальная в игре
    c = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    c.data.foreach_set('color', np.concatenate([far1, bare[..., None]], -1).astype(np.float32).ravel())
    me.polygons.foreach_set('use_smooth', np.ones(len(f), bool))
    ob = bpy.data.objects.new('Земля', me); sc.collection.objects.link(ob)
    m = bpy.data.materials.new('Камень'); m.use_nodes = True; t = m.node_tree; t.nodes.clear()
    at = t.nodes.new('ShaderNodeVertexColor'); at.layer_name = 'Col'
    d = t.nodes.new('ShaderNodeBsdfDiffuse'); o = t.nodes.new('ShaderNodeOutputMaterial')
    
    # слои камня идут по высоте через все скалы
    N = t.nodes.new; L = t.links.new
    geo, mp, no, ramp, mul, mx = N('ShaderNodeNewGeometry'), N('ShaderNodeMapping'), N('ShaderNodeTexNoise'), N('ShaderNodeValToRGB'), N('ShaderNodeMixRGB'), N('ShaderNodeMixRGB')
    mp.inputs['Scale'].default_value = (0.25, 0.25, 22); no.inputs['Scale'].default_value = 1; no.inputs['Detail'].default_value = 3
    e = ramp.color_ramp.elements; e[0].position, e[1].position = 0.36, 0.68; e[0].color, e[1].color = (0.62, 0.50, 0.46, 1), (1.55, 1.75, 1.9, 1); m1 = e.new(0.5); m1.color = (1.0, 1.0, 1.0, 1); m2 = e.new(0.57); m2.color = (0.82, 0.74, 0.7, 1)
    L(geo.outputs['Position'], mp.inputs[0]); L(mp.outputs[0], no.inputs[0]); L(no.outputs[0], ramp.inputs[0]); mul.blend_type = 'MULTIPLY'; mul.inputs[0].default_value = 1
    L(at.outputs[0], mul.inputs[1]); L(ramp.outputs[0], mul.inputs[2]); L(at.outputs[1], mx.inputs[0]); L(at.outputs[0], mx.inputs[1]); L(mul.outputs[0], mx.inputs[2]); L(mx.outputs[0], d.inputs[0]); t.links.new(d.outputs[0], o.inputs[0]); me.materials.append(m)
    sun = bpy.data.lights.new('Солнце', 'SUN'); sun.energy = 3.6; sun.angle = 0.03; sun.color = (1, 0.93, 0.82)
    so = bpy.data.objects.new('Солнце', sun); so.rotation_euler = (np.radians(58), 0, np.radians(-48)); sc.collection.objects.link(so)   # слева и чуть спереди, как утром в игре
    w = bpy.data.worlds.new('Небо'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.36, 0.44, 0.58, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.75
    cam = bpy.data.cameras.new('Глаз'); cam.type = 'PANO'; cam.panorama_type = 'EQUIRECTANGULAR'
    cam.latitude_min, cam.latitude_max = np.radians(-1), np.radians(7.5); cam.longitude_min, cam.longitude_max = -np.pi / 2, np.pi / 2; cam.clip_end = 1000
    co = bpy.data.objects.new('Глаз', cam); co.location = (0, 0, 0.55); co.rotation_euler = (np.pi / 2, 0, 0); sc.collection.objects.link(co); sc.camera = co
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 20; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 2; sc.render.threads_mode = 'FIXED'; sc.render.threads = 6
    sc.render.resolution_x, sc.render.resolution_y = W, 512; sc.render.film_transparent = True; sc.view_settings.view_transform = 'Standard'
    sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    OUT.mkdir(exist_ok=True); sc.render.filepath = str(OUT / 'Far.png'); bpy.ops.render.render(write_still=True)


def hills(img, seed, base, tall, size, dry, dark, oak, many):
    line = fbm(X[:1] / size, X[:1] * 0 + 7.7, seed, 4)
    top = base + tall * (line - 0.3) * 1.7
    depth = (top - Y) / tall
    roll = fbm(X / size * 2.2 + depth * 0.8, depth * 0.9, seed + 3, 5)
    t = step(0.2, 0.8, lit(roll, 95)) * 0.75 + 0.25 * fbm(X * 30, Y * 160, seed + 5, 3)
    col = mix(dark, dry, t)
    over(img, col, top, 2.5)
    # дубы и кусты: круглые тёмные пятна со светлой макушкой, реже на солнечных склонах
    scale = H / 1.0
    n = int(many)
    px = rng.random(n) * W
    line1 = np.broadcast_to(top, (1, W))[0]
    d = rng.random(n) ** 1.6 * 0.95
    order = np.argsort(d)
    for i in order:
        x = int(px[i])
        y = line1[x] - d[i] * tall * 1.1
        if y < -0.02 or fbm(np.array([[x / W * 24 * 2.2]]), np.array([[d[i] * 3]]), seed + 8, 3)[0, 0] < 0.47:
            continue
        r = (3.2 + 7.5 * d[i]) * rng.uniform(0.6, 1.3) * tall / 0.3
        cy, cx = (1 - y) * H - r * 0.5, x
        y0, y1, x0, x1 = int(cy - 2 * r - 2), int(cy + 2 * r + 2), int(cx - 2 * r - 2), int(cx + 2 * r + 2)
        y0, x0, y1, x1 = max(0, y0), max(0, x0), min(H, y1), min(W, x1)
        if y1 <= y0 or x1 <= x0:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
        u, v = (xx - cx) / (r * 1.25), (yy - cy) / r
        ang = np.arctan2(v, u)
        edge = 1 + 0.07 * np.sin(ang * 3 + i) + 0.06 * np.sin(ang * 7 + i * 2)
        a = np.clip((edge - np.hypot(u, v)) * r * 0.6, 0, 1)
        g = np.clip(0.55 - 0.5 * v - 0.35 * u + 0.35 * (rng.random(u.shape) - 0.5), 0, 1)
        leaf = oak[0] * (1 - g[..., None]) + oak[1] * g[..., None]
        sh = np.clip(1 - np.hypot((u - 0.5) / 1.3, (v - 0.75) / 0.45), 0, 1)[..., None] * 0.5   # тень на траве
        cut = img[y0:y1, x0:x1]
        cut[..., :3] *= 1 - sh
        cut[..., :3] = cut[..., :3] * (1 - a[..., None]) + leaf * a[..., None]
        cut[..., 3] = np.maximum(cut[..., 3], a)


def save(img, name):
    OUT.mkdir(exist_ok=True)
    a = img[..., 3:]
    c = np.clip(img[..., :3], 0, 1) ** (1 / 2.2)
    c = np.where(a > 0.004, c, 0)
    # под прозрачным лежит цвет ближайшей вершины: без светлой каймы
    for k in range(H - 2, -1, -1):
        empty = a[k, :, 0] < 0.02
        c[k, empty] = c[k + 1, empty]
    px = np.concatenate([c, a], 2)[::-1].astype(np.float32)
    im = bpy.data.images.new(name, W, H, alpha=True)
    im.colorspace_settings.name = 'sRGB'
    im.pixels.foreach_set(px.ravel())
    im.filepath_raw = str(OUT / f'{name}.png')
    im.file_format = 'PNG'
    im.save()
    print('BACKDROP', name, (OUT / f'{name}.png').stat().st_size // 1024, 'KB')


import sys
if 'hills' not in sys.argv:
    scene()
if "far" in sys.argv:
    raise SystemExit
near = np.zeros((H, W, 4), np.float32)
oak = (rgb('#2B3320'), rgb('#6E7A3E'))
hills(near, 61, 0.56, 0.34, 2.6, rgb('#B79B62'), rgb('#6F6A42'), oak, 2600)
hills(near, 71, 0.34, 0.34, 3.3, rgb('#C2A566'), rgb('#77703F'), oak, 1800)
hills(near, 83, 0.14, 0.30, 3.9, rgb('#BFA061'), rgb('#7D713F'), oak, 1100)
save(near, 'Hills')
