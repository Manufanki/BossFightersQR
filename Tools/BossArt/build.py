"""Writes the boss pictures: python3 build.py [name ...]

svg/<boss>.svg         the figure alone, without a background
svg/<boss>-fight.svg   upright picture for the fight
svg/<boss>-banner.svg  wide picture for the boss list
svg/<boss>-backdrop.svg  the scene without the boss, behind the boss information
svg/<boss>-wide.svg    the same for the wide picture
svg/<boss>-figure.svg, svg/<boss>-figure-wide.svg
                       the boss exactly where the fight picture and the banner have it, without
                       the scene. A defeated boss falls out of the picture with them.
All but the first are also rendered to Assets/UI/Art as PNG (needs node with playwright).
"""
import json
import pathlib
import subprocess
import sys

from bosses import BOSSES
from scenes import SCENES
from shapes import Canvas, group, oval

HERE = pathlib.Path(__file__).resolve().parent
ART = HERE.parents[1] / "Assets" / "UI" / "Art"
GROUND = 1020


def document(width, height, canvas, title, top=0):
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 {top} {width} {height - top}" width="{width}" height="{height - top}"><title>{title}</title>'
            f'<defs>{"".join(canvas.defs)}</defs>{"".join(canvas.parts)}</svg>\n')


def draw(prefix, figure):
    canvas = Canvas(prefix)
    figure(canvas)
    return canvas


def backdrop(title, scene, width, height, ground):
    canvas = Canvas("s")
    SCENES[scene](canvas, width, height, ground)
    return document(width, height, canvas, title)


def compose(title, figure, scene, width, height, ground, x, y, scale):
    """Without a scene, the background stays transparent."""
    back, boss = Canvas("s"), draw("b", figure)
    if scene:
        SCENES[scene](back, width, height, ground)
    back.add(oval(x + 400 * scale, y + 700 * scale, 330 * scale, 26 * scale, "#000000", 0).replace("/>", ' opacity="0.3"/>'))
    back.add(group(*boss.parts, move=(x, y), scale=scale))
    back.defs += boss.defs
    return document(width, height, back, title)


def main(names):
    (HERE / "svg").mkdir(exist_ok=True)
    jobs = []
    for name, title, figure, scene, (cx, cy, scale) in BOSSES:
        if names and name not in names:
            continue
        upright = (800, 1600, GROUND, 20, GROUND - 660, 0.95)
        wide = (1000, 400, 372, 500 - cx * scale, 222 - cy * scale, scale)
        pictures = {
            name: document(800, 730, draw("b", figure), title, top=-150),
            f"{name}-fight": compose(title, figure, scene, *upright),
            f"{name}-banner": compose(title, figure, scene, *wide),
            f"{name}-backdrop": backdrop(title, scene, 800, 1600, GROUND),
            f"{name}-wide": backdrop(title, scene, 1000, 400, 372),
            f"{name}-figure": compose(title, figure, None, *upright),
            f"{name}-figure-wide": compose(title, figure, None, *wide),
        }
        for file, svg in pictures.items():
            (HERE / "svg" / f"{file}.svg").write_text(svg, encoding="utf-8")
        jobs += [[str(HERE / "svg" / f"{name}-fight.svg"), str(ART / f"fight-{name}.png"), 800, 1600],
                 [str(HERE / "svg" / f"{name}-banner.svg"), str(ART / f"boss-{name}.png"), 1000, 400],
                 [str(HERE / "svg" / f"{name}-backdrop.svg"), str(ART / f"backdrop-{name}.png"), 480, 960],
                 [str(HERE / "svg" / f"{name}-wide.svg"), str(ART / f"backdrop-{name}-wide.png"), 1000, 400],
                 [str(HERE / "svg" / f"{name}-figure.svg"), str(ART / f"figure-{name}.png"), 800, 1600],
                 [str(HERE / "svg" / f"{name}-figure-wide.svg"), str(ART / f"figure-{name}-wide.png"), 1000, 400]]
    subprocess.run(["node", str(HERE / "render.js")], input=json.dumps(jobs), text=True, check=True)


if __name__ == "__main__":
    main(sys.argv[1:])
