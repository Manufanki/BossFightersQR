"""What flies at the boss: arrow, sword, trail of the sword, magic missile, plus sign, burst: python3 attack.py"""
import json
import subprocess

from build import ART, HERE
from shapes import *


def arrow(c):
    c.add(line("M20 30H150", INK, 13), line("M20 30H150", "#b07a3e", 6))
    c.add(path("M8 8H34L50 30L34 52H8L24 30Z", "#e2543a", 5), line("M30 30H46", INK, 4))
    c.add(path("M142 10L192 30L142 50L152 30Z", c.vertical((0, "#eef2f4"), (1, "#8f9aa2")), 5))


def sword(c):
    blade = "M62 270V70L80 14L98 70V270Z"
    c.add(c.shaded(blade, "#dfe6ea", '<rect x="80" y="0" width="30" height="280" fill="#a9b5bd"/>', w=6))
    c.add(line("M80 74V262", "#7d8a93", 5), path("M66 290H94V350H66Z", "#6d3b20", 6))
    c.add(line("M68 308L92 300M68 326L92 318M68 344L92 336", INK, 4))
    c.add(path("M28 266Q80 282 132 266V290Q80 304 28 290Z", "#e0a92e", 6), oval(80, 362, 17, 17, "#c22c3e", 6))


def slash(c):
    """A crescent around the point (220, 230), from the upper right to the left."""
    outer, inner = [], []
    for i in range(41):
        t = i / 40
        angle = math.radians(-22 - 148 * t)
        width = 62 * math.sin(math.pi * t ** 1.5) ** 0.8
        outer.append((220 + 212 * math.cos(angle), 230 + 212 * math.sin(angle)))
        inner.append((220 + (212 - width) * math.cos(angle), 230 + (212 - width) * math.sin(angle)))
    middle = [((a[0] * 2 + b[0]) / 3, (a[1] * 2 + b[1]) / 3) for a, b in zip(outer, inner)]
    c.add(f'<g opacity="0.75">{poly(outer + inner[::-1], "#ffd9c9", 0)}</g>', poly(outer + middle[::-1], "#ffffff", 0))


def missile(c):
    c.add(path("M4 40Q60 14 118 14A26 26 0 0 1 118 66Q60 66 4 40Z", "#2f6fe0", 0).replace("/>", ' opacity="0.55"/>'))
    c.add(path("M40 40Q80 24 118 22A18 18 0 0 1 118 58Q80 56 40 40Z", "#69b4ff", 0))
    c.add(c.glow(118, 40, 40, "#8fd0ff", 0.9), oval(118, 40, 14, 14, "#f2fbff", 0))


def plus(c):
    c.add(path("M30 8H50V30H72V50H50V72H30V50H8V30H30Z", c.vertical((0, "#d3d6da"), (1, "#989da4")), 7))


def burst(c):
    """White; the style sheet gives it the colour of the damage type."""
    c.add(c.glow(80, 80, 78, "#ffffff", 0.7))
    c.add(poly([(80 + (74 if i % 2 == 0 else 26) * math.cos(math.pi * i / 8), 80 + (74 if i % 2 == 0 else 26) * math.sin(math.pi * i / 8))
                for i in range(16)], "#ffffff", 0))


PICTURES = {"attack-arrow": (arrow, 200, 60), "attack-sword": (sword, 160, 384), "attack-slash": (slash, 440, 240),
            "attack-missile": (missile, 160, 80), "attack-plus": (plus, 80, 80), "attack-burst": (burst, 160, 160)}


def main():
    jobs = []
    for name, (figure, width, height) in PICTURES.items():
        canvas = Canvas("a")
        figure(canvas)
        svg = HERE / "svg" / f"{name}.svg"
        svg.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width} {height}"><defs>{"".join(canvas.defs)}</defs>{"".join(canvas.parts)}</svg>\n', encoding="utf-8")
        jobs.append([str(svg), str(ART / f"{name}.png"), width, height])
    subprocess.run(["node", str(HERE / "render.js")], input=json.dumps(jobs), text=True, check=True)


if __name__ == "__main__":
    main()
