"""Small helpers that write SVG shapes in the flat, outlined style of the game."""
import math
import random

INK = "#24140f"


class Canvas:
    """Collects shapes and the gradients and clips they need."""

    def __init__(self, prefix):
        self.prefix, self.defs, self.parts = prefix, [], []
        self._gradients = {}

    def add(self, *shapes):
        self.parts.extend(shapes)

    def glow(self, x, y, r, color, strength=0.8):
        key = ("r", color, strength)
        if key not in self._gradients:
            name = f"{self.prefix}g{len(self.defs)}"
            self.defs.append(f'<radialGradient id="{name}"><stop offset="0" stop-color="{color}" stop-opacity="{strength}"/>'
                             f'<stop offset="1" stop-color="{color}" stop-opacity="0"/></radialGradient>')
            self._gradients[key] = name
        return f'<circle cx="{n(x)}" cy="{n(y)}" r="{n(r)}" fill="url(#{self._gradients[key]})"/>'

    def vertical(self, *stops):
        """A fill from top to bottom: (offset, color) pairs."""
        key = ("v",) + stops
        if key not in self._gradients:
            name = f"{self.prefix}g{len(self.defs)}"
            inner = "".join(f'<stop offset="{o}" stop-color="{c}"/>' for o, c in stops)
            self.defs.append(f'<linearGradient id="{name}" x1="0" y1="0" x2="0" y2="1">{inner}</linearGradient>')
            self._gradients[key] = name
        return f"url(#{self._gradients[key]})"

    def shaded(self, d, fill, *inside, w=7):
        """A shape with shadows and spots that stay inside its outline."""
        name = f"{self.prefix}c{len(self.defs)}"
        self.defs.append(f'<clipPath id="{name}"><path d="{d}"/></clipPath>')
        return f'<path d="{d}" fill="{fill}"/><g clip-path="url(#{name})">{"".join(inside)}</g>{line(d, INK, w)}'


def n(value):
    return f"{value:.1f}".rstrip("0").rstrip(".")


def path(d, fill, w=7, ink=INK):
    stroke = f' stroke="{ink}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"' if w else ""
    return f'<path d="{d}" fill="{fill}"{stroke}/>'


def line(d, color=INK, w=5, opacity=1):
    alpha = f' opacity="{opacity}"' if opacity != 1 else ""
    return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"{alpha}/>'


def oval(x, y, rx, ry, fill, w=7, turn=0, ink=INK):
    stroke = f' stroke="{ink}" stroke-width="{w}"' if w else ""
    rotate = f' transform="rotate({turn} {n(x)} {n(y)})"' if turn else ""
    return f'<ellipse cx="{n(x)}" cy="{n(y)}" rx="{n(rx)}" ry="{n(ry)}" fill="{fill}"{stroke}{rotate}/>'


def poly(points, fill, w=7, ink=INK):
    return path("M" + "L".join(f"{n(x)} {n(y)}" for x, y in points) + "Z", fill, w, ink)


def group(*shapes, move=(0, 0), scale=1, turn=0, opacity=1):
    sx, sy = scale if isinstance(scale, tuple) else (scale, scale)
    alpha = f' opacity="{opacity}"' if opacity != 1 else ""
    return f'<g transform="translate({n(move[0])} {n(move[1])}) rotate({turn}) scale({sx} {sy})"{alpha}>{"".join(shapes)}</g>'


def flip(*shapes, width=800):
    return f'<g transform="translate({width} 0) scale(-1 1)">{"".join(shapes)}</g>'


def both(*shapes, width=800):
    return "".join(shapes) + flip(*shapes, width=width)


def curve(points, steps=14):
    """Points on a smooth line through all given points."""
    p = [points[0], *points, points[-1]]
    out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]
        for k in range(steps):
            t = k / steps
            out.append(tuple(0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t
                                    + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3) for j in (0, 1)))
    return out + [points[-1]]


def ribs(points, start, end, power=1.0, steps=14):
    """Centre, normal and half width along a tapering line."""
    line_points = curve(points, steps)
    last = len(line_points) - 1
    for i, (x, y) in enumerate(line_points):
        ax, ay = line_points[max(0, i - 1)]
        bx, by = line_points[min(last, i + 1)]
        length = math.hypot(bx - ax, by - ay) or 1
        yield x, y, -(by - ay) / length, (bx - ax) / length, (start + (end - start) * (i / last) ** power) / 2


def taper(points, start, end, power=1.0):
    """Outline of an arm, horn or tentacle that gets thinner."""
    left, right = [], []
    for x, y, nx, ny, half in ribs(points, start, end, power):
        left.append((x + nx * half, y + ny * half))
        right.append((x - nx * half, y - ny * half))
    return "M" + "L".join(f"{n(x)} {n(y)}" for x, y in left + right[::-1]) + "Z"


def bolt(x1, y1, x2, y2, seed, sway=22, parts=6):
    rng = random.Random(seed)
    points = [(x1, y1)]
    for i in range(1, parts):
        t = i / parts
        points.append((x1 + (x2 - x1) * t + rng.uniform(-sway, sway), y1 + (y2 - y1) * t + rng.uniform(-sway, sway) * 0.5))
    d = "M" + "L".join(f"{n(x)} {n(y)}" for x, y in points + [(x2, y2)])
    return line(d, "#7fb6ff", 13, 0.45) + line(d, "#eaf6ff", 5)


def teeth(x1, x2, y, count, height, fill="#fff3da", w=4, bend=0):
    """A row of pointed teeth; a negative height points up."""
    step = (x2 - x1) / count
    out = []
    for i in range(count):
        a, b = x1 + i * step, x1 + (i + 1) * step
        sag = lambda x: y + bend * (1 - ((x - (x1 + x2) / 2) / ((x2 - x1) / 2)) ** 2)
        out.append(poly([(a + 1, sag(a)), (b - 1, sag(b)), ((a + b) / 2, sag((a + b) / 2) + height)], fill, w))
    return "".join(out)
