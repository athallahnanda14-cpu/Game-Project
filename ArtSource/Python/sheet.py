from paths import ART
import sys
from clips import *
import weapons as WP


def strip(names, char="Lyra", wpn=None, yaw=35, n=8, out="anim", W=200, H=250, tgt=0.86, C_=None):
    P = Puppet(ART + f"/out/pkl/{char}.pkl")
    D = {c.name: c for c in C_ or C}
    rows = []
    ex = weapon_attach(wpn) if wpn else None
    for nm in names:
        c = D[nm]
        ts = np.linspace(0, c.dur, n + (1 if c.loop else 0))[:n]
        if not c.loop and c.K:
            ks = [k[0] for k in c.K]
            ts = np.array(ks if len(ks) <= n else ks[:n])
            ts = np.r_[ts, [ts[-1]] * (n - len(ts))]
        rows.append(sheet([P.shot(c.pose(t), ex, WP.WM, W=W, H=H, yaw=yaw, target=(0, 0, tgt), fov=24) for t in ts]))
    save(f"../out/{out}.png", np.concatenate(rows, 0))


if __name__ == "__main__":
    strip(["Idle", "Walk", "Run", "Sprint", "JumpStart"], out="anim1")
    strip(["Dash", "Glide", "Climb", "Swim", "Knockdown"], out="anim2")
