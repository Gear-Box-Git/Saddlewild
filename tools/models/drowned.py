"""The drowned crew of the Long Vesper: ferry hands who never went off watch. Sea-green, weed for hair, a lamp still burning behind the
eyes. The deckhand fights with a small anchor on an oar; the lampman throws the ship's own lamps. Both use the hero's skeleton."""
import bandit
import hero
from boxkit import Clip, Model

RIG = "enemy.drowned_deckhand"


def drowned(lamp=False, mate=False):
    m = Model("enemy.drowned_lampman" if lamp else "enemy.drowned_mate" if mate else RIG, rig=RIG, unit=.066 if mate else .05, palette=dict(skin="#7fb3a4", skin_shade="#5d8f85", eye="#fff1a8", socket="#21363a", shirt="#e6e0cc", stripe="#35608c", belt="#4a3320", legs="#3f4a5c", cuff="#2c3543",
              weed="#4f8f4c", weed_dark="#356a3d", barnacle="#efe6d0", hole="#4b2028", wood="#8d6a45", iron="#5b6670", iron_dark="#3f4850", rust="#b5653a"))
    m.glow = ["eye"]
    if lamp:
        del m.palette["iron"], m.palette["rust"]
        m.palette.update(shirt="#e2b13c", stripe="#b9862a", glass="#ffd45e", frame="#8a5a2c")
        m.glow = ["eye", "glass"]
    if mate:
        m.palette.update(shirt="#2f4a78", stripe="#22365c", legs="#e0d8c4", cuff="#c2b79c", brass="#e3b948")
    hero.skeleton(m)
    m.blink = None
    m.pair("thigh_{}", .3, 4.6, -2.4, 4.8, 4.9, 4.8, "legs")
    m.pair("shin_{}", .5, 2.6, -2.2, 4.4, 3.6, 4.4, "skin")
    m.pair("shin_{}", .15, 4.4, -2.55, 5.1, 1.3, 5.1, "cuff")
    m.pair("foot_{}", .3, 0, -3.4, 4.8, 3, 6, "skin_shade")
    m.mid("hips", 8.4, -3, 10.8, 1.9, 6, "belt")
    m.mid("hips", 5.6, -3.4, 11.3, 3.4, 6.8, "legs")
    m.mid("chest", 10.1, -3.2, 11.2, 7.6, 6.4, "shirt")
    for y in 11, 13.4, 15.8:
        m.mid("chest", y, -3.4, 11.6, 1.1, 6.8, "stripe")
    m.box("chest", 2.2, 9.6, -3.7, 2.4, 1.8, 1, "skin")                    # a tear in the shirt
    m.pair("arm_{}", 5.5, 12.4, -2, 3.8, 5, 4, "shirt")
    m.pair("arm_{}", 5.3, 13.6, -2.2, 4.2, 1.1, 4.4, "stripe")
    m.pair("fore_{}", 5.6, 9.3, -1.9, 3.4, 4.3, 3.8, "skin")
    m.pair("hand_{}", 5.5, 6.7, -1.98, 3.4, 3, 3.96, "skin_shade")
    m.mid("head", 18, -6, 14, 12.6, 12, "skin")
    m.mid("head", 17.6, -6.4, 10, 2.6, 5, "skin_shade")
    m.mid("head", 19, -6.6, 6.4, 1, .6, "socket")
    m.pair("head", 1.7, 22, -6.25, 4.1, 4, .5, "socket")
    m.pair("head", 2.7, 22.9, -6.55, 2.1, 2.2, .5, "eye")
    # weed for hair, hanging to one side
    m.mid("head", 30, -6.6, 15, 1.8, 13, "weed")
    m.mid("head", 20, 5.4, 14.6, 10.6, 1.6, "weed_dark")
    for x, z, h in (-8, -5.6, 9), (-8, -2.4, 13), (-8, .8, 11), (-8, 4.2, 14), (7, -4.4, 5), (7, -.8, 7), (7, 2.8, 10):
        m.box("head", x, 31 - h, z, 1.1, h, 2.4, "weed" if h % 2 else "weed_dark")
    m.box("head", -5.6, 27.2, -7, 5, 3.4, .9, "weed")
    m.box("head", 3.4, 28.4, -6.9, 3, 2.4, .8, "weed_dark")
    m.box("head", 4.2, 18.6, -6.6, 2, 2, 1, "barnacle")
    m.box("head", 4.8, 19.2, -6.9, .8, .8, .5, "hole")
    m.box("chest", -6.6, 16.6, -2.6, 3, 2.6, 3, "barnacle")
    m.box("chest", -5.7, 18.9, -1.7, 1.2, .6, 1.2, "hole")
    if mate:
        # a long blue coat, a cocked hat, and a list to one side that no tide will put right
        m.mid("hips", 2.4, 1.2, 12.6, 7.4, 2.6, "stripe")
        m.pair("hips", 4.6, 2.6, -2.6, 1.6, 7.2, 6, "stripe")
        for y in 11.6, 14, 16.2:
            m.pair("chest", 1.6, y, -4, 1.2, 1.1, .8, "brass")
        m.pair("chest", 5.2, 16.8, -3, 4.6, 1.5, 6, "brass")
        m.mid("head", 30.8, -8.6, 21, 1.4, 16, "stripe")
        m.mid("head", 32.1, -9.4, 15, 4, 2.4, "shirt")
        m.mid("head", 32, -7.2, 12, 4.6, 12.6, "stripe")
        m.mid("head", 33, -9.9, 3, 2.6, .8, "brass")
    if lamp:
        # an oilskin hat, and a yoke of ship's lamps
        m.mid("head", 30.6, -9, 19, 1.4, 19, "stripe")
        m.mid("head", 31.9, -6, 13, 4, 12.4, "shirt")
        m.mid("chest", 17.4, 2.6, 22, 1.5, 1.5, "wood")
        for x in -9.6, 9.6:
            m.box("chest", x - .4, 14.6, 2.9, .8, 3, .8, "iron_dark")
            m.box("chest", x - 1.7, 9.8, 1.7, 3.4, 4.2, 3.4, "glass")
            m.box("chest", x - 2.1, 13.8, 1.3, 4.2, 1, 4.2, "frame")
            m.box("chest", x - 2.1, 9, 1.3, 4.2, 1, 4.2, "frame")
        m.box("hand_r", 5.3, 3.2, -4.6, 3.8, 4.4, 3.8, "glass")
        m.box("hand_r", 4.9, 7.4, -5, 4.6, 1, 4.6, "frame")
        m.box("hand_r", 4.9, 2.4, -5, 4.6, 1, 4.6, "frame")
    else:
        # an anchor lashed to an oar: along -Z from a hanging hand
        m.box("hand_r", 6.4, 7.5, -22, 1.6, 1.6, 38, "wood")
        m.box("hand_r", 5, 7.9, 14, 4.4, .8, 8, "wood")
        m.box("hand_r", 6, 7.1, -20, 2.4, 2.4, 3, "rust")
        m.box("hand_r", 6.3, 7.4, -27, 1.8, 1.8, 7.4, "iron")
        m.box("hand_r", 6.1, 3, -26.6, 2.2, 10.6, 2.4, "iron")
        m.box("hand_r", 6.3, 1.6, -24.8, 1.8, 2.6, 3.4, "iron_dark")
        m.box("hand_r", 6.3, 12.6, -24.8, 1.8, 2.6, 3.4, "iron_dark")
        m.box("hand_r", 4.4, 7.7, -18, 5.6, 1.2, 1.2, "iron_dark")
    return m


def clips(m):
    out = bandit.clips(m)
    guard = dict(arm_r=(-14, 0, 14), fore_r=(62, 0, 0), hand_r=(-38, 0, 0), arm_l=(44, 0, 26), fore_l=(38, 0, 0), hand_l=(0, 0, 0))
    for c in out:                                         # they lean, and their heads hang
        if c.name in ("idle", "walk", "run"):
            for i, (_, _, p) in enumerate(c.keys):
                x, y, z = p.get("head", (0, 0, 0))
                p["head"] = (x - 6, y, z + 9)
    P = lambda r=2, l=-2, **pose: hero.plant(m, pose, r, l)
    REST = P(1, -1, body_p=(0, -.4, 0), body=(0, 0, 0), hips=(0, -6, 0), chest=(-2, 0, 0), head=(-3, 6, 8), **guard)
    # Heave: the anchor goes right over the shoulder and hangs there; then it splits the deck in a line.
    c = Clip("heave", 1.8, mask="full", active=.95, recover=1.1)
    out.append(c)
    c.key(0, _pose=REST).key(.4, "o", P(4, -4, body_p=(0, -.6, 2.4), hips=(0, 0, 0), chest=(16, -8, 0), head=(-10, 8, 0), arm_r=(172, 0, 6), fore_r=(40, 0, 0), hand_r=(-10, 0, 0), arm_l=(160, 0, 16), fore_l=(46, 0, 0))).key(.95, "s", chest=(20, -10, 0), body_p=(0, -.4, 3), arm_r=(180, 0, 6))
    c.key(1.05, "i", P(6, -7, body_p=(0, -4, -2), hips=(-14, 0, 0), chest=(-38, 0, 0), head=(34, 0, 0), arm_r=(62, 0, 2), fore_r=(6, 0, 0), hand_r=(-30, 0, 0), arm_l=(66, 0, -14), fore_l=(10, 0, 0))).key(1.3, "s", body_p=(0, -4.2, -2)).key(1.8, "s", REST).event(.05, "growl").event(.95, "swing").event(1.04, "hit")
    # Lob: one lamp, swung low twice, then thrown high.
    c = Clip("lob", 1.5, mask="full", active=.85, recover=1.0)
    out.append(c)
    low = dict(body_p=(0, -1.4, 1), hips=(0, -10, 0), chest=(-10, -20, 0), head=(6, 28, 4), arm_l=(60, 0, 30), fore_l=(20, 0, 0), hand_l=(0, 0, 0))
    c.key(0, _pose=REST)
    for i, a in enumerate((-46, 30, -60, 20)):
        c.key(round(.2 + .17 * i, 3), "s", P(4, -4, **low, arm_r=(a, 0, 12), fore_r=(10, 0, 0), hand_r=(0, 0, 0)))
    c.key(.85, "s", P(4, -4, **dict(low, chest=(6, -24, 0)), arm_r=(-66, 0, 12), fore_r=(6, 0, 0), hand_r=(0, 0, 0)))
    c.key(.96, "i", P(5, -5, body_p=(0, -.6, -2), hips=(0, 10, 0), chest=(4, 16, 0), head=(4, -14, 0), arm_r=(140, 0, 4), fore_r=(8, 0, 0), hand_r=(0, 0, 0), arm_l=(-20, 0, -20), fore_l=(30, 0, 0))).key(1.1, "o", arm_r=(168, 0, 4)).key(1.5, "s", REST).event(.05, "growl").event(.88, "swing")
    return out


MODELS = [(drowned, clips), (lambda: drowned(lamp=True), None), (lambda: drowned(mate=True), None)]
