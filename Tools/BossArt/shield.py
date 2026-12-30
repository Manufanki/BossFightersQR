"""The head of a boss shield, whole, cracked and in four pieces: python3 shield.py"""
import json
import subprocess

from build import ART, HERE
from shapes import *

WIDTH, HEIGHT = 200, 196
OUTLINE = "M100 26C124 38 150 42 174 40C176 100 156 152 100 188C44 152 24 100 26 40C50 42 76 38 100 26Z"
# The pieces meet along the cracks.
CENTRE = (106, 104)
EDGES = [[(0, 96), (34, 88), (52, 100), (78, 92), CENTRE], [CENTRE, (128, 86), (150, 96), (166, 78), (200, 84)],
         [CENTRE, (118, 126), (108, 146), (124, 168), (122, 200)], [CENTRE, (84, 116), (74, 140), (52, 152), (40, 200)]]
PIECES = [
    [(0, -10), (200, -10), *EDGES[1][::-1], *EDGES[0][::-1][1:]],
    [*EDGES[0], *EDGES[3][1:], (0, 200)],
    [*EDGES[1], (200, 200), *EDGES[2][::-1]],
    [*EDGES[2], *EDGES[3][::-1]],
]


def head(c):
    metal = c.vertical((0, "#d8d4cc"), (0.5, "#a39d96"), (1, "#6f6964"))
    c.add(both(path("M52 40C20 44 6 24 14 8C20 24 34 28 54 30Z", metal, 5), width=200))
    c.add(path(OUTLINE, metal, 5))
    c.add(path("M100 42C120 50 140 54 160 53C160 100 142 142 100 172C58 142 40 100 40 53C60 54 80 50 100 42Z", "#3b1715", 4))
    c.add(path("M100 56C122 58 138 62 142 66C142 88 134 104 126 112L122 142Q100 152 78 142L74 112C66 104 58 88 58 66C62 62 78 58 100 56Z", "#e5dccb", 4))
    c.add(both(path("M62 78L92 92Q86 108 70 102Z", "#a31f1f", 3), width=200))
    c.add(poly([(100, 96), (91, 114), (109, 114)], "#3b1715", 0), line("M86 124V142M95 125V146M105 125V146M114 124V142", "#3b1715", 4))


def main():
    pictures = {}
    whole = Canvas("h")
    head(whole)
    pictures["shield-head"] = whole
    cracked = Canvas("k")
    head(cracked)
    cracked.defs.append(f'<clipPath id="shape"><path d="{OUTLINE}"/></clipPath>')
    cracks = "".join("M" + "L".join(f"{x} {y}" for x, y in edge) for edge in EDGES)
    cracked.add(f'<g clip-path="url(#shape)">{line(cracks + "M52 100L46 120M150 96L160 116M108 146L94 158", "#1a0d0a", 8)}{line(cracks, "#000000", 4)}</g>')
    pictures["shield-cracked"] = cracked
    for i, piece in enumerate(PIECES):
        shard = Canvas(f"p{i}")
        head(shard)
        shard.defs.append(f'<clipPath id="piece"><path d="M{"L".join(f"{x} {y}" for x, y in piece)}Z"/></clipPath>')
        shard.defs.append(f'<clipPath id="shape"><path d="{OUTLINE}"/></clipPath>')
        shard.parts = [f'<g clip-path="url(#piece)">{"".join(shard.parts)}<g clip-path="url(#shape)">{poly(piece, "none", 7)}</g></g>']
        pictures[f"shield-shard-{i + 1}"] = shard
    glow = Canvas("l")
    glow.add(f'<rect width="{WIDTH}" height="{HEIGHT}" fill="url(#fade)"/>')
    glow.defs.append('<linearGradient id="fade" x1="0" y1="0" x2="0" y2="1"><stop offset="0.1" stop-color="#fff" stop-opacity="0"/><stop offset="1" stop-color="#fff"/></linearGradient>')
    pictures["shield-glow"] = glow
    jobs = []
    for name, canvas in pictures.items():
        svg = HERE / "svg" / f"{name}.svg"
        svg.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {WIDTH} {HEIGHT}"><defs>{"".join(canvas.defs)}</defs>{"".join(canvas.parts)}</svg>\n', encoding="utf-8")
        jobs.append([str(svg), str(ART / f"{name}.png"), WIDTH, HEIGHT])
    subprocess.run(["node", str(HERE / "render.js")], input=json.dumps(jobs), text=True, check=True)


if __name__ == "__main__":
    main()
