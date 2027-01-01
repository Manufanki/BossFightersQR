"""Setzt Teile zu Monstern zusammen, nach denselben Regeln wie MonsterPainter im Spiel. Nur zum Ansehen."""
import colorsys
import json
import pathlib
import random
import subprocess
import sys

import build
from kit import *


def place(shapes, x, y, sx=1, sy=None):
    return f'<g transform="translate({n(x)} {n(y)}) scale({sx:.3f} {sy or abs(sx):.3f})">{"".join(shapes)}</g>'


def shade(rgb, light, sat=1, turn=0):
    h, l, s = colorsys.rgb_to_hls(*[int(rgb[i:i + 2], 16) / 255 for i in (1, 3, 5)])
    return "#%02x%02x%02x" % tuple(int(v * 255) for v in colorsys.hls_to_rgb((h + turn) % 1, min(.95, l * light), min(1, s * sat)))


def monster(pick, colors, scene=None):
    """pick: kind -> name or None; colors: (skin, two, glow)."""
    defs, out = [], []

    def get(kind, name):
        s, meta = build.draw(kind, name)
        defs.extend(s.defs)
        return s, meta

    body, b = get("body", pick["body"])
    leg, l = get("leg", pick["leg"])
    hip = 700 - l["height"]
    ax, ay = b["arm"]
    hs = b.get("head", 1)
    head, h = get("head", pick["head"])
    ny = hip + b["neck"] + 10
    at = lambda x, y: (x, ny + y * hs)
    if pick.get("back"):
        out.append(place(get("back", pick["back"])[0].parts, 0, hip + b["back"]))
    if pick.get("tail"):
        out.append(place(get("tail", pick["tail"])[0].parts, 46, hip - 20))
    out.append(place(body.behind, 0, hip))
    if l.get("single"):
        out.append(place(leg.parts, 0, hip))
    else:
        out += [place(leg.parts, s * b["leg"], hip, s) for s in (-1, 1)]
    for side, kind in ((1, "arm"), (-1, "arm2")):
        if pick.get(kind):
            out.append(place(get("arm", pick[kind])[0].parts, side * (ax - 14), hip + ay, side))
    out.append(place(body.parts, 0, hip))
    if pick.get("pattern") and body.outline:
        p, _ = get("pattern", pick["pattern"])
        name = f"pat{random.random()}"
        defs.append(f'<clipPath id="{name}"><path d="{body.outline}"/></clipPath>')
        out.append(place([f'<g clip-path="url(#{name})">', *p.parts, "</g>", line(body.outline, INK, 7)], 0, hip))
    out.append(place(body.top, 0, hip))
    top = get("top", pick["top"])[0] if pick.get("top") else None
    ty, th = h["top"]
    if top:
        out.append(place(top.behind, *at(0, ty), hs * th / 80))
    if pick.get("ears"):
        e = get("ears", pick["ears"])[0]
        out += [place(e.parts, s * h["ear"][0] * hs * .92, ny + h["ear"][1] * hs, s * hs) for s in (-1, 1)]
    out += [place(head.behind, *at(0, 0), hs), place(head.parts, *at(0, 0), hs)]
    my, ms = h["mouth"]
    if pick.get("mouth"):
        out.append(place(get("mouth", pick["mouth"])[0].parts, *at(0, my), hs * ms * .9))
    ey, ex, es = h["eyes"]
    if pick.get("eyes"):
        e, em = get("eyes", pick["eyes"])
        out += [place(e.parts, *at(0, ey), hs * es * .95)] if em.get("single") else [place(e.parts, s * ex * hs, ny + ey * hs, s * hs * es) for s in (-1, 1)]
    if top:
        out.append(place(top.parts, *at(0, ty), hs * th / 80))
    skin, two, glow = colors
    look = {SKIN: skin, SKIN_D: shade(skin, .68, 1, .02), SKIN_L: shade(skin, 1.3), TWO: two, TWO_D: shade(two, .7, 1, -.02), TWO_L: shade(two, 1.25), GLOW: glow, GLOW_D: shade(glow, .65), GLOW_L: shade(glow, 1.4)}
    return "".join(defs), "".join(out), look


SKINS = ["#6bb35a", "#2f8ea0", "#7d55c7", "#d9573f", "#e08a3c", "#e3bd4d", "#4a6fd0", "#8a5a44", "#7c8698", "#c95a96", "#3fa98a", "#9c3f5c", "#4b4a63", "#b9c46a", "#d8cfc0", "#5fc3e0"]
GLOWS = ["#ffcf3d", "#f2603c", "#5fe0e8", "#b9ec4b", "#ff6ad0", "#b07bff"]


def roll(rng):
    some = lambda kind, chance: rng.choice(list(PARTS[kind])) if rng.random() < chance else None
    pick = {k: some(k, 1) for k in ("body", "leg", "head", "eyes", "mouth", "arm")}
    pick["arm2"] = pick["arm"] if rng.random() < .55 else some("arm", 1)
    pick.update(back=some("back", .55), tail=some("tail", .45), pattern=some("pattern", .55), ears=some("ears", .5), top=some("top", .7))
    return pick, (rng.choice(SKINS), rng.choice(SKINS), rng.choice(GLOWS))


if __name__ == "__main__":
    rng = random.Random(int(sys.argv[1]) if len(sys.argv) > 1 else 1)
    cols, rows, out, defs = 7, 3, [], []
    for i in range(cols * rows):
        d, o, look = monster(*roll(rng))
        d, o = (build.colored(t, look).replace('id="', f'id="m{i}').replace("url(#", f"url(#m{i}") for t in (d, o))
        defs.append(d), out.append(group(o, move=(i % cols * 760 + 380, i // cols * 880 + 150)))
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {cols * 760} {rows * 880}"><rect width="100%" height="100%" fill="#8fb3c4"/><defs>{"".join(defs)}</defs>{"".join(out)}</svg>'
    pathlib.Path("/tmp/monsters/mix.svg").write_text(svg)
    subprocess.run(["node", str(build.HERE.parent / "render.js")], input=json.dumps([["/tmp/monsters/mix.svg", "/tmp/monsters/mix.png", cols * 220, rows * 255]]), text=True, check=True)
