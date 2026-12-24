"""Vector icons (128 px) for the interface, drawn with cairo."""

import sys, os

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from uiart2 import *

pi = math.pi
S = 128


def base():
    s = surf(S, S)
    c = cairo.Context(s)
    c.set_line_join(cairo.LINE_JOIN_ROUND)
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    return (s, c)


def paint(c, a="#fff6dc", b="#f0c878", line="#2a2440", w=5, y0=14, y1=114):
    p = c.copy_path()
    c.set_line_width(w)
    c.set_source_rgba(*hexc(line), 0.9)
    c.stroke()
    c.append_path(p)
    g = cairo.LinearGradient(0, y0, 0, y1)
    g.add_color_stop_rgb(0, *hexc(a))
    g.add_color_stop_rgb(1, *hexc(b))
    c.set_source(g)
    c.fill()


def stroke(c, col="#fff2d0", w=9, line="#2a2440"):
    p = c.copy_path()
    c.set_line_width(w + 7)
    c.set_source_rgba(*hexc(line), 0.9)
    c.stroke()
    c.append_path(p)
    c.set_line_width(w)
    c.set_source_rgb(*hexc(col))
    c.stroke()


def poly(c, P):
    [(c.line_to if i else c.move_to)(*p) for i, p in enumerate(P)]
    c.close_path()


def rrect(c, x, y, w, h, r):
    c.new_sub_path()
    c.arc(x + w - r, y + r, r, -pi / 2, 0)
    c.arc(x + w - r, y + h - r, r, 0, pi / 2)
    c.arc(x + r, y + h - r, r, pi / 2, pi)
    c.arc(x + r, y + r, r, pi, 1.5 * pi)
    c.close_path()


def ico(n, f):
    s, c = base()
    f(c)
    toimg(s).save(f"{OUT}/{n}.png")


def gem(c, a, b, hi):
    poly(c, [(64, 12), (100, 46), (64, 116), (28, 46)])
    paint(c, a, b)
    c.set_source_rgba(*hexc(hi), 0.75)
    poly(c, [(64, 18), (80, 46), (64, 104), (48, 46)])
    c.fill()
    c.set_source_rgba(1, 1, 1, 0.8)
    poly(c, [(64, 18), (64, 46), (48, 46)])
    c.fill()


def flame(c, k=1):
    c.move_to(64, 10)
    c.curve_to(76, 40, 106, 52, 100, 84)
    c.curve_to(96, 108, 78, 118, 64, 118)
    c.curve_to(44, 118, 28, 104, 28, 82)
    c.curve_to(28, 64, 42, 58, 44, 40)
    c.curve_to(54, 48, 56, 54, 56, 60)
    c.curve_to(66, 46, 66, 28, 64, 10)
    c.close_path()


def drop(c):
    c.move_to(64, 10)
    c.curve_to(76, 40, 104, 58, 104, 82)
    c.curve_to(104, 104, 86, 118, 64, 118)
    c.curve_to(42, 118, 24, 104, 24, 82)
    c.curve_to(24, 58, 52, 40, 64, 10)
    c.close_path()


def moon(c):
    c.new_sub_path()
    c.arc(64, 64, 50, -pi * 0.3, pi * 1.02)
    c.curve_to(30, 90, 74, 100, 88, 70)
    c.curve_to(98, 46, 84, 30, 92, 24)
    c.close_path()


def flakes(c):
    for i in range(6):
        a = i * pi / 3
        x, y = (math.cos(a), math.sin(a))
        c.move_to(64, 64)
        c.line_to(64 + x * 50, 64 + y * 50)
        for q in (26, 38):
            for t in (0.7, -0.7):
                c.move_to(64 + x * q, 64 + y * q)
                c.line_to(64 + x * q + math.cos(a + t) * 14, 64 + y * q + math.sin(a + t) * 14)


def wind(c):
    c.move_to(14, 50)
    c.curve_to(50, 50, 70, 54, 84, 42)
    c.curve_to(98, 28, 78, 12, 68, 28)
    c.move_to(10, 70)
    c.line_to(96, 70)
    c.curve_to(122, 70, 118, 42, 100, 48)
    c.move_to(24, 90)
    c.curve_to(50, 90, 62, 86, 74, 96)
    c.curve_to(86, 110, 68, 122, 58, 108)


E = dict(
    lux=("#fff9dc", "#ffcf5a"),
    ignis=("#ffd9a0", "#ff4a1e"),
    umbra=("#e6cfff", "#8a3cf0"),
    aqua=("#d8f6ff", "#2098f0"),
    ventus=("#e0ffe6", "#30d080"),
    glacies=("#ffffff", "#86dcff"),
)


def elem(k):
    a, b = E[k]

    def f(c):
        if k == "lux":
            star(c, 64, 64, 58, 0.3)
            paint(c, a, b)
            star(c, 64, 64, 36, 0.34, 4, pi / 4)
            paint(c, "#ffffff", b, w=3)
        elif k == "ignis":
            flame(c)
            paint(c, a, b)
            c.save()
            c.translate(26, 48)
            c.scale(0.6, 0.6)
            flame(c)
            c.set_source_rgba(1, 0.93, 0.66, 0.95)
            c.fill()
            c.restore()
        elif k == "umbra":
            moon(c)
            paint(c, a, b)
            star(c, 78, 50, 20, 0.3)
            paint(c, "#ffffff", a, w=3)
        elif k == "aqua":
            drop(c)
            paint(c, a, b)
            c.arc(52, 84, 18, pi * 0.55, pi * 1.05)
            c.set_line_width(7)
            c.set_source_rgba(1, 1, 1, 0.9)
            c.stroke()
        elif k == "ventus":
            wind(c)
            stroke(c, b, 10)
            wind(c)
            c.set_line_width(4)
            c.set_source_rgba(1, 1, 1, 0.8)
            c.stroke()
        else:
            flakes(c)
            stroke(c, b, 7)
            flakes(c)
            c.set_line_width(3)
            c.set_source_rgba(1, 1, 1, 0.95)
            c.stroke()

    return f


def slash(k):
    a, b = E[k]

    def f(c):
        for i, (r, w) in enumerate(((54, 13), (38, 9))):
            c.new_sub_path()
            c.arc(52 + i * 6, 74 - i * 6, r, -pi * 0.62, pi * 0.12)
            c.arc_negative(46 + i * 6, 80 - i * 6, r - w * 0.4, pi * 0.06, -pi * 0.58)
            c.close_path()
            paint(c, a, b)
        star(c, 88, 38, 26, 0.24)
        paint(c, "#ffffff", b, w=4)
        c.save()
        c.translate(14, 74)
        c.scale(0.36, 0.36)
        elem(k)(c)
        c.restore()

    return f


def book(c, a, b):
    rrect(c, 24, 16, 80, 96, 9)
    paint(c, a, b)
    c.rectangle(36, 16, 6, 96)
    c.set_source_rgba(0, 0, 0, 0.25)
    c.fill()
    star(c, 72, 60, 22, 0.28)
    c.set_source_rgba(1, 0.95, 0.8, 0.95)
    c.fill()


def thread(c, a, b):
    c.save()
    c.translate(64, 64)
    c.rotate(-0.5)
    [
        (
            c.new_sub_path(),
            c.save(),
            c.scale(1, 0.46),
            c.arc(0, 0, 46, 0, 2 * pi),
            c.restore(),
            stroke(c, a if i % 2 else b, 8),
            c.rotate(pi / 3),
        )
        for i in range(3)
    ]
    c.restore()
    star(c, 64, 64, 24, 0.3)
    paint(c, "#ffffff", a, w=4)


def pin(c, a, b):
    c.move_to(64, 6)
    c.line_to(92, 50)
    c.line_to(64, 94)
    c.line_to(36, 50)
    c.close_path()
    paint(c, a, b, w=7)
    c.arc(64, 104, 13, 0, 2 * pi)
    paint(c, a, b)
    star(c, 64, 50, 20, 0.3)
    c.set_source_rgba(1, 1, 1, 0.95)
    c.fill()


def gear(c):
    [
        (c.line_to if i else c.move_to)(
            64 + math.cos(i * pi / 16 + 0.1) * (52 if i // 2 % 2 == 0 else 40),
            64 + math.sin(i * pi / 16 + 0.1) * (52 if i // 2 % 2 == 0 else 40),
        )
        for i in range(32)
    ]
    c.close_path()
    c.new_sub_path()
    c.arc_negative(64, 64, 17, 2 * pi, 0)
    paint(c)


def crossed(c):
    for m in (1, -1):
        c.save()
        c.translate(64, 64)
        c.scale(m, 1)
        c.rotate(0.75)
        poly(c, [(-6, 14), (-6, -44), (0, -56), (6, -44), (6, 14)])
        paint(c, "#ffffff", "#ff8a70", w=4)
        rrect(c, -17, 14, 34, 8, 3)
        paint(c, w=4)
        rrect(c, -5, 22, 10, 24, 4)
        paint(c, w=4)
        c.restore()


if __name__ == "__main__":
    ico(
        "icon_arrow",
        lambda c: (poly(c, [(64, 8), (104, 112), (64, 88), (24, 112)]), paint(c, "#ffffff", "#ffd76a", w=9)),
    )
    ico("icon_star", lambda c: (star(c, 64, 64, 56, 0.3), paint(c, "#fffbe2", "#ffc640", w=7)))
    ico(
        "icon_wish",
        lambda c: (
            star(c, 78, 48, 46, 0.26),
            paint(c),
            star(c, 34, 92, 24, 0.28),
            paint(c),
            c.move_to(12, 60),
            c.line_to(34, 44),
            stroke(c, w=5),
        ),
    )
    ico(
        "icon_character",
        lambda c: (
            c.arc(64, 42, 27, 0, 2 * pi),
            paint(c),
            c.move_to(14, 116),
            c.curve_to(16, 72, 112, 72, 114, 116),
            c.close_path(),
            paint(c),
        ),
    )
    ico(
        "icon_bag",
        lambda c: (
            c.arc(64, 38, 20, pi, 2 * pi),
            stroke(c, w=7),
            rrect(c, 20, 38, 88, 76, 16),
            paint(c),
            rrect(c, 44, 68, 40, 26, 6),
            paint(c, "#c89a58", "#a87838", w=4),
        ),
    )
    ico(
        "icon_quest",
        lambda c: (
            rrect(c, 26, 12, 76, 104, 10),
            paint(c),
            [(c.move_to(42, y), c.line_to(86 if y < 80 else 68, y)) for y in (40, 60, 80)],
            c.set_line_width(7),
            c.set_source_rgba(0.45, 0.33, 0.22, 0.9),
            c.stroke(),
        ),
    )
    ico(
        "icon_map",
        lambda c: (
            poly(c, [(12, 28), (46, 14), (82, 28), (116, 14), (116, 100), (82, 114), (46, 100), (12, 114)]),
            paint(c),
            c.move_to(46, 16),
            c.line_to(46, 98),
            c.move_to(82, 30),
            c.line_to(82, 112),
            c.set_line_width(4),
            c.set_source_rgba(0.5, 0.38, 0.24, 0.8),
            c.stroke(),
        ),
    )
    ico("icon_menu", lambda c: ([(c.move_to(24, y), c.line_to(104, y)) for y in (36, 64, 92)], stroke(c, w=11)))
    ico("icon_lumen", lambda c: gem(c, "#d8f2ff", "#5a8cff", "#b8d8ff"))
    ico("icon_glitter", lambda c: (star(c, 64, 64, 54, 0.36, 5), paint(c, "#fff4d0", "#ff9a5a")))
    ico(
        "icon_dust",
        lambda c: [
            (star(c, x, y, r, 0.3), paint(c, "#f0dcff", "#a878ff", w=4))
            for x, y, r in ((48, 56, 40), (92, 88, 26), (94, 30, 18))
        ],
    )
    ico(
        "icon_gold",
        lambda c: (
            c.arc(64, 64, 50, 0, 2 * pi),
            paint(c, "#ffe9a0", "#e09a28"),
            c.arc(64, 64, 38, 0, 2 * pi),
            c.set_line_width(4),
            c.set_source_rgba(0.55, 0.32, 0.06, 0.8),
            c.stroke(),
            star(c, 64, 64, 27, 0.34),
            paint(c, "#fffbe0", "#ffd05a", w=3),
        ),
    )
    ico("icon_ticket", lambda c: thread(c, "#ff8fc8", "#8f7bff"))
    ico("icon_ticket2", lambda c: thread(c, "#8fd8ff", "#5a8cf0"))
    ico("icon_journal", lambda c: book(c, "#8fd0ff", "#3a6ac8"))
    ico(
        "icon_ore",
        lambda c: (
            poly(c, [(38, 112), (18, 66), (44, 22), (78, 12), (112, 52), (98, 108)]),
            paint(c, "#c8fff0", "#3aa8a0"),
            poly(c, [(44, 22), (62, 60), (38, 112), (18, 66)]),
            c.set_source_rgba(1, 1, 1, 0.45),
            c.fill(),
            poly(c, [(78, 12), (112, 52), (62, 60)]),
            c.set_source_rgba(1, 1, 1, 0.3),
            c.fill(),
        ),
    )
    ico(
        "icon_shop",
        lambda c: (
            rrect(c, 24, 52, 80, 60, 6),
            paint(c),
            poly(c, [(12, 52), (28, 18), (100, 18), (116, 52)]),
            paint(c, "#ffb0a0", "#e0584a"),
            rrect(c, 52, 74, 24, 38, 4),
            paint(c, "#a87848", "#805028", w=4),
        ),
    )
    ico(
        "icon_forge",
        lambda c: (
            poly(
                c,
                [
                    (14, 62),
                    (92, 62),
                    (116, 52),
                    (108, 78),
                    (80, 84),
                    (78, 100),
                    (94, 114),
                    (34, 114),
                    (50, 100),
                    (48, 84),
                    (30, 80),
                ],
            ),
            paint(c),
            c.save(),
            c.translate(60, 34),
            c.rotate(-0.5),
            rrect(c, -6, -4, 60, 12, 5),
            paint(c, "#d09a60", "#8a5a30", w=4),
            rrect(c, -22, -20, 24, 42, 6),
            paint(c, "#ffffff", "#b0b8d0", w=4),
            c.restore(),
        ),
    )
    ico("icon_settings", gear)
    ico(
        "icon_controls",
        lambda c: (
            c.move_to(34, 36),
            c.curve_to(50, 30, 78, 30, 94, 36),
            c.curve_to(112, 44, 124, 104, 106, 106),
            c.curve_to(92, 108, 88, 84, 76, 82),
            c.line_to(52, 82),
            c.curve_to(40, 84, 36, 108, 22, 106),
            c.curve_to(4, 104, 16, 44, 34, 36),
            c.close_path(),
            paint(c),
            c.rectangle(34, 52, 22, 7),
            c.rectangle(41.5, 44.5, 7, 22),
            c.set_source_rgba(0.3, 0.24, 0.3, 0.9),
            c.fill(),
            c.arc(82, 48, 5, 0, 7),
            c.new_sub_path(),
            c.arc(92, 58, 5, 0, 7),
            c.new_sub_path(),
            c.arc(72, 58, 5, 0, 7),
            c.new_sub_path(),
            c.arc(82, 68, 5, 0, 7),
            c.fill(),
        ),
    )
    ico(
        "icon_save",
        lambda c: (
            poly(c, [(18, 18), (92, 18), (110, 36), (110, 110), (18, 110)]),
            paint(c),
            c.rectangle(38, 18, 44, 30),
            c.set_source_rgba(0.42, 0.34, 0.3, 0.9),
            c.fill(),
            c.rectangle(34, 66, 60, 44),
            c.set_source_rgba(1, 1, 1, 0.85),
            c.fill(),
        ),
    )
    ico("icon_camp", crossed)
    ico("icon_waypoint", lambda c: pin(c, "#e0fbff", "#3aa8ff"))
    ico("icon_waypoint_off", lambda c: pin(c, "#d0d0dc", "#808098"))
    [ico("element_" + k, elem(k)) for k in E]
    [ico("skill_" + k, slash(k)) for k in E]

    def bnr(n, col, seed):
        W, H = (1600, 900)
        s = surf(W, H)
        c = cairo.Context(s)
        r = np.random.RandomState(seed)
        R, G, B = hexc(col)
        g = cairo.LinearGradient(0, 0, W, H)
        g.add_color_stop_rgb(0, R * 0.16, G * 0.16, B * 0.24)
        g.add_color_stop_rgb(0.55, R * 0.42, G * 0.4, B * 0.48)
        g.add_color_stop_rgb(1, R * 0.74, G * 0.7, B * 0.74)
        c.set_source(g)
        c.paint()
        cx, cy = (1080, 430)
        for i in range(26):
            a = i * 2 * pi / 26
            h = 0.035 + 0.03 * r.rand()
            c.move_to(cx, cy)
            c.line_to(cx + math.cos(a - h) * 1500, cy + math.sin(a - h) * 1500)
            c.line_to(cx + math.cos(a + h) * 1500, cy + math.sin(a + h) * 1500)
            c.close_path()
            c.set_source_rgba(1, 0.95, 0.85, 0.055 + 0.05 * r.rand())
            c.fill()
        for q, w, al in ((420, 4, 0.5), (396, 1.5, 0.5), (330, 2, 0.35), (560, 1.5, 0.25)):
            c.arc(cx, cy, q, 0, 7)
            c.set_line_width(w)
            c.set_source_rgba(1, 0.93, 0.76, al)
            c.stroke()
        for i in range(72):
            a = i * pi / 36
            c.move_to(cx + math.cos(a) * 404, cy + math.sin(a) * 404)
            c.line_to(cx + math.cos(a) * (418 if i % 6 else 440), cy + math.sin(a) * (418 if i % 6 else 440))
            c.set_line_width(2)
            c.set_source_rgba(1, 0.93, 0.76, 0.5)
            c.stroke()
        for i in range(130):
            x, y = (r.rand() * W, r.rand() * H)
            q = 2 + r.rand() ** 4 * 26
            c.set_source_rgba(1, 0.97, 0.88, 0.2 + 0.6 * r.rand())
            star(c, x, y, q, 0.2)
            c.fill()
        g = cairo.LinearGradient(0, 0, 900, 0)
        g.add_color_stop_rgba(0, 0.02, 0.03, 0.1, 0.75)
        g.add_color_stop_rgba(1, 0.02, 0.03, 0.1, 0)
        c.set_source(g)
        c.paint()
        toimg(s).convert("RGB").save(f"{OUT}/banner_{n}.jpg", quality=92)

    bnr("rose", "#ff5a48", 1)
    bnr("eclipse", "#a05cff", 2)
    bnr("forge", "#ffc25a", 3)
    bnr("standard", "#5aa8ff", 4)
    fs = sorted((f for f in os.listdir(OUT) if f.startswith(("icon_", "element_", "skill_"))))
    o = Image.new("RGB", (12 * 136, (len(fs) + 11) // 12 * 136 + 320), (52, 60, 96))
    [
        o.paste(
            Image.open(f"{OUT}/{f}").resize((124, 124)),
            (i % 12 * 136 + 6, i // 12 * 136 + 6),
            Image.open(f"{OUT}/{f}").resize((124, 124)),
        )
        for i, f in enumerate(fs)
    ]
    [
        o.paste(Image.open(f"{OUT}/banner_{b}.jpg").resize((400, 225)), (i * 408, o.height - 300))
        for i, b in enumerate(("rose", "eclipse", "forge", "standard"))
    ]
    o.save("../out/icons.png")
