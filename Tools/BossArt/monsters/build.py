"""Baut die Körperteile: python3 build.py, oder python3 build.py sheet [art ...]

svg/monster/<art>-<name>.svg               jedes Teil einzeln, in Beispielfarben
Assets/Resources/Monsters/parts.bytes      alle Teile für das Spiel
"sheet" schreibt nur Übersichten nach /tmp/monsters.
"""
import json
import pathlib
import struct
import sys

from kit import *
import bodies, faces, heads, limbs  # noqa: F401,E401

HERE = pathlib.Path(__file__).resolve().parent
LOOK = {SKIN: "#6bb35a", SKIN_D: "#438a45", SKIN_L: "#96d67c", TWO: "#e9c46a", TWO_D: "#c2923f", TWO_L: "#ffe39a", GLOW: "#f2603c", GLOW_D: "#b53a2b", GLOW_L: "#ffb07a"}


def colored(svg, look=LOOK):
    for role in sorted(ROLES, key=len, reverse=True):
        svg = svg.replace(role, look[role])
    return svg


def draw(kind, name):
    shapes, meta = PARTS[kind][name]
    sheet = Sheet(f"{kind}{name}")
    shapes(sheet)
    return sheet, meta


def contact(kind, path_, box, columns=8, size=170):
    x1, y1, x2, y2 = box
    names = list(PARTS[kind])
    rows = -(-len(names) // columns)
    w, h = x2 - x1, y2 - y1
    out, defs = [], []
    for i, name in enumerate(names):
        s, _ = draw(kind, name)
        defs += s.defs
        out.append(group(*s.behind, *s.parts, *s.top, move=(i % columns * w - x1, i // columns * h - y1)) + f'<text x="{i % columns * w + 8}" y="{i // columns * h + 24}" font-size="22">{name}</text>')
    pathlib.Path(path_).write_text(colored(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {columns * w} {rows * h}" width="{columns * size}" height="{rows * size * h // w}"><rect width="100%" height="100%" fill="#8fb3c4"/><defs>{"".join(defs)}</defs>{"".join(out)}</svg>'))
    return columns * size, rows * size * h // w


KINDS = ["body", "pattern", "head", "eyes", "mouth", "ears", "top", "arm", "leg", "back", "tail"]


def numbers():
    """Saved monsters name their parts by number, so a number never changes and is never used again."""
    file = HERE / "numbers.json"
    known = json.loads(file.read_text()) if file.exists() else {}
    for kind in KINDS:
        own = known.setdefault(kind, {})
        for name in PARTS[kind]:
            own.setdefault(name, max(own.values(), default=0) + 1)
    file.write_text(json.dumps(known, indent=1) + "\n")
    return known


def export():
    from mesh import Mesh, convert
    known = numbers()
    svg = HERE.parent / "svg" / "monster"
    svg.mkdir(exist_ok=True)
    drawn = {kind: {name: draw(kind, name) for name in PARTS[kind]} for kind in KINDS}
    chunks, count = [], 0
    for k, kind in enumerate(KINDS):
        for name, (s, meta) in drawn[kind].items():
            count += 1
            (svg / f"{kind}-{name}.svg").write_text(colored(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-450 -350 900 700"><defs>{"".join(s.defs)}</defs>{"".join([*s.behind, *s.parts, *s.top])}</svg>\n'))
            if kind == "body":
                values = [meta["neck"], *meta["arm"], meta["leg"], meta["back"]]
            elif kind == "head":
                values = [*meta["eyes"], *meta["mouth"], *meta["top"], *meta["ear"]]
            elif kind == "leg":
                values = [meta["height"]]
            else:
                values = []
            if kind == "pattern":
                # One for each body: cut to its shape, with its outline on top.
                meshes = [(known["body"][b], convert([*s.parts, line(o.outline, INK, 7)], s.defs, o.outline)) for b, (o, _) in drawn["body"].items() if o.outline]
            else:
                meshes = [(i, convert(shapes, s.defs)) for i, shapes in enumerate((s.behind, s.parts, s.top)) if shapes]
            text = name.encode()
            chunks.append(struct.pack("<BBB", k, known[kind][name], len(text)) + text + struct.pack("<BB", meta.get("single", False), len(values)) + struct.pack(f"<{len(values)}f", *values)
                          + struct.pack("<B", len(meshes)) + b"".join(struct.pack("<B", slot) + m.write() for slot, m in meshes))
    fixed = b"".join(bytes.fromhex(c[1:]) for c in Mesh.fixed)
    target = HERE.parents[2] / "Assets" / "Resources" / "Monsters" / "parts.bytes"
    target.parent.mkdir(exist_ok=True)
    target.write_bytes(struct.pack("<BB", 1, len(Mesh.fixed)) + fixed + struct.pack("<H", count) + b"".join(chunks))
    print(count, "Teile,", target.stat().st_size // 1024, "KB,", {kind: len(PARTS[kind]) for kind in KINDS})


if __name__ == "__main__":
    if sys.argv[1:2] != ["sheet"]:
        export()
        sys.exit()
    import subprocess
    boxes = {"head": (-170, -270, 170, 60), "eyes": (-110, -160, 110, 70), "mouth": (-110, -70, 110, 140), "ears": (-60, -150, 130, 120), "top": (-150, -180, 150, 190), "body": (-230, -340, 230, 40),
             "pattern": (-230, -340, 230, 40), "arm": (-70, -220, 260, 260), "leg": (-260, -60, 260, 240), "back": (-420, -330, 420, 260), "tail": (-60, -260, 330, 120)}
    wanted = sys.argv[2:] or list(PARTS)
    pathlib.Path("/tmp/monsters").mkdir(exist_ok=True)
    jobs = []
    for kind in wanted:
        w, h = contact(kind, f"/tmp/monsters/{kind}.svg", boxes[kind])
        jobs.append([f"/tmp/monsters/{kind}.svg", f"/tmp/monsters/{kind}.png", w, h])
    subprocess.run(["node", str(HERE.parent / "render.js")], input=json.dumps(jobs), text=True, check=True)
