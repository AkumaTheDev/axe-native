# The hunt's egg, its two pictures: Schizodio's cyan in enamel with the melting face on both sides, and gold that has run down over it from the
# top. Alpha says what is metal, as on the coin (coin.py).   ~/tools/py/bin/python -I blender/egg.py <a look at it.jpg>
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
N = 1024; T = '/root/projects/axe-native/unity/Assets/Game/Textures/'; P = '/root/projects/melting-face-promo/promo/assets/'
# its shape, the same as in Eggs.cs: half as wide, half as high, how much slimmer above
A, B, SLIM = .165, .23, .17
th = np.linspace(np.pi, 0, 400); R = A * np.sin(th) * (1 - SLIM * np.cos(th)); Y = B * np.cos(th)
arc = np.concatenate([[0], np.cumsum(np.hypot(np.diff(R), np.diff(Y)))]); LONG = arc[-1]
rng = np.random.default_rng(5)
# (v: 0 below, 1 above, by the way over the shell; pictures are written from above)
v = 1 - (np.arange(N) + .5) / N; u = (np.arange(N) + .5) / N
r_at = np.interp(v * LONG, arc, R)
# where the gold ends: a wavy edge with drops that have run down, round the egg without a seam
edge = .70 + .016 * np.sin(u * 2 * np.pi * 3 + 1) + .010 * np.sin(u * 2 * np.pi * 7)
gold = v[:, None] > edge[None]
drops = [(.03, .30, .030), (.135, .17, .022), (.235, .10, .030), (.335, .22, .026), (.42, .12, .020), (.53, .27, .030), (.64, .15, .024), (.735, .09, .030), (.83, .20, .026), (.92, .11, .020)]
for at, down, wide in drops:
    d = np.abs((u - at + .5) % 1 - .5)[None] * 2 * np.pi * r_at[:, None]; w = wide * .62; end = .70 - down * .82
    stem = (v[:, None] > end) & (v[:, None] < .74)
    # thinner on the way, thick where it hangs, and rounded into the edge above
    t = np.clip((v[:, None] - end) / (.70 - end), 0, 1); hw = w * (.60 + .25 * (1 - t) + .9 * np.clip(t - .8, 0, 1) ** 1.3 * 5 * .5)
    gold |= stem & (d < hw)
    gold |= np.hypot(d, (v[:, None] - end) * LONG * .8) < w * .92
g = Image.fromarray((gold * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(5)); g = np.clip((np.asarray(g) / 255. - .5) * 5 + .5, 0, 1)
# the melting face, twice round, drawn as wide as the shell is there
a = np.asarray(Image.open(P + 'melt-logo.webp').convert('RGBA'))[..., 3]; y, x = np.where(a > 8); melt = Image.fromarray(a[y.min():y.max() + 1, x.min():x.max() + 1])
face = np.zeros((N, N)); HIGH, MID = .150, .40
rows = np.where(np.abs(v - MID) * LONG < HIGH / 2)[0]; m = np.asarray(melt.resize((800, len(rows)), Image.LANCZOS)) / 255.; WIDE = HIGH * melt.width / melt.height
for k in (.25, .75):
    for q, j in enumerate(rows):
        s = ((u - k) * 2 * np.pi * r_at[j]) / WIDE + .5; ok = (s > 0) & (s < 1); face[j, ok] = np.maximum(face[j, ok], np.interp(s[ok] * 799, np.arange(800), m[q]))
face = np.asarray(Image.fromarray((face * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(.8))) / 255.
cyan, white, au = np.array([.05, .62, .80]), np.array([.96, .98, 1.]), np.array([1., .74, .30])
deep = (.80 + .20 * v)[:, None, None]
col = cyan * deep * (1 - face[..., None]) + white * face[..., None]
# the shell is a little darker right under the gold
s = np.asarray(Image.fromarray((g * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(9))) / 255.; col = col * (1 - .35 * s * (1 - g))[..., None]
col = col * (1 - g[..., None]) + au * g[..., None]
h = np.asarray(Image.fromarray((g * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(6))).astype(float) / 255 * 7 + face * .8
k = np.exp(-(np.arange(-5, 6) / 1.5) ** 2 / 2); k /= k.sum(); H = np.apply_along_axis(np.convolve, 0, np.apply_along_axis(np.convolve, 1, h, k, 'same'), k, 'same'); gy, gx = np.gradient(H); gx[:, 0] = gx[:, 1]; gx[:, -1] = gx[:, -2]
n = np.stack([-gx * 1.6, gy * 1.6, np.ones_like(H)], 2); n /= np.linalg.norm(n, axis=2, keepdims=True)
S = (512, 512); small = lambda x: np.asarray(Image.fromarray((x.clip(0, 1) * 255).astype('uint8')).resize(S, Image.LANCZOS))
Image.fromarray(np.dstack([small(col), small(g)]), 'RGBA').save(T + 'egg_diff.png', optimize=True)
Image.fromarray(((n * .5 + .5) * 255).astype('uint8')).resize(S, Image.LANCZOS).save(T + 'egg_nor.png', optimize=True)
# a look at it: from the front, a quarter round, and from behind
out = []
for turn in (0, .12, .30):
    W, HH = 420, 560; px, py = np.meshgrid((np.arange(W) - W / 2) / 1050, (HH / 2 - np.arange(HH)) / 1050); im = np.ones((HH, W, 3)) * .22
    rr = np.interp(py, Y, R, left=0, right=0); hit = np.abs(px) < rr; pz = np.sqrt(np.clip(rr ** 2 - px ** 2, 0, None))
    uu = (.25 + turn + np.arctan2(px, np.maximum(pz, 1e-9)) / 2 / np.pi) % 1; vv = np.interp(py, Y, arc) / LONG
    i, j = ((1 - vv) * N).clip(0, N - 1).astype(int), (uu * N).astype(int) % N
    sl = np.interp(py, Y, np.gradient(R, Y + np.arange(400) * 1e-9)); nn = np.stack([px / np.maximum(rr, 1e-6), -sl.clip(-9, 9), pz / np.maximum(rr, 1e-6)], 2); nn /= np.linalg.norm(nn, axis=2, keepdims=True)
    tx = np.stack([nn[..., 2], 0 * px, -nn[..., 0]], 2); ty = np.cross(nn, tx); b = n[i, j]; nn = tx * b[..., :1] + ty * b[..., 1:2] + nn * b[..., 2:]
    L = np.array([-.4, .65, .65]); L /= np.linalg.norm(L); d = (nn @ L).clip(0, 1); hv = L + [0, 0, 1]; hv /= np.linalg.norm(hv); hi = (nn @ hv).clip(0, 1) ** 50
    c = col[i, j] * (.35 + .75 * d[..., None]) + hi[..., None] * .5; im[hit] = c[hit]; out.append(im)
Image.fromarray((np.hstack(out).clip(0, 1) * 255).astype('uint8')).save(sys.argv[1], quality=92)
