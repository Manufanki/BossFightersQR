"""One figure for every action card, item and loot card. They show the same thing as the printed card, drawn anew."""
from card_shapes import *

CARDS = {}


def card(name, *backdrops):
    """Several backdrops: the same picture lies in several decks, given as "deck-name"."""
    def add(figure):
        for deck in backdrops:
            key, _, tint = deck.partition(":")
            CARDS[f"{key}-{name}"] = (tint or key, figure)
        return figure
    return add


# ---- Druid

@card("antidot", "druid")
def antidote(c):
    c.add(c.glow(230, 150, 120, "#ffd84a", 0.6))
    tube = (c.shaded("M-30 -50H30V52Q30 66 0 66Q-30 66 -30 52Z", "#ffe9a0", path("M-40 -30Q0 -40 40 -30V80H-40Z", "#ffb51f", 0), path("M6 -60H40V80H6Z", "#e58e12", 0), fade(oval(-16, 0, 6, 34, "#ffffff", 0), 0.7))
            + path("M-36 -46H36V-64Q0 -78 -36 -64Z", WOOD, 5) + path("M-14 -66Q-18 -96 0 -118Q18 -96 14 -66Z", "#c95a36", 5) + path("M-36 58H36Q34 84 14 88L0 112L-14 88Q-34 84 -36 58Z", WOOD, 5) + line("M-22 74H22M-10 88H10", WOOD_DARK, 4))
    c.add(at(236, 150, tube, turn=-38, scale=1.05), rope([(166, 92), (150, 130), (178, 160), (210, 122), (262, 108)], w=6))


@card("blaudornstab", "druid")
def blackthorn_staff(c):
    bark = "#8a5a38"
    c.add(*[path(taper(p, a, b), bark, 5) for p, a, b in (([(226, 300), (222, 210), (232, 120)], 34, 26), ([(232, 160), (180, 120), (150, 60), (166, 16)], 26, 6), ([(232, 150), (290, 110), (308, 60), (290, 14)], 26, 6),
                                                          ([(178, 116), (136, 120), (112, 100)], 14, 4), ([(296, 100), (336, 96), (360, 66)], 14, 4), ([(230, 130), (222, 70), (236, 30)], 16, 4))])
    c.add(line("M218 290L222 220M232 280L230 200", WOOD_DARK, 4))
    for x, y, t in ((150, 40, -40), (112, 96, -70), (136, 118, -120), (166, 14, 10), (362, 62, 60), (300, 40, 50), (288, 10, 0), (334, 98, 100), (236, 26, 10), (176, 70, -60)):
        c.add(leaf(x, y, 0.72, t, "#3f7ff0", "#2452b8"))
    c.add(path("M206 118Q232 96 258 118Q264 158 232 172Q200 158 206 118Z", "#c2873f", 5), oval(232, 134, 19, 23, "#2f62e8"), oval(226, 126, 6, 7, "#cfe2ff", 0))
    c.add(line("M262 150V196", INK, 6), line("M262 150V196", "#c33a3a", 3), circle(262, 206, 9, "#d9443f"), at(196, 214, path("M-15 -16Q0 -26 15 -16Q19 2 8 8V18H-8V8Q-19 2 -15 -16Z", BONE, 4), circle(-6, -5, 4, INK, 0), circle(6, -5, 4, INK, 0)), line("M200 158V188", INK, 4))


@card("kraehenschwarm", "druid")
def crows(c):
    for x, y, s, t in ((232, 78, 1.15, -8), (160, 128, 0.95, 14), (288, 168, 1.7, -14), (180, 216, 1.2, 8), (330, 84, 0.75, -20), (126, 60, 0.6, 10), (346, 250, 0.8, 6), (268, 252, 0.7, -30), (110, 258, 0.7, 4)):
        c.add(bird(x, y, s, t))
    c.add(circle(329, 153, 3, "#ffd84a", 0))
    rng = random.Random(4)
    for _ in range(9):
        c.add(at(rng.randint(110, 380), rng.randint(20, 280), path("M0 -12Q6 0 0 12Q-6 0 0 -12Z", "#161119", 0), turn=rng.randint(0, 180)))


@card("magie-explosion", "druid:blue", "mage:blue")
def magic_explosion(c):
    c.add(c.glow(240, 150, 150, "#6fb2ff", 0.9))
    c.add(*[star(240, 150, 128, 78, 11, "#152253", 5, 0.2)], circle(240, 150, 84, "#1d3d92", 5), circle(240, 150, 70, "#3f86f2", 0), c.glow(240, 150, 70, "#e6f6ff", 1))
    c.add(swirl(240, 150, 66, 60, "#ffffff", 13, 2.2, 0.6, 0.9), swirl(240, 150, 60, 66, "#0f2a74", 8, 1.7, 2.6, 0.7))
    c.add(fade(ring(240, 150, 150, 42, "#101c4a", 13, turn=-24), 0.9), ring(240, 150, 150, 42, "#5f9cf5", 4, turn=-24), sparks(3, 14, "#d8ecff"))


@card("magiewirbel", "druid")
def magic_whirl(c):
    c.add(c.glow(236, 160, 140, "#fff3cf", 0.8))
    for ry, y, w, o in ((62, 160, 24, 0.95), (50, 168, 15, 0.85), (78, 148, 13, 0.75)):
        c.add(swirl(240, y, 140, ry, "#fffbea", w, 1.7, 2.4 + ry / 40, o))
    c.add(swirl(240, 158, 118, 48, "#e8bf80", 7, 1.5, 0.4, 0.9))
    for x, y, t in ((116, 128, -50), (142, 224, 200), (232, 250, 90), (330, 226, 110), (366, 130, 30), (300, 70, 60), (196, 74, -30), (262, 160, 80), (180, 176, 140)):
        c.add(leaf(x, y, 0.58, t, "#4c83ea", "#2a54b4"))


@card("maske-der-hellsicht", "druid")
def mask(c):
    c.add(c.glow(236, 150, 130, "#c9a7ff", 0.35), *[at(236 + 1.35 * t, 66 + abs(t) * 0.3, path("M-17 14Q-20 -26 4 -58Q22 -24 17 14Z", "#e8762c", 5), turn=t * 0.8) for t in (-66, 66, -40, 40, -14, 14)])
    c.add(c.shaded("M132 88Q150 36 236 40Q322 36 340 88Q352 170 312 216Q276 256 236 262Q196 256 160 216Q120 170 132 88Z", WOOD, path("M250 20H380V280H236Q300 180 250 20Z", WOOD_DARK, 0), line("M160 70Q236 40 312 70M156 206Q196 246 236 250", "#c98f58", 5)))
    c.add(*[line(f"M{x} {y}Q236 {y - 22} {472 - x} {y}", "#d9714a", 5) for x, y in ((176, 84), (190, 100))])
    c.add(*[path(d, "#c9b4ff", 5) for d in ("M158 142Q186 116 218 146Q196 172 164 166Z", "M314 142Q286 116 254 146Q276 172 308 166Z")], c.glow(188, 146, 30, "#ffffff", 0.8), c.glow(284, 146, 30, "#ffffff", 0.8))
    c.add(path("M236 110C262 128 250 170 254 190Q250 238 236 282Q222 238 218 190C222 170 210 128 236 110Z", BONE, 5), path("M236 110L206 62L228 96ZM236 110L266 62L244 96Z", BONE, 5), circle(229, 184, 4, INK, 0), circle(243, 184, 4, INK, 0))
    c.add(line("M150 180q18 10 30 26M322 180q-18 10 -30 26", "#d9714a", 5))


@card("phoenix-eule", "druid")
def phoenix(c):
    c.add(c.glow(236, 140, 160, "#ffd34a", 0.8))
    wing = (path("M-10 0C-40 -40 -30 -100 -112 -124C-104 -104 -122 -98 -110 -78C-126 -70 -112 -52 -98 -44C-108 -30 -88 -20 -74 -14C-80 4 -56 10 -40 10C-34 24 -16 22 -6 20Z", "#e8482c", 5)
            + path("M-14 2C-38 -30 -40 -74 -84 -98C-80 -78 -84 -62 -74 -50C-74 -34 -60 -24 -48 -12Z", "#ffb52e", 0))
    c.add(at(236, 128, both_sides(wing)))
    for t, s in ((-34, 1.05), (34, 1.05), (-17, 1.25), (17, 1.25), (0, 1.4)):
        c.add(at(236, 176, path("M-12 0C-20 40 -8 66 0 92C8 66 20 40 12 0Z", "#e8482c", 5), path("M-5 6C-8 36 -3 52 0 64C3 52 8 36 5 6Z", "#ffcf3f", 0), turn=t, scale=s))
    c.add(c.shaded("M204 96Q202 60 236 56Q270 60 268 96Q276 170 236 196Q196 170 204 96Z", "#b5482a", path("M220 116Q236 104 252 116Q258 160 236 180Q214 160 220 116Z", "#f7b04a", 0)))
    c.add(path("M204 78L196 40L224 60ZM268 78L276 40L248 60Z", "#e8482c", 5), circle(220, 88, 13, "#ffe27a"), circle(252, 88, 13, "#ffe27a"), circle(221, 89, 5, INK, 0), circle(251, 89, 5, INK, 0), path("M230 98H242L236 114Z", "#3b2b20", 3))


@card("pilzpulver", "druid")
def mushroom_powder(c):
    c.add(oval(236, 268, 100, 13, "#5f3318", 0), at(236, 152, bottle(c, "#f3e2b0", "#d8a444", level=0.72, round_=False), scale=1.3))
    c.add(path("M190 138H282V214H190Z", "#fbf3dd", 5), at(226, 194, path("M-7 0V-26H7V0Z", BONE, 4), path("M-26 -22Q-22 -48 0 -48Q22 -48 26 -22Q0 -14 -26 -22Z", "#c0563a", 4), circle(-9, -34, 4, "#fff3da", 0), circle(9, -31, 5, "#fff3da", 0)),
          at(256, 202, path("M-5 0V-16H5V0Z", BONE, 4), path("M-16 -14Q-12 -30 0 -30Q12 -30 16 -14Q0 -8 -16 -14Z", "#a8713f", 4)))
    c.add(sparks(8, 9, "#fff0b8"))


@card("wurzelwand", "druid")
def root_wall(c):
    for i, p in enumerate(([(120, 262), (134, 180), (108, 120), (140, 78), (170, 96)], [(160, 266), (190, 190), (160, 120), (200, 60), (236, 74)], [(330, 266), (300, 180), (346, 120), (310, 70), (280, 86)], [(360, 262), (350, 190), (386, 140), (366, 96)],
                           [(200, 268), (250, 200), (216, 130), (268, 90), (300, 118)], [(290, 268), (232, 210), (290, 150), (250, 40)], [(240, 268), (180, 220), (140, 150), (186, 130)], [(250, 268), (322, 226), (330, 160), (372, 180)])):
        c.add(path(taper(p, 34, 5), WOOD_DARK if i % 2 else "#94603a", 5))
    c.add(path("M96 276Q236 236 384 276Q240 300 96 276Z", "#5f3a22", 5))
    for x, y, t in ((132, 110, -30), (204, 58, 20), (316, 80, 60), (368, 104, 30), (150, 200, -70), (330, 190, 80), (258, 60, 10), (270, 238, 40), (190, 244, -40)):
        c.add(leaf(x, y, 0.55, t))


@card("wyrmzahnklinge", "druid")
def wyrm_tooth(c):
    knife = (curved_blade(c, "#7be35f", "#2f9a48", 176, 46, 52) + path("M-32 -8Q-40 -34 -58 -40Q-50 -10 -28 10H28Q46 0 50 -26Q34 -20 26 -8Q0 6 -32 -8Z", GOLD, 5) + path("M-12 8H12L15 76H-15Z", "#8f2438", 5) + "".join(line(f"M-13 {y}L13 {y - 7}", INK, 3) for y in (26, 42, 58)) + path("M-18 74H18L10 92L22 108L0 100L-22 108L-10 92Z", GOLD, 5))
    c.add(c.glow(290, 96, 90, "#b6ff7a", 0.6), at(200, 186, knife, turn=48), sparks(9, 9, "#d9ff9a"))


# ---- Mage

@card("arkane-ueberladung", "mage")
def arcane_overload(c):
    for i in range(9):
        a = 2 * math.pi * i / 9
        c.add(zigzag(236 + 60 * math.cos(a), 150 + 54 * math.sin(a), 236 + 190 * math.cos(a), 150 + 160 * math.sin(a), i, "#6f8cff", w=4))
    c.add(orb(c, 236, 150, 78, "#7fd0ff", "#ffffff", "#3a58c8"), swirl(236, 150, 62, 62, "#ffffff", 9, 1.6, 1, 0.8), zigzag(178, 130, 296, 168, 21, "#ffffff", "#ffffff", w=2.5), zigzag(212, 88, 250, 214, 22, "#ffffff", "#ffffff", w=2.5))


@card("daemonischer-pakt", "mage")
def demon_pact(c):
    c.add(fade(ring(236, 158, 140, 96, "#ff8ad0", 12), 0.6), ring(236, 158, 140, 96, "#ffd3ee", 4), c.glow(236, 170, 120, "#ff8a3c", 0.7))
    c.add(path("M146 116C110 96 104 50 128 28C132 62 156 76 184 84ZM326 116C362 96 368 50 344 28C340 62 316 76 288 84Z", "#3a4a86", 5))
    c.add(c.shaded("M150 130Q150 62 236 62Q322 62 322 130Q326 172 296 184L292 222H180L176 184Q146 172 150 130Z", "#5568b8", path("M250 40H350V250H262Q300 150 250 40Z", "#364383", 0)))
    c.add(path("M170 136Q196 112 222 138Q214 168 188 166Q170 160 170 136ZM302 136Q276 112 250 138Q258 168 284 166Q302 160 302 136Z", "#ff9a3c", 5), c.glow(196, 146, 24, "#fff3a0", 0.9), c.glow(276, 146, 24, "#fff3a0", 0.9), path("M236 160L224 186H248Z", "#1c1840", 4))
    c.add(path("M172 206H300Q300 262 236 266Q172 262 172 206Z", "#f2752e", 5), teeth(180, 292, 206, 7, 20), teeth(180, 292, 242, 7, -20), *[rune(d, "#ffe08a", w=3) for d in ("M206 254L214 246", "M262 246L270 254")])


@card("deja-vu", "mage")
def deja_vu(c):
    c.add(c.glow(240, 150, 150, "#ffb84a", 0.6))
    rng = random.Random(12)
    for i in range(30):
        a, r = rng.uniform(0, 2 * math.pi), rng.uniform(56, 172)
        x, y, s = 240 + r * math.cos(a), 150 + r * 0.8 * math.sin(a), rng.uniform(12, 30)
        points = [(x + s * rng.uniform(.6, 1.2) * math.cos(t), y + s * rng.uniform(.6, 1.2) * math.sin(t)) for t in (a, a + 1.9, a + 3.7)]
        c.add(shard(points, rng.choice(("#6f8fe6", "#4a63c4", "#9fc0ff")), rng.choice(("#cfe2ff", "#a9c6ff", "#ffd68a")), 3))
    c.add(shard([(180, 120), (240, 84), (304, 112), (292, 184), (226, 210), (182, 176)], "#ffab2e", "#ffe48a", 5), line("M240 84L232 146L292 184M232 146L182 176", INK, 3), sparks(5, 12))


@card("energiesog", "mage")
def energy_drain(c):
    skin, dark = "#a9b8f0", "#7384cf"
    c.add(c.glow(200, 160, 120, "#8fe6ff", 0.8))
    for i, y in enumerate((112, 138, 162, 188)):
        c.add(zigzag(92, 160 + (i - 1.5) * 34, 250, y + 10, 40 + i, "#5fc8ff", w=4, sway=11))
    c.add(path(taper([(400, 226), (350, 200), (310, 180)], 80, 62), skin))
    c.add(*[path(taper(p, 23, 13), skin, 5) for p in ([(306, 160), (272, 112), (232, 96)], [(300, 168), (252, 136), (206, 130)], [(300, 180), (248, 168), (204, 172)], [(304, 192), (258, 200), (218, 210)])])
    c.add(c.shaded("M286 150Q330 136 348 176Q350 220 314 222Q280 214 280 186Z", skin, path("M320 130H370V240H310Q340 180 320 130Z", dark, 0)), path(taper([(318, 158), (306, 104), (282, 72)], 24, 13), skin, 5))
    c.add(c.glow(206, 150, 50, "#ffffff", 0.9), path("M356 180L400 190V262L346 240Z", "#5b2f8f", 5))


@card("feuerball", "mage")
def fireball(c):
    c.add(c.glow(190, 190, 140, "#ff8a2e", 0.8))
    c.add(path("M112 176C140 100 300 90 392 6C356 70 372 84 330 118C356 118 340 150 300 170C310 190 280 200 262 226C230 280 120 276 112 200Z", "#e8482c", 5), path("M124 190C160 120 270 124 346 56C310 110 314 130 280 146C286 164 256 180 244 210C216 256 130 256 124 200Z", "#ff9a2e", 0),
          path("M136 200C166 146 240 146 286 110C262 146 262 160 238 176C230 220 142 246 136 206Z", "#ffd84a", 0), circle(182, 204, 36, "#fff6c2", 0), sparks(6, 13, "#ffd84a"))


@card("flammenschild", "mage")
def flame_shield(c):
    c.add(c.glow(240, 150, 160, "#ffb02e", 0.9), circle(240, 150, 116, "#c9321f", 5))
    for i in range(10):
        a = 2 * math.pi * i / 10
        c.add(flame(240 + 92 * math.cos(a), 150 + 92 * math.sin(a), 48, 78, "#e8482c", "#ffb52e", 4, turn=math.degrees(a) + 130))
    c.add(circle(240, 150, 88, "#f0642c", 0), swirl(240, 150, 100, 100, "#ffcf3f", 24, 1.6, 0.3), swirl(240, 150, 92, 92, "#ff8a2e", 16, 1.4, 2.6), swirl(240, 150, 76, 76, "#fff3a0", 15, 1.3, 4.4), c.glow(240, 150, 52, "#ffffff", 1))


@card("meteoritenschauer", "mage")
def meteors(c):
    c.add(c.glow(300, 60, 200, "#ffc06a", 0.7))
    for x, y, s in ((210, 96, 1.0), (290, 150, 1.35), (150, 176, 0.9), (240, 236, 1.2), (356, 236, 1.0), (346, 72, 0.7), (128, 82, 0.6), (180, 262, 0.55)):
        c.add(at(x, y, path("M-12 14C4 -8 60 -58 96 -84C74 -40 40 4 14 24Z", "#ff9a3c", 0), path("M-6 8C10 -8 44 -40 66 -58C48 -28 26 4 10 18Z", "#ffe08a", 0), stone(c, 0, 14, 19, 17, "#7a4a3a", "#4e2a26", int(x), 8, w=4), fade(circle(-6, 8, 4, "#c98a5a", 0), 0.9), scale=s))


@card("obsidiansplitter", "mage")
def obsidian(c):
    big = shard([(0, -104), (32, -30), (26, 40), (48, 76), (10, 62), (-10, 96), (-24, 48), (-46, 60), (-34, -20)], "#2a1f4a", "#5b4a94", 5) + line("M0 -104L-4 20L10 62M-4 20L-34 -20M-4 20L26 40", "#8f7fd0", 3)
    for x, y, s in ((330, 104, 0.55), (152, 232, 0.55)):
        c.add(line(f"M{x + 20} {y + 30}l46 66", "#dbe3ff", 12, 0.35), at(x, y, big, turn=-38, scale=s))
    c.add(line("M270 190L346 288M250 210L306 290", "#dbe3ff", 14, 0.35), at(222, 136, big, turn=-38, scale=1.2), sparks(2, 9))


@card("ritualdolch", "mage")
def ritual_dagger(c):
    knife = blade(c, 158, 32, "#e6e2ee", "#a79fbd") + hilt("#8f2438", "#8d93a6", 62, 48, "#d8315b")
    snake = [(-10, -4), (26, -34), (-20, -66), (20, -98), (-8, -128), (18, -146)]
    c.add(at(212, 182, knife + path(taper(snake, 15, 7), "#1c1326", 3) + circle(19, -147, 7, "#1c1326", 0) + circle(21, -149, 2, "#ff5a5a", 0), turn=46), *[at(212, 182, rune(f"M-4 {y}l5 -8l3 7", "#c03a5a", w=3), turn=46) for y in (-50, -84, -112)])


# ---- Rogue

@card("dornenfalle", "rogue")
def thorn_trap(c):
    c.add(path("M96 300Q236 226 400 262V300Z", "#6a2348", 0), path("M150 300Q290 232 400 250V300Z", "#a8395c", 0))
    for x, y, t, s in ((150, 250, -30, 0.8), (194, 262, -24, 1.1), (246, 274, -18, 1.35), (300, 286, -12, 1.5), (352, 292, -4, 1.25), (120, 270, -36, 0.6)):
        c.add(at(x, y, c.shaded("M-17 40C-14 -20 -10 -90 0 -156C10 -90 16 -20 19 40Z", "#3a3272", path("M2 40V-150L30 40Z", "#231c4e", 0)), line("M-6 10L-3 -80", "#8f86d6", 3), turn=t, scale=s))


@card("fluch-des-raben", "rogue")
def raven_curse(c):
    c.add(c.shaded("M96 300C104 214 160 196 190 190H282C316 196 372 214 384 300Z", "#2c2552", path("M250 180H400V300H270Z", "#1d173c", 0)))
    for x, y, t in ((130, 232, -64), (160, 212, -42), (120, 266, -78), (342, 232, 64), (312, 212, 42), (352, 266, 78), (176, 246, -34), (296, 246, 34), (236, 268, 0), (204, 276, -18), (268, 276, 18)):
        c.add(at(x, y, path("M0 26C-16 10 -13 -20 0 -40C13 -20 16 10 0 26Z", "#3d3570", 4), line("M0 18V-26", "#6b60ac", 3), turn=t + 180))
    c.add(c.shaded("M236 22C170 40 150 120 168 204Q236 236 304 204C322 120 302 40 236 22Z", "#3d3570", path("M250 10C330 60 300 170 262 240H340V10Z", "#28214e", 0)), path("M236 66C196 80 184 140 196 190Q236 212 276 190C288 140 276 80 236 66Z", "#0e0a1c", 5))
    c.add(c.glow(216, 138, 17, "#c04ae0", 0.9), c.glow(256, 138, 17, "#c04ae0", 0.9), path("M207 134L227 142L212 145ZM265 134L245 142L260 145Z", "#f3c9ff", 0), path("M236 214L246 230L236 250L226 230Z", "#dfe6ea", 4))


@card("giftklinge", "rogue")
def poison_blade(c):
    knife = blade(c, 176, 38, "#9bf07a", "#4fbf56") + line("M-6 -30V-128", "#e9ffd6", 4) + path("M-28 -6H28V8H-28Z", IRON, 5)
    c.add(c.glow(300, 80, 90, "#9bff5a", 0.7), at(224, 166, knife, turn=40), at(190, 206, fist(c, "#3d3550", "#28213a"), turn=40, scale=0.92))
    c.add(*[at(x, y, path("M0 -12Q10 4 0 10Q-10 4 0 -12Z", "#7be35f", 3), scale=s) for x, y, s in ((318, 138, 1.1), (346, 176, 0.8), (292, 180, 0.9))], sparks(7, 8, "#d9ff9a"))


@card("hand-armbrust", "rogue", "warrior")
def crossbow(c):
    body = (path("M-10 -120Q0 -132 10 -120L15 20L12 96Q24 116 8 126H-10Q-20 110 -12 96L-15 20Z", WOOD, 5) + line("M-4 -100V90", WOOD_DARK, 4) + path("M-19 20H19V48H-19Z", IRON, 4) + path("M-16 -114H16V-78H-16Z", IRON, 4)
            + path("M4 60Q30 66 24 92", "none", 5))
    bow = (line("M-132 -20L0 28L132 -20", INK, 6) + line("M-132 -20L0 28L132 -20", "#f3ead0", 2.5) + path("M0 -112C-60 -110 -110 -80 -134 -14L-124 -10C-100 -62 -56 -88 0 -90C56 -88 100 -62 124 -10L134 -14C110 -80 60 -110 0 -112Z", "#8d949c", 5) + circle(-129, -13, 7, "#c0563a") + circle(129, -13, 7, "#c0563a"))
    bolt_ = line("M0 26V-128", INK, 9) + line("M0 26V-128", "#d9b27a", 4) + path("M0 -158L13 -126H-13Z", STEEL, 4)
    c.add(at(232, 156, body + bow + bolt_, turn=44, scale=(1.02, 1.02)))


@card("hornissenstachel", "rogue")
def hornet_sting(c):
    knife = (blade(c, 150, 38, STEEL, STEEL_DARK, tip=0.5) + path("M-26 -4H26L20 12H-20Z", IRON, 5) + path("M-11 12H11V72H-11Z", "#2f2b38", 5) + "".join(line(f"M-10 {y}H10", "#6d7680", 3) for y in (26, 40, 54)) + circle(0, 88, 17, STEEL_DARK) + circle(0, 88, 8, "#6a5fa0"))
    c.add(*[line(f"M{x} {y}l92 -58", "#ffffff", w, 0.4) for x, y, w in ((104, 210, 6), (128, 250, 9), (110, 160, 4))], at(212, 172, knife, turn=58, scale=1.08))


@card("rauchbombe", "rogue")
def smoke_bomb(c):
    for x, y, r, o in ((150, 96, 52, 0.55), (330, 90, 56, 0.55), (236, 50, 50, 0.6), (120, 180, 44, 0.45), (356, 176, 44, 0.45), (286, 36, 36, 0.5)):
        c.add(fade(circle(x, y, r, "#8b84ac", 0), o), fade(swirl(x, y, r * .8, r * .7, "#d6d0ea", 7, 1.3, x), o))
    c.add(c.shaded("M144 174A92 88 0 1 0 328 174A92 88 0 1 0 144 174Z", "#4a445e", path("M250 60H350V280H236Q316 180 250 60Z", "#2f2a42", 0), fade(oval(188, 138, 26, 14, "#a9a3c4", 0, turn=-35), 0.8)), path("M202 78H270L262 100H210Z", IRON, 5), path("M196 70Q236 56 276 70V82Q236 70 196 82Z", IRON_DARK, 5))
    c.add(at(236, 180, path("M-34 -24Q-30 -50 0 -50Q30 -50 34 -24Q36 0 18 8V24H-18V8Q-36 0 -34 -24Z", "#cfc8e6", 5), circle(-13, -18, 9, INK, 0), circle(13, -18, 9, INK, 0), path("M0 -8L-5 4H5Z", INK, 0), line("M-7 14V24M7 14V24", INK, 4)))
    c.add(*[path(taper([(236 + d, 76), (226 + d * 2, 44), (246 + d * 3, 10)], 26, 6), "#a9a3c4", 0) for d in (-18, 14)])


@card("schattenklinge", "rogue")
def shadow_blade(c):
    for i, (dx, w) in enumerate(((-26, 30), (22, 26), (0, 40))):
        c.add(fade(path(taper([(250 + dx, 170), (196 + dx, 104), (150 + dx, 50), (108 + dx, 22)], w + 18, 5), "#2c2552", 0), 0.6))
    knife = c.shaded("M-20 0L-26 -46L-16 -52L-24 -92L-12 -98L-16 -132L2 -178L14 -128L24 -118L16 -84L28 -70L20 -36L22 0Z", "#4d4590", path("M4 0V-180L40 0Z", "#2a2358", 0), w=5) + line("M0 -10L-2 -120", "#a59ce8", 3)
    c.add(at(262, 180, knife + hilt("#8f3f2b", "#6d7680", 62, 32, "#a855e0"), turn=-48))


@card("schattenrobe", "rogue")
def shadow_robe(c):
    c.add(c.glow(240, 130, 150, "#8f7fe0", 0.6))
    c.add(c.shaded("M240 52C196 56 190 110 178 130C130 150 116 120 96 156C124 160 112 196 98 214C134 206 140 240 116 266C166 250 170 280 168 300H330C332 270 360 276 388 288C366 250 376 226 396 214C364 210 366 176 386 154C346 160 330 146 306 130C296 110 288 56 240 52Z", "#332b66", path("M250 40H400V300H262Q300 170 250 40Z", "#211a48", 0),
                   line("M206 150Q196 230 204 300M242 170Q250 240 240 300M282 150Q296 220 284 300", "#4f4690", 6)))
    c.add(path("M240 72C214 76 208 104 214 130Q240 144 266 130C272 104 266 76 240 72Z", "#0c0819", 5), path("M224 108L236 113L227 116ZM256 108L244 113L253 116Z", "#cfc6ff", 0))


@card("vipernzahn", "rogue")
def viper_tooth(c):
    knife = (blade(c, 172, 30, "#dff5d6", "#94cf8e", tip=0.6) + circle(0, 14, 20, STEEL) + circle(0, 14, 10, "#6a5fa0") + path("M-9 32H9L15 86Q0 100 -15 86Z", BONE, 5) + line("M-5 46L5 42M-6 60L6 56M-7 74L7 70", INK, 3))
    c.add(*[fade(swirl(180 + i * 16, 210 - i * 14, 74, 46, "#7be35f", 9, 1.2, i * 2), 0.7) for i in range(3)], at(246, 122, knife, turn=-134), sparks(4, 9, "#c8ff8a"))


@card("wurfmesser", "rogue")
def throwing_knives(c):
    c.add(line("M86 214Q236 236 400 84", INK, 54), line("M86 214Q236 236 400 84", "#3d3a48", 44), line("M86 200Q230 220 392 72M92 228Q244 250 406 100", "#6d6880", 3), circle(98, 214, 22, "#8d949c"), circle(98, 214, 11, "#4b4192"))
    for x, y in ((142, 214), (196, 206), (250, 186), (302, 156), (350, 118)):
        c.add(at(x, y, path("M-9 10H9L0 74Z", STEEL, 4), path("M-15 0H15V12H-15Z", IRON, 4), path("M-7 -34H7V0H-7Z", LEATHER, 4), circle(0, -40, 9, STEEL_DARK), path("M-19 -8H19V4H-19Z", LEATHER_DARK, 3), turn=-12))


# ---- Warrior

@card("amulett-des-baeren", "warrior")
def bear_amulet(c):
    c.add(chain([(400, 52), (330, 44), (268, 40), (232, 62)], size=11), circle(230, 68, 13, "#8d949c"))
    fur, dark = "#a9a1a3", "#6f676c"
    c.add(c.shaded("M150 106Q130 74 160 70Q178 68 190 84Q232 68 274 84Q286 68 304 70Q334 74 314 106Q334 150 316 180L324 200L302 208L300 232L278 228L262 256L232 246L202 256L186 228L164 232L162 208L140 200L148 180Q130 150 150 106Z", fur, path("M250 60H350V270H244Q300 160 250 60Z", dark, 0)))
    c.add(path("M176 128L216 138Q206 156 184 150ZM288 128L248 138Q258 156 280 150Z", "#ff5a3c", 5), path("M192 172Q232 148 272 172Q276 214 232 222Q188 214 192 172Z", "#d6cfd0", 5), path("M212 166Q232 156 252 166Q250 184 232 188Q214 184 212 166Z", INK, 0), line("M232 188V202M210 206Q232 196 254 206", INK, 5), line("M172 112L212 126M292 112L252 126", INK, 7), poly([(212, 206), (222, 204), (217, 220)], BONE, 3), poly([(252, 206), (242, 204), (247, 220)], BONE, 3))


@card("finte", "warrior")
def feint(c):
    for i, o in enumerate((0.18, 0.28, 0.4, 0.5)):
        c.add(fade(at(186, 300, blade(c, 270, 46, "#ff9a5c", "#ff6a4a", w=0, groove=False), turn=66 - i * 13), o))
    c.add(at(180, 300, blade(c, 282, 50, "#fff3da", "#ffb27a"), turn=14), c.glow(250, 36, 56, "#ffffff", 0.9), spark(250, 30, 36), sparks(3, 11, "#ffe08a"))


@card("klingenblitz", "warrior")
def blade_flash(c):
    c.add(c.glow(240, 160, 130, "#8f7fff", 0.7), at(250, 160, blade(c, 200, 62, "#d6d9f2", "#8a90c4"), turn=218 - 180 + 4, scale=(1, 1)))
    c.add(at(250, 160, path("M-31 0H31V20H-31Z", IRON, 5), turn=42))
    for i in range(4):
        c.add(zigzag(246, 164, 116 + i * 22, 290 - i * 6, 50 + i, "#6f9cff", w=6, sway=15))
    c.add(zigzag(246, 164, 330, 200, 61, "#c08aff"), zigzag(246, 164, 190, 90, 62, "#c08aff"), c.glow(246, 164, 46, "#ffffff", 1))


@card("kettenhemd", "warrior")
def chain_shirt(c):
    shirt = "M168 48L200 38Q236 72 272 38L304 48L356 96L326 138L308 124L316 262Q236 280 156 262L164 124L146 138L116 96Z"
    links = "".join(fade(f'<path d="M100 {y}' + "q6 -9 12 0t12 0" * 11 + f'" fill="none" stroke="#5f6068" stroke-width="3.5"/>', 0.9) for y in range(44, 284, 11))
    c.add(c.shaded(shirt, "#b9b4b4", path("M250 20H370V290H250Q290 160 250 20Z", "#908a8d", 0), links), line("M200 38Q236 72 272 38M116 96L146 138M356 96L326 138M156 262Q236 280 316 262", "#6b3b26", 7), line("M236 60V140", "#6b3b26", 7), *[path(f"M220 {y}H252V{y + 9}H220Z", "#8b4a2b", 3) for y in (76, 98, 120)])


@card("ritterlicher-beistand", "warrior")
def knightly_help(c):
    c.add(at(240, 158, round_shield(c, 128, 88, "#8d949c", "#5f6770", "#b9c0c6", ring(0, 0, 66, 44, "#454c54", 6), rune("M-14 -18V18M14 -18V18M-14 0H14", "#3b4148", w=6), rune("M-90 -10L-74 10M90 -10L74 10M-20 -60H20M-20 60H20", "#454c54", w=5)), turn=-14))
    for x, y, r, s in ((140, 74, 17, 1), (196, 40, 12, 2), (300, 54, 15, 3), (356, 100, 13, 4), (120, 214, 13, 5), (326, 240, 18, 6), (262, 268, 12, 7), (170, 252, 11, 8), (376, 190, 10, 9)):
        c.add(stone(c, x, y, r, r * .9, "#4b4a58", "#2f2e3a", s, 7, w=4))
    c.add(line("M214 118L236 150L224 176", INK, 4), sparks(9, 12, "#ffd6d0"))


@card("rune-der-rache", "warrior")
def rune_of_revenge(c):
    c.add(c.glow(236, 156, 160, "#ff8a2e", 0.9))
    for x, y, t, s in ((160, 170, -28, 1), (312, 170, 28, 1), (190, 108, -16, 1.1), (282, 108, 16, 1.1), (236, 84, 0, 1.1), (180, 236, -120, 0.7), (292, 236, 120, 0.7)):
        c.add(flame(x, y, 66, 84, "#f0642c", "#ffd84a", 4, t) if s == 1 else at(x, y, flame(0, 0, 66, 84, "#f0642c", "#ffd84a", 4), turn=t, scale=s))
    c.add(c.shaded("M236 58L318 154L236 256L154 154Z", "#3b2470", path("M240 40V280H340V40Z", "#28164f", 0), w=6), *[rune(d, "#ffe9a0", "#ff9a2e", 6) for d in ("M190 154H282", "M236 100V140M218 120L236 140L254 120", "M236 208V168M218 188L236 168L254 188")])


@card("schulterdornen", "warrior")
def spiked_shoulder(c):
    c.add(line("M190 214Q170 262 140 284M220 224Q214 262 196 290", INK, 13), line("M190 214Q170 262 140 284M220 224Q214 262 196 290", LEATHER_DARK, 7))
    for x, y, t, s in ((190, 98, -26, 1), (238, 72, -2, 1.2), (294, 86, 24, 1.1)):
        c.add(at(x, y, c.shaded("M-20 24L0 -62L20 24Z", STEEL, path("M2 -70V30H30Z", STEEL_DARK, 0)), turn=t, scale=s))
    c.add(c.shaded("M140 190C130 116 190 80 244 82C316 86 356 140 350 206Q300 180 240 196Q186 206 140 190Z", "#80828e", path("M270 60C330 110 320 170 300 220H380V60Z", "#5b5d69", 0), line("M156 180C156 130 196 100 244 100", "#b9bcc6", 6)))
    c.add(c.shaded("M150 196Q196 210 240 200Q300 186 348 212Q336 252 292 248Q214 262 156 226Z", "#6b6d79", path("M280 180H360V260H270Z", "#4e505b", 0)), *[circle(x, y, 5, STEEL, 3) for x, y in ((166, 178), (212, 184), (262, 178), (312, 180), (170, 214), (322, 228))])


@card("schwert-der-rubingarde", "warrior")
def ruby_sword(c):
    for t in (-52, -26, 26, 52):
        c.add(fade(at(236, 178, path("M0 0C-44 -40 -44 -104 0 -138C44 -104 44 -40 0 0Z", "#d8283c", 0), turn=t + 180), 0.4))
    c.add(at(236, 128, blade(c, 190, 44), turn=180), at(236, 120, hilt("#a3323a", "#8d949c", 74, 78, None, 18), turn=180), path("M236 104L254 124L236 146L218 124Z", "#e8304a", 5), path("M236 110L244 124H228Z", "#ff9aa8", 0), circle(158, 124, 8, "#e8304a"), circle(314, 124, 8, "#e8304a"))


@card("wurfdolche", "warrior")
def throwing_daggers(c):
    for x, y, s in ((250, 78, 0.8), (228, 176, 1.05), (344, 158, 1.0), (330, 272, 0.9)):
        c.add(line(f"M{x + 20 * s} {y - 26 * s}l{70 * s} {-46 * s}", "#ffffff", 13, 0.25), at(x, y, blade(c, 138, 26, STEEL, STEEL_DARK) + path("M-20 -4H20V8H-20Z", IRON, 4) + path("M-10 8H10V56Q0 66 -10 56Z", GOLD, 4) + "".join(line(f"M-9 {k}L9 {k - 5}", GOLD_DARK, 3) for k in (20, 32, 44)), turn=-124, scale=s))


# ---- Dwarf

@card("anti-boss-3000", "dwarf")
def anti_boss(c):
    c.add(c.glow(236, 150, 150, "#ffb02e", 0.8))
    outer = [(236 + 118 * math.cos(math.radians(a)), 150 + 118 * math.sin(math.radians(a))) for a in range(-90, 270, 60)]
    c.add(poly(outer, "#a8682e", 6))
    for i in range(6):
        c.add(poly([outer[i], outer[(i + 1) % 6], (236, 150)], ("#d99a4a", "#b87432", "#8f5526", "#7a4620", "#9c5f2a", "#e8b25e")[i], 4))
    c.add(poly([(236 + 62 * math.cos(math.radians(a)), 150 + 62 * math.sin(math.radians(a))) for a in (-90, 30, 150)], "#e0a850", 5), poly([(236 + 38 * math.cos(math.radians(a)), 156 + 38 * math.sin(math.radians(a))) for a in (-90, 30, 150)], "#5a2f14", 4), c.glow(236, 160, 30, "#ffe08a", 1), circle(236, 160, 11, "#fff3a0", 3))
    c.add(*[circle(x * .86 + 236 * .14, y * .86 + 150 * .14, 7, "#ffe08a", 3) for x, y in outer], line("M190 240L172 278M282 240L300 278M236 268V292", INK, 9), line("M190 240L172 278M282 240L300 278M236 268V292", "#c98a3f", 4), sparks(3, 10, "#ffe9a0"))


@card("felsspalter", "dwarf")
def rock_splitter(c):
    head = (c.shaded("M-12 -96C-40 -120 -84 -128 -104 -112C-122 -70 -122 -14 -100 24C-76 34 -36 14 -12 -8Z", GOLD, path("M-60 -130C-90 -80 -90 -10 -60 40H0V-130Z", GOLD_DARK, 0), line("M-98 -104C-114 -66 -114 -20 -94 16", "#fff0b0", 5), w=5))
    axe = path("M-10 -118Q0 -128 10 -118V166Q0 176 -10 166Z", WOOD, 5) + both_sides(head) + path("M-18 -106H18V2H-18Z", IRON, 5) + path("M0 -80L11 -52L0 -24L-11 -52Z", "#e8582c", 4) + "".join(line(f"M-9 {y}L9 {y - 7}", WOOD_DARK, 4) for y in (110, 124, 138, 152))
    c.add(at(240, 140, axe, turn=24), sparks(6, 8, "#ffe9a0"))


@card("gardehelm", "dwarf")
def guard_helmet(c):
    c.add(path("M236 20C262 26 268 48 262 74H210C204 48 210 26 236 20Z", "#c0392e", 5))
    c.add(c.shaded("M136 150C136 86 180 54 236 54C292 54 336 86 336 150V196C330 236 290 262 236 278C182 262 142 236 136 196Z", "#8f8894", path("M244 40H350V290H244Q300 160 244 40Z", "#5f5967", 0)))
    c.add(path("M222 54H250V152H222Z", GOLD, 5), path("M130 138H342V160H130Z", GOLD, 5), path("M160 164L222 176V198L166 190ZM312 164L250 176V198L306 190Z", "#120d18", 5), path("M236 164L252 214L236 240L220 214Z", GOLD, 5))
    c.add(*[line(f"M{x} {y}V{y + 24}", INK, 5) for x, y in ((182, 206), (200, 214), (272, 214), (290, 206))], *[circle(x, 149, 5, "#fff0b0", 3) for x in (150, 180, 292, 322)], c.glow(190, 182, 14, "#ffb52e", 0.9), c.glow(282, 182, 14, "#ffb52e", 0.9))


@card("morgenstern", "dwarf")
def morning_star(c):
    c.add(path(taper([(120, 286), (166, 220), (208, 150)], 24, 20), WOOD, 5), path("M194 160L224 140L214 122L190 134Z", IRON, 5), *[line(f"M{x} {y}l16 12", WOOD_DARK, 4) for x, y in ((128, 254), (140, 238), (152, 222))])
    c.add(chain([(206, 130), (214, 84), (256, 60), (300, 82)], size=12), at(314, 158, spiked_ball(0, 0, 58)))
    c.add(*[line(d, "#ffffff", 7, 0.35) for d in ("M392 90Q398 150 376 204", "M372 74Q400 120 398 150")])


@card("rune-des-koenigs", "dwarf")
def kings_rune(c):
    c.add(c.glow(290, 100, 140, "#ffb02e", 0.8), path(taper([(96, 292), (180, 218), (244, 150)], 104, 82), "#7a7486"), path(taper([(130, 296), (206, 226), (262, 164)], 40, 30), "#57516a", 0))
    c.add(at(282, 108, fist(c, "#8f8894", "#5f5967", "#7a7486"), turn=44, scale=1.0), path("M206 134L262 192L242 212L186 154Z", GOLD, 5), path("M110 226L164 282L146 298L92 242Z", GOLD, 5))
    c.add(at(178, 214, path("M0 -40L30 0L0 40L-30 0Z", "#3b2415", 5), rune("M0 -24V24M-13 -10L0 -24L13 -10M-13 12H13", "#ffe9a0", "#ff9a2e", 5), turn=44), sparks(2, 10, "#ffe08a"))


@card("runenstein", "dwarf")
def rune_stone(c):
    c.add(c.glow(238, 160, 150, "#ff9a2e", 0.7), c.shaded("M232 34L262 40L352 214L340 246L250 262L140 250L124 222Z", "#6b6577", path("M250 30L230 160L250 270H370V30Z", "#4a4556", 0), line("M230 48L142 222", "#9a94a8", 5)))
    c.add(rune("M238 96L290 208H186ZM238 96V166M238 166L212 208M238 166L264 208", "#ffe08a", "#ff8a1f", 7), line("M160 246L172 214L164 196M326 246L316 222", INK, 4))


@card("schlagring", "dwarf")
def knuckles(c):
    c.add(path("M128 176Q132 224 176 228H300Q344 224 348 176L330 150H146Z", "#c98a3f", 6), path("M150 196Q160 212 186 212H290Q316 212 326 196", "none", 4))
    for x in (154, 210, 266, 322):
        c.add(circle(x, 150, 34, GOLD), circle(x, 154, 18, "#4a3a55"), at(x, 116, c.shaded("M-24 12L0 -46L24 12Q0 22 -24 12Z", STEEL, path("M2 -50V24H30Z", STEEL_DARK, 0))))
    c.add(sparks(8, 10, "#ffe9a0"), line("M184 224V212M292 224V212", INK, 4))


@card("stollensprenger", "dwarf")
def tunnel_blaster(c):
    c.add(c.glow(300, 60, 90, "#ffb02e", 0.8), circle(226, 176, 96, "#4b4757", 6), c.shaded("M130 176A96 96 0 1 0 322 176A96 96 0 1 0 130 176Z", "#5b5669", path("M240 60H340V290H220Q310 190 240 60Z", "#38344a", 0), fade(oval(180, 134, 24, 14, "#c0bace", 0, turn=-38), 0.8)))
    c.add(path("M130 160Q226 190 322 160V186Q226 216 130 186Z", "#b5482a", 5), *[circle(x, y, 6, GOLD, 3) for x, y in ((156, 180), (190, 189), (226, 192), (262, 189), (296, 180))], path("M196 84H256V104H196Z", GOLD, 5), circle(170, 74, 24, "none", 0), ring(166, 76, 25, 25, INK, 14), ring(166, 76, 25, 25, "#a9a3b5", 6))
    c.add(rope([(232, 84), (244, 44), (280, 34), (304, 56)], w=7), spark(308, 58, 30, "#ffd84a"), spark(308, 58, 16), sparks(7, 7, "#ffe08a"))


@card("titan-armschienen", "dwarf")
def bracers(c):
    def bracer(turn):
        return (c.shaded("M-46 -84Q0 -102 46 -84L34 84Q0 98 -34 84Z", "#8f8894", path("M8 -110H60V110H6Z", "#5f5967", 0)) + path("M-50 -90Q0 -110 50 -90L48 -66Q0 -84 -48 -66Z", GOLD, 5) + path("M-38 66Q0 80 38 66L36 90Q0 104 -36 90Z", GOLD, 5) + path("M0 -54L20 -8L0 40L-20 -8Z", "#e8582c", 5) + path("M0 -40L10 -8H-10Z", "#ffb27a", 0) + "".join(circle(x, y, 5, GOLD, 3) for x, y in ((-30, -44), (30, -44), (-26, 40), (26, 40))))
    c.add(at(180, 158, bracer(0), turn=-16), at(298, 150, bracer(0), turn=16))


@card("wampenschoner", "dwarf")
def belly_guard(c):
    c.add(c.shaded("M150 54L196 40Q236 80 276 40L322 54Q318 104 350 120Q360 220 296 262Q236 284 176 262Q112 220 122 120Q154 104 150 54Z", "#97909c", path("M248 30H370V290H240Q310 170 248 30Z", "#645d6c", 0), line("M136 134Q130 206 176 246", "#c5bfcb", 6)))
    c.add(path("M196 40Q236 80 276 40L288 44Q236 104 184 44Z", GOLD, 5), line("M236 84V140", INK, 5), line("M150 150Q190 178 236 150Q282 178 322 150", INK, 5), oval(236, 206, 54, 42, GOLD), oval(236, 206, 38, 28, "#a86a24"), rune("M236 188V224M220 200L236 188L252 200", "#ffe9a0", "#ff9a2e", 5), *[circle(x, y, 5, GOLD, 3) for x, y in ((160, 72), (312, 72), (140, 190), (332, 190))])


# ---- Elf

@card("diadem-der-unsichtbarkeit", "elf")
def diadem(c):
    c.add(c.glow(238, 116, 130, "#ffffff", 0.8))
    c.add(path("M112 210C150 250 326 250 364 210L358 188C320 222 156 222 118 188Z", STEEL, 5), path("M118 190C140 150 176 160 190 190C196 150 214 130 238 70C262 130 280 150 286 190C300 160 336 150 358 190C320 224 156 224 118 190Z", STEEL, 5),
          path("M190 190C200 170 214 150 238 108C262 150 276 170 286 190C270 206 206 206 190 190Z", "#a7dcc9", 5), line("M140 190Q156 172 174 196M336 190Q320 172 302 196", STEEL_DARK, 5))
    c.add(path("M238 118L258 154L238 192L218 154Z", "#4fc98a", 5), path("M238 126L248 154H228Z", "#c9ffe0", 0), *[circle(x, y, 7, "#e8fff6", 3) for x, y in ((238, 64), (150, 160), (326, 160), (152, 216), (190, 228), (238, 232), (286, 228), (324, 216))], spark(238, 62, 34), sparks(5, 12))


@card("gaias-bogen", "elf")
def gaia_bow(c):
    c.add(line("M166 34L292 268", INK, 6), line("M166 34L292 268", "#f3ffd8", 2.5))
    c.add(path(taper([(166, 34), (246, 40), (296, 104), (290, 150)], 10, 28), WOOD, 5), path(taper([(292, 268), (344, 222), (330, 158), (288, 138)], 10, 28), WOOD, 5), path("M272 124L310 116L318 164L280 170Z", LEATHER, 5))
    for x, y, t in ((214, 34, -20), (258, 56, 10), (294, 96, 40), (340, 190, 80), (338, 232, 120), (312, 262, 150)):
        c.add(at(x, y, path("M-9 6L0 -24L9 6Z", "#6b3b20", 4), turn=t))
    for x, y, t in ((190, 42, 190), (236, 58, 220), (274, 88, -110), (322, 206, -90), (306, 246, -60)):
        c.add(leaf(x, y, 0.6, t))
    c.add(at(388, 86, arrow(236, "#8fe08a", WOOD, "#4fae5a", 1.1), turn=-28), sparks(8, 9, "#d9ffb0"))


@card("gezielter-schuss", "elf")
def aimed_shot(c):
    c.add(c.glow(270, 150, 140, "#fff3a0", 0.8))
    for x, rx, ry in ((150, 20, 58), (208, 27, 80), (276, 36, 106)):
        c.add(ring(x, 150, rx, ry, INK, 13), ring(x, 150, rx, ry, "#ffd84a", 6))
    c.add(at(376, 150, arrow(290, STEEL, WOOD, "#4fae5a", 1.7)))
    for x, rx, ry in ((150, 20, 58), (208, 27, 80), (276, 36, 106)):
        c.add(*[line(f"M{x} {150 - ry}A{rx} {ry} 0 0 0 {x} {150 + ry}", color, w) for color, w in ((INK, 13), ("#ffe98a", 6))])
    c.add(sparks(4, 9, "#fff3a0"))


@card("lichtschild", "elf")
def light_shield(c):
    c.add(c.glow(240, 150, 160, "#fff3a0", 1), fade(circle(240, 150, 124, "#ffd84a", 0), 0.45), ring(240, 150, 124, 124, "#a8741a", 9), ring(240, 150, 124, 124, "#fff3a0", 4), fade(circle(240, 150, 96, "#fff0a0", 0), 0.6), ring(240, 150, 96, 96, "#c98a1f", 5))
    c.add(*[at(240, 150, path("M-10 -92L0 -122L10 -92Z", "#fffbe0", 3), turn=t) for t in range(0, 360, 30)], star(240, 150, 84, 34, 8, "#ffd23f", 5, math.pi / 8), star(240, 150, 58, 26, 8, "#fff6c9", 0, math.pi / 8), circle(240, 150, 19, "#ffffff", 4), sparks(5, 10))


@card("lyrias-ring", "elf")
def lyria_ring(c):
    c.add(c.glow(240, 150, 140, "#ffe98a", 0.7), ring(240, 176, 82, 76, INK, 34), ring(240, 176, 82, 76, GOLD, 24), line("M168 160Q176 116 214 104", "#fff3b8", 6), line("M308 206Q290 242 250 250", GOLD_DARK, 7))
    c.add(*[leaf(x, y, s, t) for x, y, s, t in ((180, 96, 1.2, -66), (300, 96, 1.2, 66), (200, 66, 1.1, -30), (280, 66, 1.1, 30), (152, 136, 0.8, -110), (328, 136, 0.8, 110))])
    c.add(path("M240 48L272 82L240 122L208 82Z", "#4fd98a", 6), path("M240 56L256 82H224Z", "#d9ffe8", 0), spark(262, 62, 22), sparks(4, 8, "#fff3a0"))


@card("magischer-pfeilsturm", "elf")
def magic_arrow_storm(c):
    c.add(c.glow(270, 140, 150, "#fff3a0", 0.6))
    for i, (x, y, s, t) in enumerate(((352, 60, 1.2, -16), (290, 116, 1.0, -8), (384, 146, 1.5, -4), (276, 196, 1.1, 6), (366, 226, 1.3, 12), (236, 56, 0.8, -20), (238, 258, 0.9, 14))):
        c.add(at(x, y, light_arrow(130, "#ffd84a", s), turn=t))
    c.add(sparks(5, 14, "#fff6c9"))


@card("pfeilsalve", "elf")
def arrow_volley(c):
    for x, y, t in ((330, 40, -52), (366, 104, -36), (376, 178, -20), (350, 248, -4)):
        c.add(at(x, y, arrow(210, STEEL, WOOD, "#4fae5a", 1.35), turn=t), at(x, y, line("M-250 -14h-50M-240 14h-40", "#ffffff", 5, 0.4), turn=t))


@card("schutzzauber", "elf")
def protective_spell(c):
    c.add(c.glow(260, 120, 140, "#ffe98a", 1))
    c.add(at(256, 122, fist(c, "#e8b98a", "#bf8a5c"), turn=26, scale=1.15))
    arm = "".join(line(f"M-46 {y}L46 {y - 22}", INK, 25) + line(f"M-44 {y}L44 {y - 22}", "#f3ead0", 16) for y in (76, 98, 120, 142, 164, 186))
    c.add(at(256, 122, arm, turn=26), ring(256, 130, 122, 40, "#c98a1f", 13, turn=-18), ring(256, 130, 122, 40, "#fff3a0", 6, turn=-18), rune("M250 98V146M232 112L250 98L268 112M236 134H264", "#fffbe0", "#ffb52e", 5), sparks(6, 14, "#fff6c9"))


@card("sonnenfeuer", "elf")
def sun_fire(c):
    c.add(c.glow(240, 110, 150, "#ffd84a", 1))
    for i in range(9):
        a = 2 * math.pi * i / 9
        c.add(flame(240 + 62 * math.cos(a), 104 + 62 * math.sin(a), 36, 54, "#f0642c", "#ffc83f", 4, math.degrees(a) + 90))
    c.add(circle(240, 104, 60, "#ffab2e", 5), swirl(240, 104, 50, 50, "#ffe98a", 14, 1.5, 0.5), c.glow(240, 104, 40, "#ffffff", 1))
    skin = "#e8b98a"
    c.add(*[path(taper(p, 27, 17), skin, 5) for p in ([(190, 238), (156, 204), (136, 166)], [(212, 236), (190, 200), (178, 174)], [(268, 236), (290, 200), (302, 174)], [(284, 246), (330, 214), (346, 176)])], c.shaded("M168 232Q240 200 304 232Q300 280 272 300H200Q170 280 168 232Z", skin, path("M250 190H330V310H240Q290 260 250 190Z", "#bf8a5c", 0)))


@card("sternenklinge", "elf")
def star_blade(c):
    c.add(c.glow(270, 110, 160, "#ffe98a", 0.9), at(176, 222, blade(c, 226, 30, "#fff6d8", "#e0b85a", w=5) + hilt("#2f7a4a", GOLD, 58, 44, "#4fd98a"), turn=44), at(176, 222, path("M-36 -6C-54 -30 -40 -48 -22 -40C-30 -30 -26 -14 -12 -6ZM36 -6C54 -30 40 -48 22 -40C30 -30 26 -14 12 -6Z", GOLD, 4), turn=44))
    c.add(*[star(x, y, r, r * .42, 5, "#ffe98a", 4) for x, y, r in ((190, 100, 21), (324, 190, 17), (262, 54, 13), (250, 236, 12))], spark(334, 60, 32), sparks(6, 14, "#fff6c9"))


# ---- Halfling

@card("ahnenstein", "halfling", "troll")
def ancestor_stone(c):
    c.add(c.glow(238, 150, 160, "#5fd0ff", 0.7), stone(c, 238, 156, 112, 104, "#3f5688", "#2a3a66", 5, 11, line("M150 130Q170 80 230 66", "#7f9ad0", 6)))
    c.add(rune("M238 96V220M238 130L276 100M238 130L200 100M238 178L270 208M238 178L206 208", "#d9fbff", "#4fc8ff", 8), rune("M166 158L180 146L194 158L180 170ZM284 158L298 146L312 158L298 170Z", "#a8f0ff", "#4fc8ff", 4), sparks(3, 10, "#c9f6ff"))


@card("beulenmacher", "halfling")
def bump_maker(c):
    c.add(*[line(d, "#ffffff", w, 0.4) for d, w in (("M380 40L300 92", 9), ("M396 96L330 134", 6), ("M340 14L268 62", 6), ("M392 156L346 178", 5))])
    c.add(stone(c, 220, 170, 92, 82, "#a09a8c", "#746e62", 9, 11, line("M150 146Q166 110 212 102", "#cfc9b8", 6)))
    c.add(path("M164 146L212 164Q202 186 178 178Q164 168 164 146ZM276 146L228 164Q238 186 262 178Q276 168 276 146Z", "#fff6d8", 5), circle(194, 168, 6, INK, 0), circle(246, 168, 6, INK, 0), line("M156 138L212 156M284 138L228 156", INK, 8), path("M182 212Q220 188 258 212Q220 228 182 212Z", "#4a2f2a", 5), teeth(192, 248, 205, 4, 9), star(142, 250, 17, 8, 5, "#ffd84a", 4), star(180, 274, 11, 5, 5, "#ffd84a", 3), star(112, 212, 11, 5, 5, "#ffd84a", 3))


@card("blinky", "halfling")
def blinky(c):
    c.add(c.glow(238, 156, 160, "#6fd8ff", 0.9), c.shaded("M150 186C140 116 186 66 242 70C306 72 340 126 326 186C314 238 278 248 238 248C194 248 158 236 150 186Z", "#4f9fe8", path("M260 60C330 120 300 210 250 256H350V60Z", "#2f6fc0", 0), line("M170 160Q176 110 222 94", "#d9f6ff", 9)))
    c.add(star(238, 162, 54, 24, 5, "#fff3a0", 5), circle(224, 158, 6, INK, 0), circle(252, 158, 6, INK, 0), line("M226 174Q238 184 250 174", INK, 4), *[at(238, 156, line("M0 -112V-134", "#fff6c9", 7), turn=t) for t in range(-100, 101, 25)], sparks(4, 9))


@card("gluecksbrosche", "halfling")
def lucky_brooch(c):
    c.add(line("M116 236L356 62", INK, 11), line("M116 236L356 62", GOLD, 5), circle(116, 236, 13, GOLD))
    leafy = path("M0 0C-14 -30 -62 -44 -68 -84C-70 -112 -30 -122 0 -90C30 -122 70 -112 68 -84C62 -44 14 -30 0 0Z", "#58b84e", 5) + path("M2 -6C10 -30 54 -46 60 -84C62 -104 34 -110 4 -84Z", "#3a8c3f", 0) + line("M0 -10V-76", "#c5f08a", 4)
    c.add(*[at(236, 150, leafy, turn=t, scale=0.92) for t in (0, 90, 180, 270)], circle(236, 150, 20, GOLD, 5), circle(236, 150, 11, "#ff8a5a", 3), sparks(6, 10, "#fff3a0"))


@card("improvisieren", "halfling")
def improvise(c):
    c.add(*[line(d, "#ffffff", 9, 0.35) for d in ("M118 60Q88 130 116 206", "M146 40Q104 74 98 116")])
    c.add(path(taper([(280, 190), (330, 236), (384, 286)], 26, 30), WOOD, 5), circle(372, 274, 6, "#4a2a1a", 3), path("M262 190L284 168L310 194L288 216Z", IRON, 5), c.shaded("M110 122A94 94 0 1 0 298 122A94 94 0 1 0 110 122Z", "#5d646e", path("M220 10H320V240H200Q300 130 220 10Z", "#3f454f", 0)), circle(204, 122, 72, "#343a44", 5), line("M150 110Q158 74 194 64", "#8d949c", 7))
    c.add(at(204, 124, path("M-38 0C-46 -30 -16 -40 0 -34C22 -46 46 -26 38 0C46 26 16 36 -4 30C-28 38 -46 22 -38 0Z", "#fffaf0", 4), circle(2, -2, 15, "#ffc02e", 4), circle(-3, -7, 4, "#fff0b0", 0)), star(130, 226, 21, 9, 6, "#ffd84a", 4))


@card("kieselfreunde", "halfling")
def pebble_friends(c):
    c.add(c.shaded("M170 90C130 140 112 200 132 250Q230 280 316 250C334 200 312 140 276 90Q222 76 170 90Z", "#a8784a", path("M250 70H340V280H230Q300 180 250 70Z", "#7a5230", 0), line("M176 130Q150 180 154 236M224 120V240", "#8a5f38", 5)), path("M160 84L176 40Q222 26 270 40L286 84Q222 104 160 84Z", "#c08f5a", 5), rope([(162, 92), (224, 106), (286, 90)], w=8))
    c.add(*[stone(c, x, y, rx, ry, a, b, s, 9, circle(x - rx * .32, y - 3, 3.6, INK, 0) + circle(x + rx * .32, y - 3, 3.6, INK, 0) + line(f"M{x - 6} {y + 7}Q{x} {y + 13} {x + 6} {y + 7}", INK, 3), w=4) for x, y, rx, ry, a, b, s in ((198, 44, 27, 22, "#a7b0b8", "#7f8890", 1), (246, 40, 26, 24, "#c9a27a", "#9c7750", 2), (352, 236, 30, 25, "#8fb09a", "#67876f", 3), (128, 254, 29, 24, "#a7b0b8", "#7f8890", 4), (322, 268, 24, 19, "#c9a27a", "#9c7750", 6))], path("M200 176H256V226H200Z", "#d9b27a", 4), line("M206 182l8 0M242 182l8 0M206 220l8 0M242 220l8 0", INK, 3))


@card("pssst-maentelchen", "halfling")
def hush_cloak(c):
    c.add(c.shaded("M236 40C186 44 170 90 178 132C146 156 126 230 116 296H358C348 230 326 156 294 132C302 90 286 44 236 40Z", "#8a5f3f", path("M246 30H380V300H246Q310 160 246 30Z", "#61402a", 0), line("M190 160Q160 220 158 296M282 160Q314 220 314 296", "#6f4a30", 6)))
    c.add(path("M236 64C204 68 194 98 200 130Q236 150 272 130C278 98 268 68 236 64Z", "#1d120e", 5), oval(220, 106, 9, 11, "#fff6d8", 0), oval(252, 106, 9, 11, "#fff6d8", 0), circle(222, 108, 4.5, INK, 0), circle(250, 108, 4.5, INK, 0), line("M236 150V296", INK, 5), circle(236, 158, 13, GOLD), path("M214 224H258V262H214Z", "#a8754a", 4), line("M218 230h36M218 256h36", "#e0b27a", 3))
    c.add(at(276, 196, path("M-22 -14Q-20 -28 0 -26Q22 -24 22 2Q18 24 -4 22Q-24 16 -22 -14Z", "#e8b98a", 5)), path(taper([(262, 186), (246, 152), (240, 122)], 17, 12), "#e8b98a", 4))


@card("sausekraut", "halfling")
def pipe(c):
    c.add(*[fade(swirl(x, y, r, r * .8, "#eafff6", 9, 1.4, i), 0.8) for i, (x, y, r) in enumerate(((150, 74, 30), (196, 42, 24), (126, 34, 19)))])
    c.add(path(taper([(386, 92), (310, 150), (240, 226), (190, 232)], 11, 24), WOOD, 5), path("M372 78L398 84L394 106L368 108Z", INK, 4))
    c.add(c.shaded("M120 136L110 94L146 116H186L222 94L212 136Q226 196 196 236Q166 256 136 236Q106 196 120 136Z", "#d9713a", path("M172 90H240V260H166Q210 180 172 90Z", "#a84e26", 0)), path("M134 176Q166 160 198 176Q192 220 166 232Q140 220 134 176Z", "#fff0d8", 4), line("M134 156l20 8M198 156l-20 8", INK, 6), path("M156 200H176L166 214Z", INK, 0), oval(166, 116, 26, 8, "#4a2a1a", 4), c.glow(166, 112, 20, "#ff9a2e", 1), *[leaf(x, y, 0.6, t) for x, y, t in ((262, 266, 60), (300, 280, 100), (330, 250, 30))])


@card("schmuckdolch", "halfling")
def jewel_dagger(c):
    sheath = c.shaded("M-24 0H24L18 128Q0 156 -18 128Z", "#b52f3c", path("M4 -10H40V160H2Z", "#7f1f30", 0)) + path("M-27 -4H27V18H-27Z", GOLD, 5) + path("M-20 108H20L14 132Q0 156 -14 132Z", GOLD, 5) + path("M0 36L12 58L0 80L-12 58Z", "#4fd9c0", 4)
    c.add(at(214, 178, sheath, turn=42), at(290, 96, path("M-11 -72H11V0H-11Z", "#2f6a5a", 5) + "".join(line(f"M-10 {y}L10 {y - 8}", GOLD, 4) for y in (-14, -30, -46, -60)) + path("M-46 -4Q0 -18 46 -4L42 16Q0 4 -42 16Z", GOLD, 5) + circle(0, -84, 18, GOLD, 5) + circle(0, -84, 9, "#e8304a", 3) + circle(0, 2, 9, "#4fd9c0", 4) + path("M-13 14H13V36H-13Z", STEEL, 4), turn=42), sparks(3, 12, "#fff3a0"), rope([(196, 200), (150, 176), (132, 220), (160, 262)], "#c9a15c", w=5))


@card("zauberzwille", "halfling")
def slingshot(c):
    c.add(c.glow(312, 92, 90, "#7fd8ff", 0.9), path(taper([(170, 292), (196, 226), (206, 186)], 34, 30), WOOD, 5), path(taper([(206, 200), (150, 150), (146, 74)], 30, 20), WOOD, 5), path(taper([(204, 204), (262, 180), (278, 214 - 60), (276, 110)], 30, 20), WOOD, 5), *[line(f"M{x} {y}l28 12", WOOD_DARK, 5) for x, y in ((166, 262), (174, 244), (182, 226))])
    c.add(*[line(d, color, w) for color, w in ((INK, 12), ("#c0563a", 6)) for d in ("M146 84L330 66", "M276 116L330 66")], *[path(d, LEATHER, 4) for d in ("M132 76L160 74L162 94L134 96Z", "M262 108L290 108V128H262Z")], at(338, 64, shard([(0, -36), (24, -10), (16, 26), (-12, 32), (-26, 2)], "#4fb0f0", "#c9f3ff", 5), turn=16), sparks(5, 9, "#d9f6ff"))


# ---- Troll

@card("geisterspeer", "troll")
def ghost_spear(c):
    c.add(c.glow(310, 90, 120, "#8ffbe8", 0.8), *[at(330, 74, swirl(-90, 0, 130, r, "#d9fff6", 6, 1.2, p, 0.6), turn=-38) for r, p in ((34, 0), (46, 2.4))])
    c.add(at(372, 44, line("M-330 0H-70", INK, 17), line("M-330 0H-70", WOOD, 9), path("M0 0L-52 -30L-96 -14V14L-52 30Z", "#c9fff2", 5), path("M0 0L-52 30L-96 14V0Z", "#6fd0c0", 0), path("M0 0L-52 -30L-96 -14V14L-52 30Z", "none", 5), path("M-112 -13H-90V13H-112Z", "#b5482a", 4), leaf(-112, 12, 0.7, 160, "#d9553b", "#a8352a"), leaf(-124, 10, 0.7, 190, "#f3ead0", "#c9b88a"), turn=-38), sparks(4, 10, "#d9fff6"))


@card("horn-des-haeuptlings", "troll")
def chief_horn(c):
    c.add(rope([(134, 180), (150, 70), (250, 34), (334, 110)], LEATHER, w=6))
    c.add(c.shaded("M108 170C106 250 200 280 270 236C320 204 330 150 384 128L356 70C290 92 276 154 240 186C206 214 160 208 138 156Z", BONE, path("M120 230C200 260 260 210 290 160C310 130 340 110 390 110V300H110Z", "#c9ac7c", 0)), path("M350 62Q376 58 394 126Q376 140 362 136Q340 100 350 62Z", "#5a3a24", 5), oval(371, 98, 14, 34, "#2a1812", 4, turn=-14), path("M104 154L142 142L148 172L110 186Z", GOLD, 5), path("M240 180L268 224L254 242L222 200Z", "#b5482a", 5), path("M306 118L330 158L316 176L292 138Z", "#b5482a", 5), *[line(d, "#ffffff", 7, 0.5) for d in ("M392 40l-14 14", "M366 20l-6 20")])


def bone_club(c):
    spikes = "".join(at(x, y, path("M-12 8L0 -38L12 8Z", BONE, 5), turn=t) for x, y, t in ((-50, -96, -70), (50, -96, 70), (-46, -140, -44), (46, -140, 44), (0, -164, 0), (-46, -54, -100), (46, -54, 100)))
    return (path("M-13 -40H13L17 96Q0 108 -17 96Z", WOOD, 5) + "".join(line(f"M-14 {y}L14 {y - 8}", "#b5482a", 6) for y in (44, 60, 76)) + spikes
            + stone(c, 0, -98, 56, 68, "#8a8f98", "#5f646e", 7, 11) + path("M-56 -112Q0 -86 56 -116L58 -84Q0 -54 -58 -82Z", "#b8372e", 5) + line("M-30 -96L-14 -74M30 -98L14 -76M0 -88V-68", "#f3d9a0", 4) + circle(-26, -128, 5, "#5f646e", 0) + circle(20, -136, 6, "#5f646e", 0))


@card("knochenkeule", "troll")
def bone_club_card(c):
    c.add(at(206, 184, bone_club(c), turn=34, scale=1.12))


@card("krawumm", "troll")
def smash(c):
    c.add(c.glow(230, 212, 170, "#ffd84a", 0.9), star(226, 214, 128, 66, 11, "#ff8a2e", 5, 0.1), star(226, 214, 94, 48, 11, "#ffe08a", 0, 0.3))
    c.add(at(330, 86, bone_club(c), turn=226, scale=1.05), *[stone(c, x, y, r, r * .8, "#7d8690", "#565e68", i, 7, w=4) for i, (x, y, r) in enumerate(((112, 140, 14), (134, 92, 10), (100, 246, 16), (348, 250, 17), (372, 196, 10), (158, 276, 12), (300, 280, 12)))], line("M112 288L160 270L196 286L240 268L286 288L340 272", INK, 5))


@card("kroetensmoothie", "troll")
def toad_smoothie(c):
    c.add(oval(228, 270, 104, 13, "#1d3a3a", 0), c.shaded("M150 78Q120 170 150 262Q228 282 306 262Q336 170 306 78Q228 62 150 78Z", WOOD, path("M250 60H350V290H240Q300 170 250 60Z", WOOD_DARK, 0), line("M188 74Q170 170 188 268M228 70V272M268 74Q286 170 268 268", "#5a341d", 4)), path("M140 112Q228 132 316 112L320 136Q228 158 136 136ZM136 206Q228 228 320 206L316 230Q228 250 140 230Z", "#8d949c", 5), oval(228, 80, 78, 17, "#58b84e", 5), circle(200, 80, 7, "#b6f08a", 3), circle(246, 76, 9, "#b6f08a", 3), circle(270, 84, 5, "#b6f08a", 3))
    c.add(at(228, 172, path("M-46 14Q-50 -20 -26 -22Q0 -32 26 -22Q50 -20 46 14Q0 40 -46 14Z", "#6fbf4a", 5), circle(-24, -26, 14, "#6fbf4a", 5), circle(24, -26, 14, "#6fbf4a", 5), circle(-24, -26, 7, "#fff3a0", 3), circle(24, -26, 7, "#fff3a0", 3), line("M-24 -31V-21M24 -31V-21", INK, 4), path("M-24 4Q0 16 24 4Q18 24 0 24Q-18 24 -24 4Z", "#3a1f24", 4)), path("M218 194H238V216Q244 236 228 246Q212 236 218 216Z", "#9bf07a", 4), oval(228, 254, 26, 7, "#7be35f", 3))


@card("omas-helm", "troll")
def grandma_helmet(c):
    horn = path("M-56 -40C-104 -40 -128 -84 -108 -126C-100 -92 -80 -80 -44 -76Z", BONE, 5) + line("M-84 -60l12 -16M-98 -78l14 -10", "#b09468", 4)
    c.add(at(236, 156, both_sides(horn)), c.shaded("M150 160Q146 56 236 54Q326 56 322 160L304 196L300 236L272 226L262 256L236 240L210 256L200 226L172 236L168 196Z", "#e0cfa8", path("M250 40H340V270H244Q300 160 250 40Z", "#b39c74", 0)), path("M170 150Q200 132 220 158Q214 188 188 188Q168 178 170 150ZM302 150Q272 132 252 158Q258 188 284 188Q304 178 302 150Z", "#2a1812", 5), path("M236 176L224 206H248Z", "#2a1812", 4), c.glow(196, 164, 16, "#6ff0e0", 1), c.glow(276, 164, 16, "#6ff0e0", 1))
    c.add(path("M154 122Q236 88 318 122L320 142Q236 108 152 142Z", "#b8372e", 5), path("M236 88L250 112L236 134L222 112Z", GOLD, 4), at(174, 230, path("M-9 0Q-22 24 -8 46Q8 28 9 0Z", BONE, 5)), at(298, 230, path("M9 0Q22 24 8 46Q-8 28 -9 0Z", BONE, 5)))


@card("opas-guertel", "troll")
def grandpa_belt(c):
    c.add(c.shaded("M92 112Q236 164 396 104L400 186Q236 252 92 194Z", LEATHER, path("M90 160Q236 214 400 150V260H90Z", LEATHER_DARK, 0)), line("M92 126Q236 178 396 118M92 180Q236 236 400 172", "#e0a868", 4), *[circle(x, y, 7, GOLD, 4) for x, y in ((116, 156), (146, 168), (330, 164), (362, 152))])
    c.add(ring(238, 172, 76, 66, INK, 26), ring(238, 172, 76, 66, GOLD, 16), at(238, 170, path("M-48 -18Q-46 -56 0 -56Q46 -56 48 -18Q50 8 28 18V40H-28V18Q-50 8 -48 -18Z", BONE, 5), circle(-19, -12, 14, "#2a1812", 0), circle(19, -12, 14, "#2a1812", 0), path("M0 2L-7 16H7Z", "#2a1812", 0), line("M-12 26V40M0 26V40M12 26V40", INK, 4), path("M-46 -34Q-80 -40 -80 -72Q-62 -58 -36 -52ZM46 -34Q80 -40 80 -72Q62 -58 36 -52Z", BONE, 5), c.glow(-19, -12, 9, "#ff8a3c", 1), c.glow(19, -12, 9, "#ff8a3c", 1)))


@card("schulterramme", "troll")
def shoulder_ram(c):
    for x, y, t, s in ((186, 96, -34, 1.0), (280, 84, 14, 1.15)):
        c.add(at(x, y, c.shaded("M-26 26Q-18 -30 10 -76Q22 -20 26 26Z", BONE, path("M4 30Q14 -20 10 -80L40 30Z", "#c9ac7c", 0)), line("M-19 4Q0 12 21 2", "#a88a5c", 4), turn=t, scale=s))
    c.add(c.shaded("M126 206C120 130 176 84 242 84C318 86 362 146 354 224Q300 196 238 212Q182 222 126 206Z", LEATHER, path("M270 70C330 120 320 190 296 230H380V60Z", LEATHER_DARK, 0), line("M146 188C148 138 190 104 240 104", "#d99a60", 6)), c.shaded("M132 214Q184 228 238 216Q298 202 350 230Q338 270 290 264Q206 282 138 246Z", "#7a4426", path("M280 190H370V280H270Z", "#56301c", 0)))
    c.add(*[circle(x, y, 6, "#c5cbd0", 4) for x, y in ((156, 196), (200, 200), (244, 194), (290, 194), (330, 206), (156, 234), (240, 246), (322, 246))], *[line(d, "#ffffff", 9, 0.3) for d in ("M96 110l-4 60", "M112 70l-8 24")])


@card("wurfbeil", "troll")
def throwing_axe(c):
    axe = (path("M-11 -112Q0 -124 11 -112L15 118Q0 130 -15 118Z", BONE, 5) + c.shaded("M8 -104C40 -118 74 -132 98 -120C118 -84 116 -40 92 -8C70 -20 40 -36 8 -42Z", "#dccfb4", path("M60 -140C84 -96 80 -40 60 0H130V-140Z", "#f6ecd6", 0)) + path("M-8 -98L-52 -84L-10 -56Z", "#dccfb4", 5) + "".join(line(f"M-16 {y}L16 {y - 12}", LEATHER, 8) for y in (-50, -66, -82, -96)) + "".join(line(f"M-14 {y}L14 {y - 8}", "#b5482a", 6) for y in (62, 78, 94)))
    c.add(*[fade(swirl(232, 156, r, r, "#ffffff", w, 0.45, p), 0.35) for r, w, p in ((136, 12, 0.3), (132, 12, 3.4))], at(224, 152, axe, turn=32), rope([(168, 246), (140, 270), (180, 284), (210, 262)], LEATHER, w=5))


# ---- Items

@card("gluecksbringer", "item")
def lucky_charm(c):
    c.add(rope([(150, 84), (190, 24), (286, 24), (322, 84)], "#c9a15c", w=6), c.glow(238, 170, 110, "#ffe08a", 0.6), *[at(238, 168, path("M-14 -72L0 -106L14 -72Z", GOLD, 5), turn=t) for t in range(0, 360, 45)], circle(238, 168, 78, GOLD, 5), ring(238, 168, 60, 60, GOLD_DARK, 6))
    c.add(c.shaded("M238 118L280 148L268 200L238 218L208 200L196 148Z", "#a855e0", path("M238 100V230H300V100Z", "#7a34b0", 0)), path("M238 118L254 150L238 166L222 150Z", "#e8c9ff", 0), sparks(5, 8, "#fff3c0"))


@card("heiltrank", "item")
def healing_potion(c):
    c.add(c.glow(236, 170, 110, "#8fff8a", 0.6), at(236, 158, bottle(c, "#d9f3e0", "#4fcf5a", level=0.62), scale=1.35), rope([(212, 98), (236, 106), (262, 98)], w=6))
    c.add(at(300, 140, path("M-22 -28L0 -42L22 -28V34H-22Z", "#f3e2b8", 5), circle(0, -26, 5, "#8a5a38", 3), path("M0 22C-22 6 -16 -14 0 -4C16 -14 22 6 0 22Z", "#e0405a", 4), turn=16), line("M262 100L296 104", INK, 5), *[circle(x, y, r, "#c9ffc0", 3) for x, y, r in ((220, 200, 8), (250, 214, 6), (240, 180, 5))])


@card("medizintasche", "item")
def medicine_bag(c):
    c.add(at(172, 82, bottle(c, "#d9ecf3", "#e0405a", level=0.6), turn=-10, scale=0.62), at(226, 66, bottle(c, "#d9ecf3", "#4fa8f0", level=0.6), scale=0.66), *[leaf(x, y, 1.0, t) for x, y, t in ((276, 110, -10), (300, 112, 24), (320, 120, 48))])
    c.add(c.shaded("M126 120Q236 96 348 120L364 244Q238 286 110 244Z", LEATHER, path("M260 90H380V290H250Q310 190 260 90Z", LEATHER_DARK, 0)), path("M120 114Q236 88 354 114L340 184Q236 216 134 184Z", "#b8703c", 5), line("M136 126Q236 104 338 126M142 176Q236 202 330 176", "#e8b27a", 4), circle(238, 196, 24, "#fff6e4", 5), path("M232 180H244V190H254V202H244V212H232V202H222V190H232Z", "#d8283c", 3))


@card("rucksack", "item")
def backpack(c):
    c.add(path("M138 40H338Q352 62 338 86H138Q124 62 138 40Z", "#4f8a5a", 5), oval(338, 63, 15, 24, "#3a6b46"), swirl(338, 63, 9, 15, INK, 3, 1.2), *[path(f"M{x} 36H{x + 15}V92H{x}Z", LEATHER, 4) for x in (178, 284)])
    c.add(c.shaded("M146 100Q236 72 330 100Q356 180 340 262Q238 288 134 262Q120 180 146 100Z", "#b8854a", path("M260 80H370V290H250Q310 180 260 80Z", "#8a5f30", 0)), path("M140 98Q236 66 336 98L330 158Q236 190 146 158Z", "#c99a5a", 5), path("M178 194H298V254Q238 266 178 254Z", "#a8743c", 5), path("M174 188H302V210Q238 226 174 210Z", "#c99a5a", 5), *[path(f"M{x} 140H{x + 16}V182H{x}Z", LEATHER, 4) + path(f"M{x - 4} 164H{x + 20}V178H{x - 4}Z", GOLD, 4) for x in (178, 282)], circle(238, 214, 7, GOLD, 4), path("M118 176Q102 220 134 246", "none", 6))


@card("trinkschlauch", "item")
def waterskin(c):
    c.add(rope([(176, 120), (130, 60), (220, 24), (330, 44), (346, 130), (300, 190)], "#5aa84f", w=7), c.shaded("M206 92C140 130 120 200 164 244C220 284 310 262 330 206C340 160 300 116 254 96Z", "#b8703c", path("M250 70C320 130 310 220 220 280H370V80Z", "#86491f", 0), line("M176 220C140 190 170 140 200 122", "#e0a060", 7)))
    c.add(path("M200 98L208 58H250L258 100Q230 112 200 98Z", BONE, 5), path("M210 34H248V60H210Z", WOOD, 5), line("M150 170Q230 220 324 190", INK, 5), *[line(f"M{x} {y}l4 16", INK, 4) for x, y in ((180, 182), (212, 194), (244, 198), (276, 194))], path("M236 214Q254 236 236 246Q218 236 236 214Z", "#6fc8ff", 4))


@card("opas-glasauge", "item")
def glass_eye(c):
    c.add(*[at(238, 152, path("M-20 -70L0 -124L20 -70Z", "#c0392e", 5), turn=t) for t in (-100, -72, -44, -16, 16, 44, 72, 100, 140, 180, 220)])
    c.add(c.shaded("M108 152Q170 62 238 62Q306 62 368 152Q306 242 238 242Q170 242 108 152Z", "#d8432e", path("M250 50H380V260H240Q320 150 250 50Z", "#a02c22", 0)), path("M134 152Q184 92 238 92Q292 92 342 152Q292 212 238 212Q184 212 134 152Z", "#fff0e0", 5), circle(238, 152, 52, "#9a4fe0", 5), circle(238, 152, 36, "#c98aff", 0), path("M238 108Q254 152 238 196Q222 152 238 108Z", INK, 0), oval(222, 130, 9, 12, "#ffffff", 0), *[line(d, "#d8432e", 3) for d in ("M150 152l22 -6l10 8", "M326 152l-22 -8l-10 6")], circle(238, 74, 6, GOLD, 3), circle(238, 230, 6, GOLD, 3))


# ---- Loot, one to three stars

@card("arkanes-monokel", "loot:slate")
def monocle(c):
    c.add(line("M330 210Q392 230 372 290M146 100Q100 80 112 20", INK, 17), line("M330 210Q392 230 372 290M146 100Q100 80 112 20", LEATHER, 9), c.shaded("M130 154A108 108 0 1 0 346 154A108 108 0 1 0 130 154Z", LEATHER, path("M250 30H370V280H240Q330 150 250 30Z", LEATHER_DARK, 0)), *[at(238, 154, circle(0, -91, 6, GOLD, 4), turn=t) for t in range(0, 360, 36)], circle(238, 154, 76, GOLD, 5), c.shaded("M174 154A64 64 0 1 0 302 154A64 64 0 1 0 174 154Z", "#4fb8f0", path("M238 90Q300 150 230 220H310V80Z", "#2f86cf", 0), fade(path("M190 130Q206 100 240 98L200 176Q184 160 190 130Z", "#ffffff", 0), 0.7)), rune("M238 124V184M218 138L258 170M258 138L218 170", "#e6fbff", "#8fe6ff", 4), sparks(3, 8))


@card("banner-des-mutes", "loot:orange")
def courage_banner(c):
    c.add(path("M150 24H164V294H150Z", WOOD, 5), circle(157, 20, 13, GOLD), path("M140 48H364V60H140Z", WOOD, 5), circle(368, 54, 9, GOLD), c.shaded("M170 60H350V222L304 196L260 250L216 196L170 222Z", "#f0b93a", path("M280 50H360V260H270Q310 150 280 50Z", "#c98a1f", 0), line("M182 72H338V198L304 178L260 226L216 178L182 198Z", "#fff0b0", 5)))
    c.add(at(260, 128, path("M-44 -28L-22 -6L0 -40L22 -6L44 -28L34 32H-34Z", "#c0392e", 5), circle(0, 10, 9, "#ffe08a", 3), circle(0, -42, 7, "#ffe08a", 3), circle(-45, -29, 6, "#ffe08a", 3), circle(45, -29, 6, "#ffe08a", 3)), c.glow(260, 130, 100, "#fff3a0", 0.25), sparks(4, 9, "#fff3a0"))


@card("fluchbrecher", "loot:violet")
def curse_breaker(c):
    c.add(rope([(150, 20), (196, 90), (240, 104), (290, 86), (330, 16)], "#4a3f5a", w=6), c.glow(240, 176, 130, "#d9b0ff", 0.9), shard([(240, 80), (284, 126), (272, 220), (240, 276), (208, 220), (196, 126)], "#b88af0", "#e6ccff", 6), path("M240 80L254 140L240 276L272 220L284 126Z", "#8f5fd0", 0), line("M196 126L226 140L254 140L284 126M226 140L240 276L254 140M226 140L240 80L254 140", INK, 3))
    c.add(*[line(d, color, w) for color, w in ((INK, 14), ("#3a3048", 7)) for d in ("M200 128Q240 156 284 122", "M200 172Q240 146 280 180", "M206 216Q240 190 274 214", "M206 178Q240 214 276 176")], sparks(6, 13, "#f3e6ff"))


@card("klinge-des-windes", "loot:teal")
def wind_blade(c):
    for r, w, p, o in ((130, 9, 0.6, 0.6), (106, 14, 3.2, 0.7), (76, 8, 5, 0.6)):
        c.add(fade(swirl(240, 150, r, r * .8, "#f0fffb", w, 0.9, p), o))
    c.add(at(196, 210, blade(c, 210, 38, "#d9f6ee", "#8fc9be", w=5) + hilt("#2f7f86", "#dfe6ea", 56, 46, "#6ff0e0"), turn=44), *[fade(swirl(x, y, r, r * .7, "#ffffff", 7, 1.3, p), 0.85) for x, y, r, p in ((292, 176, 36, 0), (222, 104, 30, 2))], sparks(4, 8))


@card("lebendige-stiefel", "loot:green")
def living_boots(c):
    def boot(tint, dark):
        return c.shaded("M-34 -92Q0 -102 36 -92L34 -6Q74 2 88 30L86 52H-40Q-48 -20 -34 -92Z", tint, path("M12 -110H60V-4Q100 0 100 60H-10Q30 -20 12 -110Z", dark, 0)) + path("M-44 46H92V62H-44Z", "#4a2a1a", 5) + path("M-40 -98Q0 -112 42 -98L40 -72Q0 -86 -38 -72Z", "#e0b27a", 5) + "".join(line(f"M-4 {y}L24 {y + 6}", "#f3e2b8", 5) for y in (-50, -32, -14)) + oval(34, 14, 10, 12, "#fff6d8", 4) + oval(60, 20, 8, 10, "#fff6d8", 4) + circle(37, 15, 4, INK, 0) + circle(62, 21, 4, INK, 0) + line("M40 36Q56 44 74 36", INK, 4)
    c.add(at(170, 128, boot("#a8683a", "#7a4624"), turn=-12, scale=0.92), at(268, 182, boot("#c07a44", "#8a5028"), turn=5, scale=1.05), *[line(d, "#ffffff", 7, 0.4) for d in ("M108 226l-10 28", "M136 230l-6 34", "M340 96q20 6 24 26")])


@card("anspornen", "loot:orange")
def spur_on(c):
    c.add(c.glow(246, 130, 140, "#fff0a0", 0.9), *[at(246, 140, path("M-10 -112L0 -150L10 -112Z", "#fff3a0", 4), turn=t) for t in range(-90, 91, 30)], at(238, 142, fist(c, "#8f5fd0", "#6a3fa8"), turn=6, scale=1.35), *[path(f"M{x} {y}l-10 24l20 -4Z", "#a87ae6", 4) for x, y in ((196, 214), (222, 226), (250, 226), (276, 210))], path("M188 246Q236 268 288 242L294 270Q236 294 184 272Z", GOLD, 5), circle(238, 270, 8, "#e0405a", 4))


@card("himmelsrune", "loot:blue")
def sky_rune(c):
    c.add(c.glow(238, 154, 150, "#8fb8ff", 0.8), c.shaded("M238 34C306 40 346 130 336 196C322 254 280 274 238 274C196 274 154 254 140 196C130 130 170 40 238 34Z", "#2f468a", path("M260 20C340 100 310 220 240 290H360V20Z", "#1f3068", 0), line("M160 170C160 116 190 74 220 60", "#7f9ae0", 8)), star(238, 164, 74, 30, 8, "#fff3a0", 5, 0), star(238, 164, 40, 18, 8, "#ffffff", 0, math.pi / 8), *[star(x, y, 9, 4, 4, "#d9ecff", 0) for x, y in ((190, 100), (284, 92), (180, 232), (296, 236), (240, 66))], sparks(5, 12))


@card("schicksalsmuenze", "loot:green")
def coin_of_fate(c):
    c.add(c.glow(238, 150, 150, "#ffe98a", 0.9), oval(252, 156, 110, 112, GOLD_DARK, 6), circle(236, 150, 110, GOLD, 6), ring(236, 150, 88, 88, GOLD_DARK, 7), *[at(236, 150, circle(0, -99, 4, "#fff0b0", 0), turn=t) for t in range(0, 360, 20)], line("M150 130Q164 74 212 58", "#fff3c0", 8))
    c.add(at(236, 150, path("M0 -62C44 -62 62 -28 62 0C62 40 30 62 0 62C-14 62 -20 54 -12 40C10 38 24 20 24 0C24 -20 10 -34 -8 -34C-24 -34 -30 -50 -20 -58Q-10 -62 0 -62Z", "#fff0b0", 5), path("M-36 -36L-26 -8L-52 -20L-34 10L-58 14L-30 34", "none", 5), circle(26, -34, 6, INK, 0)), sparks(5, 13, "#fff6c9"))


@card("waffengift", "loot:toxic")
def weapon_poison(c):
    c.add(c.glow(290, 100, 130, "#c8ff5a", 0.8), at(166, 262, blade(c, 250, 54, STEEL, STEEL_DARK), turn=44), at(166, 262, path("M-27 -120Q-18 -96 -8 -124Q0 -84 10 -126Q18 -100 27 -120V-200L0 -250L-27 -200Z", "#8fe83f", 5) + path("M8 -128L4 -232L22 -198V-122Z", "#5ab82a", 0) + line("M-14 -150V-196", "#eaffc0", 6), turn=44))
    c.add(*[path(f"M{x} {y}Q{x + 14 * s} {y + 24 * s} {x} {y + 30 * s}Q{x - 14 * s} {y + 24 * s} {x} {y}Z", "#8fe83f", 4) for x, y, s in ((330, 160, 1), (300, 204, 1.2), (352, 210, 0.8), (262, 232, 0.8))], sparks(5, 10, "#eaffc0"))


@card("wurfschild-des-gladiators", "loot:brown")
def gladiator_shield(c):
    c.add(*[line(d, "#ffffff", w, 0.4) for d, w in (("M92 230Q120 280 190 290", 9), ("M86 194Q90 214 98 230", 6), ("M384 84Q376 50 344 28", 8))])
    c.add(at(242, 152, round_shield(c, 118, 106, "#c98a3f", "#9a6026", GOLD, ring(0, 0, 74, 66, "#7a4620", 6), *[at(0, 0, path("M-9 -40L0 -84L9 -40Z", GOLD, 4), turn=t) for t in range(0, 360, 45)], circle(0, 0, 31, GOLD, 5), circle(0, 0, 14, "#c0392e", 4)), turn=-12), sparks(3, 8, "#fff3c0"))


@card("elixier-der-sorglosigkeit", "loot:teal")
def carefree_elixir(c):
    c.add(c.glow(238, 170, 140, "#ffffff", 0.4), at(158, 172, bottle(c, "#d9f3f0", "#2fc4b8", level=0.62), turn=-10), at(318, 172, bottle(c, "#fbe0e0", "#e84a5a", level=0.62), turn=10), at(238, 154, bottle(c, "#f3ecd0", "#ffb52e", level=0.68), scale=1.2), *[circle(x, y, r, "#ffffff", 3) for x, y, r in ((236, 40, 7), (256, 22, 10), (222, 18, 5), (146, 74, 7), (330, 68, 8), (344, 50, 5))], line("M222 186Q238 200 254 186M226 170v2M250 170v2", INK, 5), sparks(4, 8))


@card("feenkokon", "loot:green")
def fairy_cocoon(c):
    c.add(path(taper([(96, 40), (200, 34), (390, 60)], 16, 24), WOOD, 5), c.glow(238, 166, 150, "#d9ff9a", 0.9), line("M238 46V72", INK, 9), line("M238 46V72", "#eaffd0", 4), c.shaded("M238 60C292 70 312 140 296 200C284 246 258 270 238 284C218 270 192 246 180 200C164 140 184 70 238 60Z", "#d9f3a0", path("M250 50C330 110 310 220 236 290H340V50Z", "#9fcf66", 0), c.glow(232, 170, 50, "#ffffff", 0.95)), *[line(f"M{178 + abs(i - 2) * 5} {104 + i * 36}Q238 {136 + i * 36} {298 - abs(i - 2) * 5} {96 + i * 36}", "#6fa84a", 5) for i in range(5)])
    c.add(*[leaf(x, y, 0.95, t) for x, y, t in ((214, 60, -120), (262, 60, 120), (182, 204, -150), (296, 200, 150), (130, 38, 200), (330, 52, 170))], sparks(6, 14, "#fffbd0"))


@card("geweihte-schulterplatten", "loot:slate")
def holy_pauldrons(c):
    half = c.shaded("M6 -56C54 -76 116 -44 128 26Q124 52 104 60Q56 30 6 32Z", STEEL, path("M70 -80C110 -30 104 20 90 80H150V-80Z", STEEL_DARK, 0), line("M22 -42Q70 -52 98 -14", "#ffffff", 6)) + c.shaded("M8 38Q58 36 102 66Q96 92 80 98Q48 72 8 76Z", STEEL, path("M60 30H120V110H70Z", STEEL_DARK, 0)) + path("M2 -62C60 -84 128 -50 136 30L122 32C112 -34 60 -62 4 -46Z", GOLD, 5) + circle(66, 0, 15, GOLD) + path("M62 -10H70V-4H76V4H70V12H62V4H56V-4H62Z", "#ffffff", 0)
    c.add(c.glow(238, 140, 160, "#fff6c9", 0.9), at(238, 144, both_sides(half)), path("M214 98H262V184H214Z", LEATHER, 5), path("M210 128H266V150H210Z", GOLD, 5), sparks(6, 13))


@card("pyro-falle", "loot:violet")
def pyro_trap(c):
    for x, y, r, color, seed in ((170, 90, 60, "#ffd23f", 1), (300, 76, 66, "#ff5a6a", 2), (238, 148, 46, "#5fe0ff", 3)):
        c.add(c.glow(x, y, r * 1.3, color, 0.7), *[at(x, y, line(f"M0 -{r * .3}V-{r}", color, 6) + circle(0, -r - 8, 5, "#ffffff", 0), turn=t + seed * 9) for t in range(0, 360, 30)], spark(x, y, r * .5))
    for x, t, color in ((180, -14, "#e0405a"), (238, 0, "#3f8fe8"), (296, 14, "#f0b93a")):
        c.add(at(x, 244, line("M0 20V60", INK, 9) + line("M0 20V60", WOOD, 4) + path("M-15 -24H15V28H-15Z", color, 5) + path("M-20 -22L0 -52L20 -22Z", "#fff6e4", 5) + line("M-14 -6L14 -14M-14 14L14 6", "#ffffff", 6), turn=t))


@card("todsicherer-pfeil", "loot:brown")
def surefire_arrow(c):
    c.add(c.glow(290, 150, 140, "#ff9a2e", 0.9), stone(c, 230, 34, 110, 48, "#7d6a5f", "#564539", 1, 10), stone(c, 236, 276, 120, 48, "#7d6a5f", "#564539", 2, 10))
    c.add(at(290, 152, path("M66 0C40 -44 -30 -54 -70 -40C-50 -34 -48 -28 -62 -22C-90 -22 -120 -12 -170 0C-120 12 -90 22 -62 22C-48 28 -50 34 -70 40C-30 54 40 44 66 0Z", "#f0642c", 5), path("M58 0C30 -28 -20 -34 -50 -24C-40 -14 -90 -8 -130 0C-90 8 -40 14 -50 24C-20 34 30 28 58 0Z", "#ffc83f", 0)), at(384, 152, arrow(280, "#fff0c0", WOOD, "#c0392e", 1.4)), sparks(6, 11, "#ffe08a"))


# ---- Loot, four to six stars

@card("arkane-klinge", "loot:blue")
def arcane_blade(c):
    c.add(c.glow(286, 100, 130, "#8fd0ff", 0.9), at(186, 212, blade(c, 218, 48, "#5fa8f8", "#2f62c8", w=5, groove=False) + rune("M0 -40V-160M-9 -66L0 -54L9 -66M-9 -104L0 -92L9 -104M-9 -142L0 -130L9 -142", "#fff3a0", "#ffd23f", 4) + path("M-28 0Q-60 -10 -66 -40Q-36 -30 -20 -18H20Q36 -30 66 -40Q60 -10 28 0Q0 24 -28 0Z", GOLD, 5) + path("M-9 12H9V62H-9Z", "#233a86", 5) + circle(0, 74, 14, GOLD) + circle(0, 0, 11, "#5fe0ff", 4), turn=44), sparks(5, 14, "#d9f0ff"))


@card("magische-haut", "loot:violet")
def magic_skin(c):
    skin = "#5a3a9a"
    c.add(c.glow(240, 130, 150, "#c98aff", 0.8), *[path(taper(p, 32, 22), skin, 5) for p in ([(196, 168), (182, 104), (172, 52)], [(224, 160), (222, 86), (220, 30)], [(254, 160), (264, 90), (272, 40)], [(280, 172), (304, 118), (322, 76)])], c.shaded("M182 160Q238 134 296 160Q304 212 280 240L276 300H200L196 240Q176 210 182 160Z", skin, path("M260 130H320V310H240Q290 220 260 130Z", "#3f2673", 0)), path(taper([(200, 222), (156, 190), (128, 152)], 40, 24), skin, 5))
    c.add(*[star(x, y, r, r * .4, 4, "#f3e0ff", 0) for x, y, r in ((222, 60, 9), (178, 88, 8), (268, 76, 8), (308, 108, 8), (238, 192, 20), (212, 222, 9), (270, 214, 10), (250, 262, 10), (222, 280, 7), (150, 178, 8), (228, 112, 6), (262, 128, 6))], line("M212 172L238 192L270 214L250 262", "#c98aff", 3, 0.8), sparks(5, 10, "#f0d9ff"))


@card("ornithopter", "loot:slate")
def ornithopter(c):
    wing = c.shaded("M0 0C-30 -50 -90 -96 -146 -96C-128 -80 -136 -68 -122 -58C-124 -42 -106 -36 -96 -28C-94 -10 -70 -8 -58 0C-50 14 -20 18 0 14Z", STEEL, path("M-150 -90C-90 -80 -40 -40 0 -4V30H-140Z", STEEL_DARK, 0), line("M-20 -10L-122 -58M-20 -4L-96 -28M-20 2L-58 0", INK, 4))
    c.add(at(240, 158, *[fade(at(0, 0, wing, turn=14, scale=(s, 1)), 0.3) for s in (1, -1)], both_sides(wing)), at(240, 166, path("M0 14L-22 66L0 100L22 66Z", STEEL, 5), path("M-16 -30H16L20 30Q0 44 -20 30Z", GOLD, 5), circle(0, 0, 21, GOLD), circle(0, 0, 10, "#5fe0ff", 4), path("M-10 -34Q0 -62 10 -34Z", GOLD, 5), *[circle(x, y, 4, GOLD_DARK, 3) for x, y in ((-12, 22), (12, 22))]), *[line(d, "#ffffff", 6, 0.4) for d in ("M118 206q-10 20 -30 28", "M362 206q10 20 28 28")])


@card("perfektes-zusammenspiel", "loot:orange")
def perfect_teamwork(c):
    c.add(c.glow(240, 130, 130, "#ffffff", 0.9), star(240, 122, 88, 40, 10, "#ffe98a", 5, 0.1), at(158, 176, fist(c, "#e8b98a", "#bf8a5c", "#3f7fd0"), turn=58, scale=1.0), at(322, 176, fist(c, "#7fae6a", "#5a8a4a", "#c0392e"), turn=-58, scale=1.0), *[at(240, 122, line("M0 -100V-124", "#ffffff", 8), turn=t) for t in (-50, -25, 0, 25, 50)], sparks(6, 8, "#fff6c9"))


@card("pestbote", "loot:toxic")
def plague_bringer(c):
    c.add(path(taper([(92, 262), (220, 250), (392, 216)], 26, 12), WOOD_DARK, 5), path(taper([(300, 236), (346, 262), (376, 284)], 12, 4), WOOD_DARK, 5), c.glow(238, 120, 140, "#c8ff5a", 0.6))
    c.add(c.shaded("M170 82C186 46 246 44 262 88C304 112 330 176 372 258C330 246 316 238 296 236C258 254 208 244 188 206C170 172 172 128 170 82Z", "#2f2a3f", path("M226 120C290 140 320 200 380 270H240Q200 190 226 120Z", "#1a1626", 0)), path("M178 78L112 104Q150 116 190 106Z", "#6d6880", 5), circle(208, 84, 11, "#c8ff5a", 4), circle(208, 84, 4, INK, 0), *[line(d, "#5a5276", 5) for d in ("M232 146Q270 170 296 226", "M218 162Q246 186 262 228", "M248 132Q296 164 330 228")], line("M222 240V262M222 262l-14 6M222 262l12 6M254 240V256M254 256l-12 8M254 256l14 4", INK, 6))
    c.add(*[path(f"M{x} {y}q10 18 0 22q-10 -4 0 -22Z", "#8fe83f", 4) for x, y in ((118, 116), (132, 150), (108, 164))], *[fade(swirl(x, y, r, r * .7, "#b6e85a", 7, 1.3, x), 0.7) for x, y, r in ((320, 70, 30), (356, 116, 22), (130, 56, 20))])


@card("amulett-der-zeit", "loot:slate")
def amulet_of_time(c):
    c.add(chain([(130, 14), (176, 48), (238, 56), (300, 48), (346, 14)], GOLD, 9), circle(238, 62, 12, GOLD), *[at(238, 168, path("M-13 -86H13L8 -112H-8Z", GOLD_DARK, 5), turn=t) for t in range(0, 360, 30)], circle(238, 168, 94, "#c98a3f", 5), circle(238, 168, 74, "#7a4a24", 5), circle(238, 168, 66, "#f3e2b8", 0))
    c.add(*[at(238, 168, line("M0 -60V-48", "#6b3f1f", 5), turn=t) for t in range(0, 360, 30)], line("M238 168V122M238 168L276 188", INK, 7), c.glow(238, 168, 52, "#c98aff", 0.7), path("M238 142L262 168L238 194L214 168Z", "#a855e0", 5), path("M238 148L248 168H228Z", "#e8c9ff", 0), sparks(5, 9, "#f3dcff"))


@card("borax-kriegshammer", "loot:red")
def war_hammer(c):
    hammer = path("M-12 -60H12V170Q0 180 -12 170Z", WOOD, 5) + "".join(line(f"M-11 {y}L11 {y - 9}", LEATHER_DARK, 6) for y in (112, 128, 144, 160)) + c.shaded("M-98 -128H98L106 -106V-54L98 -32H-98L-106 -54V-106Z", "#8d949c", path("M-110 -76H110V-20H-110Z", "#626973", 0), line("M-92 -114H92", "#dfe6ea", 6)) + path("M-30 -136H30V-24H-30Z", GOLD, 5) + rune("M0 -112V-50M-14 -98L0 -112L14 -98M-14 -62L0 -50L14 -62", "#fff3a0", "#ff8a2e", 5) + "".join(circle(x, y, 6, GOLD, 4) for x in (-84, 84) for y in (-112, -48)) + circle(0, 182, 12, GOLD)
    c.add(c.glow(262, 100, 140, "#ffb02e", 0.7), at(226, 152, hammer, turn=28, scale=0.98), sparks(5, 11, "#ffe08a"))


@card("geisterruestung", "loot:blue")
def ghost_armor(c):
    c.add(c.glow(238, 150, 160, "#8fe6ff", 0.9), fade(c.shaded("M238 24C196 28 184 70 190 110C140 124 116 160 106 216L146 232L160 196C164 236 156 270 146 292Q238 312 330 292C320 270 312 236 316 196L330 232L370 216C360 160 336 124 286 110C292 70 280 28 238 24Z", "#5fb8f0", path("M250 10H380V310H246Q310 160 250 10Z", "#3a86cf", 0), "".join(f'<path d="M96 {y}' + "q7 -10 14 0t14 0" * 10 + '" fill="none" stroke="#c9f3ff" stroke-width="3" opacity="0.7"/>' for y in range(126, 306, 14))), 0.92))
    c.add(path("M238 48C214 52 206 80 210 108Q238 124 266 108C270 80 262 52 238 48Z", "#173a6b", 5), c.glow(224, 84, 12, "#e6ffff", 1), c.glow(252, 84, 12, "#e6ffff", 1), path("M190 110Q238 146 286 110L290 126Q238 162 186 126Z", "#e6fbff", 5), sparks(6, 14))


@card("hypernova", "loot:blue")
def hypernova(c):
    c.add(c.glow(240, 190, 190, "#ffffff", 0.9), *[at(240, 206, path("M-7 -100L0 -190L7 -100Z", "#d9f3ff", 0), turn=t) for t in range(-84, 85, 14)], c.shaded("M100 236A140 140 0 0 1 380 236Q240 268 100 236Z", "#4f8ff0", c.glow(240, 220, 130, "#ffffff", 1), swirl(240, 220, 110, 80, "#d9f3ff", 9, 1.2, 0.4, 0.8)), ring(240, 236, 142, 26, INK, 12), ring(240, 236, 142, 26, "#e6fbff", 5), *[zigzag(240, 214, x, y, i, "#8fd0ff", w=3) for i, (x, y) in enumerate(((150, 150), (240, 108), (330, 150)))], sparks(5, 14))


@card("wunderlampe", "loot:orange")
def wonder_lamp(c):
    c.add(c.glow(238, 160, 160, "#fff3a0", 1), ring(238, 44, 26, 26, INK, 13), ring(238, 44, 26, 26, GOLD, 6), path("M190 94L212 62H264L286 94Z", GOLD, 5), path("M176 92H300V108H176Z", GOLD, 5), c.shaded("M184 108H292L306 232H170Z", "#ffe98a", path("M250 100H320V240H250Z", "#ffc83f", 0), c.glow(238, 176, 60, "#ffffff", 1)), line("M184 108L170 232M220 108L214 232M256 108L262 232M292 108L306 232", INK, 7), path("M158 230H318L328 262H148Z", GOLD, 5), circle(238, 246, 9, "#e0405a", 4), flame(238, 178, 46, 76, "#f0642c", "#fff3a0"), sparks(6, 13, "#fff6c9"))


@card("helm-des-windes", "loot:teal")
def wind_helmet(c):
    c.add(*[fade(swirl(x, y, r, r * .7, "#f0fffb", 8, 1.2, p), 0.7) for x, y, r, p in ((124, 230, 34, 0), (350, 90, 34, 2), (356, 240, 26, 4))])
    c.add(path("M158 96C150 40 230 6 300 34C360 58 384 130 366 196C350 150 330 120 296 108C250 90 200 84 158 96Z", "#3fa8a0", 5), *[line(d, "#2a7570", 4) for d in ("M212 34L222 84", "M262 26L262 90", "M312 42L298 106", "M350 84L322 122")])
    c.add(c.shaded("M142 156C140 100 184 70 236 70C294 70 326 112 324 164L320 258Q296 276 268 272L270 206L238 178L232 238L216 222L208 178L176 196L178 268Q158 266 148 250Z", STEEL, path("M262 60C320 110 296 200 284 290H340V60Z", STEEL_DARK, 0), line("M160 150Q166 106 212 90", "#ffffff", 7)), path("M150 168L212 156L232 170L272 160L322 172", "none", 5), circle(186, 134, 6, GOLD, 4), circle(292, 134, 6, GOLD, 4), sparks(3, 8))


@card("kettenblitz", "loot:slate")
def chain_lightning(c):
    c.add(c.glow(238, 70, 150, "#8fb8ff", 0.8), path("M96 78Q92 46 130 44Q146 14 190 24Q224 4 262 24Q306 12 326 44Q372 44 374 82Q340 106 238 98Q130 108 96 78Z", "#4a5574", 6), path("M124 74Q140 52 172 62Q206 38 246 58Q290 46 310 68", "none", 4), oval(238, 268, 128, 16, "#2a2f44", 0), c.glow(238, 256, 80, "#d9ecff", 1))
    c.add(path("M226 92L186 172H224L192 262L286 146H244L286 92Z", "#ffe04a", 6), path("M238 100L206 164H236L222 206L266 154H230L262 100Z", "#fff9d0", 0), zigzag(196, 98, 118, 258, 3, "#8fb8ff"), zigzag(300, 98, 360, 254, 4, "#8fb8ff"), zigzag(118, 258, 200, 264, 5, "#8fb8ff", w=3), zigzag(270, 262, 360, 254, 6, "#8fb8ff", w=3), sparks(5, 7))


@card("lichtpfeile", "loot:dawn")
def light_arrows(c):
    c.add(c.glow(300, 90, 160, "#fff6c9", 1))
    for x, y, s in ((352, 48, 1.5), (384, 124, 1.8), (290, 122, 1.2), (320, 200, 1.5)):
        c.add(at(x, y, light_arrow(150, "#fff0a0", s), turn=-34))
    c.add(sparks(6, 14))


@card("schwelende-keule", "loot:red")
def smouldering_club(c):
    club = path("M-14 -20H14L18 118Q0 130 -18 118Z", "#3a2f33", 5) + "".join(line(f"M-15 {y}L15 {y - 9}", "#8a3a2a", 6) for y in (74, 90, 106)) + "".join(at(x, y, path("M-12 8L0 -36L12 8Z", "#2a2228", 5), turn=t) for x, y, t in ((-42, -40, -90), (42, -40, 90), (-46, -84, -80), (46, -84, 80), (-38, -128, -56), (38, -128, 56), (0, -152, 0))) + c.shaded("M-26 -10Q-60 -80 -40 -130Q0 -170 40 -130Q60 -80 26 -10Z", "#40353a", path("M8 -170H70V0H6Q40 -90 8 -170Z", "#2a2126", 0)) + rune("M-20 -124L-8 -98L-24 -74L-8 -48M16 -138L8 -112L26 -90L10 -60L16 -34", "#ffc83f", "#ff5a1f", 5)
    c.add(c.glow(280, 90, 140, "#ff6a2e", 0.9), at(202, 186, club, turn=36, scale=1.15), *[circle(x, y, r, "#ff8a2e", 0) for x, y, r in ((330, 30, 5), (366, 60, 4), (348, 150, 5), (200, 60, 4), (222, 24, 5), (376, 110, 3), (180, 96, 3))], *[fade(swirl(x, y, r, r * .8, "#d9b0a8", 7, 1.2, x), 0.4) for x, y, r in ((220, 60, 30), (360, 196, 24))])


@card("trommel-der-ahnen", "loot:orange")
def ancestor_drum(c):
    c.add(c.glow(228, 120, 150, "#8ff0e0", 0.8), c.shaded("M124 124L150 258Q228 284 306 258L332 124Z", "#b5482a", path("M260 110H350V290H240Z", "#86301c", 0)), *[line(d, color, w) for color, w in ((INK, 9), ("#f3ead0", 4)) for d in ("M130 150L168 256L198 158L228 268L258 158L290 256L326 150",)], path("M144 240Q228 268 312 240L306 262Q228 288 150 262Z", GOLD, 5), oval(228, 124, 108, 44, GOLD, 5), oval(228, 120, 92, 34, "#f3e2b8", 5), rune("M228 98V142M206 110L228 120L250 110M206 132L228 122L250 132", "#c9fff2", "#2fc4b8", 5), ring(228, 120, 128, 60, "#c9fff2", 5, opacity=0.6), at(300, 84, line("M0 0L70 -64", INK, 17) + line("M0 0L70 -64", WOOD, 9) + circle(-2, 4, 19, "#e8b98a")), sparks(4, 10, "#d9fff6"))


# ---- Loot, seven to ten stars

@card("astralschild", "loot:violet")
def astral_shield(c):
    c.add(c.glow(240, 150, 170, "#c98aff", 1), fade(circle(240, 150, 122, "#8f4fe0", 0), 0.6), *[ring(240, 150, r, r, INK, w + 7) + ring(240, 150, r, r, color, w) for r, w, color in ((122, 9, "#e0b8ff"), (86, 6, "#b88af0"))], *[at(240, 150, path("M0 -92L9 -104L0 -116L-9 -104Z", "#ffffff", 0), turn=t) for t in range(0, 360, 45)], *[fade(swirl(240, 150, 104, 104, "#f3dcff", 5, 0.4, p), 0.8) for p in (0, 2.1, 4.2)], rune("M240 88V212M178 150H302M204 114Q240 150 276 114M204 186Q240 150 276 186", "#ffffff", "#e0a0ff", 6), circle(240, 150, 14, "#ffffff", 4), sparks(5, 13, "#f3e0ff"))


@card("drachenspeichel", "loot:blue")
def dragon_saliva(c):
    c.add(c.glow(238, 176, 130, "#6fb8ff", 0.9), c.shaded("M142 176A96 96 0 1 0 334 176A96 96 0 1 0 142 176Z", "#d9f0ff", path("M140 158Q190 138 238 158T340 158V290H130Z", "#2f56c8", 0), path("M250 160Q330 200 236 280H340V150Z", "#1f3c96", 0)), path("M210 88L216 44H260L266 88Q238 98 210 88Z", "#d9f0ff", 5), path("M212 20H264V50H212Z", WOOD, 5), path("M202 78Q238 92 274 78L278 96Q238 110 198 96Z", GOLD, 5))
    c.add(*[star(x, y, r, r * .4, 4, "#ffffff", 0) for x, y, r in ((200, 200, 14), (250, 184, 9), (276, 218, 12), (228, 240, 10), (180, 172, 7), (296, 186, 6))], line("M164 150Q174 116 206 106", "#ffffff", 9), at(238, 96, path("M0 0L-26 30Q-10 22 0 38Q10 22 26 30Z", "#3fae5a", 5)), sparks(4, 7, "#d9f0ff"))


@card("gaias-koecher", "loot:green")
def gaia_quiver(c):
    c.add(path(taper([(330, 26), (384, 120), (376, 210), (330, 278)], 12, 12), WOOD, 5), line("M330 26L330 278", INK, 6), line("M330 26L330 278", "#f3ffd8", 2.5))
    for x, t, feather in ((184, -10, "#c0392e"), (212, -2, "#ffd84a"), (240, 6, "#4fae5a"), (266, 14, "#fff6e4")):
        c.add(at(x, 100, line("M0 0V-52", INK, 9) + line("M0 0V-52", WOOD, 4) + path("M0 -26L-15 -40V-78L0 -64L15 -78V-40Z", feather, 5), turn=t))
    c.add(at(222, 180, c.shaded("M-60 -86Q0 -66 60 -86L42 92Q0 112 -42 92Z", "#4f9a4a", path("M14 -100H80V120H4Q40 0 14 -100Z", "#33702f", 0)), path("M-64 -92Q0 -70 64 -92L60 -62Q0 -40 -60 -62Z", GOLD, 5), path("M-46 62Q0 80 46 62L42 94Q0 112 -42 94Z", LEATHER, 5), leaf(0, 34, 1.4, 0, "#b6f08a", "#7fc95a"), leaf(-6, 30, 0.9, -60, "#b6f08a", "#7fc95a"), leaf(6, 30, 0.9, 60, "#b6f08a", "#7fc95a"), turn=4), line("M168 96Q110 170 188 262", INK, 13), line("M168 96Q110 170 188 262", LEATHER, 7), sparks(4, 7, "#eaffc0"))


@card("lava-axt", "loot:slate")
def lava_axe(c):
    head = c.shaded("M6 -110C40 -138 92 -140 124 -112C136 -74 128 -26 98 6C72 -20 40 -34 6 -32Z", "#3a2a2c", path("M70 -150C100 -100 96 -40 74 10H140V-150Z", "#f0642c", 0), path("M96 -150C116 -100 112 -40 92 10H150V-150Z", "#ffd84a", 0)) + rune("M20 -94L44 -84L38 -62L64 -52M50 -112L66 -96L62 -78M74 -40L60 -30", "#ffc83f", "#ff5a1f", 4)
    c.add(c.glow(300, 90, 140, "#ff8a2e", 0.9), at(204, 170, path("M-11 -118Q0 -130 11 -118L14 116Q0 126 -14 116Z", "#4a3a3c", 5) + "".join(line(f"M-13 {y}L13 {y - 9}", "#c0563a", 6) for y in (62, 78, 94)) + path("M-10 -96L-46 -74L-10 -52Z", "#3a2a2c", 5) + head + path("M-16 -112H16V-32H-16Z", IRON, 5), turn=26, scale=1.02), *[path(f"M{x} {y}q9 18 0 22q-9 -4 0 -22Z", "#ff8a2e", 4) for x, y in ((352, 170), (326, 196), (372, 206))], sparks(5, 8, "#ffe08a"))


@card("stab-der-vergiftung", "loot:toxic")
def poison_staff(c):
    c.add(path(taper([(150, 296), (200, 200), (238, 116)], 18, 18), "#5a3f5f", 5), *[line(f"M{x} {y}l18 10", "#c8ff5a", 4) for x, y in ((158, 262), (172, 236), (186, 208))], c.glow(268, 78, 110, "#b6ff5a", 1), path(taper([(232, 132), (196, 92), (222, 34), (262, 14)], 18, 5), "#5a3f5f", 5), path(taper([(236, 132), (302, 130), (338, 86), (322, 36)], 18, 5), "#5a3f5f", 5), shard([(276, 22), (306, 62), (292, 110), (258, 118), (238, 76)], "#5fd03f", "#d9ff9a", 5))
    c.add(*[fade(swirl(x, y, r, r * .7, "#b6f05a", 8, 1.4, p), 0.8) for x, y, r, p in ((336, 180, 40, 0), (276, 220, 30, 2), (366, 240, 24, 4))], *[circle(x, y, r, "#c8ff5a", 4) for x, y, r in ((320, 142, 7), (298, 176, 5), (350, 126, 5))], sparks(5, 9, "#eaffc0"))


@card("arkanfalter", "loot:blue")
def arcane_moth(c):
    wing = c.shaded("M-6 -10C-30 -70 -90 -124 -134 -104C-150 -60 -122 -14 -72 0C-112 18 -110 72 -72 96C-44 84 -14 40 -6 14Z", "#5f8ff8", path("M-10 0C-50 -50 -90 -80 -112 -76C-112 -40 -80 -14 -20 0C-70 14 -88 50 -66 72C-46 60 -24 30 -10 8Z", "#8fe6ff", 0), circle(-92, -62, 16, "#fff3a0", 4), circle(-66, 52, 11, "#fff3a0", 4))
    c.add(c.glow(240, 150, 170, "#c9a7ff", 1), at(240, 150, both_sides(wing), path("M0 -40Q14 -20 9 20Q6 62 0 80Q-6 62 -9 20Q-14 -20 0 -40Z", "#33408a", 5), circle(0, -46, 13, "#33408a"), line("M-5 -56Q-18 -92 -40 -98M5 -56Q18 -92 40 -98", INK, 5), circle(-40, -98, 5, "#fff3a0", 3), circle(40, -98, 5, "#fff3a0", 3), line("M-7 0H7M-7 18H7M-6 36H6", "#8fe6ff", 4), turn=10), sparks(6, 15, "#e6f3ff"))


@card("donnerspeer", "loot:slate")
def thunder_spear(c):
    c.add(c.glow(320, 80, 130, "#ffe98a", 0.9), at(376, 34, line("M-330 0H-90", INK, 19), line("M-330 0H-90", "#4a5a8a", 10), *[line(f"M{x} -7L{x + 10} 7", "#ffe04a", 4) for x in (-300, -280, -260)], path("M0 0L-70 -38L-56 -12L-104 -28L-90 0L-104 28L-56 12L-70 38Z", "#ffe04a", 6), path("M-10 0L-58 -22L-46 0Z", "#fffbe0", 0), turn=-40), zigzag(330, 70, 160, 90, 3, "#8fb8ff"), zigzag(300, 100, 340, 250, 4, "#8fb8ff"), zigzag(230, 156, 120, 180, 5, "#8fb8ff", w=3), zigzag(230, 156, 260, 270, 6, "#8fb8ff", w=3), sparks(5, 11))


@card("giftexplosion", "loot:toxic")
def poison_explosion(c):
    c.add(c.glow(240, 150, 170, "#d9ff5a", 0.9), star(240, 150, 142, 88, 12, "#3f8a2a", 5, 0.1), circle(240, 150, 92, "#6fc92f", 0), *[swirl(240, 150, 96, 90, color, w, 1.5, p) for color, w, p in (("#b6f05a", 19, 0), ("#4f9a2a", 14, 1.6), ("#eaffa0", 10, 3.1), ("#8fe03f", 15, 4.7))], c.glow(240, 150, 44, "#ffffff", 1), *[circle(x, y, r, "#b6f05a", 4) for x, y, r in ((112, 80, 11), (366, 70, 13), (376, 230, 10), (124, 240, 13), (310, 270, 9), (180, 26, 8))], sparks(5, 9, "#f3ffc9"))


@card("harlekinpeitsche", "loot:violet")
def harlequin_whip(c):
    spine = [(166, 196), (120, 130), (170, 60), (270, 50), (346, 100), (330, 180), (260, 196), (222, 150), (262, 112), (300, 134)]
    c.add(path(taper(spine, 21, 8), "#a855e0", 5), *[circle(x, y, 7, color, 3) for x, y, color in ((128, 118, "#ffd84a"), (180, 60, "#5fe0d0"), (266, 54, "#ff6a8a"), (336, 98, "#ffd84a"), (330, 172, "#5fe0d0"), (262, 190, "#ff6a8a"))], at(304, 138, *[at(0, 0, path("M0 0L-9 30L9 34Z", color, 4), turn=t) for t, color in ((-60, "#ffd84a"), (-90, "#5fe0d0"), (-30, "#ff6a8a"))]))
    c.add(at(166, 196, path("M-13 0H13L17 86Q0 96 -17 86Z", "#33264a", 5), *[path(f"M-13 {y}L0 {y - 10}L13 {y}L0 {y + 10}Z", color, 3) for y, color in ((20, "#ffd84a"), (42, "#5fe0d0"), (64, "#ff6a8a"))], circle(0, 98, 14, GOLD), path("M-19 -6H19V8H-19Z", GOLD, 5), turn=-4), sparks(5, 9, "#f3dcff"))


@card("magische-eruption", "loot:slate")
def magic_eruption(c):
    c.add(c.glow(240, 170, 170, "#5fb8ff", 1), *[at(240, 226, path("M-13 0L0 -190L13 0Z", "#a8e6ff", 0, 0.75), turn=t) for t in (-42, -20, 0, 20, 42)], path("M90 228L140 210L190 226L240 206L290 226L340 208L396 230V300H90Z", "#4a4354", 5), path("M170 300L196 256L182 236L222 246L240 224L262 248L300 238L286 262L316 300Z", "#8fe6ff", 5), path("M206 300L222 268L240 250L262 270L280 300Z", "#ffffff", 0), *[line(d, "#8fe6ff", 5) for d in ("M182 250L130 262L104 290", "M298 252L350 262L380 290")])
    c.add(*[stone(c, x, y, r, r * .85, "#6b6276", "#4a4354", i, 7, w=5) for i, (x, y, r) in enumerate(((150, 150, 23), (322, 134, 27), (210, 84, 17), (276, 54, 14), (120, 84, 12), (368, 72, 13), (240, 150, 15)))], sparks(6, 13, "#d9f6ff"))


@card("explosivkristall", "loot:brown")
def explosive_crystal(c):
    c.add(rope([(110, 270), (150, 180), (240, 240), (300, 180), (220, 130), (170, 80), (250, 40), (300, 80)], "#3a3440", w=10), c.glow(316, 100, 110, "#6fd0ff", 1), *[at(318, 104, path("M-7 -58L0 -98L7 -58Z", "#d9f6ff", 0), turn=t) for t in range(0, 360, 45)], at(318, 104, shard([(0, -62), (30, -26), (26, 26), (0, 62), (-28, 24), (-30, -24)], "#3f9af0", "#c9f3ff", 6), turn=24), path("M286 64L312 46L322 66L296 86Z", GOLD, 5), at(110, 270, path("M-12 -14H12V30H-12Z", LEATHER, 5), turn=30), sparks(5, 10, "#d9f6ff"))


@card("gefluegelter-schild", "loot:teal")
def winged_shield(c):
    wing = "".join(at(-40, y, path("M0 -13C-40 -26 -80 -22 -108 -2C-80 12 -40 16 0 13Z", color, 5) + line("M-8 0H-84", "#d9ffc0", 3), turn=t, scale=s) for y, t, s, color in ((30, -22, 0.75, "#3a8c3f"), (8, -4, 0.86, "#4fae4a"), (-16, 14, 0.96, "#3a8c3f"), (-38, 32, 1.0, "#6fc95a")))
    c.add(c.glow(240, 150, 150, "#eaffc0", 0.6), at(240, 156, both_sides(wing)), c.shaded("M240 48Q276 72 316 68Q324 180 240 262Q156 180 164 68Q204 72 240 48Z", WOOD, path("M244 30H340V280H240Z", WOOD_DARK, 0), line("M202 60V230M278 60V230", "#6b3f22", 4)), circle(240, 142, 33, GOLD, 5), circle(240, 142, 17, "#5fe0a8", 4), *[circle(x, y, 6, GOLD, 4) for x, y in ((182, 88), (298, 88), (240, 230), (240, 74))], sparks(5, 8))


@card("stachelbola", "loot:slate")
def spiked_bola(c):
    for x, y in ((150, 82), (334, 78), (252, 226)):
        c.add(chain([(236, 128), ((236 + x) / 2 + 12, (128 + y) / 2 - 8), (x, y)], size=9))
    c.add(*[fade(swirl(240, 146, r, r * .85, "#ffffff", 7, 0.35, p), 0.35) for r, p in ((150, 0.2), (146, 2.3), (150, 4.3))], circle(236, 128, 17, GOLD, 5), *[spiked_ball(x, y, r, "#8f4fd0", "#e0c9ff", 10, "#c98aff") for x, y, r in ((146, 80, 36), (336, 76, 38), (254, 230, 42))])


@card("vampirischer-sog", "loot:red")
def vampire_drain(c):
    c.add(c.glow(246, 130, 170, "#ff5a5a", 0.9), circle(246, 128, 96, "#e8483c", 5), c.shaded("M150 128A96 96 0 1 0 342 128A96 96 0 1 0 150 128Z", "#f0705a", path("M260 20C330 90 310 190 220 230H350V20Z", "#c0302e", 0), circle(206, 100, 17, "#e0523f", 0), circle(262, 168, 22, "#c8402f", 0), circle(276, 82, 11, "#c8402f", 0), circle(192, 160, 10, "#e0523f", 0)))
    c.add(*[at(x, y, bat(0, 0, s), turn=t) for x, y, s, t in ((244, 142, 1.5, -6), (142, 70, 0.8, 14), (344, 214, 0.95, -10), (150, 232, 0.8, 8), (352, 50, 0.65, -16))], *[path(f"M{x} {y}q12 24 0 30q-12 -6 0 -30Z", "#b01f2e", 4) for x, y in ((232, 196), (258, 210), (244, 246))])


@card("zwillingsklinge", "loot:slate")
def twin_blade(c):
    half = curved_blade(c, STEEL, STEEL_DARK, 118, 36, 44) + path("M-26 -6H26V8H-26Z", GOLD, 5)
    c.add(*[fade(swirl(240, 150, 134, 130, "#ffffff", 12, 0.4, p), 0.35) for p in (0.3, 3.4)], at(240, 150, path("M-10 -40H10V40H-10Z", "#3a3048", 5), *[line(f"M-9 {y}L9 {y - 7}", "#c0392e", 5) for y in (-20, -4, 12, 28)], at(0, -40, half), at(0, 40, half, turn=180), turn=40), path("M224 160C190 200 150 190 120 232C150 226 156 236 146 256C186 246 206 200 240 176Z", "#d8283c", 5), path("M250 176C246 216 214 232 216 276C232 258 242 262 250 276C266 240 270 206 258 170Z", "#e84a5a", 5), circle(240, 162, 12, "#d8283c", 5), sparks(3, 7))


@card("astrale-linse", "loot:blue")
def astral_lens(c):
    c.add(c.glow(240, 150, 190, "#ffffff", 1), *[at(240, 150, path(f"M-{w} -60L0 -{r}L{w} -60Z", color, 0), turn=t) for r, w, color, step, off in ((170, 13, "#8fd0ff", 30, 0), (130, 9, "#ffffff", 30, 15)) for t in range(off, 360, step)], circle(240, 150, 80, "#6fb8f8", 5), ring(240, 150, 64, 64, "#ffffff", 9), swirl(240, 150, 62, 62, "#d9f3ff", 11, 1.4, 1), circle(240, 150, 33, "#101a44", 5), swirl(240, 150, 26, 26, "#5f8ff8", 5, 1.5, 2), star(240, 150, 14, 5, 4, "#ffffff", 0), sparks(5, 13))


@card("pfeilhagel", "loot:violet")
def arrow_hail(c):
    c.add(c.glow(200, 40, 200, "#f0c9ff", 0.8))
    for i, (x, y, s) in enumerate(((180, 120, 0.9), (250, 96, 0.8), (330, 110, 0.95), (140, 206, 1.0), (218, 190, 1.2), (298, 200, 1.25), (376, 196, 1.0), (184, 278, 1.1), (268, 282, 1.3), (350, 280, 1.15))):
        c.add(at(x, y, light_arrow(120, "#f3d0ff" if i % 2 else "#ffe98a", s), turn=66))
    c.add(sparks(6, 12))


@card("stachel-des-frostskorpions", "loot:blue")
def frost_scorpion(c):
    ice, dark = "#8fdcf8", "#4a9ad8"
    c.add(c.glow(236, 150, 160, "#d9f6ff", 0.9), *[line(d, color, w) for color, w in ((INK, 13), (dark, 6)) for d in ("M208 216L160 224L132 266", "M224 232L188 252L172 288", "M282 226L322 240L342 278", "M266 236L296 262L302 292")])
    tail = [(300, 206), (346, 168), (352, 112), (318, 66), (262, 58)]
    c.add(path(taper([(286, 214)] + tail, 26, 20), dark, 5), *[c.shaded(f"M{x - r} {y}A{r} {r} 0 1 0 {x + r} {y}A{r} {r} 0 1 0 {x - r} {y}Z", ice, path(f"M{x} {y - r}H{x + r}V{y + r}H{x - r / 2}Z", dark, 0)) for (x, y), r in zip(tail, (27, 25, 23, 21, 19))], path("M262 40C226 36 204 62 206 100C222 84 238 84 262 78Z", "#e6fbff", 6))
    c.add(c.shaded("M178 206Q190 164 242 166Q300 168 308 206Q290 250 240 248Q190 246 178 206Z", ice, path("M250 150H320V260H230Q280 210 250 150Z", dark, 0), line("M222 170Q214 208 224 246M256 168Q266 208 256 248", dark, 5)), *[path(taper(p, 16, 12), ice, 5) for p in ([(186, 196), (146, 184), (128, 150)], [(196, 178), (178, 148), (190, 118)])], path("M130 158C96 146 94 104 116 86C118 108 130 112 136 108C134 98 138 88 146 84C160 110 154 146 130 158Z", ice, 5), path("M190 126C162 116 160 84 178 70C180 88 190 92 196 88C194 80 198 72 206 70C216 92 212 116 190 126Z", ice, 5))
    c.add(circle(196, 202, 6, INK, 0), circle(206, 190, 6, INK, 0), spark(206, 102, 24), sparks(6, 11))


@card("toxikum", "loot:toxic")
def toxicum(c):
    c.add(c.glow(236, 130, 160, "#d9ff6a", 0.9), path(taper([(320, 300), (356, 220), (300, 170), (260, 130)], 62, 82), "#5fae3a", 5), path(taper([(336, 296), (372, 220), (318, 158)], 12, 20), "#8fd84a", 0))
    c.add(path("M248 66L290 16L286 60L336 42L306 84L352 90L306 118Z", "#3f7f2a", 5), c.shaded("M108 132C140 110 164 66 214 54C276 44 322 92 306 146C294 184 250 196 212 182C176 176 136 168 108 132Z", "#6fc040", path("M250 40C300 90 290 160 220 200H330V40Z", "#468f2a", 0)), path("M112 144C150 176 190 184 236 186C226 226 180 238 142 220C120 208 112 172 112 144Z", "#4a1f2a", 5), path("M140 224C176 246 226 238 248 196L262 214C240 264 170 268 134 240Z", "#6fc040", 5), poly([(134, 158), (148, 166), (140, 192)], BONE, 4), poly([(184, 178), (200, 181), (190, 208)], BONE, 4), poly([(162, 236), (176, 238), (170, 216)], BONE, 4))
    c.add(path("M196 92L240 100Q230 124 204 116Z", "#ffe04a", 5), path("M218 97L222 116L212 114Z", INK, 0), circle(134, 130, 4, INK, 0), *[fade(swirl(x, y, r, r * .7, "#d9ff8a", 8, 1.3, x), 0.85) for x, y, r in ((116, 232, 26), (112, 74, 24), (150, 34, 18))], sparks(4, 7, "#f3ffc9"))


@card("traene-des-mitleids", "loot:blue")
def tear_of_pity(c):
    c.add(*[path(f"M{x} 0Q{x - 6} 150 {x - 14} 300H{x + w + 14}Q{x + w + 6} 150 {x + w} 0Z", "#d9f3ff", 0, 0.28) for x, w in ((150, 40), (206, 66), (290, 38))], c.glow(240, 160, 150, "#ffffff", 0.9))
    c.add(c.shaded("M240 26C262 90 326 140 326 200C326 250 288 280 240 280C192 280 154 250 154 200C154 140 218 90 240 26Z", "#6fc4f8", path("M252 20C340 130 320 230 230 290H350V20Z", "#3a8ad8", 0), line("M176 210C176 170 200 140 218 112", "#ffffff", 9)), at(244, 204, path("M-34 58C-38 10 -20 -8 0 -8C20 -8 38 10 34 58Q0 70 -34 58Z", "#e6fbff", 5), circle(0, -26, 21, "#e6fbff", 5), path("M-22 -28Q-24 -54 0 -54Q24 -54 22 -28Q10 -42 -22 -28Z", "#3a6ab8", 4), line("M-11 -24q5 4 9 0M4 -24q5 4 9 0", INK, 3), path("M0 34C-18 20 -12 4 0 12C12 4 18 20 0 34Z", "#5fa8f0", 4)), sparks(6, 14))


@card("schleim", "slime:toxic")
def slime(c):
    knife = blade(c, 180, 40, STEEL, STEEL_DARK) + path("M-46 -6H46V10H-46Z", IRON, 5)
    c.add(c.glow(240, 140, 150, "#d9ff6a", 0.7), at(226, 170, knife, turn=38), at(200, 204, fist(c, "#e8b98a", "#bf8a5c", "#5a4a7a"), turn=38, scale=1.0))
    c.add(path("M160 176C176 140 214 146 236 130C262 104 286 66 324 36C346 30 352 48 340 66C336 92 346 112 336 132C330 144 320 136 320 120C314 106 304 112 304 128C306 160 312 190 298 200C286 200 288 176 282 162C274 152 266 160 266 178C268 214 274 246 258 256C244 252 250 224 242 210C232 200 222 210 214 206C196 214 200 240 190 250C178 246 182 220 174 208C160 200 154 190 160 176Z", "#7fd83a", 6), line("M182 178Q206 160 238 150M280 104L316 62", "#eaffb0", 9), circle(236, 180, 7, "#5aa828", 0), circle(290, 134, 6, "#5aa828", 0), *[path(f"M{x} {y}q10 18 0 22q-10 -4 0 -22Z", "#7fd83a", 4) for x, y in ((190, 262), (258, 268), (336, 150))])
