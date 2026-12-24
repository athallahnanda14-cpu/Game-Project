"""Tileable stylised PBR textures: albedo, normal, HDRP mask (R metal, G AO, B height/detail, A smoothness)."""

from paths import ART
import numpy as np, os, sys
from PIL import Image
from scipy import ndimage as nd

OUT = ART + "/env/Textures"


def hx(h):
    h = h.lstrip("#")
    return np.array([int(h[i : i + 2], 16) for i in (0, 2, 4)], float) / 255


def grad_noise(N, f, seed):
    """tileable perlin noise with f cells"""
    r = np.random.RandomState(seed)
    a = r.rand(f, f) * 2 * np.pi
    gx, gy = (np.cos(a), np.sin(a))
    t = np.arange(N) / N * f
    i = t.astype(int)
    u = t - i
    j = (i + 1) % f
    s = u * u * u * (u * (u * 6 - 15) + 10)
    X, Y = np.meshgrid(np.arange(N), np.arange(N))
    ix, iy, jx, jy = (i[X], i[Y], j[X], j[Y])
    ux, uy = (u[X], u[Y])
    d = lambda p, q, dx, dy: gx[q, p] * dx + gy[q, p] * dy
    a_ = d(ix, iy, ux, uy)
    b_ = d(jx, iy, ux - 1, uy)
    c_ = d(ix, jy, ux, uy - 1)
    e_ = d(jx, jy, ux - 1, uy - 1)
    sx, sy = (s[X], s[Y])
    return a_ + (b_ - a_) * sx + (c_ + (e_ - c_) * sx - (a_ + (b_ - a_) * sx)) * sy


def aniso(N, fx, fy, o, seed, g=0.55):
    """tileable noise stretched along one axis (wood grain, bark): fx, fy = cells across x and y"""

    def layer(cx, cy, sd):
        r = np.random.RandomState(sd)
        a = r.rand(cy, cx) * 2 * np.pi
        gx, gy = (np.cos(a), np.sin(a))
        tx, ty = (np.arange(N) / N * cx, np.arange(N) / N * cy)
        ix, iy = (tx.astype(int), ty.astype(int))
        ux, uy = np.meshgrid(tx - ix, ty - iy)
        IX, IY = np.meshgrid(ix, iy)
        JX, JY = ((IX + 1) % cx, (IY + 1) % cy)
        f = lambda t: t * t * t * (t * (t * 6 - 15) + 10)
        d = lambda q, p, dx, dy: gx[q, p] * dx + gy[q, p] * dy
        a_, b_, c_, e_ = (d(IY, IX, ux, uy), d(IY, JX, ux - 1, uy), d(JY, IX, ux, uy - 1), d(JY, JX, ux - 1, uy - 1))
        sx, sy = (f(ux), f(uy))
        return (a_ + (b_ - a_) * sx) * (1 - sy) + (c_ + (e_ - c_) * sx) * sy

    h = np.zeros((N, N))
    a = 1
    for i in range(o):
        h += a * layer(min(fx * 2**i, N // 2), min(fy * 2**i, N // 2), seed + i * 17)
        a *= g
    return h


def litter(N, n, L, w, seed, cols):
    """small fallen leaves with a soft shadow. returns colour, coverage and height"""
    import cairocffi as cairo

    r = np.random.RandomState(seed)
    S = [cairo.ImageSurface(cairo.FORMAT_ARGB32, N, N) for _ in range(2)]
    C = [cairo.Context(q) for q in S]
    for i in range(n):
        x, y = r.rand(2) * N
        a = r.rand() * 6.283
        l = L * (0.6 + 0.8 * r.rand())
        b = w * (0.7 + 0.6 * r.rand())
        col = hx(cols[r.randint(len(cols))]) * (0.86 + 0.24 * r.rand())
        h = 0.25 + 0.75 * i / n
        cv = (r.rand() - 0.5) * b
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                if not (-L * 2 < x + ox < N + L * 2 and -L * 2 < y + oy < N + L * 2):
                    continue
                for c, tint, al, off in (
                    (C[0], (0.1, 0.08, 0.06), 0.34, 3.0),
                    (C[0], tuple(np.clip(col, 0, 1)), 0.96, 0),
                    (C[1], (h, h, h), 1.0, 0),
                ):
                    c.save()
                    c.translate(x + ox + off, y + oy + off)
                    c.rotate(a)
                    c.move_to(0, 0)
                    c.curve_to(l * 0.25, -b + cv, l * 0.75, -b * 0.8 + cv, l, 0)
                    c.curve_to(l * 0.75, b * 0.8 + cv, l * 0.25, b + cv, 0, 0)
                    c.close_path()
                    c.set_source_rgba(*tint, al)
                    c.fill()
                    c.restore()
                c = C[0]
                c.save()
                c.translate(x + ox, y + oy)
                c.rotate(a)
                c.move_to(l * 0.08, 0)
                c.curve_to(l * 0.4, cv * 0.5, l * 0.7, cv * 0.5, l * 0.92, 0)
                c.set_line_width(1.1)
                c.set_source_rgba(1, 0.95, 0.8, 0.16)
                c.stroke()
                c.restore()
    g = lambda q: np.frombuffer(q.get_data(), np.uint8).reshape(N, N, 4).astype(float) / 255
    a, b = (g(S[0]), g(S[1]))
    al = a[..., 3:4]
    return (a[..., 2::-1] / np.maximum(al, 0.001), al, b[..., 0])


def fbm(N, f=4, o=5, seed=0, g=0.5, ridged=False):
    h = np.zeros((N, N))
    a = 1
    for i in range(o):
        n = grad_noise(N, min(f * 2**i, N // 2), seed + i * 17)
        h += a * (1 - np.abs(n) * 2.2 if ridged else n)
        a *= g
    return h


def n01(h, lo=1, hi=99):
    a, b = np.percentile(h, [lo, hi])
    return np.clip((h - a) / (b - a), 0, 1)


def worley(N, n, seed, jitter=1.0, k=2, metric=2):
    """tileable cellular noise. returns F1, F2, id"""
    r = np.random.RandomState(seed)
    m = int(np.sqrt(n))
    g = np.stack(np.meshgrid(np.arange(m), np.arange(m)), -1).reshape(-1, 2) + 0.5 + (r.rand(m * m, 2) - 0.5) * jitter
    P = g / m
    Q = np.concatenate([P + [a, b] for a in (-1, 0, 1) for b in (-1, 0, 1)])
    ids = np.tile(np.arange(m * m), 9)
    from scipy.spatial import cKDTree

    y, x = np.mgrid[0:N, 0:N]
    d, i = cKDTree(Q).query(np.stack([(x.ravel() + 0.5) / N, (y.ravel() + 0.5) / N], 1), k=k, p=metric)
    return [d[:, j].reshape(N, N) * m for j in range(k)] + [ids[i[:, 0]].reshape(N, N)]


def wrapblur(h, s):
    return nd.gaussian_filter(h, s, mode="wrap")


def normal(h, s=1.0):
    N = h.shape[0]
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * N / 1024 * 8 * s
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * N / 1024 * 8 * s
    n = np.stack([-gx, gy, np.ones_like(h)], -1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


def ramp(t, stops):
    t = np.clip(t, 0, 1)
    xs = [s[0] for s in stops]
    cs = np.array([hx(s[1]) for s in stops])
    return np.stack([np.interp(t, xs, cs[:, i]) for i in range(3)], -1)


def save(name, alb, h, ns=1.0, ao=None, smooth=0.2, metal=0.0, alpha=None, height=None):
    im = np.clip(alb, 0, 1) * 255
    if alpha is not None:
        im = np.dstack([im, np.clip(alpha, 0, 1) * 255])
    Image.fromarray(im.astype(np.uint8)).save(f"{OUT}/{name}_A.png")
    n = normal(h, ns)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(f"{OUT}/{name}_N.png")
    o = np.ones_like(h)
    ao = np.clip(1 - np.maximum(wrapblur(h, h.shape[0] / 90) - h, 0) * 2.2, 0.35, 1) if ao is None else ao
    m = np.dstack([o * metal, ao, n01(h) if height is None else height, np.clip(o * smooth, 0, 1)])
    Image.fromarray((m * 255).astype(np.uint8), "RGBA").save(f"{OUT}/{name}_M.png")


def strokes(N, n, L, w, seed, ang=None, spread=6.28):
    """height map made of short overlapping brush strokes (grass, fur, straw)"""
    import cairocffi as cairo

    r = np.random.RandomState(seed)
    s = cairo.ImageSurface(cairo.FORMAT_A8 if False else cairo.FORMAT_ARGB32, N, N)
    c = cairo.Context(s)
    c.set_source_rgba(0, 0, 0, 1)
    c.paint()
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    for i in range(n):
        x, y = r.rand(2) * N
        a = (ang or 0) + (r.rand() - 0.5) * spread
        l = L * (0.5 + r.rand())
        v = 0.12 + 0.88 * (i / n) * (0.6 + 0.4 * r.rand())
        for ox in (-N, 0, N):
            for oy in (-N, 0, N):
                if -L * 2 < x + ox < N + L * 2 and -L * 2 < y + oy < N + L * 2:
                    c.move_to(x + ox, y + oy)
                    c.curve_to(
                        x + ox + np.cos(a) * l * 0.4,
                        y + oy + np.sin(a) * l * 0.4,
                        x + ox + np.cos(a + 0.3) * l * 0.8,
                        y + oy + np.sin(a + 0.3) * l * 0.8,
                        x + ox + np.cos(a + 0.5) * l,
                        y + oy + np.sin(a + 0.5) * l,
                    )
                    c.set_line_width(w * (0.6 + 0.8 * r.rand()))
                    c.set_source_rgba(v, v, v, 0.95)
                    c.stroke()
    return np.frombuffer(s.get_data(), np.uint8).reshape(N, N, 4)[..., 0].astype(float) / 255


def flat(c, keep=0.22, s=11):
    """removes large tonal blotches so the tile does not show from afar; keep = share that survives"""
    N = c.shape[0]
    low = np.stack([wrapblur(c[..., k], N / s) for k in range(c.shape[2])], -1) if c.ndim == 3 else wrapblur(c, N / s)
    m = c.mean((0, 1), keepdims=True)
    return c - (low - m) * (1 - keep)


def facets(N, n, seed, tilt=1.0, jitter=1.0):
    """tileable planar plates like chipped rock: every cell is a tilted plane. returns height, distance to the edge, cell id"""
    from scipy.spatial import cKDTree

    r = np.random.RandomState(seed)
    m = int(np.sqrt(n))
    g = np.stack(np.meshgrid(np.arange(m), np.arange(m)), -1).reshape(-1, 2) + 0.5 + (r.rand(m * m, 2) - 0.5) * jitter
    P = g / m
    O = np.array([[a, b] for a in (-1, 0, 1) for b in (-1, 0, 1)])
    Q = np.concatenate([P + o for o in O])
    ids = np.tile(np.arange(m * m), 9)
    y, x = np.mgrid[0:N, 0:N]
    X = np.stack([(x + 0.5) / N, (y + 0.5) / N], -1)
    W = np.stack([fbm(N, 5, 4, seed + 3), fbm(N, 5, 4, seed + 7)], -1) * 0.035
    X = X + W
    d, i = cKDTree(Q).query(X.reshape(-1, 2), k=2)
    off = X.reshape(-1, 2) - Q[i[:, 0]]
    c = ids[i[:, 0]]
    T = (r.rand(m * m, 2) - 0.5) * 2 * tilt
    h = r.rand(m * m)[c] + (off * T[c]).sum(1) * m
    return (h.reshape(N, N), ((d[:, 1] - d[:, 0]) * m).reshape(N, N), c.reshape(N, N))


def grounds(N=1024):
    b = n01(fbm(N, 3, 4, 1))
    g = strokes(N, 9000, 34, 4.2, 1)
    h = g * 0.8 + b * 0.3
    c = ramp(g * 0.62 + b * 0.24 + 0.12, [(0, "#38592c"), (0.35, "#507a34"), (0.7, "#6b9340"), (1, "#8eae56")])
    save("G_Grass", flat(c, 0.1), flat(h, 0.2) * 0.42, 0.8, smooth=0.1)
    g = strokes(N, 8000, 30, 4.0, 5)
    b2 = n01(fbm(N, 4, 4, 9))
    c = ramp(g * 0.6 + b2 * 0.28 + 0.1, [(0, "#4c6a32"), (0.4, "#6f9040"), (0.75, "#94a34e"), (1, "#b5b066")])
    save("G_Meadow", flat(c, 0.1), flat(g * 0.5 + b2 * 0.2, 0.2) * 0.9, 0.8, smooth=0.1)
    d = n01(fbm(N, 5, 6, 21))
    clod, e, i = facets(N, 484, 22, 0.7)
    soft = wrapblur(clod, 5)
    h = d * 0.4 + soft * 0.2
    c = ramp(d * 0.62 + n01(soft) * 0.3, [(0, "#6c503b"), (0.5, "#876a4d"), (1, "#a48763")])
    for n, sd, thr, r0, a in ((144, 3, 0.8, 0.3, 0.55), (625, 4, 0.86, 0.3, 0.4)):
        f1, f2, ci = worley(N, n, sd)
        rv = np.random.RandomState(sd + 9).rand(n)
        on = rv[ci] > thr
        pr = np.clip((r0 * (0.6 + 0.6 * np.random.RandomState(sd + 5).rand(n)[ci]) - f1) * 5, 0, 1) * on
        sm = wrapblur(pr, 1.6)
        h = h + sm * 0.45 * a
        st = ramp(np.random.RandomState(sd + 6).rand(n)[ci] * 0.6 + d * 0.4, [(0, "#7c6e5e"), (1, "#a39580")])
        c = c * (1 - sm[..., None] * a * 1.5) + st * sm[..., None] * a * 1.5
    save("G_Dirt", flat(np.clip(c, 0, 1), 0.16), flat(h, 0.3) * 0.6, 0.9, smooth=0.12)
    hA, eA, iA = facets(N, 25, 8, 1.15)
    hB, eB, iB = facets(N, 144, 9, 1.0)
    hC, eC, iC = facets(N, 900, 10, 0.8)
    f = n01(fbm(N, 6, 5, 31))
    H = hA * 0.55 + hB * 0.24 + hC * 0.07 + f * 0.1
    nr = normal(wrapblur(H, 1.0), 0.9)
    lit = np.clip(nr[..., 0] * -0.35 + nr[..., 1] * 0.65 + nr[..., 2] * 0.55, 0, 1)
    lit = n01(wrapblur(lit, 1.3))
    rim = np.clip(1 - eA * 7, 0, 1) * 0.55 + np.clip(1 - eB * 6, 0, 1) * 0.22
    hi = np.clip((wrapblur(H, 1.2) - wrapblur(H, 9)) * 7, 0, 1)
    t = lit * 0.62 + n01(H) * 0.2 + f * 0.18
    c = ramp(t, [(0, "#50525f"), (0.32, "#6d6f7a"), (0.62, "#8b8c92"), (1, "#b5b2ac")])
    c = c * (1 - 0.2 * rim[..., None]) + hx("#d9d4cc") * 0.14 * hi[..., None]
    save("G_Rock", flat(np.clip(c, 0, 1), 0.22, 5), wrapblur(H, 0.8), 0.85, smooth=0.16)
    d = n01(fbm(N, 6, 6, 50))
    br = np.clip(n01(fbm(N, 3, 4, 53)) * 1.5 - 0.25, 0, 1)
    rp = np.sin(np.linspace(0, 2 * np.pi * 15, N, endpoint=False)[:, None] + fbm(N, 3, 4, 52) * 10) * 0.5 + 0.5
    h = wrapblur(rp, 5) * 0.3 * br + d * 0.22
    c = ramp(n01(h) * 0.7 + 0.15, [(0, "#bba274"), (0.5, "#cdb78c"), (1, "#ddcda8")])
    save("G_Sand", flat(c, 0.12), flat(h, 0.3) * 0.32, 0.7, smooth=0.15)
    d = n01(fbm(N, 3, 6, 60))
    f1, f2, i = worley(N, 144, 61)
    h = d * 0.6 + np.clip(1 - f1, 0, 1) * 0.3
    c = ramp(h, [(0, "#a3b5d2"), (0.5, "#c0cde1"), (1, "#d8e1ee")])
    save("G_Snow", flat(c, 0.15), flat(wrapblur(h, 3), 0.25) * 0.55, 0.8, smooth=0.4)
    d = n01(fbm(N, 4, 5, 72))
    mo = np.clip((n01(fbm(N, 5, 4, 73)) - 0.34) * 2.4, 0, 1)[..., None]
    g = strokes(N, 5200, 22, 3.6, 74)
    soil = ramp(d * 0.7 + 0.15, [(0, "#3d3226"), (0.5, "#574634"), (1, "#735e44")])
    moss = ramp(g * 0.55 + d * 0.35 + 0.05, [(0, "#2c4a2c"), (0.5, "#44683a"), (1, "#6b8c4a")])
    lc, la, lh = litter(
        N, 620, 30, 8.5, 71, ["#6e5a3b", "#7f6a42", "#8d7a4c", "#5f6a3c", "#6f7b45", "#96814f", "#7a5338"]
    )
    thin = np.clip(1.15 - mo * 0.75, 0, 1)
    c = soil * (1 - mo) + moss * mo
    c = c * (1 - la * thin) + lc * la * thin
    h = d * 0.35 + g * 0.28 * mo[..., 0] + lh * 0.42 * thin[..., 0]
    save("G_Forest", flat(np.clip(c, 0, 1), 0.22), flat(h, 0.3) * 0.8, 0.85, smooth=0.12)
    f1, f2, i = worley(N, 64, 80, 1)
    crk = np.clip((f2 - f1) * 5.5, 0, 1)
    d = n01(fbm(N, 5, 6, 81))
    h = crk * 0.7 + d * 0.3
    c = flat(ramp(d * 0.5 + crk * 0.4 + 0.05, [(0, "#241f2d"), (0.5, "#433d4c"), (1, "#6e6675")]), 0.2)
    gl = (1 - np.clip((f2 - f1) * 9, 0, 1)) ** 2 * np.clip((n01(fbm(N, 3, 3, 83)) - 0.5) * 4, 0, 1)
    c = c * (1 - gl[..., None] * 0.7) + hx("#c2452a") * gl[..., None] * 0.7
    save("G_Ash", c, h, 1.1, smooth=0.22)


def surfaces(N=1024):
    y = np.arange(N) / N
    x = y
    X, Y = np.meshgrid(x, y)
    r = np.random.RandomState(0)
    k = 6
    bid = (X * k).astype(int)
    u = X * k - bid
    tone = r.rand(k)[bid]
    off = r.rand(k)[bid]
    edge = np.clip(np.minimum(u, 1 - u) * 20, 0, 1)
    joint = np.clip(np.abs((Y + off) % 1 - 0.5) * 110, 0, 1)
    seam = np.minimum(edge, joint)
    grain = n01(aniso(N, 54, 3, 4, 90))
    wide = n01(aniso(N, 14, 2, 3, 91))
    dark = np.clip((n01(aniso(N, 30, 2, 3, 92)) - 0.72) * 5, 0, 1)
    t = tone * 0.42 + wide * 0.28 + grain * 0.3
    c = (
        ramp(t, [(0, "#6b4a30"), (0.5, "#85613f"), (1, "#a27c54")])
        * (1 - 0.16 * dark[..., None])
        * (0.62 + 0.38 * seam)[..., None]
        + 0.05 * np.clip(1 - np.abs(u - 0.16) * 9, 0, 1)[..., None]
    )
    h = seam * 0.55 + grain * 0.1 + wide * 0.06 - dark * 0.05
    save("S_Plank", np.clip(c, 0, 1), h, 1.0, smooth=0.22)
    h = n01(fbm(N, 5, 6, 100))
    c = ramp(h, [(0, "#cfc0a4"), (0.5, "#dccfb4"), (1, "#e8dec7")]) * (0.93 + 0.07 * n01(fbm(N, 2, 2, 101)))[..., None]
    save("S_Plaster", c, h * 0.3, 0.8, smooth=0.15)
    rows, cols = (8, 8)
    ry = Y * rows
    ri = ry.astype(int)
    fy = ry - ri
    cx = X * cols + ri % 2 * 0.5
    ci = cx.astype(int) % cols
    fx = cx - np.floor(cx)
    arc = 1 - np.sqrt(np.clip(1 - ((fx - 0.5) * 1.9) ** 2, 0, 1))
    q = fy + arc * 0.32
    prev = q < 0.3
    tid = r.rand(rows * cols + 9)[(ri * cols + ci) % (rows * cols)]
    hh = np.clip((q - 0.3) * 1.4, 0, 1) * 0.5 + 0.35 - (np.abs(fx - 0.5) * 2) ** 2 * 0.22
    hh = np.where(prev, 0.1 + fy * 0.3, hh)
    gap = np.clip(np.minimum(fx, 1 - fx) * 16, 0, 1)
    hh = hh * (0.5 + 0.5 * gap)
    t2 = np.where(prev, tid * 0.4, tid * 0.8 + 0.2)
    for nm, st in (
        ("S_RoofRed", [(0, "#7a2f22"), (0.5, "#b34a30"), (1, "#e07a4c")]),
        ("S_RoofBlue", [(0, "#27405e"), (0.5, "#3d648c"), (1, "#6d9cc4")]),
        ("S_RoofGreen", [(0, "#2a5040"), (0.5, "#3f7a5c"), (1, "#74b08a")]),
    ):
        c = ramp(t2 * 0.7 + n01(fbm(N, 6, 4, 110)) * 0.3, st) * (0.5 + 0.6 * np.clip(hh * 1.6, 0, 1))[..., None]
        save(nm, c, hh, 1.6, smooth=0.32)

    def bricks(rows, cols, seed, jit=0.05, m=0.035):
        rr = np.random.RandomState(seed)
        w = fbm(N, 6, 3, seed + 3) * 0.02
        ry = (Y + w) * rows
        ri = np.floor(ry).astype(int) % rows
        fy = ry - np.floor(ry)
        cx = (X + w) * cols + ri % 2 * 0.5 + (rr.rand(rows)[ri] - 0.5) * 0.3
        ci = np.floor(cx).astype(int) % cols
        fx = cx - np.floor(cx)
        asp = cols / rows
        e = np.minimum(np.minimum(fx, 1 - fx) / cols, np.minimum(fy, 1 - fy) / rows) * rows
        return (np.clip(e / m, 0, 1), rr.rand(rows * cols)[ri * cols + ci])

    e, t = bricks(8, 5, 120, m=0.11)
    d = n01(fbm(N, 7, 5, 121))
    h = e**0.6 * (0.6 + 0.25 * t) + d * 0.2
    c = ramp(t * 0.55 + d * 0.45, [(0, "#7b776f"), (0.5, "#a09a8e"), (1, "#cfc7b6")]) * (0.42 + 0.58 * e)[..., None]
    mo = np.clip((n01(fbm(N, 3, 4, 125)) - 0.62) * 5, 0, 1)[..., None]
    c = c * (1 - 0.7 * mo) + hx("#6f8f4a") * 0.7 * mo
    save("S_StoneBrick", c, h, 1.6, smooth=0.2)
    f1, f2, i = worley(N, 100, 130, 0.75)
    e = np.clip((f2 - f1) * 3.4, 0, 1)
    t = np.random.RandomState(131).rand(100)[i]
    d = n01(fbm(N, 7, 5, 132))
    h = e**0.5 * (0.7 + 0.2 * t) + d * 0.12
    c = ramp(t * 0.6 + d * 0.4, [(0, "#857d72"), (0.5, "#ada394"), (1, "#d6cbb6")]) * (0.4 + 0.6 * e)[..., None]
    save("S_Cobble", c, h, 1.6, smooth=0.28)
    v = np.abs(fbm(N, 3, 6, 140, 0.55))
    vein = np.clip(1 - v * 9, 0, 1)
    d = n01(fbm(N, 4, 5, 142))
    e, t = bricks(4, 4, 143, m=0.022)
    wear = np.clip((n01(fbm(N, 4, 5, 145)) - 0.55) * 3, 0, 1)
    h = e**0.5 * 0.5 + d * 0.1 - wear * 0.1
    c = ramp(d * 0.6 + t * 0.4, [(0, "#c9ccd8"), (0.5, "#e6e6ea"), (1, "#fbf9f4")])
    c = c * (1 - 0.35 * vein[..., None]) + hx("#8f9bb8") * 0.35 * vein[..., None]
    c = c * (0.55 + 0.45 * e)[..., None] * (1 - 0.22 * wear[..., None])
    save("S_Marble", c, h, 1.1, smooth=np.clip(0.8 - wear * 0.4, 0.1, 0.85))
    d = n01(fbm(N, 4, 6, 150))
    h = d * 0.4
    c = ramp(d, [(0, "#8a6424"), (0.5, "#d6a545"), (1, "#ffe08e")])
    save("S_Gold", c, h * 0.4, 0.7, smooth=0.82, metal=1.0)
    c = ramp(d, [(0, "#34383f"), (0.5, "#565c66"), (1, "#8b929c")])
    save("S_Iron", c, h * 0.5, 0.9, smooth=0.58, metal=1.0)
    rd = np.abs(aniso(N, 11, 3, 3, 160))
    pl = n01(rd)
    fine = n01(aniso(N, 44, 7, 3, 161))
    low = n01(fbm(N, 3, 3, 162))
    fur = np.clip(1 - pl * 3.4, 0, 1)
    t = pl * 0.46 + fine * 0.26 + low * 0.28
    c = ramp(t, [(0, "#5d4635"), (0.45, "#7c6049"), (1, "#a58867")]) * (1 - 0.42 * fur[..., None])
    save("S_Bark", c, wrapblur(pl, 1.5) * 0.75 + fine * 0.1, 1.3, smooth=0.12)
    b = n01(fbm(N, 4, 4, 170))
    ln = np.clip((np.random.RandomState(3).rand(N, 1) * 0 + fbm(N, 8, 3, 171) - 0.22) * 9, 0, 1) * np.clip(
        np.sin(Y * 2 * np.pi * 11 + fbm(N, 2, 3, 172) * 9) * 3 - 1.4, 0, 1
    )
    c = ramp(b, [(0, "#cfd2dc"), (1, "#f6f5f2")]) * (1 - 0.75 * ln[..., None])
    save("S_BarkSilver", c, b * 0.3 - ln * 0.3, 0.9, smooth=0.2)
    w = np.sin(X * 2 * np.pi * 64) * 0.25 + np.sin(Y * 2 * np.pi * 64) * 0.25 + 0.5
    st = ((X * 6).astype(int) % 2)[..., None]
    c = (hx("#f4ecd8") * st + hx("#c8473a") * (1 - st)) * (0.86 + 0.14 * w[..., None])
    save("S_Awning", c, w * 0.15, 0.6, smooth=0.12)
    grain = n01(aniso(N, 3, 60, 4, 180))
    wide = n01(aniso(N, 2, 13, 3, 181))
    crack = np.clip((n01(aniso(N, 2, 34, 3, 182)) - 0.8) * 7, 0, 1)
    t = wide * 0.55 + grain * 0.45
    c = ramp(t, [(0, "#5a402c"), (0.5, "#71523a"), (1, "#8b694b")]) * (1 - 0.28 * crack[..., None])
    save("S_Timber", c, grain * 0.14 + wide * 0.12 - crack * 0.12, 0.9, smooth=0.2)


def cards(N=1024):
    """alpha cards: leaf clusters, blossoms, pine sprays, ferns"""
    import cairocffi as cairo

    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from face import surface, to_np, rgb

    def leafpath(c, x, y, a, L, w):
        c.save()
        c.translate(x, y)
        c.rotate(a)
        c.move_to(0, 0)
        c.curve_to(L * 0.25, -w, L * 0.75, -w * 0.8, L, 0)
        c.curve_to(L * 0.75, w * 0.8, L * 0.25, w, 0, 0)
        c.close_path()
        c.restore()

    def bleed(im):
        a = im[..., 3].astype(float) / 255
        rgbf = im[..., :3].astype(float)
        w = a.copy()
        acc = rgbf * a[..., None]
        col = rgbf.copy()
        for s in (2, 6, 18, 60):
            bw = nd.gaussian_filter(w, s)
            bc = np.stack([nd.gaussian_filter(acc[..., i], s) for i in range(3)], -1)
            f = bc / np.maximum(bw, 0.0001)[..., None]
            m = (a < 0.5) & (bw > 0.001) & (col.sum(-1) >= 0)
            fill = a < 0.5
            col[fill & (bw > 0.002)] = (
                np.where((w[fill & (bw > 0.002)] < 0.5)[..., None], f[fill & (bw > 0.002)], col[fill & (bw > 0.002)])
                if s == 2
                else np.where(
                    np.abs(col[fill & (bw > 0.002)]).sum(-1, keepdims=True) < 1,
                    f[fill & (bw > 0.002)],
                    col[fill & (bw > 0.002)],
                )
            )
        return np.dstack([np.clip(col, 0, 255), im[..., 3]]).astype(np.uint8)

    def cluster(name, cols, n, L, w, seed, R=0.42, star=False):
        r = np.random.RandomState(seed)
        s, c = surface(N, N)
        order = sorted([(r.rand(), r.rand() * 6.283, r.rand()) for _ in range(n)], key=lambda q: -q[0])
        for q, a, v in order:
            rad = N * R * np.sqrt(q) * (1.0 if not star else 1)
            x, y = (N / 2 + np.cos(a) * rad, N / 2 + np.sin(a) * rad)
            t = 1 - q * 0.75 + (v - 0.5) * 0.4
            col = cols[int(np.clip(t * len(cols), 0, len(cols) - 1))]
            k = N / 1024
            if star:
                for p in range(5):
                    b = p * 2 * np.pi / 5 + v * 6
                    leafpath(c, x, y, b, L * k * (0.8 + 0.4 * v), w * k)
                    c.set_source_rgba(*rgb(col))
                    c.fill()
                c.arc(x, y, L * k * 0.17, 0, 6.283)
                c.set_source_rgba(*rgb("#ffe48a"))
                c.fill()
            else:
                b = a + (r.rand() - 0.5) * 2.2
                leafpath(c, x, y, b, L * k * (0.7 + 0.6 * v), w * k * (0.8 + 0.4 * r.rand()))
                c.set_source_rgba(*rgb(col))
                c.fill()
                c.move_to(x, y)
                c.line_to(x + np.cos(b) * L * k * 0.7, y + np.sin(b) * L * k * 0.7)
                c.set_line_width(1.6 * k)
                c.set_source_rgba(*rgb("#ffffff", 0.16))
                c.stroke()
        im = bleed(to_np(s))
        Image.fromarray(im).save(f"{OUT}/{name}_A.png")

    cluster("F_LeafGreen", ["#325c30", "#437536", "#588c3e", "#78a64c", "#9dc05f"], 330, 112, 30, 1)
    cluster("F_LeafTeal", ["#2a524c", "#3a695d", "#51816f", "#729c85", "#9bbaa2"], 330, 112, 28, 2)
    cluster("F_LeafGold", ["#8a481f", "#ad6426", "#c98432", "#dba448", "#e8c470"], 330, 112, 30, 3)
    cluster("F_Blossom", ["#b8587f", "#cf7298", "#df8fae", "#eba9c2", "#f5c6d6"], 190, 50, 21, 4, star=True)
    cluster("F_Bush", ["#2f4f2c", "#3e6a34", "#517f3c", "#6e9a4a", "#91b45c"], 520, 74, 24, 5)
    s, c = surface(N, N)
    r = np.random.RandomState(7)
    k = N / 1024
    cols = ["#1f4b45", "#285f53", "#357463", "#4a8b75", "#66a489", "#86bb9f"]
    c.set_line_width(9 * k)
    c.move_to(0, N / 2)
    c.line_to(N * 0.93, N / 2)
    c.set_source_rgba(*rgb("#5b4636"))
    c.stroke()

    def twig(x0, y0, a, L, seed):
        q = np.random.RandomState(seed)
        n = int(L / (4.2 * k))
        c.set_line_width(4 * k)
        c.move_to(x0, y0)
        c.line_to(x0 + np.cos(a) * L * 0.92, y0 + np.sin(a) * L * 0.92)
        c.set_source_rgba(*rgb("#5b4a38"))
        c.stroke()
        for lay in range(3):
            for i in range(n):
                t = (i + q.rand()) / n
                sd = 1 if q.rand() < 0.5 else -1
                ln = (88 - 36 * t) * k * (0.75 + 0.5 * q.rand()) * (1 - 0.12 * lay)
                b = a + sd * (0.86 - 0.34 * t + q.rand() * 0.22) * (1 - 0.22 * lay)
                tone = np.clip(lay * 1.55 + t * 1.3 + q.rand() * 1.2 - 0.2, 0, len(cols) - 1)
                leafpath(c, x0 + np.cos(a) * L * t, y0 + np.sin(a) * L * t, b, ln, 5.6 * k)
                c.set_source_rgba(*rgb(cols[int(tone)]))
                c.fill()

    order = [(t, sd) for t in np.linspace(0.03, 0.86, 10) for sd in (1, -1)]
    for i, (t, sd) in enumerate(order):
        twig(N * (t + 0.012 * sd), N / 2, sd * (1.02 - 0.42 * t), N * (0.4 * (1 - t) ** 0.75 + 0.05), 100 + i)
    twig(N * 0.1, N / 2, 0, N * 0.86, 99)
    Image.fromarray(bleed(to_np(s))).save(f"{OUT}/F_Pine_A.png")
    g = np.linspace(0, 1, 256)[:, None] * np.ones((1, 32))
    for nm, st in (
        ("F_GrassBlade", [(0, "#33502b"), (0.45, "#547f38"), (0.85, "#7fa446"), (1, "#aac466")]),
        ("F_GrassMeadow", [(0, "#41602e"), (0.45, "#6d8d3f"), (0.85, "#a0a856"), (1, "#c6bf7c")]),
        ("F_GrassAsh", [(0, "#1d1722"), (0.5, "#4a2f44"), (0.85, "#8e4460"), (1, "#e07a7a")]),
        ("F_GrassSnow", [(0, "#4d6c79"), (0.5, "#7fa5b5"), (1, "#c4d8e2")]),
    ):
        Image.fromarray((ramp(g, st)[::-1] * 255).astype(np.uint8)).save(f"{OUT}/{nm}_A.png")


def banner():
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from paint import Cv

    c = Cv(512, 1024, "#26336f")
    c.grad([(0, "#16205a"), (1, "#3550a8")])
    G = "#f3c566"
    c.poly([(0.05, 0.03), (0.95, 0.03), (0.95, 0.97), (0.05, 0.97)], G, w=0.01)
    c.poly([(0.09, 0.05), (0.91, 0.05), (0.91, 0.95), (0.09, 0.95)], G, w=0.004)
    c.star(0.5, 0.58, 0.2, G, asp=1.35, inner=0.24)
    c.star(0.5, 0.58, 0.12, "#8fd0ff", asp=1.35, inner=0.26)
    c.dot(0.5, 0.58, 0.235, G, w=0.007)
    for s in (1, -1):
        c.scroll(0.5 + s * 0.1, 0.24, 0.05, G, w=0.006, flip=s)
        c.star(0.5 + s * 0.28, 0.84, 0.035, G)
        c.star(0.5 + s * 0.28, 0.14, 0.03, G)
    a = c.np()[..., :3].astype(float) / 255
    save("S_Banner", a, np.zeros((1024, 512)) if False else a.mean(-1) * 0.1, 0.5, smooth=0.12)


if __name__ == "__main__":
    import time

    t = time.time()
    os.makedirs(OUT, exist_ok=True)
    grounds()
    print("grounds", time.time() - t)
    if sys.argv[1:] == ["grounds"]:
        sys.exit()
    surfaces()
    print("surfaces", time.time() - t)
    cards()
    print("cards", time.time() - t)
    fs = sorted((f for f in os.listdir(OUT) if f.endswith("_A.png")))
    W = 8
    ims = [Image.open(f"{OUT}/{f}").convert("RGBA").resize((200, 200)) for f in fs]
    o = Image.new("RGBA", (W * 200, (len(ims) + W - 1) // W * 200), (120, 130, 150, 255))
    [o.alpha_composite(im, (i % W * 200, i // W * 200)) for i, im in enumerate(ims)]
    o.convert("RGB").save(ART + "/out/tex.png")
    print(fs)
