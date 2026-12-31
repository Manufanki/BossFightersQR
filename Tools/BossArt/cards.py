"""Writes the pictures of the cards: python3 cards.py [part of a name ...]

svg/cards/<deck>-<card>.svg and Assets/UI/Cards/<deck>-<card>.png. The app adds frame, name, symbols and text itself.
"""
import json
import subprocess
import sys

from build import HERE
from card_figures import CARDS
from card_shapes import backdrop
from shapes import Canvas

CARD_ART = HERE.parents[1] / "Assets" / "UI" / "Cards"


def picture(name):
    tint, figure = CARDS[name]
    canvas = Canvas("k")
    backdrop(canvas, tint, name)
    figure(canvas)
    # The symbols of the card cover the left side, so the motif sits right of the middle.
    return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 400 300"><title>{name}</title>'
            f'<defs>{"".join(canvas.defs)}</defs>{"".join(canvas.parts)}</svg>\n')


def main(filters):
    (HERE / "svg" / "cards").mkdir(parents=True, exist_ok=True)
    CARD_ART.mkdir(parents=True, exist_ok=True)
    jobs = []
    for name in CARDS:
        if filters and not any(part in name for part in filters):
            continue
        svg = HERE / "svg" / "cards" / f"{name}.svg"
        svg.write_text(picture(name), encoding="utf-8")
        jobs.append([str(svg), str(CARD_ART / f"{name}.png"), 384, 288])
    subprocess.run(["node", str(HERE / "render.js")], input=json.dumps(jobs), text=True, check=True)


if __name__ == "__main__":
    main(sys.argv[1:])
