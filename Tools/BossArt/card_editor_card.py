"""The card editor in the menu: three finished cards like a hand, python3 card_editor_card.py"""
from PIL import Image, ImageDraw, ImageFilter

from build import ART

CARDS = [("loot-hypernova", (26, 90, 170), 13, 330), ("loot-lava-axt", (158, 30, 44), 0, 500), ("loot-astralschild", (88, 100, 116), -13, 670)]
SIZE = (250, 330)


def draw_card(name, color):
    card = Image.new("RGBA", SIZE)
    draw = ImageDraw.Draw(card)
    draw.rounded_rectangle((0, 0, SIZE[0] - 1, SIZE[1] - 1), 20, fill=(24, 18, 16))
    draw.rounded_rectangle((8, 8, SIZE[0] - 9, SIZE[1] - 9), 14, fill=(238, 226, 200))
    draw.rounded_rectangle((8, 8, SIZE[0] - 9, 60), 14, fill=color)
    picture = Image.open(ART.parent / "Cards" / f"{name}.png").convert("RGB")
    width = SIZE[0] - 16
    card.paste(picture.resize((width, round(picture.height * width / picture.width)), Image.LANCZOS), (8, 48))
    for line, length in enumerate((190, 160, 120)):
        top = 246 + line * 22
        draw.rounded_rectangle(((SIZE[0] - length) // 2, top, (SIZE[0] + length) // 2, top + 9), 4, fill=(150, 134, 112))
    return card


if __name__ == "__main__":
    image = Image.open(ART / "editor-boss.png").convert("RGBA").resize((1000, 400)).filter(ImageFilter.GaussianBlur(26))
    image = Image.blend(image, Image.new("RGBA", image.size, (30, 24, 40, 255)), 0.45)
    for name, color, angle, center in (CARDS[0], CARDS[2], CARDS[1]):
        card = draw_card(name, color).rotate(angle, Image.BICUBIC, expand=True)
        shadow = Image.new("RGBA", card.size, (0, 0, 0, 0))
        shadow.putalpha(card.getchannel("A").point(lambda alpha: alpha * 3 // 5))
        place = (center - card.width // 2, 40 + abs(angle))
        layer = Image.new("RGBA", image.size)
        layer.paste(shadow, (place[0] + 6, place[1] + 10))
        image.alpha_composite(layer.filter(ImageFilter.GaussianBlur(8)))
        image.alpha_composite(card, place)
    image.convert("RGB").save(ART / "editor-card.png", optimize=True)
