"""Weapons, stones, bottles and lights for the card pictures. Everything is drawn around (0, 0); at() places it."""
import math
import random

from shapes import *

STEEL, STEEL_DARK, GOLD, GOLD_DARK = "#dfe6ea", "#9aa7b0", "#e8b23c", "#a9731c"
WOOD, WOOD_DARK, LEATHER, LEATHER_DARK = "#a8713f", "#7a4d2a", "#8b4a2b", "#5f2f1b"
BONE, BONE_DARK, IRON, IRON_DARK = "#f1e6cb", "#cbb98f", "#6d7680", "#444c55"


def at(x, y, *shapes, turn=0, scale=1, opacity=1):
    return group(*shapes, move=(x, y), turn=turn, scale=scale, opacity=opacity)


def fade(shape, opacity):
    return f'<g opacity="{opacity}">{shape}</g>'


def circle(x, y, r, fill, w=4):
    return oval(x, y, r, r, fill, w)


def ring(x, y, rx, ry, color, w, opacity=1, turn=0):
    rotate = f' transform="rotate({turn} {n(x)} {n(y)})"' if turn else ""
    return f'<ellipse cx="{n(x)}" cy="{n(y)}" rx="{n(rx)}" ry="{n(ry)}" fill="none" stroke="{color}" stroke-width="{w}" opacity="{opacity}"{rotate}/>'


def spark(x, y, r, color="#ffffff"):
    """A small star of light with four rays."""
    return poly([(x + (r if i % 2 == 0 else r * 0.22) * math.cos(math.pi * i / 4), y + (r if i % 2 == 0 else r * 0.22) * math.sin(math.pi * i / 4)) for i in range(8)], color, 0)


def sparks(seed, count, color="#ffffff", box=(95, 15, 390, 285), size=(3, 9)):
    rng = random.Random(seed)
    return "".join(fade(spark(rng.uniform(box[0], box[2]), rng.uniform(box[1], box[3]), rng.uniform(*size), color), round(rng.uniform(0.5, 1), 2)) for _ in range(count))


def star(x, y, outer, inner, points, fill, w=4, turn=0):
    return poly([(x + (outer if i % 2 == 0 else inner) * math.sin(math.pi * i / points + turn), y - (outer if i % 2 == 0 else inner) * math.cos(math.pi * i / points + turn))
                 for i in range(points * 2)], fill, w)


def zigzag(x1, y1, x2, y2, seed, color="#7fb6ff", core="#f4fbff", sway=16, parts=6, w=4):
    rng = random.Random(seed)
    points = [(x1, y1)] + [(x1 + (x2 - x1) * i / parts + rng.uniform(-sway, sway), y1 + (y2 - y1) * i / parts + rng.uniform(-sway, sway)) for i in range(1, parts)] + [(x2, y2)]
    d = "M" + "L".join(f"{n(x)} {n(y)}" for x, y in points)
    return line(d, color, w * 2.6, 0.5) + line(d, core, w)


def swirl(x, y, rx, ry, color, w, turns=1.6, start=0.0, opacity=1.0, end=0.08):
    """A spiral that gets thinner towards its middle."""
    points = []
    steps = int(turns * 40)
    for i in range(steps + 1):
        t = i / steps
        r, a = 1 - (1 - end) * t, start + turns * 2 * math.pi * t
        points.append((x + rx * r * math.cos(a), y + ry * r * math.sin(a), w * (1 - 0.75 * t) / 2, a))
    outside = [(px + h * math.cos(a), py + h * math.sin(a)) for px, py, h, a in points]
    inside = [(px - h * math.cos(a), py - h * math.sin(a)) for px, py, h, a in points]
    return fade(poly(outside + inside[::-1], color, 0), opacity)


def flame(x, y, w, h, color, core=None, ink=4, turn=0):
    d = f"M0 0C{n(-w * .7)} {n(-h * .05)} {n(-w * .62)} {n(-h * .45)} {n(-w * .28)} {n(-h * .6)}C{n(-w * .3)} {n(-h * .42)} {n(-w * .1)} {n(-h * .42)} {n(-w * .08)} {n(-h * .55)}C{n(-w * .06)} {n(-h * .8)} {n(w * .1)} {n(-h * .9)} {n(w * .12)} {n(-h)}C{n(w * .3)} {n(-h * .75)} {n(w * .2)} {n(-h * .6)} {n(w * .34)} {n(-h * .5)}C{n(w * .62)} {n(-h * .35)} {n(w * .65)} {n(-h * .05)} 0 0Z"
    inner = at(0, -h * 0.03, path(d, core, 0), scale=0.55) if core else ""
    return at(x, y, path(d, color, ink), inner, turn=turn)


# Blades point up, their base is at (0, 0).
def blade(c, length, width, fill=STEEL, dark=STEEL_DARK, w=5, groove=True, tip=0.22):
    h = width / 2
    d = f"M{n(-h)} 0L{n(-h)} {n(-length * (1 - tip))}L0 {n(-length)}L{n(h)} {n(-length * (1 - tip))}L{n(h)} 0Z"
    inner = [f'<rect x="0" y="{n(-length)}" width="{n(h + 2)}" height="{n(length)}" fill="{dark}"/>']
    return c.shaded(d, fill, *inner, w=w) + (line(f"M0 -6V{n(-length * 0.72)}", IRON, 3) if groove else "")


def hilt(grip=LEATHER, metal=GOLD, length=54, guard=44, gem="#d8315b", width=16):
    h = width / 2
    wraps = "".join(line(f"M{n(-h + 2)} {n(y + 5)}L{n(h - 2)} {n(y - 3)}", INK, 2.5) for y in range(16, length - 4, 11))
    return (path(f"M{n(-h)} 4H{n(h)}V{length}H{n(-h)}Z", grip, 4) + wraps + path(f"M{-guard} -4Q0 10 {guard} -4L{guard - 5} 11Q0 20 {-guard + 5} 11Z", metal, 4)
            + circle(0, length + 7, 10, metal) + (circle(0, 7, 6, gem, 3) if gem else ""))


def dagger(c, length=130, width=26, fill=STEEL, dark=STEEL_DARK, **parts):
    return blade(c, length, width, fill, dark) + hilt(**parts)


def curved_blade(c, fill=STEEL, dark=STEEL_DARK, length=170, width=44, bend=46):
    d = f"M{n(-width / 2)} 0C{n(-width * .7)} {n(-length * .5)} {n(-width * .3)} {n(-length * .8)} {bend} {n(-length)}C{n(bend * .7)} {n(-length * .6)} {n(width * .75)} {n(-length * .4)} {n(width / 2)} 0Z"
    inner = f"M{n(width * .1)} 0C{n(-width * .1)} {n(-length * .5)} {n(width * .1)} {n(-length * .8)} {bend} {n(-length)}L{width * 2} 0Z"
    return c.shaded(d, fill, path(inner, dark, 0), w=5)


# Arrows and spears point to the right, their tip is at (0, 0).
def arrow(length=150, head=STEEL, shaft=WOOD, feather="#d9553b", size=1.0, w=4):
    s = size
    return (line(f"M{n(-length)} 0H{n(-20 * s)}", INK, 5 * s + 5) + line(f"M{n(-length)} 0H{n(-20 * s)}", shaft, 5 * s)
            + path(f"M{n(-length - 8 * s)} {n(-12 * s)}H{n(-length + 22 * s)}L{n(-length + 36 * s)} 0L{n(-length + 22 * s)} {n(12 * s)}H{n(-length - 8 * s)}L{n(-length + 6 * s)} 0Z", feather, w)
            + path(f"M0 0L{n(-34 * s)} {n(-14 * s)}L{n(-26 * s)} 0L{n(-34 * s)} {n(14 * s)}Z", head, w))


def light_arrow(length=150, color="#fff27a", glow="#ffd23c", size=1.0):
    s = size
    return (fade(path(f"M{n(-length)} 0L{n(-22 * s)} {n(-9 * s)}L0 0L{n(-22 * s)} {n(9 * s)}Z", glow, 0), 0.6) + line(f"M{n(-length * .8)} 0H{n(-16 * s)}", color, 4 * s)
            + path(f"M4 0L{n(-34 * s)} {n(-15 * s)}L{n(-24 * s)} 0L{n(-34 * s)} {n(15 * s)}Z", color, 3))


def shard(points, fill, light, w=4):
    """A stone splinter with one bright side."""
    cx, cy = sum(p[0] for p in points) / len(points), sum(p[1] for p in points) / len(points)
    half = len(points) // 2 + 1
    return poly(points, fill, 0) + poly([*points[:half], (cx, cy)], light, 0) + poly(points, "none", w)


def stone(c, x, y, rx, ry, fill, dark, seed, corners=9, *inside, w=5):
    rng = random.Random(seed)
    points = [(x + rx * rng.uniform(0.88, 1.06) * math.cos(2 * math.pi * i / corners), y + ry * rng.uniform(0.88, 1.06) * math.sin(2 * math.pi * i / corners)) for i in range(corners)]
    d = "M" + "L".join(f"{n(px)} {n(py)}" for px, py in points) + "Z"
    return c.shaded(d, fill, path(f"M{n(x + rx * .2)} {n(y - ry * 1.2)}Q{n(x + rx * .7)} {n(y + ry * .1)} {n(x - rx * .2)} {n(y + ry * 1.2)}H{n(x + rx * 1.3)}V{n(y - ry * 1.2)}Z", dark, 0), *inside, w=w)


def orb(c, x, y, r, color, core, edge, w=5):
    return c.glow(x, y, r * 1.7, color, 0.7) + circle(x, y, r, edge, w) + circle(x, y, r * 0.86, color, 0) + c.glow(x - r * .15, y - r * .15, r * .85, core, 1) + fade(oval(x - r * .35, y - r * .45, r * .26, r * .14, "#ffffff", 0, turn=-35), 0.8)


def chain(points, color="#8b8f99", size=9, w=4):
    """Links along a line, seen alternately from the front and from the side."""
    out, last = [], None
    i = 0
    for x, y in curve(points, 24):
        if last and math.hypot(x - last[0], y - last[1]) < size * 1.25:
            continue
        turn = math.degrees(math.atan2(y - last[1], x - last[0])) if last else 0
        body = oval(0, 0, size, size * (0.62 if i % 2 == 0 else 0.22), "none", w + 4) + oval(0, 0, size, size * (0.62 if i % 2 == 0 else 0.22), "none", w, ink=color)
        out.append(at(x, y, body, turn=turn))
        last, i = (x, y), i + 1
    return "".join(out)


def rope(points, color="#c99a5a", w=8):
    d = "M" + "L".join(f"{n(x)} {n(y)}" for x, y in curve(points))
    return line(d, INK, w + 6) + line(d, color, w) + f'<path d="{d}" fill="none" stroke="{WOOD_DARK}" stroke-width="{w}" stroke-dasharray="3 9" opacity="0.6"/>'


def spiked_ball(x, y, r, fill="#5a5f6b", spike=STEEL, count=10, light="#8b919e"):
    spikes = "".join(poly([(x + r * .8 * math.cos(a - .22), y + r * .8 * math.sin(a - .22)), (x + r * 1.5 * math.cos(a), y + r * 1.5 * math.sin(a)), (x + r * .8 * math.cos(a + .22), y + r * .8 * math.sin(a + .22))], spike, 4)
                     for a in (2 * math.pi * i / count for i in range(count)))
    return spikes + circle(x, y, r, fill, 5) + oval(x - r * .3, y - r * .35, r * .34, r * .22, light, 0, turn=-35) + poly([(x + r * .05, y - r * .12), (x + r * .42, y + r * .2), (x + r * .02, y + r * .34)], spike, 3)


def bat(x, y, s, fill="#1d0b16"):
    return at(x, y, path("M0 6C-6 -2 -10 -6 -12 -14L-5 -8H5L12 -14C10 -6 6 -2 0 6Z", fill, 0), both_sides(path("M-4 0C-16 -20 -36 -22 -54 -12C-46 -8 -42 0 -42 8C-34 2 -28 4 -24 12C-18 6 -10 6 -4 12Z", fill, 0)), scale=s)


def both_sides(shape):
    return shape + f'<g transform="scale(-1 1)">{shape}</g>'


def bird(x, y, s, turn=0, fill="#161119"):
    return at(x, y, path("M-30 4C-20 -6 0 -8 14 -4L26 -8L34 -2L24 2C16 12 -4 12 -14 8L-40 16Z", fill, 0), path("M-6 -2C-14 -26 -34 -40 -58 -42C-52 -34 -56 -30 -48 -28C-50 -22 -42 -20 -38 -16C-36 -8 -24 -2 -10 4Z", fill, 0),
              path("M2 -2C10 -26 26 -38 44 -44C42 -34 46 -32 38 -26C40 -20 32 -18 30 -12C24 -4 14 2 6 4Z", fill, 0), turn=turn, scale=s)


def leaf(x, y, s, turn=0, fill="#4fae5b", dark="#2f7d43"):
    return at(x, y, path("M0 0C-14 -14 -12 -36 0 -52C12 -36 14 -14 0 0Z", fill, 4), line("M0 -4V-42", dark, 3), turn=turn, scale=s)


def fist(c, skin, dark, cuff="", w=5):
    """A clenched hand on a forearm that comes from below."""
    arm = c.shaded("M-34 30L-40 130H46L40 30Z", skin, path("M10 20H60V140H4Z", dark, 0), w=w)
    hand = c.shaded("M-52 -30C-58 10 -50 40 -20 46H28C52 42 60 10 54 -26C40 -52 -34 -56 -52 -30Z", skin, path("M20 -60C50 -20 40 30 10 50H70V-60Z", dark, 0), w=w)
    fingers = "".join(c.shaded(f"M{x} -34C{x - 2} -58 {x + 24} -60 {x + 25} -36L{x + 24} -4C{x + 20} 8 {x + 4} 8 {x + 1} -2Z", skin, path(f"M{x + 15} -60H{x + 30}V10H{x + 13}Z", dark, 0), w=w) for x in (-54, -28, -2, 24))
    thumb = c.shaded("M-50 10C-40 -4 0 -2 14 6C22 16 12 28 0 28L-30 30C-48 30 -56 22 -50 10Z", skin, w=w)
    return arm + cuff + hand + fingers + thumb


def bottle(c, glass, liquid, cork="#b98a5a", level=0.45, w=5, round_=True):
    """A bottle with a cork, its middle at (0, 0)."""
    body = "M-20 -58V-34C-62 -24 -76 10 -70 40C-64 74 -36 84 0 84C36 84 64 74 70 40C76 10 62 -24 20 -34V-58Z" if round_ else "M-22 -58V-40C-52 -36 -58 -22 -58 -4V72Q-58 84 -44 84H44Q58 84 58 72V-4C58 -22 52 -36 22 -40V-58Z"
    top = 84 - 118 * level
    return (path("M-18 -86Q0 -94 18 -86L16 -52H-16Z", cork, w)
            + c.shaded(body, glass, path(f"M-90 {n(top)}Q-40 {n(top - 9)} 0 {n(top)}T90 {n(top)}V100H-90Z", liquid, 0), fade(oval(-40, 14, 9, 30, "#ffffff", 0, turn=16), 0.55), fade(path("M30 -30C70 0 60 60 30 90H90V-40Z", "#000000", 0), 0.12), w=w)
            + path("M-26 -64H26V-52H-26Z", glass, 4))


def round_shield(c, rx, ry, fill, dark, rim, *inside, w=5):
    return oval(0, 0, rx, ry, rim, w) + c.shaded(f"M{n(-rx * .84)} 0A{n(rx * .84)} {n(ry * .84)} 0 1 0 {n(rx * .84)} 0A{n(rx * .84)} {n(ry * .84)} 0 1 0 {n(-rx * .84)} 0Z", fill,
                                                  path(f"M{n(rx * .2)} {-ry}Q{n(rx * .7)} 0 {n(-rx * .1)} {ry}H{rx}V{-ry}Z", dark, 0), *inside, w=4)


def rune(d, color, glow=None, w=6):
    return (line(d, glow, w * 2.4, 0.45) if glow else "") + line(d, color, w)


BACKDROPS = {
    "druid": ("#e3a875", "#b06a3c", "#f3caa0"), "mage": ("#7d7fd0", "#3b3a8f", "#a9b3ef"), "rogue": ("#a9a3c4", "#4b4192", "#cfcbe0"), "warrior": ("#a08a92", "#a3323a", "#c9b7ba"),
    "dwarf": ("#8d7f96", "#9a5632", "#bfa9a6"), "elf": ("#a9c87c", "#3f7f4a", "#d5e6a6"), "halfling": ("#9db59a", "#2f7468", "#c5d8bd"), "troll": ("#9b9ea2", "#2c8c9a", "#c8ccce"), "item": ("#a55f38", "#7d4022", "#bd774a"),
    "green": ("#7f9a88", "#33594c", "#a9c0ae"), "violet": ("#8f86ae", "#5d2f8f", "#b9a9d6"), "grey": ("#8f8f98", "#4a4a5a", "#b9b9c2"), "blue": ("#6b7ac4", "#262c74", "#9aa9e6"), "teal": ("#7e9ba2", "#2d5563", "#a9c3c8"),
    "red": ("#a8606a", "#7c1822", "#d08a86"), "orange": ("#e08a45", "#8a2f1c", "#f7bd6e"), "slate": ("#7f8794", "#3a3f58", "#a7afbc"), "brown": ("#a08878", "#5c3a2c", "#c4ad9c"), "toxic": ("#6fae74", "#1f5a3a", "#b3e39f"), "dawn": ("#a490c0", "#6a4a9a", "#eec394"),
}


def backdrop(c, name, seed):
    top, bottom, light = BACKDROPS[name]
    rng = random.Random(seed)
    c.add(f'<rect width="400" height="300" fill="{c.vertical((0, top), (1, bottom))}"/>')
    if name == "item":
        c.add(*[line(f"M0 {y}H400", "#5f2f1b", 4, 0.7) for y in (62, 124, 186, 248)],
              *[line(f"M{rng.randint(-40, 330)} {y}q40 -8 {rng.randint(60, 130)} 0", "#c98556", 3, 0.5) for y in range(16, 300, 17)])
        return
    # Broad brush strokes from the lower left to the upper right
    for i in range(11):
        x, y, length, w = rng.uniform(-60, 380), rng.uniform(20, 320), rng.uniform(70, 190), rng.uniform(10, 34)
        c.add(line(f"M{n(x)} {n(y)}q{n(length * .5)} {n(-length * .42)} {n(length)} {n(-length * .62)}", light if i % 3 else bottom, n(w), round(rng.uniform(0.12, 0.3), 2)))
    c.add(c.glow(225, 145, 165, light, 0.55))
