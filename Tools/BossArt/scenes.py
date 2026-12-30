"""Backgrounds. Each scene draws into any size; ground is the height where the boss stands."""
import random

from shapes import *


def sky(c, W, H, *stops):
    c.add(f'<rect width="{W}" height="{H}" fill="{c.vertical(*stops)}"/>')


def hills(c, W, y, height, color, seed, step=150, sharp=False, bottom=2000):
    rng = random.Random(seed)
    points, x = [], -80
    while x < W + 2 * step:
        points.append((x, y - rng.uniform(0.15, 1) * height))
        if sharp:
            points.append((x + step * 0.5, y - rng.uniform(0, 0.25) * height))
        x += step * rng.uniform(0.75, 1.2)
    if not sharp:
        points = curve(points, 8)
    c.add(poly([(-90, bottom), *points, (W + 300, bottom)], color, 0))


def trunks(c, W, H, ground, color, seed, count, opacity=1.0, vines=True):
    rng = random.Random(seed)
    for i in range(count):
        x = W * (i + rng.uniform(0.1, 0.9)) / count
        w, lean = rng.uniform(26, 60), rng.uniform(-40, 40)
        c.add(f'<g opacity="{opacity}">' + path(f"M{n(x + lean)} -20L{n(x + lean + w)} -20C{n(x + w)} {n(ground * .5)} {n(x + w)} {n(ground * .8)} {n(x + w + 24)} {n(ground + 40)}H{n(x - 24)}C{n(x)} {n(ground * .8)} {n(x)} {n(ground * .5)} {n(x + lean)} -20Z", color, 0) + "</g>")
        if vines and rng.random() < 0.8:
            vx, length = x + rng.uniform(-70, 90), rng.uniform(0.15, 0.45) * ground
            c.add(line(f"M{n(vx)} -10Q{n(vx + rng.uniform(-40, 40))} {n(length * .6)} {n(vx + rng.uniform(-14, 14))} {n(length)}", color, 6, opacity))


def floor(c, W, H, ground, far, near, detail, kind, seed):
    """The dark front. The shields and heroes lie on it, so it stays calm."""
    hills(c, W, ground - 10, 26, far, seed, 260)
    hills(c, W, ground + (H - ground) * 0.22 + 20, 40, near, seed + 1, 300)
    rng = random.Random(seed + 2)
    for i in range(int((H - ground) / 100) * 2):
        x, y = rng.uniform(20, W - 20), ground + 130 + i * 48
        s = rng.uniform(0.8, 1.3)
        if kind == "grass":
            shape = path("M-60 0C-56 -40 -76 -70 -90 -90C-50 -76 -40 -50 -34 -24C-30 -70 -10 -110 12 -132C10 -90 18 -60 22 -30C36 -60 56 -74 76 -84C58 -56 52 -30 52 0Z", detail, 0)
        elif kind == "stones":
            shape = poly([(-60, 0), (-46, -30), (-10, -46), (34, -36), (58, 0)], detail, 0)
        elif kind == "waves":
            shape = line("M-90 0Q-60 -26 -30 0T30 0T90 0", detail, 9)
        elif kind == "planks":
            shape = line("M-140 0H140M-60 0V44", detail, 7)
        else:
            shape = line("M-80 0L-30 -14L4 10L44 -8L90 6M4 10L14 40", detail, 8)
        c.add(group(shape, move=(x, y), scale=s))


def meadow(c, W, H, g):
    sky(c, W, H, (0, "#6fc3e0"), (0.6, "#d3efd2"))
    c.add(c.glow(W * .72, g * .3, g * .5, "#fff6c9", 0.9))
    hills(c, W, g - 90, g * .3, "#8fc7a4", 3, 240)
    hills(c, W, g - 40, g * .14, "#5f9d6b", 5, 200)
    for i in range(int(W / 70) + 1):
        c.add(path(f"M{i * 70 - 10} {g + 10}V{g - 96}L{i * 70 + 12} {g - 122}L{i * 70 + 34} {g - 96}V{g + 10}Z", "#7a5a3a", 0))
    c.add(path(f"M-10 {g - 74}H{W + 10}V{g - 56}H-10ZM-10 {g - 34}H{W + 10}V{g - 16}H-10Z", "#8f6b45", 0))
    floor(c, W, H, g, "#3d6b3c", "#24492f", "#1b3a26", "grass", 11)


def swamp(c, W, H, g):
    sky(c, W, H, (0, "#3f9c8f"), (0.5, "#a9dcae"), (0.7, "#cbe8a9"))
    c.add(c.glow(W * .5, g * .55, g * .5, "#f1f8c0", 0.9))
    trunks(c, W, H, g, "#5fa88d", 21, 6, 0.7, False)
    trunks(c, W, H, g, "#2a6656", 25, max(4, W // 220), 0.95)
    for x, y in ((W * .1, g - 6), (W * .88, g - 2)):
        c.add(line(f"M{x} {y}v-120M{x + 26} {y}v-90M{x - 24} {y}v-76", "#2f6b46", 8), oval(x, y - 128, 11, 30, "#6b4226", 0), oval(x + 26, y - 98, 10, 26, "#6b4226", 0))
    floor(c, W, H, g, "#2f6b4c", "#17423a", "#0f322d", "grass", 7)


def ruins(c, W, H, g):
    sky(c, W, H, (0, "#251d4d"), (0.5, "#3f3a80"), (0.75, "#2f7f8c"))
    c.add(c.glow(W * .8, g * .22, g * .3, "#dff4ff", 0.8), oval(W * .8, g * .22, g * .075, g * .075, "#eef8ff", 0))
    k = g / 1000
    for x, w, h in ((-20, 150, .72), (W * .25, 90, .5), (W * .66, 100, .56), (W - 140, 170, .78)):
        top = g - g * h
        c.add(path(f"M{n(x)} {g}V{n(top + 60 * k)}L{n(x + w * .25)} {n(top)}L{n(x + w * .4)} {n(top + 70 * k)}L{n(x + w * .7)} {n(top + 20 * k)}L{n(x + w)} {n(top + 90 * k)}V{g}Z", "#1f1a44", 0),
              path(f"M{n(x + w * .3)} {g}V{n(g - g * h * .5)}Q{n(x + w * .5)} {n(g - g * h * .5 - 60 * k)} {n(x + w * .7)} {n(g - g * h * .5)}V{g}Z", "#4d4a96", 0))
    for x in (W * .16, W * .9):
        c.add(path(f"M{n(x - 34)} {g + 6}V{g - 60}Q{n(x)} {g - 104} {n(x + 34)} {g - 60}V{g + 6}Z", "#4a5578", 0), line(f"M{n(x)} {g - 70}v40M{n(x - 14)} {g - 56}h28", "#2a3154", 7))
    floor(c, W, H, g, "#27586b", "#14304a", "#0e243b", "stones", 31)


def storm(c, W, H, g):
    sky(c, W, H, (0, "#4b3a7c"), (0.4, "#9a6fa8"), (0.68, "#f0b5a8"))
    rng = random.Random(8)
    for i in range(10):
        x, y, s = rng.uniform(0, W), rng.uniform(0, g * .5), rng.uniform(.7, 1.5)
        c.add(group(oval(0, 0, 120, 26, "#6a4f94", 0), oval(-40, -18, 60, 28, "#6a4f94", 0), oval(40, -14, 50, 24, "#6a4f94", 0), move=(x, y), scale=s, opacity=0.5))
    hills(c, W, g - 60, g * .22, "#7d5a8e", 13, 160, True)
    hills(c, W, g - 20, g * .08, "#4f3c5e", 15, 220)
    for x, s in ((W * .08, 1), (W * .19, .8), (W * .85, .9), (W * .95, 1.1)):
        c.add(group(path("M-44 0V-54H44V0Z", "#5b4038", 0), path("M-58 -50L0 -108L58 -50Z", "#3b2836", 0), path("M-14 -40h26v24h-26z", "#ffcf6b", 0), move=(x, g + 4), scale=s))
    floor(c, W, H, g, "#4a4450", "#2b2838", "#201d2c", "stones", 41)


def mountains(c, W, H, g):
    sky(c, W, H, (0, "#4fa3b8"), (0.65, "#cdeae6"))
    hills(c, W, g - 120, g * .55, "#8fc1c9", 23, 230, True)
    hills(c, W, g - 60, g * .36, "#5f94a0", 28, 200, True)
    for i in range(int(W / 60) + 2):
        c.add(poly([(i * 60 - 40, g), (i * 60 + 20, g), (i * 60 - 10, g - 80 - (i * 37) % 60)], "#3b6a5e", 0))
    floor(c, W, H, g, "#4a6b57", "#28443f", "#1d3632", "stones", 51)


def forest(c, W, H, g):
    sky(c, W, H, (0, "#4d8fb5"), (0.6, "#d6ecc4"))
    hills(c, W, g - 140, g * .5, "#7fa9b5", 33, 240, True)
    for layer, color, h in ((0, "#5b8f7c", 260), (1, "#356654", 200)):
        rng = random.Random(60 + layer)
        for i in range(int(W / 52) + 2):
            x, tall = i * 52 + rng.uniform(-16, 16), h * rng.uniform(.7, 1.2) * min(1, g / 700)
            c.add(poly([(x - 44, g - 10), (x + 44, g - 10), (x + 24, g - tall * .4), (x + 32, g - tall * .4), (x, g - tall), (x - 32, g - tall * .4), (x - 24, g - tall * .4)], color, 0))
    floor(c, W, H, g, "#3f6b3a", "#22442e", "#193624", "grass", 61)


def sea(c, W, H, g):
    sky(c, W, H, (0, "#4a5fa0"), (0.35, "#c9a7c9"), (0.6, "#ffe0b0"))
    c.add(c.glow(W * .5, g * .55, g * .55, "#fff4d0", 0.9))
    for x, s in ((W * .04, 1.2), (W * .94, 1.4)):
        c.add(group(poly([(-110, 0), (-70, -190), (-30, -140), (0, -300), (44, -170), (80, -200), (120, 0)], "#3c4a63", 0), move=(x, g), scale=s * min(1, g / 700)))
    for i, color in enumerate(("#4fa9b8", "#2f8ba0")):
        y = g - 90 + i * 50
        c.add(path(f"M-60 {y}" + "".join(f"q40 -34 80 0t80 0" for _ in range(W // 160 + 2)) + f"V{H}H-60Z", color, 0))
    c.add(path(f"M-60 {g + 20}V{H}H{W + 60}V{g + 20}Z", "#1c6a80", 0))
    hills(c, W, g + (H - g) * .3, 40, "#134c62", 72, 220)
    floor_waves = random.Random(9)
    for i in range(int((H - g) / 60)):
        c.add(group(line("M-90 0Q-60 -26 -30 0T30 0T90 0", "#0e3d51", 9), move=(floor_waves.uniform(40, W - 40), g + 150 + i * 52)))


def volcano(c, W, H, g):
    sky(c, W, H, (0, "#3a1230"), (0.4, "#a8322b"), (0.65, "#ff9a3d"))
    k = min(1, g / 900)
    c.add(c.glow(W * .5, g * .45, g * .6, "#ffc04d", 0.8))
    for x, w, h in ((W * .1, 260, .62), (W * .9, 280, .7)):
        top = g - g * h
        c.add(poly([(x - w, g), (x - 50, top), (x + 50, top), (x + w, g)], "#6a2230", 0), path(f"M{n(x - 50)} {n(top)}h100l10 {n(110 * k)}l-30 {n(-40 * k)}l-16 {n(130 * k)}l-24 {n(-110 * k)}l-26 {n(60 * k)}z", "#ff8a2b", 0))
    rng = random.Random(4)
    for _ in range(26):
        c.add(oval(rng.uniform(0, W), rng.uniform(0, g), rng.uniform(3, 7), rng.uniform(3, 7), "#ffd36b", 0))
    floor(c, W, H, g, "#5a2026", "#30141c", "#7d2a1c", "cracks", 81)


def mine(c, W, H, g):
    sky(c, W, H, (0, "#0f2a38"), (0.5, "#1f5a6b"), (0.75, "#3a6f74"))
    c.add(c.glow(W * .5, g * .7, g * .5, "#ff9a3d", 0.55))
    rng = random.Random(14)
    for i in range(int(W / 80) + 1):
        c.add(poly([(i * 80 - 40, -10), (i * 80 + 50, -10), (i * 80 + 6, g * rng.uniform(.08, .3))], "#0b1f2b", 0))
    for x in (W * .1, W * .84):
        c.add(path(f"M{n(x)} {g}V-10h44V{g}Z", "#4b3425", 0), line(f"M{n(x + 10)} 0V{g}", "#38261b", 6))
    c.add(path(f"M-10 {n(g * .12)}H{W + 10}v46H-10Z", "#5a3f2c", 0))
    for x in (W * .22, W * .76):
        y = g * .12 + 46
        c.add(line(f"M{n(x)} {n(y)}v50", "#2a1c14", 5), c.glow(x, y + 74, 110, "#ffc24a", 0.8), path(f"M{n(x - 16)} {n(y + 50)}h32v44h-32z", "#ffd97a", 5))
    floor(c, W, H, g, "#33444a", "#1a2a32", "#122028", "planks", 91)


def cellar(c, W, H, g):
    sky(c, W, H, (0, "#2b3050"), (0.7, "#5a5f86"))
    for row in range(int(g / 58) + 1):
        for i in range(int(W / 120) + 2):
            c.add(path(f"M{i * 120 - (row % 2) * 60} {row * 58}h112v50h-112z", "#3c4268" if (row * 7 + i * 3) % 5 else "#4a5179", 0))
    c.add(c.glow(W * .5, g * .5, g * .55, "#9ff08a", 0.45))
    k = min(1, g / 700)
    for x in (W * .5,):
        y = g * .16
        c.add(path(f"M-10 {n(y)}H{W + 10}v16H-10Z", "#6b4a33", 0))
        for i, (kind, color) in enumerate((("pan", "#2a2438"), ("ladle", "#8a8fa8"), ("pot", "#37304a"), ("pan", "#37304a"), ("ladle", "#8a8fa8"), ("pot", "#2a2438"))):
            px = W * (.06 + .176 * i)
            tool = {"pan": line("M0 0V60", color, 9) + oval(0, 92, 36, 36, color, 0), "ladle": line("M0 0V80", color, 8) + path("M-22 80h44q-4 30 -22 30t-22 -30z", color, 0), "pot": path("M-36 30h72v50q-36 20 -72 0z", color, 0) + line("M-30 30Q0 -14 30 30", color, 6)}[kind]
            c.add(group(tool, move=(px, y + 14), scale=max(.6, k)))
    floor(c, W, H, g, "#41506a", "#232c45", "#1a2238", "planks", 101)


def hut(c, W, H, g):
    sky(c, W, H, (0, "#1d1238"), (0.5, "#4a2568"), (0.8, "#3b5a5c"))
    c.add(c.glow(W * .5, g * .45, g * .55, "#d66bff", 0.4))
    trunks(c, W, H, g, "#2b1a48", 111, max(5, W // 180), 1)
    rng = random.Random(6)
    for i in range(7):
        x, y = W * (i + .5) / 7 + rng.uniform(-20, 20), g * rng.uniform(.1, .32)
        if 1 < i < 5 and g < 600:
            continue  # The boss fills the middle of the banner.
        c.add(line(f"M{n(x)} -10V{n(y)}", "#140b28", 4))
        c.add(group(oval(0, 0, 17, 19, "#cfc4a8", 0), path("M-9 12h18v14h-18z", "#cfc4a8", 0), oval(-6, 1, 4, 5, "#140b28", 0), oval(6, 1, 4, 5, "#140b28", 0), move=(x, y + 16)) if i % 2 else
              group(path("M0 0q14 22 0 44q-14 -22 0 -44z", "#6b4aa0", 0), move=(x, y)))
    for _ in range(18):
        x, y = rng.uniform(0, W), rng.uniform(g * .3, g)
        c.add(c.glow(x, y, 16, "#d7ff7a", 0.9))
    floor(c, W, H, g, "#3a2f55", "#1e1735", "#150f28", "stones", 121)


SCENES = {f.__name__: f for f in (meadow, swamp, ruins, storm, mountains, forest, sea, volcano, mine, cellar, hut)}
