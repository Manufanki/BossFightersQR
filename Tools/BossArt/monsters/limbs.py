"""Arme, Beine, Rücken und Schwänze."""
from kit import *


def claws(c, x, y, turn, size=1, tone=BONE, count=3):
    return group(*[c.horn([(k, 0), (k * 1.25, 24), (k * .9 - 2, 44)], 19, tone) for k in [(i - (count - 1) / 2) * 20 for i in range(count)]], move=(x, y), turn=turn, scale=size)


def fist(c, x, y, r, tone=SKIN):
    shade = SHADES[tone][0]
    return c.ball(x, y, r, r * .94, tone, line(f"M{x - r * .4} {y + r * .1}v{r * .7}M{x} {y + r * .15}v{r * .8}M{x + r * .4} {y + r * .1}v{r * .7}", shade, 6))


# --- Arme: rechte Seite, Schulter bei (0, 0), nach außen positiv.

@part("arm", "clawdown")
def arm_claw(c):
    c.add(claws(c, 92, 174, -6), c.solid(taper([(-16, 0), (62, 30), (94, 100), (90, 176)], 66, 50), SKIN), line("M70 168Q92 184 112 168", SKIN_D, 6))


@part("arm", "clawup")
def arm_clawup(c):
    c.add(claws(c, 142, -126, 190), c.solid(taper([(-16, 6), (70, 46), (132, 0), (140, -116)], 64, 50), SKIN))


@part("arm", "fist")
def arm_fist(c):
    c.add(c.solid(taper([(-20, -4), (70, 24), (112, 104)], 82, 62), SKIN), fist(c, 116, 138, 53))


@part("arm", "flex")
def arm_flex(c):
    c.add(c.solid(blob([(-26, -30), (40, -44), (96, -34), (116, -96), (164, -92), (162, 10), (110, 40), (30, 38), (-22, 30)]), SKIN, line("M62 -24Q84 -44 104 -22", SKIN_D, 6)), fist(c, 142, -118, 42))


@part("arm", "tentacle")
def arm_tentacle(c):
    p = [(-16, 0), (80, 50), (150, 20), (166, -60), (206, -96), (232, -64), (212, -42)]
    c.add(c.solid(taper(p, 62, 12, .8), SKIN), *[oval(x, y, r, r, TWO, 4) for x, y, r in ((40, 52, 9), (82, 64, 9), (124, 58, 8), (160, 32, 7), (180, -10, 6), (184, -52, 5))])


@part("arm", "twotentacles")
def arm_two(c):
    c.add(c.solid(taper([(-16, 20), (60, 90), (130, 110), (176, 170), (150, 200)], 46, 9), SKIN), c.solid(taper([(-16, -10), (90, 0), (140, -60), (210, -70), (214, -36)], 52, 10), SKIN))


@part("arm", "pincer")
def arm_pincer(c):
    c.add(c.solid(taper([(-16, 0), (76, 34), (126, -20)], 46, 38), SKIN))
    c.add(group(c.solid("M-20 30Q-56 -20 -30 -76Q-10 -112 26 -116Q-2 -76 6 -44L18 -58Q14 -94 42 -110Q70 -60 50 -10Q36 26 10 36Z", TWO, line("M4 -40L2 -4", TWO_D, 7)), move=(138, -38), turn=10, scale=1.05))


@part("arm", "blade")
def arm_blade(c):
    c.add(c.solid(taper([(-16, 0), (66, 30), (120, 0)], 54, 42), SKIN), c.solid("M100 26Q96 -90 180 -196Q206 -90 150 24Q126 46 100 26Z", METAL, path("M118 20Q116 -80 180 -196Q160 -80 130 24Z", METAL_L, 0)), oval(122, 16, 27, 24, SKIN))


@part("arm", "sword")
def arm_sword(c):
    c.add(group(c.solid("M-17 0L-20 -170L0 -206L20 -170L17 0Z", METAL, path("M-20 -170L0 -206V0H-17Z", METAL_L, 0)), path("M-44 -4H44V16H-44Z", GOLD), path("M-10 16H10V54H-10Z", WOOD), oval(0, 60, 13, 13, GOLD), move=(150, 8), turn=14))
    c.add(c.solid(taper([(-16, 0), (70, 54), (136, 36)], 58, 46), SKIN), fist(c, 144, 34, 33))


@part("arm", "club")
def arm_club(c):
    c.add(group(c.solid("M-13 40L-34 -140Q-30 -190 4 -192Q40 -188 38 -138L13 40Z", WOOD, line("M-8 -150L-4 -40M16 -160L10 -80", WOOD_D, 6)), *[poly([(x - 9, y), (x + 9, y + 6), (x + s * 24, y - 16)], METAL_L, 5) for x, y, s in ((-34, -130, -1), (36, -140, 1), (-30, -90, -1), (32, -96, 1))], move=(148, 20), turn=12))
    c.add(c.solid(taper([(-16, 0), (70, 54), (134, 40)], 62, 48), SKIN), fist(c, 144, 38, 35))


@part("arm", "axe")
def arm_axe(c):
    c.add(group(path("M-9 70V-170H9V70Z", WOOD), c.solid("M6 -166Q60 -196 84 -150Q96 -110 70 -76Q40 -100 6 -96Z", METAL, path("M62 -190Q120 -130 60 -60L70 -76Q92 -120 62 -176Z", METAL_L, 0)), c.solid("M-6 -150L-44 -132L-6 -112Z", METAL), move=(142, 16), turn=6))
    c.add(c.solid(taper([(-16, 0), (66, 50), (132, 36)], 60, 46), SKIN), fist(c, 142, 32, 33))


@part("arm", "staff")
def arm_staff(c):
    c.add(c.glow(160, -158, 100, GLOW, .8), path("M134 214L150 -120H166L152 214Z", WOOD), path("M140 -112Q112 -160 138 -190M176 -112Q206 -160 182 -190", "none", 20), line("M140 -112Q112 -160 138 -190M176 -112Q206 -160 182 -190", WOOD_L, 8), oval(160, -156, 27, 27, GLOW), oval(151, -165, 8, 8, GLOW_L, 0))
    c.add(c.solid(taper([(-16, 0), (64, 46), (138, 30)], 54, 42), SKIN), fist(c, 147, 28, 30))


@part("arm", "shield")
def arm_shield(c):
    c.add(c.solid(taper([(-16, 0), (50, 40), (90, 60)], 58, 46), SKIN), c.solid("M28 -56Q104 -86 180 -56V34Q172 122 104 158Q36 122 28 34Z", TWO, path("M90 -90H118V170H90Z", METAL, 0), path("M10 22H200V50H10Z", METAL, 0)), oval(104, 36, 26, 26, GOLD), oval(97, 29, 8, 8, GOLD_L, 0))


@part("arm", "wing")
def arm_wing(c):
    c.add(c.solid("M-22 -22Q70 -60 168 -110Q226 -130 236 -96Q214 -92 222 -58Q192 -62 194 -24Q164 -32 160 8Q130 -4 120 36Q88 16 74 54Q20 44 -20 34Z", SKIN, path("M10 10Q90 -20 180 -80Q150 0 76 34Z", SKIN_D, 0), line("M60 20L150 -60M100 16L186 -74", SKIN_L, 5)))


@part("arm", "bone")
def arm_bone(c):
    for a, b in (((0, 0), (78, 48)), ((78, 48), (120, 142))):
        c.add(c.solid(taper([a, b], 24, 24), BONE, shade=(-4, -5)))
    c.add(c.ball(78, 48, 18, 18, BONE), c.ball(0, 0, 20, 20, BONE), *[c.solid(taper(p, 15, 8), BONE, shade=(-2, -2), w=5) for p in ([(114, 140), (92, 176), (94, 206)], [(120, 144), (120, 186), (124, 220)], [(126, 140), (146, 174), (154, 202)])], c.ball(120, 144, 17, 15, BONE))


@part("arm", "rock")
def arm_rock(c):
    c.add(c.solid(sharp([(-30, -40), (34, -52), (72, -10), (62, 40), (6, 52), (-34, 24)]), SKIN, light=True), c.solid(sharp([(52, 24), (104, 22), (126, 70), (104, 108), (62, 100), (44, 62)]), SKIN), c.solid(sharp([(66, 96), (128, 84), (176, 128), (164, 190), (104, 208), (56, 174)]), SKIN, cracks(4, 2, (80, 110, 150, 180), SKIN_D)))


@part("arm", "slime")
def arm_slime(c):
    c.add(c.solid(blob([(-26, -26), (50, -14), (104, 26), (150, 20), (176, 48), (160, 84), (120, 82), (112, 130), (96, 82), (64, 56), (50, 96), (34, 48), (-22, 30)]), SKIN, oval(140, 40, 9, 7, SKIN_L, 0), oval(20, -4, 12, 7, SKIN_L, 0, 15)))


@part("arm", "furpaw")
def arm_fur(c):
    c.add(claws(c, 104, 182, -8, .9), c.solid(furry([(-26, -34), (40, -26), (106, 26), (138, 110), (134, 176), (96, 196), (62, 168), (66, 104), (20, 48), (-26, 34)], 14, 14, 5, 3), SKIN))


@part("arm", "robot")
def arm_robot(c):
    c.add(c.solid("M-20 -18H70V18H-20Z", METAL, line("M4 -20V20M26 -20V20M48 -20V20", METAL_D, 5), shade=(0, -10)), c.solid("M66 0L102 6L110 104H78Z", METAL, shade=(-8, 0)), c.ball(82, 4, 30, 30, TWO), c.solid("M62 104H126V134H62Z", METAL, shade=(-4, -8)), both("") + path("M62 134L50 178L76 200L72 168L84 134ZM126 134L138 178L112 200L116 168L104 134Z", METAL_D), oval(82, 4, 10, 10, GLOW, 4))


@part("arm", "torch")
def arm_torch(c):
    c.add(c.glow(158, -120, 110, GLOW, .8), group(path("M-10 60L-16 -80H16L10 60Z", WOOD), path("M-22 -94H22V-70H-22Z", METAL), move=(146, 10), turn=5), c.solid(blob([(128, -88), (122, -126), (144, -152), (150, -204), (176, -158), (190, -124), (184, -88), (156, -76)]), GLOW), path(blob([(146, -94), (144, -120), (160, -150), (172, -116), (168, -92)]), GLOW_L, 0))
    c.add(c.solid(taper([(-16, 0), (66, 50), (136, 34)], 56, 44), SKIN), fist(c, 144, 32, 31))


@part("arm", "little")
def arm_little(c):
    c.add(c.solid(taper([(-14, 0), (40, 14), (60, 54)], 42, 30), SKIN), *[c.horn([(x, 54), (x + 3, 76)], 13, BONE, w=5) for x in (48, 62, 76)], c.ball(62, 52, 23, 18, SKIN))


@part("arm", "vine")
def arm_vine(c):
    p = [(-14, 0), (60, -20), (100, 40), (160, 50), (190, -10), (230, -30)]
    c.add(c.solid(taper(p, 40, 10), TWO), *[c.horn([(x, y), (x + a, y + b)], 15, BONE, w=5) for x, y, a, b in ((34, -24, 0, -26), (84, 2, 24, -14), (120, 62, -4, 26), (172, 38, 22, 12))], group(c.solid("M0 0Q-30 -26 0 -70Q30 -26 0 0Z", SKIN), move=(226, -28), turn=60), group(c.solid("M0 0Q-22 -20 0 -52Q22 -20 0 0Z", SKIN), move=(150, 42), turn=-20))


@part("arm", "cannon")
def arm_cannon(c):
    c.add(c.solid(taper([(-16, 0), (50, 30)], 60, 52), SKIN), group(c.glow(128, 0, 50, GLOW, .9), c.solid("M-34 -40H84V-50H112V50H84V40H-34Q-56 0 -34 -40Z", METAL, line("M0 -50V50M52 -50V50", METAL_D, 7)), oval(112, 0, 16, 50, METAL_D), oval(112, 0, 9, 34, GLOW, 5), move=(76, 40), turn=-12))


# --- Beine: height ist ihre Höhe. Ein Bein wird gespiegelt; mit single ist es der ganze Unterbau.

def toes(c, x, y, tone=BONE, width=26):
    return "".join(c.solid(f"M{n(x + k - 11)} {y}Q{n(x + k - 10)} {y - 24} {n(x + k)} {y - 24}Q{n(x + k + 10)} {y - 24} {n(x + k + 11)} {y}Z", tone, w=5, shade=(-3, -3)) for k in (-width, 0, width))


@part("leg", "stump", height=120)
def leg_stump(c):
    c.add(c.solid("M-46 -40H44Q52 40 62 84Q68 120 50 120H-46Q-60 118 -54 84Q-44 40 -46 -40Z", SKIN), toes(c, 0, 120, width=32))


@part("leg", "claw", height=140)
def leg_claw(c):
    c.add(c.solid(blob([(-40, -36), (36, -36), (54, 20), (30, 70), (36, 104), (62, 138), (-34, 138), (-20, 100), (-30, 50), (-50, 10)]), SKIN), *[c.horn([(x, 122), (x + 10, 142)], 26, BONE, w=5) for x in (-20, 10, 40)])


@part("leg", "bird", height=150)
def leg_bird(c):
    c.add(c.solid(furry([(-36, -40), (36, -40), (40, 20), (12, 52), (-12, 52), (-40, 20)], 9, 3, 5), SKIN), line("M0 46L10 90L0 140M0 138L-34 148M0 138L40 148M0 138L6 149", INK, 21), line("M0 46L10 90L0 140M0 138L-34 148M0 138L40 148M0 138L6 149", GOLD, 9))


@part("leg", "goat", height=160)
def leg_goat(c):
    c.add(c.solid(furry([(-42, -40), (40, -40), (52, 20), (26, 66), (38, 104), (30, 134), (-10, 134), (-8, 100), (-26, 60), (-48, 10)], 10, 8, 6), SKIN), c.solid("M-16 130H36L48 160H-22Z", BONE, line("M12 136V160", BONE_D, 5), shade=(-6, -4)))


@part("leg", "boot", height=130)
def leg_boot(c):
    c.add(c.solid("M-34 -40H34V60H-34Z", TWO), c.solid("M-40 44H38V86Q66 92 74 130H-42Z", WOOD, path("M-50 42H50V60H-50Z", WOOD_D, 0), path("M-50 118H90V140H-50Z", "#33202a", 0)))


@part("leg", "armor", height=140)
def leg_armor(c):
    c.add(c.solid("M-34 -40H34L40 30H-38Z", METAL), c.solid("M-32 44H34L44 112Q62 120 66 140H-42Z", METAL, line("M0 60V110", METAL_D, 6)), c.ball(0, 38, 34, 28, METAL), oval(0, 36, 9, 9, GOLD, 5))


@part("leg", "bone", height=150)
def leg_bone(c):
    c.add(c.solid(taper([(0, -20), (10, 62)], 26, 24), BONE, shade=(-4, -3)), c.solid(taper([(10, 62), (2, 132)], 24, 20), BONE, shade=(-4, -3)), c.ball(10, 62, 19, 18, BONE), c.solid("M-20 150Q-16 122 6 122Q40 128 56 150Z", BONE, line("M20 132V150M36 138V150", BONE_D, 5), shade=(-3, -5)))


@part("leg", "rock", height=120)
def leg_rock(c):
    c.add(c.solid(sharp([(-44, -34), (40, -40), (54, 20), (34, 52), (-40, 50), (-54, 10)]), SKIN), c.solid(sharp([(-46, 44), (38, 40), (62, 84), (68, 120), (-56, 120), (-60, 80)]), SKIN, cracks(6, 2, (-40, 60, 40, 110), SKIN_D)))


@part("leg", "robot", height=140)
def leg_robot(c):
    c.add(c.solid("M-16 -30H16V104H-16Z", METAL, line("M-20 10H20M-20 34H20M-20 58H20", METAL_D, 6)), c.ball(0, 76, 24, 24, TWO), c.solid("M-44 140Q-42 104 0 104Q50 104 58 140Z", METAL))


@part("leg", "web", height=110)
def leg_web(c):
    c.add(c.solid(taper([(0, -30), (16, 30), (4, 96)], 52, 30), SKIN), c.solid("M-8 84Q28 74 50 90L84 110L56 106L44 114L28 106L8 114L-4 106L-34 110Q-28 90 -8 84Z", TWO))


@part("leg", "serpent", height=130, single=True)
def leg_serpent(c):
    c.add(c.solid(taper([(70, 96), (190, 100), (236, 60), (206, 30)], 52, 8), SKIN))
    c.add(c.solid("M-76 -40H76Q100 30 150 62Q176 84 160 112Q140 132 0 132Q-140 132 -160 112Q-176 84 -150 62Q-100 30 -76 -40Z", SKIN, path("M-40 -50H40Q50 40 86 80Q96 110 70 140H-70Q-96 110 -86 80Q-50 40 -40 -50Z", TWO, 0), line("M-60 10Q0 28 60 10M-74 46Q0 68 74 46M-92 84Q0 108 92 84", TWO_D, 6)))


@part("leg", "octopus", height=130, single=True)
def leg_octopus(c):
    for p in ([(40, 0), (150, 20), (200, 90), (240, 110), (250, 76)], [(20, 20), (90, 60), (120, 110), (176, 124)]):
        c.add(both(c.solid(taper(p, 66, 11), SKIN)))
    c.add(both(c.solid(taper([(0, 0), (30, 60), (28, 110), (62, 126)], 62, 14), SKIN)), *[both(oval(x, y, 6, 6, TWO, 4)) for x, y in ((118, 34), (160, 62), (186, 96), (76, 76), (100, 104))])
    c.add(c.solid(sym([(0, -40), (80, -36), (84, 10), (40, 38), (0, 30)]), SKIN, w=0, shade=(0, 0), light=False))


@part("leg", "spider", height=150, single=True)
def leg_spider(c):
    for p in ([(40, 0), (130, -70), (190, -20), (246, 146)], [(40, 10), (130, -14), (160, 40), (186, 148)], [(30, 20), (90, 20), (112, 70), (110, 150)]):
        c.add(both(c.solid(taper(p, 32, 7, .8), SKIN, shade=(-5, -5))))
    c.add(c.ball(0, 4, 84, 50, SKIN))


@part("leg", "ghost", height=120, single=True)
def leg_ghost(c):
    c.add(c.glow(20, 90, 120, GLOW, .4), c.solid("M-84 -40H84Q84 40 40 76Q24 100 60 114Q-20 130 -40 78Q-80 40 -84 -40Z", SKIN, path("M-60 -40Q-50 30 -16 70Q-60 30 -84 -40Z", SKIN_L, 0)))


@part("leg", "wheel", height=120, single=True)
def leg_wheel(c):
    c.add(c.solid("M-64 -36H64L36 50H-36Z", METAL), c.ball(0, 58, 62, 62, WOOD), oval(0, 58, 42, 42, WOOD_L), *[group(line("M0 0V-42", WOOD_D, 8), move=(0, 58), turn=a) for a in range(0, 360, 60)], oval(0, 58, 15, 15, GOLD))


@part("leg", "puddle", height=80, single=True)
def leg_puddle(c):
    c.add(c.solid(blob([(-90, -40), (90, -40), (120, 20), (196, 40), (210, 70), (120, 82), (0, 80), (-120, 82), (-206, 68), (-190, 40), (-120, 20)]), SKIN, oval(-120, 50, 18, 8, SKIN_L, 0), oval(140, 56, 12, 6, SKIN_L, 0)), c.ball(214, 74, 12, 8, SKIN), c.ball(-222, 76, 10, 6, SKIN))


@part("leg", "roots", height=120, single=True)
def leg_roots(c):
    for p, a in (([(50, -10), (120, 40), (190, 70), (230, 116)], 54), ([(20, 0), (70, 60), (110, 118)], 50)):
        c.add(both(c.solid(taper(p, a, 9), WOOD)))
    c.add(c.solid(taper([(0, -20), (-6, 50), (8, 118)], 90, 14), WOOD, line("M-16 -20Q-10 30 -4 80M14 -20Q12 20 8 60", WOOD_D, 6)))


@part("leg", "quad", height=130, single=True)
def leg_quad(c):
    for x in (170, 92):
        c.add(both(c.solid(f"M{x - 34} -10H{x + 30}L{x + 26} 84L{x + 36} 130H{x - 36}L{x - 28} 84Z", SKIN), toes(c, x, 130, width=22)))
    c.add(c.solid(sym([(0, -44), (110, -40), (212, -6), (196, 52), (90, 60), (0, 54)]), SKIN))


# --- Rücken: hinter allem. Mitte bei (0, 0), ganz gezeichnet.

@part("back", "batwings")
def back_bat(c):
    c.add(both(c.solid("M20 20Q80 -60 150 -120Q190 -220 250 -290Q280 -200 380 -150Q350 -90 372 -10Q320 -40 282 30Q240 -10 196 66Q160 10 110 76Q70 20 20 60Z", TWO, line("M150 -120L282 30M150 -120L372 -10M150 -120L196 66M150 -120L110 76", TWO_D, 7)), c.solid(taper([(10, 40), (90, -50), (150, -120), (250, -290)], 34, 9), SKIN, shade=(-4, -6))))


@part("back", "featherwings")
def back_feather(c):
    feathers = [([(70, -40), (200, -130), (330, -230)], 60), ([(70, -30), (210, -90), (360, -150)], 60), ([(60, -10), (200, -40), (350, -66)], 58), ([(50, 10), (180, 14), (306, 14)], 56), ([(40, 30), (140, 60), (236, 80)], 52)]
    c.add(both(*[c.solid(taper([p[0], p[1], p[2]], w, 20, 2.2), TWO, line(f"M{p[0][0]} {p[0][1]}L{p[2][0] - 20} {p[2][1] + 8}", TWO_D, 5)) for p, w in feathers], c.solid(blob([(10, 30), (40, -60), (150, -140), (190, -120), (150, -50), (90, 40)]), TWO)))


@part("back", "insectwings")
def back_insect(c):
    c.add(both(f'<g opacity="0.85">{path(blob([(10, 10), (120, -130), (270, -220), (340, -170), (260, -60), (120, 10)]), GLOW_L)}{path(blob([(10, 20), (140, 20), (260, 50), (270, 110), (170, 120), (60, 70)]), GLOW_L)}</g>', line("M20 6Q160 -80 320 -170M70 -30Q170 -130 260 -200M100 -40Q200 -60 260 -76M30 30Q140 50 250 84", GLOW_D, 5)))


@part("back", "spikes")
def back_spikes(c):
    c.add(both(*[c.horn(p, a, BONE, rings=2) for p, a in (([(30, 40), (170, 70), (226, 60)], 56), ([(40, 0), (180, -40), (236, -76)], 60), ([(30, -30), (140, -120), (180, -180)], 58), ([(14, -40), (60, -160), (74, -226)], 54))]))


@part("back", "cape")
def back_cape(c):
    c.add(c.solid(sym([(0, -80), (90, -76), (140, 20), (190, 200), (150, 180), (118, 226), (70, 192), (30, 232), (0, 200)]), TWO, both(line("M60 -40Q90 90 104 200M20 0V200", TWO_D, 8))), c.solid("M-96 -70Q-120 -130 -90 -150Q-40 -110 0 -110Q40 -110 90 -150Q120 -130 96 -70Z", TWO_D))


@part("back", "shell")
def back_shell(c):
    c.add(c.solid(sym([(0, -130), (120, -110), (214, 0), (200, 120), (100, 180), (0, 186)]), TWO, line("M0 -130V190M-80 -110L-90 180M80 -110L90 180M-220 -20Q0 -60 220 -20M-220 90Q0 60 220 90", TWO_D, 9)))


@part("back", "tentacles")
def back_tentacles(c):
    for p in ([(20, 30), (150, 80), (230, 20), (310, 60), (340, 20)], [(20, 0), (160, -20), (210, -110), (300, -110), (316, -70)], [(10, -20), (90, -110), (80, -200), (150, -250), (186, -220)]):
        c.add(both(c.solid(taper(p, 56, 10), SKIN_D)))


@part("back", "crystals")
def back_crystals(c):
    for a, l, w in ((-72, 250, 62), (-42, 290, 70), (-14, 270, 66), (14, 280, 66), (42, 270, 70), (72, 250, 62)):
        c.add(group(c.solid(sharp([(-w / 2, 0), (-w / 2, -l + 60), (0, -l), (w / 2, -l + 60), (w / 2, 0)]), GLOW, path(sharp([(0, 0), (0, -l), (w / 2, -l + 60), (w / 2, 0)]), GLOW_D, 0)), move=(0, 40), turn=a))


@part("back", "flames")
def back_flames(c):
    c.add(c.glow(0, -40, 330, GLOW, .5), c.solid(blob([(-130, 130), (-210, 60), (-250, -60), (-190, -20), (-200, -160), (-130, -90), (-80, -250), (-20, -140), (40, -280), (90, -130), (170, -200), (180, -60), (256, -90), (220, 50), (140, 130)]), GLOW), path(blob([(-90, 120), (-150, 30), (-120, -40), (-70, -30), (-40, -140), (10, -60), (60, -150), (90, -30), (150, -50), (140, 60), (80, 120)]), GLOW_L, 0))


@part("back", "fin")
def back_fin(c):
    c.add(both(c.solid("M10 60L60 -20L160 -210L176 -130L246 -150L232 -70L300 -60L256 0L300 60L200 60L150 110Z", TWO, line("M40 40L160 -200M60 40L240 -140M80 50L292 -54M90 70L290 58", TWO_D, 7))))


@part("back", "backpack")
def back_pack(c):
    c.add(c.solid("M-120 -90Q0 -130 120 -90L134 100H-134Z", WOOD), both(c.solid("M112 -40H190V110H112Z", TWO, line("M112 10H190", TWO_D, 7)), line("M150 -40V-150", INK, 20), line("M150 -40V-150", METAL, 9), c.ball(150, -160, 18, 18, GLOW)), c.solid("M-60 -120V-210H-20V-120Z", METAL, path("M-70 -210H-10V-190H-70Z", METAL_D, 0)), *[oval(x, y, r, r, GREY, 5) for x, y, r in ((-40, -236, 20), (-10, -266, 26), (-50, -290, 18))])


@part("back", "leaves")
def back_leaves(c):
    for a, l, t in ((-100, 260, TWO_D), (100, 260, TWO_D), (-66, 300, TWO), (66, 300, TWO), (-32, 280, TWO_D), (32, 280, TWO_D), (0, 290, TWO)):
        c.add(group(c.solid(f"M0 0Q-74 {-l * .5} 0 {-l}Q74 {-l * .5} 0 0Z", t, line(f"M0 0V{-l + 30}M0 {-l * .35}L-30 {-l * .5}M0 {-l * .35}L30 {-l * .5}M0 {-l * .55}L-24 {-l * .7}M0 {-l * .55}L24 {-l * .7}", SHADES[TWO][0] if t == TWO else INK, 5)), move=(0, 50), turn=a))


@part("back", "swords")
def back_swords(c):
    for t in (-38, 38):
        c.add(group(c.solid("M-20 130V-180H20V130L0 170Z", METAL, path("M-20 130V-180H0V170Z", METAL_L, 0)), path("M-58 -196H58V-172H-58Z", GOLD), path("M-12 -250H12V-196H-12Z", WOOD), oval(0, -258, 17, 17, GLOW), move=(0, 30), turn=t))


@part("back", "aura")
def back_aura(c):
    c.add(c.glow(0, -20, 330, GLOW, .7), c.glow(0, -20, 220, GLOW_L, .6), *[group(path("M0 -22L7 -7L22 0L7 7L0 22L-7 7L-22 0L-7 -7Z", GLOW_L, 4), move=(240 * math.sin(a), -30 - 200 * math.cos(a)), scale=s) for a, s in ((-1.9, 1), (-1.2, 1.4), (-.6, .9), (0.55, 1.2), (1.15, 1), (1.8, 1.4))])


# --- Schwänze: hinter dem Körper, Ansatz bei (0, 0), nach rechts.

@part("tail", "dragon")
def tail_dragon(c):
    p = [(-10, -10), (110, 40), (210, 10), (236, -80), (190, -130)]
    c.add(c.solid("M176 -116L150 -190L214 -178L236 -120Z", TWO), c.solid(taper(p, 86, 18), SKIN))


@part("tail", "devil")
def tail_devil(c):
    p = [(0, 0), (120, 50), (200, -10), (190, -110), (240, -170)]
    c.add(line("M" + "L".join(f"{n(x)} {n(y)}" for x, y in curve(p)), INK, 32), line("M" + "L".join(f"{n(x)} {n(y)}" for x, y in curve(p)), SKIN, 18), group(c.solid("M0 -56L40 10Q0 -6 -40 10Z", GLOW), move=(246, -184), turn=40))


@part("tail", "scorpion")
def tail_scorpion(c):
    pts = [(40, 20), (106, 26), (168, 2), (212, -48), (226, -112), (200, -168)]
    c.add(c.horn([(196, -176), (140, -214), (96, -180)], 46, GLOW), *[c.ball(x, y, 40 - i * 2.6, 36 - i * 2.4, SKIN) for i, (x, y) in enumerate(pts)])


@part("tail", "fluffy")
def tail_fluffy(c):
    c.add(c.solid(furry([(-10, -30), (80, -20), (150, -60), (150, -140), (190, -210), (250, -190), (270, -110), (240, -10), (150, 50), (30, 50)], 17, 6, 6), SKIN, path(furry([(150, -140), (190, -210), (250, -190), (270, -110), (210, -120)], 12, 2), TWO, 0)))


@part("tail", "mace")
def tail_mace(c):
    c.add(c.solid(taper([(-10, 0), (110, 44), (196, 10), (226, -60)], 74, 28), SKIN), *[group(poly([(-11, -38), (11, -38), (0, -68)], BONE, 5), move=(232, -100), turn=a) for a in range(0, 360, 45)], c.ball(232, -100, 44, 44, SKIN_D))


@part("tail", "fish")
def tail_fish(c):
    c.add(c.solid("M196 -30Q210 -130 290 -150Q268 -80 300 -14Q240 -40 196 -10Z", TWO, line("M206 -30L276 -126M210 -20L280 -40", TWO_D, 6)), c.solid(taper([(-10, 0), (100, 40), (210, -24)], 92, 30), SKIN))


@part("tail", "rat")
def tail_rat(c):
    c.add(c.solid(taper([(0, 10), (100, 60), (190, 40), (210, -40), (270, -70), (310, -30)], 36, 6), TWO, *[line(f"M{x} -100V120", TWO_D, 4) for x in range(20, 320, 18)], shade=(-4, -6)))


@part("tail", "snake")
def tail_snake(c):
    c.add(c.solid(taper([(-10, 0), (110, 50), (200, 10), (200, -80), (240, -130)], 64, 38), TWO), c.ball(252, -152, 42, 32, TWO), line("M288 -148L312 -152M304 -150L316 -160M304 -150L318 -142", RED, 5), oval(256, -162, 8, 9, GLOW, 4), oval(256, -162, 2, 7, INK, 0))


@part("tail", "flame")
def tail_flame(c):
    c.add(c.glow(226, -130, 110, GLOW, .7), c.solid(taper([(-10, 0), (110, 46), (200, 6), (222, -70)], 72, 24), SKIN), c.solid(blob([(206, -60), (184, -110), (204, -140), (212, -208), (242, -156), (270, -168), (262, -100), (240, -58)]), GLOW), path(blob([(218, -76), (210, -110), (226, -146), (246, -112), (238, -76)]), GLOW_L, 0))


@part("tail", "peacock")
def tail_peacock(c):
    for a in (20, 48, 76, 104):
        c.add(group(c.solid("M-10 0L-16 -170Q-40 -210 0 -250Q40 -210 16 -170L10 0Z", TWO), oval(0, -206, 17, 20, GLOW, 5), oval(0, -202, 7, 8, INK, 0), move=(10, 20), turn=a))
