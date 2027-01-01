"""Macht aus den SVG-Formen der Teile Dreiecke für das Spiel. Kann genau das, was kit.py und shapes.py schreiben."""
import math
import re
import struct
import xml.etree.ElementTree as ET

import mapbox_earcut
import numpy
import pyclipper as pc
import svgelements as se

from kit import ROLES

SCALE = 1000  # Whole numbers for the clipper.
UNIT = 32     # Steps per unit in the file.


def flatten(d):
    """Lines of points with a flag for closed ones."""
    out, now = [], []
    for s in se.Path(d):
        if isinstance(s, se.Move):
            if len(now) > 1:
                out.append((now, False))
            now = [(s.end.x, s.end.y)]
        elif isinstance(s, se.Close):
            if len(now) > 1:
                out.append((now, True))
            now = [now[0]] if now else []
        elif isinstance(s, se.Line):
            now.append((s.end.x, s.end.y))
        else:
            steps = max(4, min(40, int(math.sqrt(s.length(error=1e-2)) * 1.3)))
            now += [(p.x, p.y) for p in (s.point(k / steps) for k in range(1, steps + 1))]
    if len(now) > 1:
        out.append((now, False))
    return out


def whole(points, m):
    a, b, c, d, e, f = m
    return [(round((a * x + c * y + e) * SCALE), round((b * x + d * y + f) * SCALE)) for x, y in points]


def times(m, k):
    a, b, c, d, e, f = m
    g, h, i, j, x, y = k
    return a * g + c * h, b * g + d * h, a * i + c * j, b * i + d * j, a * x + c * y + e, b * x + d * y + f


def matrix(text):
    m = (1, 0, 0, 1, 0, 0)
    for name, values in re.findall(r"(\w+)\(([^)]*)\)", text or ""):
        v = [float(t) for t in re.split(r"[ ,]+", values.strip())]
        if name == "translate":
            m = times(m, (1, 0, 0, 1, v[0], v[1] if len(v) > 1 else 0))
        elif name == "scale":
            m = times(m, (v[0], 0, 0, v[-1], 0, 0))
        elif name == "rotate":
            a = math.radians(v[0])
            turn = (math.cos(a), math.sin(a), -math.sin(a), math.cos(a), 0, 0)
            if len(v) == 3:
                turn = times(times((1, 0, 0, 1, v[1], v[2]), turn), (1, 0, 0, 1, -v[1], -v[2]))
            m = times(m, turn)
        else:
            raise ValueError(name)
    return m


def clean(paths):
    return [p for p in pc.CleanPolygons(paths, 0.18 * SCALE) if len(p) > 2]


def combine(paths, clip=None):
    """A tree of outlines and holes, cut to the clip."""
    if not paths:
        return []
    c = pc.Pyclipper()
    try:
        c.AddPaths(paths, pc.PT_SUBJECT, True)
        if clip is not None:
            c.AddPaths(clip, pc.PT_CLIP, True)
    except pc.ClipperException:
        return []
    tree = c.Execute2(pc.CT_UNION if clip is None else pc.CT_INTERSECTION, pc.PFT_NONZERO, pc.PFT_NONZERO)
    return tree


def triangles(tree):
    """Points and indices of everything in a clipper tree."""
    points, indices = [], []

    def add(node):
        for child in node.Childs:
            rings = clean([child.Contour])
            if rings:
                rings += clean([hole.Contour for hole in child.Childs])
                flat = numpy.array([p for r in rings for p in r], dtype=numpy.float64)
                found = mapbox_earcut.triangulate_float64(flat, numpy.cumsum([len(r) for r in rings]).astype(numpy.uint32))
                indices.extend(int(i) + len(points) for i in found)
                points.extend(tuple(p) for p in flat)
            for hole in child.Childs:
                add(hole)
    if tree:
        add(tree)
    return points, indices


class Mesh:
    fixed = {}

    def __init__(self):
        self.points, self.colors, self.indices = [], [], []

    def add(self, points, indices, color, alphas):
        start = len(self.points)
        self.points += [(x / SCALE, y / SCALE) for x, y in points]
        self.colors += [(color, a) for a in alphas]
        self.indices += [i + start for i in indices]

    def write(self):
        assert len(self.points) < 65536
        out = [struct.pack("<Hi", len(self.points), len(self.indices))]
        out += [struct.pack("<hhBB", round(x * UNIT), round(y * UNIT), c, a) for (x, y), (c, a) in zip(self.points, self.colors)]
        out.append(struct.pack(f"<{len(self.indices)}H", *self.indices))
        return b"".join(out)


def color_index(color):
    return ROLES.index(color) if color in ROLES else len(ROLES) + Mesh.fixed.setdefault(color.lower(), len(Mesh.fixed))


def convert(shapes, defs, clip=None, move=(0, 0)):
    """shapes and defs as SVG text; clip as an SVG path in the same coordinates."""
    mesh = Mesh()
    glows, clips = {}, {}
    for e in ET.fromstring(f"<d>{''.join(defs)}</d>"):
        if e.tag == "radialGradient":
            stop = e[0]
            glows[e.get("id")] = (stop.get("stop-color"), float(stop.get("stop-opacity")))
        elif e.tag == "clipPath":
            clips[e.get("id")] = e[0].get("d")
        else:
            raise ValueError(e.tag)

    def area(d, m):
        return pc.SimplifyPolygons([whole(p, m) for p, _ in flatten(d) if len(p) > 2], pc.PFT_NONZERO)

    def paint(tree, color, alpha):
        points, indices = triangles(tree)
        if indices:
            mesh.add(points, indices, color_index(color), [round(255 * alpha)] * len(points))

    def glow(cx, cy, r, m, cut, source, alpha):
        color, strength = glows[source]
        middle = whole([(cx, cy)], m)[0]
        edge = whole([(cx + r * math.cos(k * math.pi / 20), cy + r * math.sin(k * math.pi / 20)) for k in range(40)], m)
        radius = math.dist(middle, edge[0])
        fade = lambda p: max(0, min(255, round(255 * alpha * strength * (1 - math.dist(p, middle) / radius))))
        if cut is None:
            points = [middle, *edge]
            mesh.add(points, [i for k in range(40) for i in (0, k + 1, (k + 1) % 40 + 1)], color_index(color), [fade(p) for p in points])
            return
        for k in range(40):
            points, indices = triangles(combine([[middle, edge[k], edge[(k + 1) % 40]]], cut))
            if indices:
                mesh.add(points, indices, color_index(color), [fade(p) for p in points])

    def visit(e, m, cut, alpha):
        m = times(m, matrix(e.get("transform")))
        alpha *= float(e.get("opacity", 1))
        if e.tag == "g":
            if e.get("clip-path"):
                own = area(clips[e.get("clip-path")[5:-1]], m)
                cut = own if cut is None else pc.PolyTreeToPaths(combine(own, cut)) if own else []
            for child in e:
                visit(child, m, cut, alpha)
            return
        if cut is not None and not cut:
            return
        fill = e.get("fill", "#000000")
        if e.tag == "circle":
            glow(float(e.get("cx")), float(e.get("cy")), float(e.get("r")), m, cut, fill[5:-1], alpha)
            return
        if e.tag == "ellipse":
            cx, cy, rx, ry = (float(e.get(k)) for k in ("cx", "cy", "rx", "ry"))
            steps = max(12, min(48, int(math.sqrt(max(rx, ry)) * 5)))
            lines = [([(cx + rx * math.cos(k * 2 * math.pi / steps), cy + ry * math.sin(k * 2 * math.pi / steps)) for k in range(steps)], True)]
        else:
            lines = flatten(e.get("d"))
        outlines = [(whole(p, m), closed) for p, closed in lines]
        if fill != "none":
            areas = [p for p, _ in outlines if len(p) > 2]
            if areas:
                paint(combine(areas, cut), fill, alpha)
        if e.get("stroke"):
            width = float(e.get("stroke-width")) * math.sqrt(abs(m[0] * m[3] - m[1] * m[2])) * SCALE / 2
            off = pc.PyclipperOffset(2, 0.12 * SCALE)
            for p, closed in outlines:
                off.AddPath(p, pc.JT_ROUND, pc.ET_CLOSEDLINE if closed else pc.ET_OPENROUND)
            paint(combine(off.Execute(width), cut), e.get("stroke"), alpha)

    start = (1, 0, 0, 1, *move)
    cut = area(clip, start) if clip else None
    for e in ET.fromstring(f"<g>{''.join(shapes)}</g>"):
        visit(e, start, cut, 1)
    return mesh
