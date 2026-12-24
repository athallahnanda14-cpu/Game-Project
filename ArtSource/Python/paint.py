"""Cairo painted fabric textures in garment space (u around the body, v up)."""

from face import surface, to_np, rgb, cairo
import numpy as np


class Cv:

    def __init__(s, W=1024, H=1024, base="#ffffff"):
        s.W, s.H = (W, H)
        s.s, s.c = surface(W, H)
        s.c.set_source_rgba(*rgb(base))
        s.c.paint()
        s.c.set_line_cap(cairo.LINE_CAP_ROUND)
        s.c.set_line_join(cairo.LINE_JOIN_ROUND)

    def X(s, u):
        return u * s.W

    def Y(s, v):
        return (1 - v) * s.H

    def grad(s, stops, a=1.0):
        g = cairo.LinearGradient(0, s.H, 0, 0)
        [
            g.add_color_stop_rgba(
                t, *rgb(c[0] if isinstance(c, tuple) else c, (c[1] if isinstance(c, tuple) else 1) * a)
            )
            for t, c in stops
        ]
        s.c.set_source(g)
        s.c.paint()
        return s

    def rect(s, u0, v0, u1, v1, col, a=1.0):
        s.c.rectangle(s.X(u0), s.Y(v1), s.X(u1) - s.X(u0), s.Y(v0) - s.Y(v1))
        s.c.set_source_rgba(*rgb(col, a))
        s.c.fill()
        return s

    def hline(s, v, w, col, a=1.0):
        return s.rect(0, v - w / 2, 1, v + w / 2, col, a)

    def vline(s, u, w, col, v0=0, v1=1, a=1.0):
        return s.rect(u - w / 2, v0, u + w / 2, v1, col, a)

    def poly(s, pts, col, a=1.0, w=None, close=True, curve=False):
        P = [(s.X(u), s.Y(v)) for u, v in pts]
        s.c.move_to(*P[0])
        if curve:
            n = len(P)
            for i in range(n if close else n - 1):
                p0, p1, p2, p3 = (
                    P[(i - 1) % n] if close or i > 0 else P[i],
                    P[i],
                    P[(i + 1) % n],
                    P[(i + 2) % n] if close or i + 2 < n else P[(i + 1) % n],
                )
                s.c.curve_to(
                    p1[0] + (p2[0] - p0[0]) / 6,
                    p1[1] + (p2[1] - p0[1]) / 6,
                    p2[0] - (p3[0] - p1[0]) / 6,
                    p2[1] - (p3[1] - p1[1]) / 6,
                    *p2
                )
        else:
            [s.c.line_to(*p) for p in P[1:]]
        if close:
            s.c.close_path()
        s.c.set_source_rgba(*rgb(col, a))
        if w:
            s.c.set_line_width(w * s.H)
            s.c.stroke()
        else:
            s.c.fill()
        return s

    def star(s, u, v, r, col, a=1.0, n=4, inner=0.28, asp=1.0, rot=0):
        c = s.c
        c.save()
        c.translate(s.X(u), s.Y(v))
        c.scale(r * s.H, r * s.H * asp)
        c.rotate(rot)
        for i in range(n * 2):
            t = i * np.pi / n - np.pi / 2
            q = 1 if i % 2 == 0 else inner
            (c.move_to if i == 0 else c.line_to)(np.cos(t) * q, np.sin(t) * q)
        c.close_path()
        c.restore()
        c.set_source_rgba(*rgb(col, a))
        c.fill()
        return s

    def dot(s, u, v, r, col, a=1.0, w=None):
        s.c.new_path()
        s.c.arc(s.X(u), s.Y(v), r * s.H, 0, 6.2832)
        s.c.set_source_rgba(*rgb(col, a))
        if w:
            s.c.set_line_width(w * s.H)
            s.c.stroke()
        else:
            s.c.fill()
        return s

    def scroll(s, u, v, r, col, a=1.0, w=0.004, flip=1, turns=1.35, leaf=True):
        """spiral vine with leaves"""
        c = s.c
        t = np.linspace(0, turns * 2 * np.pi, 60)
        q = r * (1 - t / t[-1] * 0.82)
        x = s.X(u) + np.cos(t + np.pi) * q * s.H * flip + r * s.H * flip
        y = s.Y(v) - np.sin(t) * q * s.H
        c.set_line_width(w * s.H)
        c.move_to(x[0], y[0])
        [c.line_to(a_, b_) for a_, b_ in zip(x[1:], y[1:])]
        c.set_source_rgba(*rgb(col, a))
        c.stroke()
        s.c.arc(x[-1], y[-1], w * 1.5 * s.H, 0, 6.2832)
        c.fill()
        if leaf:
            for k in (8, 17, 26):
                dx, dy = (x[k + 1] - x[k], y[k + 1] - y[k])
                an = np.arctan2(dy, dx) - 1.0 * flip
                c.save()
                c.translate(x[k], y[k])
                c.rotate(an)
                c.scale(r * 0.36 * s.H, r * 0.13 * s.H)
                c.arc(1, 0, 1, 0, 6.2832)
                c.restore()
                c.fill()
        return s

    def border(s, v, h, gold, bg=None, motif="star", n=24, col2=None):
        """ornamental hem band centred at v with height h"""
        if bg:
            s.rect(0, v - h / 2, 1, v + h / 2, bg)
        s.hline(v - h * 0.5, h * 0.1, gold)
        s.hline(v + h * 0.5, h * 0.1, gold)
        s.hline(v + h * 0.36, h * 0.03, gold)
        s.hline(v - h * 0.36, h * 0.03, gold)
        c2 = col2 or gold
        for i in range(n):
            u = (i + 0.5) / n
            if motif == "star":
                s.star(u, v, h * 0.3, gold)
                s.dot(u + 0.5 / n, v, h * 0.06, c2)
            elif motif == "scroll":
                s.scroll(u, v - h * 0.02, h * 0.17, gold, w=h * 0.035, flip=1 if i % 2 else -1)
                s.dot(u, v + h * 0.24, h * 0.035, c2)
            elif motif == "diamond":
                s.star(u, v, h * 0.3, gold, inner=0.7)
                s.star(u, v, h * 0.17, bg or c2, inner=0.7)
                s.dot(u + 0.5 / n, v, h * 0.06, c2)
            elif motif == "wave":
                s.poly(
                    [
                        (u - 0.5 / n, v - h * 0.12),
                        (u - 0.25 / n, v + h * 0.16),
                        (u, v - h * 0.02),
                        (u + 0.25 / n, v - h * 0.18),
                        (u + 0.5 / n, v - h * 0.12),
                    ],
                    gold,
                    w=h * 0.06,
                    close=False,
                    curve=True,
                )
                s.dot(u, v + h * 0.2, h * 0.05, c2)
            elif motif == "flame":
                for q, cc in ((1.0, gold), (0.52, bg or c2)):
                    s.poly(
                        [
                            (u, v + h * 0.36 * q),
                            (u + 0.13 / n * q, v + h * 0.06),
                            (u + 0.28 / n * q, v - h * 0.1 * q),
                            (u + 0.17 / n * q, v - h * 0.3 * q),
                            (u, v - h * 0.33 * q),
                            (u - 0.17 / n * q, v - h * 0.3 * q),
                            (u - 0.28 / n * q, v - h * 0.1 * q),
                            (u - 0.13 / n * q, v + h * 0.06),
                        ],
                        cc,
                        curve=True,
                    )
                s.dot(u + 0.5 / n, v - h * 0.02, h * 0.05, gold)
                s.dot(u + 0.5 / n, v - h * 0.2, h * 0.03, gold)
            elif motif == "leaf":
                for sg in (1, -1):
                    s.poly(
                        [
                            (u, v - h * 0.26),
                            (u + sg * 0.3 / n, v - h * 0.02),
                            (u + sg * 0.2 / n, v + h * 0.24),
                            (u + sg * 0.06 / n, v + h * 0.05),
                        ],
                        gold,
                        curve=True,
                    )
            elif motif == "snow":
                for k in range(3):
                    t = k * np.pi / 3
                    q = h * 0.28 * s.H / s.W
                    s.poly(
                        [(u - np.cos(t) * q, v - np.sin(t) * h * 0.28), (u + np.cos(t) * q, v + np.sin(t) * h * 0.28)],
                        gold,
                        w=h * 0.04,
                        close=False,
                    )
                s.dot(u, v, h * 0.07, gold)
        return s

    def lattice(s, v0, v1, n, col, a=0.5, w=0.003, m=6):
        for i in range(n * 1 + m):
            u = i / n - m / n / 2
            s.poly([(u, v0), (u + m / n / 2, v1)], col, a, w, False)
            s.poly([(u + m / n / 2, v0), (u, v1)], col, a, w, False)
        return s

    def noise(s, a=0.04, seed=1, sx=1, sy=6):
        im = to_np(s.s).astype(np.float32)
        r = np.random.RandomState(seed).rand(s.H // sy + 1, s.W // sx + 1).astype(np.float32)
        r = np.repeat(np.repeat(r, sy, 0), sx, 1)[: s.H, : s.W, None]
        im[..., :3] = np.clip(im[..., :3] * (1 - a + a * 2 * r * 0.5), 0, 255)
        return im.astype(np.uint8)

    def np(s):
        return to_np(s.s)
