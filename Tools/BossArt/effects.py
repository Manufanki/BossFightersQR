"""The symbols on the virtual cards and the back of a card: python3 effects.py"""
import json
import subprocess

from build import ART, HERE
from shapes import *

GOLD = ((0, "#ffe59a"), (0.55, "#f2b42c"), (1, "#a8641a"))
BONE = ((0, "#fff6e2"), (1, "#cdbb9c"))
GREEN = ((0, "#a9f08a"), (0.5, "#3fae4c"), (1, "#1a6338"))
STEEL = ((0, "#e6e9ee"), (0.5, "#9aa6b5"), (1, "#566272"))


def card(c, x, y, angle=0, fill=BONE):
    """A blank playing card around a point."""
    points = []
    a = math.radians(angle)
    for dx, dy in ((-30, -42), (30, -42), (30, 42), (-30, 42)):
        points.append((x + dx * math.cos(a) - dy * math.sin(a), y + dx * math.sin(a) + dy * math.cos(a)))
    return poly(points, c.vertical(*fill), 7)


def protection(c):
    c.add(path("M20 34Q64 34 100 12Q136 34 180 34Q184 132 100 188Q16 132 20 34Z", c.vertical(*STEEL), 9),
          path("M40 52Q72 50 100 34Q128 50 160 52Q160 122 100 164Q40 122 40 52Z", c.vertical((0, "#5fa8dc"), (1, "#1f4f8e")), 6),
          path("M100 34Q128 50 160 52Q160 122 100 164Z", "#1d4a86", 0), line("M52 64Q54 104 82 134", "#c4e6ff", 7, 0.8))


def draw(c):
    c.add(card(c, 72, 108, -14, ((0, "#c98a5a"), (1, "#6d3f26"))), card(c, 100, 104, 4))
    c.add(path("M120 84L160 40L196 84H174V160H142V84Z", c.vertical(*GREEN), 8), line("M150 78L160 62", "#e6ffd8", 6, 0.8))


def lightning(c):
    c.add(c.glow(100, 100, 98, "#ffd45a", 0.5))
    c.add(path("M112 8L40 112H88L66 192L164 78H112L142 8Z", c.vertical(*GOLD), 9), line("M112 26L66 98", "#fffbe0", 7, 0.8))


def special(c):
    points = [(100 + r * math.sin(math.pi * i / 5), 106 - r * math.cos(math.pi * i / 5)) for i, r in enumerate([94, 42] * 5)]
    c.add(poly(points, c.vertical((0, "#f1c4ff"), (0.5, "#a24fd6"), (1, "#4e1d86")), 9),
          poly([points[0], points[1], (100, 106)], "#dca6f6", 0), poly([points[9], points[0], (100, 106)], "#c587ea", 0),
          line("M58 86L80 82L88 62", "#ffffff", 6, 0.7))


def cleanse(c):
    c.add(path("M100 20Q152 86 152 126A52 52 0 0 1 48 126Q48 86 100 20Z", c.vertical((0, "#d6f4ff"), (0.5, "#4fb5e2"), (1, "#1b5a96")), 9),
          line("M70 124Q72 150 94 158", "#ffffff", 8, 0.8))
    for x, y, r in ((164, 50, 26), (34, 56, 20), (172, 164, 18)):
        c.add(path(f"M{x} {y - r}Q{x + 3} {y - 3} {x + r} {y}Q{x + 3} {y + 3} {x} {y + r}Q{x - 3} {y + 3} {x - r} {y}Q{x - 3} {y - 3} {x} {y - r}Z", "#ffffff", 5))


def turn(c):
    c.add(path("M22 188Q20 118 74 114Q128 118 126 188Z", c.vertical((0, "#5fa8dc"), (1, "#1f4f8e")), 9),
          oval(74, 72, 38, 42, c.vertical((0, "#ffdcb8"), (1, "#c9875a")), 9), line("M52 62Q58 46 74 44", "#ffffff", 6, 0.6))
    c.add(path("M160 14L112 88H142L128 144L190 66H156L178 14Z", c.vertical(*GOLD), 8))


def pile(c):
    for i in range(4):
        y = 164 - i * 18
        c.add(poly([(22, y), (100, y - 34), (178, y), (100, y + 34)], c.vertical(*(BONE if i < 3 else ((0, "#c98a5a"), (1, "#6d3f26")))), 7))
    c.add(path("M100 6L142 52H116V94H84V52H58Z", c.vertical(*GOLD), 8))


def repeat(c):
    c.add(line("M156 128A62 62 0 1 1 148 60", "#1a1216", 42), line("M156 128A62 62 0 1 1 148 60", "#4fb5e2", 26), line("M58 74A54 54 0 0 1 112 46", "#d6f4ff", 7, 0.8),
          path("M184 22L182 100L108 78Z", c.vertical((0, "#d6f4ff"), (1, "#2f86ba")), 8))


def upcoming(c):
    """The next card gets better."""
    c.add(card(c, 78, 106, -8))
    c.add(path("M128 84H156V56H184V84H196V112H184V140H156V112H128Z", c.vertical(*GREEN), 8), line("M62 88L98 82M66 112L102 106", "#a08c6c", 7))


def check(c):
    c.add(oval(100, 100, 88, 88, c.vertical(*GREEN), 9, ink="#ffffff"), line("M56 104L88 136L146 66", "#ffffff", 26))


def card_back(c):
    c.add(path("M0 0H200V280H0Z", c.vertical((0, "#5a2420"), (1, "#2c1110")), 0), path("M12 12H188V268H12Z", "#7d3a2c", 6), path("M22 22H178V258H22Z", c.vertical((0, "#4a1a1c"), (1, "#2a0e12")), 5))
    for x, y in ((40, 40), (160, 40), (40, 240), (160, 240)):
        c.add(poly([(x, y - 14), (x + 14, y), (x, y + 14), (x - 14, y)], c.vertical(*GOLD), 5))
    c.add(c.glow(100, 140, 84, "#f2b42c", 0.35))
    c.add(path("M44 92Q74 92 100 76Q126 92 156 92Q160 168 100 210Q40 168 44 92Z", c.vertical(*STEEL), 8), path("M58 106Q80 104 100 92Q120 104 142 106Q142 160 100 192Q58 160 58 106Z", c.vertical((0, "#c4303c"), (1, "#5d0f22")), 5))
    # Two horns and a grin
    c.add(path("M68 118Q70 140 84 144Q80 128 86 122Z", BONE[0][1], 4), path("M132 118Q130 140 116 144Q120 128 114 122Z", BONE[0][1], 4),
          line("M80 160Q100 176 120 160", BONE[0][1], 7), oval(88, 150, 5, 5, "#ffd45a", 0), oval(112, 150, 5, 5, "#ffd45a", 0))


PICTURES = {"effect-protection": protection, "effect-draw": draw, "effect-lightning": lightning, "effect-special": special, "effect-cleanse": cleanse,
            "effect-turn": turn, "effect-pile": pile, "effect-repeat": repeat, "effect-next": upcoming, "card-check": check}


def job(name, figure, box, width, height):
    canvas = Canvas("e")
    figure(canvas)
    svg = HERE / "svg" / f"{name}.svg"
    svg.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{box}"><defs>{"".join(canvas.defs)}</defs>{"".join(canvas.parts)}</svg>\n', encoding="utf-8")
    return [str(svg), str(ART / f"{name}.png"), width, height]


def main():
    jobs = [job(name, figure, "0 0 200 200", 96, 96) for name, figure in PICTURES.items()]
    jobs.append(job("card-back", card_back, "0 0 200 280", 200, 280))
    subprocess.run(["node", str(HERE / "render.js")], input=json.dumps(jobs), text=True, check=True)


if __name__ == "__main__":
    main()
