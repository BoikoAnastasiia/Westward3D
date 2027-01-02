"""Ready movements of a whole body for the game: GLB files with the Manny skeleton -> unity/Assets/Resources/Motions/*.bytes.

The movements come from the free library of Cosindra MotionSmith (licence: games, also commercial, no credit needed; the raw files may not be
published on their own, so they stay in .work/motion and are not in git). Run: python3 source/motions.py
For every frame we keep where the bones look, already in the axes of our skeleton, and the weapon in the hand."""
import json, math, struct, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
RAW, OUT = ROOT / '.work/motion', ROOT / 'unity/Assets/Resources/Motions'


def mul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)


def inv(q): return (-q[0], -q[1], -q[2], q[3])
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def dot(a, b): return sum(x * y for x, y in zip(a, b))
def add(a, b): return tuple(x + y for x, y in zip(a, b))
def sub(a, b): return tuple(x - y for x, y in zip(a, b))
def times(a, k): return tuple(x * k for x in a)
def unit(a): k = math.sqrt(dot(a, a)) or 1; return tuple(x / k for x in a)
def turn(q, v): t = times(cross(q[:3], v), 2); return add(add(v, times(t, q[3])), cross(q[:3], t))


def look(z, y):
    """The turn that puts the z axis along z and y as near to y as it can (as Quaternion.LookRotation)."""
    z = unit(z); x = unit(cross(y, z)); y = cross(z, x)
    m00, m11, m22 = x[0], y[1], z[2]; t = m00 + m11 + m22
    if t > 0: s = math.sqrt(t + 1) * 2; return unit(((y[2] - z[1]) / s, (z[0] - x[2]) / s, (x[1] - y[0]) / s, s / 4))
    if m00 > m11 and m00 > m22: s = math.sqrt(1 + m00 - m11 - m22) * 2; return unit((s / 4, (y[0] + x[1]) / s, (z[0] + x[2]) / s, (y[2] - z[1]) / s))
    if m11 > m22: s = math.sqrt(1 + m11 - m00 - m22) * 2; return unit(((y[0] + x[1]) / s, s / 4, (z[1] + y[2]) / s, (z[0] - x[2]) / s))
    s = math.sqrt(1 + m22 - m00 - m11) * 2; return unit(((z[0] + x[2]) / s, (z[1] + y[2]) / s, s / 4, (x[1] - y[0]) / s))


def hang(along, bend):
    """A limb hangs along minus y, its joint bends towards z (as Skeleton.Hang)."""
    a = unit(along); return look(sub(bend, times(a, dot(bend, a))), times(a, -1))


class Glb:
    def __init__(self, path):
        b = path.read_bytes(); n = struct.unpack('<I', b[12:16])[0]; self.g = json.loads(b[20:20 + n]); self.bin = b[28 + n:]
        self.nodes = self.g['nodes']; self.id = {x.get('name'): i for i, x in enumerate(self.nodes)}; self.up = {c: i for i, x in enumerate(self.nodes) for c in x.get('children', [])}
        self.info = self.g['asset']['extras']['motionsmith']

    def read(self, k):
        a = self.g['accessors'][k]; v = self.g['bufferViews'][a['bufferView']]; n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]; kind, size = {5126: ('f', 4), 5123: ('H', 2), 5125: ('I', 4), 5121: ('B', 1)}[a['componentType']]
        at, step = v.get('byteOffset', 0) + a.get('byteOffset', 0), v.get('byteStride', n * size)
        return [struct.unpack_from('<' + kind * n, self.bin, at + i * step) for i in range(a['count'])]

    def frames(self, name, fps=30):
        """Places and turns of all nodes in the world, frame by frame, in the left-handed axes of Unity."""
        anim = next(a for a in self.g['animations'] if a['name'] == name); tracks = {}; last = 0
        for c in anim['channels']:
            s = anim['samplers'][c['sampler']]; t = [x[0] for x in self.read(s['input'])]; tracks[c['target']['node'], c['target']['path']] = (t, self.read(s['output'])); last = max(last, t[-1])
        def at(node, path, t, usual):
            if (node, path) not in tracks: return tuple(self.nodes[node].get(path, usual))
            ts, vs = tracks[node, path]
            if t <= ts[0]: return vs[0]
            if t >= ts[-1]: return vs[-1]
            i = max(k for k in range(len(ts)) if ts[k] <= t + 1e-6)
            if i + 1 >= len(ts): return vs[-1]
            k = (t - ts[i]) / (ts[i + 1] - ts[i]); a, b = vs[i], vs[i + 1]
            if path == 'rotation' and dot(a, b) < 0: b = times(b, -1)
            v = tuple(x + (y - x) * k for x, y in zip(a, b)); return unit(v) if path == 'rotation' else v
        out = []
        for f in range(round(last * fps) + 1):
            done = {}
            def world(i):
                if i not in done:
                    p, q, s = (at(i, 'translation', f / fps, (0, 0, 0)), at(i, 'rotation', f / fps, (0, 0, 0, 1)), at(i, 'scale', f / fps, (1, 1, 1)))
                    if i in self.up: P, Q, S = world(self.up[i]); p, q, s = add(P, turn(Q, times(p, S))), mul(Q, q), S * s[0]
                    else: s = s[0]
                    done[i] = (p, q, s)
                return done[i]
            for i in range(len(self.nodes)): world(i)
            out.append({self.nodes[i].get('name'): ((-p[0], p[1], p[2]), (q[0], -q[1], -q[2], q[3])) for i, (p, q, _) in done.items()})
        return out


# The barrel in the axes of the right hand, as the library puts its weapons there (found from the long side of the meshes).
GUN = (0.865, 0.49, 0.06)
# name: file, what is in the hands, the frames we take, the frame of the shot (the weapon looks straight ahead there), does the left hand hold the weapon too
CLIPS = {
    'rise': ('prone_to_crouch_aim_take1_with_prop', 'rifle', 0, 90, 88),
    'rifle': ('rifle_fire_take5_with_prop', 'rifle', 0, 30, 3),
    'draw': ('pistol_quick_draw_take1_with_prop', 'pistol', 0, 46, 24),
    'bow': ('bow_shot_take5', 'bow', 0, 66, 45),
    'cover': ('cover_crouch_idle_take1_with_prop', 'rifle', 0, 120, 0),
}
FRONT, UP = (0, 0, 1), (0, 1, 0)


def bake(name):
    """One frame is 96 numbers: hips 3, both ankles 6, then the turns of hips, torso, chest, neck, head (20), for the left and the right side collar, arm,
    fore, hand, thigh, shin, foot (28 each), fingers and toes (2 each), the barrel 3, its upper side 3, does the left hand hold 1."""
    file, thing, first, last, shot = CLIPS[name]; g = Glb(RAW / f'Cosindra_{file}.glb'); rest = g.frames('TPose')[0]; fr = g.frames(g.info['clip'])
    P = lambda f, b: f[b][0]
    limbs = {}
    for s in 'lr':
        for bone, a, b in (('upperarm', 'upperarm', 'lowerarm'), ('lowerarm', 'lowerarm', 'hand'), ('hand', 'hand', 'middle_01'), ('thigh', 'thigh', 'calf'), ('calf', 'calf', 'foot')):
            limbs[bone + '_' + s] = hang(sub(P(rest, b + '_' + s), P(rest, a + '_' + s)), FRONT)
    def body(f, b): return mul(f[b][1], inv(rest[b][1]))
    def limb(f, b): return mul(body(f, b), limbs[b])
    at = fr[shot]
    if thing == 'bow': aim, hand = unit(sub(P(at, 'hand_l'), P(at, 'hand_r'))), 'hand_l'
    else: aim, hand = turn(at['hand_r'][1], unit(GUN)), 'hand_r'
    own = turn(inv(at[hand][1]), aim); top = turn(inv(at[hand][1]), unit(sub(UP, times(aim, dot(UP, aim)))))
    if name == 'cover': top = turn(inv(at[hand][1]), unit(sub(unit((0.25, 1, -0.3)), times(aim, dot(unit((0.25, 1, -0.3)), aim)))))
    yaw = -math.atan2(aim[0], aim[2]) if name != 'cover' else 0; Y = (0, math.sin(yaw / 2), 0, math.cos(yaw / 2)); zero = P(fr[last], 'pelvis'); zero = (zero[0], 0, zero[2])
    k = 1 / P(rest, 'pelvis')[1]; out = []
    for f in fr[first:last + 1]:
        row = []; spot = lambda b: times(turn(Y, sub(P(f, b), zero)), k); put = lambda q: row.extend(mul(Y, q))
        row += spot('pelvis') + spot('foot_l') + spot('foot_r')
        for b in ('pelvis', 'spine_02', 'spine_05', 'neck_02', 'head'): put(body(f, b))
        for s in 'lr':
            row += mul(inv(body(f, 'spine_05')), body(f, 'clavicle_' + s))
            for b in ('upperarm_', 'lowerarm_', 'hand_', 'thigh_', 'calf_'): put(limb(f, b + s))
            put(body(f, 'foot_' + s))
        for s in 'lr':
            a, b, c = (P(f, f'{x}_{s}') for x in ('hand', 'middle_01', 'middle_02')); row.append(math.degrees(math.acos(max(-1, min(1, dot(unit(sub(b, a)), unit(sub(c, b))))))))
            local = mul(inv(body(f, 'foot_' + s)), body(f, 'ball_' + s)); row.append(math.degrees(2 * math.atan2(local[0], local[3])))
        along, high = turn(f[hand][1], own), turn(f[hand][1], top); row += turn(Y, along) + turn(Y, high)
        gap = sub(P(f, 'hand_l'), P(f, 'hand_r')); off = math.sqrt(dot(sub(gap, times(along, dot(gap, along))), sub(gap, times(along, dot(gap, along))))); row.append(max(0, min(1, (0.26 - off) / 0.05)) if thing == 'rifle' and dot(gap, along) > 0.1 else 0); out.append(row)
    # A quaternion and its opposite are the same turn: neighbours must have the same sign, or the blend between two frames goes the long way round.
    for a, b in zip(out, out[1:]):
        for q in list(range(9, 29, 4)) + list(range(29, 85, 4)):
            if dot(a[q:q + 4], b[q:q + 4]) < 0: b[q:q + 4] = times(b[q:q + 4], -1)
    hold = [r[-1] for r in out]
    for i, r in enumerate(out): near = hold[max(0, i - 3):i + 4]; r[-1] = sum(near) / len(near)
    OUT.mkdir(parents=True, exist_ok=True); (OUT / f'{name}.bytes').write_bytes(struct.pack('<iii', len(out), len(out[0]), shot - first) + b''.join(struct.pack(f'<{len(r)}f', *r) for r in out))
    print(name, len(out), 'frames', len(out[0]), 'numbers, turned by', round(math.degrees(yaw)), 'left hand', [round(r[-1], 1) for r in out[::10]], 'barrel', [tuple(round(x, 2) for x in r[-7:-4]) for r in out[::30]])


if __name__ == '__main__':
    for name in sys.argv[1:] or CLIPS: bake(name)
