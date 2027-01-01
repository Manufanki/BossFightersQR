"""The pictures after a victory (chest, rays, confetti cannon) and the symbol of the hand: python3 victory.py"""
import json
import subprocess

from build import HERE
from effects import BONE, GOLD, STEEL, card, job
from shapes import *

WOOD = ((0, "#b9713a"), (0.55, "#8a4a24"), (1, "#552813"))
DARK = ((0, "#3a1c12"), (1, "#1a0b08"))


def box(c):
    """The lower half of the chest."""
    c.add(path("M40 190H360L344 330Q342 340 332 340H68Q58 340 56 330Z", c.vertical(*WOOD), 9),
          line("M50 240H350M54 290H346", "#4a2210", 6, 0.7))
    for x in (78, 286):
        c.add(path(f"M{x} 190H{x + 36}V340H{x}Z", c.vertical(*GOLD), 7), oval(x + 18, 214, 6, 6, "#fff3c4", 4), oval(x + 18, 316, 6, 6, "#fff3c4", 4))
    c.add(path("M34 182H366V210H34Z", c.vertical(*GOLD), 8))


def lock(c, y):
    c.add(path(f"M166 {y}H234V{y + 50}Q200 {y + 84} 166 {y + 50}Z", c.vertical(*STEEL), 8), oval(200, y + 28, 10, 11, "#24140f", 0), path(f"M194 {y + 30}H206L210 {y + 54}H190Z", "#24140f", 0))


def chest_closed(c):
    box(c)
    c.add(path("M40 188Q40 84 110 72H290Q360 84 360 188Z", c.vertical(*WOOD), 9), line("M52 140H348", "#4a2210", 6, 0.7), line("M78 104Q92 90 116 88H230", "#f0b27a", 7, 0.7))
    for x in (78, 286):
        c.add(path(f"M{x} 188V{112 if x < 200 else 78}Q{x + 18} {80 if x < 200 else 76} {x + 36} {78 if x < 200 else 112}V188Z", c.vertical(*GOLD), 7))
    c.add(path("M34 172H366V200H34Z", c.vertical(*GOLD), 8))
    lock(c, 160)


def chest_open(c):
    c.add(path("M40 150Q34 46 104 30H296Q366 46 360 150L340 182H60Z", c.vertical(*WOOD), 9), path("M66 150Q62 74 116 60H284Q338 74 334 150L326 186H74Z", c.vertical(*DARK), 7))
    c.add(c.glow(200, 180, 190, "#ffe27a", 0.95))
    c.add(path("M62 196Q66 158 104 164Q120 132 156 148Q184 116 216 144Q250 122 268 152Q310 136 318 168Q342 172 338 196Z", c.vertical(*GOLD), 7))
    for x, y in ((112, 176), (160, 164), (212, 162), (262, 172), (306, 182)):
        c.add(oval(x, y, 17, 12, "#ffe59a", 5))
    c.add(poly([(184, 128), (204, 108), (224, 128), (204, 154)], "#ff5a86", 6), poly([(128, 150), (142, 134), (158, 150), (142, 168)], "#4fb5e2", 6))
    box(c)
    lock(c, 192)


def rays(c):
    c.add(c.glow(200, 200, 200, "#ffe27a", 0.55))
    c.defs.append('<radialGradient id="fade" gradientUnits="userSpaceOnUse" cx="200" cy="200" r="200"><stop offset="0.1" stop-color="#fff3c4" stop-opacity="0.75"/><stop offset="1" stop-color="#ffd45a" stop-opacity="0"/></radialGradient>')
    for i in range(12):
        a = math.pi * 2 * i / 12
        points = [(200, 200)] + [(200 + 200 * math.cos(a + d), 200 + 200 * math.sin(a + d)) for d in (-0.12, 0.12)]
        c.add(poly(points, "url(#fade)", 0))


def cannon(c):
    """Points up and to the right; the left lower corner stands on the edge of the screen."""
    c.add(path("M26 128L120 34L190 104L96 198Q58 208 32 182Q14 158 26 128Z", c.vertical((0, "#7b5cff"), (0.5, "#4a2fc4"), (1, "#26156e")), 9))
    for a in (0.28, 0.62):
        x, y = 120 - 94 * (1 - a), 34 + 94 * (1 - a)
        c.add(line(f"M{n(x)} {n(y)}L{n(x + 70)} {n(y + 70)}", "#ffd45a", 15))
    c.add(path("M108 26Q118 14 132 26L198 92Q210 106 198 116Q186 126 174 114L110 50Q98 38 108 26Z", c.vertical(*GOLD), 8), line("M48 134L104 78", "#c9bcff", 8, 0.7))


def hand(c):
    red = ((0, "#c4583c"), (1, "#6d2420"))
    c.add(card(c, 62, 112, -24, red), card(c, 138, 112, 24, red), card(c, 100, 100, 0, BONE))


def main():
    jobs = [job("chest-closed", chest_closed, "20 20 360 330", 480, 440), job("chest-open", chest_open, "20 20 360 330", 480, 440),
            job("chest-rays", rays, "0 0 400 400", 400, 400), job("confetti-cannon", cannon, "0 0 220 220", 220, 220),
            job("hand-cards", hand, "10 40 180 140", 120, 92)]
    subprocess.run(["node", str(HERE / "render.js")], input=json.dumps(jobs), text=True, check=True)


if __name__ == "__main__":
    main()
