# Reads a .glb by hand: its bones, skin and clips as numpy arrays. Matrices are column vectors' (p' = M p), quaternions x y z w.
import json, struct, numpy as np

KIND = {5120: 'i1', 5121: 'u1', 5122: 'i2', 5123: 'u2', 5125: 'u4', 5126: 'f4'}
WIDE = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}


def mul(a, b):
    a, b = np.asarray(a, float), np.asarray(b, float)
    ax, ay, az, aw = np.moveaxis(a, -1, 0); bx, by, bz, bw = np.moveaxis(b, -1, 0)
    return np.stack([aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz], -1)


def inv(q): return np.asarray(q, float) * [-1, -1, -1, 1]


def rot(q, v):
    q, v = np.asarray(q, float), np.asarray(v, float)
    t = 2 * np.cross(q[..., :3], v)
    return v + q[..., 3:] * t + np.cross(q[..., :3], t)


def norm(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def about(axis, angle):
    angle = np.asarray(angle, float)[..., None]
    return np.concatenate([norm(np.asarray(axis, float)) * np.sin(angle / 2), np.cos(angle / 2)], -1)


# the shortest turn that takes one way to the other
def between(a, b):
    a, b = np.broadcast_arrays(norm(np.asarray(a, float)), norm(np.asarray(b, float)))
    w = 1 + (a * b).sum(-1, keepdims=True)
    return norm(np.concatenate([np.cross(a, b), w], -1))


def mix(a, b, t):
    a, b = np.asarray(a, float), np.asarray(b, float)
    d = (a * b).sum(-1, keepdims=True)
    b = np.where(d < 0, -b, b)
    return norm(a + (b - a) * t)


def matrix(p, q, s=1):
    q = np.asarray(q, float)
    m = np.zeros(np.broadcast_shapes(np.shape(p)[:-1], q.shape[:-1]) + (4, 4))
    for i in range(3): m[..., :3, i] = rot(q, np.eye(3)[i]) * (s if np.isscalar(s) else np.asarray(s)[..., i:i + 1])
    m[..., :3, 3] = p
    m[..., 3, 3] = 1
    return m


class Glb:
    def __init__(self, path):
        b = open(path, 'rb').read()
        n = struct.unpack('<I', b[12:16])[0]
        self.g, self.bin = json.loads(b[20:20 + n]), b[28 + n:]
        N = self.g['nodes']
        self.names = [x.get('name', str(i)) for i, x in enumerate(N)]
        self.parent = np.full(len(N), -1)
        for i, x in enumerate(N):
            for c in x.get('children', []): self.parent[c] = i
        self.p, self.q, self.s = np.zeros((len(N), 3)), np.tile([0., 0, 0, 1], (len(N), 1)), np.ones((len(N), 3))
        for i, x in enumerate(N):
            if 'matrix' in x:
                m = np.array(x['matrix']).reshape(4, 4).T
                self.p[i], self.s[i] = m[:3, 3], np.linalg.norm(m[:3, :3], axis=0)
                r = m[:3, :3] / self.s[i]
                w = np.sqrt(max(0, 1 + np.trace(r))) / 2
                if w > 1e-4: self.q[i] = [(r[2, 1] - r[1, 2]) / 4 / w, (r[0, 2] - r[2, 0]) / 4 / w, (r[1, 0] - r[0, 1]) / 4 / w, w]
                else:
                    a = np.argmax(np.diag(r)); u, v = (a + 1) % 3, (a + 2) % 3
                    t = np.sqrt(1 + r[a, a] - r[u, u] - r[v, v]) * 2
                    self.q[i, a], self.q[i, u], self.q[i, v], self.q[i, 3] = t / 4, (r[u, a] + r[a, u]) / t, (r[v, a] + r[a, v]) / t, (r[v, u] - r[u, v]) / t
            if 'translation' in x: self.p[i] = x['translation']
            if 'rotation' in x: self.q[i] = x['rotation']
            if 'scale' in x: self.s[i] = x['scale']
        # parents before their children
        self.order = []
        todo = [i for i in range(len(N)) if self.parent[i] < 0]
        while todo:
            i = todo.pop(0)
            self.order.append(i)
            todo += N[i].get('children', [])

    def acc(self, i):
        a = self.g['accessors'][i]; v = self.g['bufferViews'][a['bufferView']]
        w, d = WIDE[a['type']], np.dtype(KIND[a['componentType']])
        at, step = v.get('byteOffset', 0) + a.get('byteOffset', 0), v.get('byteStride') or w * d.itemsize
        r = np.ndarray((a['count'], w), d, self.bin, at, (step, d.itemsize))
        r = r.astype(float) / np.iinfo(d).max if a.get('normalized') else np.array(r)
        return r[:, 0] if w == 1 else r

    def find(self, start): return next(i for i, n in enumerate(self.names) if n.startswith(start))

    # a clip at these moments: every bone's own place, turn and size
    def clip(self, name, times):
        a = next(a for a in self.g['animations'] if a['name'] == name)
        P, Q, S = (np.repeat(x[None], len(times), 0) for x in (self.p, self.q, self.s))
        for c in a['channels']:
            s, path = a['samplers'][c['sampler']], c['target']['path']
            t, v = self.acc(s['input']).astype(float), self.acc(s['output']).astype(float)
            if s.get('interpolation') == 'CUBICSPLINE': v = v[1::3]
            if len(t) == 1: r = np.repeat(v[:1], len(times), 0)
            else:
                k = np.clip(np.searchsorted(t, times, 'right') - 1, 0, len(t) - 2)
                f = np.clip((times - t[k]) / (t[k + 1] - t[k]), 0, 1)[:, None]
                r = mix(v[k], v[k + 1], f) if path == 'rotation' else v[k] + (v[k + 1] - v[k]) * f
            {'translation': P, 'rotation': Q, 'scale': S}[path][:, c['target']['node']] = r
        return P, Q, S

    def length(self, name):
        a = next(a for a in self.g['animations'] if a['name'] == name)
        return max(float(self.acc(s['input']).max()) for s in a['samplers'])

    # where the bones are in the whole model
    def world(self, P, Q, S):
        M = matrix(P, Q, S)
        for i in self.order:
            if self.parent[i] >= 0: M[..., i, :, :] = M[..., self.parent[i], :, :] @ M[..., i, :, :]
        return M
