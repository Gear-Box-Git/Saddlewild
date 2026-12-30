"""The reed bandit: a river thief under a wide reed hat, masked, with a spear cut from a giant reed. Shares the hero's
skeleton and some of the hero's moves; everything the spear does is here."""
import hero
from boxkit import Clip, Model, wave

RIG = "enemy.reed_bandit"


def bandit():
    m = Model(RIG, palette=dict(skin="#c08a5c", skin_shade="#a77348", eye="#1c1512", glint="#fff6e4", cloth="#5f7a4a", cloth_dark="#43583a", mask="#a8433a", mask_dark="#7f302b", belt="#4a3320", legs="#4d4636", boots="#3a2b1d",
                                 reed="#d9bf74", reed_dark="#b3954e", reed_green="#86a04e", point="#e9e4d2"))
    hero.skeleton(m)
    m.blink = None                                        # the lids are left out: the hat shades them
    m.pair("thigh_{}", .3, 4.6, -2.4, 4.8, 4.9, 4.8, "legs")
    m.pair("shin_{}", .5, 2.2, -2.2, 4.4, 4, 4.4, "legs")
    m.pair("shin_{}", .4, 3.4, -2.35, 4.6, 1, 4.7, "reed_dark")
    m.pair("foot_{}", .2, 0, -3.2, 5, 3, 5.8, "boots")
    m.mid("hips", 8.4, -2.9, 10.6, 1.9, 5.8, "cloth_dark")
    m.mid("hips", 5.6, -3.4, 11.3, 3.4, 6.8, "cloth")
    m.mid("chest", 10.1, -3.2, 11.2, 1.4, 6.4, "belt")
    m.mid("chest", 11.4, -3, 11, 6.2, 6, "cloth")
    m.box("chest", -5.8, 11.6, -3.3, 4.2, 5.4, .8, "cloth_dark")
    for x, h in (-3.6, 9), (-1.2, 11), (1.4, 8.4):        # a bundle of cut reeds on the back
        m.box("chest", x, 11.2, 3.2, 1.7, h, 1.7, "reed_green")
    m.mid("chest", 13, 2.9, 7.6, 1.1, 2.4, "belt")
    m.pair("arm_{}", 5.5, 12.4, -2, 3.8, 5, 4, "cloth")
    m.pair("fore_{}", 5.4, 9.3, -2.1, 3.7, 4.3, 4.2, "cloth_dark")
    m.pair("fore_{}", 5.25, 10, -2.3, 4.1, 1, 4.6, "reed_dark")
    m.pair("hand_{}", 5.5, 6.7, -1.9, 3.4, 3, 3.8, "skin")
    m.mid("head", 18, -6, 14, 13, 12, "skin")
    m.pair("head", 7, 22, -1, .7, 3, 2.4, "skin_shade")
    m.pair("head", 2.4, 22.4, -6.35, 2.7, 3, .5, "eye")
    for x in 2.55, -4.95:
        m.box("head", x, 24.1, -6.55, 1, 1, .4, "glint")
    m.mid("head", 17.6, -6.7, 15, 4.4, 13.4, "mask")
    m.mid("chest", 16.3, -3.8, 12.4, 2, 7.6, "mask_dark")
    m.box("head", 1.4, 15, 6.4, 3, 5.4, 1.6, "mask_dark")
    # hat: four stepped rings of woven reed
    m.mid("head", 27, -13, 27, 1.3, 26, "reed_dark")
    m.mid("head", 28.3, -10.4, 21.4, 1.5, 20.6, "reed")
    m.mid("head", 29.8, -7.4, 15, 1.7, 14.6, "reed_dark")
    m.mid("head", 31.5, -4.6, 9, 1.8, 9, "reed")
    m.mid("head", 33.3, -1.8, 3.6, 1.8, 3.6, "reed_green")
    # spear: along -Z from a hanging hand
    m.box("hand_r", 6.45, 7.5, -26, 1.5, 1.5, 44, "reed")
    for z in -16, -4, 8:
        m.box("hand_r", 6.2, 7.25, z, 2, 2, 1.1, "reed_dark")
    m.box("hand_r", 6, 7, -28, 2.4, 2.4, 3.2, "mask")
    m.box("hand_r", 6.3, 7.3, -33.4, 1.8, 1.8, 5.6, "point")
    m.box("hand_r", 6.7, 7.7, -36, 1, 1, 2.8, "point")
    return m


def captain():
    """The one who charges two coppers to look at the eggs: a red sash, a taller hat with a feather, and a shell for a shoulder."""
    m = bandit()
    m.id = "enemy.reed_captain"
    m.unit = .058
    m.palette.update(cloth="#8c3b34", cloth_dark="#652a27", mask="#2f6f73", mask_dark="#214f53", reed_green="#c9732e", shell="#e8a2a0", shell_stripe="#f7ead8", feather="#f2b84b")
    m.box("chest", 4.4, 15.6, -4.1, 5.6, 2.2, 7.7, "shell")
    m.box("chest", 4.9, 17.8, -2.6, 4.2, 1.2, 5.2, "shell_stripe")
    m.box("chest", -5.4, 11.8, -3.7, 10.8, 1.5, .7, "mask")
    m.mid("hips", 6.6, -3.9, 11.6, 1.6, 7.6, "mask")
    m.mid("head", 35.1, -1.6, 3.2, 3, 3.2, "reed")
    m.box("head", 5.4, 31.4, 1.6, 1.2, 9.4, 2.4, "feather")
    return m


KEEP = "idle", "walk", "run", "hurt", "defeated"


def clips(m):
    # The spear is level when the turns from hips to hand add up to nothing.
    guard = dict(arm_r=(-14, 0, 14), fore_r=(62, 0, 0), hand_r=(-38, 0, 0), arm_l=(44, 0, 26), fore_l=(38, 0, 0), hand_l=(0, 0, 0))
    out = [c for c in hero.clips(m) if c.name in KEEP]
    for c in out:                                         # the hero's legs, the bandit's arms
        if c.name in ("idle", "walk", "run"):
            for _, _, p in c.keys:
                p.update(guard, hand_r=(-34 if c.name == "run" else -38, 0, 0))
        if c.name == "defeated":                          # face down on so wide a hat, the legs have to reach further
            for t, _, p in c.keys:
                x, y, z = p["body"]
                p["body"] = (x + 16 * max(0, min(1, (t - .62) / .38)), y, z)
            m.keep_above_ground(c, lying=1.0)

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c
    P = lambda r=2, l=-2, **pose: hero.plant(m, pose, r, l)
    REST = P(1, -1, body_p=(0, -.4, 0), body=(0, 0, 0), hips=(0, -6, 0), chest=(-2, 0, 0), head=(1, 6, 0), **guard)
    c = add("alert", .6).key(0, _pose=REST).key(.2, "o", P(2, -2, body_p=(0, -.6, 1), hips=(0, 0, 0), chest=(8, 0, 0), head=(-4, 0, 0), **dict(guard, arm_r=(150, 0, 24), fore_r=(20, 0, 0), hand_r=(-60, 0, 0)))).key(.4, "s", hand_r=(-90, 0, 0)).key(.6, "s", REST).event(.2, "chirp")
    c = add("stagger", 1.2, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.2, 4), "l", P(2, -2, body_p=(wave(u, .6), -1.6, 0), chest=(-16, wave(u, 12), wave(u, 9, .2)), head=(-14, wave(u, 16, .15), wave(u, 9, .3)), arm_r=(wave(u, 8, 0, 6), 0, 20), fore_r=(16, 0, 0), hand_r=(-30, 0, 0), arm_l=(wave(u, 8, .5, 6), 0, -26), fore_l=(20, 0, 0), hand_l=(0, 0, 0)))
    # Thrust: drawn back past the hip, point level; then the whole body goes behind it.
    c = add("thrust", 1.0, active=.55, recover=.7).key(0, _pose=REST)
    c.key(.34, "o", P(5, -3, body_p=(0, -1.8, 2.6), hips=(0, -16, 0), chest=(-2, -34, 0), head=(4, 46, 0), arm_r=(-52, 0, 10), fore_r=(84, 0, 0), hand_r=(-30, 0, 0), arm_l=(70, 0, 30), fore_l=(20, 0, 0))).key(.55, "s", body_p=(0, -2, 3.2), arm_r=(-58, 0, 10), hand_r=(-24, 0, 0))
    c.key(.62, "i", P(5, -8, body_p=(0, -2.8, -4), hips=(-6, 14, 0), chest=(-14, 24, 0), head=(12, -34, 0), arm_r=(84, 0, 4), fore_r=(6, 0, 0), hand_r=(-70, 0, 0), arm_l=(-30, 0, -20), fore_l=(30, 0, 0))).key(.72, "s", arm_r=(78, 0, 4), hand_r=(-64, 0, 0)).key(1.0, "s", REST).event(.52, "swing").event(.6, "hit")
    # Sweep: turned right round to the side, spear held out wide.
    c = add("sweep", 1.25, active=.7, recover=.9).key(0, _pose=REST)
    c.key(.42, "o", P(-3, 3, body_p=(0, -2.2, 1), hips=(0, -30, 0), chest=(-6, -56, -8), head=(6, 74, 0), arm_r=(20, 0, 78), fore_r=(8, 0, 0), hand_r=(-20, 0, 0), arm_l=(60, 0, 40), fore_l=(60, 0, 0))).key(.7, "s", chest=(-6, -62, -8), arm_r=(20, 0, 84))
    c.key(.74, "l", P(-1, 1, body_p=(0, -2.4, 0), hips=(0, -14, 0), chest=(-8, -28, -4), head=(6, 36, 0), arm_r=(36, 0, 60), fore_r=(6, 0, 0), hand_r=(-36, 0, 0), arm_l=(30, 0, 0), fore_l=(40, 0, 0)))
    c.key(.78, "l", P(1, -1, body_p=(0, -2.6, -1), hips=(0, 0, 0), chest=(-10, 0, 0), head=(6, 0, 0), arm_r=(50, 0, 40), fore_r=(6, 0, 0), hand_r=(-46, 0, 0), arm_l=(10, 0, -40), fore_l=(30, 0, 0)))
    c.key(.88, "o", P(4, -4, body_p=(0, -2.4, -1.4), hips=(0, 30, 0), chest=(-8, 56, 6), head=(6, -60, 0), arm_r=(56, 0, 10), fore_r=(6, 0, 0), hand_r=(-54, 0, 0))).key(1.25, "s", REST).event(.68, "swing").event(.78, "hit")
    # Vault: crouched with the spear high behind the head, then over and down on the point.
    c = add("vault", 1.55, active=.75, recover=1.15).key(0, _pose=REST)
    c.key(.4, "o", P(3, -3, body_p=(0, -4.4, 2), hips=(-10, 0, 0), chest=(-10, -10, 0), head=(18, 10, 0), arm_r=(168, 0, 16), fore_r=(26, 0, 0), hand_r=(-150, 0, 0), arm_l=(60, 0, 10), fore_l=(30, 0, 0))).key(.75, "s", body_p=(0, -4.9, 2.6))
    c.key(.9, "o", dict(body_p=(0, 9, 0), hips=(0, 0, 0), chest=(14, 0, 0), head=(-14, 0, 0), arm_r=(176, 0, 10), fore_r=(18, 0, 0), hand_r=(-160, 0, 0), arm_l=(150, 0, -10), fore_l=(20, 0, 0), thigh_r=(-20, 0, 6), shin_r=(-60, 0, 0), foot_r=(-20, 0, 0), thigh_l=(50, 0, -6), shin_l=(-84, 0, 0), foot_l=(-10, 0, 0)))
    c.key(1.08, "i", P(5, -6, body_p=(0, -4.6, -1), hips=(-10, 0, 0), chest=(-34, 0, 0), head=(26, 0, 0), arm_r=(70, 0, 4), fore_r=(6, 0, 0), hand_r=(-56, 0, 0), arm_l=(60, 0, 10), fore_l=(10, 0, 0))).key(1.2, "s", body_p=(0, -4.8, -1)).key(1.55, "s", REST).event(.75, "jump").event(1.0, "hit").event(1.08, "land")
    return out


MODELS = [(bandit, clips), (captain, None)]
