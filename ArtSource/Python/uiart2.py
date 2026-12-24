from paths import ART
import sys, os

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from uiart import *
import cairocffi as cairo

ELEM = dict(
    Lyra=("lux", "#ffd873"),
    Kaelis=("ignis", "#ff6133"),
    Seraphine=("umbra", "#ad5cff"),
    Mirelle=("aqua", "#3db8ff"),
    Sylvie=("ventus", "#5cffad"),
    Freya=("glacies", "#9eedff"),
)
YAW = dict(Lyra=24, Kaelis=22, Seraphine=20, Mirelle=-18, Sylvie=24, Freya=26)


def express(P, w):
    o = 0
    for m in P.ms:
        n = len(m.V)
        K = getattr(m, "keys", None) or {}
        for k, a in w.items():
            if k in K:
                d = np.asarray(K[k])
                d = d if np.abs(d).max() < 0.2 else d - m.V
                P.V[o : o + n] += a * d
        o += n


def hexc(h):
    return tuple((int(h[i : i + 2], 16) / 255 for i in (1, 3, 5)))


def surf(w, h):
    return cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h)


def toimg(s):
    a = np.frombuffer(s.get_data(), np.uint8).reshape(s.get_height(), s.get_stride() // 4, 4)[:, : s.get_width()]
    al = a[..., 3:4].astype(np.float32)
    c = a[..., 2::-1].astype(np.float32) * 255 / np.maximum(al, 1)
    return Image.fromarray(np.dstack([np.clip(c, 0, 255), al]).astype(np.uint8), "RGBA")


def star(c, x, y, r, inner=0.24, n=4, rot=0):
    for i in range(n * 2):
        a = rot + i * math.pi / n - math.pi / 2
        q = r if i % 2 == 0 else r * inner
        (c.line_to if i else c.move_to)(x + math.cos(a) * q, y + math.sin(a) * q)
    c.close_path()


def aura(W, H, col, seed):
    s = surf(W, H)
    c = cairo.Context(s)
    r_, g, b = hexc(col)
    cx, cy = (W * 0.5, H * 0.46)
    R = W * 0.44
    rng = np.random.RandomState(seed)
    for rad, a in ((R * 1.1, 0.55), (R * 0.75, 0.35)):
        p = cairo.RadialGradient(cx, cy, 0, cx, cy, rad)
        p.add_color_stop_rgba(0, r_, g, b, a)
        p.add_color_stop_rgba(0.55, r_, g, b, a * 0.45)
        p.add_color_stop_rgba(1, r_, g, b, 0)
        c.set_source(p)
        c.paint()
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    L = lambda w, a: (
        c.set_line_width(w),
        c.set_source_rgba(min(1, r_ * 0.5 + 0.55), min(1, g * 0.5 + 0.55), min(1, b * 0.5 + 0.55), a),
    )
    for q, w, a in ((1, 5, 0.85), (0.955, 2, 0.7), (0.8, 2.5, 0.65), (0.5, 2, 0.5)):
        L(w, a)
        c.arc(cx, cy, R * q, 0, 2 * math.pi)
        c.stroke()
    for i in range(48):
        a = i * math.pi / 24
        q0, q1 = (0.83, 0.925) if i % 4 == 0 else (0.86, 0.9)
        L(3 if i % 4 == 0 else 2, 0.6)
        c.move_to(cx + math.cos(a) * R * q0, cy + math.sin(a) * R * q0)
        c.line_to(cx + math.cos(a) * R * q1, cy + math.sin(a) * R * q1)
        c.stroke()
    for k in range(2):
        for i in range(5):
            a = k * math.pi / 4 + i * math.pi / 2
            (c.line_to if i else c.move_to)(cx + math.cos(a) * R * 0.8, cy + math.sin(a) * R * 0.8)
        L(2.5, 0.55)
        c.stroke()
    for i in range(8):
        a = i * math.pi / 4
        c.set_source_rgba(1, 1, 1, 0.85)
        star(c, cx + math.cos(a) * R * 0.8, cy + math.sin(a) * R * 0.8, 20)
        c.fill()
    for i in range(70):
        x, y = (rng.rand() * W, rng.rand() * H)
        q = 3 + rng.rand() ** 3 * 22
        al = 0.25 + rng.rand() * 0.6
        c.set_source_rgba(min(1, r_ * 0.5 + 0.5), min(1, g * 0.5 + 0.5), min(1, b * 0.5 + 0.5), al)
        star(c, x, y, q, 0.22) if i % 2 else c.arc(x, y, q * 0.28, 0, 7)
        c.fill()
    return toimg(s)


def splash(ch):
    P, p, ex, mats = posed(ch, WPN[ch][1] + "Show", 3.0)
    express(P, dict(MouthSmile=0.7, BrowUp=0.2))
    W, H = (1300, 1500)
    if WPN[ch][1] == "Sword":
        p = dict(p, rb=np.array([-0.2, 0.3, -0.93]))
    f = Shot(
        lambda bg, **k: P.shot(p, ex, mats, bg=bg, **k),
        W=W,
        H=H,
        yaw=YAW[ch],
        pitch=3,
        target=(0, 0, {"Pole": 0.97, "Great": 1.03}.get(WPN[ch][1], 0.93)),
        dist={"Pole": 5.15, "Great": 5.45}.get(WPN[ch][1], 4.75),
        fov=24,
        ss=2,
        outline=0.0009,
    )
    fig = Image.fromarray(rgba(f, H), "RGBA")
    bg = aura(W, H, ELEM[ch][1], hash(ch) % 999)
    glow = Image.new("RGBA", (W, H), tuple((int(v * 255) for v in hexc(ELEM[ch][1]))) + (0,))
    a = (
        fig.split()[3]
        .resize((W // 4, H // 4))
        .filter(ImageFilter.GaussianBlur(9))
        .resize((W, H))
        .point(lambda v: int(v * 0.55))
    )
    glow.putalpha(a)
    im = Image.alpha_composite(Image.alpha_composite(bg, glow), fig)
    im.save(f"{OUT}/splash_{ch.lower()}.png")
    return im


def portrait(ch):
    P = Puppet(ART + f"/out/pkl/{ch}.pkl")
    express(P, dict(MouthSmile=0.8, BrowUp=0.2))
    p = CLIP["Idle"].pose(0)
    c = hexc(ELEM[ch][1])
    f = Shot(
        lambda bg, **k: P.shot(p, None, None, bg=bg, **k),
        W=320,
        H=320,
        yaw=20,
        pitch=2,
        target=(0, 0, 1.475),
        dist=3.0,
        fov=8.6,
        ss=3,
        outline=0.0008,
    )
    fig = Image.fromarray(rgba(f, 320), "RGBA")
    y = np.linspace(0, 1, 320)[:, None, None]
    g = (np.array(c) * 0.55 + 0.1) * (1 - y) + (np.array(c) * 0.25 + 0.05) * y
    bg = Image.fromarray(
        (np.dstack([np.broadcast_to(g, (320, 320, 3)), np.ones((320, 320))]) * 255).astype(np.uint8), "RGBA"
    )
    im = Image.alpha_composite(bg, fig)
    im.save(f"{OUT}/portrait_{ch.lower()}.png")
    return im


def cutin(ch, W=1000, H=480, tilt=5, eyes=0.44, height=0.265):
    """Close-up for the ultimate cut-in: battle stance, stern brows, camera slightly rolled, eyes at a fixed height."""
    P = Puppet(ART + f"/out/pkl/{ch}.pkl")
    express(P, dict(BrowAngry=0.95, MouthSmile=0.4, EyeWide=0.12))
    pose = CLIP[WPN[ch][1] + "Idle"].pose(0.2)
    w, h = int(W * 1.12), int(H * 1.4)
    z = (1.535 if ch == "Mirelle" else 1.488) - (0.5 - eyes) * height
    f = Shot(
        lambda bg, **k: P.shot(pose, None, None, bg=bg, **k),
        W=w,
        H=h,
        yaw=8 if ch == "Mirelle" else 13,
        pitch=-4,
        target=(0, 0, z),
        dist=3.0,
        fov=math.degrees(2 * math.atan(height * h / H / 6)),
        ss=3,
        outline=0.0007,
    )
    im = Image.fromarray(rgba(f, h), "RGBA").rotate(tilt, Image.BICUBIC)
    x, y = (w - W) // 2, (h - H) // 2
    im = im.crop((x, y, x + W, y + H))
    im.save(f"{OUT}/cutin_{ch.lower()}.png", optimize=True)
    return im


def weapon(n):
    ms, mats = loadw(n)
    ms = [m.copy() for m in ms]
    V = np.concatenate([m.V for m in ms])
    a = math.radians(-42 if "Tome" not in n else 0)
    lo, hi = (V.min(0), V.max(0))
    c = (lo + hi) / 2
    R = np.array([[math.cos(a), -math.sin(a)], [math.sin(a), math.cos(a)]])
    for m in ms:
        Q = m.V - c
        XY = Q[:, :2] @ R.T
        m.V = np.stack([XY[:, 0], -Q[:, 2], XY[:, 1]], 1)
        q = m.N[:, :2] @ R.T
        m.N = np.stack([q[:, 0], -m.N[:, 2], q[:, 1]], 1)
    V = np.concatenate([m.V for m in ms])
    e = max(np.ptp(V[:, 0]), np.ptp(V[:, 2])) * 0.55
    mid = (V.max(0) + V.min(0)) / 2
    tome = "Tome" in n
    if tome:
        ms = [m.copy() for m in loadw(n)[0]]
        V = np.concatenate([m.V for m in ms])
        mid = (V.max(0) + V.min(0)) / 2
        e = 0.19
        mats = {k: dict(m, emis=0) if m.get("etex") is not None else m for k, m in mats.items()}
    f = Shot(
        lambda bg, **k: render(ms, mats, bg=bg, **k),
        W=512,
        H=512,
        yaw=26 if tome else 0,
        pitch=56 if tome else 0,
        target=tuple(mid),
        dist=10,
        fov=math.degrees(2 * math.atan(e / 10)),
        ss=3,
        outline=0.0011 * e / 0.9,
    )
    if tome:
        f.k.update(W=900, H=900)
        big = Image.fromarray(rgba(f, 900), "RGBA")
        b = big.split()[3].point(lambda v: 255 if v > 20 else 0).getbbox()
        r = max(b[2] - b[0], b[3] - b[1]) * 0.54
        cx, cy = ((b[0] + b[2]) / 2, (b[1] + b[3]) / 2)
        fig = big.crop((int(cx - r), int(cy - r), int(cx + r), int(cy + r))).resize((512, 512), Image.LANCZOS)
    else:
        fig = Image.fromarray(rgba(f, 512), "RGBA")
    sh = Image.new("RGBA", fig.size, (255, 240, 205, 0))
    sh.putalpha(fig.split()[3].filter(ImageFilter.GaussianBlur(14)).point(lambda v: int(v * 0.5)))
    im = Image.alpha_composite(sh, fig)
    im.save(f"{OUT}/weapon_{n}.png")
    return im


if __name__ == "__main__":
    S = [splash(c) for c in WPN]
    Pt = [portrait(c) for c in WPN]
    Cu = [cutin(c) for c in WPN]
    W_ = [
        weapon(n)
        for n in (
            "W_Sword_Starfall",
            "W_Sword_Rimebound",
            "W_Sword_Iron",
            "W_Great_Rosenblade",
            "W_Great_Oathkeeper",
            "W_Scythe_Eclipse",
            "W_Spear_Galesong",
            "W_Spear_Militia",
            "W_Tome_Tidecaller",
            "W_Tome_Apprentice",
        )
    ]
    o = Image.new("RGB", (1950, 1050), (40, 48, 84))
    [o.paste(s.resize((325, 375)), (i * 325, 0), s.resize((325, 375))) for i, s in enumerate(S)]
    [o.paste(s.resize((240, 240)), (i * 250, 390), s.resize((240, 240))) for i, s in enumerate(Pt)]
    [o.paste(s.resize((190, 190)), (i * 194, 650), s.resize((190, 190))) for i, s in enumerate(W_)]
    [o.paste(s.resize((325, 156)), (i * 325, 860), s.resize((325, 156))) for i, s in enumerate(Cu)]
    o.save("../out/ui1.png")
