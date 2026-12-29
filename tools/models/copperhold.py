"""The people and the bell of Copperhold Keep. The keepguard are townsfolk kept in step by a small copper bell on the belt: one coat, one kettle hat,
four trades. Castellan Vane wears the same coat, pressed, and carries a door for a shield. They share the hero's skeleton and legs.
The Hollow Toll is a great bell that walks on its own clapper, which somebody has tied with a red rope. One unit there is 10 cm."""
import hero
from boxkit import Clip, Model, wave

COAT = dict(skin="#c08a5c", skin_shade="#a77348", eye="#1c1512", glint="#fff6e4", coat="#3b4468", coat_dark="#2a3150", trim="#c9793e", copper="#d58a4a", copper_dark="#96552b", patina="#5fa08c", belt="#3a2a20",
            legs="#4a4650", boots="#2b2426", iron="#8c93a3", wood="#7a5233")
BASE = "keepguard_spear", "keepguard_crossbow", "keepguard_bell", "keepguard_captain"


def body(m, hat=True):
    hero.skeleton(m)
    m.blink = None
    m.pair("thigh_{}", .3, 4.6, -2.4, 4.8, 4.9, 4.8, "legs")
    m.pair("shin_{}", .5, 2.2, -2.2, 4.4, 4, 4.4, "legs")
    m.pair("shin_{}", .4, 3.2, -2.5, 4.6, 2.6, 1, "copper_dark")
    m.pair("foot_{}", .2, 0, -3.2, 5, 3, 5.8, "boots")
    m.mid("hips", 8.6, -2.9, 10.6, 1.8, 5.8, "belt")
    m.mid("hips", 4.8, -3.5, 11.6, 4, 7, "coat")                        # the skirt of the coat, buttoned straight
    m.mid("hips", 4.2, -3.65, 11.9, .9, 7.3, "trim")
    m.mid("hips", 5.1, -3.7, 1, 3.6, .4, "coat_dark")
    m.box("hips", 5.5, 5.6, -1.8, 1.9, 2.4, 2, "copper")                # the bell that keeps them in step
    m.box("hips", 5.35, 5, -2, 2.3, .8, 2.4, "copper_dark")
    m.box("hips", 5.9, 8, -1.2, 1, .8, .8, "belt")
    m.mid("chest", 10.2, -3, 11, 7.4, 6, "coat")
    m.mid("chest", 11.4, -3.7, 8.6, 5, 1, "copper")
    m.mid("chest", 12.2, -4, 1.2, 3.6, .5, "copper_dark")
    m.mid("chest", 11.8, 2.8, 8, 4.6, .9, "copper_dark")
    m.mid("chest", 16.4, -3.5, 9, 1.7, 7, "trim")
    m.pair("arm_{}", 5.5, 12.4, -2, 3.8, 5, 4, "coat")
    m.pair("arm_{}", 5.2, 16, -2.5, 4.7, 1.9, 5, "copper")
    m.pair("fore_{}", 5.4, 9.3, -2.1, 3.7, 4.3, 4.2, "coat_dark")
    m.pair("fore_{}", 5.25, 9.8, -2.3, 4.1, 1.1, 4.6, "trim")
    m.pair("hand_{}", 5.5, 6.7, -1.9, 3.4, 3, 3.8, "boots")
    m.mid("head", 18, -6, 14, 13, 12, "skin")
    m.pair("head", 7, 22, -1, .7, 3, 2.4, "skin_shade")
    m.pair("head", 2.4, 22.4, -6.35, 2.7, 3, .5, "eye")
    for x in 2.55, -4.95:
        m.box("head", x, 24.1, -6.55, 1, 1, .4, "glint")
    m.mid("head", 21, -6.8, 1.8, 1.6, 1, "skin_shade")
    if hat:                                                            # a kettle hat with a wide brim, green in the seams
        m.mid("head", 27.2, -8.6, 18.6, 1.2, 17.2, "copper")
        m.mid("head", 26.6, -8.9, 6, .7, 1.4, "copper_dark")
        m.mid("head", 28.4, -6.6, 14.4, 3, 13.2, "copper_dark")
        m.mid("head", 31.4, -5, 11, 1.7, 10, "copper")
        m.mid("head", 28.7, -6.9, 2.2, 4.2, 13.8, "patina")
        m.mid("head", 33.1, -1.3, 2.6, 1.6, 2.6, "copper_dark")
        m.pair("head", 6.7, 18.4, -3, 1, 9, 1.4, "belt")


def spear(m, head=True):
    """Along -Z from a hanging hand."""
    m.box("hand_r", 6.45, 7.5, -26, 1.5, 1.5, 44, "wood")
    m.box("hand_r", 6.2, 7.25, 14, 2, 2, 1.4, "copper_dark")
    m.box("hand_r", 6.1, 7.15, -27.4, 2.2, 2.2, 2.4, "copper")
    m.box("hand_r", 6.4, 7, -32.6, 1.6, 2.5, 5.4, "iron")
    m.box("hand_r", 6.75, 7.65, -35.4, .9, 1.2, 3, "iron")
    if not head:                                                       # the captain's has an axe on it
        m.box("hand_r", 6.7, 8.8, -31.6, 1, 4.4, 5, "iron")
        m.box("hand_r", 6.85, 13, -32.4, .7, 1.4, 6.6, "glint")
        m.box("hand_r", 6.65, 3.8, -30.4, 1.1, 3.4, 2, "copper_dark")


def shield(m, w=11, h=17, low=1):
    """Stands in front of the left hand. The hand's turn cancels the arm's, so it stays upright."""
    m.box("hand_l", -7.2 - w / 2, low, -4.2, w, h, 1.2, "copper")
    m.box("hand_l", -7.2 - w / 2 - .4, low - .5, -4, w + .8, 1.6, 1.4, "copper_dark")
    m.box("hand_l", -7.2 - w / 2 - .4, low + h - 1, -4, w + .8, 1.6, 1.4, "copper_dark")
    m.box("hand_l", -8.7, low + h / 2 - 2, -5.1, 3, 4, 1.1, "patina")
    m.box("hand_l", -7.7, low + h / 2 - 3.2, -4.8, 1, 6.4, .7, "copper_dark")
    m.box("hand_l", -8.4, low + h / 2 - 1, -3.1, 2.4, 2, 1.6, "belt")


def handbell(m, long=8):
    """A bell on a pole, along -Z from a hanging hand, so a raised arm holds it up."""
    m.box("hand_r", 6.45, 7.5, -long, 1.5, 1.5, long + 6, "wood")
    z = -long
    m.box("hand_r", 5.9, 6.9, z - 2, 2.6, 2.6, 2, "copper_dark")
    m.box("hand_r", 4.9, 5.9, z - 4.6, 4.6, 4.6, 2.6, "copper")
    m.box("hand_r", 4.3, 5.3, z - 6.4, 5.8, 5.8, 1.8, "copper")
    m.box("hand_r", 3.7, 4.7, z - 7.4, 7, 7, 1, "copper_dark")
    m.box("hand_r", 6.4, 7.4, z - 8.6, 1.6, 1.6, 1.4, "iron")


def keepguard(kind):
    big = kind == "keepguard_captain"
    m = Model("enemy." + kind, unit=.0625 if big else .05, palette=dict(COAT))
    body(m)
    if kind == "keepguard_spear":
        spear(m)
        shield(m)
    elif big:
        spear(m, False)
        shield(m, 12, 19.7, -1)
        m.palette["plume"] = "#b23a3f"
        m.mid("head", 34.7, -5.4, 2, 3.4, 11.6, "plume")
        m.mid("head", 32.8, 4.9, 1.9, 4.2, 3.4, "plume")
        m.mid("chest", 3.2, 3.9, 12.6, 13.6, 1, "plume")
        m.mid("chest", 16.2, 3.6, 9.4, 1.2, 1.7, "copper_dark")
    elif kind == "keepguard_crossbow":
        m.box("hand_r", 6.3, 7.2, -13, 1.9, 1.9, 19, "wood")
        m.box("hand_r", 6.05, 5.6, 4.4, 2.4, 3.4, 4, "wood")
        m.box("hand_r", -1, 7.6, -13.6, 16.4, 1.2, 1.5, "iron")
        for x in -1.6, 14.4:
            m.box("hand_r", x, 7.3, -12.4, 1.6, 1.8, 2.6, "copper_dark")
        m.box("hand_r", 6.9, 9.15, -13.4, .8, .7, 11, "glint")
        m.box("hand_r", 6.6, 8.9, -14.6, 1.4, 1.2, 1.4, "copper")
        m.box("chest", -5.2, 10.6, 3.6, 4.4, 9, 2.6, "belt")
        for x in -4.7, -3.2, -1.9:
            m.box("chest", x, 19.4, 4.2, .8, 2, .8, "glint")
    else:
        handbell(m)
        m.box("chest", -6, 10.4, -3.9, 2, 7.2, .8, "trim")
        m.pair("chest", 3.4, 4.6, 3.8, 3, 6.4, 1.6, "belt")
    m.palette = {k: v for k, v in m.palette.items() if any(b[7] == k for b in m.boxes)}
    return m


def vane():
    m = Model("enemy.castellan_vane", unit=.06, palette=dict(COAT, skin="#d3a883", skin_shade="#b78a66", coat="#5b6072", coat_dark="#41465a", hair="#d9d8d4", hair_dark="#a9a8a8", lamp="#ffd98a", tally="#f3e4c4"))
    m.glow = ["lamp"]
    body(m, hat=False)
    m.mid("head", 28.6, -6.6, 14.8, 3.4, 13.4, "hair")                  # combed flat, parted, not one out of place
    m.mid("head", 24.6, .2, 15, 4.2, 6.7, "hair")
    m.mid("head", 32, -5.4, 11.6, .9, 11, "hair")
    m.box("head", 2.2, 32.5, -5.8, .7, .7, 10.6, "hair_dark")
    m.pair("head", 7, 24.4, -3.2, .85, 4.4, 3.2, "hair_dark")
    m.pair("head", .5, 19.8, -7, 3.6, 1.2, 1.2, "hair")
    m.pair("head", 3.7, 19.1, -6.8, 1.2, 1.4, 1, "hair_dark")
    m.pair("head", 2, 26, -6.8, 3.6, .8, .8, "hair_dark")
    m.mid("chest", 9.4, 3.8, 13, 7.4, .9, "coat_dark")
    m.mid("hips", .6, 3.7, 13.4, 9.6, .9, "coat_dark")                   # long tails
    m.mid("chest", 17.4, -4, 11.3, 2, 8.2, "coat_dark")
    m.pair("chest", 3.4, 12.8, -4.1, 1, 3, .6, "tally")
    m.box("hips", -7.2, 5.4, -1.6, 1.4, 3.4, .8, "iron")                 # keys, in order of size
    m.box("hips", -7.2, 6, -.4, 1.4, 2.8, .8, "iron")
    m.box("hips", -7.2, 6.6, .8, 1.4, 2.2, .8, "iron")
    # a door out of the lower town, with thirty-one marks on it
    m.box("hand_l", -14.2, -2, -4.4, 14, 22, 1.3, "wood")
    for x in -10, -5.6:
        m.box("hand_l", x, -1.8, -4.6, .5, 21.6, .4, "belt")
    for y in -.4, 16.2:
        m.box("hand_l", -14.6, y, -4.9, 14.8, 1.8, 1.9, "copper")
    m.box("hand_l", -3, 8, -5.4, 1.6, 1.6, 1.2, "copper_dark")
    for i in range(31):
        r, k = divmod(i, 11)
        m.box("hand_l", -13.4 + k * 1.1, 13.4 - r * 3, -4.85, .4, 2, .6, "tally")
    m.box("hand_l", -8.4, 7, -3.2, 2.4, 2, 1.8, "belt")
    handbell(m, 26)
    m.box("hand_r", 6, 7.05, 6, 2.4, 2.4, 2.4, "copper")
    m.box("hand_r", 6.7, 7.7, -30.2, 1, 1, .8, "lamp")
    m.palette = {k: v for k, v in m.palette.items() if any(b[7] == k for b in m.boxes)}
    return m


KEEP = "idle", "walk", "run", "hurt", "defeated"


def clips_for(moves, two_handed=False, bell=False):
    """The hero's legs, and arms that suit what is carried."""
    def make(m):
        level = lambda a, f, lean=0: (-(a + f) - lean, 0, 0)
        if two_handed:
            guard = dict(arm_r=(26, 0, 12), fore_r=(58, 0, -10), hand_r=(-84, 0, 0), arm_l=(52, 0, -20), fore_l=(44, 0, -30), hand_l=(-10, 0, 0))
        elif bell:
            guard = dict(arm_r=(20, 0, 14), fore_r=(70, 0, 0), hand_r=(-20, 0, 0), arm_l=(6, 0, -10), fore_l=(30, 0, 0), hand_l=(0, 0, 0))
        else:
            guard = dict(arm_r=(-14, 0, 14), fore_r=(62, 0, 0), hand_r=(-46, 0, 0), arm_l=(40, 0, 4), fore_l=(48, 0, 0), hand_l=(-86, 0, 0))
        big, m.unit = m.unit / .05, .05                                  # the same steps, only larger
        out = [c for c in hero.clips(m) if c.name in KEEP]
        m.unit = .05 * big
        for c in out:
            c.stride = round(c.stride * big, 4)
        for c in out:
            if c.name in ("idle", "walk", "run"):
                for _, _, p in c.keys:
                    p.update(guard)

        def add(name, length, **kw):
            c = Clip(name, length, **dict(dict(mask="full"), **kw))
            out.append(c)
            return c
        P = lambda r=2, l=-2, **pose: hero.plant(m, pose, r, l)
        calm = dict(body=(0, 0, 0), body_p=(0, -.4, 0), hips=(0, -6, 0), chest=(-2, 0, 0), head=(1, 6, 0), **guard)
        REST = P(1, -1, **calm)
        up = dict(arm_r=(164, 0, 8), fore_r=(14, 0, 0), hand_r=(-88, 0, 0))              # whatever is held, held high and upright
        c = add("alert", .7).key(0, _pose=REST).key(.2, "o", P(0, 0, **dict(calm, body_p=(0, .1, 0), chest=(5, 0, 0), head=(4, 0, 0), arm_r=(60, 0, 10), fore_r=(40, 0, 0), hand_r=(-10, 0, 0)))).key(.36, "i", P(3, -2, **dict(calm, body_p=(0, -1.2, 0), chest=(-5, 0, 0)))).key(.7, "s", REST).event(.2, "chirp").event(.36, "step")
        c = add("stagger", 1.2, loop=True)
        for i in range(17):
            u = i / 16
            c.key(round(u * 1.2, 4), "l", P(2, -2, **dict(calm, body_p=(wave(u, .6), -1.6, 0), chest=(-16, wave(u, 12), wave(u, 9, .2)), head=(-14, wave(u, 16, .15), wave(u, 9, .3)), arm_r=(wave(u, 8, 0, 6), 0, 20), fore_r=(16, 0, 0), hand_r=(-30, 0, 0), arm_l=(wave(u, 8, .5, 6), 0, -26), fore_l=(20, 0, 0), hand_l=(0, 0, 0))))
        if "thrust" in moves:
            c = add("thrust", 1.05, active=.6, recover=.74).key(0, _pose=REST)
            c.key(.36, "o", P(4, -4, **dict(calm, body_p=(0, -1.6, 2.4), hips=(0, -14, 0), chest=(-2, -28, 0), head=(4, 38, 0), arm_r=(-52, 0, 10), fore_r=(84, 0, 0), hand_r=(-30, 0, 0)))).key(.6, "s", body_p=(0, -1.8, 3), arm_r=(-58, 0, 10), hand_r=(-24, 0, 0))
            c.key(.67, "i", P(5, -8, **dict(calm, body_p=(0, -2.6, -4), hips=(-6, 14, 0), chest=(-12, 22, 0), head=(10, -32, 0), arm_r=(84, 0, 4), fore_r=(6, 0, 0), hand_r=(-72, 0, 0), arm_l=(10, 0, -16), fore_l=(50, 0, 0), hand_l=(-42, 0, 0)))).key(.77, "s", arm_r=(78, 0, 4), hand_r=(-66, 0, 0)).key(1.05, "s", REST).event(.57, "swing").event(.65, "hit")
        if "bash" in moves:                                              # tucked in behind the shield, then the whole wall of it comes
            c = add("bash", 1.3, active=.7, recover=.9).key(0, _pose=REST)
            c.key(.4, "o", P(4, -4, **dict(calm, body_p=(0, -3, 2.6), hips=(-4, 20, 0), chest=(-10, 24, 0), head=(8, -34, 0), arm_l=(10, 0, 6), fore_l=(80, 0, 0), hand_l=(-80, 0, 0)))).key(.7, "s", body_p=(0, -3.3, 3.2))
            c.key(.8, "i", P(7, -7, **dict(calm, body_p=(0, -2.4, -4), hips=(-6, -16, 0), chest=(-14, -20, 0), head=(12, 30, 0), arm_l=(88, 0, 6), fore_l=(4, 0, 0), hand_l=(-74, 0, 0)))).key(.92, "s", chest=(-12, -16, 0)).key(1.3, "s", REST).event(.68, "swing").event(.8, "hit")
        if "sweep" in moves:
            c = add("sweep", 1.3, active=.65, recover=.85).key(0, _pose=REST)
            c.key(.4, "o", P(-3, 3, **dict(calm, body_p=(0, -2, 1), hips=(0, -28, 0), chest=(-6, -52, -8), head=(6, 70, 0), arm_r=(20, 0, 78), fore_r=(8, 0, 0), hand_r=(-20, 0, 0), arm_l=(30, 0, 10), fore_l=(60, 0, 0), hand_l=(-84, 0, 0)))).key(.65, "s", chest=(-6, -58, -8), arm_r=(20, 0, 84))
            c.key(.72, "l", P(1, -1, **dict(calm, body_p=(0, -2.4, -1), hips=(0, 0, 0), chest=(-10, 0, 0), head=(6, 0, 0), arm_r=(50, 0, 40), fore_r=(6, 0, 0), hand_r=(-46, 0, 0), arm_l=(20, 0, -30), fore_l=(60, 0, 0), hand_l=(-70, 0, 0))))
            c.key(.83, "o", P(4, -4, **dict(calm, body_p=(0, -2.2, -1.4), hips=(0, 28, 0), chest=(-8, 52, 6), head=(6, -58, 0), arm_r=(56, 0, 10), fore_r=(6, 0, 0), hand_r=(-54, 0, 0), arm_l=(-10, 0, -40), fore_l=(40, 0, 0), hand_l=(-30, 0, 0)))).key(1.3, "s", REST).event(.62, "swing").event(.72, "hit")
        if "aim" in moves:                                               # winds it, brings it up to the eye, holds, lets go
            c = add("aim", 1.4, active=.85, recover=.95).key(0, _pose=REST)
            c.key(.2, "o", P(2, -2, **dict(calm, chest=(-10, 10, 0), head=(-14, 0, 0), arm_l=(60, 0, -30), fore_l=(50, 0, -20)))).key(.34, "s", arm_l=(30, 0, -30), fore_l=(80, 0, -20))
            c.key(.55, "o", P(4, -4, **dict(calm, body_p=(0, -1, .6), hips=(0, -20, 0), chest=(0, -14, 0), head=(0, 32, 4), arm_r=(62, 0, -6), fore_r=(40, 0, -14), hand_r=(-100, 34, 0), arm_l=(86, 0, -34), fore_l=(20, 0, 0)))).key(.85, "s", body_p=(0, -1.1, .4))
            c.key(.9, "i", chest=(8, -14, 0), arm_r=(74, 0, -6), body_p=(0, -1, 2)).key(1.05, "s", chest=(0, -14, 0)).key(1.4, "s", REST).event(.12, "crank").event(.86, "hit")
        if "kick" in moves:
            c = add("kick", 1.0, active=.5, recover=.65).key(0, _pose=REST)
            c.key(.3, "o", dict(P(0, -2, **dict(calm, body_p=(0, -1, 1.4), chest=(10, 0, 0))), thigh_r=(80, 0, 0), shin_r=(-90, 0, 0), foot_r=(10, 0, 0))).key(.5, "s", chest=(12, 0, 0))
            c.key(.57, "i", dict(P(0, -2, **dict(calm, body_p=(0, -1.2, -1), chest=(16, 0, 0))), thigh_r=(84, 0, 0), shin_r=(-6, 0, 0), foot_r=(10, 0, 0))).key(.68, "s").key(1.0, "s", REST).event(.5, "swing").event(.57, "hit")
        if "order" in moves:                                             # held high; three strokes, and everybody falls into step
            c = add("order", 1.9, active=1.05, recover=1.25).key(0, _pose=REST)
            c.key(.4, "o", P(0, 0, **dict(calm, body_p=(0, .1, 0), hips=(0, 0, 0), chest=(8, 0, 0), head=(14, 0, 0), **up)))
            for i, t in enumerate((.6, .74, .88)):
                c.key(t, "s", arm_r=(164, 0, 26 if i % 2 else -8))
            c.key(1.05, "o", arm_r=(172, 0, 8), body_p=(0, .15, 0)).key(1.13, "i", P(4, -3, **dict(calm, arm_l=(66, 0, 4), hand_l=(-98, 0, 0), body_p=(0, -2, -.6), hips=(0, 0, 0), chest=(-14, 0, 0), head=(12, 0, 0), arm_r=(96, 0, 4), fore_r=(10, 0, 0), hand_r=(-60, 0, 0)))).key(1.3, "s", chest=(-12, 0, 0)).key(1.9, "s", REST).event(.6, "bell").event(1.13, "hit")
        if "decree" in moves:                                            # the staff is laid along the line you are to stand in
            c = add("decree", 2.0, active=.95, recover=1.15).key(0, _pose=REST)
            c.key(.45, "o", P(2, -3, **dict(calm, body_p=(0, -.2, 1.4), hips=(0, -10, 0), chest=(6, -14, 0), head=(2, 24, 0), **dict(up, hand_r=(-60, 0, 0))))).key(.95, "s", arm_r=(172, 0, 8), body_p=(0, -.2, 1.8))
            c.key(1.03, "i", P(6, -6, **dict(calm, arm_l=(66, 0, 4), hand_l=(-96, 0, 0), body_p=(0, -3, -2), hips=(-6, 6, 0), chest=(-18, 10, 0), head=(16, -14, 0), arm_r=(72, 0, 0), fore_r=(4, 0, 0), hand_r=(-66, 0, 0)))).key(1.3, "s", chest=(-16, 10, 0)).key(2.0, "s", REST).event(.92, "swing").event(1.03, "hit")
        if "leap" in moves:
            c = add("leap", 2.4, active=.95, recover=1.6).key(0, _pose=REST)
            c.key(.5, "o", P(3, -3, **dict(calm, body_p=(0, -4.6, 1), hips=(-10, 0, 0), chest=(-14, 0, 0), head=(18, 0, 0), arm_r=(-30, 0, 20), fore_r=(60, 0, 0), hand_r=(-10, 0, 0)))).key(.95, "s", body_p=(0, -5, 1.2))
            c.key(1.15, "o", dict(calm, body_p=(0, 3, 0), hips=(0, 0, 0), chest=(8, 0, 0), head=(-10, 0, 0), arm_r=(150, 0, 10), fore_r=(20, 0, 0), hand_r=(-80, 0, 0), thigh_r=(30, 0, 4), shin_r=(-70, 0, 0), foot_r=(-20, 0, 0), thigh_l=(50, 0, -4), shin_l=(-84, 0, 0), foot_l=(-10, 0, 0))).key(1.45, "s", arm_r=(164, 0, 8))
            c.key(1.6, "i", P(5, -6, **dict(calm, body_p=(0, -4.8, -1), hips=(-10, 0, 0), chest=(-24, 0, 0), head=(26, 0, 0), arm_r=(66, 0, 4), fore_r=(6, 0, 0), hand_r=(-50, 0, 0)))).key(1.8, "s", body_p=(0, -4.6, -1)).key(2.4, "s", REST).event(.97, "jump").event(1.6, "hit").event(1.6, "land")
        return out
    return make


# ---- the Hollow Toll ---------------------------------------------------------------------------------------------
def toll():
    m = Model("enemy.hollow_toll", unit=.1, palette=dict(copper="#c9793e", copper_light="#e09a58", copper_dark="#8f4d28", patina="#4f9a86", patina_light="#7cbfa6", void="#15101f", void_edge="#4a2438", eye="#9ff3e2", iron="#59606f", iron_dark="#3b404d", wood="#6a4630", wood_dark="#4a3022",
              rope="#c8323a", rope_dark="#8f2230"))
    m.glow = ["eye"]
    m.bone("body", None, 0, 0, 0)
    m.bone("bell", "body", 0, 40, 0)
    m.bone("clapper", "bell", 0, 34, 0)
    m.bone("eyes", "bell", 0, 22, -12)
    for s, x in ("r", 1), ("l", -1):
        m.bone("arm_" + s, "bell", 15 * x, 42, 0)
        m.bone("fore_" + s, "arm_" + s, 17 * x, 30, 0)
        m.bone("hand_" + s, "fore_" + s, 17.5 * x, 18, 0)
    m.upper = ["bell"]

    def ring(y, h, r, c, cut=.62):
        """Eight sides, from two boxes and a square."""
        m.mid("bell", y, -r * cut, 2 * r, h, 2 * r * cut, c)
        m.mid("bell", y, -r, 2 * r * cut, h, 2 * r, c)
        k = r * .84
        m.mid("bell", y + .01, -k, 2 * k, h - .02, 2 * k, c)
    ring(5, 2.6, 15.6, "copper_dark")
    ring(7.6, 3.4, 14.4, "copper")
    ring(11, 1.4, 14.1, "copper_light")
    ring(12.4, 6, 12.8, "copper")
    ring(18.4, 7, 11.7, "copper")
    ring(25.4, 1.4, 11.9, "copper_dark")
    ring(26.8, 6, 10.7, "copper")
    ring(32.8, 3.4, 8.8, "copper_light")
    ring(36.2, 2.4, 6, "copper_dark")
    # weather in the seams
    for x, y, z, w, h, d in (6.4, 12.9, -12.98, 3, 4.6, .6), (-12.95, 13.6, 1, .6, 4, 5), (-9.6, 27.4, -9.6, 3.4, 4.2, 3), (12.4, 18.8, -2, .6, 5.6, 4.4), (-4, 19, 11.3, 6, 5, .7), (7.8, 8, 8.4, 5.6, 2.4, 5.4), (-12.7, 8.2, -11.6, 4, 2, 4):
        m.box("bell", x, y, z, w, h, d, "patina")
    for x, y, z, w, h, d in (6.9, 14, -13.2, 1.4, 1.8, .4), (-13.1, 15, 2.4, .4, 1.6, 2), (12.7, 21, -.6, .5, 1.8, 1.8):
        m.box("bell", x, y, z, w, h, d, "patina_light")
    # the hollow: an arch of dark with something looking out
    m.mid("bell", 5.3, -16, 12, 7.2, 2.4, "void")
    m.mid("bell", 12.45, -14.4, 11, 5.9, 2, "void")
    m.mid("bell", 18.3, -13.4, 9.4, 6.2, 2, "void")
    m.mid("bell", 24.4, -12.9, 6.6, 2.4, 1.4, "void")
    for x, y, z, h in (5.9, 5.15, -16.2, 7.6), (5.4, 12.7, -14.7, 5.8), (4.6, 18.4, -13.7, 6.2):
        m.pair("bell", x, y, z, 1.1, h, 2.4, "void_edge")
    m.mid("bell", 26.6, -13.1, 8.4, 1, 1.8, "void_edge")
    m.pair("bell", 3.2, 24.5, -13.2, 1.3, 2.2, 1.6, "void_edge")
    m.pair("eyes", 1.1, 20.4, -13.9, 2.3, 3.2, .6, "eye")
    # headstock and iron
    m.mid("bell", 38.6, -2.6, 9, 2, 5.2, "iron_dark")
    m.mid("bell", 40.4, -3.2, 32, 5, 6.4, "wood")
    m.mid("bell", 45.3, -2.4, 26, 1.2, 4.8, "wood_dark")
    for x in -11.6, -1.2, 9.2:
        m.box("bell", x, 40, -3.7, 2.4, 6.9, 7.4, "iron")
    # clapper: the leg it stands on, tied round with somebody's red rope
    m.mid("clapper", 6, -1.4, 2.8, 28, 2.8, "iron")
    m.mid("clapper", 0, -4, 8, 5, 8, "iron_dark")
    m.mid("clapper", .9, -4.8, 9.6, 3, 9.6, "iron")
    m.mid("clapper", 5, -2.2, 4.4, 1.6, 4.4, "rope")
    m.mid("clapper", 3.3, -5.2, 10.2, 1, 10.2, "rope")
    m.box("clapper", 2.4, 3, -6.2, 2, 2, 1.6, "rope_dark")
    m.box("clapper", 4, .4, -6, .9, 3.2, .9, "rope")
    # chains that used to hold it up, with their weights
    for s, x in ("r", 1), ("l", -1):
        for k in range(4):
            w = 2.6 if k % 2 else 1.4
            m.box("arm_" + s, 16 * x - w / 2, 39 - k * 3, -(4 - w) / 2, w, 3.4, 4 - w, "iron" if k % 2 else "iron_dark")
            m.box("fore_" + s, 17.2 * x - w / 2, 27.4 - k * 3, -(4 - w) / 2, w, 3.4, 4 - w, "iron" if k % 2 else "iron_dark")
        m.box("hand_" + s, 17.5 * x - 3.2, 10, -3.2, 6.4, 7, 6.4, "copper_dark")
        m.box("hand_" + s, 17.5 * x - 3.7, 11.2, -3.7, 7.4, 1.6, 7.4, "copper_light")
        m.box("hand_" + s, 17.5 * x - 1.3, 16.8, -1.3, 2.6, 1.8, 2.6, "iron")
    return m


def toll_clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c
    calm = dict(body=(0, 0, 0), body_p=(0, 0, 0), bell=(0, 0, 0), clapper=(0, 0, 0), eyes_s=(1, 1, 1), arm_r=(0, 0, 6), arm_l=(0, 0, -6), fore_r=(0, 0, -4), fore_l=(0, 0, 4), hand_r=(0, 0, 0), hand_l=(0, 0, 0))
    K = lambda **p: dict(calm, **p)
    c = add("idle", 4.0, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 4, 4), "l", K(bell=(wave(u, 1.6, .1), wave(u, 3), wave(u, 2.4)), clapper=(wave(u, -1.6, .1), 0, wave(u, -2.4)), arm_r=(wave(u, 4, .2), 0, wave(u, 2, .1, 6)), arm_l=(wave(u, 4, .5), 0, wave(u, 2, .1, -6)), fore_r=(wave(u, 5, .1), 0, -4), fore_l=(wave(u, 5, .4), 0, 4),
              eyes_s=(1, .12 if i == 9 else 1, 1)))

    def hop(name, length, stride, h, lean, roll):
        c = add(name, length, loop=True, stride=stride)
        for i in range(17):
            u = i / 16
            up = abs(wave(u, 1, 0, 0, 1))                                # two hops to a loop, rocking from side to side
            c.key(round(u * length, 4), "l", K(body=(lean, 0, wave(u, roll, .25)), body_p=(0, h * up, 0), bell=(wave(u, 4, .1, 0, 2), wave(u, -5), wave(u, -roll * 1.6, .15)), clapper=(wave(u, 5, .3, 0, 2), 0, wave(u, roll * .8, .15)), arm_r=(wave(u, 16, 0, 0, 2), 0, 10), arm_l=(wave(u, 16, .12, 0, 2), 0, -10), fore_r=(wave(u, 18, .85, 0, 2), 0, -4), fore_l=(wave(u, 18, .97, 0, 2), 0, 4)))
        c.event(0, "step").event(round(length / 2, 3), "step")
    hop("walk", 1.3, 2.4, 3, -4, 5)
    hop("run", .9, 3.4, 5, -8, 7)
    wide = dict(eyes_s=(1.3, 1.5, 1))
    c = add("alert", 1.7).key(0, _pose=calm).key(.35, "o", K(body=(4, 0, 0), bell=(10, 0, 0), clapper=(-8, 0, 0), eyes_s=(1, .3, 1))).key(.6, "e", K(body=(-6, 0, 0), bell=(-12, 0, 0), clapper=(12, 0, 0), arm_r=(20, 0, 50), arm_l=(20, 0, -50), fore_r=(10, 0, 20), fore_l=(10, 0, -20), **wide))
    for i in range(5):
        c.key(round(.74 + i * .14, 3), "l", bell=(-10, 0, 9 if i % 2 else -9), clapper=(10, 0, -9 if i % 2 else 9))
    c.key(1.7, "s", calm).event(.05, "growl").event(.6, "roar")
    # One arm drawn right back, then the weight at the end of the chain arrives.
    c = add("swing", 1.92, active=.8, recover=1.02).key(0, _pose=calm)
    c.key(.45, "o", K(body=(3, -26, 0), bell=(4, -22, -5), arm_r=(-50, 0, 60), fore_r=(-30, 0, 20), hand_r=(-20, 0, 0), arm_l=(30, 0, -20), fore_l=(20, 0, 0))).key(.8, "s", body=(4, -32, 0), arm_r=(-60, 0, 66))
    c.key(.88, "i", K(body=(-8, 10, 0), bell=(-8, 10, 6), arm_r=(80, 0, 30), fore_r=(10, 0, -10), hand_r=(10, 0, 0), arm_l=(-30, 0, -20), fore_l=(-20, 0, 0), clapper=(8, 0, 0))).key(1.02, "o", body=(-6, 34, 0), arm_r=(70, 0, -30), fore_r=(20, 0, -30)).key(1.92, "s", calm).event(.05, "growl").event(.78, "swing").event(.88, "hit")
    # It lets its own voice out: rocks back and forth, further each time, and strikes.
    c = add("knell", 2.05, active=.95, recover=1.15).key(0, _pose=calm).key(.25, "s", K(bell=(0, 0, 10), clapper=(0, 0, -10), arm_r=(0, 0, 30), arm_l=(0, 0, -30))).key(.52, "s", bell=(0, 0, -16), clapper=(0, 0, 18), arm_r=(0, 0, 50), arm_l=(0, 0, -50)).key(.82, "s", bell=(0, 0, 22), clapper=(0, 0, -26), arm_r=(0, 0, 76), arm_l=(0, 0, -76), body_p=(0, 1.5, 0), **wide)
    c.key(.95, "s", bell=(0, 0, 20)).key(1.03, "i", bell=(0, 0, -18), clapper=(0, 0, 30), body_p=(0, 0, 0), arm_r=(0, 0, 40), arm_l=(0, 0, -40)).key(1.25, "o", bell=(0, 0, 9), clapper=(0, 0, -12)).key(1.5, "s", bell=(0, 0, -5), clapper=(0, 0, 6)).key(2.05, "s", calm).event(.05, "growl").event(1.03, "hit")
    # Up it goes, and down.
    c = add("drop", 2.9, active=1.0, recover=1.8).key(0, _pose=calm).key(.6, "o", K(body=(-5, 0, 0), bell=(6, 0, 0), bell_p=(0, -3.6, 0), clapper=(-4, 0, 0), clapper_p=(0, 3.6, 0), arm_r=(-30, 0, 20), arm_l=(-30, 0, -20), **wide)).key(1.0, "s", bell_p=(0, -4.2, 0), clapper_p=(0, 4.2, 0))
    c.key(1.2, "o", K(body=(4, 0, 0), body_p=(0, 4, 0), bell=(-4, 0, 0), bell_p=(0, 1, 0), clapper=(6, 0, 0), arm_r=(20, 0, 80), arm_l=(20, 0, -80), fore_r=(0, 0, 30), fore_l=(0, 0, -30), **wide)).key(1.6, "s", arm_r=(0, 0, 120), arm_l=(0, 0, -120))
    c.key(1.8, "i", K(bell_p=(0, -4.4, 0), clapper_p=(0, 4.4, 0), arm_r=(0, 0, 20), arm_l=(0, 0, -20))).key(2.0, "o", bell_p=(0, -3, 0), clapper_p=(0, 3, 0), bell=(0, 0, 5)).key(2.3, "s", bell=(0, 0, -4)).key(2.9, "s", dict(calm, bell_p=(0, 0, 0), clapper_p=(0, 0, 0))).event(.05, "growl").event(1.02, "jump").event(1.8, "hit").event(1.8, "land")
    # An order. It leans down to say it, and the eyes go wide.
    c = add("order", 2.3, active=1.05, recover=1.35).key(0, _pose=calm).key(.4, "o", K(body=(6, 0, 0), bell=(12, 0, 0), clapper=(-10, 0, 0), arm_r=(-10, 0, 30), arm_l=(-10, 0, -30), eyes_s=(.9, .4, 1))).key(1.05, "s", K(body=(8, 0, 0), bell=(16, 0, 0), clapper=(-14, 0, 0), arm_r=(-10, 0, 60), arm_l=(-10, 0, -60), eyes_s=(1.1, 1.2, 1)))
    c.key(1.13, "i", K(body=(-8, 0, 0), bell=(-14, 0, 0), clapper=(16, 0, 0), arm_r=(50, 0, 40), arm_l=(50, 0, -40), fore_r=(20, 0, 0), fore_l=(20, 0, 0), eyes_s=(1.5, 1.8, 1))).key(1.35, "s", bell=(-10, 0, 0), clapper=(-6, 0, 0)).key(2.3, "s", calm).event(.05, "growl").event(1.13, "hit")
    c = add("hurt", .4, mask="auto").key(0, _pose=calm).key(.08, "o", K(bell=(6, 4, 6), clapper=(-8, 0, -8), eyes_s=(1, .3, 1))).key(.4, "s", calm).event(0, "hurt")
    c = add("stagger", 1.6, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.6, 4), "l", K(body=(wave(u, 5, .25), 0, wave(u, 6, 0, 14)), bell=(wave(u, 6), wave(u, 8), wave(u, 9, .1, 8)), clapper=(wave(u, -8), 0, wave(u, 12, .3, -14)), arm_r=(wave(u, 12), 0, 2), arm_l=(wave(u, 12, .4), 0, -30), eyes_s=(1, wave(u, .2, 0, .4), 1)))
    # Beaten: one last swing with nothing in it, over on its side, and the eyes go out like lamps.
    c = add("defeated", 3.0).key(0, _pose=K(bell=(-10, 0, 0), clapper=(12, 0, 0), **wide)).key(.5, "s", K(bell=(0, 0, 16), clapper=(0, 0, -20), arm_r=(0, 0, 20), arm_l=(0, 0, -40))).key(1.0, "s", K(body=(0, 0, -10), bell=(0, 0, -14), clapper=(0, 0, 16), eyes_s=(1, .6, 1)))
    c.key(1.6, "i", K(body=(0, 14, -84), bell=(0, 0, 0), clapper=(0, 0, 2), arm_r=(88, 24, 0), arm_l=(88, -24, 0), fore_r=(0, 0, 0), fore_l=(0, 0, 0), eyes_s=(1, .3, 1))).key(1.75, "o", body=(0, 14, -79)).key(1.95, "i", body=(0, 14, -84)).key(2.4, "s", eyes_s=(1, .05, 1)).key(3.0, "s").event(0, "roar").event(1.6, "land")
    m.keep_above_ground(c, steps=16)
    return out


MOVES = dict(keepguard_spear=("thrust", "bash"), keepguard_crossbow=("aim", "kick"), keepguard_bell=("order", "sweep"), keepguard_captain=("sweep", "thrust", "leap", "order"))
MODELS = [(lambda k=k: keepguard(k), clips_for(MOVES[k], k == "keepguard_crossbow", k == "keepguard_bell")) for k in BASE] + [(vane, clips_for(("thrust", "sweep", "decree", "leap", "order"))), (toll, toll_clips)]


# ---- people who have put it down ----------------------------------------------------------------------------------
def person(id, palette, hat=False, dress=None):
    """Somebody to talk to, on the hero's skeleton and with the hero's moves."""
    m = Model(id, palette=dict(COAT, **palette), rig="hero")
    body(m, hat)
    if dress:
        dress(m)
    keep = [b for b in m.boxes if not (b[7] in ("copper", "copper_dark") and b[8] == "base" and m.bones[b[0]]["name"] in ("chest", "arm_r", "arm_l", "hips"))]      # no armour, no bell
    m.boxes = keep
    m.palette = {k: v for k, v in m.palette.items() if any(b[7] == k for b in m.boxes)}
    return m


def ames(m):
    """Off the wall three weeks. His hair has gone its own way and he has let it."""
    m.palette.update(hair="#6e4a2c", scarf="#c98a3a")
    m.mid("head", 28.6, -6.6, 14.8, 3, 13.4, "hair")
    m.mid("head", 23, 2, 15, 5.8, 5, "hair")
    m.box("head", -4, 31.5, -5, 6, 1.6, 7, "hair")
    m.box("head", 2.6, 31.4, -2, 3, 2.4, 3, "hair")
    m.mid("chest", 16.2, -3.8, 10.4, 2.2, 7.6, "scarf")


def castellan(m):
    m.palette.update(hair="#d9d8d4", hair_dark="#a9a8a8", tally="#f3e4c4")
    m.mid("head", 28.6, -6.6, 14.8, 3.4, 13.4, "hair")
    m.mid("head", 24.6, .2, 15, 4.2, 6.7, "hair")
    m.box("head", 2.2, 31.9, -5.8, .7, .5, 10.6, "hair_dark")
    m.box("head", -5, 31.9, -6, 3, 1.4, 2.4, "hair")                      # one lock, out of place
    m.pair("head", .5, 19.8, -7, 3.6, 1.2, 1.2, "hair")
    m.pair("head", 2, 26, -6.8, 3.6, .8, .8, "hair_dark")
    m.mid("hips", .6, 3.7, 13.4, 9.6, .9, "coat_dark")
    m.box("chest", -4.6, 12.6, -3.4, 3, 3.6, .6, "tally")                 # a list, folded small


def odile(m):
    """Sixty, wind-worn, in a ringer's long coat. One red glove; the other is in Snapper Hollow."""
    m.palette.update(hair="#b9b3aa", hair_dark="#8b867f", red="#b5303a", red_dark="#84222b", rope="#c8323a")
    m.mid("head", 28.4, -6.5, 14.8, 3.4, 13.2, "hair")
    m.mid("head", 21.4, 1.6, 15, 7.2, 5.2, "hair")
    m.pair("head", 6.9, 21.6, -4.6, 1, 7, 3, "hair_dark")
    m.box("chest", -1.6, 7, 3.4, 3, 11, 2.2, "hair")                      # a long braid, tied with what was to hand
    m.box("chest", -1.9, 7.6, 3.2, 3.6, 1.4, 2.8, "rope")
    m.mid("hips", .8, -3.8, 12.4, 4.4, 7.6, "coat")
    m.mid("hips", .4, -4, 12.8, 1, 8, "red_dark")
    m.mid("chest", 15.8, -4, 11.4, 2.4, 8, "red")
    m.box("chest", 2.2, 10.4, -4.2, 2.4, 6, .8, "red")
    m.box("fore_l", -9.5, 9.1, -2.4, 4.3, 2.6, 4.8, "red_dark")
    m.box("hand_l", -9.2, 6.4, -2.2, 4, 3.4, 4.4, "red")


MODELS += [(lambda: person("person.ames", dict(coat="#6b6f63", coat_dark="#4f5349", trim="#8a7a5a"), dress=ames), None),
           (lambda: person("person.vane", dict(skin="#d3a883", skin_shade="#b78a66", coat="#5b6072", coat_dark="#41465a"), dress=castellan), None),
           (lambda: person("person.odile", dict(skin="#b98560", skin_shade="#9d6d4c", coat="#7a6450", coat_dark="#5d4b3c", trim="#84222b", legs="#3b3a44"), dress=odile), None)]
