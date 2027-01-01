"""Menu pictures made of finished figures and monsters from the kit: python3 menu_cards.py

quick-game.png         three monsters in the dark, nobody knows yet which one comes
campaign-standard.png  three of the ten bosses
editor-boss.png        another sketch on the sheet of the boss editor
"""
import json
import pathlib
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps

from build import ART

HERE = pathlib.Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / "monsters"))
# Both folders have a build.py, the monsters need their own.
del sys.modules["build"]
import build as kit_build  # noqa: E402
import compose  # noqa: E402

TEMP = pathlib.Path("/tmp/monsters")
SHEET = (227, 197, 146)


def draw_monster(name, pick, colors=("#7c8698", "#e3bd4d", "#ffcf3d"), height=900):
    """A monster of the kit without background, cut to its size."""
    TEMP.mkdir(exist_ok=True)
    pick = {"arm2": pick["arm"], **pick}
    defs, shapes, look = compose.monster(pick, colors)
    defs, shapes = (kit_build.colored(text, look) for text in (defs, shapes))
    svg, png = TEMP / f"{name}.svg", TEMP / f"{name}.png"
    svg.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-500 -250 1000 1000"><defs>{defs}</defs>{shapes}</svg>')
    subprocess.run(["node", str(HERE / "render.js")], input=json.dumps([[str(svg), str(png), height, height]]), text=True, check=True)
    image = Image.open(png).convert("RGBA")
    return image.crop(image.getbbox())


def fit(figure, height):
    return figure.resize((round(figure.width * height / figure.height), height), Image.LANCZOS)


def put(card, figure, center, top):
    layer = Image.new("RGBA", card.size)
    layer.paste(figure, (center - figure.width // 2, top))
    card.alpha_composite(layer)


def quick_game():
    card = Image.open(ART / "backdrop-voodoo-wide.png").convert("RGBA").resize((1000, 400)).filter(ImageFilter.GaussianBlur(3))
    shadows = [
        ({"body": "furry", "leg": "claw", "head": "wolf", "eyes": "glowing", "mouth": "fangs", "arm": "clawup", "ears": "pointed"}, 190, 420, 50),
        ({"body": "slim", "leg": "goat", "head": "insect", "eyes": "glowing", "mouth": "mandibles", "arm": "blade", "top": "antennae"}, 810, 420, 40),
        ({"body": "brute", "leg": "stump", "head": "dragon", "eyes": "glowing", "mouth": "roar", "arm": "flex", "top": "bullhorns", "back": "batwings"}, 500, 560, 10),
    ]
    for index, (pick, center, height, top) in enumerate(shadows):
        figure = fit(draw_monster(f"quick{index}", pick), height)
        dark = Image.new("RGBA", figure.size, (26, 14, 40, 255))
        dark.putalpha(figure.getchannel("A"))
        glow = Image.new("RGBA", (figure.width + 80, figure.height + 80), (186, 120, 255, 0))
        glow.paste(Image.new("RGBA", figure.size, (186, 120, 255, 255)), (40, 40), figure.getchannel("A"))
        put(card, glow.filter(ImageFilter.GaussianBlur(14)), center, top - 40)
        put(card, dark, center, top)
    font = ImageFont.truetype(str(ART.parent / "Fonts" / "Baloo2-ExtraBold.ttf"), 250)
    mark = Image.new("RGBA", card.size)
    ImageDraw.Draw(mark).text((500, 232), "?", font=font, anchor="mm", fill=(255, 207, 61), stroke_width=12, stroke_fill=(35, 19, 15))
    halo = Image.new("RGBA", card.size, (255, 190, 60, 255))
    halo.putalpha(mark.getchannel("A").filter(ImageFilter.GaussianBlur(22)).point(lambda alpha: alpha * 3 // 5))
    card.alpha_composite(halo)
    card.alpha_composite(mark)
    card.convert("RGB").save(ART / "quick-game.png", optimize=True)


def campaign_standard():
    card = Image.open(ART / "backdrop-giant-wide.png").convert("RGBA").resize((1000, 400))
    for name, height, center, top in (("voodoo", 420, 190, 0), ("ogre", 350, 810, 70), ("dragon", 390, 495, 14)):
        figure = Image.open(ART / f"figure-{name}-wide.png").convert("RGBA")
        put(card, fit(figure.crop(figure.getbbox()), height), center, top)
    card.convert("RGB").save(ART / "campaign-standard.png", optimize=True)


def editor_boss():
    card = Image.open(ART / "editor-boss.png").convert("RGBA")
    draw = ImageDraw.Draw(card)
    draw.rectangle((385, 72, 690, 290), fill=SHEET)
    draw.rectangle((328, 270, 690, 380), fill=SHEET)
    figure = fit(draw_monster("sketch", {"body": "pear", "leg": "claw", "head": "jaw", "eyes": "stalk", "mouth": "grin", "arm": "clawup", "tail": "dragon", "pattern": "spots", "top": "spikes"}), 300)
    sepia = ImageOps.colorize(ImageOps.grayscale(figure.convert("RGB")), (70, 48, 34), (250, 228, 180), (196, 156, 100)).convert("RGBA")
    sepia.putalpha(figure.getchannel("A"))
    put(card, sepia.rotate(3, Image.BICUBIC, expand=True), 505, 64)
    card.convert("RGB").save(ART / "editor-boss.png", optimize=True)


if __name__ == "__main__":
    quick_game()
    campaign_standard()
    editor_boss()
