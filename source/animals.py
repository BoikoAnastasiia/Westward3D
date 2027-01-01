"""Звери: кошка, лошадь и курица. Каждый слеплен целиком из мягко слитых форм, без швов, и стоит на костях игры.

Запуск: /Applications/Blender.app/Contents/MacOS/Blender -b -t 4 --python-exit-code 1 --python source/animals.py [-- папка для проверочных картинок]
Пишет unity/Assets/Resources/Animals/<зверь>.bytes, читает их Beast.cs. Оси игры: x вправо, y вверх, z вперёд, метры.
"""
import struct
import sys
from pathlib import Path

import bpy
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'unity/Assets/Resources/Animals'
V = lambda *a: np.array(a, float)


def linear(hex):
    c = np.array([int(hex[i:i + 2], 16) / 255 for i in (1, 3, 5)])
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(p, k, own=0.):
    """Плавные пятна от -1 до 1."""
    x, y, z = (p * k).T
    return (np.sin(x * 1.3 + y * .7 + own) + np.sin(y * 1.9 - z * 1.1 + own * 2.3) + np.sin(z * 1.7 + x * .9 + own * 3.1) + .6 * np.sin(x * 3.1 + z * 2.7 - y * 2.2 + own)) / 3.2


class Beast:
    def __init__(self, name, step, tris, soft):
        self.name, self.step, self.tris, self.soft = name, step, tris, soft
        self.parts, self.holes, self.bones, self.balls = [], [], [], []

    def bone(self, name, *at):
        self.bones.append((name, V(*at)))

    def cone(self, a, b, r1, r2, bone, zone='coat', k=.03, flat=None):
        """Вытянутая форма от a до b, flat = (ось, во сколько раз тоньше вдоль неё)."""
        self.parts.append((V(*a), V(*b), r1, r2, bone, zone, k, flat))

    def both(self, a, b, r1, r2, bone, zone='coat', k=.03, flat=None):
        for s, n in ((-1, 'L'), (1, 'R')):
            m = lambda p: (p[0] * s, p[1], p[2])
            f = None if flat is None else (m(flat[0]), flat[1])
            self.cone(m(a), m(b), r1, r2, bone.replace('*', n), zone, k, f)

    def hole(self, a, b, r1, r2, k=.01, flat=None):
        for s in (-1, 1):
            m = lambda p: (p[0] * s, p[1], p[2])
            self.holes.append((V(*m(a)), V(*m(b)), r1, r2, None, None, k, None if flat is None else (m(flat[0]), flat[1])))

    @staticmethod
    def far(part, p):
        a, b, r1, r2, flat = *part[:4], part[7]
        q = p
        if flat is not None:
            n = V(*flat[0]); n = n / np.linalg.norm(n); mid = (a + b) / 2
            q = p + np.outer((p - mid) @ n, n) * (1 / flat[1] - 1); d = b - a; d = d - n * (d @ n); a = mid - d / 2; b = mid + d / 2
        d = b - a; t = np.clip((q - a) @ d / max(1e-12, d @ d), 0, 1)
        return np.linalg.norm(q - a - t[:, None] * d, axis=1) - (r1 + (r2 - r1) * t)

    def shape(self, p):
        out = None
        for part in self.parts:
            d = self.far(part, p); k = part[6]
            if out is None: out = d; continue
            h = np.maximum(k - np.abs(out - d), 0) / k; out = np.minimum(out, d) - h * h * k / 4
        for part in self.holes:
            d = -self.far(part, p); k = part[6]
            h = np.maximum(k - np.abs(out - d), 0) / k; out = np.maximum(out, d) + h * h * k / 4
        return out

    def slope(self, p):
        e = self.step * .35
        return np.stack([self.shape(p + np.eye(3)[i] * e) - self.shape(p - np.eye(3)[i] * e) for i in range(3)], 1) / (2 * e)

    def net(self):
        """Сетка по поверхности: в каждой клетке, где меняется знак, одна точка."""
        pts = np.array([q for s in self.parts for q in (s[0] - max(s[2], s[3]), s[0] + max(s[2], s[3]), s[1] - max(s[2], s[3]), s[1] + max(s[2], s[3]))])
        lo, hi = pts.min(0) - self.step * 3, pts.max(0) + self.step * 3
        n = np.ceil((hi - lo) / self.step).astype(int) + 1; ax = [lo[i] + np.arange(n[i]) * self.step for i in range(3)]
        S = np.empty(n)
        for i, x in enumerate(ax[0]):
            g = np.stack(np.meshgrid([x], ax[1], ax[2], indexing='ij'), -1).reshape(-1, 3); S[i] = self.shape(g).reshape(n[1], n[2])
        total = np.zeros(tuple(n - 1) + (3,)); count = np.zeros(tuple(n - 1)); inside = S < 0; faces = []
        cut = {}
        for axis in range(3):
            a = np.moveaxis(S, axis, 0); cross = (a[1:] < 0) != (a[:-1] < 0); t = np.where(cross, a[:-1] / np.where(cross, a[:-1] - a[1:], 1), 0)
            cut[axis] = np.moveaxis(cross, 0, axis); t = np.moveaxis(t, 0, axis); idx = np.argwhere(cut[axis]); at = idx + np.eye(3)[axis] * t[cut[axis]][:, None]
            o1, o2 = [(1, 2), (2, 0), (0, 1)][axis]
            for u in (0, 1):
                for w in (0, 1):
                    cell = idx.copy(); cell[:, o1] -= u; cell[:, o2] -= w
                    np.add.at(total, tuple(cell.T), at); np.add.at(count, tuple(cell.T), 1)
        where = np.argwhere(count > 0); number = -np.ones(tuple(n - 1), int); number[tuple(where.T)] = np.arange(len(where))
        p = lo + total[tuple(where.T)] / count[tuple(where.T)][:, None] * self.step
        for axis in range(3):
            idx = np.argwhere(cut[axis]); o1, o2 = [(1, 2), (2, 0), (0, 1)][axis]; quad = []
            for u, w in ((1, 1), (0, 1), (0, 0), (1, 0)):
                cell = idx.copy(); cell[:, o1] -= u; cell[:, o2] -= w; quad.append(number[tuple(cell.T)])
            quad = np.stack(quad, 1); flip = ~inside[tuple(idx.T)]; quad[flip] = quad[flip][:, ::-1]; faces.append(quad)
        return p, np.concatenate(faces)

    def build(self, colours, coats, pictures):
        p, quads = self.net(); big = len(p)
        mesh = bpy.data.meshes.new(self.name); mesh.from_pydata(p.tolist(), [], quads.tolist()); o = bpy.data.objects.new(self.name, mesh); bpy.context.scene.collection.objects.link(o)
        mod = o.modifiers.new('less', 'DECIMATE'); mod.ratio = min(1, self.tris / (2 * len(quads))); mod.use_collapse_triangulate = True
        small = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); small.calc_loop_triangles()
        p = np.array([v.co[:] for v in small.vertices]); t = np.array([f.vertices[:] for f in small.loop_triangles]); bpy.data.objects.remove(o)
        for _ in range(3):
            g = self.slope(p); p = p - g * (self.shape(p) / np.maximum(.3, (g * g).sum(1)))[:, None]
        n = self.slope(p); n /= np.linalg.norm(n, axis=1)[:, None]
        # треугольники должны смотреть наружу
        f = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]); turn = (f * n[t].mean(1)).sum(1) < 0; t[turn] = t[turn][:, ::-1]
        far = np.stack([self.far(s, p) for s in self.parts], 1); own = far.argmin(1); zone = np.array([s[5] for s in self.parts])[own]
        names = [b[0] for b in self.bones]; w = np.zeros((len(p), len(names))); k = np.exp(-(far - far.min(1)[:, None]) / self.soft)
        for i, s in enumerate(self.parts): w[:, names.index(s[4])] += k[:, i]
        # впадины темнее: насколько тело окружает точку
        hollow = np.zeros(len(p))
        for d in (1.5, 4, 8): hollow += np.clip(1 - self.shape(p + n * self.step * d) / (self.step * d), 0, 1)
        shade = 1 - .5 * np.clip(hollow / 3, 0, 1)
        leg = np.array([b.startswith(('Arm', 'Leg', 'Fore', 'Shin', 'Foot', 'Paw', 'Hip', 'Knee')) for b in names]); flow = (w[:, leg].sum(1) / w.sum(1) > .5).astype(float)
        cols, gloss = [], None
        for c in range(coats):
            col, gloss = colours(c, p, n, zone); cols.append(col * shade[:, None])
        # глаза — отдельные гладкие шары
        for at, r, bone, paint in self.balls:
            q, tt = ball(14, 18); first = len(p); col = paint(q); p = np.concatenate([p, V(*at) + q * r]); n = np.concatenate([n, q]); t = np.concatenate([t, tt + first])
            one = np.zeros((len(q), len(names))); one[:, names.index(bone)] = 1; w = np.concatenate([w, one]); flow = np.concatenate([flow, np.zeros(len(q))]); gloss = np.concatenate([gloss, np.ones(len(q))]); cols = [np.concatenate([c, col]) for c in cols]
        top = np.argsort(-w, 1)[:, :4]; tw = np.take_along_axis(w, top, 1)
        if top.shape[1] < 4: top = np.pad(top, ((0, 0), (0, 4 - top.shape[1]))); tw = np.pad(tw, ((0, 0), (0, 4 - tw.shape[1])))
        tw /= tw.sum(1)[:, None]
        OUT.mkdir(parents=True, exist_ok=True)
        with open(OUT / (self.name + '.bytes'), 'wb') as file:
            file.write(struct.pack('<4i', len(p), len(t) * 3, len(names), coats))
            for name, at in self.bones: b = name.encode(); file.write(struct.pack('<B', len(b)) + b + struct.pack('<3f', *at))
            file.write(p.astype('<f4').tobytes()); file.write(n.astype('<f4').tobytes()); file.write(np.stack([flow, gloss], 1).astype('<f4').tobytes())
            file.write(top.astype('<i4').tobytes()); file.write(tw.astype('<f4').tobytes()); file.write(t.astype('<i4').tobytes())
            for c in cols: file.write((np.clip(c, 0, 1) ** (1 / 2.2) * 255).astype('u1').tobytes())
        print(f'{self.name}: {big} -> {len(p)} points, {len(t)} triangles', flush=True)
        if pictures: picture(self.name, p, n, t, cols, pictures)


def ball(rows, sides):
    """Шар, полюс смотрит вперёд: там зрачок, точек у него больше."""
    a = (np.linspace(0, 1, rows + 1) ** 1.35)[:, None] * np.pi; b = np.linspace(0, 2 * np.pi, sides, endpoint=False)[None]
    q = np.stack([np.sin(a) * np.cos(b), np.sin(a) * np.sin(b), np.cos(a) * np.ones_like(b)], -1).reshape(-1, 3); t = []
    for r in range(rows):
        for i in range(sides):
            j = (i + 1) % sides; A, B, C, D = r * sides + i, r * sides + j, (r + 1) * sides + i, (r + 1) * sides + j; t += [(A, C, B), (B, C, D)]
    return q, np.array(t)


def picture(name, p, n, t, cols, folder):
    sc = bpy.context.scene; sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'VERTEX'; sc.display.shading.show_cavity = True; sc.render.resolution_x, sc.render.resolution_y = 900, 700; sc.view_settings.view_transform = 'Standard'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'ORTHO'
    g = lambda q: np.stack([q[:, 0], -q[:, 2], q[:, 1]], 1)  # вперёд — к зрителю
    size = np.ptp(p, 0).max(); mid = (p.max(0) + p.min(0)) / 2; cam.data.ortho_scale = size * 1.25
    for c, view in ((0, 'side'), (min(1, len(cols) - 1), 'front'), (min(2, len(cols) - 1), 'three'), (min(3, len(cols) - 1), 'head')):
        m = bpy.data.meshes.new('m'); m.from_pydata(g(p).tolist(), [], t[:, ::-1].tolist()); m.polygons.foreach_set('use_smooth', [True] * len(t)); layer = m.color_attributes.new('Col', 'BYTE_COLOR', 'POINT')
        layer.data.foreach_set('color', np.concatenate([np.clip(cols[c], 0, 1), np.ones((len(p), 1))], 1).ravel()); ob = bpy.data.objects.new('o', m); sc.collection.objects.link(ob)
        from mathutils import Vector
        way = Vector({'side': (-1, -.02, .02), 'front': (0, -1, .1), 'three': (-.8, -.9, .5), 'head': (-.6, -1, .15)}[view]).normalized(); centre = Vector(g(mid[None])[0]); cam.data.ortho_scale = size * 1.25
        if view == 'head': top = p[p[:, 2] > np.quantile(p[:, 2], .9)].mean(0); centre = Vector(g(top[None])[0]); cam.data.ortho_scale = size * .42
        cam.location = centre + way * 10; cam.rotation_euler = (-way).to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_end = 50; sc.render.filepath = f'{folder}/{name}-{view}.png'; bpy.ops.render.render(write_still=True); bpy.data.objects.remove(ob)
    bpy.data.objects.remove(cam)


def mix(a, b, k): return a + (b - a) * np.clip(k, 0, 1)[:, None]


# --- Кошка ----------------------------------------------------------------------------------------
def cat():
    b = Beast('cat', .0042, 9000, .008)
    b.bone('Hips', 0, .245, -.13); b.bone('Mid', 0, .245, -.02); b.bone('Chest', 0, .235, .085); b.bone('Neck', 0, .262, .125); b.bone('Head', 0, .31, .17)
    for i in range(6): b.bone(f'Tail{i}', 0, .262, -.178 - i * .052)
    for s, n in ((-1, 'L'), (1, 'R')):
        for name, at in (('Arm', (.032, .205, .1)), ('Fore', (.034, .14, .083)), ('Paw', (.031, .042, .1)), ('Leg', (.034, .215, -.125)), ('Shin', (.039, .14, -.09)), ('Foot', (.034, .078, -.165))): b.bone(name + n, at[0] * s, *at[1:])
    X = (1, 0, 0)
    b.cone((0, .219, .085), (0, .232, 0), .062, .061, 'Chest', k=.04, flat=(X, .84)); b.cone((0, .232, -.01), (0, .24, -.08), .06, .054, 'Mid', k=.05, flat=(X, .86)); b.cone((0, .246, -.1), (0, .244, -.15), .049, .045, 'Hips', k=.04, flat=(X, .92))
    b.cone((0, .208, .1), (0, .245, .13), .038, .034, 'Chest', k=.04); b.cone((0, .25, .115), (0, .3, .158), .045, .039, 'Neck', k=.035)
    b.both((.03, .225, .1), (.033, .195, .1), .028, .024, 'Arm*', k=.03); b.both((.033, .2, .1), (.034, .14, .083), .022, .0165, 'Arm*', k=.022); b.both((.034, .14, .083), (.031, .045, .1), .0165, .0112, 'Fore*', k=.012); b.both((.031, .044, .101), (.031, .018, .106), .0115, .0135, 'Paw*', k=.01)
    b.both((.03, .22, -.135), (.037, .165, -.105), .042, .031, 'Leg*', k=.03); b.both((.038, .15, -.092), (.036, .11, -.135), .024, .0155, 'Shin*', k=.02); b.both((.036, .11, -.135), (.034, .08, -.163), .0145, .0105, 'Shin*', k=.012); b.both((.034, .079, -.163), (.034, .024, -.145), .0108, .0112, 'Foot*', k=.01)
    for arm, z in (('Paw*', .118), ('Foot*', -.128)):
        b.both((.031 if z > 0 else .034, .0125, z - .014), (.031 if z > 0 else .034, .0125, z), .0135, .0135, arm, k=.01)
        for x in (-.0095, -.0032, .0032, .0095): b.both(((.031 if z > 0 else .034) + x, .009, z + .008), ((.031 if z > 0 else .034) + x, .0085, z + .0125 - abs(x) * .4), .0062, .0056, arm, k=.003)
    # голова: круглый череп, щёки, короткая морда, подбородок
    b.cone((0, .323, .172), (0, .328, .188), .0445, .043, 'Head', k=.02); b.both((.021, .31, .19), (.024, .305, .18), .024, .022, 'Head', k=.018); b.cone((0, .326, .214), (0, .313, .231), .0135, .0078, 'Head', k=.012); b.both((.0085, .303, .222), (.0085, .3025, .2275), .0125, .0115, 'Head', 'muzzle', k=.007); b.cone((0, .293, .214), (0, .2925, .22), .0115, .0095, 'Head', 'muzzle', k=.008); b.both((.0125, .342, .206), (.027, .34, .196), .0075, .007, 'Head', k=.012)
    b.cone((-.0035, .3125, .2385), (.0035, .3125, .2385), .0045, .0045, 'Head', 'nose', k=.003)
    b.both((.0275, .345, .172), (.0375, .392, .17), .019, .0035, 'Head', 'ear', k=.008, flat=((.35, 0, 1), .42)); b.hole((.0295, .353, .184), (.0375, .385, .177), .0125, .0025, k=.004, flat=((.35, 0, 1), .6)); b.hole((.0195, .3285, .2205), (.0195, .3285, .2215), .0088, .0088, k=.005)
    for i in range(6): b.cone((0, .262, -.17 - i * .052), (0, .262, -.222 - i * .052), .0165 - i * .0006, .0159 - i * .0006, f'Tail{i}', 'tail', k=.0015)

    def eye(q):
        # щель зрачка стоит прямо
        col = mix(np.tile(linear('#A9C64B'), (len(q), 1)), linear('#5E7E2C'), smooth(.45, .75, np.hypot(q[:, 0], q[:, 1]))); col[q[:, 2] < .62] = linear('#1A1410'); col[(np.abs(q[:, 0]) < .2 * np.sqrt(np.clip(1 - (q[:, 1] / .72) ** 2, 0, 1))) & (q[:, 2] > 0)] = .002; return col
    for s in (-1, 1): b.balls.append(((s * .0195, .3285, .2105), .0092, 'Head', eye))
    look = [('#D9843A', '#9C4A16', 'tabby'), ('#2B2726', '#171413', 'plain'), ('#968F84', '#3E3934', 'tabby'), ('#F0E6D6', '#B9652C', 'patch'), ('#EFE8DD', '#2A2523', 'tux')]

    def paint(c, p, n, zone):
        main, dark, way = look[c]; main, dark = linear(main), linear(dark); x, y, z = p.T; white = linear('#F4EBDD'); col = np.tile(main, (len(p), 1)); gl = np.zeros(len(p))
        if way == 'tabby':
            body = np.sin(z * 118 + np.abs(x) * 26 + .8 * np.sin(y * 42)) * smooth(.17, .215, y); legs = np.sin(y * 150) * (y < .2); tail = np.sin(z * 105) * (z < -.2); head = np.sin(np.abs(x) * 260 + .4) * smooth(.335, .35, y) * (z > .15)
            stripe = smooth(.1, .75, np.where(z < -.2, tail, np.where(z > .14, head, np.maximum(body, legs * .8)))); stripe = np.maximum(stripe, smooth(.011, .004, np.abs(x)) * smooth(.28, .292, y) * (z < .14)); col = mix(col, dark, stripe * .85)
            pale = np.maximum(smooth(.21, .185, y) * (np.abs(z) < .12) * smooth(.03, .012, np.abs(x)), smooth(.305, .292, y) * (z > .17)); pale = np.maximum(pale, smooth(.028, .018, y)); col = mix(col, white if c == 0 else main * 1.5, pale * .85)
        elif way == 'patch':
            col = mix(col, dark, smooth(.1, .2, noise(p, 19, 2.)) * smooth(.06, .1, y)); col = mix(col, linear('#2C2522'), smooth(.3, .38, noise(p, 17, 7.)) * smooth(.1, .15, y)); col = mix(col, main, (zone == 'muzzle') * 1.)
        elif way == 'tux':
            black = np.maximum(smooth(.2, .225, y + .02 * np.sin(z * 30)), (z < -.17) * 1.); black = black * (1 - smooth(.012, .004, np.abs(x) + .28 * np.clip(y - .31, 0, 1) * 1.) * (z > .2)); black = black * (1 - smooth(.18, .2, z) * smooth(.318, .308, y)); black[(z < -.44)] = 0; col = mix(col, dark, black)
        col *= (1 + .1 * noise(p, 60))[:, None]; rim = smooth(.34, .36, y) * np.clip(n[:, 2], 0, 1) * (zone == 'ear'); col = mix(col, linear('#C98A78'), rim * .9); col = mix(col, linear('#C77F74') if way != 'plain' else linear('#3A2C2A'), (zone == 'nose') * 1.); gl[zone == 'nose'] = .6
        # тёмная подводка вокруг глаз
        near = np.hypot(np.abs(x) - .0195, y - .3285); col = mix(col, linear('#1C1512'), smooth(.0112, .0092, near) * (z > .2)); return col, gl
    return b, paint, len(look)


# --- Лошадь ---------------------------------------------------------------------------------------
def horse():
    b = Beast('horse', .0125, 19000, .05)
    b.bone('Body', 0, 0, 0); b.bone('Neck', 0, 1.26, .5); b.bone('Head', 0, 1.9, .9); b.bone('Tail', 0, 1.36, -.82)
    for s, n in ((-1, 'L'), (1, 'R')):
        for name, at in (('HipF', (.14, 1.02, .46)), ('KneeF', (.14, .55, .46)), ('FootF', (.14, .18, .455)), ('HipB', (.16, 1.05, -.58)), ('KneeB', (.16, .55, -.64)), ('FootB', (.155, .19, -.62))): b.bone(name + n, at[0] * s, *at[1:])
    X = (1, 0, 0)
    b.cone((0, 1.1, .3), (0, 1.1, .05), .315, .322, 'Body', k=.1, flat=(X, .88)); b.cone((0, 1.1, .05), (0, 1.17, -.38), .318, .262, 'Body', k=.1, flat=(X, .9)); b.cone((0, 1.2, -.5), (0, 1.17, -.66), .262, .215, 'Body', k=.12, flat=(X, .95)); b.both((.11, 1.15, -.6), (.12, 1.02, -.66), .175, .16, 'Body', k=.08)
    b.cone((0, 1.4, .36), (0, 1.34, .02), .07, .09, 'Body', k=.12); b.cone((0, 1.02, .33), (0, 1.05, .56), .225, .17, 'Body', k=.12); b.cone((0, 1.14, .5), (0, 1.06, .6), .21, .165, 'Body', k=.12); b.both((.08, 1.08, .62), (.1, .99, .56), .095, .08, 'Body', k=.08); b.both((.16, 1.3, .36), (.15, 1.02, .52), .115, .11, 'Body', k=.06)
    b.cone((0, 1.25, .5), (0, 1.52, .73), .235, .165, 'Neck', k=.12, flat=(X, .62)); b.cone((0, 1.52, .73), (0, 1.84, .9), .165, .105, 'Neck', k=.06, flat=(X, .72))
    # голова: широкий лоб, ганаш, прямая переносица, мягкие губы
    b.cone((0, 1.885, .9), (0, 1.86, .965), .092, .09, 'Head', k=.05, flat=(X, .92)); b.both((.04, 1.775, .945), (.036, 1.73, .985), .083, .066, 'Head', k=.03); b.cone((0, 1.85, 1.0), (0, 1.58, 1.235), .074, .049, 'Head', k=.04, flat=(X, .92)); b.cone((0, 1.72, 1.0), (0, 1.535, 1.175), .058, .036, 'Head', k=.04)
    b.cone((0, 1.57, 1.24), (0, 1.525, 1.262), .054, .047, 'Head', 'muzzle', k=.03); b.both((.032, 1.575, 1.265), (.03, 1.55, 1.285), .027, .025, 'Head', 'muzzle', k=.02); b.cone((0, 1.5, 1.2), (0, 1.492, 1.222), .034, .03, 'Head', 'muzzle', k=.018); b.hole((.04, 1.567, 1.306), (.046, 1.582, 1.292), .0125, .009, k=.012)
    b.both((.071, 1.852, 1.0), (.077, 1.835, 1.03), .024, .02, 'Head', k=.03); b.both((.046, 1.94, .885), (.056, 2.085, .9), .034, .008, 'Head', 'ear', k=.02, flat=((.5, 0, 1), .5)); b.hole((.052, 1.975, .922), (.058, 2.06, .917), .02, .004, k=.01, flat=((.5, 0, 1), .6))
    # ноги
    b.both((.135, 1.04, .46), (.14, .84, .465), .125, .083, 'HipF*', k=.07); b.both((.14, .84, .465), (.14, .58, .46), .08, .052, 'HipF*', k=.04); b.both((.14, .565, .462), (.14, .52, .462), .054, .048, 'KneeF*', k=.03); b.both((.14, .5, .458), (.14, .22, .452), .0355, .033, 'KneeF*', k=.03); b.both((.14, .47, .432), (.14, .24, .425), .016, .016, 'KneeF*', k=.02)
    b.both((.13, 1.08, -.58), (.155, .9, -.5), .185, .125, 'HipB*', k=.08); b.both((.155, .87, -.5), (.155, .62, -.635), .108, .056, 'HipB*', k=.05); b.both((.155, .585, -.672), (.155, .52, -.645), .047, .046, 'KneeB*', k=.03); b.both((.155, .5, -.645), (.155, .22, -.635), .039, .035, 'KneeB*', k=.03); b.both((.155, .55, -.69), (.155, .25, -.668), .016, .016, 'KneeB*', k=.02)
    for z, x, n in ((.455, .14, 'F'), (-.632, .155, 'B')):
        b.both((x, .2, z), (x, .175, z - .004), .043, .044, f'Foot{n}*', k=.02); b.both((x, .165, z + .006), (x, .095, z + .042), .036, .04, f'Foot{n}*', k=.02); b.both((x, .078, z + .05), (x, .028, z + .068), .05, .064, f'Foot{n}*', 'hoof', k=.006)
    # грива лежит справа прядями, чёлка, хвост пучком
    for i in range(21):
        u = i / 20; y, z = 1.33 + u * .62, .36 + u * .47; long = .3 - .08 * abs(u - .4) + .05 * ((i * 7) % 5) / 4; wave = .022 * np.sin(i * 2.1)
        b.cone((.012, y + .03, z), (.085 - .035 * u, y - .07, z - .012), .027, .026, 'Neck', 'mane', k=.008); b.cone((.085 - .035 * u, y - .07, z - .012), (.135 - .06 * u, y - long - .05, z + wave), .025, .006, 'Neck', 'mane', k=.007)
    for x in (-.03, 0, .03): b.cone((x * .6, 1.975, .9), (x * 1.2, 1.9, 1.005), .03, .026, 'Head', 'mane', k=.014); b.cone((x * 1.2, 1.9, 1.005), (x * 1.5, 1.79, 1.075), .025, .006, 'Head', 'mane', k=.012)
    b.cone((0, 1.37, -.79), (0, 1.27, -.91), .05, .05, 'Tail', 'mane', k=.03)
    for i in range(13):
        a = i * 2 * np.pi / 13; c, s = np.cos(a), np.sin(a); b.cone((c * .02, 1.29, -.9 + s * .02), (c * .058, .95, -.985 + s * .05), .027, .03, 'Tail', 'mane', k=.008); b.cone((c * .058, .95, -.985 + s * .05), (c * .03, .5 + .05 * (i % 4), -.975 + s * .03), .029, .006, 'Tail', 'mane', k=.008)

    def eye(q):
        col = np.tile(linear('#2A160C'), (len(q), 1)); col[q[:, 2] > .8] = linear('#0A0605'); return col
    for s in (-1, 1): b.balls.append(((s * .0815, 1.842, 1.022), .0205, 'Head', eye))
    look = [('#6A4630', '#17110E', '#17110E', 0), ('#B08A5C', '#E4D2A6', '#EADFC9', 1), ('#3E2A20', '#15100E', '#3E2A20', 0), ('#B5AEA2', '#57534E', '#5A5550', 2), ('#7C4E34', '#5E3826', '#E8DECB', 1)]

    def paint(c, p, n, zone):
        coat, mane, sock, face = look[c]; coat, mane, sock = linear(coat), linear(mane), linear(sock); x, y, z = p.T; col = np.tile(coat, (len(p), 1)); gl = np.full(len(p), .12)
        col *= (mix(np.full((len(p), 1), .62), 1.12, smooth(.8, 1.45, y)) * (1 + .13 * noise(p, 5.5, c))[:, None])  # живот темнее, спина выгорела
        if c == 3: dap = smooth(.25, .6, noise(p, 24, 1.)) * smooth(.8, 1.05, y) * (z < .7); col = mix(col, coat * 1.35, dap * .8); col = mix(col, coat * .55, smooth(.75, .4, y))
        low = smooth(.42, .3, y + .02 * np.sin(z * 40 + x * 30)) if c in (1, 4) else smooth(.72, .45, y); col = mix(col, sock, low * .92)
        col = mix(col, linear('#241A17'), smooth(1.66, 1.56, y) * (z > 1.05) * .85)
        if face: k = smooth(.034, .022, np.abs(x + .004 * np.sin(y * 20))) * smooth(1.0, 1.02, z - (1.86 - y) * .8 + .03) * (y > 1.6) * (n[:, 2] > .1) * (1 if face == 1 else 0); star = smooth(.036, .024, np.hypot(x, (y - 1.85) * .8)) * (z > 1.0); col = mix(col, linear('#EFE6D6'), np.maximum(k, star))
        hair = zone == 'mane'; streak = .75 + .4 * np.sin(z * 150 + y * 60 + x * 90); col[hair] = (mane * streak[:, None])[hair]; gl[hair] = .2; hoof = zone == 'hoof'; col[hoof] = linear('#4A3B30') * (.8 + 4 * np.clip(y[hoof], 0, .1))[:, None]; gl[hoof] = .5
        inner = (zone == 'ear') * np.clip(n[:, 2], 0, 1); col = mix(col, coat * .35, inner * .8); near = np.hypot(y - 1.842, z - 1.022); col = mix(col, linear('#160E0B'), smooth(.031, .021, near) * (np.abs(x) > .05) * .9); return col, gl
    return b, paint, len(look)


# --- Курица ---------------------------------------------------------------------------------------
def hen():
    b = Beast('hen', .0042, 7000, .012)
    b.bone('Body', 0, .2, 0); b.bone('Neck', 0, .26, .085); b.bone('Head', 0, .375, .13)
    for s, n in ((-1, 'L'), (1, 'R')): b.bone('Hip' + n, s * .042, .15, .0); b.bone('Foot' + n, s * .042, .02, .0)
    X = (1, 0, 0)
    b.cone((0, .215, .05), (0, .232, -.06), .092, .083, 'Body', k=.05, flat=(X, .92)); b.cone((0, .235, -.08), (0, .29, -.155), .068, .04, 'Body', k=.05, flat=(X, .8)); b.cone((0, .195, .07), (0, .25, .1), .07, .055, 'Body', k=.05)
    b.cone((0, .25, .085), (0, .315, .118), .055, .038, 'Neck', k=.05); b.cone((0, .315, .118), (0, .372, .132), .037, .027, 'Neck', k=.025)
    b.cone((0, .383, .136), (0, .381, .148), .0275, .025, 'Head', k=.018); b.cone((0, .3815, .168), (0, .3745, .199), .0112, .002, 'Head', 'beak', k=.004); b.cone((0, .374, .167), (0, .3705, .188), .0078, .002, 'Head', 'beak', k=.003)
    for i, (y, z, h) in enumerate(((.404, .168, .012), (.408, .156, .02), (.409, .143, .024), (.406, .129, .021), (.4, .116, .014))): b.cone((0, y, z), (0, y + h, z - .006), .0085, .0048, 'Head', 'comb', k=.006, flat=(X, .42))
    b.both((.0085, .364, .162), (.0095, .345, .164), .0062, .0088, 'Head', 'comb', k=.004, flat=(X, .6)); b.both((.0235, .378, .146), (.0245, .374, .145), .009, .007, 'Head', 'comb', k=.004)
    # крыло из трёх рядов перьев, хвост веером
    b.both((.082, .245, .04), (.08, .238, -.06), .047, .036, 'Body', 'wing', k=.012, flat=(X, .34))
    for i in range(5): b.both((.083, .222 + i * .011, -.03), (.066, .222 + i * .016, -.135 + i * .006), .0125, .006, 'Body', 'quill', k=.005, flat=(X, .5))
    for i in range(-3, 4): b.cone((i * .006, .275, -.14), (i * .017, .395 - abs(i) * .012, -.215 - abs(i) * .004), .016, .0135, 'Body', 'tail', k=.006, flat=(X, .4))
    for i in range(-2, 3): b.cone((i * .008, .262, -.15), (i * .018, .325 - abs(i) * .006, -.235), .016, .011, 'Body', 'tail', k=.006, flat=(X, .45))
    b.both((.04, .165, .0), (.042, .11, .002), .036, .016, 'Hip*', k=.025); b.both((.042, .11, .002), (.042, .016, .0), .0078, .0068, 'Hip*', 'leg', k=.006)
    for x, z in ((-.022, .046), (0, .056), (.022, .046), (.004, -.026)): b.both((.042, .0085, .002), (.042 + x, .0055, z), .0065, .0042, 'Foot*', 'leg', k=.005)

    def eye(q):
        col = np.tile(linear('#C9742A'), (len(q), 1)); col[q[:, 2] > .74] = .002; col[q[:, 2] < .2] = linear('#2A1A12'); return col
    for s in (-1, 1): b.balls.append(((s * .0235, .3895, .1535), .0062, 'Head', eye))
    look = [('#A4532A', '#7A3517', '#1E1A18'), ('#EDE6D8', '#E2D6C0', '#D9CCB4'), ('#3A302C', '#8A5A2E', '#15110F'), ('#C98742', '#D99A4E', '#5A3A22'), ('#7C3C20', '#A85A2A', '#1A1614'), ('#CFC4B0', '#F0E9DC', '#39322E')]

    def paint(c, p, n, zone):
        coat, neck, tail = (linear(h) for h in look[c]); x, y, z = p.T; col = np.tile(coat, (len(p), 1)); gl = np.zeros(len(p)); col = mix(col, neck, smooth(.25, .3, y) * (z > .04)); col *= (.86 + .3 * smooth(.14, .3, y) + .1 * noise(p, 45, c))[:, None]
        # каждое перо с тёмной кромкой; у пёстрой курицы пятна
        if c in (3, 5): col = mix(col, tail, smooth(.35, .55, noise(p, 75, 3.)) * (y > .12) * .75)
        q = zone == 'quill'; col[q] = mix(col[q], tail, .35 + .4 * np.sin(y[q] * 560)); t = zone == 'tail'; col[t] = mix(np.tile(coat, (t.sum(), 1)), tail, smooth(.26, .33, y[t]) + .2 * np.sin(x[t] * 400)); w = zone == 'wing'; col[w] *= .92
        for name, hex, g in (('comb', '#B4231A', .35), ('beak', '#D39A3E', .5), ('leg', '#C98F33', .3)): m = zone == name; col[m] = linear(hex) * (.9 + .15 * noise(p[m], 130))[:, None]; gl[m] = g
        return col, gl
    return b, paint, len(look)


if __name__ == '__main__':
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    pictures = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else None
    for make in (cat, horse, hen):
        beast, paint, coats = make(); beast.build(paint, coats, pictures)
