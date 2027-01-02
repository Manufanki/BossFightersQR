"""The card library in the menu: a shelf of cards, some of them switched on: python3 library_card.py"""
from PIL import Image, ImageFilter

from build import ART
from card_editor_card import draw_card

MELEE, RANGED, MAGIC, SHIELD = (158, 30, 44), (196, 106, 18), (26, 90, 170), (88, 100, 116)
SHELVES = [
    (-62, [("loot-hypernova", MAGIC, True), ("loot-lava-axt", MELEE, True), ("loot-astralschild", SHIELD, False), ("loot-pyro-falle", SHIELD, True), ("loot-kettenblitz", MAGIC, True)]),
    (166, [("loot-astralschild", SHIELD, True), ("loot-kettenblitz", MAGIC, False), ("loot-hypernova", MAGIC, True), ("loot-lava-axt", MELEE, True), ("loot-pyro-falle", SHIELD, False)]),
]
WIDTH, HEIGHT, GAP = 158, 209, 26

if __name__ == "__main__":
    image = Image.open(ART / "editor-boss.png").convert("RGBA").resize((1000, 400)).filter(ImageFilter.GaussianBlur(26))
    image = Image.blend(image, Image.new("RGBA", image.size, (24, 34, 30, 255)), 0.55)
    check = Image.open(ART / "card-check.png").convert("RGBA").resize((58, 58), Image.LANCZOS)
    for top, cards in SHELVES:
        left = (1000 - len(cards) * WIDTH - (len(cards) - 1) * GAP) // 2
        for i, (name, color, is_on) in enumerate(cards):
            card = draw_card(name, color).resize((WIDTH, HEIGHT), Image.LANCZOS)
            place = (left + i * (WIDTH + GAP), top)
            shadow = Image.new("RGBA", image.size)
            shadow.paste((0, 0, 0, 170), (place[0] + 5, place[1] + 8, place[0] + WIDTH + 5, place[1] + HEIGHT + 8))
            image.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(7)))
            if not is_on:
                card.putalpha(card.getchannel("A").point(lambda alpha: alpha * 2 // 5))
            layer = Image.new("RGBA", image.size)
            layer.paste(card, place)
            image.alpha_composite(layer)
            if is_on:
                layer = Image.new("RGBA", image.size)
                layer.paste(check, (place[0] + WIDTH - 44, place[1] + HEIGHT - 62))
                image.alpha_composite(layer)
    image.convert("RGB").save(ART / "card-library.png", optimize=True)
