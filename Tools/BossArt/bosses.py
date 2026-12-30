"""The bosses. Every figure stands on y = 700 in a box of 800 x 700."""
import math

from shapes import *


def puppet(c):
    wood, dark, straw = "#a8713f", "#7a4d2a", "#e3b653"
    # Post, spring and barrel
    c.add(path("M372 470h56v200h-56z", wood), line("M388 500v150M410 490v160", dark, 4))
    c.add(c.shaded("M268 590C262 630 264 670 276 704H524C536 670 538 630 532 590Z", "#8b5a30",
                   path("M330 580h40v130h-40zM430 580h40v130h-40z", "#75491f", 0), path("M250 612h300v18H250zM250 668h300v18H250z", "#8f949c", 5)))
    # Arms: a beam with a wooden sword and a spiked shield
    c.add(path("M120 322L690 300L692 344L124 366Z", wood), line("M150 345L660 324", dark, 4))
    c.add(group(path("M-18 40V-190L0 -226L18 -190V40Z", "#b98a5a"), line("M0 30V-180", dark, 4), path("M-46 30h92v22h-92z", dark), path("M-12 52h24v62h-24z", wood), move=(150, 330), turn=-10))
    c.add(group(c.shaded("M-74 -84Q0 -108 74 -84V10Q66 84 0 116Q-66 84 -74 10Z", wood, path("M-30 -110h60v230h-60z", "#bd854d", 0), line("M-30 -110V120M30 -110V120", dark, 5)),
                oval(0, -4, 24, 24, "#8f949c"), *[oval(x, y, 6, 6, "#d7dbe0", 3) for x, y in ((-54, -66), (54, -66), (-48, 34), (48, 34))], move=(662, 334), turn=8))
    for x, s in ((225, 1), (575, -1)):
        c.add(*[line(f"M{x} {316 + k * 10}L{x - s * (52 + k % 2 * 16)} {298 + k * 17}", straw, 7) for k in range(5)], path(f"M{x - 13} 296h26v66h-26z", "#c9a15f"))
    # Sack body with a target
    for k in range(9):
        c.add(line(f"M{310 + k * 22} 520L{292 + k * 27} {578 + k % 3 * 10}", straw, 9))
    c.add(c.shaded("M278 270C250 350 254 470 292 536C350 560 450 560 508 536C546 470 550 350 522 270C470 246 330 246 278 270Z", "#cda56a",
                   path("M470 240C520 340 510 470 450 560H560V240Z", "#b0874f", 0)))
    c.add(oval(400, 396, 82, 82, "#f3ead6"), oval(400, 396, 55, 55, "#c8402f", 5), oval(400, 396, 27, 27, "#f3ead6", 5), oval(400, 396, 9, 9, "#c8402f", 0))
    c.add(line("M392 392L470 300", "#5f3a1c", 8), path("M462 288l26-22 10 30-26 22z", "#d9534a", 4))
    c.add(line("M300 480l34 18M302 500l34-16M470 500l32-16M474 482l30 20", INK, 5))
    # Head
    for k in range(7):
        c.add(line(f"M{330 + k * 24} 246L{318 + k * 28} {282 + k % 2 * 14}", straw, 9))
    c.add(c.shaded("M292 150C286 220 320 270 400 272C480 270 514 220 508 150C480 96 320 96 292 150Z", "#8d6aa8",
                   path("M460 90C500 160 480 240 430 280H530V90Z", "#74528f", 0)))
    c.add(oval(352, 178, 27, 27, "#fff3da"), oval(357, 181, 9, 9, INK, 0), path("M424 156l52 44M476 156l-52 44", "none", 9))
    c.add(path("M330 224Q400 262 470 220Q400 240 330 224Z", "#3b1230", 5), *[line(f"M{x} {y - 10}v24", INK, 5) for x, y in ((352, 232), (376, 238), (400, 240), (424, 238), (448, 232))])
    c.add(path("M236 142C270 84 306 70 326 30Q400 -6 474 30C494 70 530 84 564 142C500 116 300 116 236 142Z", "#4b3a5c"),
          line("M286 112Q400 80 514 112", "#e3b653", 8), path("M400 40l12 22 25 3-18 18 4 25-23-12-23 12 4-25-18-18 25-3z", "#e3b653", 4))


def prince(c):
    skin, dark, light = "#2f8296", "#205f74", "#4aa6b3"
    for side in (0, 1):
        spikes = [poly([(x - 20, y), (x + 20, y - 8), (tx, ty)], "#d9d3a4", 6) for x, y, tx, ty in
                  ((132, 420, 60, 372), (146, 350, 78, 286), (180, 286, 122, 208), (226, 232, 190, 142), (300, 184, 292, 98), (118, 500, 42, 470))]
        c.add(flip(*spikes) if side else "".join(spikes))
    c.add(both(path("M196 560C90 540 40 640 70 700H270Z", dark)))
    body = "M124 690C56 500 96 300 236 214C320 164 480 164 564 214C704 300 744 500 676 690Z"
    c.add(c.shaded(body, skin, path("M560 180C700 300 700 560 600 720H800V180Z", dark, 0), path("M40 690C20 480 90 300 250 200L230 260C130 340 90 520 160 700Z", light, 0),
                   *[oval(x, y, r, r * 0.8, dark, 0) for x, y, r in ((172, 420, 17), (206, 350, 11), (150, 500, 12), (626, 400, 16), (590, 330, 10), (650, 490, 13), (400, 200, 12), (356, 212, 7))]))
    # Pale throat with spots
    c.add(c.shaded("M186 330C176 540 270 680 400 684C530 680 624 540 614 330C560 450 240 450 186 330Z", "#dfe2c4",
                   path("M614 330C620 540 520 690 380 690H700V330Z", "#c3c9a6", 0), *[oval(x, y, r, r * 0.85, "#8e4fa3", 0) for x, y, r in
                   ((236, 480, 13), (262, 540, 9), (560, 470, 14), (536, 530, 9), (520, 590, 13), (300, 610, 12), (440, 640, 8), (578, 420, 7), (214, 430, 7))]))
    # Mouth and tongue
    c.add(c.shaded("M176 318C240 262 560 262 624 318C610 420 520 456 400 456C280 456 190 420 176 318Z", "#43103c", oval(400, 470, 170, 70, "#6b1c56", 0)))
    c.add(teeth(206, 594, 296, 13, 24, w=4, bend=-16))
    tongue = [(404, 372), (414, 450), (398, 540), (330, 604), (236, 598), (204, 540), (232, 500)]
    c.add(c.shaded(taper(tongue, 128, 26, 0.8), "#a855c0", line("M" + "L".join(f"{n(x + 12)} {n(y + 8)}" for x, y in curve(tongue)[4:]), "#863a9e", 22),
                   *[oval(x, y, 9, 7, "#cf8be0", 0) for x, y in ((372, 420), (376, 480), (352, 540), (300, 578), (250, 576))]))
    # Eyes
    c.add(both(c.shaded("M224 238C210 150 290 118 334 164C358 196 350 232 336 252Z", skin, path("M210 250C250 200 300 190 350 230V270H210Z", dark, 0)),
               oval(286, 190, 33, 30, "#f6d94c"), oval(291, 192, 21, 9, INK, 0), path("M242 168Q290 146 334 182L330 196Q288 172 244 186Z", dark, 5)))
    c.add(oval(376, 262, 6, 4, INK, 0), oval(424, 262, 6, 4, INK, 0))
    # A crown that no longer fits
    c.add(group(path("M-66 24L-76 -44L-38 -14L0 -66L38 -14L76 -44L66 24Q0 42 -66 24Z", "#f0b93a"), path("M-66 24Q0 42 66 24L64 6Q0 22 -64 6Z", "#c98c22", 4),
                oval(0, -8, 9, 12, "#d8414f", 4), *[oval(x, y, 7, 7, "#fff0b8", 4) for x, y in ((-76, -46), (0, -68), (76, -46))], move=(408, 150), turn=9))
    # Arms with claws
    arm = c.shaded("M116 420C46 470 40 600 96 664C130 690 196 690 214 650C236 590 226 470 190 420C170 400 136 402 116 420Z", skin,
                   path("M180 400C220 500 200 620 150 700H260V400Z", dark, 0), oval(98, 520, 14, 11, dark, 0), oval(122, 580, 9, 7, dark, 0))
    c.add(both(arm, *[path(f"M{x} {y}q-10 38 {t} 58q26 -14 28 -54z", "#f3ead0", 5) for x, y, t in ((74, 640, -10), (114, 654, -2), (156, 652, 6))]))


def huntress(c):
    skin, dark, glow, robe = "#7fe3d2", "#3fa9a4", "#8ff5e4", "#7c1f3f"
    c.add(c.glow(400, 330, 390, "#46d7c8", 0.5))
    # Chain with a hooked blade
    chain = curve([(560, 330), (660, 380), (716, 480), (660, 580), (560, 610)], 5)
    for i, (x, y) in enumerate(chain):
        c.add(oval(x, y, 15, 9, "none", 6, turn=(i % 2) * 90, ink="#5c5a72"))
    # Tattered robe
    for points, a, b in (([(330, 430), (270, 540), (190, 610), (120, 690)], 110, 6), ([(470, 430), (540, 540), (600, 620), (690, 690)], 110, 6),
                         ([(360, 440), (330, 560), (290, 640), (250, 710)], 120, 8), ([(440, 440), (480, 560), (500, 640), (560, 706)], 120, 8), ([(400, 440), (410, 560), (390, 650), (420, 716)], 150, 10)):
        c.add(c.shaded(taper(points, a, b, 1.1), robe, line("M" + "L".join(f"{n(x + 14)} {n(y)}" for x, y in curve(points)), "#5b1431", 26)))
    # Hair like a flame
    for points, a in (([(360, 130), (300, 90), (270, 20), (310, -40)], 70), ([(440, 130), (510, 90), (540, 30), (500, -20)], 70), ([(380, 110), (360, 30), (400, -50), (380, -96)], 80),
                      ([(420, 110), (450, 30), (440, -20), (470, -66)], 70), ([(340, 170), (270, 170), (230, 110), (236, 60)], 56), ([(460, 170), (530, 170), (580, 120), (570, 70)], 56)):
        c.add(path(taper(points, a, 4, 0.9), "#58d3cb"))
    for points in ([(370, 120), (330, 70), (322, 20)], [(430, 120), (480, 70), (494, 30)], [(396, 110), (392, 30), (396, -30)]):
        c.add(path(taper(points, 34, 3), "#b9fff2", 0))
    # Arms
    c.add(path(taper([(316, 306), (246, 322), (190, 280), (150, 190)], 58, 34), skin), path(taper([(484, 306), (556, 330), (598, 292), (612, 230)], 56, 34), skin))
    for x, y, t in ((148, 186, -18), (612, 226, 14)):
        c.add(group(oval(0, 0, 31, 34, skin), *[path(taper([(a, -16), (a * 1.7, -54), (a * 1.8 + b, -92)], 19, 3), glow, 5) for a, b in ((-22, 14), (-7, 6), (9, -4), (24, -14))], move=(x, y), turn=t))
    c.add(line("M156 250l46 -16M164 278l46 -14M178 306l42 -22M584 296l42 8M578 322l44 6", "#46233f", 9))
    # Armour
    c.add(c.shaded("M296 262C330 240 470 240 504 262C512 330 490 390 474 440C440 462 360 462 326 440C310 390 288 330 296 262Z", "#8f2745",
                   path("M430 230C470 320 450 420 420 470H540V230Z", "#6b1834", 0), line("M400 250V460M330 330Q400 372 470 330M326 382Q400 420 474 382", "#4d1026", 6)))
    c.add(path("M318 432Q400 466 482 432L488 462Q400 498 312 462Z", "#4a3040"), oval(400, 466, 23, 21, "#d7c9a4"), oval(392, 463, 5, 6, INK, 0), oval(408, 463, 5, 6, INK, 0), line("M394 476h12", INK, 4))
    c.add(both(path("M322 262C290 226 236 236 218 288C250 276 290 296 312 318Z", "#5a1a36"), path("M232 262L190 214L262 240Z", "#d7c9a4", 5), path("M276 240L262 184L310 238Z", "#d7c9a4", 5)))
    # Head
    c.add(path("M374 220h52v40q-26 18 -52 0z", dark))
    c.add(c.shaded("M326 140C320 206 356 252 400 258C444 252 480 206 474 140C450 84 350 84 326 140Z", skin, path("M446 80C470 160 450 230 400 270H500V80Z", dark, 0)))
    c.add(both(path("M334 160L272 132L330 196Z", skin, 6)))
    c.add(both(path("M340 158Q368 158 390 184Q356 190 340 158Z", "#f4fff9", 5), c.glow(366, 174, 30, "#ffffff", 0.7)))
    c.add(path("M368 216Q400 206 432 216Q400 240 368 216Z", "#3c0f2c", 5), teeth(376, 424, 215, 4, 9, w=2))
    c.add(path("M318 142C330 92 372 100 400 128C428 100 470 92 482 142C460 128 428 138 400 164C372 138 340 128 318 142Z", "#3a2440"),
          both(path("M330 128C300 96 298 50 322 18C326 60 346 84 366 106Z", "#3a2440")), oval(400, 134, 9, 13, "#ff5d8a", 4))
    # Blade
    c.add(group(path("M-9 -70h18v150h-18z", "#4b4660"), path("M-14 -66C-120 -84 -150 20 -86 88C-96 20 -70 -18 4 -14Z", "#aeb6cf"), path("M14 -66C120 -84 150 20 86 88C96 20 70 -18 -4 -14Z", "#8b93b3"),
                oval(0, -40, 17, 17, "#c04ae0", 5), move=(548, 616), turn=24, scale=0.9))
    for x, y in ((130, 420), (690, 250), (230, 480), (640, 130), (90, 300)):
        c.add(c.glow(x, y, 34, "#aefff0", 0.9), oval(x, y, 6, 8, "#eafffa", 0))


def dragon(c):
    skin, dark, wing, belly = "#7b4bb5", "#573088", "#5c3591", "#c99ac9"
    # Wings
    for side in (0, 1):
        ribs_ = [(26, 74), (6, 250), (70, 400), (196, 470)]
        web = c.shaded("M300 380C250 250 180 120 26 74C40 140 40 200 6 250C52 262 74 320 70 400C116 384 164 412 196 470C230 450 280 450 320 470Z", wing,
                       path("M300 380C230 300 150 200 26 74L6 250L60 280C120 300 200 340 300 440Z", "#6b41a5", 0))
        bones = "".join(path(taper([(268, 300), ((268 + x) / 2 + 10, (300 + y) / 2 - 18), (x, y)], 20, 6), dark, 5) for x, y in ribs_)
        shoulder = path(taper([(330, 420), (290, 340), (262, 290)], 54, 30), skin) + path("M272 296L242 236L292 280Z", "#efe0c0", 5)
        c.add(flip(web, bones, shoulder) if side else web + bones + shoulder)
    # Tail
    tail = [(520, 640), (640, 660), (720, 600), (700, 500), (640, 490)]
    c.add(path(taper(tail, 100, 10), skin), poly([(650, 516), (606, 470), (668, 462)], "#efe0c0", 5))
    # Neck, its end lies behind the chest
    neck = [(410, 470), (330, 380), (320, 280), (390, 200), (430, 150)]
    spines = [(x - nx * h, y - ny * h, nx, ny) for x, y, nx, ny, h in ribs(neck, 150, 84)][4::7]
    c.add(*[poly([(x + ny * 22, y - nx * 22), (x - ny * 22, y + nx * 22), (x - nx * 52 , y - ny * 52)], "#ff7d8e", 6) for x, y, nx, ny in spines])
    stripes = []
    for x, y, nx, ny, h in list(ribs(neck, 150, 84))[2::4]:
        stripes.append(line(f"M{n(x + nx * h * 1.1)} {n(y + ny * h * 1.1)}L{n(x + nx * h * 0.25)} {n(y + ny * h * 0.25)}", "#a06fae", 7))
    under = "M" + "L".join(f"{n(x + nx * h * 0.7)} {n(y + ny * h * 0.7)}" for x, y, nx, ny, h in ribs(neck, 150, 84))
    c.add(c.shaded(taper(neck, 150, 84), skin, line(under, belly, 52), *stripes))
    # Body and legs
    c.add(c.shaded("M262 690C230 560 270 420 360 380C470 360 560 440 560 560C562 620 546 670 530 700Z", skin, path("M470 370C560 460 540 600 480 710H600V370Z", dark, 0)))
    c.add(c.shaded("M300 700C286 580 310 450 380 400C440 440 470 560 452 700Z", belly, *[line(f"M286 {y}Q380 {y + 30} 470 {y}", "#a06fae", 7) for y in range(450, 700, 42)]))
    c.add(c.shaded("M210 700C190 620 210 540 270 540C330 548 330 640 316 700Z", skin, path("M280 530C320 600 310 660 280 710H350V530Z", dark, 0)),
          c.shaded("M470 700C450 610 480 530 540 540C600 556 606 640 590 700Z", skin, path("M550 530C600 600 590 660 560 710H630V530Z", dark, 0)))
    c.add(*[path(f"M{x} 672q-14 22 -8 36h34q4 -20 -26 -36z", "#efe0c0", 5) for x in (212, 246, 282, 474, 512, 552)])
    # Head looking right, jaws wide open
    c.add(path(taper([(392, 110), (330, 70), (280, 10), (292, -70)], 46, 5), "#efe0c0"), path(taper([(432, 92), (390, 40), (372, -20), (404, -84)], 42, 5), "#efe0c0"))
    c.add(c.shaded("M372 150C380 230 430 290 520 300C556 302 578 288 580 268C540 262 490 240 460 190Z", skin, path("M380 220C430 290 520 300 590 280V330H360Z", dark, 0)))
    c.add(path("M430 160L576 176L560 262C510 256 470 230 440 196Z", "#2b0f45", 6), path("M470 220Q510 206 552 246Q510 262 470 220Z", "#c0437c", 5), c.glow(548, 214, 120, "#7fd0ff", 0.95))
    c.add(*[poly([(x - 10, y), (x + 10, y + 3), (x + 4, y - 24)], "#fff3da", 4) for x, y in ((490, 246), (514, 258), (538, 264), (562, 266))])
    c.add(c.shaded("M352 178C340 110 380 62 440 64C480 66 500 90 530 104C556 96 584 100 604 122C622 146 618 182 600 198C590 186 574 180 552 180C510 182 470 180 446 190C420 210 380 216 352 178Z", skin,
          path("M340 190C420 156 520 160 640 150V220H340Z", dark, 0), path("M400 70C440 60 480 80 520 110L500 116C470 96 430 90 390 110Z", "#9a6bd0", 0)))
    c.add(*[poly([(x - 11, y), (x + 11, y), (x + 1, y + h)], "#fff3da", 4) for x, y, h in ((476, 184, 24), (502, 183, 26), (528, 181, 24), (554, 182, 26), (584, 188, 36))], path("M572 120Q590 116 594 134", "none", 6))
    c.add(path("M446 122Q478 100 508 130Q476 148 446 122Z", "#d6f7ff", 5), oval(480, 125, 5, 11, INK, 0), c.glow(480, 124, 40, "#8fe3ff", 0.7), path("M424 98L516 126L516 106L452 72Z", dark, 5))
    c.add(path("M372 166L300 150L350 192L286 206L352 224L316 264L402 238Z", "#ff7d8e", 6))
    # Lightning
    c.add(bolt(600, 230, 770, 330, 4), bolt(220, 330, 120, 560, 9), bolt(560, 420, 690, 420, 5, 16), bolt(270, 470, 200, 640, 12))


def giant(c):
    rock, dark, light, gem = "#a98a6d", "#7f6450", "#c8ab8a", "#8a63ff"
    for x, y, r, t in ((96, 180, 44, 10), (706, 110, 52, -14), (70, 420, 30, 24), (742, 330, 32, 8), (560, 30, 28, 30)):
        c.add(c.glow(x, y, r * 2, gem, 0.75), group(c.shaded(f"M{-r} {-r * .3}L{-r * .3} {-r}L{r * .6} {-r * .8}L{r} {r * .1}L{r * .4} {r * .9}L{-r * .6} {r * .8}Z", rock, path(f"M0 {-r}L{r * .2} {r}H{r * 1.2}V{-r}Z", dark, 0)),
              line(f"M{-r * .4} {-r * .3}L{r * .1} {r * .1}L{-r * .1} {r * .5}", "#c9b0ff", 5), move=(x, y), turn=t))
    # Legs
    c.add(both(c.shaded("M212 700L226 560L300 500L384 540L376 700Z", rock, path("M320 480L330 710H420V480Z", dark, 0), line("M232 610L300 590L372 616M296 590L286 700", INK, 5))))
    # Far arm
    c.add(c.shaded("M560 210L660 230L716 330L700 450L740 560L716 660L600 676L566 590L596 460L560 380Z", rock, path("M660 200L650 420L690 690H780V200Z", dark, 0),
                   line("M596 460L700 450M572 330L650 350L716 330M590 590L650 610L740 570M650 610L640 676", INK, 5)))
    # Torso
    c.add(c.shaded("M170 250L250 130L400 90L560 130L640 260L590 420L520 560L300 566L214 430Z", rock, path("M480 80L520 300L430 580H680V80Z", dark, 0), path("M170 250L250 130L400 90L330 170L250 260Z", light, 0),
                   line("M250 260L330 170L470 180L560 270M330 340L400 380L480 340M400 380L396 470L330 566M396 470L480 500L520 560M214 430L300 420L330 340M590 420L510 410L480 340", INK, 5)))
    c.add(*[line(d, "#b79aff", 5) for d in ("M390 390L388 460L340 540", "M340 352L396 386L470 350")], c.glow(396, 420, 120, gem, 0.55))
    # Moss and little trees: he used to be a mountain
    c.add(path("M246 134L400 84L566 132Q560 160 534 146Q520 178 486 150Q462 176 430 138Q400 166 372 136Q340 172 316 146Q290 176 246 134Z", "#5f8f45", 6))
    for x, y, s in ((300, 116, .8), (520, 112, 1), (560, 132, .7)):
        c.add(group(path("M-6 0h12v22h-12z", "#6a4526", 5), poly([(-34, 4), (34, 4), (0, -50)], "#3f7a45", 6), poly([(-26, -26), (26, -26), (0, -78)], "#4d8d4f", 6), move=(x, y), scale=s))
    # Head, low between the shoulders
    c.add(c.shaded("M316 210L356 160L440 158L486 206L476 290L432 336L366 336L324 292Z", light, path("M430 150L440 340H500V150Z", rock, 0), line("M316 262L350 280M476 270L446 286", INK, 5)))
    c.add(path("M326 214L396 236L398 212L350 190Z", dark, 5), path("M478 212L406 236L404 212L452 188Z", dark, 5))
    c.add(*[c.glow(x, 246, 40, "#a98bff", 1) + path(f"M{x - 22} 238L{x + 22} 244L{x + 14} 260L{x - 14} 258Z", "#efe6ff", 5) for x in (358, 440)])
    c.add(path("M352 296L446 296L436 320L364 320Z", "#3b2a22", 5), *[path(f"M{x} 296h16v13h-16z", "#efe0c0", 3) for x in (366, 390, 414)])
    # Near arm with the crystal gauntlet
    c.add(c.shaded("M224 214L128 246L80 350L104 440L200 460L262 380Z", rock, path("M180 220L190 460H280V220Z", dark, 0), line("M100 350L180 366L250 330M180 366L176 456", INK, 5)))
    c.add(c.shaded("M62 440L150 392L250 430L286 540L250 660L130 684L50 610L36 510Z", "#3d6d8c", path("M190 390L210 690H310V390Z", "#2b4e6b", 0), path("M62 440L150 392L170 420L80 480L60 590L36 510Z", "#5b93b3", 0)))
    c.add(poly([(160, 440), (220, 500), (204, 590), (146, 620), (98, 566), (104, 486)], gem), poly([(160, 440), (170, 520), (146, 620), (98, 566), (104, 486)], "#b093ff", 0), line("M160 440L170 520L146 620M170 520L220 500M170 520L98 566M170 520L204 590M170 520L104 486", "#e4d9ff", 4), c.glow(160, 530, 110, "#b093ff", 0.55))
    c.add(both(*[path(f"M{x} 664l-14 40h40l10 -38z", light, 6) for x in (232, 280, 328)]))
    # The little one
    c.add(group(c.shaded("M-46 60L-56 0L-24 -48L30 -46L56 2L44 60Z", rock, path("M10 -60L14 70H80V-60Z", dark, 0)), *[c.glow(x, -4, 20, "#a98bff", 1) + oval(x, -4, 9, 10, "#efe6ff", 4) for x in (-20, 20)], line("M-16 26q16 12 32 0", INK, 6),
                path("M-54 8l-30 24 22 18 22 -20zM54 8l30 24 -22 18 -22 -20z", rock), move=(480, 640)))


def ogre(c):
    skin, dark, light = "#79b356", "#558a3d", "#9bcf70"
    # Club behind the hand
    c.add(group(path("M-16 150L-40 -120Q0 -160 40 -120L16 150Z", "#8a5a33"), *[path(f"M{x} {y}l{s * 44} -12 -{0} 30z" if s > 0 else f"M{x} {y}l-44 -12 0 30z", "#d9d3c0", 5) for x, y, s in ((34, -110, 1), (30, -60, 1), (-34, -110, -1), (-30, -60, -1))],
                line("M-14 -130L-6 140M12 -132L6 130", "#6a4223", 5), move=(118, 420), turn=-14, scale=1.25))
    # Legs
    c.add(both(c.shaded("M226 700C210 620 240 560 320 560C390 566 392 640 380 700Z", skin, path("M330 550C380 620 360 680 340 710H420V550Z", dark, 0)), *[oval(x, 694, 20, 14, "#f0e6c4", 5) for x in (246, 290, 336)]))
    # Arms
    c.add(c.shaded("M226 290C130 280 84 360 92 450C96 500 150 520 184 496C200 440 236 420 276 410Z", skin, path("M150 300C150 400 170 470 200 520H300V280Z", dark, 0)))
    c.add(c.shaded("M574 290C680 280 730 330 720 420C716 470 660 480 626 452C610 430 570 430 530 420Z", skin, path("M640 270C660 350 650 430 620 480H760V270Z", dark, 0)))
    c.add(c.shaded("M668 430C720 420 742 360 724 290C700 270 660 280 654 304C664 350 650 390 640 420Z", skin))
    # Belly
    c.add(c.shaded("M200 330C230 240 570 240 600 330C660 440 640 590 530 640C440 670 360 670 270 640C160 590 140 440 200 330Z", skin,
                   path("M520 240C620 380 600 560 480 680H700V240Z", dark, 0), oval(330, 420, 110, 130, light, 0)))
    c.add(line("M290 330C330 380 320 440 270 470M510 330C470 380 480 440 530 470M232 470L290 500M226 520L276 536M568 470L510 500M574 520L524 536", "#b8322f", 20), oval(400, 520, 13, 10, dark, 5))
    c.add(both(line("M300 366q34 16 62 -6", dark, 6)))
    # Fur skirt with a skull
    c.add(path("M206 560Q400 690 594 560L616 640L570 626L560 684L506 652L470 706L420 668L380 708L336 660L290 696L256 640L196 656Z", "#6b4630"), line("M204 566Q400 694 596 566", "#3e281b", 20))
    c.add(path("M346 612C340 560 460 560 454 612C456 640 436 648 432 676H368C364 648 344 640 346 612Z", "#efe5cb"), oval(376, 616, 14, 16, INK, 0), oval(424, 616, 14, 16, INK, 0), poly([(400, 634), (392, 650), (408, 650)], INK, 0), line("M384 662v14M400 662v14M416 662v14", INK, 4))

    def face(x, y, s, extra="", over="", fill=skin, turn=0, mouth=True, tusk=True):
        parts = [extra, both(path("M-72 0L-124 -26L-80 34Z", fill, 6), width=0), c.shaded("M-78 -10C-84 -90 84 -90 78 -10C82 60 50 90 0 92C-50 90 -82 60 -78 -10Z", fill, path("M34 -90C70 -10 50 60 10 100H100V-90Z", dark, 0))]
        parts += [both(oval(-32, -12, 17, 15, "#fff3b8", 5), oval(-29, -10, 6, 7, INK, 0), path("M-62 -36L-8 -16L-10 -34L-52 -54Z", dark, 5), width=0), oval(0, 14, 22, 16, light, 5)]
        if mouth:
            parts.append(path("M-48 42Q0 30 48 42Q40 76 0 78Q-40 76 -48 42Z", "#43121d", 5))
        if tusk:
            parts.append(both(path("M-38 62L-32 24L-18 64Z", "#fff3da", 5), width=0))
        return group(*parts, over, move=(x, y), scale=s, turn=turn)

    # Sapper: bald with warts and a missing eye. Shaggy: all hair. The horned one in the middle.
    c.add(both(path("M250 300C260 240 320 220 340 260L330 330Z", dark)))
    c.add(face(252, 212, 0.86, over=oval(33, -12, 25, 23, INK, 5) + line("M-74 -44L76 2", INK, 7) + oval(-50, 32, 7, 6, "#cfe39a", 3) + oval(52, 34, 6, 5, "#cfe39a", 3) + oval(-20, -66, 7, 6, "#cfe39a", 3), turn=-14))
    hair = "#5b3b52"
    shag = path("M-90 60C-130 -20 -110 -120 0 -124C110 -120 130 -20 90 60L70 20L60 -40L30 -50L10 -34L-14 -52L-40 -36L-62 -40L-70 20Z", hair)
    beard = path("M-70 26Q-40 44 -46 60Q0 40 46 60Q40 44 70 26Q80 90 40 116L30 96L14 130L0 104L-18 130L-30 98L-46 114Q-80 90 -70 26Z", hair) + path("M-26 70Q0 60 26 70Q0 88 -26 70Z", "#43121d", 4)
    c.add(face(552, 210, 0.86, extra=path("M-96 70C-140 -30 -110 -130 0 -132C110 -130 140 -30 96 70Z", hair), over=shag + beard, turn=14, mouth=False, tusk=False))
    c.add(face(402, 150, 1.08, extra=both(path(taper([(-50, -60), (-100, -90), (-112, -150), (-74, -190)], 46, 5), "#efe0c0"), width=0), over=path("M-16 -76L0 -132L16 -76Z", "#efe0c0", 5) + oval(0, 30, 13, 10, "none", 5, ink="#e8b53a")))
    # Hands
    c.add(group(oval(0, 0, 50, 42, skin), *[oval(x, 14, 14, 20, light, 5) for x in (-34, -10, 14, 36)], move=(140, 492), turn=-14))
    c.add(c.glow(690, 206, 130, "#ff7be0", 0.9), oval(690, 206, 44, 44, "#ff9dea", 5), oval(690, 206, 24, 24, "#fff0fb", 0), line("M650 170Q690 130 734 176M646 236Q680 268 730 240", "#fff0fb", 5))
    c.add(*[path(taper([(690 + a, 300), (690 + a * 1.6, 268), (690 + a * 1.3, 240)], 24, 14), skin, 6) for a in (-34, -12, 12, 34)], oval(690, 304, 46, 26, skin))


def kraken(c):
    skin, dark, light, cup = "#d9603a", "#a83e2c", "#f08a55", "#f7d5a8"

    def arm(points, start, side, end=12, tip=True):
        out = c.shaded(taper(points, start, end, 0.85), skin, line("M" + "L".join(f"{n(x + nx * h * side)} {n(y + ny * h * side)}" for x, y, nx, ny, h in ribs(points, start, end, 0.85)), dark, 20))
        data = list(ribs(points, start, end, 0.85))
        out += "".join(oval(x - nx * h * side * 0.55, y - ny * h * side * 0.55, h * 0.36 + 2, h * 0.36 + 2, cup, 4) for x, y, nx, ny, h in data[5:-5:4])
        if tip:
            x, y = points[-1]
            out += "".join(poly([(x + math.cos(a - .5) * 20, y + math.sin(a - .5) * 20), (x + math.cos(a + .5) * 20, y + math.sin(a + .5) * 20), (x + math.cos(a) * 46, y + math.sin(a) * 46)], "#4a2530", 5) for a in [k * math.tau / 7 for k in range(7)])
            out += oval(x, y, 25, 25, "#5e2f3b", 6) + oval(x - 7, y - 8, 7, 5, "#8f5260", 0)
        return out

    c.add(arm([(300, 560), (180, 520), (90, 420), (100, 300), (170, 210), (140, 110), (60, 100)], 110, 1))
    c.add(arm([(500, 560), (630, 510), (720, 400), (690, 280), (620, 190), (660, 90), (742, 96)], 110, -1))
    c.add(arm([(330, 600), (240, 620), (150, 560), (150, 460), (214, 430)], 96, 1, tip=False), arm([(470, 600), (560, 620), (650, 560), (650, 460), (586, 430)], 96, -1, tip=False))
    # Thorns on the head
    for a in range(-80, 81, 20):
        r = math.radians(a - 90)
        x, y = 400 + math.cos(r) * 150, 290 + math.sin(r) * 200
        c.add(poly([(x - math.sin(r) * 24, y + math.cos(r) * 24), (x + math.sin(r) * 24, y - math.cos(r) * 24), (x + math.cos(r) * 74, y + math.sin(r) * 74)], cup, 6))
    c.add(c.shaded("M256 480C210 380 220 90 400 78C580 90 590 380 544 480C520 560 280 560 256 480Z", skin, path("M470 70C590 220 560 440 460 560H640V70Z", dark, 0), oval(330, 200, 60, 80, light, 0),
                   *[oval(x, y, r, r, "#8f2f28", 0) for x, y, r in ((400, 130, 13), (446, 170, 9), (356, 150, 8), (500, 240, 12), (290, 280, 9), (410, 200, 7))]))
    c.add(*[poly([(x - 14, y + 8), (x + 14, y + 8), (x, y - 34)], cup, 5) for x, y in ((330, 152), (400, 180), (470, 152), (366, 232), (434, 232))])
    # Face
    c.add(both(oval(326, 356, 45, 38, "#ffd94a"), path("M326 322Q346 356 326 392Q306 356 326 322Z", INK, 0), path("M262 330L388 372L386 338L290 290Z", dark, 6)))
    c.add(path("M330 446Q400 408 470 446Q462 500 400 512Q338 500 330 446Z", "#43121d"), path("M368 430L432 430L418 476L400 492L382 476Z", "#4a4038", 6), path("M382 488L400 474L418 488L400 512Z", "#6d6055", 5))
    # Arms in front
    c.add(arm([(350, 540), (310, 620), (220, 660), (110, 640), (60, 580), (90, 540)], 92, -1, tip=False), arm([(450, 540), (490, 620), (580, 660), (690, 640), (740, 580), (710, 540)], 92, 1, tip=False))
    c.add(arm([(400, 540), (410, 620), (370, 680), (330, 720)], 90, 1, tip=False))
    # Water around it
    water = "M-60 640Q-10 606 40 640T140 640T240 640T340 640T440 640T540 640T640 640T740 640T860 640V760H-60Z"
    c.add(path(water, c.vertical((0, "#2b8fa6"), (1, "#1c6a80")), 0), line(water.split("V")[0], INK, 6), line("M20 672q30 -18 60 0M210 684q30 -18 60 0M420 670q30 -18 60 0M610 686q30 -18 60 0", "#bfeef2", 7), *[oval(x, y, r, r, "#dff8f8", 0) for x, y, r in ((120, 622, 8), (300, 618, 6), (520, 620, 8), (688, 618, 6), (60, 628, 5))])


def magma(c):
    rock, dark, hot, mid = "#6b2f2a", "#4a1d20", "#ffd84d", "#ff7a2a"
    c.add(c.glow(400, 330, 420, "#ff7a2a", 0.75))
    # Arms of boulders
    for x1, y1, w, h, t in ((150, 330, 90, 96, -10), (112, 480, 70, 84, 8), (110, 610, 92, 76, 0)):
        boulder = group(c.shaded(f"M{-w} {-h * .3}L{-w * .4} {-h}L{w * .5} {-h * .9}L{w} {-h * .1}L{w * .7} {h * .8}L{-w * .5} {h}Z", rock, path(f"M{w * .2} {-h}L{w * .1} {h}H{w * 1.2}V{-h}Z", dark, 0)),
                        line(f"M{-w * .6} {-h * .2}L{-w * .1} {h * .05}L{w * .1} {-h * .5}M{-w * .1} {h * .05}L{w * .2} {h * .7}", mid, 11), line(f"M{-w * .6} {-h * .2}L{-w * .1} {h * .05}L{w * .1} {-h * .5}M{-w * .1} {h * .05}L{w * .2} {h * .7}", hot, 4), move=(x1, y1), turn=t)
        c.add(both(c.glow(x1 + 20, y1 + h * .9, 60, mid, 0.9), boulder))
    # Shoulder peaks
    c.add(both(poly([(130, 270), (150, 150), (196, 206), (226, 110), (290, 200), (300, 280)], dark)))
    # Chest: hot core under a crust
    chest = "M196 270L300 196H500L604 270L580 440L500 560L440 700H360L300 560L220 440Z"
    c.add(c.shaded(chest, c.vertical((0, "#ff9a35"), (0.6, "#ff6a24"), (1, "#c93a1e")), c.glow(400, 380, 190, hot, 1),
                   *[poly(p, rock if i % 2 else "#7b3a31", 6) for i, p in enumerate((
                       [(190, 262), (300, 190), (376, 230), (350, 318), (250, 350)], [(610, 262), (500, 190), (424, 230), (450, 318), (550, 350)],
                       [(216, 372), (312, 352), (340, 430), (300, 520), (240, 470)], [(584, 372), (488, 352), (460, 430), (500, 520), (560, 470)],
                       [(320, 540), (372, 500), (386, 600), (356, 700), (300, 640)], [(480, 540), (428, 500), (414, 600), (444, 700), (500, 640)]))]))
    c.add(line("M400 250L388 320L414 380L396 460L404 560", "#fff3b0", 8))
    # Horns and head
    c.add(both(c.shaded(taper([(330, 130), (240, 120), (196, 40), (250, -50)], 74, 6), "#54272a", *[line(f"M{x} {y}l{dx} {dy}", "#7b4038", 7) for x, y, dx, dy in ((300, 90, -4, 80), (262, 80, -30, 70), (180, 60, 60, 20), (180, 20, 60, 24))])))
    c.add(c.shaded("M302 130L340 78H460L498 130L490 220L446 284H354L310 220Z", rock, path("M430 70L440 290H510V70Z", dark, 0), line("M400 78L392 120L410 150M330 230L352 214M470 230L448 214", mid, 7)))
    c.add(both(c.glow(350, 160, 56, hot, 1), path("M314 142L386 168L376 184L326 174Z", "#fff3b0", 5), path("M306 128L392 158L392 136L330 108Z", dark, 5)))
    c.add(path("M336 212L464 212L444 262L356 262Z", "#ffb02e", 6), c.glow(400, 236, 90, hot, 0.8), teeth(340, 460, 212, 5, 22, dark), teeth(354, 446, 262, 4, -18, dark))
    # Lava pool
    shore = "M-80 700Q20 630 130 664Q260 616 400 654Q540 616 670 664Q780 630 880 700"
    c.add(path(shore + "V780H-80Z", c.vertical((0, "#ff9a2b"), (0.6, "#e0561f"), (1, "#5a2026")), 0), line(shore, INK, 6), line("M60 690q50 -22 100 0M320 684q60 -20 130 0M600 694q50 -20 100 0", hot, 9))

    # The court: blade, bow and staff
    def servant(x, tool, s=1.0):
        return group(c.shaded("M-46 60C-58 0 -40 -60 0 -62C40 -60 58 0 46 60Z", "#8a3b2f", path("M10 -70C40 0 30 40 10 70H70V-70Z", rock, 0), line("M-30 20L-10 0L10 26L30 6", mid, 7)),
                     path("M-30 -46L-46 -84L-12 -60ZM30 -46L46 -84L12 -60Z", dark, 5), *[path(f"M{a} -26l{b} 8 -4 10 {-b * .7} 0z", hot, 4) for a, b in ((-26, 20), (26, -20))], tool, move=(x, 640), scale=s)
    c.add(servant(214, group(path("M-8 50V-60L0 -80L8 -60V50Z", "#ffcf6b", 5), path("M-24 44h48v12h-48z", dark, 5), move=(-62, 10), turn=-12)))
    c.add(servant(586, group(line("M0 -76Q46 0 0 76", INK, 17), line("M0 -76Q46 0 0 76", "#c96a35", 8), line("M0 -76V76", "#ffe39a", 4), move=(54, 0))))
    c.add(servant(400, group(path("M-6 80V-60h12V80z", "#54272a", 5), c.glow(0, -74, 40, hot, 1), oval(0, -74, 19, 19, "#fff0a8", 5), move=(60, 0)), 0.94))


def bomb(c):
    iron, dark, light, fire = "#5d6470", "#3d434e", "#8b94a3", "#ffb23a"
    c.add(c.glow(400, 600, 380, "#ff8a2b", 0.7))
    # Crate and small bombs at his feet
    c.add(group(path("M-80 -70H80V70H-80Z", "#9a6236"), line("M-80 -24H80M-80 24H80", "#6d4120", 6), path("M-62 -26H62V28H-62Z", "#d9432f", 5),
                line("M-50 -14H-22M-36 -14V16M-12 16V-14L12 16V-14M22 -14H50M36 -14V16", "#fff3da", 8), move=(660, 624), turn=5))
    # Legs
    c.add(both(path("M322 520L280 600L326 612L364 540Z", dark), oval(302, 606, 29, 29, light), c.shaded("M246 700L262 622H346L356 700Z", iron, path("M310 610V710H370V610Z", dark, 0)), path("M226 704Q230 668 290 668Q364 668 370 704Z", dark)))
    # Arms with joints
    c.add(path(taper([(250, 380), (170, 420), (130, 340)], 44, 36), dark), oval(178, 412, 27, 27, light), path(taper([(550, 380), (630, 440), (646, 530)], 44, 36), dark), oval(626, 436, 27, 27, light))
    c.add(both(c.shaded("M208 322C230 280 300 286 316 330L300 410C260 420 216 392 208 322Z", iron, path("M270 280V430H330V280Z", dark, 0)), *[oval(x, y, 6, 6, "#c9cfda", 3) for x, y in ((236, 330), (262, 312), (290, 322))]))
    # Chest: a furnace
    c.add(c.shaded("M282 330C300 300 500 300 518 330L506 470L470 540H330L294 470Z", iron, path("M450 290L440 560H540V290Z", dark, 0), path("M282 340L310 310L330 330L310 470L294 470Z", light, 0)))
    c.add(oval(400, 416, 70, 66, dark), oval(400, 416, 50, 47, "#ff7a2a", 5), c.glow(400, 416, 90, "#ffe07a", 1), line("M366 382V450M400 370V464M434 382V450", INK, 9), *[oval(x, y, 6, 6, "#c9cfda", 3) for x, y in ((324, 350), (476, 350), (340, 510), (460, 510))])
    # Fuse, plaited like hair
    fuse = curve([(420, 60), (470, 0), (560, -10), (624, 60), (640, 160), (610, 240)], 7)
    for i, (x, y) in enumerate(fuse):
        ax, ay = fuse[max(0, i - 1)]
        bx, by = fuse[min(len(fuse) - 1, i + 1)]
        c.add(oval(x, y, 19, 14, "#c79a5f" if i % 2 else "#a87a44", 6, turn=round(math.degrees(math.atan2(by - ay, bx - ax)) + 40)))
    c.add(c.glow(606, 262, 90, "#ffd84d", 1), poly([(606 + math.cos(k * math.pi / 8) * (52 if k % 2 == 0 else 22), 262 + math.sin(k * math.pi / 8) * (52 if k % 2 == 0 else 22)) for k in range(16)], fire, 6), oval(606, 262, 14, 14, "#fff6cf", 0))
    # Head: a round bomb with a burning grin
    c.add(path("M364 74h72v-34h-72z", light), path("M352 42h96v-20h-96z", dark))
    c.add(c.shaded("M400 62C500 62 552 130 548 200C544 270 480 322 400 322C320 322 256 270 252 200C248 130 300 62 400 62Z", dark, oval(350, 150, 110, 90, iron, 0), oval(322, 116, 34, 22, light, 0, turn=-30), path("M252 236Q400 312 548 236V340H252Z", "#2d323b", 0)))
    c.add(line("M254 190Q400 226 546 190", INK, 5), *[oval(x, y, 6, 6, "#c9cfda", 3) for x, y in ((276, 176), (524, 176), (400, 92))])
    c.add(both(c.glow(338, 184, 60, fire, 0.9), path("M286 150L378 194Q340 224 300 204Z", "#ffd84d", 6)))
    c.add(c.glow(400, 262, 120, fire, 0.7), path("M284 236L316 252L336 236L362 260L384 240L400 262L416 240L438 260L464 236L484 252L516 236Q500 300 400 306Q300 300 284 236Z", "#ffb02e", 6), line("M316 270Q400 296 484 270", "#fff0a8", 7))
    # Hands: one holds a lit bomb
    c.add(group(oval(0, 0, 54, 54, "#343a44"), oval(-18, -20, 14, 10, light, 0), path("M-14 -48h28v-14h-28z", dark, 5), line("M0 -60Q12 -88 34 -84", "#c79a5f", 8), c.glow(38, -86, 40, "#ffd84d", 1), oval(38, -86, 9, 9, "#fff6cf", 4, ink=fire),
                path("M-28 -8l18 8 -6 10 -14 -4zM28 -8l-18 8 6 10 14 -4z", fire, 3), line("M-20 20q20 14 40 0", fire, 6), move=(122, 262)))
    c.add(*[path(taper([(130 + a, 330), (122 + a * 1.7, 306), (122 + a * 1.5, 280)], 22, 14), light, 6) for a in (-32, 0, 32)], oval(128, 336, 38, 22, iron))
    c.add(oval(648, 540, 34, 30, iron), *[path(taper([(648 + a, 556), (648 + a * 1.5, 586), (648 + a, 606)], 20, 12), light, 6) for a in (-24, 0, 24)])


def jelly(c):
    slime, dark, light = "#58b957", "#35863f", "#a5ec85"
    # Slimy limbs
    for points, a, b in (([(230, 420), (130, 470), (80, 590), (110, 690)], 110, 40), ([(570, 420), (680, 460), (730, 580), (690, 690)], 110, 40), ([(560, 260), (680, 220), (730, 130), (690, 70)], 90, 34), ([(240, 260), (120, 240), (76, 150), (110, 90)], 90, 34)):
        c.add(c.shaded(taper(points, a, b), slime, line("M" + "L".join(f"{n(x + 16)} {n(y + 8)}" for x, y in curve(points)), dark, 26)))
        x, y = points[-1]
        c.add(oval(x, y, b * 0.72, b * 0.66, slime), oval(x - 7, y - 8, 9, 6, light, 0))
    # Body with drips
    body = ("M400 60C560 56 640 190 624 340C616 420 640 480 634 560C632 604 588 604 584 560C582 530 562 530 560 566C560 650 556 690 528 692C500 690 502 640 498 600C494 568 470 570 468 606"
            "C466 660 450 706 418 706C388 706 386 650 382 606C378 570 354 572 350 604C346 650 338 678 310 676C284 672 286 620 282 580C278 546 256 548 252 580C246 620 200 616 200 566C200 500 176 430 176 340C160 190 240 64 400 60Z")
    c.add(c.shaded(body, slime, path("M500 50C620 180 560 400 520 720H680V50Z", dark, 0), path("M400 60C250 64 170 190 176 340C180 420 200 470 200 540L226 540C210 420 220 250 330 120Z", light, 0)))
    # Leftovers of the cook inside
    c.add(group(path("M-60 -30H60V30Q56 52 0 52Q-56 52 -60 30Z", "#7b8a8f", 5), path("M-70 -42H70V-26H-70Z", "#97a7ab", 5), line("M-70 -10h-22M70 -10h22", INK, 8), move=(470, 446), turn=18, opacity=0.55))
    c.add(group(path("M-52 -10h104v20h-104zM-52 -10a14 14 0 1 0 -10 10a14 14 0 1 0 10 10zM52 -10a14 14 0 1 1 10 10a14 14 0 1 1 -10 10z", "#f1ead2", 5), move=(290, 460), turn=-32, opacity=0.6),
          group(oval(0, -30, 17, 25, "#d3d9dc", 5), line("M0 -6V56", "#9fa8ad", 10), move=(376, 508), turn=20, opacity=0.6))
    c.add(*[oval(x, y, r, r, "none", 5, ink=light) for x, y, r in ((250, 380, 13), (560, 300, 16), (536, 396, 9), (330, 540, 9), (232, 470, 8), (590, 480, 8), (430, 560, 11))])
    # Eyes of different size and a wobbly mouth
    c.add(oval(312, 220, 76, 76, dark, 6), oval(312, 216, 66, 66, "#f8fff0"), oval(328, 226, 34, 34, "#3a8fd0", 5), oval(330, 228, 16, 16, INK, 0), oval(318, 212, 9, 9, "#ffffff", 0))
    c.add(oval(486, 206, 54, 54, dark, 6), oval(486, 202, 45, 45, "#f8fff0"), oval(476, 212, 23, 23, "#3a8fd0", 5), oval(474, 214, 11, 11, INK, 0), oval(468, 204, 6, 6, "#ffffff", 0))
    c.add(path("M228 158Q312 112 388 176L380 194Q310 146 236 180Z", dark, 6), path("M546 144Q488 122 432 172L440 190Q492 150 542 166Z", dark, 6))
    c.add(path("M262 336Q330 306 400 330T540 318Q560 400 470 418Q400 392 346 426Q262 420 262 336Z", "#1d4a2c"), line("M300 330Q306 370 296 406M380 326Q376 366 384 402M470 330Q480 370 470 412", slime, 13), oval(410, 400, 54, 18, "#d86a8b", 0))
    # A chef's hat
    c.add(group(path("M-62 20C-120 10 -110 -70 -50 -62C-40 -110 40 -110 50 -62C110 -70 120 10 62 20Z", "#f6f2e6"), path("M-62 16H62V52Q0 66 -62 52Z", "#dcd5c2"), line("M-30 10V-28M0 8V-36M30 10V-28", "#c9c1ab", 5), move=(420, 46), turn=9))

    # The three blobs it splits into
    def blob(x, y, s, color, shade, shine):
        return group(c.shaded("M-62 40C-74 -10 -44 -62 0 -62C44 -62 74 -10 62 40C40 56 -40 56 -62 40Z", color, path("M16 -70C50 0 40 30 20 60H90V-70Z", shade, 0), oval(-28, -28, 13, 18, shine, 0)), oval(-18, -4, 14, 15, "#fffdf0", 4), oval(20, -6, 11, 12, "#fffdf0", 4), oval(-15, -2, 5, 6, INK, 0), oval(18, -4, 4, 5, INK, 0), path("M-18 22Q2 34 22 20Q2 46 -18 22Z", INK, 3), move=(x, y), scale=s)
    c.add(blob(214, 652, 0.95, "#e0524e", "#a93440", "#ff9c8c"), blob(598, 650, 0.95, "#4a8fdc", "#2f63a8", "#9ccbff"), blob(486, 672, 0.7, "#7fd35c", "#4c9a45", "#c8f7a4"))


def voodoo(c):
    cloth, dark, skin, shade, gold = "#5a2d7d", "#3d1c58", "#c79f74", "#a17a52", "#e8b53a"
    c.add(c.glow(400, 330, 400, "#b04ad8", 0.5))
    # Hair of yarn
    for i, (points, a) in enumerate((([(320, 200), (230, 260), (210, 380), (240, 470)], 40), ([(480, 200), (570, 260), (590, 380), (560, 470)], 40), ([(330, 220), (270, 300), (270, 400), (300, 470)], 38), ([(470, 220), (530, 300), (530, 400), (500, 470)], 38), ([(310, 180), (200, 210), (160, 310), (170, 400)], 34), ([(490, 180), (600, 210), (640, 310), (630, 400)], 34))):
        x, y = points[-1]
        c.add(path(taper(points, a, a * 0.7), "#7a2f5e" if i % 2 else "#92396f"), oval(x, y - 4, 16, 12, gold, 5), line(f"M{x} {y + 8}l-8 26M{x} {y + 8}l8 26", "#92396f", 7))
    # Dress of patches
    c.add(c.shaded("M330 330C290 450 210 560 150 704H650C590 560 510 450 470 330Z", cloth, path("M450 320C500 460 520 600 520 710H680V320Z", dark, 0),
                   path("M236 560l84 -20 14 74 -80 18z", "#a8453f", 5), path("M420 600l80 -10 10 76 -82 8z", "#3f8f7f", 5), path("M340 460l62 -10 8 58 -60 10z", "#c98a34", 5), path("M196 664l70 -14 10 60h-90z", "#c98a34", 5), path("M540 640l60 -20 20 90h-70z", "#a8453f", 5)))
    c.add(line("M246 566l-14 6M250 590l-14 4M254 612l-14 4M330 548l12 -4M336 574l12 -2M424 610l-12 2M428 636l-12 2M504 600l12 -2M508 630l12 -2M348 470l-10 4M352 494l-10 2M404 462l10 -2M408 488l10 -2", "#f3e6c8", 5))
    c.add(path("M316 436Q400 480 484 436L490 462Q400 508 310 462Z", gold), *[group(oval(0, 8, 15, 17, "#efe5cb", 5), oval(-5, 7, 4, 5, INK, 0), oval(5, 7, 4, 5, INK, 0), move=(x, y)) for x, y in ((348, 474), (400, 488), (452, 474))])
    # Arms
    c.add(c.shaded("M330 330C250 330 170 380 130 300L176 270C210 310 270 290 344 284Z", cloth, path("M150 320C230 350 300 330 350 310V400H130Z", dark, 0)))
    c.add(c.shaded("M470 330C550 340 640 390 676 320L632 284C600 320 540 290 456 284Z", cloth, path("M450 320C560 350 620 350 680 320V400H450Z", dark, 0)))
    c.add(path("M120 316L98 264L172 226L196 276Z", gold), path("M686 326L704 276L634 240L614 292Z", gold))
    # Collar and necklace
    c.add(path("M300 330Q400 384 500 330L472 276H328Z", dark), *[path(f"M{x} {y}l-9 30q9 10 18 0z", "#f3ead0", 5) for x, y in ((330, 336), (358, 346), (386, 352), (414, 352), (442, 346), (470, 336))])
    # Head of sackcloth with a button eye and a stitched smile
    c.add(c.shaded("M292 190C286 262 336 318 400 322C464 318 514 262 508 190C500 120 300 120 292 190Z", skin, path("M450 110C500 200 470 280 410 330H530V110Z", shade, 0), path("M296 236l54 -8 8 46 -44 14z", "#d8b98c", 4)))
    c.add(line("M290 246l12 -2M296 268l12 -4M348 240l12 -2M352 262l12 -2", INK, 4))
    c.add(c.glow(350, 200, 64, "#b8ff5a", 0.8), oval(350, 202, 30, 28, "#d7ff7a"), oval(354, 204, 8, 18, INK, 0), path("M306 178L388 196L384 174L322 154Z", "#7a2f5e", 5))
    c.add(oval(454, 200, 30, 30, "#c43b4b"), oval(454, 200, 19, 19, "none", 4), *[oval(x, y, 4, 4, INK, 0) for x, y in ((447, 193), (461, 193), (447, 207), (461, 207))], line("M447 193L461 207M461 193L447 207", "#f3e6c8", 3))
    c.add(poly([(400, 222), (388, 248), (412, 248)], shade, 5), line("M326 262Q400 312 476 258", INK, 8), *[line(f"M{x} {y - 13}L{x + d} {y + 13}", INK, 5) for x, y, d in ((344, 272, -4), (366, 281, -2), (390, 286, 0), (414, 285, 1), (438, 279, 3), (460, 269, 5))])
    c.add(both(oval(286, 256, 12, 12, "none", 6, ink=gold)))
    # Tall hat with feathers and a skull
    for x, y, t, f in ((470, 30, 24, "#3fae8c"), (494, 50, 44, "#d9534a"), (452, 20, 4, "#e8b53a")):
        c.add(group(path("M0 20C-34 -30 -22 -110 6 -140C30 -104 34 -30 0 20Z", f, 6), line("M0 16L6 -120", INK, 4), move=(x, y), turn=t))
    c.add(c.shaded("M316 130C330 60 320 0 340 -50Q400 -76 462 -44C476 0 472 70 486 130Z", dark, path("M430 -80C450 0 440 80 430 140H500V-80Z", "#2a123f", 0)), path("M314 96Q400 74 486 96L488 128Q400 106 312 128Z", "#c43b4b", 6))
    c.add(path("M222 158C280 100 520 100 578 158C520 180 460 148 400 148C340 148 280 180 222 158Z", dark))
    c.add(path("M366 88C360 36 440 36 434 88C432 104 424 106 422 122H378C376 106 368 104 366 88Z", "#efe5cb", 6), oval(386, 84, 9, 10, INK, 0), oval(414, 84, 9, 10, INK, 0), line("M392 112v10M400 112v10M408 112v10", INK, 4))
    # Hands: a needle and the doll of a hero
    c.add(group(line("M6 60L-22 -106", INK, 15), line("M6 60L-22 -106", "#dfe6ee", 7), oval(-22, -108, 7, 12, "none", 5, ink="#dfe6ee"), line("M-22 -112C-90 -150 -110 -60 -60 -20S-40 90 -90 130", "#e0454f", 5), oval(0, 0, 33, 30, skin), *[oval(x, -12, 10, 17, skin, 5) for x in (-18, 2, 22)], move=(118, 226), turn=6))
    doll = [oval(0, -58, 35, 33, "#d9bd8c"), path("M-26 -28H26L34 40H-34Z", "#d9bd8c"), path("M-26 -24L-66 4L-54 22L-24 4ZM26 -24L66 4L54 22L24 4ZM-30 36L-36 84H-10L-4 40ZM30 36L36 84H10L4 40Z", "#d9bd8c"), path("M-28 -8H28L32 24H-32Z", "#4a8fdc", 5),
            line("M-20 -66l12 12M-8 -66l-12 12M8 -66l12 12M20 -66l-12 12", INK, 5), line("M-14 -40h28M-6 -45v10M6 -45v10", INK, 4), path("M-36 -72Q0 -112 36 -72Q0 -88 -36 -72Z", "#8a9099", 5), path("M0 6l-10 -10q-2 -10 10 -4q12 -6 10 4z", "#e0454f", 3)]
    pins = "".join(line(f"M{a} {b}L{x} {y}", "#dfe6ee", 5) + oval(x, y, 8, 8, f, 4) for a, b, x, y, f in ((14, 6, 58, -34, "#e0454f"), (-16, 18, -58, 44, "#e8b53a"), (4, -70, 34, -118, "#3fae8c")))
    c.add(group(*doll, pins, move=(690, 178), turn=8, scale=0.95))
    c.add(group(oval(0, 0, 34, 28, skin), *[oval(x, -14, 10, 16, skin, 5) for x in (-20, 0, 20)], move=(682, 262), turn=-6))
    # Candles
    for x, y, h, s in ((120, 700, 90, 1), (176, 704, 54, .8), (690, 700, 74, 1), (636, 704, 48, .8)):
        c.add(c.glow(x, y - h - 26, 80, "#ffc24a", 0.9), path(f"M{x - 20 * s} {y - h}Q{x} {y - h - 12} {x + 20 * s} {y - h}V{y}H{x - 20 * s}Z", "#efe5cb", 6), line(f"M{x - 10 * s} {y - h + 4}v18M{x + 6 * s} {y - h + 2}v30", "#d2c39c", 7), path(f"M{x} {y - h - 50}q18 26 0 42q-18 -16 0 -42z", "#ffb23a", 5))


# file name, name in the game, figure, scene, what the banner shows: centre (x, y) and scale
BOSSES = [
    ("puppet", "Mr. Puppet", puppet, "meadow", (400, 200, 0.94)),
    ("prince", "Der Prinz", prince, "swamp", (400, 300, 0.88)),
    ("huntress", "Die Seelenjägerin", huntress, "ruins", (400, 170, 0.88)),
    ("dragon", "Der Ätherdrache", dragon, "storm", (420, 180, 0.8)),
    ("giant", "Der Steinriese", giant, "mountains", (400, 250, 0.86)),
    ("ogre", "Der dreiköpfige Oger", ogre, "forest", (410, 180, 0.9)),
    ("kraken", "Tentakoloss", kraken, "sea", (400, 290, 0.8)),
    ("magma", "Magmaros", magma, "volcano", (400, 190, 0.86)),
    ("bomb", "Bombossa", bomb, "mine", (400, 190, 0.84)),
    ("jelly", "Jelly", jelly, "cellar", (400, 230, 0.86)),
    ("voodoo", "Madame Voodoo", voodoo, "hut", (400, 180, 0.84)),
]
