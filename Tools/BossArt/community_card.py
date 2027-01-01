"""The card of the players' bosses in the menu, put together from finished figures: python3 community_card.py"""
from PIL import Image

from build import ART

CAST = [("prince", 0.62, 165, 30), ("magma", 0.62, 835, 30), ("giant", 0.86, 500, 0)]

if __name__ == "__main__":
    card = Image.open(ART / "backdrop-dragon-wide.png").convert("RGBA")
    for name, scale, center, drop in CAST:
        figure = Image.open(ART / f"figure-{name}-wide.png").convert("RGBA")
        figure = figure.crop(figure.getbbox())
        figure = figure.resize((round(figure.width * scale), round(figure.height * scale)), Image.LANCZOS)
        card.alpha_composite(figure, (max(0, min(card.width - figure.width, center - figure.width // 2)), max(0, card.height - figure.height + drop)),
                             (0, 0, figure.width, min(figure.height, card.height)) if figure.height > card.height else (0, 0))
    card.convert("RGB").save(ART / "community.png", optimize=True)
