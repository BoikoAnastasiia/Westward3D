"""Ужимает снимки материалов и предметы Poly Haven (CC0) для Unity.

blender -b --python source/photo_assets.py -- <папка со скачанным>
ONLY=Denim,Leather перед командой пересчитывает только названные поверхности.
Картинки кладёт в unity/Assets/Photo, предметы в unity/Assets/Resources/Things.
"""
import os
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
from mathutils import Matrix

ROOT = Path(__file__).resolve().parents[1]
FROM = Path(sys.argv[-1])
PHOTO = ROOT / 'unity/Assets/Photo'
THINGS = ROOT / 'unity/Assets/Resources/Things'
SIZE = 1024
# Имя в игре, имя на сайте. boards — убрать щели и положить волокна вдоль x, turn — только положить.
SURFACES = [('Brick', 'broken_brick_wall', ''), ('Rubble', 'rock_face_03', ''),
            ('Planks', 'weathered_planks', 'boards'), ('Ground', 'brown_mud_dry', ''), ('Bark', 'pine_bark', 'turn'), ('Sand', 'sand_03', ''),
            ('Denim', 'denim_fabric_04', ''), ('Leather', 'brown_leather', '')]
# Имя в игре, папка, начало имён частей, имя картинок, сколько треугольников оставить.
MODELS = [('Barrel1', 'wooden_barrels_01', 'wooden_barrels_01_barrel01', 'wooden_barrels_01_barrel01', 4000),
          ('Barrel2', 'wooden_barrels_01', 'wooden_barrels_01_barrel02', 'wooden_barrels_01_barrel02', 4000),
          ('Bucket', 'wooden_bucket_02', 'wooden_bucket_02', 'wooden_bucket_02', 2500),
          ('Crate', 'wooden_crate_01', 'wooden_crate_01', 'wooden_crate_01', 3000),
          ('Boulder', 'namaqualand_boulder_03', 'boulder', 'namaqualand_boulder_03', 2500),
          ('Cliff', 'namaqualand_cliff_02', 'drone_rock', 'namaqualand_cliff_02', 12000),
          ('Axe', 'wooden_axe', 'wooden_axe', 'wooden_axe', 1400)]


def read(path):
    image = bpy.data.images.load(str(path))
    image.colorspace_settings.name = 'Non-Color'
    w, h = image.size
    px = np.empty(w * h * 4, np.float32)
    image.pixels.foreach_get(px)
    bpy.data.images.remove(image)
    return px.reshape(h, w, 4)


def write(px, path):
    h, w = px.shape[:2]
    image = bpy.data.images.new('out', w, h)
    image.colorspace_settings.name = 'Non-Color'
    image.pixels.foreach_set(np.clip(px, 0, 1).astype(np.float32).ravel())
    if (w, h) != (SIZE, SIZE):
        image.scale(SIZE, SIZE)
    image.file_format = 'JPEG'
    image.save(filepath=str(path), quality=88)
    bpy.data.images.remove(image)


def solid_boards(maps):
    """Убирает щели между досками: в игре каждая доска отдельная. """
    light = maps[0][..., :3].mean((0, 2))
    near = np.convolve(np.pad(light, 60, mode='wrap'), np.ones(121) / 121, 'valid')
    gap = light < near * 0.86
    gap = np.convolve(np.pad(gap.astype(float), 9, mode='wrap'), np.ones(19), 'valid') > 0
    edges = np.flatnonzero(np.diff(np.concatenate([[1], gap.astype(int), [1]])))
    strips = [(a, b) for a, b in zip(edges[::2], edges[1::2]) if b - a > 80]
    print('BOARDS', len(strips), [b - a for a, b in strips])
    blend = 24
    result = []
    for px in maps:
        parts = [px[:, a:b] for a, b in strips]
        sheet = parts[0]
        for part in parts[1:] + [parts[0][:, :blend]]:
            k = np.linspace(0, 1, blend)[None, :, None]
            sheet = np.concatenate([sheet[:, :-blend], sheet[:, -blend:] * (1 - k) + part[:, :blend] * k, part[:, blend:]], 1)
        sheet = np.concatenate([sheet[:, -blend:], sheet[:, blend:-blend]], 1)
        result.append(sheet)
    return result


def along(maps):
    """Кладёт волокна вдоль x, рельеф поворачивает вместе с картинкой."""
    result = [px.transpose(1, 0, 2)[::-1].copy() for px in maps]
    bump = result[1]
    x = bump[..., 0].copy()
    bump[..., 0] = bump[..., 1]
    bump[..., 1] = 1 - x
    return result


def surfaces(only=()):
    means = [line for line in (PHOTO / 'means.txt').read_text().splitlines() if line.split()[0] not in (only or [s[0] for s in SURFACES])]
    for name, folder, way in SURFACES:
        if only and name not in only:
            continue
        maps = [read(FROM / folder / (kind + '.jpg')) for kind in ('Diffuse', 'nor_gl', 'arm')]
        if way:
            maps = along(solid_boards(maps) if way == 'boards' else maps)
        mean = (maps[0][..., :3] ** 2.2).mean((0, 1))
        means.append(name + ' ' + ' '.join(f'{v:.4f}' for v in mean))
        for px, tail in zip(maps, ('', '_bumps', '_gloss')):
            write(px, PHOTO / (name + tail + '.jpg'))
    (PHOTO / 'means.txt').write_text('\n'.join(means) + '\n')


def solid_rock(o):
    """У скана есть только лицевая корка. Делает из неё целую скалу без дыр: спина, подножие, одна сплошная поверхность."""
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.002)
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=12)
    deep = max(v.co.y for v in bm.verts) + 0.5
    edge = [(e.verts[0], e.verts[1]) for e in bm.edges if e.is_boundary]
    front = list(bm.faces)
    twin = {v: bm.verts.new((v.co.x, 2 * deep - v.co.y * 0.8, v.co.z)) for v in list(bm.verts)}
    for f in front:
        bm.faces.new([twin[v] for v in reversed(f.verts)])
    for a, b in edge:
        bm.faces.new((a, b, twin[b], twin[a]))
    bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=16, radius=1,
                              matrix=Matrix.Translation((0.4, deep, 0)) @ Matrix.Diagonal((9.6, 6.2, 2.6, 1)))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data)
    bm.free()
    o.data.materials.clear()
    for uv in list(o.data.uv_layers):
        o.data.uv_layers.remove(uv)
    mod = o.modifiers.new('whole', 'REMESH')
    mod.mode, mod.voxel_size, mod.use_smooth_shade = 'VOXEL', 0.13, True
    for size, strength in ((2.6, 1.1), (0.9, 0.35)):
        noise = bpy.data.textures.new('noise', 'CLOUDS')
        noise.noise_scale = size
        mod = o.modifiers.new('rough', 'DISPLACE')
        mod.texture, mod.strength, mod.mid_level = noise, strength, 0.5
    for m in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=m.name)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    print('ROCK open edges', sum(e.is_boundary for e in bm.edges))
    bm.free()


def models():
    for name, folder, start, image, keep in MODELS:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=str(FROM / folder / (folder + '.gltf')))
        parts = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.startswith(start)]
        bpy.ops.object.select_all(action='DESELECT')
        for o in parts:
            o.select_set(True)
        bpy.context.view_layer.objects.active = parts[0]
        bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
        bpy.ops.object.transform_apply()
        if len(parts) > 1:
            bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active
        if name == 'Cliff':
            solid_rock(o)
        o.data.calc_loop_triangles()
        total = len(o.data.loop_triangles)
        mod = o.modifiers.new('less', 'DECIMATE')
        mod.ratio = min(1, keep / total)
        bpy.ops.object.modifier_apply(modifier='less')
        # Стоит на земле серединой в нуле.
        co = np.array([v.co for v in o.data.vertices])
        low, high = co.min(0), co.max(0)
        for v in o.data.vertices:
            v.co.x -= (low[0] + high[0]) / 2
            v.co.y -= (low[1] + high[1]) / 2
            v.co.z -= low[2]
        print('THING', name, total, '->', len(o.data.polygons), np.round(high - low, 2))
        bpy.ops.wm.obj_export(filepath=str(THINGS / (name + '.obj')), export_selected_objects=True, export_materials=False,
                              export_triangulated_mesh=True, forward_axis='NEGATIVE_Z', up_axis='Y')
        if name == 'Cliff':
            continue  # рисунок камня кладёт шейдер, по месту
        for kind, tail in (('diff', ''), ('nor_gl', '_bumps'), ('arm', '_gloss')):
            write(read(FROM / folder / 'textures' / f'{image}_{kind}_1k.jpg'), PHOTO / (name + tail + '.jpg'))


PHOTO.mkdir(parents=True, exist_ok=True)
THINGS.mkdir(parents=True, exist_ok=True)
ONLY = [name for name in os.environ.get('ONLY', '').split(',') if name]
surfaces(ONLY)
if not ONLY:
    models()
