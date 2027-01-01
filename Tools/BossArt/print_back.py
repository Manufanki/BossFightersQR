"""The back of a printed card: python3 print_back.py

An own drawing in the manner of the game. The QR code is not part of it; CardPdf draws it into the
black diamond. The result is a JPEG for the PDF, so Unity must not turn it into a texture."""
import json
import pathlib
import random
import subprocess
import tempfile

from PIL import Image

from build import HERE

TARGET = HERE.parents[1] / "Assets" / "Resources" / "Print" / "card-back.bytes"
WIDTH, HEIGHT = 630, 880
CX, CY = WIDTH / 2, HEIGHT / 2
GOLD = "url(#gold)"


def diamond(size):
    return f"M{CX} {CY - size}L{CX + size} {CY}L{CX} {CY + size}L{CX - size} {CY}Z"


def frame(edge):
    """The stone slab with its notched corners, a distance from the edge."""
    e, w, h = edge, WIDTH - edge, HEIGHT - edge
    a, b, c = 112, 66, 84
    return (f"M{e + a + 24} {e}H{w - a - 24}L{w - a} {e + 26}V{e + b + 10}L{w - a + 22} {e + b - 14}H{w - 22}L{w} {e + c + 14}"
            f"V{h - c - 14}L{w - 22} {h - b + 14}H{w - a + 22}L{w - a} {h - b - 10}V{h - 26}L{w - a - 24} {h}H{e + a + 24}L{e + a} {h - 26}V{h - b - 10}L{e + a - 22} {h - b + 14}"
            f"H{e + 22}L{e} {h - c - 14}V{e + c + 14}L{e + 22} {e + b - 14}H{e + a - 22}L{e + a} {e + b + 10}V{e + 26}Z")


def corner():
    """Gold plate with a rune, for the upper left corner."""
    return (f'<path d="M-20 -20H330V24H160L122 62Q112 76 92 78H26L-20 188Z" fill="{GOLD}"/>'
            f'<path d="M330 24H160L122 62Q112 76 92 78H26L-20 188" fill="none" stroke="#1d1206" stroke-width="5"/>'
            f'<path d="M0 0H316V8H152L114 50Q106 62 88 64H18L0 104Z" fill="#fff0b0" opacity="0.18"/>'
            f'<path d="M320 24H160L122 62Q112 76 92 78H26L-20 188" fill="none" stroke="#ffe6a0" stroke-width="2.5" transform="translate(-3 -4)"/>'
            f'<path d="M34 62L50 24L82 46L110 20" fill="none" stroke="#5b3a0c" stroke-width="10" stroke-linejoin="bevel"/>'
            f'<path d="M34 62L50 24L82 46L110 20" fill="none" stroke="#ffe08a" stroke-width="4.5" stroke-linejoin="bevel"/>')


def knot(angle):
    """Two woven bands where the gold frame turns."""
    bands = "M-46 32L0 -14L46 32M-32 46L0 14L32 46M-52 22H-16L16 -10M52 22H16L-16 -10"
    return (f'<g transform="rotate({angle} {CX} {CY}) translate({CX} {CY - 205})"><path d="{bands}" fill="none" stroke="#1d1206" stroke-width="15" stroke-linejoin="round"/>'
            f'<path d="{bands}" fill="none" stroke="#c98a24" stroke-width="9" stroke-linejoin="round"/><path d="{bands}" fill="none" stroke="#ffe08a" stroke-width="2.5" transform="translate(-1 -2)"/></g>')


def cracks():
    chance = random.Random(7)
    lines = []
    for _ in range(26):
        x, y = chance.uniform(50, WIDTH - 50), chance.uniform(70, HEIGHT - 70)
        path, dx, dy = f"M{x:.0f} {y:.0f}", chance.uniform(-1, 1), chance.uniform(-1, 1)
        for _ in range(chance.randint(2, 5)):
            x, y = x + dx * 20 + chance.uniform(-9, 9), y + dy * 20 + chance.uniform(-9, 9)
            path += f"L{x:.0f} {y:.0f}"
        lines.append(f'<path d="{path}" stroke="#0c080e" stroke-width="2.4" opacity="0.5"/><path d="{path}" stroke="#b9a5b4" stroke-width="1" opacity="0.4" transform="translate(1.4 1.4)"/>')
    return f'<g fill="none" stroke-linejoin="round">{"".join(lines)}</g>'


def draw():
    corners = "".join(f'<g transform="{place}">{corner()}</g>' for place in
                      ("", f"translate({WIDTH} 0) scale(-1 1)", f"translate(0 {HEIGHT}) scale(1 -1)", f"translate({WIDTH} {HEIGHT}) scale(-1 -1)"))
    drop = f'<path d="M{CX - 34} 14L{CX} 54L{CX + 34} 14Z" fill="{GOLD}" stroke="#1d1206" stroke-width="5"/><path d="M{CX} 18L{CX + 10} 29L{CX} 40L{CX - 10} 29Z" fill="#8a5a16" stroke="#ffe08a" stroke-width="2.5"/>'
    return f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {WIDTH} {HEIGHT}"><defs>
<linearGradient id="gold" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#e9b548"/><stop offset="0.5" stop-color="#b87a1c"/><stop offset="1" stop-color="#7d4e10"/></linearGradient>
<radialGradient id="stone" cx="0.5" cy="0.5" r="0.75"><stop offset="0" stop-color="#574450"/><stop offset="0.6" stop-color="#3a303b"/><stop offset="1" stop-color="#231d28"/></radialGradient>
<filter id="rough" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency="0.011 0.014" numOctaves="5" seed="11"/><feColorMatrix values="0 0 0 0 0.09  0 0 0 0 0.05  0 0 0 0 0.10  1.9 0 0 0 -0.62"/></filter>
<filter id="light" x="0" y="0" width="1" height="1"><feTurbulence type="fractalNoise" baseFrequency="0.008 0.011" numOctaves="4" seed="29"/><feColorMatrix values="0 0 0 0 0.62  0 0 0 0 0.36  0 0 0 0 0.46  0 1.5 0 0 -0.68"/></filter>
<filter id="soft"><feGaussianBlur stdDeviation="9"/></filter>
<clipPath id="slab"><path d="{frame(24)}"/></clipPath></defs>
<rect width="{WIDTH}" height="{HEIGHT}" fill="#0d0b10"/>
<g clip-path="url(#slab)"><rect width="{WIDTH}" height="{HEIGHT}" fill="url(#stone)"/><rect width="{WIDTH}" height="{HEIGHT}" filter="url(#light)"/><rect width="{WIDTH}" height="{HEIGHT}" filter="url(#rough)"/>{cracks()}
<path d="{diamond(268)}" fill="#000" opacity="0.6" filter="url(#soft)"/></g>
<path d="{frame(24)}" fill="none" stroke="#08060a" stroke-width="11"/><path d="{frame(31)}" fill="none" stroke="#8b7787" stroke-width="2" opacity="0.7"/>
{corners}<g>{drop}</g><g transform="translate(0 {HEIGHT}) scale(1 -1)">{drop}</g>
<path d="M{CX} {CY - 262}L{CX + 30} {CY - 206}L{CX + 240} {CY}L{CX + 30} {CY + 206}L{CX} {CY + 262}L{CX - 30} {CY + 206}L{CX - 240} {CY}L{CX - 30} {CY - 206}Z" fill="#17131b" stroke="#050406" stroke-width="6"/>
<path d="M{CX} {CY - 250}L{CX + 25} {CY - 202}L{CX + 229} {CY}L{CX + 25} {CY + 202}L{CX} {CY + 250}L{CX - 25} {CY + 202}L{CX - 229} {CY}L{CX - 25} {CY - 202}Z" fill="none" stroke="#5d5062" stroke-width="2"/>
<path d="{diamond(214)}" fill="#000" stroke="#1d1206" stroke-width="15"/><path d="{diamond(214)}" fill="none" stroke="#c98a24" stroke-width="9"/><path d="{diamond(211)}" fill="none" stroke="#ffe08a" stroke-width="2"/>
{knot(0)}{knot(90)}{knot(180)}{knot(270)}
<path d="{diamond(198)}" fill="#000"/></svg>
'''


if __name__ == "__main__":
    svg = HERE / "svg" / "print-back.svg"
    svg.write_text(draw(), encoding="utf-8")
    with tempfile.TemporaryDirectory() as folder:
        png = pathlib.Path(folder) / "back.png"
        subprocess.run(["node", str(HERE / "render.js")], input=json.dumps([[str(svg), str(png), 1260, 1760]]), text=True, check=True)
        TARGET.parent.mkdir(exist_ok=True)
        Image.open(png).convert("RGB").save(TARGET, "JPEG", quality=90, optimize=True)
