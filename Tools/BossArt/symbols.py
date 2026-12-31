"""The symbols of the rule card "Boss-Symbole", drawn anew: python3 symbols.py

claw = attack, symbol-health = broken heart, symbol-reaction = mouth, symbol-time = hourglass, symbol-shield = shield
"""
import json
import subprocess

from build import ART, HERE
from shapes import *

RED, PINK, DARK = "#c4163c", "#f0315f", "#3a0a18"


def ring(c):
    """The spiked frame behind every symbol."""
    spikes = []
    for i in range(12):
        a = math.pi * i / 6 + 0.26
        spikes.append(poly([(100 + r * math.cos(a + d), 112 + r * math.sin(a + d)) for r, d in ((70, -0.12), (90, 0), (70, 0.12))], "#a8987f", 3))
    c.add(*spikes, oval(100, 112, 74, 74, "#8c7a62", 5), oval(100, 112, 62, 62, "#1c1012", 4))


def attack(c):
    ring(c)
    skin = c.vertical((0, "#b3203a"), (1, "#6d0f22"))
    c.add(path("M30 128Q22 104 40 100Q52 100 58 112L62 60Q64 40 82 42Q96 44 96 62L98 54Q100 32 118 32Q134 34 134 54L134 76Q140 58 154 62Q168 68 166 88L160 126Q152 160 104 160Q56 160 30 128Z", skin, 7))
    c.add(path("M62 58Q64 34 80 34Q98 36 97 58Q80 66 62 58Z", "#8d7a66", 5), path("M98 50Q100 24 118 24Q136 26 135 50Q118 58 98 50Z", "#8d7a66", 5),
          path("M136 76Q142 50 158 56Q174 64 168 84Q152 88 136 76Z", "#8d7a66", 5))
    for d in ("M68 62L92 62L88 118Z", "M106 54L128 54L116 114Z", "M142 82L164 86L132 126Z", "M32 116L48 104L86 134Z"):
        c.add(path(d, c.vertical((0, "#fff6e2"), (1, "#cdb99a")), 5))
    c.add(line("M66 142Q104 156 144 134", "#e2566a", 6, 0.8))


def health(c):
    ring(c)
    fill = c.vertical((0, "#ff5a7e"), (0.55, "#d3155a"), (1, "#5d1b86"))
    left = "M92 40L64 20L34 26L22 62L40 112L90 166L98 130L84 102L104 78Z"
    right = "M116 44L140 20L170 28L180 64L162 112L104 168L112 130L98 104L120 78Z"
    c.add(c.shaded(left, fill, poly([(64, 20), (34, 26), (22, 62), (60, 60)], "#ff93ab", 0), poly([(22, 62), (60, 60), (40, 112)], "#e23a72", 0)),
          c.shaded(right, fill, poly([(140, 20), (170, 28), (150, 62), (122, 50)], "#ff93ab", 0), poly([(180, 64), (150, 62), (162, 112)], "#a31668", 0)))


def reaction(c):
    ring(c)
    c.add(c.glow(100, 100, 96, "#ff2d5c", 0.7))
    c.add(path("M26 52Q100 34 174 52Q190 84 172 112Q152 172 100 174Q48 172 28 112Q10 84 26 52Z", c.vertical((0, "#4a0716"), (0.5, "#e01f4c"), (1, "#7c0f2c")), 7))
    c.add(path("M52 82Q100 70 148 82Q154 112 138 128Q100 138 62 128Q46 112 52 82Z", DARK, 0))
    bone = c.vertical((0, "#fff6e2"), (1, "#d9c4a4"))
    for x, h in ((44, 42), (72, 54), (100, 48), (128, 54), (156, 42)):
        c.add(poly([(x - 14, 58), (x + 14, 58), (x, 58 + h)], bone, 5))
    for x, y, h in ((58, 146, 40), (86, 156, 52), (114, 156, 52), (142, 146, 40)):
        c.add(poly([(x - 14, y), (x + 14, y), (x, y - h)], bone, 5))
    c.add(path("M20 36Q100 14 180 36L176 62Q100 42 24 62Z", "#7d5540", 6), line("M36 42Q100 24 164 42", "#b98a68", 5))


def time(c):
    ring(c)
    c.add(path("M62 42H138Q136 82 108 104Q138 126 142 168H58Q62 126 92 104Q64 82 62 42Z", "#5a1026", 7))
    c.add(path("M72 62H128Q122 84 100 98Q78 84 72 62Z", PINK, 0), line("M100 96V136", "#ff7d98", 6),
          path("M66 162Q72 128 100 126Q128 128 134 162Z", PINK, 0), line("M74 54Q78 80 92 92", "#ffd3dc", 5, 0.8), line("M72 152Q76 134 88 122", "#ffd3dc", 5, 0.8))
    c.add(path("M50 24H150V44H50Z", "#8c6a54", 6), path("M46 164H154V184H46Z", "#8c6a54", 6), line("M58 31H142", "#c7a285", 4), line("M54 171H146", "#c7a285", 4))


def shield(c):
    ring(c)
    c.add(path("M24 12Q46 26 44 52L30 58Q22 34 24 12Z", "#b9b0a4", 5), path("M176 12Q154 26 156 52L170 58Q178 34 176 12Z", "#b9b0a4", 5))
    c.add(path("M30 40H170Q176 128 100 182Q24 128 30 40Z", c.vertical((0, "#cfc8be"), (1, "#7f776e")), 7))
    c.add(path("M46 56H154Q156 122 100 162Q44 122 46 56Z", c.vertical((0, "#ff4a72"), (1, RED)), 5))
    c.add(path("M100 146Q98 116 92 104Q76 92 60 82Q84 86 100 94Q116 86 140 82Q124 92 108 104Q102 116 100 146Z", "#4b1270", 0))
    c.add(line("M100 66V78M66 116L76 110M134 116L124 110", "#4b1270", 6))


PICTURES = {"claw": attack, "symbol-health": health, "symbol-reaction": reaction, "symbol-time": time, "symbol-shield": shield}


def main():
    jobs = []
    for name, figure in PICTURES.items():
        canvas = Canvas("y")
        figure(canvas)
        svg = HERE / "svg" / f"{name}.svg"
        svg.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="4 4 192 200"><defs>{"".join(canvas.defs)}</defs>{"".join(canvas.parts)}</svg>\n', encoding="utf-8")
        jobs.append([str(svg), str(ART / f"{name}.png"), 192, 200])
    subprocess.run(["node", str(HERE / "render.js")], input=json.dumps(jobs), text=True, check=True)


if __name__ == "__main__":
    main()
