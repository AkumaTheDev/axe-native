# The white tiger's moves. Axe played a walk of its own making and a gallop taken over without the cat's long hind feet; here every
# move is taken over from the two animated tigers Axe used (see CREDITS.md), bone by bone: the paws first, then the legs up from them.
# A paw that carries weight lies flat and goes back at one speed, so the game can hold it still on the ground.
# python tiger.py <folder with the three .glb> <Models/tiger_mesh.bytes> <Resources/tiger/moves.bytes>
import sys, struct, numpy as np
from glb import *

SRC = {'pelvis': 'Bip01 Pelvis', 'sp0': 'Bip01 Spine_', 'sp1': 'Bip01 Spine1', 'sp2': 'Bip01 Spine2', 'neck': 'Bip01 Neck', 'head': 'Bip01 Head_',
       't0': 'Bip01 Tail_', 't1': 'Bip01 Tail1', 't2': 'Bip01 Tail2', 't3': 'Bip01 Tail3'}
for s in 'LR':
    for k, n in (('hip', 'Thigh'), ('knee', 'Calf'), ('ankle', 'HorseLink'), ('ball', 'Foot'), ('toe', 'Toe0_'), ('blade', 'Clavicle'),
                 ('Fhip', 'UpperArm'), ('Fknee', 'Forearm'), ('Fankle', 'Hand'), ('Fball', 'Finger0_'), ('Ftoe', 'Finger0Nub')): SRC[k + s] = f'Bip01 {s} {n}'
LEGS = ('LH', 'RH', 'LF', 'RF')
# as large as Axe had it (its server's tigerScale); and a larger cat moves its legs slower: by the root of that
BIG = 1.5; SLOW = BIG ** .5
FPS = 48          # keys in one round of a gait
UP = np.array([0, 1., 0]); AHEAD = np.array([0, 0, 1.]); SIDE = np.array([1., 0, 0])


def smooth(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)


# a round line drawn softer
def soft(v, w):
    n = len(v); f = np.fft.rfft(v, axis=0); k = np.arange(len(f))
    return np.fft.irfft(f * np.exp(-(k * w) ** 2 / 2).reshape((-1,) + (1,) * (v.ndim - 1)), n, axis=0)


class Source:
    # places and turns of a tiger's joints, made to look along +z with the hips at 89.28
    def __init__(self, path, big):
        self.G = G = Glb(path)
        self.I = {k: G.find(v) for k, v in SRC.items()}
        M = G.world(G.p, G.q, G.s)
        f = M[self.I['neck'], :3, 3] - M[self.I['pelvis'], :3, 3]
        f[1] = 0
        self.R, self.big = between(norm(f), AHEAD), big
        self.rest = {k: norm(mul(self.R, self.turn(M[i]))) for k, i in self.I.items()}
        self.restp = {k: rot(self.R, M[i, :3, 3]) * big for k, i in self.I.items()}

    @staticmethod
    def turn(m):
        r = m[..., :3, :3] / np.linalg.norm(m[..., :3, :3], axis=-2, keepdims=True)
        w = np.sqrt(np.maximum(0, 1 + r[..., 0, 0] + r[..., 1, 1] + r[..., 2, 2])) / 2
        x = np.sqrt(np.maximum(0, 1 + r[..., 0, 0] - r[..., 1, 1] - r[..., 2, 2])) / 2
        y = np.sqrt(np.maximum(0, 1 - r[..., 0, 0] + r[..., 1, 1] - r[..., 2, 2])) / 2
        z = np.sqrt(np.maximum(0, 1 - r[..., 0, 0] - r[..., 1, 1] + r[..., 2, 2])) / 2
        a = np.stack([x, y, z, w], -1)
        # signs from whichever of the four is surest
        s = np.stack([np.stack([x, (r[..., 0, 1] + r[..., 1, 0]), (r[..., 0, 2] + r[..., 2, 0]), (r[..., 2, 1] - r[..., 1, 2])], -1),
                      np.stack([(r[..., 0, 1] + r[..., 1, 0]), y, (r[..., 1, 2] + r[..., 2, 1]), (r[..., 0, 2] - r[..., 2, 0])], -1),
                      np.stack([(r[..., 0, 2] + r[..., 2, 0]), (r[..., 1, 2] + r[..., 2, 1]), z, (r[..., 1, 0] - r[..., 0, 1])], -1),
                      np.stack([(r[..., 2, 1] - r[..., 1, 2]), (r[..., 0, 2] - r[..., 2, 0]), (r[..., 1, 0] - r[..., 0, 1]), w], -1)], -2)
        k = np.argmax(a, -1)
        pick = np.take_along_axis(s, k[..., None, None], -2)[..., 0, :]
        return norm(np.where(pick < 0, -1, 1) * a)

    def clip(self, name, n):
        L = self.G.length(name)
        M = self.G.world(*self.G.clip(name, np.arange(n) * L / n))
        p = {k: rot(self.R, M[:, i, :3, 3]) * self.big for k, i in self.I.items()}
        turned = {k: mul(mul(self.R, self.turn(M[:, i])), inv(self.rest[k])) for k, i in self.I.items()}
        return L, p, turned


class Cat:
    def __init__(self, path):
        self.G = G = Glb(path)
        self.J = [int(j) for j in G.g['skins'][0]['joints']]
        root = G.find('Root_117')
        M = np.linalg.inv(G.world(G.p, G.q, G.s)[root]) @ G.world(G.p, G.q, G.s)
        self.M, self.wp, self.wq = M, M[:, :3, 3], Source.turn(M)
        f = G.find
        self.root, self.chest, self.head = f('c_root_01'), f('c_chest_00'), f('c_head_00')
        self.spine = [f(f'c_spine_0{i}') for i in range(4)]
        self.neck = [f(f'c_neck_0{i}') for i in range(3)]
        self.tail = [f(f'c_tail_0{i}') for i in range(8)]
        self.blade = {'L': f('l_scapula'), 'R': f('r_scapula')}
        self.leg = {}
        for k in LEGS:
            s, F = k[0].lower(), 'Front' if k[1] == 'F' else ''
            self.leg[k] = [f(f'{s}_femurRibbon{F}_00'), f(f'{s}_tibiaRibbon{F}_00'), f(f'{s}_foot{F}_00'), f(f'{s}_ball{F}_00'), f(f'{s}_toes{F}_00')]
        self.jaw = f('c_jaw')
        # the bones the moves turn, parents first; the ones between are straight
        self.moved = [i for i in G.order if i in {self.root, self.chest, self.head, *self.spine, *self.neck, *self.tail, *self.blade.values(), *[j for v in self.leg.values() for j in v]}]
        # the skin, hung on the bones
        a = G.g['meshes'][0]['primitives'][0]
        A = a['attributes']
        self.v, self.vn, self.uv = G.acc(A['POSITION']).astype(float), G.acc(A['NORMAL']).astype(float), G.acc(A['TEXCOORD_0']).astype(float)
        self.vj, self.vw = G.acc(A['JOINTS_0']).astype(int), G.acc(A['WEIGHTS_0']).astype(float)
        self.vw /= self.vw.sum(1, keepdims=True)
        self.tri = G.acc(a['indices']).astype(int).reshape(-1, 3)
        self.bind = G.acc(G.g['skins'][0]['inverseBindMatrices']).astype(float).reshape(-1, 4, 4).transpose(0, 2, 1)

    def lengths(self, k): return [np.linalg.norm(self.wp[b] - self.wp[a]) for a, b in zip(self.leg[k], self.leg[k][1:])]


def knee_at(hip, ankle, a, b, pole):
    to = ankle - hip
    c = np.linalg.norm(to, axis=-1, keepdims=True)
    d = to / c
    far = np.maximum(0, c[..., 0] - (a + b) * .995)
    c = np.minimum(c, (a + b) * .995)
    along = (a * a + c * c - b * b) / (2 * c)
    up = np.sqrt(np.maximum(0, a * a - along ** 2))
    pole = norm(pole - d * (pole * d).sum(-1, keepdims=True))
    return hip + d * along + pole * up, hip + d * c, far


class Move:
    def __init__(self, cat, n):
        self.cat, self.n = cat, n
        G = cat.G
        self.P, self.Q = np.repeat(cat.wp[None], n, 0).copy(), np.repeat(cat.wq[None], n, 0).copy()
        self.down = np.zeros((n, 4))
        self.speed = 0.

    # a bone where its parent takes it, turned by this much from rest, seen in the whole tiger
    def put(self, i, by, shift=0):
        G, c = self.cat.G, self.cat
        p = G.parent[i]
        d = mul(self.Q[:, p], inv(c.wq[p])) if i != c.root else np.tile([0., 0, 0, 1], (self.n, 1))
        base = c.wp[p] if i != c.root else c.wp[i]
        self.P[:, i] = (self.P[:, p] if i != c.root else np.repeat(c.wp[i][None], self.n, 0)) + rot(d, np.repeat((c.wp[i] - base)[None], self.n, 0)) + shift
        self.Q[:, i] = mul(by, np.repeat(c.wq[i][None], self.n, 0))

    # the legs, up from the paws: toes' place, and which way the paw and the long foot lie
    def legs(self, toes, paw, long, pole, hips):
        c = self.cat
        self.short = 0
        for k in LEGS:
            f, t, a, b, o = c.leg[k]
            l = c.lengths(k)
            ball = toes[k] - paw[k] * l[3]
            ankle = ball - long[k] * l[2]
            knee, got, far = knee_at(hips[k], ankle, l[0], l[1], pole[k])
            self.short = max(self.short, float((far * self.down[:, LEGS.index(k)]).max()))
            ankle = got
            ball = np.where(far[:, None] > 0, ankle + norm(ball - ankle) * l[2], ball)
            pts = [hips[k], knee, ankle, ball, ball + paw[k] * l[3]]
            for i, j in enumerate(c.leg[k][:4]):
                n = c.leg[k][i + 1]
                self.P[:, j] = pts[i]
                self.Q[:, j] = mul(between(np.repeat((c.wp[n] - c.wp[j])[None], self.n, 0), pts[i + 1] - pts[i]), np.repeat(c.wq[j][None], self.n, 0))
            self.P[:, o] = pts[4]
            # the claws go with the paw, only half as steep
            self.Q[:, o] = mul(mix(np.tile([0., 0, 0, 1], (self.n, 1)), between(np.repeat((c.wp[o] - c.wp[b])[None], self.n, 0), paw[k]), .6), np.repeat(c.wq[o][None], self.n, 0))

    # each bone seen from its parent, as the game wants it
    def local(self):
        c, G = self.cat, self.cat.G
        P, Q = {}, {}
        # where the straight bones between are taken
        W, WP = {}, {}
        for i in G.order:
            if i in c.moved: W[i], WP[i] = self.Q[:, i], self.P[:, i]
            elif G.parent[i] in W:
                p = G.parent[i]
                W[i] = mul(W[p], np.repeat(mul(inv(c.wq[p]), c.wq[i])[None], self.n, 0)); WP[i] = WP[p] + rot(W[p], np.repeat(rot(inv(c.wq[p]), c.wp[i] - c.wp[p])[None], self.n, 0))
        for i in c.moved:
            p = G.parent[i]
            if i == c.root: pq, pp = np.tile(c.wq[p], (self.n, 1)), np.tile(c.wp[p], (self.n, 1))
            else: pq, pp = W[p], WP[p]
            Q[i] = norm(mul(inv(pq), self.Q[:, i])); P[i] = rot(inv(pq), self.P[:, i] - pp)
        return P, Q


    # the whole skin at some keys
    def skin(self, keys):
        c, G = self.cat, self.cat.G
        P, Q = self.local()
        p, q = np.repeat(G.p[None], len(keys), 0), np.repeat(G.q[None], len(keys), 0)
        for i in c.moved: p[:, i], q[:, i] = P[i][keys], Q[i][keys]
        M = G.world(p, q, np.repeat(G.s[None], len(keys), 0))
        r = G.find('Root_117')
        M = np.linalg.inv(M[:, r])[:, None] @ M
        out = []
        for m in M:
            B = m[c.J] @ c.bind
            out.append(np.einsum('vk,vkij,vj->vi', c.vw, B[c.vj], np.c_[c.v, np.ones(len(c.v))])[:, :3])
        return np.array(out)


NONE = np.array([0., 0, 0, 1])
def part(q, w): return mix(np.broadcast_to(NONE, q.shape), q, w)


# where in the round a paw carries weight: low, and going back as fast as the ground does
def weighs(toe, L, low):
    n = len(toe)
    v = np.gradient(np.concatenate([toe[-2:], toe, toe[:2]])[:, 2])[2:-2] * n / L
    down = toe[:, 1] < toe[:, 1].min() + low
    fast = np.median(v[down])
    on = down & (np.abs(v - fast) < .45 * abs(fast) + 12)
    # the longest run only
    best, run, end = 0, 0, 0
    for i in range(2 * n):
        run = run + 1 if on[i % n] else 0
        if best < run <= n: best, end = run, i
    return (end - best + 1) % n, best, fast


def gait(cat, src, name, low, stride=1., lift=1., tail=1., sink=0., turnout=1., phase=None, cycle=None, bob=0., flex=1., nod=0.):
    n = FPS
    L, p, D = src.clip(name, n)
    m = Move(cat, n)
    feet = {k: ('toe' if k[1] == 'H' else 'Ftoe') + k[0] for k in LEGS}
    carry = {k: weighs(p[('toe' if k[1] == 'H' else 'Fball') + k[0]], L, low if k[1] == 'H' else low * 1.25) for k in LEGS}
    scale = {k: sum(cat.lengths(k)[:3]) / sum(np.linalg.norm(src.restp[a + k[0]] - src.restp[b + k[0]]) for a, b in zip(*[(('hip', 'knee', 'ankle'), ('knee', 'ankle', 'ball')) if k[1] == 'H' else (('Fhip', 'Fknee', 'Fankle'), ('Fknee', 'Fankle', 'Fball'))][0])) for k in LEGS}
    # one ground speed for all four
    fast = float(np.median([carry[k][2] * scale[k] for k in LEGS])) * stride
    m.speed, m.L = -fast / 100, L
    # the round begins when the left hind paw comes down
    first = carry['LH'][0]
    roll = lambda x, by=0: np.roll(x, -int(round(by)), 0)
    off = {k: first for k in LEGS}
    if phase:
        for k in LEGS: off[k] = (carry[k][0] - phase[k] * n)
        if cycle: m.L = cycle; m.speed *= L / cycle
        fast = -m.speed * 100
    for k in SRC:
        if any(k.endswith(s) for s in 'LR'): continue
        D[k] = roll(D[k], first)
    P = {k: roll(v, first) for k, v in p.items()}
    # the body: every joint turned from its rest as the animator's is from its own
    w = 2 * np.pi * np.arange(n) / n
    rise = np.stack([0 * w, (P['pelvis'][:, 1] - P['pelvis'][:, 1].mean()) * .8 * lift - sink + bob * np.sin(2 * w + .6), (P['pelvis'][:, 2] - P['pelvis'][:, 2].mean()) * .8], -1)
    if phase: D['pelvis'] = part(D['pelvis'], .7)
    f = lambda k, v=flex: part(D[k], v)
    m.put(cat.root, f('pelvis'), rise)
    for i, q in zip(cat.spine, (mix(f('pelvis'), f('sp0'), .5), f('sp0'), f('sp1'), mix(f('sp1'), f('sp2'), .5))): m.put(i, q)
    m.put(cat.chest, f('sp2'))
    # his neck is carried higher than theirs: brought down (degrees) with the head still looking ahead
    low = lambda q, v: mul(np.repeat(about(SIDE, np.radians(nod * v))[None], n, 0), q)
    for i, q in zip(cat.neck, (low(mix(f('sp2'), f('neck'), .55), .6), low(f('neck'), 1), low(mix(f('neck'), f('head'), .5), .8))): m.put(i, q)
    m.put(cat.head, low(f('head'), .35))
    joints = [f('t0', tail), f('t1', tail), f('t2', tail), f('t3', tail)]
    for j, i in enumerate(cat.tail):
        x = j * 3 / 7; a = min(2, int(x))
        m.put(i, mix(joints[a], joints[a + 1], x - a))
    toes, paw, long, pole, hips = {}, {}, {}, {}, {}
    for j, k in enumerate(LEGS):
        s, F = k[0], '' if k[1] == 'H' else 'F'
        q = {a: roll(p[F + a + s], off[k]) for a in ('hip', 'knee', 'ankle', 'ball', 'toe')}
        z = scale[k]
        a, many, _ = carry[k]
        a = int(round(a - off[k])) % n
        # the hip joint, and in front the whole shoulder that slides along the ribs
        c = cat.leg[k][0]
        if F:
            d = mul(m.Q[:, cat.chest], inv(cat.wq[cat.chest]))
            rib = lambda x, t: rot(inv(t), x - roll(p['sp2'], off[k]))
            slide = rib(q['hip'], roll(src.clip(name, n)[2]['sp2'], off[k]))
            slide = (slide - slide.mean(0)) * z * .75
            slide[:, 0] *= .3
            hips[k] = m.P[:, cat.chest] + rot(d, cat.wp[c] - cat.wp[cat.chest] + slide)
            m.put(cat.blade[s], mul(d, part(mul(inv(roll(src.clip(name, n)[2]['sp2'], off[k])), roll(src.clip(name, n)[2]['blade' + s], off[k])), .55)), rot(d, slide * .5))
        else: hips[k] = m.P[:, cat.root] + rot(mul(m.Q[:, cat.root], inv(cat.wq[cat.root])), np.repeat((cat.wp[c] - cat.wp[cat.root])[None], n, 0))
        # how the paw goes in its round, seen from the still hip
        way = q['toe'] - (roll(P['pelvis'] * 0, 0) + src.restp[F + 'hip' + s])
        if name != 'Run' or 'x' in s: pass
        low0 = np.sort(q['toe'][:, 1])[: max(3, many // 2)].mean()
        go = np.stack([(q['toe'][:, 0] - q['toe'][:, 0].mean()) * z * .5, np.maximum(0, q['toe'][:, 1] - low0) * z * lift, (q['toe'][:, 2] - q['toe'][:, 2].mean()) * z * stride], -1)
        # carrying: flat, straight, at the ground's speed; swinging: from there to there
        idx = (a + np.arange(n)) % n
        u = np.arange(n)
        flat = go[idx].copy()
        mid = (many - 1) / 2
        step = fast * m.L / n
        zc = flat[: many, 2].mean()
        line = zc + (u - mid) * step
        e0, e1 = line[many - 1] - flat[many - 1, 2], line[0] - flat[0, 2]
        t = np.clip((u - (many - 1)) / (n - many + 1), 0, 1)
        flat[:, 2] = np.where(u < many, line, flat[:, 2] + e0 * (1 - smooth(t)) + e1 * smooth(t))
        flat[:, 1] = np.where(u < many, 0, flat[:, 1] * smooth(np.minimum(t, 1 - t) * 5))
        xs = flat[: many, 0].mean()
        flat[:, 0] = np.where(u < many, xs, flat[:, 0])
        back = np.empty_like(flat); back[idx] = flat
        m.down[idx[: many], j] = 1
        toes[k] = back
        q = {a_: v for a_, v in q.items()}
        # the paw's and the long foot's lie: turned from their own rest as much as the animator's are from his
        rb, ro, ra = src.restp[F + 'ball' + s], src.restp[F + 'toe' + s], src.restp[F + 'ankle' + s]
        tb, to_, ta = (cat.wp[cat.leg[k][x]] for x in (3, 4, 2))
        bend = lambda now, rest: np.arctan2(now[:, 1], now[:, 2]) - np.arctan2(rest[1], rest[2])
        fix = lambda x: (x + np.pi) % (2 * np.pi) - np.pi
        pb = fix(bend(q['toe'] - q['ball'], ro - rb))
        flatw = np.zeros(n); flatw[idx] = np.where(u < many, 1 - smooth((u - many * .62) / (many * .38)), 0) if not F else np.where(u < many, 1 - smooth((u - many * .7) / (many * .3)), 0)
        pb = soft(pb * (1 - flatw), .10)
        paw[k] = rot(about(np.repeat(-SIDE[None], n, 0), pb), np.repeat(norm(to_ - tb)[None], n, 0))
        real = q['ball'] - q['ankle']
        ang = np.arctan2(real[:, 1], real[:, 2])
        ang = np.unwrap(ang)
        sideways = norm(tb - ta)[0]
        long[k] = norm(np.stack([np.full(n, sideways), np.sin(ang), np.cos(ang)], -1))
        mid_ = q['knee'] - (q['hip'] + q['ankle']) / 2
        pole[k] = np.stack([np.full(n, .0), mid_[:, 1], mid_[:, 2]], -1)
        pole[k] = norm(pole[k])
    m.toes, m.paw, m.long, m.pole, m.hips, m.scale, m.carry = toes, paw, long, pole, hips, scale, carry
    # every paw goes back and forth round a place under its own hip
    for k in LEGS:
        F = k[1] == 'F'
        s = k[0]
        off_ = (p[('F' if F else '') + 'toe' + s][:, 2].mean() - (p[('F' if F else '') + 'hip' + s][:, 2].mean())) * scale[k]
        rest = cat.wp[cat.leg[k][4]].copy()
        rest[0] = np.sign(rest[0]) * (abs(rest[0]) * turnout)
        rest[2] = hips[k][:, 2].mean() + off_
        toes[k] = toes[k] + rest
    m.legs(toes, paw, long, pole, hips)
    return m


# a move that is played once: the strike, the roar. Paws that stand still stay on the ground
def act(cat, src, name, a, b, still, sink=0., nod=0., flex=1.):
    L = src.G.length(name)
    n = int(round((b - a) * 24)) + 1
    # 24 keys a second, and it may run on over the end of theirs, which is round
    G = src.G
    M = G.world(*G.clip(name, np.linspace(a, b, n) % L))
    p = {k: rot(src.R, M[:, i, :3, 3]) * src.big for k, i in src.I.items()}
    D = {k: mul(mul(src.R, src.turn(M[:, i])), inv(src.rest[k])) for k, i in src.I.items()}
    m = Move(cat, n)
    m.L, m.speed = b - a, 0
    f = lambda k, v=flex: part(D[k], v)
    m.put(cat.root, f('pelvis'), np.array([0, -sink, 0]))
    for i, q in zip(cat.spine, (mix(f('pelvis'), f('sp0'), .5), f('sp0'), f('sp1'), mix(f('sp1'), f('sp2'), .5))): m.put(i, q)
    m.put(cat.chest, f('sp2'))
    low = lambda q, v: mul(np.repeat(about(SIDE, np.radians(nod * v))[None], n, 0), q)
    for i, q in zip(cat.neck, (low(mix(f('sp2'), f('neck'), .55), .6), low(f('neck'), 1), low(mix(f('neck'), f('head'), .5), .8))): m.put(i, q)
    m.put(cat.head, low(f('head'), .35))
    joints = [f('t0', .6), f('t1', .6), f('t2', .6), f('t3', .6)]
    for j, i in enumerate(cat.tail):
        x = j * 3 / 7; c = min(2, int(x))
        m.put(i, mix(joints[c], joints[c + 1], x - c))
    toes, paw, long, pole, hips = {}, {}, {}, {}, {}
    for j, k in enumerate(LEGS):
        s, F = k[0], '' if k[1] == 'H' else 'F'
        q = {x: p[F + x + s] for x in ('hip', 'knee', 'ankle', 'ball', 'toe')}
        J = (F + 'hip', F + 'knee', F + 'ankle', F + 'ball')
        z = sum(cat.lengths(k)[:3]) / sum(np.linalg.norm(src.restp[x + s] - src.restp[y + s]) for x, y in zip(J, J[1:]))
        c = cat.leg[k][0]
        if F:
            d = mul(m.Q[:, cat.chest], inv(cat.wq[cat.chest]))
            slide = (rot(inv(D['sp2']), q['hip'] - p['sp2']) - (src.restp['Fhip' + s] - src.restp['sp2'])) * z * .6
            slide[:, 0] *= .3
            hips[k] = m.P[:, cat.chest] + rot(d, cat.wp[c] - cat.wp[cat.chest] + slide)
            m.put(cat.blade[s], mul(d, part(mul(inv(D['sp2']), D['blade' + s]), .5)), rot(d, slide * .5))
        else: hips[k] = m.P[:, cat.root] + rot(mul(m.Q[:, cat.root], inv(cat.wq[cat.root])), np.repeat((cat.wp[c] - cat.wp[cat.root])[None], n, 0))
        ground = np.sort(q['toe'][:, 1])[: max(3, n // 5)].mean()
        v = np.linalg.norm(np.gradient(q['toe'], axis=0), axis=1) * 24
        on = (q['toe'][:, 1] < ground + still) & (v < 60)
        m.down[:, j] = on
        way = (q['toe'] - q['hip']) * z
        rest = cat.wp[cat.leg[k][4]]
        toes[k] = np.stack([rest[0] + (q['toe'][:, 0] - src.restp[F + 'toe' + s][0]) * z * .6, rest[1] + np.maximum(0, q['toe'][:, 1] - ground - still * .6) * z, hips[k][:, 2] + way[:, 2]], -1)
        # in the air it goes with the shoulder
        up = np.clip((q['toe'][:, 1] - ground - still) / 25, 0, 1)[:, None]
        toes[k] = toes[k] * (1 - up) + np.stack([toes[k][:, 0], hips[k][:, 1] + way[:, 1], hips[k][:, 2] + way[:, 2]], -1) * up
        rb, ro = src.restp[F + 'ball' + s], src.restp[F + 'toe' + s]
        tb, to_, ta = (cat.wp[cat.leg[k][x]] for x in (3, 4, 2))
        t = q['toe'] - q['ball']
        pb = np.unwrap(np.arctan2(t[:, 1], t[:, 2]) - np.arctan2((ro - rb)[1], (ro - rb)[2]))
        pb -= 2 * np.pi * np.round(pb.mean() / 2 / np.pi)
        paw[k] = rot(about(np.repeat(-SIDE[None], n, 0), pb * np.where(on, 0, 1)), np.repeat(norm(to_ - tb)[None], n, 0))
        r = q['ball'] - q['ankle']
        ang = np.arctan2(r[:, 1], r[:, 2])
        long[k] = norm(np.stack([np.full(n, norm(tb - ta)[0]), np.sin(ang), np.cos(ang)], -1))
        mid = q['knee'] - (q['hip'] + q['ankle']) / 2
        pole[k] = norm(np.stack([0 * mid[:, 0], mid[:, 1], mid[:, 2]], -1))
    m.legs(toes, paw, long, pole, hips)
    return m


# everything as the game counts: metres, left-handed (x the other way round)
def P_(p): return (np.asarray(p, float) * [-1, 1, 1] * BIG / 100).astype('<f4')
def Q_(q): return np.asarray(q, float) * [1, -1, -1, 1]
def text(s): b = s.encode(); return bytes([len(b)]) + b


def pack(name, length, speed, bones, Q, P, down):
    n = Q.shape[0]
    q = Q_(Q)
    # along one bone the sign stays the same
    for i in range(1, n): q[i] *= np.where((q[i] * q[i - 1]).sum(-1, keepdims=True) < 0, -1, 1)
    out = text(name) + struct.pack('<ffii', length * SLOW, speed * SLOW, n, len(bones)) + np.array(bones, '<i4').tobytes()
    return out + np.round(q * 32767).astype('<i2').tobytes() + P_(P).tobytes() + (down * 255).astype('u1').tobytes()


# standing: Axe's long idle with its breathing, looking about and blinking; its end runs into its beginning
def idle(cat, rate=12, over=1.5):
    G = cat.G
    L = G.length('Idle')
    n = int((L - over) * rate)
    def at(t):
        M = G.world(*G.clip('Idle', t))
        M = np.linalg.inv(M[:, G.find('Root_117')])[:, None] @ M
        return M[..., :3, 3], Source.turn(M)
    t = np.arange(n) / rate
    p, q = at(t)
    p2, q2 = at(np.minimum(t + n / rate, L - 1e-3))
    w = smooth(t / over)[:, None, None]
    p, q = p2 * (1 - w) + p * w, mix(q2, q, w)
    Q, P = np.zeros((n, len(cat.J), 4)), np.zeros((n, len(cat.J), 3))
    for k, j in enumerate(cat.J):
        o = G.parent[j]
        if o in cat.J: Q[:, k], P[:, k] = mul(inv(q[:, o]), q[:, j]), rot(inv(q[:, o]), p[:, j] - p[:, o])
        else: Q[:, k], P[:, k] = q[:, j], p[:, j]
    return n / rate, norm(Q), P


if __name__ == '__main__':
    here, mesh, moves = sys.argv[1:4]
    cat = Cat(here + '/white_tiger_opt.glb')
    A, B = Source(here + '/tiger_rebuilt.glb', 89.28 / .95), Source(here + '/running_tiger.glb', 1.)
    G, J = cat.G, cat.J
    name = lambda j: G.names[j].split('_uJnt')[0]
    # ---- the skin
    size = np.linalg.norm(cat.M[J][:, :3, :3], axis=1)
    bind = np.stack([np.diag([*s, 1]) @ b for s, b in zip(size, cat.bind)])
    F = np.diag([-1., 1, 1, 1])
    bind = F @ bind @ F
    bind[:, :3, 3] *= BIG / 100
    _, w = np.unique(cat.v.round(3), axis=0, return_inverse=True)
    w = w.ravel()
    par = np.arange(w.max() + 1)
    def top(a):
        while par[a] != a: par[a] = par[par[a]]; a = par[a]
        return a
    for a, b, c in w[cat.tri]: a, b, c = top(a), top(b), top(c); par[b] = a; par[c] = a
    root = np.array([top(x) for x in range(len(par))])[w]
    u, n = np.unique(root[cat.tri[:, 0]], return_counts=True)
    hide = root == u[n.argmax()]
    # the hairs of the cheeks and the whiskers are thin blades: lit as the head under them, they do not sparkle
    few = np.isin(root, u[n < 100]) & (cat.uv[:, 1] > .75)
    vn = cat.vn.copy()
    head = cat.v[hide & np.isin(cat.vj[np.arange(len(w)), cat.vw.argmax(1)], [J.index(cat.head)])].mean(0)
    vn[few] = norm(cat.v[few] - head)
    print('points', len(w), 'triangles', len(cat.tri), 'hair points', few.sum(), 'sizes', size.min(), size.max())
    o = struct.pack('<i', len(J))
    for k, j in enumerate(J):
        q = J.index(G.parent[j]) if G.parent[j] in J else -1
        lp, lq = (rot(inv(cat.wq[G.parent[j]]), cat.wp[j] - cat.wp[G.parent[j]]), mul(inv(cat.wq[G.parent[j]]), cat.wq[j])) if q >= 0 else (cat.wp[j], cat.wq[j])
        o += text(name(j)) + struct.pack('<i', q) + P_(lp).tobytes() + Q_(lq).astype('<f4').tobytes() + bind[k].astype('<f4').tobytes()
    o += struct.pack('<ii', len(w), len(cat.tri))
    for a in (P_(cat.v), (vn * [-1, 1, 1]).astype('<f4'), (cat.uv * [1, -1] + [0, 1]).astype('<f4'), cat.vj.astype('<i4'), cat.vw.astype('<f4'), cat.tri[:, [0, 2, 1]].astype('<i4')): o += a.tobytes()
    open(mesh, 'wb').write(o)
    # ---- the moves
    ring = [('prowl', gait(cat, A, 'Walk', 3., sink=9, nod=6)), ('walk', gait(cat, A, 'Walk Fast', 4., sink=8)),
            ('trot', gait(cat, A, 'Walk Fast', 4., sink=9.5, stride=1.25, phase={'LH': 0, 'RF': .0, 'RH': .5, 'LF': .5}, cycle=.52, bob=1.6, lift=1.3, nod=8)),
            ('run', gait(cat, B, 'Run', 5., sink=10, stride=1.3, nod=22)), ('strike', act(cat, A, 'Attack', 3.72, 4.95, 7, sink=8)), ('roar', act(cat, A, 'Howl', 0, 2.625, 7, sink=7))]
    L, Q, P = idle(cat)
    o = struct.pack('<i', len(ring) + 1) + pack('idle', L, 0, list(range(len(J))), Q, P, np.ones((len(Q), 4)))
    for k, m in ring:
        p, q = m.local()
        bones = cat.moved
        down = m.down.copy()
        o += pack(k, m.L, m.speed, [J.index(j) for j in bones], np.stack([q[j] for j in bones], 1), np.stack([p[j] for j in bones], 1), down)
        print(k, 'keys', m.n, 'length %.2f speed %.2f short %.1f' % (m.L, m.speed, m.short), 'down', m.down.mean(0).round(2))
    # ---- where the rider touches: points of the hide with their share (source/tiger/fit2.py found the places)
    rest = Move(cat, 1)
    V = np.einsum('vk,vkij,vj->vi', cat.vw, (cat.M[J] @ cat.bind)[cat.vj], np.c_[cat.v, np.ones(len(cat.v))])[:, :3] * BIG / 100
    def above(x, z): d = np.hypot(V[:, 0] - x, V[:, 2] - z) + 9 * ~hide; k = np.where(d < max(.03, np.sort(d)[2]))[0]; return V[k[V[k, 1].argmax()]]
    def beside(x, y, z): d = np.hypot(V[:, 1] - y, V[:, 2] - z) + 9 * ~hide + 9 * (V[:, 0] * x < 0); k = np.where(d < max(.03, np.sort(d)[2]))[0]; return V[k[abs(V[k, 0]).argmax()]]
    z = .303
    spots = [('seat', above(0, z), .06), ('ahead', above(0, z + .16), .05), ('behind', above(0, z - .16), .05), ('footL', beside(1, 1.27, z + .199), .05), ('footR', beside(-1, 1.27, z + .199), .05), ('handL', above(.123, .634), .03), ('handR', above(-.123, .634), .03)]
    o += struct.pack('<i', len(spots))
    for k, at, near in spots:
        if k in ('seat', 'ahead', 'behind'): at = at * [0, 1, 1]
        d = np.linalg.norm(V - at, axis=1) + 9 * ~hide
        i = np.argsort(d)[:14]
        g = np.exp(-(d[i] / near) ** 2); g /= g.sum()
        print(k, (at * [-1, 1, 1]).round(3))
        o += text(k) + struct.pack('<i', len(i))
        for a, b in zip(i, g): o += struct.pack('<f', b) + P_(cat.v[a]).tobytes() + (cat.vn[a] * [-1, 1, 1]).astype('<f4').tobytes() + cat.vj[a].astype('<i4').tobytes() + cat.vw[a].astype('<f4').tobytes()
    open(moves, 'wb').write(o)
