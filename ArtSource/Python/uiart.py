"""Portraits, splash art and weapon icons rendered with the project's own toon rasterizer."""

from paths import ART
import sys, os, math, pickle, numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image, ImageFilter
from core import *
from rig import Puppet, weapon_attach, solve
import weapons as WP, clips2 as CL

CLIP = {c.name: c for c in CL.C}
OUT = ART + "/ui"
os.makedirs(OUT, exist_ok=True)


def rgba(fn, H):
    """Two renders on black and white give exact coverage; result is straight-alpha RGBA."""
    a = fn((0, 0, 0)).astype(np.float32)
    b = fn((1, 1, 1)).astype(np.float32)
    ref = fn.white
    al = np.clip(1 - (b - a).mean(-1) / np.maximum(ref, 1), 0, 1)
    col = a / np.maximum(al, 0.001)[..., None]
    return np.dstack([np.clip(col, 0, 255), al * 255]).astype(np.uint8)


class Shot:

    def __init__(s, f, **k):
        s.f = f
        s.k = k
        s.white = None

    def __call__(s, bg):
        im = s.f(bg=bg, **s.k)
        s.white = im[:, :3].astype(np.float32).mean((1, 2))[:, None] if bg[0] > 0.5 else s.white
        return im


WPN = dict(
    Lyra=("W_Sword_Starfall", "Sword", "R"),
    Kaelis=("W_Great_Rosenblade", "Great", "R"),
    Seraphine=("W_Scythe_Eclipse", "Pole", "R"),
    Mirelle=("W_Tome_Tidecaller", "Cast", "L"),
    Sylvie=("W_Spear_Galesong", "Pole", "R"),
    Freya=("W_Sword_Rimebound", "Sword", "R"),
)


def loadw(n):
    d = pickle.load(open(ART + f"/out/pkl/{n}.pkl", "rb"))
    return (d["ms"], d["mats"])


def posed(char, clip, t, expr=None):
    P = Puppet(ART + f"/out/pkl/{char}.pkl")
    w, kind, side = WPN[char]
    ms, mats = loadw(w)
    mats = {"W_" + k: v for k, v in mats.items()}
    ms = [m.copy() for m in ms]
    for m in ms:
        m.mat = "W_" + m.mat
    c = CLIP[clip]
    return (
        P,
        c.pose(t),
        float_book(ms) if kind == "Cast" else weapon_attach(ms, side),
        {k: dict(m, emis=0) if m.get("etex") is not None else m for k, m in mats.items()},
    )


def float_book(ms, off=(0.13, -0.05, 0.17), tilt=52, turn=-14):
    """kitab melayang di samping tangan kiri, halamannya condong ke arah penonton"""
    t, q = (math.radians(tilt), math.radians(turn))
    X = np.array([math.cos(q), math.sin(q), 0])
    B = np.array([-math.sin(q), math.cos(q), 0])
    Y = B * math.sin(t) + np.array([0, 0, math.cos(t)])
    Z = np.cross(X, Y)
    R = np.stack([X, Y, Z], 1)

    def f(D, pos):
        out = []
        for m in ms:
            c = m.copy()
            c.V = m.V @ R.T + pos["Weapon.L"] + np.array(off)
            c.N = m.N @ R.T
            out.append(c)
        return out

    return f


if __name__ == "__main__":
    ims = []
    for ch in WPN:
        k = WPN[ch][1]
        for t in (1.2, 2.2, 3.4):
            P, p, ex, mats = posed(ch, k + "Show", t)
            ims.append(P.shot(p, ex, mats, W=300, H=400, yaw=28, pitch=2, target=(0, 0, 0.92), dist=6, fov=24))
    save("../out/show.png", np.concatenate([np.concatenate(ims[i * 9 : (i + 1) * 9], 1) for i in range(2)], 0))
