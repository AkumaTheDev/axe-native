# The coin's two pictures: gold with the token's own face let into it in enamel, its name round the edge. Alpha says what is metal.
# usage: coin.py <the token's logo.png> <a bold font.ttf> <where to> <a look at it.jpg>
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
logo, font, to = sys.argv[1:4]; N = 1024
f = Image.open(logo).convert('RGBA'); w = Image.new('RGBA', f.size, (255, 255, 255, 255)); w.alpha_composite(f)
f = w.convert('RGB').crop((80, 145, 720, 625)); W = int(N * .66); f = f.resize((W, W * 480 // 640), Image.LANCZOS)
a = np.asarray(f).astype(float) / 255
# what is white on the logo is gold on the coin
ink = np.clip((1 - a.min(2) - .10) / .22, 0, 1)
gold = np.array([1., .74, .30]); col = np.ones((N, N, 3)) * gold; met = np.ones((N, N)); h = np.zeros((N, N))
x0, y0 = (N - W) // 2, int(N * .535 - f.height * .47); s = np.s_[y0:y0 + f.height, x0:x0 + W]
# the white drawn inside the eyes stays white
g = Image.fromarray((ink * 255).astype('uint8'))
hole = np.asarray(g.filter(ImageFilter.MaxFilter(25)).filter(ImageFilter.MinFilter(25))).astype(float) / 255
white = np.clip(hole - ink, 0, 1); dark = np.asarray(Image.fromarray(((a.max(2) < .25) * 255).astype('uint8')).filter(ImageFilter.MaxFilter(15))) / 255.
keep = np.clip(ink + white * dark, 0, 1)
col[s] = col[s] * (1 - keep[..., None]) + a * keep[..., None]; met[s] = 1 - keep; h[s] -= keep * 1.0
# its name over and under, and a ring of beads
T = Image.new('L', (N, N)); F = ImageFont.truetype(font, int(N * .088))
def arc(text, mid, r, turn):
    step = np.radians(11.2)
    for i, c in enumerate(text):
        t = mid + (i - (len(text) - 1) / 2) * step * turn; k = Image.new('L', (160, 160)); ImageDraw.Draw(k).text((80, 80), c, 255, F, anchor='mm')
        k = k.rotate(-np.degrees(t) + (0 if turn > 0 else 180), Image.BICUBIC); T.paste(255, (int(N / 2 + np.sin(t) * r - 80), int(N / 2 - np.cos(t) * r - 80)), k)
arc('SCHIZODIO', 0, N * .375, 1)
D = ImageDraw.Draw(T)
for i in range(72):
    t = i / 72 * 2 * np.pi; x, y = N / 2 + np.sin(t) * N * .452, N / 2 - np.cos(t) * N * .452; D.ellipse((x - 8, y - 8, x + 8, y + 8), fill=255)
up = np.asarray(T.filter(ImageFilter.GaussianBlur(1.2))).astype(float) / 255; h += up * 1.3
yy, xx = np.mgrid[0:N, 0:N]; r = np.hypot(xx - N / 2, yy - N / 2) / (N / 2)
# the ground of the coin is a little darker than what stands up from it
shade = .80 + .20 * np.clip(up + (r > .94), 0, 1); col *= (shade + (1 - met) * (1 - shade))[..., None]
k = np.exp(-(np.arange(-7, 8) / 2.2) ** 2 / 2); k /= k.sum(); H = np.apply_along_axis(np.convolve, 0, np.apply_along_axis(np.convolve, 1, h, k, 'same'), k, 'same'); gy, gx = np.gradient(H); n = np.stack([-gx * 5, gy * 5, np.ones_like(H)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
S = (512, 512)
# (made smaller apart from its alpha: together, the colours that are no metal would be lost)
small = lambda x: np.asarray(Image.fromarray((x.clip(0, 1) * 255).astype('uint8')).resize(S, Image.LANCZOS))
Image.fromarray(np.dstack([small(col), small(met)]), 'RGBA').save(to + '/coin_diff.png', optimize=True)
Image.fromarray(((n * .5 + .5) * 255).astype('uint8')).resize(S, Image.LANCZOS).save(to + '/coin_nor.png', optimize=True)
# a quick look at it
L = np.array([-.35, .55, .76]); d = (n @ L).clip(0, 1); hi = ((n @ (np.array([-.2, .35, .92]) / 1.004)).clip(0, 1) ** 40) * met
v = (col * (.35 + .75 * d[..., None]) + hi[..., None] * .35).clip(0, 1); v[r > 1] = .2; Image.fromarray((v * 255).astype('uint8')).resize((560, 560)).save(sys.argv[4])
