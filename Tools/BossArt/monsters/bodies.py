"""Körper und Muster. Die Hüfte sitzt bei (0, 0), der Körper wächst nach oben.

neck = Höhe des Halses, arm = Schulter (seitlich, Höhe), leg = Abstand der Beine, back = Höhe der Flügel."""
from kit import *


def belly(c, half, tone=TWO, *inside):
    c.over(c.solid(sym(half), tone, *inside, w=0, shade=(-10, -8)))


@part("body", "round", neck=-226, arm=(128, -168), leg=74, back=-150)
def round_(c):
    c.body(sym([(0, -250), (86, -228), (152, -142), (140, -36), (70, 24), (0, 32)]))
    belly(c, [(0, -176), (66, -150), (96, -78), (70, -8), (0, 10)])


@part("body", "pear", neck=-262, arm=(92, -208), leg=84, back=-190)
def pear(c):
    c.body(sym([(0, -282), (62, -264), (96, -190), (154, -84), (138, 0), (64, 30), (0, 34)]))
    belly(c, [(0, -196), (50, -170), (94, -76), (74, 0), (0, 14)], TWO, *[line(f"M-120 {y}Q0 {y + 22} 120 {y}", TWO_D, 5) for y in (-146, -108, -70, -32)])


@part("body", "brute", neck=-250, arm=(154, -208), leg=62, back=-190)
def brute(c):
    c.body(sym([(0, -268), (90, -274), (176, -232), (172, -158), (112, -66), (96, 10), (0, 26)]))
    c.over(both(line("M14 -142Q60 -112 118 -148", SKIN_D, 7)), line("M0 -210V-136M-40 -96Q0 -84 40 -96M-36 -58Q0 -46 36 -58M0 -112V-30", SKIN_D, 6))


@part("body", "slim", neck=-262, arm=(80, -222), leg=42, back=-200)
def slim(c):
    c.body(sym([(0, -280), (64, -268), (98, -222), (64, -136), (54, -66), (72, 2), (0, 26)]))
    belly(c, [(0, -236), (38, -214), (40, -130), (34, -50), (0, -6)], TWO, *[line(f"M-60 {y}Q0 {y + 14} 60 {y}", TWO_D, 5) for y in (-192, -156, -120, -84, -48)])


@part("body", "furry", neck=-236, arm=(118, -182), leg=70, back=-170)
def furry_(c):
    c.body(symfur([(0, -252), (78, -236), (138, -152), (136, -44), (72, 22), (0, 30)], 20, 31, 6))
    c.over(c.solid(symfur([(0, -190), (50, -168), (74, -96), (50, -26), (0, -10)], 11, 9, 5), TWO, w=0, shade=(-8, -6)))


@part("body", "stone", neck=-240, arm=(148, -190), leg=72, back=-180)
def stone(c):
    c.body(sharp([(-70, -258), (60, -262), (150, -226), (168, -140), (120, -40), (104, 24), (-96, 28), (-128, -36), (-166, -132), (-152, -220)]), SKIN,
           poly([(-70, -258), (60, -262), (30, -206), (-60, -196)], SKIN_L, 0), poly([(168, -140), (120, -40), (104, 24), (64, -30), (96, -120)], SKIN_D, 0), line("M-60 -196L-96 -110L-40 -40L-96 28M30 -206L96 -120L64 -30L104 24M-40 -40L64 -30M-96 -110L-166 -132", SKIN_D, 6))
    c.over(c.glow(0, -116, 62, GLOW, .7), path("M-4 -160L18 -118L2 -112L16 -72L-20 -118L-4 -124Z", GLOW, 5))


@part("body", "armor", neck=-246, arm=(126, -206), leg=56, back=-190)
def armor(c):
    c.body(sym([(0, -262), (74, -258), (134, -218), (128, -134), (88, -58), (98, 12), (0, 26)]), METAL, line("M0 -262V-60", METAL_D, 6), both(line("M16 -130Q70 -110 112 -140", METAL_D, 6)))
    c.over(c.solid("M-94 -62Q0 -42 94 -62L100 -26Q0 -4 -100 -26Z", WOOD, shade=(0, -8)), path("M-22 -60H22V-14H-22Z", GOLD, 6), c.solid("M-96 -24Q0 -4 96 -24L112 34L70 20L46 46L0 26L-46 46L-70 20L-112 34Z", TWO, shade=(-8, -8)),
           both(*[oval(x, y, 6, 6, GOLD, 4) for x, y in ((94, -214), (108, -166))]), oval(0, -176, 24, 26, GLOW), oval(-7, -184, 7, 8, GLOW_L, 0))


@part("body", "bones", neck=-252, arm=(96, -222), leg=48, back=-200)
def bones(c):
    c.add(c.solid("M-14 -262H14V-10H-14Z", BONE, *[line(f"M-20 {y}H20", BONE_D, 5) for y in range(-240, 0, 26)]))
    for y, w in ((-208, 98), (-168, 94), (-128, 80), (-92, 60)):
        c.add(both(c.solid(taper([(8, y), (w * .7, y - 12), (w, y + 20), (w * .62, y + 40)], 25, 15), BONE, shade=(-3, -6))))
    c.add(both(c.solid(taper([(6, -240), (60, -250), (104, -228)], 24, 22), BONE, shade=(-3, -6))), c.solid(sym([(0, -44), (62, -56), (80, -22), (44, 8), (26, 26), (0, 18)]), BONE, both(oval(34, -22, 15, 12, DARK, 0))))
    c.over(c.glow(0, -150, 52, GLOW, .9), path("M0 -128Q-34 -152 -18 -172Q-4 -180 0 -164Q4 -180 18 -172Q34 -152 0 -128Z", GLOW, 5))


@part("body", "slime", neck=-228, arm=(110, -150), leg=70, back=-150)
def slime(c):
    d = sym([(0, -250), (76, -228), (126, -140), (150, -40), (164, 26), (132, 40), (104, 20), (72, 48), (40, 26), (0, 46)])
    c.body(d, SKIN, oval(-66, -176, 16, 24, SKIN_L, 0, 25), oval(70, -120, 11, 11, SKIN_L, 0), oval(-90, -40, 12, 12, SKIN_L, 0), oval(104, -20, 8, 8, SKIN_L, 0))
    c.over(group(c.solid("M-44 -6L44 -6M0 0", BONE, w=0), line("M-34 -8L34 10", INK, 22), line("M-34 -8L34 10", BONE, 11), *[oval(x, y, 9, 9, BONE, 5) for x, y in ((-38, -16), (-40, -1), (38, 4), (36, 19))], move=(14, -66), turn=-24))


@part("body", "barrel", neck=-240, arm=(122, -180), leg=62, back=-170)
def barrel(c):
    c.body(sym([(0, -254), (92, -250), (130, -182), (134, -84), (100, 18), (0, 26)]), WOOD, *[line(f"M{x} -260Q{x * 1.35} -120 {x} 30", WOOD_D, 6) for x in (-66, -24, 24, 66)])
    c.over(c.solid("M-120 -208Q0 -180 120 -208L128 -176Q0 -146 -128 -176Z", METAL, shade=(0, -7)), c.solid("M-130 -66Q0 -36 130 -66L122 -32Q0 -2 -122 -32Z", METAL, shade=(0, -7)))


@part("body", "insect", neck=-250, arm=(72, -210), leg=44, back=-206)
def insect(c):
    c.add(c.solid(ring(0, -30, 92, 74), SKIN, *[line(f"M-110 {y}Q0 {y + 26} 110 {y}", SKIN_D, 7) for y in (-66, -34, -2)]))
    c.body(sym([(0, -268), (62, -252), (92, -196), (62, -124), (30, -92), (0, -88)]))
    belly(c, [(0, -232), (30, -214), (38, -176), (20, -128), (0, -118)])


@part("body", "egg", neck=-250, arm=(104, -170), leg=60, back=-160)
def egg(c):
    c.body(sym([(0, -272), (68, -240), (124, -130), (116, -20), (58, 26), (0, 32)]))
    c.over(c.solid("M-122 -96L-82 -122L-48 -92L-12 -124L26 -92L62 -122L122 -92L118 -12Q60 38 0 34Q-60 38 -118 -12Z", WHITE, shade=(-16, -10)))


@part("body", "mouthbelly", neck=-230, arm=(136, -176), leg=76, back=-160)
def mouthbelly(c):
    c.body(sym([(0, -252), (90, -234), (156, -150), (146, -38), (76, 24), (0, 32)]))
    c.over(c.solid("M-108 -140Q0 -94 108 -140Q112 -20 0 -14Q-112 -20 -108 -140Z", WHITE, path("M-200 -200H200V40H-200Z", DARK, 0), oval(0, -6, 66, 46, PINK, 0), line("M0 -42V0", PINK_D, 6), teeth(-106, 106, -142, 9, 36, WHITE, 5, 24), shade=(0, 0)), teeth(-78, 78, -44, 6, -26, WHITE, 5, 26))


@part("body", "robe", neck=-254, arm=(96, -212), leg=46, back=-196)
def robe(c):
    c.body(sym([(0, -270), (64, -262), (108, -206), (104, -90), (150, 34), (112, 22), (82, 52), (46, 26), (0, 50)]), TWO, line("M-40 -50Q-60 0 -78 40M44 -50Q60 0 80 40M0 -60V40", TWO_D, 7))
    c.over(c.solid("M-106 -104Q0 -80 106 -104L108 -74Q0 -50 -108 -74Z", WOOD, shade=(0, -6)), line("M20 -78L34 -10M30 -78L52 -16", INK, 13), line("M20 -78L34 -10M30 -78L52 -16", WOOD_L, 5), path("M-54 -262L0 -150L54 -262L30 -268L0 -210L-30 -268Z", TWO_L, 6))


@part("body", "crystal", neck=-244, arm=(118, -190), leg=56, back=-180)
def crystal(c):
    c.body(sharp([(0, -262), (70, -252), (134, -196), (116, -90), (70, 24), (-70, 24), (-116, -90), (-134, -196), (-70, -252)]), SKIN,
           path("M-70 -252L0 -262L70 -252L40 -180H-40Z", SKIN_L, 0), path("M134 -196L116 -90L70 24L36 -70L40 -180Z", SKIN_D, 0), path("M-134 -196L-70 -252L-40 -180L-36 -70Z", SKIN_L, 0))
    c.over(line("M-134 -196L-40 -180H40L134 -196M-40 -180L-36 -70L-70 24M40 -180L36 -70L70 24M-36 -70H36M-36 -70L-116 -90M36 -70L116 -90", SKIN_D, 5), path("M0 -164L24 -126L0 -86L-24 -126Z", GLOW, 5), path("M0 -164L0 -86L-24 -126Z", GLOW_L, 0))


@part("body", "turtle", neck=-222, arm=(134, -150), leg=82, back=-150)
def turtle(c):
    c.back(c.solid(sym([(0, -262), (104, -236), (186, -140), (176, -30), (96, 26), (0, 30)]), TWO_D, both(line("M40 -262L70 -190L180 -150M150 -60L196 -30", INK, 6))))
    c.body(sym([(0, -232), (76, -212), (136, -130), (126, -30), (64, 24), (0, 30)]))
    c.over(c.solid(sym([(0, -196), (60, -178), (100, -106), (88, -28), (0, 8)]), BONE, line("M0 -200V10M-110 -138Q0 -118 110 -138M-110 -88Q0 -68 110 -88M-110 -38Q0 -18 110 -38", BONE_D, 6), w=6))


@part("body", "tree", neck=-258, arm=(96, -196), leg=58, back=-190)
def tree(c):
    c.body(sharp([(-58, -276), (-20, -262), (10, -284), (50, -268), (88, -226), (84, -120), (104, -30), (140, 34), (70, 22), (30, 42), (-34, 24), (-82, 40), (-132, 30), (-100, -40), (-86, -130), (-92, -220)]), WOOD,
           line("M-50 -260Q-30 -140 -62 10M-6 -256Q16 -200 4 -160M44 -254Q30 -120 66 10M6 -50Q0 -10 10 30", WOOD_D, 7))
    c.over(oval(0, -104, 28, 40, WOOD_D), oval(4, -100, 15, 25, DARK, 0), c.glow(4, -100, 22, GLOW, 1), *[oval(x, y, r, r * .8, TWO, 5) for x, y, r in ((-76, -196, 22), (-54, -210, 15), (78, -66, 18), (62, -50, 12))])


@part("body", "blades", neck=-246, arm=(112, -206), leg=52, back=-190)
def scales(c):
    c.body(sym([(0, -264), (72, -254), (124, -204), (104, -110), (84, -30), (76, 14), (0, 28)]), SKIN,
           *[line(f"M{x - 17} {y}Q{x} {y + 24} {x + 17} {y}", SKIN_D, 5) for r, y in enumerate(range(-250, 20, 22)) for x in range(-136 + r % 2 * 17, 140, 34)])
    c.over(both(*[c.horn([(x, y), (x + 34, y - 16)], 26, BONE) for x, y in ((104, -140), (90, -92), (80, -44))]))


# --- Muster: großflächig gezeichnet, zugeschnitten werden sie für jeden Körper beim Bauen.

@part("pattern", "spots")
def pat_spots(c):
    c.add(spots(3, 46, (-170, -270, 170, 40), (7, 19), SKIN_D))


@part("pattern", "bigspots")
def pat_big(c):
    c.add(*[oval(x, y, r, r * .85, TWO_D, 0) + oval(x, y, r * .6, r * .5, TWO, 0) for x, y, r in ((-118, -190, 26), (-130, -84, 32), (108, -208, 30), (132, -110, 24), (110, -18, 30), (-84, 6, 24), (-62, -236, 18), (52, -240, 15), (20, 14, 20))])


@part("pattern", "stripes")
def pat_stripes(c):
    c.add(both(*[path(f"M190 {y - 18}Q120 {y - 12} 62 {y + 12}Q120 {y + 14} 190 {y + 14}Z", SKIN_D, 0) for y in range(-236, 50, 46)]))


@part("pattern", "bands")
def pat_bands(c):
    c.add(*[path(f"M-200 {y}Q0 {y + 34} 200 {y}V{y + 20}Q0 {y + 54} -200 {y + 20}Z", TWO, 0) for y in range(-286, 40, 52)])


@part("pattern", "scales")
def pat_scales(c):
    c.add(*[line(f"M{x - 20} {y}Q{x} {y + 28} {x + 20} {y}", SKIN_D, 5) for r, y in enumerate(range(-290, 50, 25)) for x in range(-200 + r % 2 * 20, 210, 40)])


@part("pattern", "runes")
def pat_runes(c):
    for x, y, d in ((-112, -196, "M0 -20V20M0 -20L14 -6L0 6"), (114, -190, "M-10 -20V20M10 -20V20M-10 -4L10 6"), (-124, -96, "M-12 -16L12 16M12 -16L-12 16"), (126, -92, "M0 -20V20M-12 -8L0 -20L12 -8"), (-94, -12, "M-10 20V-20L10 0L-10 10"), (96, -10, "M0 20V-4M-14 -20L0 -4L14 -20"), (-44, -238, "M0 -14V14M-10 0H10"), (46, -238, "M-8 -14L8 0L-8 14")):
        c.add(c.glow(x, y, 36, GLOW, .6), group(line(d, GLOW, 7), move=(x, y)))


@part("pattern", "lava")
def pat_lava(c):
    d = "M-170 -210L-112 -186L-96 -140L-130 -96L-88 -52L-104 0L-60 40M-96 -140L-52 -128M170 -226L112 -190L122 -130L84 -96L112 -40L76 -4L88 40M122 -130L170 -110M-30 -280L-14 -238L-44 -214M40 -270L30 -232"
    c.add(line(d, GLOW_D, 17), line(d, GLOW, 9), line(d, GLOW_L, 3))


@part("pattern", "patches")
def pat_patches(c):
    for x, y, t in ((-106, -160, -12), (104, -60, 15), (70, -222, 8), (-80, -20, 20)):
        c.add(group(path("M-30 -26H30V26H-30Z", TWO, 4), line("M-36 -14H-24M-36 10H-24M24 -14H36M24 10H36M-14 -32V-20M12 -32V-20M-14 20V32M12 20V32", INK, 4), move=(x, y), turn=t))


@part("pattern", "stars")
def pat_stars(c):
    rng = random.Random(12)
    for _ in range(26):
        c.add(group(path("M0 -14Q2 -2 14 0Q2 2 0 14Q-2 2 -14 0Q-2 -2 0 -14Z", TWO_L, 0), move=(rng.uniform(-160, 160), rng.uniform(-264, 30)), scale=rng.uniform(.6, 1.5)))


@part("pattern", "warpaint")
def pat_warpaint(c):
    c.add(both(line("M54 -244Q104 -210 62 -176Q110 -150 70 -116", GLOW, 14), line("M166 -96L92 -84M166 -62L96 -54", GLOW, 14)))


@part("pattern", "moss")
def pat_moss(c):
    c.add(path("M-220 -320H220V-214Q190 -170 164 -206Q150 -160 122 -210Q96 -226 84 -190Q66 -160 48 -214Q20 -240 -6 -210Q-22 -180 -40 -214Q-66 -232 -84 -180Q-100 -150 -120 -196Q-150 -220 -166 -160Q-190 -150 -220 -190Z", TWO_D, 0), path("M-220 -320H220V-236Q180 -196 150 -228Q116 -200 90 -232Q50 -250 20 -236Q-30 -226 -60 -240Q-100 -216 -130 -232Q-170 -200 -220 -220Z", TWO, 0))


@part("pattern", "circuits")
def pat_circuits(c):
    d = "M-170 -180H-110L-90 -160V-110L-120 -80V-20M-90 -240V-200L-60 -180M170 -200H116L96 -180V-130L126 -100V-40L96 -10V40M120 -180H170M-120 -50H-170"
    c.add(line(d, SKIN_D, 11), line(d, GLOW, 5), *[oval(x, y, 8, 8, GLOW, 4) for x, y in ((-90, -110), (-120, -20), (-60, -180), (96, -130), (126, -40))])
