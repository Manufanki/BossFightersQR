"""Augen, Münder, Ohren und Kopfschmuck."""
from kit import *


# --- Augen: gezeichnet wird eines bei (0, 0), das Spiel spiegelt es. Mit single sitzt alles in der Mitte.

@part("eyes", "big")
def eye_big(c):
    c.add(oval(0, 0, 31, 33, WHITE), oval(-4, 3, 17, 18, GLOW, 4), oval(-4, 3, 8, 9, INK, 0), oval(-10, -5, 5, 5, WHITE, 0))


@part("eyes", "angry")
def eye_angry(c):
    c.add(oval(0, 2, 29, 27, WHITE), oval(-6, 6, 14, 15, GLOW, 4), oval(-6, 6, 6, 7, INK, 0), c.solid("M-40 -8L32 -38Q44 -28 38 -14L-30 12Z", SKIN_D, shade=(0, -5), light=False))


@part("eyes", "sleepy")
def eye_sleepy(c):
    c.add(oval(0, 0, 30, 28, WHITE), oval(-2, 10, 13, 13, GLOW, 4), oval(-2, 11, 6, 6, INK, 0), c.solid("M-34 4Q-34 -34 0 -34Q34 -34 34 4Z", SKIN, shade=(0, -8), light=False))


@part("eyes", "slit")
def eye_slit(c):
    c.add(path("M-36 10Q-14 -28 36 -24Q30 22 -4 22Q-24 22 -36 10Z", GLOW), path("M2 -22Q12 0 0 20Q-10 0 2 -22Z", INK, 0))


@part("eyes", "glowing")
def eye_glowing(c):
    c.add(c.glow(0, 0, 62, GLOW, .8), path("M-34 12Q-20 -18 34 -24Q30 16 -2 20Q-24 20 -34 12Z", GLOW, 5), path("M-16 8Q-4 -8 20 -12Q16 8 -2 11Z", GLOW_L, 0))


@part("eyes", "button")
def eye_button(c):
    c.add(oval(0, 0, 17, 20, INK, 0), oval(-6, -7, 6, 7, WHITE, 0))


@part("eyes", "cross")
def eye_cross(c):
    c.add(line("M-20 -20L20 20M20 -20L-20 20", INK, 15), line("M-20 -20L20 20M20 -20L-20 20", GLOW, 5))


@part("eyes", "goggle")
def eye_goggle(c):
    c.add(oval(0, 0, 37, 37, GOLD), oval(0, 0, 25, 25, GLOW, 5), path("M-16 -8Q-10 -20 4 -20L-12 4Z", GLOW_L, 0), *[oval(31 * math.cos(a), 31 * math.sin(a), 3, 3, GOLD_D, 0) for a in (0.8, 2.36, 3.93, 5.5)])


@part("eyes", "stalk")
def eye_stalk(c):
    c.add(c.solid(taper([(0, 20), (16, -40), (8, -96)], 30, 20), SKIN), c.ball(8, -112, 33, 32, WHITE), oval(4, -110, 15, 16, GLOW, 4), oval(4, -110, 7, 8, INK, 0))


@part("eyes", "hollow")
def eye_hollow(c):
    c.add(oval(0, 0, 30, 32, "#1d1420"), c.glow(0, 2, 24, GLOW, 1), oval(0, 2, 7, 7, GLOW_L, 0))


@part("eyes", "compound")
def eye_compound(c):
    c.add(c.solid(ring(0, 0, 35, 42), GLOW, *[line(f"M{-40 + k * 17} -46L{-10 + k * 17} 46M{40 - k * 17} -46L{10 - k * 17} 46", GLOW_D, 3) for k in range(6)], oval(-14, -20, 8, 10, GLOW_L, 0, 20)))


@part("eyes", "spiral")
def eye_spiral(c):
    p = [(math.cos(a * .6) * a * 1.15, math.sin(a * .6) * a * 1.15) for a in range(0, 23)]
    c.add(oval(0, 0, 32, 32, WHITE), line("M" + "L".join(f"{n(x)} {n(y)}" for x, y in p), GLOW_D, 5))


@part("eyes", "cyclops", single=True)
def eye_cyclops(c):
    c.add(c.ball(0, 0, 58, 54, WHITE), oval(0, 4, 31, 31, GLOW), oval(0, 4, 15, 17, INK, 0), oval(-12, -10, 9, 9, WHITE, 0), line("M-54 -46Q0 -84 54 -46", SKIN_D, 15))


@part("eyes", "three", single=True)
def eye_three(c):
    for x, y, s in ((-46, 6, .85), (46, 6, .85), (0, -46, 1)):
        c.add(group(oval(0, 0, 30, 30, WHITE), oval(0, 3, 15, 16, GLOW, 4), oval(0, 3, 7, 8, INK, 0), move=(x, y), scale=s))


@part("eyes", "spider", single=True)
def eye_spider(c):
    for x, y, r in ((-24, 4, 23), (24, 4, 23), (-62, -6, 15), (62, -6, 15), (-36, -40, 12), (36, -40, 12), (-10, -38, 9), (12, -38, 9)):
        c.add(oval(x, y, r, r, GLOW, 5), oval(x - r * .3, y - r * .35, r * .3, r * .3, GLOW_L, 0))


@part("eyes", "visor", single=True)
def eye_visor(c):
    c.add(c.glow(0, 0, 90, GLOW, .5), path("M-84 -18Q0 -36 84 -18L76 16Q0 2 -76 16Z", "#1d1420"), path("M-64 -10Q0 -24 64 -10L60 2Q0 -10 -60 2Z", GLOW, 0), oval(-30, -9, 12, 4, GLOW_L, 0))


@part("eyes", "patch", single=True)
def eye_patch(c):
    c.add(oval(-44, 0, 31, 31, WHITE), oval(-40, 3, 15, 16, GLOW, 4), oval(-40, 3, 7, 8, INK, 0), line("M-96 -30L10 -26L96 24", INK, 8), path("M12 -28Q46 -36 78 -20Q80 26 44 34Q12 22 12 -28Z", "#33202a"))


@part("eyes", "many", single=True)
def eye_many(c):
    for x, y, r in ((-52, 8, 24), (6, 14, 20), (54, 0, 26), (-22, -36, 19), (28, -46, 16), (-66, -40, 13)):
        c.add(oval(x, y, r, r, WHITE, 5), oval(x + r * .15, y + r * .1, r * .5, r * .5, GLOW, 3), oval(x + r * .15, y + r * .1, r * .22, r * .25, INK, 0))


# --- Münder: Mitte bei (0, 0), etwa 140 breit.

def maw(c, d, *inside):
    c.add(c.solid(d, WHITE, path("M-200 -200H200V200H-200Z", DARK, 0), *inside, shade=(0, 0), light=False))


@part("mouth", "grin")
def mouth_grin(c):
    maw(c, "M-74 -22Q0 6 74 -22Q62 38 0 40Q-62 38 -74 -22Z", oval(0, 42, 40, 20, PINK, 0), teeth(-72, 72, -24, 9, 22, WHITE, 3, 15))


@part("mouth", "fangs")
def mouth_fangs(c):
    c.add(line("M-66 -8Q-34 10 0 2Q34 10 66 -8", INK, 8), both(path("M26 4L48 4L38 42Z", WHITE, 5)))


@part("mouth", "tusks")
def mouth_tusks(c):
    maw(c, "M-62 -12Q0 -24 62 -12Q54 26 0 28Q-54 26 -62 -12Z", oval(0, 32, 34, 16, PINK, 0))
    c.add(both(c.horn([(46, 20), (66, -8), (62, -46)], 27, BONE)))


@part("mouth", "roar")
def mouth_roar(c):
    maw(c, "M-60 -34Q0 -52 60 -34Q72 46 0 56Q-72 46 -60 -34Z", oval(0, 46, 36, 24, PINK, 0), line("M0 30V60", PINK_D, 4), teeth(-56, 56, -42, 6, 26, WHITE, 3, -6), teeth(-46, 46, 56, 5, -18, WHITE, 3))


@part("mouth", "smirk")
def mouth_smirk(c):
    c.add(line("M-54 10Q0 28 58 -18M48 -26Q60 -22 64 -10", INK, 8), path("M22 10L40 0L38 30Z", WHITE, 4))


@part("mouth", "tongue")
def mouth_tongue(c):
    maw(c, "M-58 -18Q0 -4 58 -18Q50 24 0 26Q-50 24 -58 -18Z")
    c.add(c.solid("M-22 2Q0 -6 24 2L30 52Q26 84 2 84Q-20 82 -20 52Z", TWO, line("M2 8V60", TWO_D, 5), shade=(-7, -5)))


@part("mouth", "beak")
def mouth_beak(c):
    c.add(c.solid("M-38 6Q0 20 38 6L10 58Q0 66 -10 58Z", GOLD, shade=(-6, -8)), c.solid("M-54 -6Q-30 -44 0 -46Q30 -44 54 -6Q24 12 8 54Q0 64 -8 54Q-24 12 -54 -6Z", GOLD, both(oval(16, -18, 6, 4, GOLD_D, 0))))


@part("mouth", "hookbeak")
def mouth_hook(c):
    c.add(c.solid("M-46 -2Q-36 -50 0 -52Q40 -50 46 -2Q40 26 18 32Q20 74 -8 92Q-10 56 -24 30Q-42 22 -46 -2Z", BONE, line("M-44 0Q0 22 44 0", BONE_D, 6), both(oval(16, -22, 6, 5, BONE_D, 0))))


@part("mouth", "tentacles")
def mouth_tentacles(c):
    for p, a in (([(-46, -14), (-66, 30), (-58, 78), (-80, 100)], 30), ([(46, -14), (66, 30), (58, 78), (80, 100)], 30), ([(-16, -10), (-26, 44), (-10, 92), (-24, 122)], 32), ([(18, -10), (22, 44), (12, 88), (32, 116)], 32)):
        c.add(c.solid(taper(p, a, 7), SKIN, shade=(-6, -4)))
    c.add(path("M-62 -20Q0 -44 62 -20Q40 6 0 2Q-40 6 -62 -20Z", SKIN_D, 0))


@part("mouth", "stitched")
def mouth_stitched(c):
    c.add(line("M-66 -6Q0 22 66 -6", INK, 7), *[line(f"M{x} {12 - abs(x) * .28 - 15}l{x * .06} 30", INK, 6) for x in (-52, -28, 0, 28, 52)])


@part("mouth", "grill")
def mouth_grill(c):
    c.add(c.solid("M-62 -24H62L50 30H-50Z", METAL, *[path(f"M{x} -14h12v34h-12z", "#1d1420", 0) for x in (-46, -24, -2, 20, 40)], shade=(-6, -5)))


@part("mouth", "mandibles")
def mouth_mandibles(c):
    c.add(oval(0, 0, 24, 15, DARK, 5), both(c.solid("M14 -18Q66 -20 64 30Q56 62 16 64Q40 44 34 24Q28 6 12 6Z", TWO, shade=(-6, -5)), path("M38 18l-20 8 18 8z", BONE, 4)))


@part("mouth", "drool")
def mouth_drool(c):
    maw(c, "M-66 -20Q0 -34 66 -20Q60 22 0 24Q-60 22 -66 -20Z", teeth(-60, 60, -28, 7, 18, WHITE, 3))
    c.add(path("M-36 16Q-40 60 -30 74Q-18 66 -20 20ZM14 20Q12 46 22 54Q32 46 30 16Z", GLOW, 5))


@part("mouth", "teethrow")
def mouth_teethrow(c):
    c.add(c.solid("M-72 -20Q0 -8 72 -20Q72 20 54 26Q0 38 -54 26Q-72 20 -72 -20Z", WHITE, *[line(f"M{x} -30V40", INK, 4) for x in range(-54, 60, 18)], line("M-80 2Q0 16 80 2", INK, 4), shade=(-4, -6), light=False))


@part("mouth", "sucker")
def mouth_sucker(c):
    c.add(c.ball(0, 2, 46, 42, TWO), oval(0, 2, 31, 28, DARK, 5), *[group(path("M-6 -29L6 -29L0 -12Z", WHITE, 2), move=(0, 2), turn=a) for a in range(0, 360, 45)])


@part("mouth", "moustache")
def mouth_moustache(c):
    c.add(line("M-24 30Q0 42 24 30", INK, 7), both(c.solid("M0 -14Q30 -34 54 -6Q70 10 90 -8Q86 40 48 34Q16 28 0 6Z", TWO, shade=(-5, -6))))


@part("mouth", "fire")
def mouth_fire(c):
    c.add(c.glow(0, 20, 90, GLOW, .7))
    maw(c, "M-60 -26Q0 -40 60 -26Q62 36 0 40Q-62 36 -60 -26Z", c.glow(0, 24, 60, GLOW, 1), teeth(-56, 56, -34, 7, 22, WHITE, 3, -4))
    c.add(path(blob([(0, 30), (-22, 46), (-18, 74), (-4, 92), (-2, 112), (16, 84), (24, 54)]), GLOW, 5), path(blob([(0, 40), (-8, 56), (2, 80), (12, 54)]), GLOW_L, 0))


@part("mouth", "small")
def mouth_small(c):
    c.add(path("M-20 -6Q0 -18 20 -6Q18 18 0 18Q-18 18 -20 -6Z", DARK), path("M-8 -11L2 -12L-4 4Z", WHITE, 0))


# --- Ohren: rechte Seite, Ansatz bei (0, 0), nach außen positiv. Sie liegen hinter dem Kopf.

@part("ears", "pointed")
def ear_pointed(c):
    c.add(c.solid(blob([(-24, 24), (-22, -24), (40, -48), (96, -70), (62, -8), (20, 28)]), SKIN, path(blob([(-6, 8), (24, -24), (72, -52), (44, -8)]), TWO, 0)))


@part("ears", "round")
def ear_round(c):
    c.add(c.ball(6, -38, 38, 38), oval(8, -36, 20, 20, TWO, 0))


@part("ears", "bat")
def ear_bat(c):
    c.add(c.solid("M-30 20L-26 -50Q0 -110 44 -130Q70 -80 62 -30Q50 10 -6 30Z", SKIN, path("M-6 4Q-2 -60 38 -106Q54 -50 36 -14Z", TWO, 0), line("M6 0L36 -100M22 -4L44 -60", TWO_D, 5)))


@part("ears", "floppy")
def ear_floppy(c):
    c.add(c.solid(blob([(-26, -14), (6, -38), (44, -12), (58, 50), (40, 104), (14, 82), (4, 24)]), SKIN, path(blob([(14, 2), (34, 20), (40, 70), (28, 82), (20, 40)]), TWO, 0)))


@part("ears", "fin")
def ear_fin(c):
    c.add(c.solid("M-20 -40L60 -84L48 -44L92 -34L62 -6L84 30L40 24L30 56L-16 30Z", TWO, line("M-10 -14L54 -70M-10 -4L80 -32M-8 6L74 24M-10 14L28 46", TWO_D, 5)))


@part("ears", "horned")
def ear_horned(c):
    c.add(c.horn([(-20, 0), (40, -4), (78, -40), (84, -92)], 46, BONE, rings=3))


@part("ears", "ram")
def ear_ram(c):
    c.add(c.horn([(-20, -34), (40, -60), (90, -20), (78, 40), (34, 46), (26, 12), (48, 2)], 54, BONE, rings=6, end=8))


@part("ears", "bolts")
def ear_bolts(c):
    c.add(c.solid("M-20 -14H30V14H-20Z", METAL, shade=(0, -8)), c.solid("M26 -26H52V26H26Z", METAL, shade=(-6, -8)))


@part("ears", "fluff")
def ear_fluff(c):
    c.add(c.solid(furry([(-24, 20), (-26, -40), (10, -88), (44, -60), (48, -10), (20, 24)], 14, 4, 4), SKIN, path(blob([(-4, 0), (0, -40), (14, -60), (28, -40), (20, -4)]), TWO, 0)))


@part("ears", "spikes")
def ear_spikes(c):
    c.add(*[c.horn(p, 30, BONE) for p in ([(-14, -40), (44, -76)], [(-14, 30), (40, 54)], [(-14, -4), (66, -10)])])


# --- Kopfschmuck: Mitte oben bei (0, 0), gezeichnet für einen 160 breiten Kopf.

@part("top", "bullhorns")
def top_bull(c):
    c.back(both(c.horn([(40, 26), (96, 10), (126, -40), (116, -96)], 50, BONE, rings=3)))


@part("top", "devilhorns")
def top_devil(c):
    c.back(both(c.horn([(44, 30), (58, -20), (46, -72)], 42, RED, rings=2)))


@part("top", "unicorn")
def top_unicorn(c):
    c.add(c.horn([(0, 44), (4, -30), (14, -104)], 42, GOLD, rings=5))


@part("top", "antlers")
def top_antlers(c):
    for p, a in (([(38, 24), (62, -50), (112, -110)], 26), ([(58, -34), (106, -42), (134, -72)], 17), ([(76, -72), (70, -112), (84, -142)], 17)):
        c.back(both(c.horn(p, a, BONE)))


@part("top", "crown")
def top_crown(c):
    c.add(c.solid("M-62 26L-76 -52L-36 -16L0 -76L36 -16L76 -52L62 26Q0 44 -62 26Z", GOLD, path("M-70 8Q0 26 70 8V40H-70Z", GOLD_D, 0)), oval(0, 2, 10, 13, GLOW, 5), both(oval(40, 0, 8, 8, RED, 4), oval(76, -54, 9, 9, GOLD_L, 5)), oval(0, -80, 10, 10, GOLD_L, 5))


@part("top", "wizard")
def top_wizard(c):
    c.add(c.solid(blob([(-58, 18), (-34, -60), (-14, -130), (38, -166), (70, -140), (30, -116), (44, -50), (60, 18)]), TWO, *[group(path("M0 -12L4 -4L12 0L4 4L0 12L-4 4L-12 0L-4 -4Z", GLOW, 0), move=m, scale=s) for m, s in (((-16, -30), 1.3), ((18, -84), 1), ((24, -12), .8))], path("M-80 -6Q0 20 80 -6V40H-80Z", GLOW_D, 0)),
          c.solid(ring(0, 20, 112, 20), TWO))


@part("top", "mohawk")
def top_mohawk(c):
    c.add(c.solid("M-22 40L-40 -24L-22 -18L-34 -74L-10 -52L0 -112L14 -56L38 -78L26 -20L44 -28L22 40Z", GLOW))


@part("top", "spikes")
def top_spikes(c):
    c.back(*[c.horn(p, a, BONE) for p, a in (([(-66, 40), (-106, -20)], 36), ([(66, 40), (106, -20)], 36), ([(-34, 24), (-52, -58)], 40), ([(34, 24), (52, -58)], 40), ([(0, 22), (0, -84)], 42))])


@part("top", "viking")
def top_viking(c):
    c.back(both(c.horn([(64, 14), (116, 2), (134, -66)], 42, BONE, rings=2)))
    c.add(c.solid(sym([(0, -54), (58, -34), (84, 30), (0, 46)]), METAL, path("M-14 -60H14V50H-14Z", GOLD, 0), path("M-90 18Q0 40 90 18V54H-90Z", GOLD, 0), both(oval(44, 34, 5, 5, GOLD_D, 0), oval(70, 30, 5, 5, GOLD_D, 0))))


@part("top", "antennae")
def top_antennae(c):
    c.back(both(line("M26 30Q30 -50 84 -84", INK, 16), line("M26 30Q30 -50 84 -84", SKIN, 6), c.ball(88, -88, 20, 20, GLOW)))


@part("top", "mushrooms")
def top_mushrooms(c):
    for x, y, s in ((-44, 10, .8), (38, 14, .9), (-4, -4, 1.2)):
        c.add(group(c.solid("M-13 20Q-8 -10 -12 -30H12Q8 -10 13 20Z", BONE, shade=(-5, 0)), c.solid("M-40 -26Q-36 -70 0 -72Q36 -70 40 -26Q0 -14 -40 -26Z", RED, oval(-14, -50, 8, 6, WHITE, 0), oval(14, -42, 7, 5, WHITE, 0)), move=(x, y), scale=s))


@part("top", "crystals")
def top_crystals(c):
    for x1, x2, h, lean in ((-62, -22, -70, -28), (22, 62, -74, 30), (-26, 26, -116, 4)):
        m = (x1 + x2) / 2
        c.add(c.solid(sharp([(x1, 30), (x1 + lean, h + 34), (m + lean * 1.3, h), (x2 + lean, h + 38), (x2, 30)]), GLOW, path(sharp([(m, 30), (m + lean * 1.3, h), (x2 + lean, h + 38), (x2, 30)]), GLOW_D, 0)))


@part("top", "flames")
def top_flames(c):
    c.add(c.glow(0, -40, 120, GLOW, .6), c.solid(blob([(-60, 30), (-78, -20), (-58, -70), (-36, -34), (-12, -120), (16, -50), (44, -88), (52, -36), (80, -40), (62, 30), (0, 42)]), GLOW), path(blob([(-34, 26), (-40, -6), (-10, -56), (8, -14), (28, -34), (40, 24), (0, 34)]), GLOW_L, 0))


@part("top", "snakes")
def top_snakes(c):
    for p in ([(-60, 30), (-100, -10), (-84, -56), (-122, -84)], [(-26, 20), (-46, -40), (-22, -80), (-48, -120)], [(20, 20), (16, -40), (42, -84), (20, -126)], [(56, 30), (98, 0), (80, -50), (114, -82)]):
        x, y = p[-1]
        c.add(c.solid(taper(p, 32, 22), TWO, shade=(-6, -3)), c.ball(x, y, 19, 16, TWO), oval(x - 7, y - 3, 4, 5, GLOW, 2), oval(x + 7, y - 3, 4, 5, GLOW, 2))


@part("top", "chef")
def top_chef(c):
    c.add(c.solid(blob([(-50, -14), (-86, -50), (-60, -96), (-24, -92), (4, -122), (36, -94), (72, -90), (84, -48), (50, -14)]), WHITE), c.solid("M-54 -24Q0 -12 54 -24L50 34Q0 46 -50 34Z", WHITE, line("M-26 -6V30M0 0V34M26 -6V30", GREY, 6)))


@part("top", "halo")
def top_halo(c):
    c.add(c.glow(0, -44, 110, GLOW, .5), line("M-64 -44A64 17 0 1 0 64 -44A64 17 0 1 0 -64 -44Z", INK, 24), line("M-64 -44A64 17 0 1 0 64 -44A64 17 0 1 0 -64 -44Z", GOLD, 12))


@part("top", "hair")
def top_hair(c):
    c.back(c.solid(symfur([(0, -30), (70, -18), (112, 50), (108, 150), (70, 176), (0, 120)], 20, 8, 8), TWO))
    c.add(c.solid("M-88 54Q-92 -40 0 -42Q92 -40 88 54Q70 14 44 6Q20 44 -10 10Q-50 52 -58 14Q-80 28 -88 54Z", TWO))


@part("top", "pirate")
def top_pirate(c):
    c.add(c.solid("M-116 16Q-90 -50 -44 -56Q0 -96 44 -56Q90 -50 116 16Q60 -6 0 14Q-60 -6 -116 16Z", TWO_D, line("M-104 6Q-60 -16 0 2Q60 -16 104 6", GOLD, 7)), group(oval(0, 0, 17, 16, WHITE, 0), path("M-9 10h18v12h-18z", WHITE, 0), oval(-6, 1, 4, 5, INK, 0), oval(6, 1, 4, 5, INK, 0), move=(0, -38)))


@part("top", "plant")
def top_plant(c):
    c.add(line("M0 34Q-4 -20 4 -56", INK, 17), line("M0 34Q-4 -20 4 -56", "#5f8f3a", 7))
    for t, s in ((-62, 1), (58, 1), (-6, 1.1)):
        c.add(group(c.solid("M0 0Q-34 -34 0 -92Q34 -34 0 0Z", TWO, line("M0 -6V-74", TWO_D, 5), shade=(-8, -4)), move=(3, -46), turn=t, scale=s))


@part("top", "fin")
def top_fin(c):
    c.back(c.solid("M-54 40Q-60 -50 -20 -104Q-4 -84 8 -100Q20 -74 36 -78Q40 -52 58 -46Q52 -10 60 40Z", TWO, line("M-26 30Q-34 -40 -16 -88M6 30Q0 -40 8 -84M34 30Q28 -30 36 -62", TWO_D, 6)))
