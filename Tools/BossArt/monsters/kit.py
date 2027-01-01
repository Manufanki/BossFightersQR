"""Pinsel für die Körperteile. Jede Farbe ist eine Rolle, damit das Spiel sie einfärben kann."""
import math
import pathlib
import random
import sys

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1]))
from shapes import INK, Canvas, curve, group, line, n, oval, path, poly, taper, teeth  # noqa: E402

# Roles that the player colours. Everything else is a fixed colour.
ROLES = ["$skin", "$skinD", "$skinL", "$two", "$twoD", "$twoL", "$glow", "$glowD", "$glowL"]
SKIN, SKIN_D, SKIN_L, TWO, TWO_D, TWO_L, GLOW, GLOW_D, GLOW_L = ROLES
BONE, BONE_D, BONE_L = "#efe0bd", "#cbb286", "#fff6df"
METAL, METAL_D, METAL_L = "#98a2b3", "#667085", "#ccd4de"
WOOD, WOOD_D, WOOD_L = "#94643c", "#6b4427", "#b98453"
GOLD, GOLD_D, GOLD_L = "#eab23a", "#b97b1f", "#ffdd7a"
RED, RED_D, RED_L = "#c8453c", "#8f2a2b", "#e8736a"
WHITE, GREY = "#fffaf0", "#d9d2c4"
DARK, DARK_L = "#3a1626", "#6b2340"
PINK, PINK_D = "#e5708a", "#b94a68"
SHADES = {SKIN: (SKIN_D, SKIN_L), TWO: (TWO_D, TWO_L), GLOW: (GLOW_D, GLOW_L), BONE: (BONE_D, BONE_L), METAL: (METAL_D, METAL_L),
          WOOD: (WOOD_D, WOOD_L), GOLD: (GOLD_D, GOLD_L), RED: (RED_D, RED_L), WHITE: (GREY, WHITE), SKIN_D: (SKIN_D, SKIN), TWO_D: (TWO_D, TWO)}


class Sheet(Canvas):
    """One part: shapes in front of its neighbours and, if needed, shapes behind them."""

    def __init__(self, prefix):
        super().__init__(prefix)
        self.behind = []
        # Bodies only: where a pattern goes, and what lies on top of it.
        self.outline = None
        self.top = []

    def back(self, *shapes):
        self.behind.extend(shapes)

    def over(self, *shapes):
        self.top.extend(shapes)

    def body(self, d, tone=SKIN, *inside):
        self.outline = d
        self.add(self.solid(d, tone, *inside, shade=(-24, -18)))

    def solid(self, d, tone=SKIN, *inside, w=7, shade=(-16, -13), light=True):
        """A shape with a shadow on its lower right side and everything else inside its outline."""
        dark, bright = SHADES[tone]
        name = f"{self.prefix}c{len(self.defs)}"
        self.defs.append(f'<clipPath id="{name}"><path d="{d}"/></clipPath>')
        inner = group(path(d, tone, 0), move=shade)
        if light:
            inner = group(path(d, bright, 0), move=shade) + f'<g transform="translate({shade[0]} {shade[1]})"><g clip-path="url(#{name})">' + group(path(d, tone, 0), move=(-shade[0] * .55, -shade[1] * .6)) + "</g></g>"
        return f'<g clip-path="url(#{name})"><path d="{d}" fill="{dark}"/>{inner}{"".join(inside)}</g>{line(d, INK, w) if w else ""}'

    def ball(self, x, y, rx, ry=None, tone=SKIN, *inside, w=7, shade=None):
        ry = ry or rx
        return self.solid(ring(x, y, rx, ry), tone, *inside, w=w, shade=shade or (-rx * .16, -ry * .16))

    def horn(self, points, start, tone=BONE, end=3, power=.85, rings=0, w=6):
        """A horn, claw or spike along a line."""
        marks = []
        if rings:
            p = curve(points, 10)
            for i in range(1, rings + 1):
                k = int(len(p) * i / (rings + 1.6))
                (x, y), (x2, y2) = p[k], p[min(k + 1, len(p) - 1)]
                a = math.atan2(y2 - y, x2 - x) + math.pi / 2
                marks.append(line(f"M{n(x - math.cos(a) * start)} {n(y - math.sin(a) * start)}Q{n(x + math.cos(a - 1.57) * 10)} {n(y + math.sin(a - 1.57) * 10)} {n(x + math.cos(a) * start)} {n(y + math.sin(a) * start)}", SHADES[tone][0], 5))
        return self.solid(taper(points, start, end, power), tone, *marks, w=w, shade=(-start * .2, -start * .12), light=False)


def ring(x, y, rx, ry=None):
    ry = ry or rx
    return f"M{n(x - rx)} {n(y)}A{n(rx)} {n(ry)} 0 0 1 {n(x + rx)} {n(y)}A{n(rx)} {n(ry)} 0 0 1 {n(x - rx)} {n(y)}Z"


def blob(points, steps=10):
    """A smooth closed shape through all points."""
    p = points[-1:] + points + points[:2]
    out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]
        for k in range(steps):
            t = k / steps
            out.append(tuple(0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3) for j in (0, 1)))
    return "M" + "L".join(f"{n(x)} {n(y)}" for x, y in out) + "Z"


def sym(half, smooth=True):
    """Closed shape from the points of its right half, from top to bottom."""
    left = [(-x, y) for x, y in half[::-1] if abs(x) > 0.01]
    return blob(half + left) if smooth else "M" + "L".join(f"{n(x)} {n(y)}" for x, y in half + left) + "Z"


def sharp(points):
    return "M" + "L".join(f"{n(x)} {n(y)}" for x, y in points) + "Z"


def mirror(*shapes):
    return f'<g transform="scale(-1 1)">{"".join(shapes)}</g>'


def both(*shapes):
    return mirror(*shapes) + "".join(shapes)


def tufts(points, size, tone, seed=1, w=6, lean=0):
    """Fur: pointed tufts along a line, pointing away to its left side."""
    rng = random.Random(seed)
    out = []
    for i in range(len(points) - 1):
        (x1, y1), (x2, y2) = points[i], points[i + 1]
        length = math.hypot(x2 - x1, y2 - y1) or 1
        nx, ny = (y2 - y1) / length, -(x2 - x1) / length
        s = size * rng.uniform(.8, 1.2)
        out.append((x1, y1))
        out.append(((x1 + x2) / 2 + nx * s + (x2 - x1) / length * lean, (y1 + y2) / 2 + ny * s + (y2 - y1) / length * lean))
    return out + [points[-1]]


def furry(points, size, seed=1, lean=0, steps=3):
    """Closed shape through all points with a furry edge. Points run clockwise."""
    p = points[-1:] + points + points[:2]
    smooth = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]
        for k in range(steps):
            t = k / steps
            smooth.append(tuple(0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3) for j in (0, 1)))
    return sharp(tufts(smooth + smooth[:1], size, None, seed, lean=lean)[:-1])


def symfur(half, size, seed=1, lean=0, steps=3):
    left = [(-x, y) for x, y in half[::-1] if abs(x) > 0.01]
    return furry(half + left, size, seed, lean, steps)


def spots(seed, count, box, size=(8, 20), color=SKIN_D):
    rng = random.Random(seed)
    x1, y1, x2, y2 = box
    out = []
    for _ in range(count):
        r = rng.uniform(*size)
        out.append(oval(rng.uniform(x1, x2), rng.uniform(y1, y2), r, r * .82, color, 0))
    return "".join(out)


def cracks(seed, count, box, color, w=5, size=34):
    rng = random.Random(seed)
    x1, y1, x2, y2 = box
    out = []
    for _ in range(count):
        x, y, a = rng.uniform(x1, x2), rng.uniform(y1, y2), rng.uniform(0, 6.3)
        d = f"M{n(x)} {n(y)}"
        for _ in range(3):
            a += rng.uniform(-.9, .9)
            x, y = x + math.cos(a) * size * .6, y + math.sin(a) * size * .6
            d += f"L{n(x)} {n(y)}"
        out.append(line(d, color, w))
    return "".join(out)


PARTS = {}


def part(kind, name, **meta):
    """Registers a drawing function as a part of the collection."""
    def add(draw):
        PARTS.setdefault(kind, {})[name] = (draw, meta)
        return draw
    return add
