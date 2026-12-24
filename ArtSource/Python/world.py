"""Island generator: heightmap, terrain layers, vegetation density, object placement, map picture."""

from paths import ART
import numpy as np, ctypes, os, json, sys, struct
from scipy import ndimage as nd
from scipy.interpolate import CubicSpline
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from tex import grad_noise, n01, hx

OUT = ART + "/env/World"
os.makedirs(OUT, exist_ok=True)
N = 2049
S = 1024.0
HMIN, HRANGE = (-40.0, 420.0)
L = ctypes.CDLL(os.path.dirname(os.path.abspath(__file__)) + "/liberode.so")
ax = np.linspace(-S, S, N)
X, Y = np.meshgrid(ax, ax)


def noise(f, o, seed, g=0.5, ridged=False):
    M = 2048
    h = np.zeros((M, M))
    a = 1
    for i in range(o):
        n = grad_noise(M, f * 2**i, seed + i * 13)
        h += a * (1 - np.abs(n) * 2.1 if ridged else n)
        a *= g
    return np.pad(h, ((0, 1), (0, 1)), mode="wrap")


ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
D = lambda x, y: np.hypot(X - x, Y - y)
P = dict(
    start=(20, -838),
    village=(-70, -470),
    meadow=(230, -300),
    forest=(-560, -190),
    lake=(430, 80),
    lakeIsle=(430, 85),
    temple=(-235, 235),
    peak=(300, 640),
    pass_=(120, 430),
    arena=(-610, 600),
    ash=(-520, 470),
    cove=(690, -430),
    windmill=(150, -395),
    camp1=(60, -640),
    camp2=(300, -170),
    camp3=(-420, -260),
    camp4=(-620, -40),
    camp5=(-130, 90),
    camp6=(610, 260),
    camp7=(150, 300),
    camp8=(-430, 400),
    camp9=(330, 470),
)


def build():
    warp = noise(3, 4, 5) * 210
    r = np.hypot(X * 1.0, Y * 1.03) + warp
    isl = 1 - ss(700, 960, r)
    low = noise(4, 5, 11)
    mid = noise(9, 5, 23)
    fine = noise(48, 4, 37)
    h = -34 + 34 * ss(0, 0.38, isl) + isl * (13 + 20 * low + 7 * mid) + 2.5 * ss(0.3, 0.5, isl)
    hills = (
        np.exp(-((D(-560, -150) / 330) ** 2)) * (26 + 60 * np.maximum(low + 0.25, 0))
        + np.exp(-((D(620, -480) / 230) ** 2)) * 34
        + np.exp(-((D(-240, 240) / 250) ** 2)) * 30
        + np.exp(-((D(700, 300) / 220) ** 2)) * 30
    )
    h += hills * isl
    rid = n01(noise(5, 7, 51, 0.52, True), 0, 100)
    pk = np.exp(-((np.hypot((X - 330) / 1.15, Y - 660) / 235) ** 2))
    h += pk * (60 + 215 * rid**1.25) * ss(0.02, 0.4, isl)
    pk2 = np.exp(-((D(-660, 640) / 260) ** 2))
    h += pk2 * (40 + 85 * rid) * ss(0.02, 0.4, isl)
    d = np.hypot((X - 430) / 1.28, Y - 80) + mid * 32
    lake = 1 - ss(95, 205, d)
    h = h * (1 - lake) + lake * (-9 + 4 * fine)
    riv = np.array([(520, 0), (600, -70), (640, -160), (720, -230), (800, -270), (930, -300)], float)
    t = np.linspace(0, 1, 300)
    q = CubicSpline(np.linspace(0, 1, len(riv)), riv)(t)
    from scipy.spatial import cKDTree

    dr = cKDTree(q).query(np.stack([X.ravel(), Y.ravel()], 1))[0].reshape(N, N) + mid * 9
    rv = 1 - ss(9, 46, dr)
    h = h * (1 - rv) + np.minimum(h, -4.5) * rv
    isle = np.exp(-((D(*P["lakeIsle"]) / 36) ** 4))
    h = h * (1 - isle) + isle * 5.5
    H = h.astype(np.float32).copy()
    m = ss(-3, 4, h).astype(np.float32)
    L.erode(
        H.ctypes.data_as(ctypes.POINTER(ctypes.c_float)), m.ctypes.data_as(ctypes.POINTER(ctypes.c_float)), N, 420000, 7
    )
    h = nd.gaussian_filter(H, 0.8).astype(float) + fine * 0.55 * ss(0, 3, h)

    def flat(x, y, r0, r1, z, k=1.0):
        w = (1 - ss(r0, r1, D(x, y) + mid * 9)) * k
        return h * (1 - w) + (z + (h - z) * 0.03) * w

    zs = {}
    for nm, r0, r1, z in (
        ("village", 92, 165, 17),
        ("temple", 58, 120, 54),
        ("arena", 44, 92, 96),
        ("start", 26, 60, 3.2),
        ("windmill", 12, 34, 24),
        ("camp1", 16, 40, 12),
        ("camp2", 18, 42, 18),
        ("camp3", 18, 42, 42),
        ("camp4", 18, 42, 48),
        ("camp5", 18, 42, 40),
        ("camp6", 18, 42, 30),
        ("camp7", 18, 42, 62),
        ("camp8", 20, 46, 74),
        ("camp9", 18, 42, 128),
        ("peak", 13, 38, 0),
    ):
        if nm.startswith("camp") or nm == "peak":
            z = float(max(h[D(*P[nm]) < (24 if nm != "peak" else 12)].mean(), 3.5))
            r1 = 60 if nm != "peak" else r1
        h = flat(*P[nm], r0, r1, z)
        zs[nm] = z
    roads = [
        [P["start"], (45, -740), P["camp1"], (20, -575), P["village"]],
        [
            P["village"],
            (60, -430),
            P["windmill"],
            P["meadow"],
            P["camp2"],
            (282, -60),
            (240, 60),
            (232, 170),
            (200, 245),
            P["camp7"],
            P["pass_"],
            P["camp9"],
            (380, 545),
        ],
        [
            P["village"],
            (-190, -420),
            (-310, -330),
            P["camp3"],
            P["forest"],
            P["camp4"],
            (-560, 60),
            (-420, 140),
            P["temple"],
        ],
        [P["village"], (-120, -330), (-170, -180), (-150, -40), P["camp5"], (-180, 160), P["temple"]],
        [P["temple"], (-320, 310), P["camp8"], P["ash"], (-570, 530), P["arena"]],
        [P["camp7"], (0, 330), (-120, 270), P["temple"]],
    ]
    rd = np.full((N, N), 1000000000.0)
    acc = np.zeros((N, N))
    wt = np.zeros((N, N))
    lines = []
    for R_ in roads:
        R_ = np.array(R_, float)
        dd = np.r_[0, np.cumsum(np.linalg.norm(np.diff(R_, axis=0), axis=1))]
        n = int(dd[-1] / 2)
        C = CubicSpline(dd / dd[-1], R_)(np.linspace(0, 1, n))
        lines.append(C)
        ij = np.clip((C + S) / (2 * S) * (N - 1), 0, N - 1)
        z = nd.map_coordinates(h, [ij[:, 1], ij[:, 0]], order=1)
        z = nd.gaussian_filter1d(np.maximum(z, 1.6), 14, mode="nearest")
        dk, ik = cKDTree(C).query(np.stack([X.ravel(), Y.ravel()], 1), distance_upper_bound=40)
        dk = np.where(np.isinf(dk), 1000000000.0, dk).reshape(N, N)
        zk = z[np.clip(ik, 0, n - 1)].reshape(N, N)
        w = 1 - ss(3.6, 17, dk)
        h = h * (1 - w) + zk * w
        rd = np.minimum(rd, dk)
    w = 1 - ss(27, 50, D(*P["arena"]))
    h = h * (1 - w) + (zs["arena"] + (h - zs["arena"]) * 0.06) * w
    rd = rd + mid * 1.6
    road = 1 - ss(2.0, 4.6, rd)
    plaza = 1 - ss(20, 27, D(*P["village"]) + mid * 4)
    h = nd.gaussian_filter(h, 0.6)
    gy, gx = np.gradient(h, 2 * S / (N - 1))
    sl = np.hypot(gx, gy)
    nz = noise(14, 4, 71)
    A = {}
    ash = 1 - ss(150, 265, np.minimum(D(-610, 600), D(-520, 470) + 60) + mid * 60)
    snow = ss(118, 165, h + nz * 30 + (Y - 500) * 0.05) * (1 - ash)
    rock = ss(0.62, 0.98, sl + nz * 0.16)
    sand = 1 - ss(2.2, 5.0, h + nz * 1.8)
    forest = ss(
        0.35,
        0.75,
        np.exp(-((D(-560, -150) / 260) ** 2)) * 1.35 + nz * 0.45 + 0.25 * np.exp(-((D(-160, -40) / 130) ** 2)),
    )
    mead = ss(
        0.35,
        0.7,
        np.exp(-((np.hypot((X - 250) / 1.35, Y + 270) / 170) ** 2)) * 1.35
        + 0.85 * np.exp(-((D(-110, 60) / 120) ** 2))
        + 0.8 * np.exp(-((D(640, 180) / 130) ** 2))
        + nz * 0.35,
    )
    dirt = np.maximum(road, plaza * 0.92)
    w = np.zeros((8, N, N))
    rem = np.ones((N, N))
    for i, v in (
        (3, rock),
        (2, np.maximum(dirt, 0.0) * (1 - snow * 0.6)),
        (5, snow),
        (4, sand),
        (7, ash),
        (6, forest),
        (1, mead),
    ):
        w[i] = rem * v
        rem = rem * (1 - v)
    w[0] = rem
    w /= w.sum(0)
    cob = plaza
    return dict(
        h=h,
        w=w,
        sl=sl,
        road=road,
        rd=rd,
        plaza=plaza,
        ash=ash,
        snow=snow,
        forest=forest,
        mead=mead,
        rock=rock,
        sand=sand,
        zs=zs,
        lines=lines,
        nz=nz,
        mid=mid,
    )


def at(W, k, x, y):
    f = W[k] if isinstance(k, str) else k
    return nd.map_coordinates(
        f,
        [
            np.atleast_1d((np.asarray(y) + S) / (2 * S) * (N - 1)),
            np.atleast_1d((np.asarray(x) + S) / (2 * S) * (N - 1)),
        ],
        order=1,
        mode="nearest",
    )


TYPES = [
    "TreeOak",
    "TreeOakB",
    "TreeBlossom",
    "TreeSilver",
    "TreeGold",
    "TreePine",
    "TreePineSnow",
    "TreeAsh",
    "Bush",
    "RockA",
    "RockB",
    "RockC",
    "RockD",
    "CliffA",
    "CliffB",
    "CliffC",
    "CrystalCluster",
    "CrystalSpire",
]


def place(W):
    r = np.random.RandomState(9)
    out = []
    h, sl = (W["h"], W["sl"])
    keep = [
        (P["village"], 100),
        (P["temple"], 52),
        (P["arena"], 46),
        (P["start"], 26),
        (P["windmill"], 14),
        (P["lakeIsle"], 34),
    ] + [(P["camp%d" % i], 17) for i in range(1, 10)]

    def scatter(cell, prob, pick, sc, smax=0.55, hmin=2.4, road=5.5, sink=0.0, keepk=1.0, tilt=0):
        g = np.arange(-S + 20, S - 20, cell)
        x, y = np.meshgrid(g, g)
        x = (x + (r.rand(*x.shape) - 0.5) * cell * 0.95).ravel()
        y = (y + (r.rand(*y.shape) - 0.5) * cell * 0.95).ravel()
        p = prob(x, y)
        ok = r.rand(len(x)) < p
        ok &= at(W, "sl", x, y) < smax
        ok &= at(W, "h", x, y) > hmin
        ok &= at(W, "rd", x, y) > road
        for (cx, cy), rad in keep:
            ok &= np.hypot(x - cx, y - cy) > rad * keepk
        x, y = (x[ok], y[ok])
        z = at(W, "h", x, y)
        t = pick(x, y)
        s = sc[0] + (sc[1] - sc[0]) * r.rand(len(x))
        [
            out.append((TYPES.index(t_), x_, z_ - sink * s_, y_, r.rand() * 360, s_))
            for t_, x_, z_, y_, s_ in zip(t, x, z, y, s)
        ]
        return len(x)

    G = lambda k: lambda x, y: at(W, k, x, y)
    nzv = lambda x, y: at(W, "nz", x, y)
    ch = lambda *a: lambda x, y: [a[i] for i in r.randint(len(a), size=len(x))]
    c = {}
    c["forest"] = scatter(
        6.6,
        lambda x, y: ss(0.35, 0.8, G("forest")(x, y)) * (1 - G("snow")(x, y)) * 0.92,
        ch("TreeSilver", "TreeSilver", "TreeSilver", "TreeOakB", "TreePine"),
        (0.85, 1.45),
    )
    c["grove"] = scatter(
        13,
        lambda x, y: 0.42
        * ss(0.0, 0.35, nzv(x, y))
        * (1 - G("mead")(x, y) * 0.8)
        * (1 - G("forest")(x, y))
        * (1 - G("ash")(x, y))
        * (1 - G("snow")(x, y))
        * (1 - G("sand")(x, y)),
        ch("TreeOak", "TreeOak", "TreeOakB", "TreeGold", "TreeBlossom"),
        (0.85, 1.4),
    )
    c["blossom"] = scatter(
        17,
        lambda x, y: 0.3 * G("mead")(x, y)
        + 0.75 * np.exp(-((np.hypot(x + 70, y + 470) / 150) ** 2)) * (np.hypot(x + 70, y + 470) > 104),
        ch("TreeBlossom"),
        (0.9, 1.35),
    )
    c["pine"] = scatter(
        8.2,
        lambda x, y: 0.75
        * ss(50, 80, at(W, "h", x, y))
        * (1 - ss(150, 200, at(W, "h", x, y)))
        * (1 - G("ash")(x, y))
        * ss(0.05, 0.35, nzv(x, y) + 0.28)
        * (1 - G("snow")(x, y)),
        ch("TreePine"),
        (0.8, 1.35),
        smax=0.72,
    )
    c["pines"] = scatter(
        10.5,
        lambda x, y: 0.6 * G("snow")(x, y) * (1 - ss(215, 270, at(W, "h", x, y))),
        ch("TreePineSnow"),
        (0.75, 1.25),
        smax=0.75,
    )
    c["ash"] = scatter(
        14, lambda x, y: 0.55 * G("ash")(x, y), ch("TreeAsh", "TreeAsh", "CrystalSpire"), (0.8, 1.5), smax=0.6
    )
    c["bush"] = scatter(
        8.5,
        lambda x, y: 0.3
        * (1 - G("ash")(x, y))
        * (1 - G("snow")(x, y))
        * (1 - G("sand")(x, y))
        * ss(-0.05, 0.3, nzv(x + 90, y)),
        ch("Bush"),
        (0.8, 1.7),
    )
    c["rock"] = scatter(
        15,
        lambda x, y: 0.16 + 0.45 * G("rock")(x, y) + 0.25 * G("sand")(x, y),
        ch("RockA", "RockB", "RockC", "RockD", "RockD"),
        (0.45, 1.9),
        smax=1.4,
        hmin=-1.0,
        sink=0.18,
    )
    c["cliff"] = scatter(
        27,
        lambda x, y: 0.55 * ss(0.75, 1.1, at(W, "sl", x, y)),
        ch("CliffA", "CliffB", "CliffC"),
        (0.7, 1.55),
        smax=9,
        hmin=-2,
        road=13,
        sink=1.6,
        keepk=1.3,
    )
    c["cry"] = scatter(60, lambda x, y: 0.28 * (1 - G("sand")(x, y)), ch("CrystalCluster"), (0.7, 1.5))
    print({k: int(v) for k, v in c.items()}, len(out))
    return out


def picture(W):
    h, w = (W["h"], W["w"])
    cols = [hx(c) for c in ("#7fb85a", "#c3cf6e", "#d0ab7c", "#a5a6ab", "#f0deb0", "#f6faff", "#4f8b5c", "#574a5e")]
    im = sum((w[i][..., None] * cols[i] for i in range(8)))
    gy, gx = np.gradient(nd.gaussian_filter(h, 1.2))
    n = np.stack([-gx, -gy, np.ones_like(h) * 1.1], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    sh = np.clip(n @ np.array([-0.55, 0.55, 0.63]), 0, 1)
    im = im * (0.52 + 0.66 * sh)[..., None]
    dp = np.clip(-h / 26, 0, 1)
    sea = (h < 0)[..., None]
    wc = hx("#9be0e6") * (1 - dp[..., None]) + hx("#2f7fae") * dp[..., None]
    im = np.where(sea, wc, im)
    foam = np.clip(1 - np.abs(h) / 0.9, 0, 1)[..., None] * 0.8
    im = im * (1 - foam) + foam
    dash = np.zeros((N, N))
    for C in W["lines"]:
        ij = ((C + S) / (2 * S) * (N - 1)).astype(int)
        [
            dash.__setitem__((slice(max(b - 2, 0), b + 3), slice(max(a - 2, 0), a + 3)), 1)
            for k, (a, b) in enumerate(ij)
            if k % 7 < 4
        ]
    im = im * (1 - 0.55 * dash[..., None]) + hx("#fff4d2") * 0.55 * dash[..., None]
    return np.clip(im, 0, 1)


if __name__ == "__main__":
    import time

    t = time.time()
    W = build()
    h = W["h"]
    print("terrain", round(time.time() - t, 1), "h", h.min().round(1), h.max().round(1))
    u = np.clip((h - HMIN) / HRANGE, 0, 1)
    (u * 65535 + 0.5).astype("<u2").tofile(OUT + "/Heightmap.bytes")
    w = W["w"]
    sp = np.stack([nd.zoom(w[i][:-1, :-1], 0.5, order=1) for i in range(8)])
    sp = np.clip(sp, 0, None)
    sp /= sp.sum(0)
    b = np.round(sp * 255).astype(np.uint8)
    b[0] = np.clip(b[0].astype(int) + 255 - b.astype(int).sum(0), 0, 255)
    np.moveaxis(b, 0, -1).tofile(OUT + "/Splatmap.bytes")
    lay = np.array(
        [
            ((np.asarray(Image.open(ART + f"/env/Textures/G_{g}_A.png").convert("RGB")) / 255.0) ** 2.2).mean((0, 1))
            for g in ("Grass", "Meadow", "Dirt", "Rock", "Sand", "Snow", "Forest", "Ash")
        ]
    )
    tint = np.tensordot(np.moveaxis(sp, 0, -1), lay, 1) ** (1 / 2.2)
    Image.fromarray((np.clip(tint[::-1], 0, 1) * 255).astype(np.uint8)).save(OUT + "/TerrainTint.png")
    veg = np.stack([w[0] * (1 - W["road"]) * (1 - W["plaza"]), w[1], w[6], np.maximum(w[7], 0)], -1)[:-1, :-1]
    veg = np.stack([nd.zoom(veg[..., i], 0.5, order=1) for i in range(4)], -1)
    snw = nd.zoom(w[5][:-1, :-1], 0.5, order=1)
    veg = np.dstack([veg, snw])
    (np.clip(veg, 0, 1) * 255).astype(np.uint8).tofile(OUT + "/Vegetation.bytes")
    pl = place(W)
    f = open(OUT + "/Placements.bytes", "wb")
    f.write(struct.pack("<i", len(pl)))
    [f.write(struct.pack("<ifffff", *p)) for p in pl]
    f.close()
    im = picture(W)
    Image.fromarray((im[::-1] * 255).astype(np.uint8)).resize((2048, 2048), Image.LANCZOS).save(
        OUT + "/WorldMap.jpg", quality=93
    )
    Image.fromarray((im[::-1] * 255).astype(np.uint8)).resize((1000, 1000)).save(ART + "/out/map.png")
    Pz = {k: [float(v[0]), float(at(W, "h", v[0], v[1])[0]), float(v[1])] for k, v in P.items()}
    json.dump(
        dict(types=TYPES, size=2048, heightMin=HMIN, heightRange=HRANGE, places=Pz),
        open(OUT + "/WorldInfo.json", "w"),
        indent=1,
    )
    np.save(ART + "/out/height.npy", h.astype(np.float32))
    print("done", round(time.time() - t, 1), Pz)
