"""Builds the people for Unity: one body with many sliders and clothes sewn on it.

The body comes from MakeHuman (MPFB for Blender, assets are CC0). Clothes, hair and hats are ours.
MPFB_PACK is the unpacked folder "makehuman_system_assets", BLENDER_USER_RESOURCES a folder with MPFB inside.
Run: Blender -b --python source/people.py -- <folder for pictures>
"""
import gzip
import hashlib, json, math, os, random, struct, sys
import addon_utils, bmesh, bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

PACK = os.environ['MPFB_PACK']
OUT = sys.argv[sys.argv.index('--') + 1]
addon_utils.enable('bl_ext.user_default.mpfb', default_set=True, persistent=True)
from bl_ext.user_default.mpfb.services import HumanService, TargetService, LocationService  # noqa: E402

for o in list(bpy.data.objects):
    bpy.data.objects.remove(o)

# --- The body and its sliders ------------------------------------------------------------------

MAN = dict(gender=1.0, age=0.6, muscle=0.55, weight=0.5, height=0.5, proportions=0.5, cupsize=0.5, firmness=0.6)
WHITE = dict(asian=0.0, caucasian=1.0, african=0.0)
# A fat person is fat everywhere: arms, legs, neck and face too. A belly alone looks like a swallowed disc.
PLUMP = {'neck/neck-double-incr': .6, 'neck/neck-scale-horiz-incr': .5, 'head/head-fat-incr': .5,
         **{f'{d}/{s}-{b}': k for s in 'lr' for d, b, k in (('arms', 'upperarm-fat-incr', .9), ('arms', 'lowerarm-fat-incr', .5), ('legs', 'upperleg-fat-incr', .9), ('legs', 'lowerleg-fat-incr', .5), ('cheek', 'cheek-volume-incr', .6))}}
# A woman grows mostly in the hips, the thighs and the breast, a man in the belly and the chest.
FAT_WOMAN = dict(PLUMP, **{'head/head-fat-incr': .1, 'neck/neck-double-incr': .35, 'cheek/l-cheek-volume-incr': 0, 'cheek/r-cheek-volume-incr': 0, 'torso/measure-hips-circ-incr': 1.0, 'torso/measure-bust-circ-incr': .25, 'torso/measure-underbust-circ-incr': .5, 'torso/measure-waist-circ-incr': .4, 'stomach/stomach-pregnant-incr': .08, 'stomach/stomach-tone-decr': .3})
# Slider: what changes in the whole body, then files added on top of it. MakeHuman alone makes a fat man only 2 cm fatter.
MACRO = {
    'thin': (dict(weight=0.0, muscle=0.35), {'torso/measure-waist-circ-decr': .5, 'neck/neck-scale-horiz-decr': .5}),
    'fat': (dict(weight=1.0), dict(PLUMP, **{'stomach/stomach-pregnant-incr': .32, 'stomach/stomach-tone-decr': .5, 'torso/measure-waist-circ-incr': .6, 'torso/measure-underbust-circ-incr': .7, 'torso/measure-bust-circ-incr': .5, 'torso/measure-hips-circ-incr': .5})),
    'strong': (dict(muscle=1.0, weight=0.58), {'torso/torso-muscle-dorsi-incr': .5}),
    'old': (dict(age=1.0, muscle=0.42), {'head/head-age-incr': .7, 'neck/neck-double-incr': .35, 'mouth/mouth-angles-down': .35, 'nose/nose-volume-incr': .35, 'nose/nose-point-down': .3,
                                            **{f'{a}/{s}-{b}': k for s in 'lr' for a, b, k in (('eyes', 'eye-bag-incr', .8), ('eyes', 'eye-eyefold-down', .45), ('eyes', 'eye-corner2-down', .4), ('cheek', 'cheek-volume-decr', .6), ('cheek', 'cheek-trans-down', .4), ('ears', 'ear-scale-incr', .35), ('ears', 'ear-lobe-incr', .6))}}), 'young': (dict(age=0.5), {}), 'woman': (dict(gender=0.0), {}),
    'african': (dict(race=dict(asian=0.0, caucasian=0.0, african=1.0)), {}), 'asian': (dict(race=dict(asian=1.0, caucasian=0.0, african=0.0)), {}),
}
# Slider: files that move together. A minus weight turns it the other way.
FACE = {
    'nose_wide': ['nose/nose-scale-horiz-incr'], 'nose_long': ['nose/nose-scale-vert-incr'], 'nose_deep': ['nose/nose-scale-depth-incr'],
    'nose_hump': ['nose/nose-hump-incr'], 'nostrils': ['nose/nose-nostrils-width-incr'],
    'jaw_wide': ['chin/chin-width-incr', 'chin/chin-bones-incr'], 'chin_long': ['chin/chin-height-incr'], 'chin_out': ['chin/chin-prominent-incr'],
    'cheekbones': ['cheek/l-cheek-bones-incr', 'cheek/r-cheek-bones-incr'], 'cheeks': ['cheek/l-cheek-volume-incr', 'cheek/r-cheek-volume-incr'],
    'eyes_big': ['eyes/l-eye-scale-incr', 'eyes/r-eye-scale-incr'], 'eye_bags': ['eyes/l-eye-bag-incr', 'eyes/r-eye-bag-incr'],
    'smile': ['mouth/mouth-angles-up'], 'mouth_wide': ['mouth/mouth-scale-horiz-incr'], 'lips': ['mouth/mouth-scale-vert-incr'],
    'head_square': ['head/head-square'], 'head_round': ['head/head-round'], 'head_long': ['head/head-rectangular'], 'head_fat': ['head/head-fat-incr'],
    'brow': ['forehead/forehead-nubian-incr'],
}


targets = LocationService.get_mpfb_data('targets')


def human(change, extra):
    d = dict(MAN, race=WHITE)
    d.update(change)
    b = HumanService.create_human(macro_detail_dict=d, feet_on_ground=False)
    for f, k in extra.items():
        TargetService.load_target(b, os.path.join(targets, f + '.target.gz'), weight=k)
    return b


def points(mesh_data):
    a = np.empty(len(mesh_data) * 3)
    mesh_data.foreach_get('co', a)
    return a.reshape(-1, 3)


def mixed(b):
    keys = b.data.shape_keys.key_blocks
    base = points(keys[0].data)
    return base + sum(((points(k.data) - base) * k.value for k in keys[1:]), np.zeros_like(base))


base = human({}, {})
RAW = {'': mixed(base)}  # every slider at full weight, still in the MakeHuman pose
for name, (change, extra) in MACRO.items():
    b = human(change, extra)
    RAW[name] = mixed(b)
    bpy.data.objects.remove(b)
# The fat of a woman has the small breast of MakeHuman: the size of the breast is a slider of its own, thin and fat women roll it alike.
slim = human(dict(gender=0.0), {})
for name, b in (('fat_woman', human(dict(gender=0.0, weight=1.0, cupsize=0.3), FAT_WOMAN)), ('bust_big', human(dict(gender=0.0, cupsize=1.0, firmness=0.45), {})), ('bust_small', human(dict(gender=0.0, cupsize=0.0), {}))):
    RAW[name] = RAW[''] + mixed(b) - mixed(slim)
    bpy.data.objects.remove(b)
bpy.data.objects.remove(slim)
zero = points(base.data.shape_keys.key_blocks[0].data)
for name, files in FACE.items():
    d = np.zeros_like(zero)
    for f in files:
        TargetService.load_target(base, os.path.join(targets, f + '.target.gz'), weight=1.0, name='tmp')
        k = base.data.shape_keys.key_blocks[-1]
        d += points(k.data) - zero
        base.shape_key_remove(k)
    RAW[name] = RAW[''] + d

group = {}
for v in base.data.vertices:
    for g in v.groups:
        if g.weight > 0:
            group.setdefault(base.vertex_groups[g.group].name, []).append(v.index)
group = {k: np.array(v) for k, v in group.items()}
HumanService.add_builtin_rig(base, 'game_engine')

# --- From the MakeHuman bones to our joints ----------------------------------------------------

JOINTS = ['Hips', 'Torso', 'Head', 'ArmL', 'ForeL', 'HandL', 'ArmR', 'ForeR', 'HandR', 'LegL', 'ShinL', 'LegR', 'ShinR']
J = {n: i for i, n in enumerate(JOINTS)}
MAP = {'Root': {'Hips': 1}, 'pelvis': {'Hips': 1}, 'spine_01': {'Hips': .5, 'Torso': .5}, 'spine_02': {'Torso': 1}, 'spine_03': {'Torso': 1}, 'neck_01': {'Torso': .5, 'Head': .5}, 'head': {'Head': 1}}
# The bones of the game. The cloth is cut and sewn by the simple JOINTS above, but moves with these.
SIDE = ['Collar', 'ArmMid', 'Arm', 'ForeMid', 'Fore', 'Twist', 'Hand', 'Fingers', 'Tips', 'Thumb', 'LegMid', 'Leg', 'ShinMid', 'Shin', 'Foot', 'Toes']
BONES = ['Hips', 'Torso', 'Chest', 'Neck', 'Head'] + [n + S for S in 'LR' for n in SIDE]
B = {n: i for i, n in enumerate(BONES)}
MOVES = {'Root': {'Hips': 1}, 'pelvis': {'Hips': 1}, 'spine_01': {'Hips': .5, 'Torso': .5}, 'spine_02': {'Torso': 1}, 'spine_03': {'Chest': 1}, 'neck_01': {'Neck': 1}, 'head': {'Head': 1}}
for s in 'lr':
    S = s.upper()
    MOVES.update({f'{a}_{s}': {b + S: 1} for a, b in (('clavicle', 'Collar'), ('upperarm', 'Arm'), ('lowerarm', 'Fore'), ('hand', 'Hand'), ('thumb_01', 'Hand'), ('thumb_02', 'Thumb'), ('thumb_03', 'Thumb'), ('thigh', 'Leg'), ('calf', 'Shin'), ('foot', 'Foot'), ('ball', 'Toes'))})
    MOVES.update({f'{a}_0{i}_{s}': {('Fingers' if i == 1 else 'Tips') + S: 1} for a in ('index', 'middle', 'ring', 'pinky') for i in (1, 2, 3)})
    MAP.update({f'clavicle_{s}': {'Torso': .75, 'Arm' + S: .25}, f'upperarm_{s}': {'Arm' + S: 1}, f'lowerarm_{s}': {'Fore' + S: 1}, f'hand_{s}': {'Hand' + S: 1},
                f'thigh_{s}': {'Leg' + S: 1}, f'calf_{s}': {'Shin' + S: 1}, f'foot_{s}': {'Shin' + S: 1}, f'ball_{s}': {'Shin' + S: 1}})
    for f in ('index', 'middle', 'ring', 'pinky', 'thumb'):
        for i in (1, 2, 3):
            MAP[f'{f}_0{i}_{s}'] = {'Hand' + S: 1}
N = len(zero)
W, V = np.zeros((N, len(JOINTS))), np.zeros((N, len(BONES)))
fine = {}  # weights of the original bones, to bend the arms and the fingers
names = {g.index: g.name for g in base.vertex_groups}
for v in base.data.vertices:
    for g in v.groups:
        n = names[g.group]
        if n in MAP and g.weight > 0:
            fine.setdefault(n, np.zeros(N))[v.index] = g.weight
            for j, k in MAP[n].items():
                W[v.index, J[j]] += k * g.weight
            for j, k in MOVES[n].items():
                V[v.index, B[j]] += k * g.weight
V /= np.maximum(V.sum(1, keepdims=True), 1e-9)
W /= np.maximum(W.sum(1, keepdims=True), 1e-9)

# --- Arms a little out, legs straight, fingers a little bent -----------------------------------

REST_ARM, REST_FORE, REST_LEG, REST_SHIN = (.24, 0, -1), (.2, -.1, -1), (.05, 0, -1), (.03, .02, -1)  # left side, the right one is a mirror


def cube(p, name):
    return p[group['joint-' + name]].mean(0)


def turn(a, b):
    """Rotation matrix that takes direction a to direction b."""
    return np.array(Vector(a).rotation_difference(Vector(b)).to_matrix())


def spin(axis, deg):
    from mathutils import Matrix
    return np.array(Matrix.Rotation(math.radians(deg), 3, Vector(axis)))


class Move:
    def __init__(self, r, at, before=None):
        self.r, self.t = r, at - r @ at
        if before:
            self.r, self.t = self.r @ before.r, self.r @ before.t + self.t

    def __call__(self, p):
        return p @ self.r.T + self.t


def relax(p):
    """How every fine bone moves from the MakeHuman pose to our rest pose."""
    m = {}
    for s in 'lr':
        sh, el, wr = cube(p, s + '-shoulder'), cube(p, s + '-elbow'), cube(p, s + '-hand')
        side = 1 if s == 'l' else -1
        arm = Move(turn(el - sh, (side * REST_ARM[0], *REST_ARM[1:])), sh)
        el2, wr2 = arm(el), arm(wr)
        fore = Move(turn(wr2 - el2, (side * REST_FORE[0], *REST_FORE[1:])), el2, arm)
        m[f'clavicle_{s}'] = Move(spin((0, 1, 0), side * 3), cube(p, s + '-clavicle'))
        m[f'upperarm_{s}'], m[f'lowerarm_{s}'], m[f'hand_{s}'] = arm, fore, fore
        idx, pin = cube(p, s + '-finger-2-1'), cube(p, s + '-finger-5-1')
        palm = np.cross(idx - wr, pin - wr) * side
        for f, n in (('index', 2), ('middle', 3), ('ring', 4), ('pinky', 5)):
            a = cube(p, f'{s}-finger-{n}-1')
            axis = np.cross(palm, cube(p, f"{s}-finger-{n}-4") - a)
            last = fore
            bends = [Move(spin(axis, deg), cube(p, f'{s}-finger-{n}-{i + 1}')) for i, deg in enumerate((16 + n * 2, 26, 18))]
            for i, q in enumerate(bends):
                step = Move.__new__(Move)
                step.r, step.t = last.r @ q.r, last.r @ q.t + last.t
                m[f'{f}_0{i + 1}_{s}'] = last = step
        for i in (1, 2, 3):
            m[f'thumb_0{i}_{s}'] = fore
        hip, knee, ankle = cube(p, s + '-upper-leg'), cube(p, s + '-knee'), cube(p, s + '-ankle')
        leg = Move(turn(knee - hip, (side * REST_LEG[0], *REST_LEG[1:])), hip)
        shin = Move(turn(leg(ankle) - leg(knee), (side * REST_SHIN[0], *REST_SHIN[1:])), leg(knee), leg)
        foot = Move(np.eye(3), leg(knee))
        foot.t = shin(ankle) - ankle
        m[f'thigh_{s}'], m[f'calf_{s}'], m[f'foot_{s}'], m[f'ball_{s}'] = leg, shin, foot, foot
    return m


START = {'shoulder': 'upperarm', 'elbow': 'lowerarm', 'hand': 'hand', 'upper-leg': 'thigh', 'knee': 'calf', 'ankle': 'foot', 'foot-1': 'foot', 'clavicle': 'clavicle',
         **{f'finger-{n}-{i}': b for n, f in ((2, 'index'), (3, 'middle'), (4, 'ring'), (5, 'pinky')) for i, b in ((1, 'hand'), (2, f + '_01'))}}
bodyset = np.zeros(N, bool)
bodyset[group['body']] = True


def rest(p0):
    moves = relax(p0)
    r, t, total = np.zeros((N, 3, 3)), np.zeros((N, 3)), np.zeros(N)
    for n, w in fine.items():
        q = moves.get(n)
        r += w[:, None, None] * (q.r if q else np.eye(3))
        t += w[:, None] * (q.t if q else np.zeros(3))
        total += w
    bad = total < 1e-6
    r[bad], total[bad] = np.eye(3), 1
    r, t = r / total[:, None, None], t / total[:, None]
    for s in 'lr':  # the joint cubes have no weights: they go with the bone they start
        for c, bone in START.items():
            i, q = group[f'joint-{s}-{c}'], moves[f'{bone}_{s}']
            r[i], t[i] = q.r, q.t
    return np.einsum('nij,nj->ni', r, p0) + t


SOLE = 0.024
P = rest(RAW[''])
SIZE = 0.956 / (cube(P, 'l-upper-leg')[2] - P[bodyset, 2].min())  # the yard is built for men whose legs start at 0.98


def stand(p):
    return (p - (0, 0, p[bodyset, 2].min())) * SIZE + (0, 0, SOLE)


P = stand(P)
D = {k: stand(rest(v)) - P for k, v in RAW.items() if k}


def joints(p):
    hip = (cube(p, 'l-upper-leg') + cube(p, 'r-upper-leg')) / 2 + (0, 0, .04)
    out = {'Hips': hip, 'Torso': hip, 'Head': cube(p, 'head')}
    for s in 'lr':
        S = s.upper()
        for n, c in (('Arm', 'shoulder'), ('Fore', 'elbow'), ('Hand', 'hand'), ('Leg', 'upper-leg'), ('Shin', 'knee')):
            out[n + S] = cube(p, f'{s}-{c}')
    return np.array([out[n] for n in JOINTS])


def bones(p):
    j = dict(zip(JOINTS, joints(p)))
    out = {'Hips': j['Hips'], 'Torso': cube(p, 'spine-3'), 'Chest': cube(p, 'spine-2'), 'Neck': cube(p, 'neck'), 'Head': j['Head']}
    for s in 'lr':
        S = s.upper()
        knuckles = [np.mean([cube(p, f'{s}-finger-{n}-{i}') for n in (2, 3, 4, 5)], axis=0) for i in (1, 2)]
        out.update({'Collar' + S: cube(p, s + '-clavicle'), 'Fingers' + S: knuckles[0], 'Tips' + S: knuckles[1], 'Thumb' + S: cube(p, s + '-finger-1-2'), 'Foot' + S: cube(p, s + '-ankle'), 'Toes' + S: cube(p, s + '-foot-1')})
        for n in ('Arm', 'Fore', 'Hand', 'Leg', 'Shin'):
            out[n + S] = j[n + S]
        for n in ('Arm', 'Fore', 'Leg', 'Shin'):
            out[n + 'Mid' + S] = j[n + S]
        out['Twist' + S] = j['Fore' + S]
    return np.array([out[n] for n in BONES])


J0 = joints(P)
B0 = bones(P)
DB = {k: bones(P + v) - B0 for k, v in D.items()}


def between(parents, child, middle):
    """Where two bones pull one place a third one, turned half way, takes over: the bend stays round."""
    q = [B[n] for n in parents]
    a, c = V[:, q].sum(1), V[:, B[child]].copy()
    t = c / np.maximum(a + c, 1e-9)
    V[:, B[middle]] += (a + c) * (1 - np.abs(2 * t - 1))
    V[:, q] *= (np.maximum(0, 1 - 2 * t) / np.maximum(1 - t, 1e-6))[:, None]
    V[:, B[child]] = (a + c) * np.maximum(0, 2 * t - 1)


for S in 'LR':
    a, b = B0[B['Fore' + S]], B0[B['Hand' + S]]
    along = np.clip((P - a) @ (b - a) / ((b - a) @ (b - a)), 0, 1)
    k = np.clip((along - .2) / .75, 0, 1) * V[:, B['Fore' + S]]
    between(['Arm' + S], 'Fore' + S, 'ForeMid' + S)
    k = np.minimum(k, V[:, B['Fore' + S]])
    V[:, B['Twist' + S]] += k
    V[:, B['Fore' + S]] -= k
    between(['Chest', 'Collar' + S, 'Torso', 'Neck'], 'Arm' + S, 'ArmMid' + S)
    between(['Leg' + S], 'Shin' + S, 'ShinMid' + S)
    between(['Hips', 'Torso'], 'Leg' + S, 'LegMid' + S)
DJ = {k: joints(P + v) - J0 for k, v in D.items()}
print('PEOPLE size', round(SIZE, 3), 'height', round(P[bodyset, 2].max(), 3), {k: round(float(np.abs(v).max()), 3) for k, v in D.items()})
print('PEOPLE joints', dict(zip(JOINTS, J0.round(3).tolist())))
faces = [tuple(f.vertices) for f in base.data.polygons]
face_uv = [[tuple(base.data.uv_layers[0].data[i].uv) for i in f.loop_indices] for f in base.data.polygons]
bpy.data.objects.remove(base)
bodyfaces = [i for i, f in enumerate(faces) if bodyset[list(f)].all()]

# --- Sewing ------------------------------------------------------------------------------------

scene = bpy.context.scene
tights = [faces[i] for i, f in enumerate(faces) if np.isin(list(f), group['helper-tights']).all()]
tris = np.array([t for f in tights for t in ((f[0], f[1], f[2]), (f[0], f[2], f[3])) if len(f) == 4])
skin_tree = BVHTree.FromPolygons(P.tolist(), tris.tolist())


def on_skin(p):
    """Nearest triangle of the body under every point and the place inside it."""
    idx, bar = np.empty((len(p), 3), int), np.empty((len(p), 3))
    for i, q in enumerate(p):
        hit, _, t, _ = skin_tree.find_nearest(Vector(q))
        a, b, c = P[tris[t]]
        v0, v1, v2 = b - a, c - a, np.array(hit) - a
        d00, d01, d11, d20, d21 = v0 @ v0, v0 @ v1, v1 @ v1, v2 @ v0, v2 @ v1
        den = max(d00 * d11 - d01 * d01, 1e-12)
        v, w = (d11 * d20 - d01 * d21) / den, (d00 * d21 - d01 * d20) / den
        idx[i], bar[i] = tris[t], np.clip((1 - v - w, v, w), 0, 1)
    return idx, bar / bar.sum(1, keepdims=True)


def pick(values, at):
    return np.einsum('ij,ij...->i...', at[1], values[at[0]])


def smooth(a, b, x):
    k = np.clip((x - a) / (b - a), 0, 1)
    return k * k * (3 - 2 * k)


SEWN = {}  # from which place of the body every point of the clothes was cut


def cloth_mesh(name, keep, inflate, level=1, plan=None):
    """A piece of the body suit: keep(centre of a face, main joint), then pushed out by inflate(points, main joint)."""
    main = W.argmax(1)
    fs = [f for f in tights if keep(P[list(f)].mean(0), JOINTS[np.bincount(main[list(f)]).argmax()])]
    used = sorted({i for f in fs for i in f})
    new = {v: i for i, v in enumerate(used)}
    me = bpy.data.meshes.new(name)
    me.from_pydata(P[used].tolist(), [], [[new[i] for i in f] for f in fs])
    bm = bmesh.new()
    bm.from_mesh(me)
    if plan:
        plan(bm)
    for _ in range(2):
        bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if not v.is_boundary], factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    for _ in range(4):
        rim = {v: [e.other_vert(v).co.copy() for e in v.link_edges if e.is_boundary] for v in bm.verts if v.is_boundary}
        for v, near in rim.items():
            if len(near) == 2 and abs((near[0] - v.co).normalized().dot((near[1] - v.co).normalized())) > .3:
                v.co = v.co * .5 + (near[0] + near[1]) * .25
    bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=2 ** level - 1, use_grid_fill=True, smooth=1.0)
    bm.normal_update()
    bm.to_mesh(me)
    n = np.array([v.normal for v in bm.verts])
    bm.free()
    p = get(me)
    SEWN[name] = on_skin(p)
    joint = pick(W, SEWN[name]).argmax(1)
    put(me, p + n * inflate(p, joint)[:, None])
    return add(name, me)


def get(me):
    a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get('co', a)
    return a.reshape(-1, 3)


def put(me, p):
    me.vertices.foreach_set('co', np.asarray(p, float).ravel())
    me.update()


def add(name, me):
    o = bpy.data.objects.new(name, me)
    scene.collection.objects.link(o)
    return o


def cut(bm, at, normal, which=lambda c: True):
    """Cuts away what lies past the plane, only among the chosen faces."""
    fs = [f for f in bm.faces if which(f.calc_center_median())]
    geom = fs + list({e for f in fs for e in f.edges}) + list({v for f in fs for v in f.verts})
    bmesh.ops.bisect_plane(bm, geom=geom, plane_co=at, plane_no=normal, dist=1e-5)
    gone = [f for f in bm.faces if which(f.calc_center_median()) and (f.calc_center_median() - Vector(at)).dot(Vector(normal)) > 0]
    bmesh.ops.delete(bm, geom=gone, context='FACES')


def wall(o, gap=.004):
    m = o.modifiers.new('wall', 'COLLISION')
    o.collision.thickness_outer = gap
    o.collision.cloth_friction = 12
    return m


def drape(o, pin, frames=30, grow=0.0, stiff=1.0, bend=.5, gravity=1.0):
    """Lets the cloth fall and fold. pin: 0 is free, 1 stays where it was sewn."""
    key = hashlib.md5(repr((get(o.data).round(5).tolist(), np.round(pin, 4).tolist(), frames, grow, stiff, bend, gravity, [(w.name, round(w.collision.thickness_outer, 4), get(w.data).round(5).sum(0).tolist()) for w in scene.objects if w.modifiers.get('wall')])).encode()).hexdigest()
    saved = os.path.join(OUT, f'cloth_{key}.npy')
    if os.path.exists(saved):
        put(o.data, np.load(saved))
        return o
    vg = o.vertex_groups.new(name='pin')
    for i, w in enumerate(pin):
        if w > 0:
            vg.add([i], float(w), 'REPLACE')
    m = o.modifiers.new('cloth', 'CLOTH')
    c = m.settings
    c.quality, c.mass, c.air_damping = 8, .3, 4
    c.tension_stiffness = c.compression_stiffness = 12 * stiff
    c.shear_stiffness, c.bending_stiffness = 6 * stiff, bend
    c.vertex_group_mass, c.pin_stiffness = 'pin', 1
    c.shrink_min = -grow
    c.effector_weights.gravity = gravity
    m.collision_settings.distance_min, m.collision_settings.collision_quality = .004, 4
    m.collision_settings.use_self_collision, m.collision_settings.self_distance_min = True, .003
    m.point_cache.frame_start, m.point_cache.frame_end = 1, frames
    scene.frame_start, scene.frame_end = 1, frames
    for f in range(1, frames + 1):
        scene.frame_set(f)
    dg = bpy.context.evaluated_depsgraph_get()
    p = get(o.evaluated_get(dg).data)
    o.modifiers.remove(m)
    scene.frame_set(1)
    np.save(saved, p)
    put(o.data, p)
    return o


# The body is a wall for the first layer.
bme = bpy.data.meshes.new('body')
bme.from_pydata(P.tolist(), [], [faces[i] for i in bodyfaces])
BODY = add('body', bme)
wall(BODY, .003)
WAIST = float(J0[J['Hips'], 2])
LEG, ARM = ('LegL', 'LegR', 'ShinL', 'ShinR'), ('ArmL', 'ArmR', 'ForeL', 'ForeR', 'HandL', 'HandR')
wrist = {s: (J0[J['Hand' + s]], (J0[J['Hand' + s]] - J0[J['Fore' + s]]) / np.linalg.norm(J0[J['Hand' + s]] - J0[J['Fore' + s]])) for s in 'LR'}


def is_arm(c):
    return pick(W, on_skin([tuple(c)]))[0][[J[a] for a in ARM]].sum() > .5


def sleeves(bm, back=0.0):
    for s, (at, d) in wrist.items():
        cut(bm, at - d * back, d, lambda c: abs(c.x) > .2 and c.x * at[0] > 0 and is_arm(c))


def group_of(j, names):
    return np.isin(j, [J[n] for n in names])


def make_trousers():
    def plan(bm):
        cut(bm, (0, 0, WAIST + .055), (0, 0, 1))
        cut(bm, (0, 0, .24), (0, 0, -1))
    o = cloth_mesh('trousers', lambda c, j: j not in ARM and c[2] < WAIST + .14, lambda p, j: .012 + .012 * smooth(WAIST, WAIST - .2, p[:, 2]) + .006 * smooth(.7, .45, p[:, 2]) - .016 * smooth(.46, .36, p[:, 2]), 1, plan)
    z = get(o.data)[:, 2]
    return drape(o, np.maximum(smooth(WAIST - .06, WAIST, z), smooth(.45, .39, z)), frames=26, grow=.09, bend=.25)


def make_shirt():
    def plan(bm):
        cut(bm, (0, 0, WAIST + .02), (0, 0, -1), lambda c: not is_arm(c))
        cut(bm, (0, 0, 1.562), (0, 0, 1))
        sleeves(bm)
    o = cloth_mesh('shirt', lambda c, j: j not in LEG and c[2] > WAIST - .1 or j in ARM, lambda p, j: .016 - .012 * smooth(WAIST + .07, WAIST + .03, p[:, 2]) * (np.abs(p[:, 0]) < .2), 1, plan)
    p = get(o.data)
    pin = np.maximum(smooth(WAIST + .07, WAIST + .03, p[:, 2]) * (np.abs(p[:, 0]) < .2), smooth(1.5, 1.54, p[:, 2]))
    for s, (at, d) in wrist.items():
        pin = np.maximum(pin, (((p - at) @ d) > -.03) * (p[:, 0] * at[0] > 0) * (np.abs(p[:, 0]) > .22))
    return drape(o, pin, grow=.07)


def make_vest():
    """The hired men's leather vest, open in front. Thick leather does not fold, it only lies on the shirt."""
    def plan(bm):
        cut(bm, (0, 0, WAIST + .0), (0, 0, -1), lambda c: not is_arm(c))
        cut(bm, (0, 0, 1.545), (0, .1, 1), lambda c: abs(c.x) < .25)
        for s in (-1, 1):
            cut(bm, (s * .172, 0, 1.45), (s, 0, .1), lambda c: c.x * s > 0)
            cut(bm, (s * .035, 0, 1.12), (-s, 0, .13), lambda c: c.x * s > 0 and c.y < -.02)
    o = cloth_mesh('vest', lambda c, j: j not in LEG and c[2] > WAIST - .1 and abs(c[0]) < .3 and not (j in ARM and c[2] < 1.37), lambda p, j: np.full(len(p), .026), 1, plan)
    lie_on(o, SHIRT, .008)
    return o


def make_plates():
    """The upgrade of strength: thick leather on the shoulders and on the chest, it repeats the vest and lies on it."""
    out = []
    for name, low, high in (('yoke', 1.4, 1.53), ('plates', 1.16, 1.33)):
        def plan(bm):
            cut(bm, (0, 0, low), (0, 0, -1), lambda c: not is_arm(c))
            cut(bm, (0, 0, high), (0, .1, 1), lambda c: abs(c.x) < .25)
            for s in (-1, 1):
                cut(bm, (s * (.16 if low > 1.3 else .15), 0, 1.45), (s, 0, .1), lambda c: c.x * s > 0)
                cut(bm, (s * .06, 0, 1.12), (-s, 0, .13), lambda c: c.x * s > 0 and (c.y < -.02 or low < 1.3))
        front = low < 1.3
        o = cloth_mesh(name, lambda c, j: j not in LEG and low - .1 < c[2] < high + .1 and abs(c[0]) < .3 and not (j in ARM and c[2] < 1.37) and not (front and c[1] > -.03), lambda p, j: np.full(len(p), .034), 1, plan)
        lie_on(o, VEST, .006)
        out.append(o)
    return out


def lie_on(o, under, gap, times=6):
    """Pushes a stiff thing out of what is worn below it and evens it."""
    t, me = tree(under), o.data
    near = [[] for _ in me.vertices]
    edge = np.zeros(len(near), bool)
    count = {}
    for f in me.polygons:
        for a, b in f.edge_keys:
            count[a, b] = count.get((a, b), 0) + 1
    for (a, b), n in count.items():
        near[a].append(b)
        near[b].append(a)
        if n == 1:
            edge[a] = edge[b] = True
    for k in range(times):
        p = get(me)
        if k:
            q = np.array([p[n].mean(0) for n in near])
            p[~edge] = (p[~edge] + q[~edge]) / 2
        for i in range(len(p)):
            hit, nn, _, d = t.find_nearest(Vector(p[i]))
            away = (Vector(p[i]) - hit).dot(nn)
            if away < gap:
                p[i] = np.array(hit + nn * gap)
        put(me, p)
    p = get(me)  # the cut line stays even
    rim = {i: [j for j in near[i] if edge[j] and count.get((min(i, j), max(i, j))) == 1] for i in np.where(edge)[0]}
    for _ in range(6):
        q = p.copy()
        for i, n in rim.items():
            if len(n) == 2:
                q[i] = p[i] / 2 + (p[n[0]] + p[n[1]]) / 4
        p = q
    put(me, p)


COAT_HEM = .56


def make_coat():
    """The owner's long coat: buttoned on the chest, open below the belt, open at the neck."""
    top = WAIST + .06
    def plan(bm):
        cut(bm, (0, 0, top), (0, 0, -1), lambda c: not is_arm(c))
        sleeves(bm, -.012)
        for s in (-1, 1):
            cut(bm, (0, 0, 1.33), (-s * .24, 0, .1), lambda c: c.x * s > 0 and c.y < -.03 and abs(c.x) < .14 and c.z > 1.3)
        cut(bm, (0, 0, 1.56), (0, .1, 1), lambda c: abs(c.x) < .2)
        ring = [e for e in bm.edges if e.is_boundary and all(abs(v.co.z - top) < .01 and abs(v.co.x) < .2 for v in e.verts)]
        centre = J0[J['Hips']]
        steps = 7
        for i in range(1, steps + 1):
            out = bmesh.ops.extrude_edge_only(bm, edges=ring)['geom']
            ring = [e for e in out if isinstance(e, bmesh.types.BMEdge)]
            k0, k1 = (i - 1) / steps, i / steps
            wide = (1 + .5 * k1 ** .8) / (1 + .5 * k0 ** .8)
            for v in {v for e in ring for v in e.verts}:
                v.co.x, v.co.y = v.co.x * wide, (v.co.y - centre[1]) * wide + centre[1]
                v.co.z = top + (COAT_HEM - top) * k1
        slit = [e for e in bm.edges if all(abs(v.co.x) < 2e-3 and v.co.y < 0 and v.co.z < top + .001 for v in e.verts)]
        bmesh.ops.split_edges(bm, edges=slit)
    o = cloth_mesh('coat', lambda c, j: j not in LEG and c[2] > WAIST - .06 or j in ARM, lambda p, j: .026 + 0 * p[:, 2], 1, plan)
    p = get(o.data)
    pin = np.maximum(smooth(1.4, 1.46, p[:, 2]) * (np.abs(p[:, 0]) < .19), .25 * smooth(WAIST + .02, WAIST + .07, p[:, 2]) * (np.abs(p[:, 0]) < .2))
    pin = np.maximum(pin, (np.abs(p[:, 0]) < .1) * (p[:, 1] < 0) * smooth(WAIST, WAIST + .06, p[:, 2]))
    for s, (at, d) in wrist.items():
        pin = np.maximum(pin, (((p - at) @ d) > -.02) * (p[:, 0] * at[0] > 0) * (np.abs(p[:, 0]) > .22))
    return drape(o, pin, frames=34, grow=.045, stiff=2, bend=2.5)


def loose(name, verts, quads):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(map(float, v)) for v in verts], [], quads)
    return add(name, me)


def joined(name, parts):
    v, f = [], []
    for pv, pf in parts:
        n = len(v)
        v += [tuple(q) for q in pv]
        f += [tuple(i + n for i in q) for q in pf]
    return loose(name, v, f)


def net(rows, closed=False):
    """Points in rows and columns become a sheet of quads."""
    r, c = len(rows), len(rows[0])
    return [p for row in rows for p in row], [(i * c + j, i * c + (j + 1) % c, (i + 1) * c + (j + 1) % c, (i + 1) * c + j) for i in range(r - 1) for j in range(c if closed else c - 1)]


def tree(*objects):
    v, f = [], []
    for o in objects:
        n = len(v)
        v += [tuple(q) for q in get(o.data)]
        f += [tuple(i + n for i in q.vertices) for q in o.data.polygons]
    return BVHTree.FromPolygons(v, f)


def hull2(pts):
    pts = sorted(map(tuple, pts))
    def half(ps):
        h = []
        for p in ps:
            while len(h) > 1 and (h[-1][0] - h[-2][0]) * (p[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (p[0] - h[-2][0]) <= 0:
                h.pop()
            h.append(p)
        return h[:-1]
    return np.array(half(pts) + half(pts[::-1]))


def make_boots():
    def plan(bm):
        cut(bm, (0, -.0, .39), (0, .12, 1))
    o = cloth_mesh('boots', lambda c, j: j in ('ShinL', 'ShinR') and c[2] < .5, lambda p, j: .009 + .027 * smooth(.1, .32, p[:, 2]), 1, plan)
    p = get(o.data)
    foot = smooth(.16, .06, p[:, 2])
    toe = p[:, 1].min()
    p[:, 1] -= .02 * foot * smooth(toe + .14, toe, p[:, 1])
    ankle = smooth(.09, .13, p[:, 2]) * smooth(.24, .15, p[:, 2])
    p[:, 1] += .004 * ankle * np.sin(p[:, 2] * 300)  # creases at the ankle
    p[:, 2] = np.maximum(p[:, 2], SOLE - .004)
    put(o.data, p)
    soles = []
    for s in (-1, 1):
        q = p[(p[:, 0] * s > 0) & (p[:, 2] < .05)]
        heel = q[:, 1].max()
        for y0, y1, z0, z1 in ((-1, 1, .013, .026), (heel - .085, 1, 0, .014), (-1, heel - .15, 0, .014)):
            h = hull2(q[(q[:, 1] > y0) & (q[:, 1] < y1)][:, :2])
            h = h.mean(0) + (h - h.mean(0)) * 1.03
            top, low = [(x, y, z1) for x, y in h], [(x, y, z0) for x, y in h]
            v, f = net([low, top], True)
            soles.append((v, f + [tuple(range(len(h)))[::-1], tuple(range(len(h), 2 * len(h)))]))
    return o, joined('soles', soles)


def around(t, z, offset, centre=(0, 0), n=48, start=0, end=360, slope=0.0):
    """Points of a ring pressed on the clothes at one height, angles from the front, plus is his left side."""
    out = []
    for i in range(n + (end - start < 360)):
        a = math.radians(start + (end - start) * i / n)
        d = Vector((math.sin(a), -math.cos(a), 0))
        zz = z(math.degrees(a)) if callable(z) else z
        hit = t.ray_cast(Vector((centre[0], centre[1], zz)) + d * .6, -d, .6)[0]
        q = hit if hit else Vector((centre[0], centre[1], zz)) + d * .12
        out.append(np.array(q + d * offset))
    return np.array(out)


def relaxed_ring(r, times=3):
    for _ in range(times):
        r = (np.roll(r, 1, 0) + 2 * r + np.roll(r, -1, 0)) / 4
    return r


def make_belt():
    t = tree(TROUSERS)
    c = (0, float(J0[0, 1]))
    rows = []
    for z, o in ((-.022, .002), (-.022, .009), (.0, .011), (.022, .009), (.022, .002)):
        rows.append(relaxed_ring(around(t, WAIST + .02 + z, o, c), 4))
    v, f = net(rows, True)
    front = rows[2][0]
    return loose('belt', v, f), box('buckle', front + (0, -.004, 0), (.04, .008, .036))


def box(name, at, size):
    x, y, z = np.array(size) / 2
    v = [np.array(at) + (a, b, c) for a in (-x, x) for b in (-y, y) for c in (-z, z)]
    return loose(name, v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])


def make_lapels():
    """The collar and the lapels are one folded strip along the neck of the coat."""
    t = tree(COAT)
    half = [(.0, -.2, 1.325), (.03, -.2, 1.4), (.062, -.16, 1.47), (.085, -.08, 1.535), (.088, .0, 1.56), (.06, .06, 1.555), (0, .085, 1.55)]
    ring = np.array(half + [(-x, y, z) for x, y, z in half[-2:0:-1]] + half[:1])
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(ring, axis=0), axis=1))]
    n = 60
    line = np.array([[np.interp(k, d, ring[:, i]) for i in range(3)] for k in np.linspace(0, d[-1], n, endpoint=False)])
    line = np.array([np.array(t.find_nearest(Vector(q))[0]) for q in relaxed_ring(line, 2)])
    line = relaxed_ring(line, 2)
    mid = np.array([0, -.03, 1.52])
    rows = [[] for _ in range(6)]
    for i, q in enumerate(line):
        k = min(i, n - i) / (n / 2)  # 0 at the button, 1 at the back of the neck
        out = q - mid
        out[2] = 0 if k > .5 else out[2] * .15
        out /= np.linalg.norm(out)
        w = np.interp(k, (0, .1, .42, .47, .5, .56, 1), (.012, .04, .088, .07, .05, .078, .066))
        rise = np.interp(k, (0, .35, .6, 1), (0, .004, .022, .028))
        for r in range(6):
            x = r / 5
            at = q + out * w * x
            hit, nn, _, _ = t.find_nearest(Vector(at))
            nn = np.array(nn)
            nn *= 1 if nn @ out > -.2 or nn[1] < 0 else -1
            lift = .007 + .012 * math.sin(math.pi * min(1, x * 1.1)) * (k > .05)
            pt = np.array(hit) + nn * lift
            pt[2] += rise * (1 - x) ** 1.5
            rows[r].append(q + (pt - q) * (1 if r else .6) + (0, 0, rise if r == 0 else 0))
    v, f = net(rows, True)
    return loose('lapels', v, f)


def make_front():
    """The edge of the coat on the chest and two rows of buttons."""
    t = tree(COAT)
    zs = np.linspace(WAIST + .05, 1.335, 12)
    rows = []
    for z in zs:
        row = []
        for x, o in ((.0, .001), (.03, .005), (.06, .007), (.072, .007), (.0745, .0)):
            hit = t.ray_cast(Vector((x + .012, -1, z)), Vector((0, 1, 0)))[0]
            row.append((hit.x, hit.y - o, hit.z))
        rows.append(row)
    rows = np.array(rows)
    for _ in range(2):
        rows[1:-1] = (rows[:-2] + 2 * rows[1:-1] + rows[2:]) / 4
    flap = loose('flap', *net(rows.tolist()))
    both, parts = tree(COAT, flap), []
    for z in (1.29, 1.2, 1.11):
        for x in (-.05, .062):
            hit, nn, _, _ = both.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))
            parts.append(stud(np.array(hit), (0, -1, 0), .0125, .006))
    return flap, joined('buttons', parts)


def stud(at, normal, r, h):
    n = Vector(normal).normalized()
    a = n.orthogonal().normalized()
    b = n.cross(a)
    rows = [[np.array(at) + np.array(a * math.cos(q) + b * math.sin(q)) * k * r + np.array(n) * y for q in [i * math.tau / 10 for i in range(10)]] for k, y in ((1, -.002), (.95, h * .6), (.6, h), (.01, h))]
    return net(rows, True)


SHIRT = make_shirt()
wall(SHIRT)
VEST = make_vest()
YOKE, PLATES = make_plates()
SHIRT.modifiers.clear()
TROUSERS = make_trousers()
BOOTS, SOLES = make_boots()
BELT, BUCKLE = make_belt()
wall(TROUSERS)
BODY.collision.thickness_outer = .012
COAT = make_coat()
LAPELS = make_lapels()
FLAP, BUTTONS = make_front()

# --- Head: eyes, hair, beard, scarf, hat ---------------------------------------------------------

rnd = random.Random(7)
fleshtris = np.array([t for i in bodyfaces for f in [faces[i]] for t in ((f[0], f[1], f[2]), (f[0], f[2], f[-1]))])
flesh = BVHTree.FromPolygons(P.tolist(), fleshtris.tolist())
TOP = P[bodyset, 2].max()
HEAD = np.array([0, float(J0[J['Head'], 1]) - .02, TOP - .1])
LIPS = P[group['lips']]
MOUTH = LIPS.mean(0)
EARS = P[group['ears']]
headset = bodyset & (P[:, 2] > 1.5) & (np.abs(P[:, 0]) < .12)
normals = np.zeros((N, 3))
for a, b, c in fleshtris:
    normals[[a, b, c]] += np.cross(P[b] - P[a], P[c] - P[a])
normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-12)
CHIN = P[headset & (np.abs(P[:, 0]) < .01) & (P[:, 1] < MOUTH[1] + .03) & (normals[:, 2] < -.4) & (P[:, 2] < MOUTH[2]), 2].max() - .008


def beard_mask(p):
    x, z = np.abs(p[:, 0]), p[:, 2] - MOUTH[2]
    up = .0165 + .034 * smooth(.034, .072, x)
    k = smooth(up + .005, up - .007, z) * smooth(CHIN - MOUTH[2] - .03, CHIN - MOUTH[2] - .012, z) * smooth(EARS[:, 1].min() + .012, EARS[:, 1].min() + .0, p[:, 1])
    lips = np.min(np.linalg.norm(p[:, None] - LIPS[None, ::4], axis=2), axis=1) if len(p) else np.zeros(0)
    return k * smooth(.0025, .006, lips)


SCALP = np.zeros(N)
SCALP[group['scalp']] = 1
for _ in range(2):  # soft edge of the hair
    soft, cnt = np.zeros(N), np.zeros(N)
    for i in bodyfaces:
        f = list(faces[i])
        soft[f] += SCALP[f].mean()
        cnt[f] += 1
    SCALP = soft / np.maximum(cnt, 1)
BEARD = np.zeros(N)
i = np.where(headset)[0]
BEARD[i] = beard_mask(P[i])
print('PEOPLE head', dict(top=round(float(TOP), 3), mouth=MOUTH.round(3).tolist(), chin=round(float(CHIN), 3), beard=int((BEARD > .5).sum()), ears=EARS.min(0).round(3).tolist()))


def lock(path, normal, width, thick):
    """One lock of hair: a leaf-like strip with a raised middle."""
    path, n = np.array(path), len(path)
    left, mid, right = [], [], []
    for i in range(n):
        d = path[min(i + 1, n - 1)] - path[max(i - 1, 0)]
        side = np.cross(d, normal[i])
        side /= max(np.linalg.norm(side), 1e-9)
        k = i / (n - 1)
        w = width * (.3 + 2.8 * k * (1 - k) if k < .5 else 1.0 - ((k - .5) / .5) ** 2 * .96) / 2
        left.append(path[i] - side * w)
        mid.append(path[i] + normal[i] * thick * (1 - .6 * k))
        right.append(path[i] + side * w)
    return net([left, mid, right])


def flow(root, normal, start, length, steps, lift, fall, wave=0.0):
    """A lock grows from the root, falls down and slides over the head."""
    p, d, phase = np.array(root), np.array(start) / np.linalg.norm(start), rnd.uniform(0, 6)
    path, ns, nn = [p - normal * .002], [normal], np.array(normal)
    for i in range(steps):
        d = d + np.array((0, 0, -1)) * fall
        side = np.cross(d, nn)
        d = d + side * wave * math.sin(phase + i * 1.3)
        d /= np.linalg.norm(d)
        p = p + d * length / steps
        hit, hn, _, dist = flesh.find_nearest(Vector(p))
        hit, hn = np.array(hit), np.array(hn)
        away = (p - hit) @ hn
        k = min(1, (i + 1) / 2)
        high = lift if p[2] < TOP - .08 else min(lift, .006)  # flat under the hat
        if away < high * k:
            p = hit + hn * high * k
        elif away > high * 1.3 and p[2] > MOUTH[2]:
            p = hit + hn * high * 1.3
        if length > .06 and p[2] < TOP - .1:
            p[1] = max(p[1], EARS[:, 1].min() - .006)
        nn = nn * .4 + hn * .6
        nn /= np.linalg.norm(nn)
        path.append(p)
        ns.append(nn)
    return path, ns


def roots(mask, count, low=.35, high=2):
    fs = [(i, float(mask[list(faces[i])].mean())) for i in bodyfaces if headset[list(faces[i])].all()]
    fs = [(i, m) for i, m in fs if low < m < high and np.linalg.norm(EARS - P[list(faces[i])].mean(0), axis=1).min() > .011]
    area = [np.linalg.norm(np.cross(P[faces[i][1]] - P[faces[i][0]], P[faces[i][2]] - P[faces[i][0]])) for i, _ in fs]
    for i, _ in rnd.choices(fs, area, k=count):
        q = np.array([rnd.random() + .05 for _ in faces[i]])
        q /= q.sum()
        n = q @ normals[list(faces[i])]
        yield q @ P[list(faces[i])], n / np.linalg.norm(n)


def make_hair(name, count, long):
    parts = []
    for p, n in [*roots(SCALP, count), *roots(SCALP, count // 4, .08, .7)]:
        back = .55 if long else .9
        d = np.array((p[0] * (3 if long else 9) + rnd.uniform(-.2, .2), back + rnd.uniform(-.2, .2), -.25))
        if long and p[1] < HEAD[1] - .02:  # combed away from the face
            d = np.array((np.sign(p[0]) * 1.1, 1.0, -.15))
        d = d - n * (d @ n) + n * .15
        low = rnd.uniform(1.515, 1.56) if long else 0
        length = max(.05, (p[2] - low) * 1.12) if long else rnd.uniform(.035, .055)
        path, ns = flow(p, n, d, length, 8 if long else 5, rnd.uniform(.003, .013) if long else rnd.uniform(.0012, .0065), .35 if long else .12, .1 if long else .08)
        parts.append(lock(path, ns, rnd.uniform(.008, .015) if long else rnd.uniform(.004, .0075), .0012))
    return joined(name, parts)


def beard_depth(p):
    """How thick the beard is here: nothing at its edge, the most on the chin."""
    p = np.atleast_2d(p)
    x = np.abs(p[:, 0])
    chin = smooth(.06, .012, x) * smooth(MOUTH[2] - .012, MOUTH[2] - .042, p[:, 2])
    lip = smooth(.034, .02, x) * smooth(MOUTH[2] - .002, MOUTH[2] + .006, p[:, 2])
    return beard_mask(p) * (.0035 + .0105 * chin + .003 * lip)


def make_beard_base():
    """The body of the beard. It grows out of the skin, so no edge is seen."""
    at = np.where(headset)[0]
    depth, k = np.zeros(N), np.zeros(N)
    depth[at], k[at] = beard_depth(P[at]), BEARD[at]
    fs = [faces[i] for i in bodyfaces if headset[list(faces[i])].all() and k[list(faces[i])].max() > .08]
    used = sorted({i for f in fs for i in f})
    new = {v: i for i, v in enumerate(used)}
    chin = smooth(.05, .012, np.abs(P[:, 0])) * smooth(MOUTH[2] - .018, MOUTH[2] - .045, P[:, 2]) * k
    p = P + normals * (depth - .0016 * (1 - k))[:, None] + chin[:, None] * np.array((0, -.003, -.02))
    return loose('beard_base', p[used], [[new[i] for i in f] for f in fs])


def make_beard(name, count, size):
    """Many thin locks on top, the left half is a mirror of the right one."""
    parts = []
    for p, n in roots(BEARD, count):
        if p[0] < 0 or len(parts) >= count:
            continue
        x = p[0]
        over = p[2] > MOUTH[2] + .003 and x < .032  # moustache
        cheek = smooth(.028, .062, x)
        depth = float(beard_depth(p)[0])
        d = np.array((1.25 if over else -x * 4, -.2, -.7 if over else -1.0)) + n * (.15 if over else .25)
        length = (.02 if over else .014 + .03 * (1 - cheek)) * size * rnd.uniform(.6, 1.15)
        path, ns = flow(p + n * depth * .5, n, d, length, 5, depth + rnd.uniform(.0006, .0028), .12, .22)
        width = rnd.uniform(.0022, .0042)
        parts.append(lock(path, ns, width, .0014))
        parts.append(lock([q * (-1, 1, 1) for q in path], [q * (-1, 1, 1) for q in ns], width, .0014))
    return joined(name, parts)


def make_whiskers(name, count, where, start, length, more=0.0):
    """A moustache, a goatee, sideburns: locks only in one place, thicker than the beard there."""
    parts = []
    for p, n in roots(BEARD, 60000, .12):
        x = abs(p[0])
        if p[0] < 0 or not where(x, p[2] - MOUTH[2]):
            continue
        if len(parts) >= count:
            break
        d = np.array(start(x, p[2] - MOUTH[2])) + n * .2
        path, ns = flow(p, n, d, length * rnd.uniform(.65, 1.15), 5, .0022 + more * rnd.random() + float(beard_depth(p)[0]) * .7, .1, .15)
        w = rnd.uniform(.0022, .004)
        parts.append(lock(path, ns, w, .0013))
        parts.append(lock([q * (-1, 1, 1) for q in path], [q * (-1, 1, 1) for q in ns], w, .0013))
    print('PEOPLE', name, len(parts))
    return joined(name, parts)


def make_curls(count):
    """Tight curls: every lock is a short spring."""
    parts = []
    for p, n in roots(SCALP, count):
        a = np.cross(n, (rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
        a /= np.linalg.norm(a)
        b, r, turn = np.cross(n, a), rnd.uniform(.006, .0095), rnd.uniform(3.4, 5.2)
        high = 0 if p[2] > TOP - .075 else rnd.uniform(.003, .013)
        path, ns = [], []
        for i in range(6):
            q = i / 5 * turn
            path.append(p + n * (high * min(1, i / 2) + r * .5 * (1 - math.cos(q))) + a * r * math.sin(q) + b * (i - 2) * .0022 + np.array((0, 0, -.0014 * i)))
            ns.append(n * math.cos(q) - a * math.sin(q) if abs(math.cos(q)) > .01 else n)
        parts.append(lock(path, [v / np.linalg.norm(v) for v in ns], rnd.uniform(.008, .012), .003))
    return joined('hair_curly', parts)


KNOT = np.array((0, float(P[SCALP > .5][:, 1].max()) + .012, float(EARS[:, 2].mean()) + .012))


def make_combed(name, count, braid):
    """A woman's hair combed back into a knot or a braid."""
    parts, end = [], KNOT - ((0, .012, 0) if not braid else (0, .014, .02))
    for p, n in [*roots(SCALP, count), *roots(SCALP, count // 2, .2, .7)]:
        if np.linalg.norm(EARS - p, axis=1).min() < .024 and p[1] < EARS[:, 1].mean() and p[2] < EARS[:, 2].max():
            continue  # no lock lies across the ear
        path, ns, q, lift = [p - n * .002], [n], p, rnd.uniform(.003, .009)
        for i in range(8):
            q = q + (end - q) / (8 - i)
            hit, hn, _, _ = flesh.find_nearest(Vector(q))
            hit, hn = np.array(hit), np.array(hn)
            k = lift if q[2] < TOP - .08 else min(lift, .006)
            if (q - hit) @ hn < k or i < 5:
                q = hit + hn * k
            path.append(q)
            ns.append(hn)
        parts.append(lock(path, ns, rnd.uniform(.005, .01), .001))
    def strand(at, out, side, up, long, wide):
        way = [at - up * long * .5 + side * wide * -.3, at - up * long * .2 + out * .006 + side * wide * .1, at + out * .009, at + up * long * .25 + out * .006 - side * wide * .1, at + up * long * .5, at + up * long * .55, at + up * long * .6, at + up * long * .62, at + up * long * .64]
        return lock(way, [out] * 9, wide, .006)
    if braid:
        for i in range(11):
            k = i / 10
            at = KNOT + (0, .012 + .02 * math.sin(k * 2.4), -.02 - .27 * k)
            for s in (-1, 1):
                w = .02 * (1 - k * .5)
                for back in (1, -.5):
                    parts.append(strand(at + np.array((s * w * .42, .004 * back, 0)), np.array((s * .3, back, 0)) / math.hypot(.3, back), np.array((back, 0, 0)), np.array((-s * .55, 0, .83)), .05 * (1 - k * .3), w * 1.25))
    else:
        for i in range(90):
            z = rnd.uniform(-1, 1)
            a, k = rnd.uniform(0, math.tau), math.sqrt(1 - z * z)
            n = np.array((k * math.cos(a), z * .9, k * math.sin(a)))
            side = np.cross((0, 1, 0), n)
            side = side / max(np.linalg.norm(side), 1e-6)
            way = np.cross(n, side)
            arc = [(n * math.cos(q) + side * math.sin(q)) for q in np.linspace(-.7, .7, 9)]
            parts.append(lock([KNOT + v * (.03, .024, .03) for v in arc], arc, .012, .003))
    return joined(name, parts)


def make_long_beard():
    parts = []
    for p, n in roots(BEARD, 9000):
        if p[0] < 0 or p[0] > .05 or p[2] > MOUTH[2] - .018 or len(parts) >= 520:
            continue
        k = 1 - p[0] / .05
        length = (.05 + .1 * k) * rnd.uniform(.75, 1.1)
        path, ns = [p], [n]
        d = np.array((-p[0] * 2, -.55, -1.0)) / 1.15
        for i in range(5):
            d = d + np.array((rnd.uniform(-.09, .09) - path[-1][0] * 2.5, .1 if i < 2 else .05, -.1))
            d /= np.linalg.norm(d)
            path.append(path[-1] + d * length / 5)
            ns.append(np.array((path[-1][0] * 8, -1, .1)) / np.linalg.norm((path[-1][0] * 8, -1, .1)))
        w = rnd.uniform(.006, .01)
        parts.append(lock(path, ns, w, .003))
        parts.append(lock([q * (-1, 1, 1) for q in path], [q * (-1, 1, 1) for q in ns], w, .003))
    return joined('beard_long', parts)


def make_eyes():
    """Balls with a coloured iris. Roles: 0 white, 1 iris, 2 pupil."""
    parts, roles = [], []
    for s in 'lr':
        ball = P[group[f'helper-{s}-eye']]
        c = (ball.min(0) + ball.max(0)) / 2
        r = (ball.max(0) - ball.min(0))[2] / 2
        # A spot of the sky on the wet eye. It makes the look alive.
        up = np.array((-.13, -.98, .09)) / np.linalg.norm((-.13, -.98, .09))
        side, top = np.cross(up, (0, 0, 1)), np.cross(np.cross(up, (0, 0, 1)), up)
        for way in (1, -1):
            parts.append(net([[c + r * 1.05 * (up + w * (math.cos(q) * side + math.sin(q) * top)) for q in [way * i * math.tau / 8 for i in range(8)]] for w in (.001, .085)], True))
            roles += [0] * 16
        rows = []
        for k, a in enumerate((0, 10, 11.5, 16, 23.5, 26, 28.5, 42, 60, 90, 120)):
            for_role = 2 if k < 2 or k == 5 else 1 if k < 5 else 0  # a dark ring around the iris
            rows.append([c + r * np.array((math.sin(math.radians(a)) * math.cos(q), -math.cos(math.radians(a)) * (1.03 if a < 30 else 1), math.sin(math.radians(a)) * math.sin(q))) for q in [i * math.tau / 20 for i in range(20)]])
            roles += [for_role] * 20
        parts.append(net(rows, True))
    o = joined('eyes', parts)
    return o, np.array(roles)


def make_scarf():
    t = tree(BODY, SHIRT)
    c = (0, float(P[headset & (P[:, 2] < 1.56), 1].mean()))
    rows = []
    for k, (o, z) in enumerate(((.004, 1.592), (.013, 1.594), (.021, 1.58), (.024, 1.562), (.02, 1.544), (.02, 1.53), (.008, 1.52))):
        r = around(t, lambda a: z - .028 * (1 + math.cos(math.radians(a))) / 2 + .012 * abs(math.sin(math.radians(a))), 0, c, 64)
        flat = r[:, :2] - c
        far = np.linalg.norm(flat, axis=1)
        r[:, :2] = c + flat * (np.minimum(far, .086) / far)[:, None]
        r = relaxed_ring(r, 5)
        for i in range(64):
            a = i * math.tau / 64
            d = np.array((math.sin(a), -math.cos(a), 0))
            r[i] += d * (o + .0035 * math.sin(a * 5 + k * 1.1) + .002 * math.sin(a * 11 + k * 2)) + (0, 0, .003 * math.sin(a * 3 + k))
        rows.append(r)
    ring = net(rows, True)
    on = tree(SHIRT)
    drop = []
    for i in range(12):
        k = i / 11
        row = []
        for j in range(17):
            u = j / 8 - 1
            x = u * .1 * (1 - k) ** .8
            z = 1.532 - .15 * k + .012 * abs(u) * (1 - k)
            hit, n, _, _ = on.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))
            y = (hit.y if hit else -.1) - .007 - .003 * (1 - k) ** 2 - .005 * (1 - k * .5) * math.cos(u * 9 + k * 2)
            row.append((x, y, z))
        drop.append(row)
    drop = np.array(drop)
    for _ in range(3):
        drop[1:-1, :, 1] = (drop[:-2, :, 1] + 2 * drop[1:-1, :, 1] + drop[2:, :, 1]) / 4
    return joined('scarf', [ring, net(drop.tolist())])


def make_hat():
    """Felt hat: a pinched crown, a brim turned up at the sides."""
    z0 = TOP - .056
    q = P[headset & (np.abs(P[:, 2] - z0) < .012)]
    a, b, cy = np.abs(q[:, 0]).max() + .012, np.ptp(q[:, 1]) / 2 + .013, (q[:, 1].max() + q[:, 1].min()) / 2
    n = 48
    def ring(k, z, extra=None):
        out = []
        for i in range(n):
            t = i * math.tau / n
            x, y = math.sin(t), -math.cos(t)
            p = np.array((x * a * k, cy + y * b * k, z0 + z))
            if extra:
                p += extra(t, x, y)
            out.append(p)
        return out
    def brim(k):
        def f(t, x, y):
            side = abs(x) ** 3
            return np.array((x * .085 * k, y * .092 * k, (.038 * side * k ** 1.7 - .014 * (1 - side) * k ** 1.3 + .0025 * math.sin(3 * t + 1) * k)))
        return f
    def crown(h):
        def f(t, x, y):
            front = max(0, -y)
            pinch = h ** 2 * .02 * max(0, abs(x) - .3) * front * 1.6
            return np.array((-np.sign(x) * pinch, 0, h * (.012 * front - .008 * max(0, y))))
        return f
    rows = [ring(.98, .012), ring(.98, -.004)] + [ring(1, -.004, brim(k)) for k in (.2, .5, .8, 1.0)] + [ring(1, .0005, brim(k)) for k in (1.0, .8, .5, .2, .05)]
    rows += [ring(1.0, .012, crown(.1)), ring(.985, .04, crown(.3)), ring(.95, .072, crown(.6)), ring(.91, .1, crown(.85)), ring(.86, .113, crown(1)), ring(.76, .116, crown(1))]
    dent = lambda t, x, y: np.array((0, 0, .01 * max(0, -y)))
    rows += [ring(.55, .105, dent), ring(.3, .096, dent), ring(.02, .093)]
    hat = loose('hat', *net(rows, True))
    band = loose('band', *net([ring(1.012, .002), ring(1.022, .006), ring(1.018, .026, crown(.2)), ring(1.0, .03, crown(.2))], True))
    return hat, band, np.array((0, cy, z0))


EYES, EYE_ROLES = make_eyes()
HAIR_LONG, HAIR_SHORT = make_hair('hair_long', 620, True), make_hair('hair_short', 1300, False)
BEARD_FULL = make_beard('beard', 2200, 1.15)
BEARD_BASE = make_beard_base()
MOUSTACHE = make_whiskers('moustache', 900, lambda x, z: x < .027 and .003 < z < .0165 - .3 * max(0, x - .004), lambda x, z: (1.3, -.2, -.35 - x * 22), .0155, .0025)
GOATEE = make_whiskers('goatee', 760, lambda x, z: x < .021 and z < -.012, lambda x, z: (-x * 14, -.3, -1), .026, .003)
SIDEBURNS = make_whiskers('sideburns', 800, lambda x, z: x > .047 and z > -.012, lambda x, z: (-.25, -.45, -1), .026, .003)
HAIR_CURLY, HAIR_BUN, HAIR_BRAID, BEARD_LONG = make_curls(1000), make_combed('hair_bun', 900, False), make_combed('hair_braid', 900, True), make_long_beard()
SCARF = make_scarf()
HAT, BAND, HAT_AT = make_hat()


# --- Into the game -----------------------------------------------------------------------------
# One file: a header in JSON, then plain arrays. The game mixes the sliders itself when a person appears.

def piece(name, o, keep):
    p = get(o.data)
    fs = [tuple(f.vertices) for f in o.data.polygons if keep(p[list(f.vertices)].mean(0))]
    used = sorted({i for f in fs for i in f})
    new = {v: i for i, v in enumerate(used)}
    return loose(name, p[used], [[new[i] for i in f] for f in fs])


def hem(o, thick):
    m = o.modifiers.new('hem', 'SOLIDIFY')
    m.thickness, m.offset, m.use_rim_only = thick, -1, True
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    o.modifiers.remove(m)
    o.data = me


for o in scene.objects:
    o.modifiers.clear()
WORN = {o.name: get(o.data) for o in scene.objects if o.name in SEWN}
def studs_on(name, o):
    """Copper studs along the edge of a plate, a little inside."""
    count, p, done, parts = {}, get(o.data), [], []
    for f in o.data.polygons:
        for e in f.edge_keys:
            count.setdefault(e, []).append(f.index)
    for e, near in count.items():
        if len(near) > 1:
            continue
        f = o.data.polygons[near[0]]
        at, n = (p[e[0]] + p[e[1]]) / 2, np.array(f.normal)
        into = p[list(f.vertices)].mean(0) - at
        at = at + into / max(np.linalg.norm(into), 1e-9) * .011
        if any(np.linalg.norm(at - q) < .036 for q in done):
            continue
        done.append(at)
        if (n @ (at - np.array((0, J0[0, 1], at[2])))) < 0:
            n = -n
        parts.append(stud(at, n, .0052, .0032))
    return joined(name, parts)


def make_vest_bits():
    """Two patch pockets with flaps and a row of buttons: a plain vest looks like a toy."""
    t, sheets, studs = tree(VEST), [], []

    def patch(x0, x1, z0, z1, lift, corner=.012):
        rows = []
        for i in range(9):
            k, row = i / 8, []
            z = z0 + (z1 - z0) * k
            cut_in = corner * max(0, 1 - k * 8 * .5) if corner else 0
            for j in range(11):
                u = j / 10
                x = x0 + cut_in + (x1 - x0 - 2 * cut_in) * u
                hit, nn, _, _ = t.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))
                if hit is None:
                    return
                rim = i in (0, 8) or j in (0, 10)
                row.append(np.array(hit) + np.array((0, -1, 0)) * (-.001 if rim else lift + .0012 * math.sin(u * 3.1) * math.sin(k * 3.1)))
            rows.append(row)
        sheets.append(net(rows))

    for s in (-1, 1):
        for x, z, w, h in ((.098, 1.185, .07, .078),):
            a, b = sorted((s * (x - w / 2), s * (x + w / 2)))
            patch(a, b, z - h / 2, z + h / 2, .0045)
            patch(a - .003, b + .003, z + h / 2 - .022, z + h / 2 + .006, .0085, 0)
            hit, nn, _, _ = t.ray_cast(Vector(((a + b) / 2, -1, z + h / 2 - .012)), Vector((0, 1, 0)))
            studs.append(stud(np.array(hit) + (0, -.0085, 0), (0, -1, 0), .0052, .003))
    for z in np.linspace(WAIST + .05, 1.3, 5):  # his left edge
        for x in np.arange(.02, .12, .003):
            hit, nn, _, _ = t.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))
            if hit is not None and hit.y < -.02:
                hit, nn, _, _ = t.ray_cast(Vector((x + .012, -1, z)), Vector((0, 1, 0)))
                studs.append(stud(np.array(hit), (0, -1, 0), .0062, .0035))
                break
    return joined('vest_pockets', sheets), joined('vest_buttons', studs)


VEST_POCKETS, VEST_BUTTONS = make_vest_bits()
HIP = -97  # where the revolver hangs, degrees from the front: his right side


def make_holster():
    """A gun belt that hangs lower on the right, cartridges behind, a holster with a six-shooter, its butt looks back."""
    t, c = tree(TROUSERS), np.array((0, float(J0[0, 1]), 0))
    low = lambda a: WAIST - .03 - .034 * (.5 + .5 * math.cos(math.radians(a - HIP)))
    rows = [relaxed_ring(around(t, lambda a, h=h: low(a) + h, o, c[:2]), 4) for h, o in ((-.021, .003), (-.021, .0135), (0, .0155), (.021, .0135), (.021, .003))]
    leather, brass, steel, grip = [net(rows, True)], [], [], []

    def spot(turn, z):
        a = math.radians(turn)
        way = np.array((math.sin(a), -math.cos(a), 0))
        hit = t.ray_cast(Vector(c + way + (0, 0, z)), Vector(-way))[0]
        return np.array(hit), way, np.array((math.cos(a), math.sin(a), 0))

    for turn in list(range(122, 158, 5)) + list(range(206, 232, 5)):  # cartridges
        at, out, side = spot(turn, low(turn))
        at = at + out * .0195
        ring = lambda r, z: [at + side * math.cos(q) * r + out * math.sin(q) * r + (0, 0, z) for q in [i * math.tau / 10 for i in range(10)]]
        brass.append(net([ring(r, z) for r, z in ((.0005, .026), (.0062, .026), (.0062, .023), (.0055, .0225), (.0055, -.016), (.003, -.024), (.0005, -.026))][::-1], True))
        leather.append(net([ring(.0074, z) for z in (-.011, .011)], True))
    # the buckle of the gun belt
    at, out, side = spot(4, low(4))
    at = at + out * .017
    for a, b, h, w in ((-.02, .02, .021, .004), (-.02, .02, -.021, .004)):
        brass.append(net([[at + side * x + (0, 0, h + z) + out * o for z, o in ((-w, -.002), (w, -.002), (w, .003), (-w, .003))] for x in (a, b)], True))
    for x in (-.021, .021, 0):
        brass.append(net([[at + side * (x + z) + (0, 0, h) + out * o for z, o in ((-.003, -.002), (.003, -.002), (.003, .003), (-.003, .003))] for h in (-.024, .024)], True))

    at, out, fore = spot(HIP, low(HIP))
    below = spot(HIP, low(HIP) - .2)[0]
    down = below + out * .004 - at
    down = down / np.linalg.norm(down)
    out = np.cross(fore, down)
    out = out if out @ spot(HIP, low(HIP))[1] > 0 else -out
    at = at + out * .012

    def point(f, s, o):  # forward, down, out, metres from the middle of the belt
        return at + fore * f + down * s + out * o

    def tube(line, n=20, power=.75):  # f, s, o, half width, half depth, tilt of the rim
        rows = []
        for f, s, o, w, d, tilt in line:
            ring = []
            for i in range(n):
                q = i * math.tau / n
                x, y = (np.sign(v) * abs(v) ** power for v in (math.cos(q), math.sin(q)))
                ring.append(point(f + x * w, s + tilt * x, o + y * d))
            rows.append(ring)
        return rows
    body = [(.0, .012, .024, .030, .010, .016), (.0, .006, .024, .0385, .0185, .016), (.0, .0, .024, .042, .0215, .016), (.0, .006, .024, .0415, .021, .014), (0, .05, .024, .038, .021, .008), (.002, .10, .022, .031, .0185, .004),
            (.004, .17, .020, .0255, .0165, 0), (.005, .225, .018, .022, .0145, 0), (.005, .236, .018, .018, .011, 0), (.005, .238, .018, .001, .001, 0)]
    leather.append(net(tube(body), True))
    flat = [[point(f * w, s, o) for f, o in ((-1, .0), (1, .0), (1, .0045), (-1, .0045))] for s, w in ((-.032, .026), (-.03, .032), (.03, .046), (.12, .046), (.165, .034), (.175, .02))]
    leather.append(([p for r in flat for p in r], net(flat, True)[1] + [(0, 1, 2, 3)[::-1], (20, 21, 22, 23)]))
    for s, w in ((.058, .0395), (.125, .031)):  # two straps hold it
        leather.append(net(tube([(.001, s - .009, .0225, w, .0195, .006), (.001, s - .009, .0225, w + .0035, .0232, .006), (.001, s + .009, .0225, w + .002, .0222, .006), (.001, s + .009, .0225, w - .002, .0185, .006)]), True))
        brass.append(stud(point(.004, s, .0222 + .0228), out, .0055, .0035))
    # the revolver
    steel.append(net(tube([(.006, .05, .024, .001, .001, 0), (.006, .05, .024, .0205, .0195, 0), (.006, .004, .024, .0205, .0195, 0), (.006, -.004, .024, .018, .017, 0), (.006, -.004, .024, .001, .001, 0)], 12, 1)[::-1], True))  # the cylinder
    steel.append(net(tube([(.004, .03, .024, .0265, .0085, 0), (.004, -.010, .024, .0275, .0105, 0), (.002, -.030, .024, .024, .0100, .004), (-.003, -.040, .024, .015, .0085, .006), (-.003, -.041, .024, .001, .001, 0)], 16, .5)[::-1], True))  # the frame
    steel.append(net(tube([(.020, -.022, .024, .006, .0042, 0), (.024, -.044, .024, .0055, .004, 0), (.033, -.055, .024, .0075, .0045, -.003), (.036, -.060, .024, .001, .001, 0)], 10, .6)[::-1], True))  # the hammer
    hoop = [(-.022 - .020 * math.sin(q), .004 - .021 * math.cos(q)) for q in np.linspace(0, math.pi, 9)]
    steel.append(net([[point(f + x, s, .024 + y) for x, y in ((-.0018, -.0035), (.0018, -.0035), (.0018, .0035), (-.0018, .0035))] for f, s in hoop], True))  # the guard
    path = np.array([(.000, -.026), (-.010, -.042), (-.026, -.058), (-.046, -.070), (-.066, -.077), (-.078, -.079)])
    wide, thick = (.0165, .0165, .0165, .0178, .0195, .017), (.0098, .0118, .0132, .0142, .0146, .011)
    rows = []
    for i, (f, s) in enumerate(path):
        d = path[min(i + 1, 5)] - path[max(i - 1, 0)]
        d = d / np.linalg.norm(d)
        m = np.array((-d[1], d[0]))
        rows.append([point(f + m[0] * math.cos(q) * wide[i], s + m[1] * math.cos(q) * wide[i], .024 + math.sin(q) * thick[i]) for q in [k * math.tau / 16 for k in range(16)]])
    rows = [[np.mean(rows[0], axis=0)] * 16] + rows + [[np.mean(rows[-1], axis=0)] * 16]
    grip.append(net(rows, True))
    brass.append(stud(point(-.034, -.0635, .024 + .0135), out, .0048, .002))
    return joined('holster', leather), joined('holster_brass', brass), joined('gun', steel), joined('gun_grip', grip), at


HOLSTER, HOLSTER_BRASS, GUN, GUN_GRIP, HIP_AT = make_holster()
RING = 48 * 5  # the first points of the holster are the belt, it lies on the body, the rest is stiff
YOKE_STUDS, PLATE_STUDS = studs_on('yoke_studs', YOKE), studs_on('plate_studs', PLATES)


def make_pouches():
    """The upgrade of pockets: bags with flaps and small bottles hang on the belt."""
    t, c, bags, glass, corks = tree(TROUSERS, VEST), np.array((0, float(J0[0, 1]), 0)), [], [], []

    def spot(turn, z):
        a = math.radians(turn)
        way = np.array((math.sin(a), -math.cos(a), 0))
        hit = t.ray_cast(Vector(c + way + (0, 0, z)), Vector(-way))[0]
        return np.array(hit), way, np.array((math.cos(a), math.sin(a), 0))

    def bag(turn, w, h, d):
        at, out, side = spot(turn, WAIST - .02)
        at = at + out * .006
        rows = []
        for y, k, deep in ((.018, .9, .5), (.022, .96, .8), (.012, 1.06, 1.12), (-.3 * h, 1.08, 1.16), (-.34 * h, 1.0, 1.0), (-.86 * h, 1.0, .96), (-h, .84, .7)):
            ring = []
            for i in range(20):
                q = i * math.tau / 20
                x, z = math.cos(q), math.sin(q)
                x, z = (np.sign(v) * abs(v) ** .45 for v in (x, z))
                ring.append(at + side * x * w / 2 * k + out * (d / 2 + z * d / 2 * deep) + (0, 0, y))
            rows.append(ring)
        rows = [[np.mean(rows[0], axis=0)] * 20] + rows + [[np.mean(rows[-1], axis=0)] * 20]
        bags.append(net(rows, True))
        corks.append(stud(at + out * (d * 1.09) + (0, 0, -.24 * h), out, .006, .004))

    def bottle(turn):
        at, out, side = spot(turn, WAIST + .01)
        at = at + out * .024
        def ring(r, z):
            return [at + side * math.cos(q) * r + out * math.sin(q) * r + (0, 0, z) for q in [i * math.tau / 20 for i in range(20)]]
        glass.append(net([ring(r, z) for r, z in ((.0005, -.05), (.012, -.05), (.014, -.045), (.014, .012), (.011, .022), (.006, .028), (.006, .038), (.0005, .038))], True))
        corks.append(stud(at + (0, 0, .037), (0, 0, 1), .0052, .009))
        bags.append(net([ring(r, z) for r, z in ((.0158, -.022), (.0165, -.02), (.0165, -.004), (.0158, -.002))], True))
    for turn, w, h, d in ((62, .085, .105, .042), (100, .075, .09, .04), (-48, .06, .075, .034), (-130, .08, .1, .042), (-163, .08, .1, .04)):
        bag(turn, w, h, d)
    for turn in (22, 30.5, 39):
        bottle(turn)
    return joined('pouches', bags), joined('bottles', glass), joined('corks', corks)


POUCHES, BOTTLES, CORKS = make_pouches()


def under_vest(c, deep=.03):
    """The shirt that nobody sees: farther than deep from the neck, the armholes and the front of the vest. It must not come through."""
    far = VEST_TREE.find_nearest(Vector(c))[3]
    if far >= .03 or VEST_EDGE.find(Vector(c))[2] <= max(deep, far * 2.2) or is_arm(c):
        return False
    return not (abs(c[0]) > .1 and c[2] > 1.12)  # a raised arm pulls this part out of the vest


def edges(o):
    count = {}
    for f in o.data.polygons:
        for e in f.edge_keys:
            count[e] = count.get(e, 0) + 1
    p = get(o.data)
    return [p[i] for e, k in count.items() if k == 1 for i in e if p[i][2] > WAIST + .05 or abs(p[i][0]) < .1 and p[i][1] < 0]


VEST_TREE, VEST_EDGE = tree(VEST), None
rim = edges(VEST)
VEST_EDGE = KDTree(len(rim))
for i, q in enumerate(rim):
    VEST_EDGE.insert(q, i)
VEST_EDGE.balance()
BIB = piece('bib', SHIRT, lambda c: c[2] > 1.3 and abs(c[0]) < (.05 if c[2] < 1.46 else .09) and (c[1] < -.03 or c[2] > 1.53))
hands = {s: (at - d * .035, d) for s, (at, d) in wrist.items()}
shown = [i for i in bodyfaces for c in [P[list(faces[i])].mean(0)] if c[2] > 1.5 and abs(c[0]) < .13 or any(c[0] * at[0] > 0 and abs(c[0]) > .22 and (c - at) @ d > 0 for at, d in hands.values())]
for o, t in ((SHIRT, .004), (COAT, .006), (VEST, .006), (BOOTS, .005), (LAPELS, .005), (SCARF, .002), (YOKE, .006), (PLATES, .006)):
    hem(o, t)
SHIRT = piece('shirt_seen', SHIRT, lambda c: not under_vest(c))

ROLES = ['skin', 'white', 'iris', 'pupil', 'hair', 'shirt', 'trousers', 'vest', 'coat', 'lapel', 'boots', 'soles', 'belt', 'brass', 'scarf', 'hat', 'band', 'armour', 'pouch', 'glass', 'holster', 'steel', 'grip']
# name: object, material, role, owner or hired or both
PARTS = [
    ('eyes', EYES, 'Skin', 'white', 'both'), ('trousers', TROUSERS, 'Cloth', 'trousers', 'both'), ('boots', BOOTS, 'Leather', 'boots', 'both'), ('soles', SOLES, 'Leather', 'soles', 'both'),
    ('shirt', SHIRT, 'Cloth', 'shirt', 'hired'), ('vest', VEST, 'Leather', 'vest', 'hired'), ('belt', BELT, 'Leather', 'belt', 'hired'), ('buckle', BUCKLE, 'Metal', 'brass', 'hired'),
    ('bib', BIB, 'Cloth', 'shirt', 'owner'), ('coat', COAT, 'Cloth', 'coat', 'owner'), ('lapels', LAPELS, 'Cloth', 'lapel', 'owner'), ('flap', FLAP, 'Cloth', 'coat', 'owner'), ('buttons', BUTTONS, 'Metal', 'brass', 'owner'),
    ('scarf', SCARF, 'Cloth', 'scarf', 'both'), ('hat', HAT, 'Cloth', 'hat', 'both'), ('band', BAND, 'Leather', 'band', 'both'),
    ('hair_long', HAIR_LONG, 'Hair', 'hair', 'extra'), ('hair_short', HAIR_SHORT, 'Hair', 'hair', 'extra'), ('beard', BEARD_FULL, 'Hair', 'hair', 'extra'), ('beard_base', BEARD_BASE, 'Hair', 'hair', 'extra'),
    ('moustache', MOUSTACHE, 'Hair', 'hair', 'extra'), ('goatee', GOATEE, 'Hair', 'hair', 'extra'), ('sideburns', SIDEBURNS, 'Hair', 'hair', 'extra'), ('beard_long', BEARD_LONG, 'Hair', 'hair', 'extra'),
    ('hair_curly', HAIR_CURLY, 'Hair', 'hair', 'extra'), ('hair_bun', HAIR_BUN, 'Hair', 'hair', 'extra'), ('hair_braid', HAIR_BRAID, 'Hair', 'hair', 'extra'),
    ('yoke', YOKE, 'Leather', 'armour', 'extra'), ('plates', PLATES, 'Leather', 'armour', 'extra'), ('yoke_studs', YOKE_STUDS, 'Metal', 'brass', 'extra'), ('plate_studs', PLATE_STUDS, 'Metal', 'brass', 'extra'),
    ('pouches', POUCHES, 'Leather', 'pouch', 'extra'), ('bottles', BOTTLES, 'Metal', 'glass', 'extra'), ('corks', CORKS, 'Metal', 'brass', 'extra'),
    ('vest_pockets', VEST_POCKETS, 'Leather', 'vest', 'extra'), ('vest_buttons', VEST_BUTTONS, 'Metal', 'brass', 'extra'),
    ('holster', HOLSTER, 'Leather', 'holster', 'extra'), ('holster_brass', HOLSTER_BRASS, 'Metal', 'brass', 'extra'), ('gun', GUN, 'Metal', 'steel', 'extra'), ('gun_grip', GUN_GRIP, 'Leather', 'grip', 'extra'),
]


def swelled(p, fs):
    """Turns every closed piece with its faces out: its volume must be positive."""
    team = list(range(len(p)))
    def find(i):
        while team[i] != i:
            team[i] = team[team[i]]
            i = team[i]
        return i
    for f in fs:
        for i in f[1:]:
            team[find(i)] = find(f[0])
    size, root = {}, {}
    for f in fs:
        g = find(f[0])
        q = p[list(f)] - p[g]
        size[g] = size.get(g, 0) + sum(float(np.cross(q[0], q[i]) @ q[i + 1]) for i in range(1, len(f) - 1))
    return [f if size[find(f[0])] >= 0 else f[::-1] for f in fs]


def outward(p, fs, near):
    """Turns every loose sheet with its face away from the body."""
    team = list(range(len(p)))
    def find(i):
        while team[i] != i:
            team[i] = team[team[i]]
            i = team[i]
        return i
    for f in fs:
        for i in f[1:]:
            team[find(i)] = find(f[0])
    vote = {}
    for f in fs:
        c = p[list(f)].mean(0)
        n = np.cross(p[f[1]] - p[f[0]], p[f[2]] - p[f[0]]) + (np.cross(p[f[2]] - p[f[0]], p[f[3]] - p[f[0]]) if len(f) > 3 else 0)
        hit, hn, _, _ = near.find_nearest(Vector(c))
        g = find(f[0])
        vote[g] = vote.get(g, 0) + float(n @ np.array(hn))
    return [f if vote[find(f[0])] >= 0 else f[::-1] for f in fs]


AXES = {'ArmL': ('ArmL', 'ForeL'), 'ForeL': ('ForeL', 'HandL'), 'HandL': ('ForeL', 'HandL'), 'LegL': ('LegL', 'ShinL')}


def metres(p, fs, joint):
    """Texture coordinates of the clothes in metres: around a limb and along it."""
    uv = []
    for f in fs:
        n = JOINTS[np.bincount(joint[list(f)]).argmax()]
        L = n[:-1] + 'L'
        if L in AXES:
            a, b = (J0[J[x[:-1] + n[-1]]] for x in AXES[L])
        elif n[:4] == 'Shin':
            a, b = J0[J[n]], J0[J[n]] - (0, 0, 1)
        else:
            a, b = np.array((0, J0[0, 1], 1.0)), np.array((0, J0[0, 1], 0))
        d = (b - a) / np.linalg.norm(b - a)
        x = np.cross(d, (0, 1, 0))
        x /= np.linalg.norm(x)
        y = np.cross(d, x)
        r = .16 if n in ('Hips', 'Torso', 'Head') else .055 if n[0] in 'AFH' else .085
        q = p[list(f)] - a
        t = np.arctan2(q @ x, q @ y)
        t = t[0] + (t - t[0] + np.pi) % math.tau - np.pi
        uv.append(np.c_[t * r, q @ d])
    return uv


def shade(p, n, world, reach=.11):
    """How open a point is to the sky and the sun: folds and the inside are darker."""
    rays = [Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1) + .35)).normalized() for _ in range(22)]
    out = np.ones(len(p))
    for i in range(len(p)):
        nn = Vector(n[i])
        at, free, total = Vector(p[i]) + nn * .003, 0, 0
        for r in rays:
            k = r.dot(nn)
            if k > .1:
                total += k
                hit = world.ray_cast(at, r, reach)
                free += k * (1 if hit[0] is None else hit[3] / reach * .8)
        out[i] = free / max(total, 1e-6)
    return out


LOCK = {'hair_long': 27, 'hair_short': 18, 'beard': 18, 'moustache': 18, 'goatee': 18, 'sideburns': 18, 'beard_long': 18, 'hair_curly': 18, 'hair_bun': 27, 'hair_braid': 27}  # points in one lock
blob, header = bytearray(), dict(joints=BONES + ['Hat'], roles=ROLES, sliders=list(D), parts=[])


def pack(a, kind):
    while len(blob) % 4:
        blob.append(0)
    at = len(blob)
    blob.extend(np.ascontiguousarray(a, dtype=kind).tobytes())
    return at


def rubbed(p, n, fs):
    """Where a thing sticks out and is rubbed: 1 on a sharp edge, .5 on a flat place, 0 in a fold."""
    a = np.array([(f[i], f[i - 1]) for f in fs for i in range(len(f))])
    a = np.r_[a, a[:, ::-1]]
    count = np.maximum(np.bincount(a[:, 0], minlength=len(p)), 1)
    step = p[a[:, 1]] - p[a[:, 0]]
    far = np.linalg.norm(step, axis=1) + 1e-9
    bend = np.bincount(a[:, 0], -(step * n[a[:, 0]]).sum(1) / far, len(p)) / count
    for _ in range(2):
        bend = bend * .5 + np.bincount(a[:, 0], bend[a[:, 1]], len(p)) / count * .5
    return np.clip(.5 + bend * 1.6, 0, 1)


def export(name, material, who, p, fs, uv, weights, deltas, role, role2, mix, world):
    n = np.zeros_like(p)
    for f in fs:
        q = np.cross(p[f[1]] - p[f[0]], p[f[2]] - p[f[0]])
        n[list(f)] += q
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    ao = shade(p, n, world)
    if name in LOCK:  # a lock is lit as a part of the whole head of hair, not as a plate of its own
        for i, q in enumerate(p):
            hit, hn, _, far = flesh.find_nearest(Vector(q))
            away = q - np.array(hit)
            k = .8 * float(smooth(.035, .012, np.array(far)))
            own = n[i] * (1 if n[i] @ away > 0 or far > .03 else -1)
            own = own * (1 - k) + np.array(hn) * k
            n[i] = own / max(np.linalg.norm(own), 1e-9)
    if name == 'eyes':  # the upper lid throws a shadow on the ball, the corners are darker too
        half = len(p) // 2
        mid = np.r_[np.tile(p[:half].mean(0), (half, 1)), np.tile(p[half:].mean(0), (half, 1))]
        ao = np.clip(1 - .6 * smooth(.0012, .0062, p[:, 2] - mid[:, 2]) - .35 * smooth(.006, .0115, np.abs(p[:, 0] - mid[:, 0])) - .15 * smooth(-.003, -.0065, p[:, 2] - mid[:, 2]), .2, 1)
        ao[np.arange(len(p)) % half < 32] = 1
    if name in LOCK:  # locks differ a little
        size = LOCK[name]
        ao = np.clip(ao * np.repeat([rnd.uniform(.9, 1.08) for _ in range(len(p) // size)], size), 0, 1)
        mix = np.repeat([rnd.random() for _ in range(len(p) // size)], size)  # who goes grey first
    elif name == 'beard_base':
        mix = mix + .5
        uv = [np.asarray(t) * (1, .5) - (0, 9) for t in uv]  # below zero: not a lock, its edge is not cut
    elif material in ('Cloth', 'Leather'):
        mix = rubbed(p, n, fs)
    index, verts, tri = {}, [], []
    for f, t in zip(fs, uv):
        c = []
        for v, q in zip(f, t):
            k = (v, round(float(q[0]), 4), round(float(q[1]), 4))
            if k not in index:
                index[k] = len(verts)
                verts.append(k)
            c.append(index[k])
        for i in range(1, len(c) - 1):
            tri += [c[0], c[i + 1], c[i]]
    v = np.array([k[0] for k in verts])
    order = np.argsort(-weights, axis=1)[:, :4]
    top = np.take_along_axis(weights, order, 1)
    top /= top.sum(1, keepdims=True)
    used = [k for k in D if np.abs(deltas[k]).max() > 2e-4]
    header['parts'].append(dict(
        name=name, material=material, who=who, count=len(v), points=len(p), triangles=len(tri), sliders=[list(D).index(k) for k in used],
        source=pack(v, '<i4'), uv=pack([k[1:] for k in verts], '<f4'), tris=pack(tri, '<i4'),
        position=pack(p, '<f4'), bone=pack(order, 'u1'), weight=pack(top, '<f4'), look=pack(np.c_[role, role2, np.round(mix * 255), np.round(ao * 255)], 'u1'),
        delta=pack(np.array([deltas[k] for k in used]) * 1e5, '<i2')))


worlds = {'owner': tree(*[o for _, o, _, _, w in PARTS if w in ('owner', 'both')], BODY), 'hired': tree(*[o for _, o, _, _, w in PARTS if w in ('hired', 'both')], BODY)}
clothes_tree, clothes_tris = skin_tree, tris
WH = np.c_[V, np.zeros(N)]
HATTED = np.eye(len(BONES) + 1)[-1]
ARMS = {S: [B[n + S] for n in ('ArmMid', 'Arm', 'ForeMid', 'Fore', 'Twist', 'Hand', 'Fingers', 'Tips', 'Thumb')] for S in 'LR'}
used = sorted({i for k in shown for i in faces[k]})
new = {v: i for i, v in enumerate(used)}
mixes = np.maximum(SCALP, BEARD)
export('body', 'Face', 'both', P[used], [[new[i] for i in faces[k]] for k in shown], [face_uv[k] for k in shown], WH[used], {k: v[used] for k, v in D.items()},
       np.zeros(len(used)), np.where(BEARD > SCALP, ROLES.index('hair'), ROLES.index('hair'))[used], np.where(BEARD > SCALP, .49 * BEARD, .5 + .5 * SCALP)[used] * (mixes[used] > .01), worlds['hired'])
BODY_TREE = BVHTree.FromPolygons(P.tolist(), [faces[i] for i in bodyfaces])
crown = np.where((SCALP > .5) & (P[:, 2] > HAT_AT[2] - .02))[0]
for name, o, material, role, who in PARTS:
    p = get(o.data)
    fs = [tuple(f.vertices) for f in o.data.polygons]
    head = name == 'eyes' or material == 'Hair'
    skin_tree, tris = (flesh, fleshtris) if head else (clothes_tree, clothes_tris)
    if name in ('pouches', 'bottles', 'corks', 'yoke_studs', 'plate_studs', 'vest_buttons', 'holster_brass', 'gun', 'gun_grip'):
        fs = swelled(p, fs)
    elif name == 'holster':
        ring = [f for f in fs if max(f) < RING]
        fs = outward(p, ring, BODY_TREE) + swelled(p, [f for f in fs if max(f) >= RING])  # already closed and turned out
    elif name not in ('soles', 'buckle', 'buttons', 'hat', 'eyes'):
        fs = outward(p, fs, flesh if head else BODY_TREE)
    elif name in ('eyes', 'hat', 'buckle'):  # a closed thing: the volume must be positive
        size = sum(float(np.cross(p[f[0]] - p[0], p[f[1]] - p[0]) @ (p[f[2]] - p[0]) + np.cross(p[f[0]] - p[0], p[f[2]] - p[0]) @ (p[f[-1]] - p[0])) for f in fs)
        fs = fs if size > 0 else [f[::-1] for f in fs]
    if name in ('hat', 'band'):
        weights = np.tile(HATTED, (len(p), 1))
        plain = np.tile(np.eye(len(JOINTS))[J['Head']], (len(p), 1))
        deltas = {}
        for k, v in D.items():
            q, dq = P[crown], v[crown]
            at, move = q.mean(0), dq.mean(0)
            grow = ((q - at) * dq).sum(0) / ((q - at) ** 2).sum(0)
            deltas[k] = move + (p - at) * np.array((grow[0], grow[1], (grow[0] + grow[1]) / 2))
    else:
        at = on_skin(p)
        cut_from = {'bib': 'shirt', 'vest_pockets': 'vest', 'vest_buttons': 'vest', 'yoke_studs': 'yoke', 'plate_studs': 'plates'}.get(name, name)
        if cut_from in SEWN:  # not the nearest place: a sleeve touches the side of the body
            kd = KDTree(len(WORN[cut_from]))
            for i, q in enumerate(WORN[cut_from]):
                kd.insert(q, i)
            kd.balance()
            near = [kd.find(q)[1] for q in p]
            at = SEWN[cut_from][0][near], SEWN[cut_from][1][near]
        weights, plain = pick(WH, at), pick(W, at)
        deltas = {k: pick(v, at) for k, v in D.items()}
        if head:  # a lock moves as one with its root and never bends
            if name in LOCK:
                size = LOCK[name]
                third = size // 3
                lead = np.arange(len(p)) // size * size + third
                deltas = {k: v[lead] for k, v in deltas.items()}
            elif name == 'eyes':
                half = len(p) // 2
                deltas = {k: np.r_[np.tile(v[:half][-60:].mean(0), (half, 1)), np.tile(v[half:][-60:].mean(0), (half, 1))] for k, v in deltas.items()}
            weights = np.tile(np.eye(len(BONES) + 1)[B['Head']], (len(p), 1))
            plain = np.tile(np.eye(len(JOINTS))[J['Head']], (len(p), 1))
        if name in ('pouches', 'bottles', 'corks'):  # every thing on the belt moves as one
            up = list(range(len(p)))

            def find(i):
                while up[i] != i:
                    i = up[i]
                return i
            for f in fs:
                for q in f[1:]:
                    up[find(q)] = find(f[0])
            whole = np.array([find(i) for i in range(len(p))])
            for k in set(whole):
                one = whole == k
                weights[one] = weights[one].mean(0)
                for v in deltas.values():
                    v[one] = v[one].mean(0)
        if name in ('holster', 'holster_brass', 'gun', 'gun_grip'):  # stiff, hangs between the hip and the leg
            hip = pick(WH, on_skin(HIP_AT[None]))
            move = {k: pick(v, on_skin(HIP_AT[None])) for k, v in D.items()}
            stiff = np.arange(len(p)) >= RING if name == 'holster' else np.ones(len(p), bool)
            stiff &= np.linalg.norm(p[:, :2] - HIP_AT[:2], axis=1) < .13
            stiff &= p[:, 0] < -.05
            weights[stiff] = 0
            weights[stiff, B['Hips']], weights[stiff, B['LegR']] = .46, .54
            for k, v in deltas.items():
                v[stiff] = move[k]
        if name in ('belt', 'holster', 'holster_brass', 'buckle', 'lapels', 'flap', 'buttons', 'scarf', 'bib'):  # the arms do not pull them
            for S, arms in ARMS.items():
                weights[:, B['Chest']] += weights[:, arms].sum(1)
                weights[:, arms] = 0
        if name in ('vest', 'vest_pockets', 'vest_buttons', 'yoke', 'plates', 'yoke_studs', 'plate_studs'):  # an armhole goes up with the arm only above the armpit
            for S, arms in ARMS.items():
                k = weights[:, arms] * (1 - .8 * smooth(1.35, 1.46, p[:, 2]))[:, None]
                weights[:, arms] -= k
                weights[:, B['Collar' + S]] += k.sum(1) * .5
                weights[:, B['Chest']] += k.sum(1) * .5
            if name in ('vest', 'yoke', 'plates'):
                a = np.array([(f[i], f[i - 1]) for f in fs for i in range(len(f))])
                a = np.r_[a, a[:, ::-1]]
                near = np.maximum(np.bincount(a[:, 0], minlength=len(p)), 1)[:, None]
                for _ in range(8):
                    total = np.zeros_like(weights)
                    np.add.at(total, a[:, 0], weights[a[:, 1]])
                    weights = weights * .4 + total / near * .6
        if name in ('coat', 'flap'):  # the tails of the coat follow the legs, but softly
            low = smooth(WAIST + .03, WAIST - .14, p[:, 2]) * (np.abs(p[:, 0]) < .35) * (plain[:, [J[a] for a in ARM]].sum(1) < .3)
            left = np.where(p[:, 1] < J0[0, 1], smooth(-.04, .04, p[:, 0]), smooth(-.12, .12, p[:, 0]))
            tail = np.zeros_like(weights)
            tail[:, B['Hips']], tail[:, B['LegL']], tail[:, B['LegR']] = 1 - .95 * low, .95 * low * left, .95 * low * (1 - left)
            k = smooth(WAIST + .08, WAIST, p[:, 2])[:, None] * (np.abs(p[:, :1]) < .35) * (plain[:, [J[a] for a in ARM]].sum(1)[:, None] < .3)
            weights = weights * (1 - k) + tail * k
    r = np.full(len(p), ROLES.index(role))
    if name == 'eyes':
        r = r + EYE_ROLES
    j = plain.argmax(1)
    if name in LOCK:  # along the lock
        third = LOCK[name] // 3
        uv = [[((v // third) % 3 * .012 + (v // (third * 3)) * .037, (v % third) / third * .3) for v in f] for f in fs]
    else:
        uv = metres(p, fs, j)
    export(name, material, who, p, fs, uv, weights, deltas, r, r, np.zeros(len(p)), worlds['owner' if who == 'owner' else 'hired'])
to = lambda a: [round(float(x), 5) for x in np.asarray(a).ravel()]
header['joint'] = to(np.r_[B0, [HAT_AT]])
header['jointDelta'] = [x for k in D for x in to(np.r_[DB[k], [D[k][crown].mean(0)]])]
header['restArm'], header['restFore'], header['restLeg'], header['restShin'] = to(REST_ARM), to(REST_FORE), to(REST_LEG), to(REST_SHIN)
where = os.environ.get('PEOPLE_TO', os.path.join(os.path.dirname(os.path.abspath(__file__)), '../unity/Assets/Resources/People'))
os.makedirs(where, exist_ok=True)
header['lips'], header['skins'] = to(MOUTH - (0, .004, 0)), []
face = np.array([face_uv[k][0] for k in shown for c in [P[list(faces[k])].mean(0)] if MOUTH[2] + .015 < c[2] < MOUTH[2] + .05 and .022 < abs(c[0]) < .055 and c[1] < HEAD[1] - .05])  # the cheeks


SIZE = 2048


def spread():
    """Where on the body every pixel of the skin is. Pixels nobody sees stay empty."""
    where_is = np.full((SIZE, SIZE, 3), np.nan, np.float32)
    for k in shown:
        f, t = list(faces[k]), np.array(face_uv[k]) * SIZE
        for tri in [(0, i, i + 1) for i in range(1, len(f) - 1)]:
            a, b, c = t[list(tri)]
            lo, hi = np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1, np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 2
            lo, hi = np.clip(lo, 0, SIZE), np.clip(hi, 0, SIZE)
            x, y = np.meshgrid(np.arange(lo[0], hi[0]) + .5, np.arange(lo[1], hi[1]) + .5)
            area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
            if abs(area) < 1e-9 or not x.size:
                continue
            v = ((x - a[0]) * (c[1] - a[1]) - (y - a[1]) * (c[0] - a[0])) / area
            w = ((b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])) / area
            inside = (v >= -.05) & (w >= -.05) & (v + w <= 1.05)
            p = P[[f[i] for i in tri]]
            where_is[lo[1]:hi[1], lo[0]:hi[0]][inside] = (p[0] + v[..., None] * (p[1] - p[0]) + w[..., None] * (p[2] - p[0]))[inside]
    return where_is


def wrinkles(at):
    """Lines of age: forehead, between the brows, crow's feet, bags, from the nose to the mouth. 0 is smooth, 1 a deep line."""
    e = cube(P, 'l-eye')
    x, y, z = np.abs(at[..., 0]), at[..., 1], at[..., 2]
    front = np.nan_to_num(smooth(HEAD[1] + .01, HEAD[1] - .03, y))
    out = np.zeros(x.shape)
    def line(points, wide, deep):
        q = np.array(points, float)
        far, along = np.full(x.shape, 9.0), np.zeros(x.shape)
        for i in range(len(q) - 1):
            d = q[i + 1] - q[i]
            k = np.clip(((x - q[i, 0]) * d[0] + (z - q[i, 1]) * d[1]) / (d @ d), 0, 1)
            dist = np.hypot(x - q[i, 0] - k * d[0], z - q[i, 1] - k * d[1])
            along = np.where(dist < far, (i + k) / (len(q) - 1), along)
            far = np.minimum(far, dist)
        fade = np.minimum(1, 4 * np.minimum(along + .06, 1.03 - along))
        out[:] = np.maximum(out, deep * fade * np.exp(-(far / wide) ** 2))
    for i, h in enumerate((.031, .039, .047, .055)):
        line([(t * .006 - .012, e[2] + h + .0009 * math.sin(t * .6 + i * 2) + .0012 * math.sin(i * 5)) for t in range(1 + i * 2 % 3, 10 - i % 2)], .0015, .42 - .07 * i)
    line([(.006, e[2] + .008), (.0045, e[2] + .017), (.006, e[2] + .026)], .0011, .8)
    for a in (-38, -14, 10, 32):
        r = math.radians(a)
        line([(e[0] + .02 + t * math.cos(r), e[2] - .001 + t * math.sin(r) - 6 * t * t) for t in (0, .006, .012, .019)], .0009, .75)
    for r, deep in ((1, .75), (1.45, .55)):
        line([(e[0] + .0175 * r ** .5 * math.cos(math.radians(a)), e[2] + .0115 * r * math.sin(math.radians(a))) for a in range(200, 345, 16)], .0013, deep)
    m = MOUTH[2]
    line([(.0165, m + .031), (.0215, m + .024), (.0265, m + .014), (.031, m + .002), (.032, m - .01)], .0019, 1)
    line([(.044, m + .034), (.0475, m + .022), (.047, m + .008)], .0016, .55)
    line([(.052, m + .036), (.0555, m + .022), (.054, m + .006)], .0014, .4)
    return out * front


def blurred(a, r):
    for _ in range(2):
        for axis in (0, 1):
            c = np.cumsum(np.pad(a, [(r + 1, r) if i == axis else (0, 0) for i in range(3)], mode='edge'), axis=axis, dtype=np.float64)
            n = a.shape[axis]
            a = ((np.take(c, np.arange(n) + 2 * r + 1, axis) - np.take(c, np.arange(n), axis)) / (2 * r + 1)).astype(np.float32)
    return a


PLACE = spread() if os.environ.get('PEOPLE_FAST') in (None, 'hair') else np.zeros((9, 9, 3))
SEEN = ~np.isnan(PLACE[..., 0])
LINES = wrinkles(np.where(SEEN[..., None], PLACE, 0)) * SEEN
RIDGE = np.roll(LINES, 5, 0) - LINES  # the skin above a line catches the light
near = blurred(SEEN[..., None].astype(np.float32), 8)[..., 0] > .001


def painted_hair():
    """Hairs on the skin, one by one: red brows, green the edge of the hair, blue the dark rim of the lids with the lashes, alpha a short beard."""
    sheet = np.zeros((SIZE, SIZE, 4), np.float32)
    ys, xs = np.where(SEEN & (PLACE[..., 2] > 1.5) & (np.abs(PLACE[..., 0]) < .11))
    at = PLACE[ys, xs]
    kd = KDTree(len(at))
    for i, q in enumerate(at):
        kd.insert(q, i)
    kd.balance()
    vs = np.where(headset)[0]
    vk = KDTree(len(vs))
    for i, v in enumerate(vs):
        vk.insert(P[v], i)
    vk.balance()
    def draw(channel, root, way, length, strong, steps=7, wide=0.0):
        q, d, last = np.array(root, float), np.array(way, float), None
        d /= np.linalg.norm(d)
        for i in range(steps + 1):
            hit, n, far = kd.find(q)
            q = np.array(hit)
            now = np.array((ys[n], xs[n]), float)
            if last is not None and np.hypot(*(now - last)) < 14:
                m = max(1, int(np.hypot(*(now - last)) * 2))
                for j in range(m):
                    y, x = last + (now - last) * j / m
                    k = strong * (1 - .75 * ((i - 1 + j / m) / steps) ** 2)
                    y0, x0 = int(y), int(x)
                    for yy in (y0, y0 + 1):
                        for xx in (x0, x0 + 1):
                            c = k * max(0, 1 + wide - abs(yy - y)) * max(0, 1 + wide - abs(xx - x))
                            if 0 <= yy < SIZE and 0 <= xx < SIZE:
                                sheet[yy, xx, channel] = max(sheet[yy, xx, channel], min(1, c))
            last = now
            q = q + d * length / steps
    dice = np.random.default_rng(5)
    fx, fz = at[:, 0], at[:, 2]
    front = at[:, 1] < HEAD[1] - .03
    for s in 'lr':
        e, side = cube(P, s + '-eye'), 1 if s == 'l' else -1
        k = (side * (fx - e[0]) + .0195) / .047
        zc = e[2] + .0152 + .0062 * np.sin(np.clip(k, 0, 1) * 2.3) - .0042 * np.clip(k, 0, 1)
        half = .0044 * np.clip(1 - k, 0, 1) ** .55 * smooth(-.06, .22, k) + .0005
        off = (fz - zc) / half
        on = np.where(front & (k > 0) & (k < 1) & (np.abs(off) < 1))[0]
        for i in dice.choice(on, min(len(on), 620), replace=False):
            t = k[i]
            way = (side * (.35 + .9 * min(1, t * 2.2)), 0, .95 * max(0, 1 - t * 2.4) - .42 * t - off[i] * .35)
            draw(0, at[i], np.array(way) + dice.normal(0, .1, 3), dice.uniform(.0055, .009), dice.uniform(.6, 1) * (1 - .25 * abs(off[i])), 6)
        # Under the strokes a thin shade, so no bare skin shines through the middle.
        body = np.clip(1 - np.abs(off), 0, 1) ** .8 * (front & (k > 0) & (k < 1)) * .42 * smooth(0, .16, k) * smooth(1, .8, k)
        np.maximum.at(sheet[..., 0], (ys, xs), body)
        ball = P[group[f'helper-{s}-eye']]
        c, rr = (ball.min(0) + ball.max(0)) / 2, (ball.max(0) - ball.min(0))[2] / 2
        out = np.linalg.norm(at - c, axis=1) - rr
        up = fz > c[2] - .0005
        rim = np.exp(-(np.clip(out, 0, 1) / np.where(up, .0017, .0011)) ** 2) * np.where(up, 1, .5) * (at[:, 1] < c[1] + .004)
        np.maximum.at(sheet[..., 2], (ys, xs), rim)
    # The edge of the hair: thin short hairs that grow out of the forehead and the temples.
    near4 = np.array([[sum(SCALP[vs[i]] / (d + 1e-4) for _, i, d in f) / sum(1 / (d + 1e-4) for _, _, d in f)] for f in (vk.find_n(q, 4) for q in at[::7])])[:, 0]
    pick = np.where((near4 > .04) & (near4 < .85))[0]
    for i in dice.choice(pick, min(len(pick), 9000), replace=False):
        q = at[::7][i]
        draw(1, q, np.array((q[0] * 8, .9, .12)) + dice.normal(0, .07, 3), dice.uniform(.007, .016), .5 + .5 * near4[i], 6, .25)
    b = beard_mask(at)
    b = np.where(at[:, 1] < EARS[:, 1].min() + .012, b, 0)
    pick = np.where(dice.random(len(at)) < b)[0]
    for i in dice.choice(pick, min(len(pick), 15000), replace=False):
        q = at[i]
        over = q[2] > MOUTH[2] + .003 and abs(q[0]) < .032
        draw(3, q, np.array((np.sign(q[0]) * 1.0 if over else q[0] * 6, .15, -1.0)) + dice.normal(0, .22, 3), dice.uniform(.0016, .0036), dice.uniform(.45, 1), 3)
    im = bpy.data.images.new('DeepFaceHair', SIZE, SIZE, alpha=True)
    im.colorspace_settings.name, im.alpha_mode = 'Non-Color', 'CHANNEL_PACKED'
    im.pixels.foreach_set(np.clip(sheet, 0, 1).ravel())
    im.file_format = 'PNG'
    im.save(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), '../unity/Assets/Photo/DeepFaceHair.png'))
    print('PEOPLE hairs on the skin', sheet.reshape(-1, 4).mean(0).round(4))


if os.environ.get('PEOPLE_FAST') in (None, 'hair'):  # PEOPLE_FAST=hair draws the hairs again and leaves the skins
    painted_hair()
bpy.context.scene.render.image_settings.quality = 88
ready = os.path.join(where, 'people.bytes')
if os.environ.get('PEOPLE_FAST') and os.path.exists(ready):  # the skins did not change, take the ready ones
    with gzip.open(ready, 'rb') as f:
        header['skins'] = json.loads(f.read(struct.unpack('<i', f.read(4))[0]))['skins']
for age in () if header['skins'] else ('young', 'middleage', 'old'):
    aged = {'young': 0, 'middleage': .14, 'old': .8}[age]
    for race, light in (('caucasian', 'lightskinned'), ('asian', 'lightskinned'), ('african', 'darkskinned')):
        for sex in ('male', 'female'):
            folder = os.path.join(PACK, 'skins', f'{age}_{race}_{sex}')
            img = bpy.data.images.load(os.path.join(folder, sorted(x for x in os.listdir(folder) if 'diffuse' in x and x.endswith('.png'))[0]))
            if img.size[0] != SIZE:
                img.scale(SIZE, SIZE)
            whole = np.empty(SIZE * SIZE * 4, np.float32)
            img.pixels.foreach_get(whole)
            whole = whole.reshape(SIZE, SIZE, 4)
            px = whole[(face[:, 1] * (SIZE - 1)).astype(int) % SIZE, (face[:, 0] * (SIZE - 1)).astype(int) % SIZE, :3]
            skin = whole[..., :3] + (whole[..., :3] - blurred(whole[..., :3], 9)) * (.3 + 1.3 * aged)
            skin = skin * (1 - .62 * aged * LINES[..., None] * np.array((.8, 1, 1.05))) + np.clip(RIDGE, 0, 1)[..., None] * .07 * aged
            whole[..., :3] = np.where(near[..., None], np.clip(skin, 0, 1), np.median(px, axis=0))
            img.pixels.foreach_set(whole.ravel())
            name = f'{age}_{race}_{sex}'
            header['skins'].append(dict(name=name, mean=to(np.median(px, axis=0))))  # the usual colour of the face, sRGB
            img.filepath_raw, img.file_format = os.path.join(where, name + '.jpg'), 'JPEG'
            img.save(quality=88)
text = json.dumps(header, separators=(',', ':')).encode()
text += b' ' * (-len(text) % 4)
with open(os.path.join(where, 'people.bytes'), 'wb') as f:
    f.write(gzip.compress(struct.pack('<i', len(text)) + text + blob, 6, mtime=0))
print('PEOPLE file', round((len(text) + len(blob)) / 1e6, 2), 'MB', {q['name']: q['count'] for q in header['parts']})
