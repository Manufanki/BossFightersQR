"""The plain white symbols of the boss editor: python3 editor_icons.py"""
import json
import subprocess

from build import ART, HERE

STROKE = 'fill="none" stroke="#f0ece2" stroke-width="13" stroke-linecap="round" stroke-linejoin="round"'
ICONS = {
    "undo": f'<path d="M36 22L14 44L36 66M16 44H58A22 22 0 0 1 58 88H34" {STROKE}/>',
    "redo": f'<path d="M64 22L86 44L64 66M84 44H42A22 22 0 0 0 42 88H66" {STROKE}/>',
    "play": '<path d="M28 16L82 50L28 84Z" fill="#f0ece2" stroke="#f0ece2" stroke-width="10" stroke-linejoin="round"/>',
    "eye": f'<path d="M8 50Q50 4 92 50Q50 96 8 50Z" {STROKE}/><circle cx="50" cy="50" r="13" fill="#f0ece2"/>',
    "copy": f'<path d="M36 34H84V88H36ZM62 14H16V64" {STROKE}/>',
    "up": f'<path d="M50 86V18M22 44L50 16L78 44" {STROKE}/>',
    "down": f'<path d="M24 38L50 64L76 38" {STROKE}/>',
    "close": f'<path d="M24 24L76 76M76 24L24 76" {STROKE}/>',
}

if __name__ == "__main__":
    jobs = []
    for name, shape in ICONS.items():
        svg = HERE / "svg" / f"icon-{name}.svg"
        svg.write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100" width="100" height="100"><title>{name}</title>{shape}</svg>\n')
        jobs.append([str(svg), str(ART / f"icon-{name}.png"), 96, 96])
    subprocess.run(["node", str(HERE / "render.js")], input=json.dumps(jobs), text=True, check=True)
