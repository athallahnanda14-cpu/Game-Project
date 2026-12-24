"""Hand-designed placement of buildings, ruins and props (Unity coordinates: x east, z north, yaw clockwise from north)."""

from paths import ART, GAME
import json, math, random, numpy as np
from PIL import Image, ImageDraw

R = random.Random(12)
L = []
h = np.load(ART + "/out/height.npy")
OUT = ART + "/env/World/Structures.json"


def H(x, z):
    x, z = (min(max(x + 1024, 0), 2047), min(max(z + 1024, 0), 2047))
    i, j = (int(z), int(x))
    a, b = (z - i, x - j)
    return float((h[i, j] * (1 - b) + h[i, j + 1] * b) * (1 - a) + (h[i + 1, j] * (1 - b) + h[i + 1, j + 1] * b) * a)


def put(n, x, z, yaw=0, y=0.0, s=1.0, grp="Dunia", fixed=None):
    L.append(
        dict(
            name=n,
            group=grp,
            x=round(x, 2),
            y=round(fixed if fixed is not None else H(x, z) + y, 3),
            z=round(z, 2),
            yaw=round(yaw % 360, 1),
            scale=round(s, 3),
        )
    )


P = lambda cx, cz, a, r: (cx + r * math.sin(math.radians(a)), cz + r * math.cos(math.radians(a)))


def top(cx, cz, r):
    return max((H(cx + a, cz + b) for a in range(-r, r + 1) for b in range(-r, r + 1) if a * a + b * b <= r * r))


def village(cx=-70, cz=-470):
    g = "Desa Lentera"
    put("Statue", cx, cz, 180, grp=g)
    for a, r, n in (
        (8, 40, "HouseTownA"),
        (42, 46, "MageTower"),
        (104, 41, "HouseCottageB"),
        (166, 42, "HouseTownB"),
        (200, 45, "GuildHall"),
        (232, 40, "HouseCottageA"),
        (262, 42, "HouseTownA"),
        (316, 42, "HouseCottageB"),
        (24, 64, "HouseCottageA"),
        (118, 64, "HouseTownB"),
        (182, 66, "HouseCottageA"),
        (218, 66, "HouseCottageB"),
        (248, 65, "HouseTownB"),
        (276, 66, "HouseCottageA"),
        (324, 66, "HouseTownA"),
    ):
        x, z = P(cx, cz, a, r)
        put(n, x, z, a + 180 + R.uniform(-7, 7), y=-0.05, grp=g)
    for a, r in ((249, 22.5), (264, 23), (232, 23)):
        x, z = P(cx, cz, a, r)
        put("MarketStall", x, z, a + 180, grp=g)
    x, z = P(cx, cz, 285, 17)
    put("Well", x, z, 0, grp=g)
    for i in range(10):
        a = i * 36 + 18
        x, z = P(cx, cz, a, 25.5)
        put("LampPost", x, z, a - 90, grp=g)
    for a in (30, 90, 150, 210, 330):
        x, z = P(cx, cz, a, 14.5)
        put("Bench", x, z, a + 180, grp=g)
    for a, r in ((112, 24), (116, 25.4), (109, 25.6), (252, 26.5), (244, 26.2), (190, 31)):
        x, z = P(cx, cz, a, r)
        put("Crate", x, z, R.uniform(0, 90), grp=g)
        x, z = P(cx, cz, a + 3.4, r + 0.6)
        put("Barrel", x, z, R.uniform(0, 90), grp=g)
    for a in (139, 73, 293, 340):
        for s in (-8.5, 8.5):
            x, z = P(cx, cz, a + s, 34)
            put("Banner", x, z, a, grp=g)
        x, z = P(cx, cz, a + 5, 52)
        put("SignPost", x, z, a + 180, grp=g)
    for a0 in (20, 112, 176, 226, 256, 306):
        for i in range(6):
            a = a0 + i * 1.75 - 4
            x, z = P(cx, cz, a, 76)
            put("Fence", x, z, a + 180, grp=g)


def lamps(line, step, off, g):
    for (x0, z0), (x1, z1) in zip(line[:-1], line[1:]):
        d = math.hypot(x1 - x0, z1 - z0)
        n = int(d // step)
        yaw = math.degrees(math.atan2(x1 - x0, z1 - z0))
        for i in range(n):
            t = (i + 0.5) / n
            s = 1 if i % 2 else -1
            nx, nz = (math.cos(math.radians(yaw)), -math.sin(math.radians(yaw)))
            put(
                "LampPost",
                x0 + (x1 - x0) * t + nx * off * s,
                z0 + (z1 - z0) * t + nz * off * s,
                yaw + (0 if s > 0 else 180),
                grp=g,
            )


def windmill():
    put("Windmill", 156, -389, 215, grp="Kincir Angin")
    x, z = P(156, -389, 215, 2.35)
    put("WindmillBlades", x, z, 215, y=6.1, grp="Kincir Angin")
    [put("Fence", *P(156, -389, a, 9), a + 180, grp="Kincir Angin") for a in range(0, 150, 14)]
    put("Crate", 150, -396, 20, grp="Kincir Angin")
    put("Barrel", 151.4, -396.8, 0, grp="Kincir Angin")


def temple(cx=-235, cz=235):
    g = "Kuil Aether"
    y = top(cx, cz, 21) - 0.03
    for i in range(-4, 5):
        for j in range(-4, 5):
            if abs(i) + abs(j) < 7 and R.random() > 0.05 * (abs(i) + abs(j) > 4) * 3:
                put("FloorSlab", cx + i * 4, cz + j * 4, R.choice((0, 90, 180, 270)), grp=g, fixed=y + 0.02)
    for a in range(0, 360, 30):
        if a in (0, 180):
            continue
        x, z = P(cx, cz, a, 21)
        put(R.choice(("Column", "Column", "ColumnBroken")), x, z, R.uniform(0, 360), grp=g)
    for a in (0, 180):
        x, z = P(cx, cz, a, 21.5)
        put("Arch", x, z, a, grp=g)
    for a in (45, 135, 225, 315):
        x, z = P(cx, cz, a, 29)
        put("Obelisk", x, z, a, grp=g)
    put("Altar", cx, cz + 30.5, 0, grp=g)
    put("Statue", cx, cz + 47, 180, grp=g)
    [put("Stairs", cx, cz + s * 18.4, 0 if s < 0 else 180, y=-1.42, grp=g) for s in ()]
    for a, r in ((62, 33), (100, 36), (120, 31), (238, 34), (265, 38), (292, 32)):
        x, z = P(cx, cz, a, r)
        put("RuinWall", x, z, a + R.uniform(-15, 15), grp=g)
    for a, r in ((75, 26), (110, 41), (205, 28), (250, 27), (300, 40), (20, 30), (160, 33)):
        x, z = P(cx, cz, a, r)
        put("ColumnFallen", x, z, R.uniform(0, 360), y=-0.05, grp=g)
    for s in (-1, 1):
        [put("Column" if i % 3 else "ColumnBroken", cx + 1 + s * 5.0, cz - 34 - i * 8, 0, grp=g) for i in range(3)]


def arena(cx=-610, cz=600):
    g = "Takhta Gerhana"
    y = top(cx, cz, 23) + 0.12
    put("BossArena", cx, cz, 0, grp=g, fixed=y)
    x, z = P(cx, cz, 150, 25.0)
    put("Stairs", x, z, 150, grp=g, fixed=y - 1.5)
    x, z = P(cx, cz, 330, 18.5)
    put("Throne", x, z, 150, grp=g, fixed=y)
    x, z = P(cx, cz, 150, 23.5)
    put("EclipseGate", x, z, 150, y=-0.3, grp=g)
    for a in (30, 75, 105, 195, 225, 270, 295):
        x, z = P(cx, cz, a, 27 + R.uniform(-1, 4))
        put("CrystalSpire", x, z, R.uniform(0, 360), s=R.uniform(0.9, 1.7), y=-0.6, grp=g)
    for a in (20, 60, 100, 200, 240, 280):
        x, z = P(cx, cz, a, 24.5)
        put("ColumnBroken", x, z, R.uniform(0, 360), grp=g)
    for i in range(5):
        for s in (-1, 1):
            t = 32 + i * 14
            x, z = P(cx, cz, 150, t)
            nx, nz = (math.cos(math.radians(150)) * 6.5 * s, -math.sin(math.radians(150)) * 6.5 * s)
            put("Banner" if i % 2 else "CrystalSpire", x + nx, z + nz, 150, s=1 if i % 2 else 0.7, grp=g)


def camps():
    for i, (x, z) in enumerate(
        (
            (60, -640),
            (300, -170),
            (-420, -260),
            (-620, -40),
            (-130, 90),
            (610, 260),
            (150, 300),
            (-430, 400),
            (330, 470),
        )
    ):
        g = "Perkemahan"
        a0 = R.uniform(0, 360)
        for k in range(3):
            p = P(x, z, a0 + k * 120, 11 + R.uniform(0, 2))
            put("Banner", *p, a0 + k * 120 + 180, grp=g)
        for k in range(5):
            p = P(x, z, a0 + 40 + k * 14, 9.5 + k % 2 * 1.3)
            put("Crate" if k % 2 else "Barrel", *p, R.uniform(0, 90), grp=g)
        for k in range(4):
            p = P(x, z, a0 + 190 + k * 13, 12.5)
            put("Fence", *p, a0 + 190 + k * 13 + 180, grp=g)


def scenic():
    g = "Pemandangan"
    put("CrystalSpire", 3, -849, 40, s=1.5, y=-0.7, grp=g)
    put("CrystalCluster", 7, -846, 0, s=1.3, grp=g)
    put("Obelisk", 44, -838, 0, y=-0.3, grp=g)
    [
        put("ColumnFallen" if i % 2 else "ColumnBroken", x, z, a, y=-0.2, grp=g)
        for i, (x, z, a) in enumerate(((-2, -822, 30), (36, -808, 70), (52, -800, 10), (-14, -806, 140)))
    ]
    for x, z, a in (
        (-10, 20, 30),
        (40, 40, 80),
        (-60, 200, 10),
        (90, 180, 60),
        (-330, 60, 120),
        (480, -200, 45),
        (640, -90, 15),
        (-280, -80, 100),
        (0, 560, 40),
        (560, 520, 70),
    ):
        put("RuinWall", x, z, a, grp=g)
        put("Column", x + 6, z + 3, 0, grp=g)
        put("ColumnBroken", x - 5, z + 5, 0, grp=g)
        put("ColumnFallen", x + 3, z - 6, a + 40, y=-0.05, grp=g)
    for x, z, y, s, a in (
        (-90, 330, 118, 3.2, 20),
        (-190, 380, 150, 4.5, 80),
        (-330, 300, 128, 3.0, 160),
        (-60, 250, 96, 1.8, 40),
        (-150, 440, 184, 3.6, 200),
        (420, 200, 96, 3.4, 60),
        (520, 120, 128, 4.4, 10),
        (340, -80, 104, 2.6, 130),
        (40, -300, 110, 3.0, 300),
        (-420, 620, 170, 4.8, 250),
        (-700, 420, 160, 3.6, 30),
        (130, 120, 142, 5.0, 90),
    ):
        put("FloatingIsland", x, z, a, s=s, grp=g, fixed=y)
        s > 3.3 and put("Column", x, z, 0, s=1.2, grp=g, fixed=y + 0.4 * s)
    put("Altar", 300, 646, 0, grp=g)
    [put("Obelisk", *P(300, 641, a, 11), a, grp=g, y=-0.4) for a in (45, 135, 225, 315)]
    put("Arch", 318, 604, 20, y=-0.5, grp=g)
    put("Statue", 430, 90.5, 180, grp=g)
    [put("Column", *P(430, 85, a, 11), 0, grp=g) for a in range(0, 360, 60)]
    [
        put("SignPost", x, z, a, grp=g)
        for x, z, a in (
            (66, -627, 200),
            (246, -276, 20),
            (-540, -168, 100),
            (-150, -34, 0),
            (242, 74, 60),
            (-206, 300, 300),
            (310, 440, 180),
            (-500, 440, 130),
        )
    ]
    put("Bridge", 268, 84, 90, grp=g, fixed=0.35)


village()
lamps([(-52, -494), (20, -575), (54, -632)], 27, 4.6, "Jalan")
lamps([(-34, -459), (60, -430), (140, -400)], 27, 4.6, "Jalan")
windmill()
temple()
arena()
camps()
scenic()
json.dump(dict(items=L), open(OUT, "w"), indent=0)
print(len(L), "structures")
LIB = {a["name"]: a for a in json.load(open(ART + "/fbx/Environment/EnvironmentLibrary.json"))["assets"]}


def foot(o):
    """Footprint of a structure as an oriented box in world space: centre, half sizes and axes."""
    a = LIB[o["name"]]
    s = o["scale"]
    x0, y0, _ = a["min"]
    x1, y1, _ = a["max"]
    cx, cz = (-(x0 + x1) / 2 * s, -(y0 + y1) / 2 * s)
    t = math.radians(o["yaw"])
    c, n = (math.cos(t), math.sin(t))
    return (o["x"] + cx * c + cz * n, o["z"] - cx * n + cz * c, (x1 - x0) / 2 * s, (y1 - y0) / 2 * s, c, n)


def distance_to(f, x, z):
    """Signed distance from points to the box (negative inside)."""
    px, pz = (x - f[0], z - f[1])
    lx, lz = (px * f[4] - pz * f[5], px * f[5] + pz * f[4])
    qx, qz = (np.abs(lx) - f[2], np.abs(lz) - f[3])
    return np.hypot(np.maximum(qx, 0), np.maximum(qz, 0)) + np.minimum(np.maximum(qx, qz), 0)


def clear_plants():
    W = ART + "/env/World/"
    solid = [(o, foot(o)) for o in L if not o["name"].startswith(("Floating", "WindmillBlades"))]
    raw = open(W + "Placements.bytes", "rb").read()
    n = int(np.frombuffer(raw[:4], "<i4")[0])
    it = np.frombuffer(raw[4:], np.dtype([("t", "<i4"), ("p", "<f4", 3), ("yaw", "<f4"), ("s", "<f4")])).copy()
    types = json.load(open(W + "WorldInfo.json"))["types"]
    keep = np.ones(n, bool)
    size = np.array(
        [
            2.6 if t.startswith("Tree") else 1.4 if t in ("Bush", "RockA", "RockB", "RockC", "RockD") else 4.0
            for t in types
        ]
    )[it["t"]]
    for o, f in solid:
        near = np.hypot(it["p"][:, 0] - f[0], it["p"][:, 2] - f[1]) < 40
        d = distance_to(f, it["p"][:, 0], it["p"][:, 2])
        keep &= ~(near & (d < size * np.clip(it["s"], 0.7, 1.6)))
    G = json.load(open(GAME + "/Data/world.json"))
    spots = [
        (k["x"], k["z"], r)
        for name, r in (("npcs", 3.2), ("waypoints", 4.2), ("chests", 2.6), ("camps", 9.0))
        for k in G[name]
    ] + [(18, -818, 6)]
    for x, z, r in spots:
        keep &= np.hypot(it["p"][:, 0] - x, it["p"][:, 2] - z) > r
    it = it[keep]
    open(W + "Placements.bytes", "wb").write(np.array([len(it)], "<i4").tobytes() + it.tobytes())
    print("plants", n, "->", len(it))
    veg = np.frombuffer(open(W + "Vegetation.bytes", "rb").read(), np.uint8).reshape(1024, 1024, 5).copy()
    g = np.arange(1024) * 2 - 1023.0
    X, Z = np.meshgrid(g, g)
    before = veg.sum()
    for o, f in solid:
        if o["name"] in ("Fence", "LampPost", "Banner", "SignPost"):
            continue
        r = math.hypot(f[2], f[3]) + 3
        i0, i1 = [int(np.clip((f[1] + k * r + 1024) / 2, 0, 1023)) for k in (-1, 1)]
        j0, j1 = [int(np.clip((f[0] + k * r + 1024) / 2, 0, 1023)) for k in (-1, 1)]
        sl = (slice(i0, i1 + 1), slice(j0, j1 + 1))
        d = distance_to(f, X[sl], Z[sl])
        m = np.clip((d - 0.2) / 1.4, 0, 1)
        veg[sl] = (veg[sl] * m[..., None]).astype(np.uint8)
    for x, z, r in spots:
        d = np.hypot(X - x, Z - z)
        m = np.clip((d - r * 0.35) / 2.5, 0, 1)
        veg[:] = (veg * m[..., None]).astype(np.uint8)
    open(W + "Vegetation.bytes", "wb").write(veg.tobytes())
    print("grass kept %.2f%%" % (100.0 * veg.sum() / before))
    for x, z, r in spots:
        for o, f in solid:
            if o["group"] == "Perkemahan" or o["name"] in ("FloorSlab", "BossArena"):
                continue
            d = float(distance_to(f, np.array(x), np.array(z)))
            if d < 1.15:
                print("too close", (x, z), o["name"], round(d, 2))


clear_plants()
im = Image.open(ART + "/out/map.png").convert("RGB").resize((2048, 2048))
d = ImageDraw.Draw(im)
C = dict(
    House="#ff5030",
    Guild="#ff5030",
    Mage="#ff5030",
    Lamp="#ffff60",
    Column="#ffffff",
    Floor="#e0e0ff",
    Floating="#ff60ff",
)
for o in L:
    x, y = (o["x"] + 1024, 1024 - o["z"])
    c = next((v for k, v in C.items() if o["name"].startswith(k)), "#202020")
    r = 4 if "House" in o["name"] or "Guild" in o["name"] else 1.6
    d.ellipse([x - r, y - r, x + r, y + r], fill=c)
    a = math.radians(o["yaw"])
    r > 3 and d.line([x, y, x + math.sin(a) * 8, y - math.cos(a) * 8], fill="#ffffff", width=2)
A = [im.crop((854, 1394, 1054, 1594)), im.crop((689, 689, 889, 889)), im.crop((314, 324, 514, 524))]
o = Image.new("RGB", (1500, 500))
[o.paste(a.resize((500, 500)), (i * 500, 0)) for i, a in enumerate(A)]
o.save(ART + "/out/structures.png")
