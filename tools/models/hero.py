"""The hero: one skeleton, four class outfits, and every hero animation."""
from boxkit import Clip, Model, cycle, wave

SKIN = dict(skin="#b87a50", skin_shade="#a2653f", mouth="#8f4f3c", eye="#1c1512", glint="#fff6e4")
OUTFITS = {
    "warden": dict(SKIN, cloth="#28509e", cloth_dark="#1c3a78", trim="#e0c25c", belt="#5b3319",
                   legs="#25304f", boots="#4a2a17", steel="#8093a8", steel_dark="#64768b", steel_light="#a3b4c4"),
    "fletcher": dict(SKIN, skin="#dcaf83", skin_shade="#c6966b", mouth="#a5614a", hair="#c4531f", cloth="#2f7f41",
                     cloth_dark="#226033", trim="#d9c79a", belt="#5b3319", legs="#5f4226", boots="#432a18"),
    "stormhand": dict(SKIN, skin="#7d4a2a", skin_shade="#693b20", mouth="#a35d45", hair="#ece8e0", cloth="#6338a0",
                      cloth_dark="#472777", trim="#66dcd6", belt="#5b3319", legs="#3c2a66", boots="#2b1d47", gold="#ffce4a"),
    "slipknife": dict(SKIN, skin="#d59a67", skin_shade="#bf8453", mouth="#a5563f", hair="#211c28", hair_light="#352d3f",
                      cloth="#b32b35", cloth_dark="#871f2b", trim="#e5a93a", belt="#4a2a17", legs="#2a2632", boots="#1c1922"),
}
SOLE_R, SOLE_L = (2.8, 0, 0), (-2.8, 0, 0)
LEGS = lambda off=.5: [("thigh_r", "shin_r", SOLE_R, 0, 1), ("thigh_l", "shin_l", SOLE_L, off, 1)]


def skeleton(m):
    m.bone("body", None, 0, 13, 0)          # whole-body flips turn about the middle
    m.bone("hips", "body", 0, 9, 0)
    m.bone("chest", "hips", 0, 10.5, 0)
    m.bone("head", "chest", 0, 18, 0)
    m.bone("lids", "head", 0, 27, -6.5, scale=(.001, .001, .001))
    for s, x in ("r", 1), ("l", -1):
        m.bone("arm_" + s, "chest", 7 * x, 16.6, 0)
        m.bone("fore_" + s, "arm_" + s, 7.2 * x, 13, 0)
        m.bone("hand_" + s, "fore_" + s, 7.2 * x, 9.6, 0)
    for s, x in ("r", 1), ("l", -1):
        m.bone("thigh_" + s, "hips", 2.8 * x, 9, 0)
        m.bone("shin_" + s, "thigh_" + s, 2.8 * x, 5.6, 0)
        m.bone("foot_" + s, "shin_" + s, 2.8 * x, 2.4, .4)
        m.feet["shin_" + s] = ("foot_" + s, (2.8 * x, 0, 0))
    m.blink, m.upper = "lids", ["chest"]
    # Weapons: origin at the grip, blade along +Y. A hanging arm points the blade forward; a raised forearm points it up.
    m.socket("hand_r", "hand_r", 7.2, 8.3, 0, rx=-90)
    m.socket("hand_l", "hand_l", -7.2, 8.3, 0, rx=-90)
    m.socket("shield", "fore_l", -9.4, 11, 0, ry=90)     # face outward
    m.socket("back", "chest", 0, 14, 4.2, rz=35, ry=180)
    m.socket("crown", "head", 0, 33, 0)


def hero(cls):
    m = Model("hero." + cls, palette=OUTFITS[cls], rig="hero")
    skeleton(m)
    # legs and boots
    m.pair("thigh_{}", .3, 4.6, -2.4, 4.8, 4.9, 4.8, "legs")
    m.pair("shin_{}", .5, 2.2, -2.2, 4.4, 4, 4.4, "legs")
    m.pair("foot_{}", .2, 0, -3.2, 5, 3, 5.8, "boots")
    # body
    m.mid("hips", 8.4, -2.9, 10.6, 1.9, 5.8, "cloth_dark")
    m.mid("chest", 10.1, -3.2, 11.2, 1.4, 6.4, "belt")
    m.mid("chest", 11.4, -3, 11, 6.2, 6, "cloth")
    m.mid("chest", 17.4, -2.6, 8, .9, 5.2, "trim")
    m.mid("chest", 14.4, -3.4, 2.4, 3.1, .8, "trim")
    m.mid("chest", 10.3, -3.6, 2.2, 1.1, .6, "trim")
    # arms
    m.pair("arm_{}", 5.5, 12.4, -2, 3.8, 5, 4, "cloth")
    m.pair("fore_{}", 5.6, 11, -1.9, 3.6, 2.6, 3.8, "cloth_dark")
    m.pair("fore_{}", 5.8, 9.3, -1.7, 3.2, 1.8, 3.4, "skin_shade")
    m.pair("hand_{}", 5.5, 6.7, -1.9, 3.4, 3, 3.8, "skin")
    # head and face
    m.mid("head", 18, -6, 14, 13, 12, "skin")
    m.pair("head", 2.6, 21.6, -6.35, 2.5, 4.2, .5, "eye")
    for x in (2.6, -5.1):
        m.box("head", x + .15, 24.4, -6.55, 1.1, 1.2, .4, "glint")
    m.mid("head", 19.4, -6.3, 2.6, 1, .4, "mouth")
    m.pair("lids", 2.4, 21.4, -6.85, 2.9, 4.6, .6, "skin_shade")
    m.pair("head", 7, 22, -1, .7, 3, 2.4, "skin_shade")
    globals()["dress_" + cls](m)
    return m


def fringe(m, colour, y, drops, z=-6.7):
    for x, w, h in drops:
        m.box("head", x, y - h, z, w, h, 1, colour)


def dress_warden(m):
    m.mid("head", 27.2, -7, 16, 5.4, 14.2, "steel")
    m.mid("head", 32.6, -5.8, 13.4, 1, 11.8, "steel_light")
    m.mid("head", 27, -7.4, 16.6, 1.4, 15, "steel_dark")
    m.mid("head", 19.4, 5.2, 15.6, 7.8, 2, "steel")
    m.pair("head", 6.9, 19.4, 1.4, 1.1, 7.8, 4, "steel")
    m.mid("head", 26, -7.2, 2, 1.4, 1, "steel_light")
    m.mid("head", 33.4, -4.6, 2, 2.8, 11.2, "trim")
    m.mid("head", 30, 6.6, 2, 5, 1.6, "trim")
    m.pair("arm_{}", 5, 15.2, -2.6, 4.9, 2.6, 5.2, "steel")
    m.pair("arm_{}", 5.2, 14.6, -2.8, 4.5, .8, 5.6, "trim")
    m.pair("shin_{}", 1, 2.7, -3, 3.4, 2, 1.2, "steel")


def dress_fletcher(m):
    m.mid("head", 28, -6.8, 15.6, 4.6, 13.8, "cloth")
    m.mid("head", 32.6, -5.4, 12.6, 1, 11.4, "cloth")
    m.pair("head", 6.8, 18.4, -5.6, 1.2, 9.8, 12, "cloth")
    m.mid("head", 18.2, 5.6, 15.4, 10, 1.8, "cloth_dark")
    m.mid("head", 28, 7, 8, 3.6, 2, "cloth_dark")
    m.mid("head", 26.6, 8.6, 4.6, 3, 1.8, "cloth_dark")
    fringe(m, "hair", 28.4, [(-6.4, 2.8, 2.6), (-3.6, 2.4, 1.6), (-1.2, 2.6, 2.2), (1.4, 2.2, 1.5), (3.6, 2.8, 2.4)], -6.75)
    m.mid("chest", 16.6, -3.7, 12.6, 1.6, 7.4, "cloth_dark")
    m.box("chest", -1.6, 11.6, 3, 4.6, 7, 3, "belt")
    m.box("chest", -1.8, 17.8, 2.8, 5, .9, 3.4, "trim")
    for x, z, c in (-1, 3.4, "hair"), (.6, 4.4, "trim"), (1.8, 3.4, "hair"):
        m.box("chest", x, 18.6, z, .8, 2.4, .9, c)
    m.pair("fore_{}", 5.3, 9.6, -2.2, 4, 2.6, 4.4, "belt")


def dress_stormhand(m):
    m.mid("head", 27.4, -6.6, 15.2, 2.2, 13.4, "hair")
    m.pair("head", 6.8, 20, -4.6, 1.3, 7.6, 10.4, "hair")
    m.mid("head", 18.6, 5.4, 15, 9, 1.8, "hair")
    fringe(m, "hair", 28, [(-6.8, 2.6, 2.4), (-4.2, 2.6, 1.4), (-1.2, 2.2, 1.9), (1, 3, 1.3), (4, 2.8, 2.2)])
    m.mid("head", 29.4, -9.6, 21, 1.4, 19.4, "cloth")
    m.mid("head", 30.7, -6.2, 13.6, 1.2, 12.6, "trim")
    m.mid("head", 31.8, -5.8, 12.4, 3, 11.8, "cloth")
    m.mid("head", 34.8, -4, 9, 2.8, 9, "cloth")
    m.mid("head", 37.6, -1.4, 5.6, 2.4, 6.2, "cloth_dark")
    m.mid("head", 39.4, 1.8, 3, 1.8, 4.2, "cloth_dark")
    m.mid("head", 30.3, -6.7, 2.6, 2.2, .8, "gold")
    m.mid("hips", 6, -3.3, 11.4, 3, 6.6, "cloth")
    m.mid("hips", 5.4, -3.5, 11.8, .8, 7, "trim")
    m.pair("fore_{}", 5.1, 10.2, -2.4, 4.4, 1.6, 4.8, "trim")


def dress_slipknife(m):
    m.mid("head", 27.6, -6.6, 15.4, 3.6, 13.6, "hair")
    m.mid("head", 31, -5.2, 12.2, 1.2, 11, "hair_light")
    m.pair("head", 6.9, 21, -3.6, 1.2, 7, 9.6, "hair")
    m.mid("head", 18.6, 5.4, 15.2, 9.6, 1.7, "hair")
    fringe(m, "hair", 28.2, [(-6.9, 2.4, 3.2), (-4.5, 2.4, 1.7), (-2.1, 2.6, 2.5), (.5, 2.4, 1.6), (2.9, 1.9, 2.2), (4.8, 2.1, 3.2)])
    m.mid("head", 21, 7, 4.2, 4, 2, "trim")
    m.mid("head", 15.4, 7.2, 3.4, 5.8, 2, "hair")
    m.mid("chest", 16.2, -3.6, 12, 2.2, 7.2, "trim")
    m.box("chest", 1.5, 11.6, 3.4, 2.6, 5.4, 1, "trim")
    m.mid("hips", 7.4, -3.2, 11.2, 1.8, 6.4, "cloth")
    m.pair("fore_{}", 5.3, 9.6, -2.1, 4, 1, 4.2, "trim")


# ---------------------------------------------------------------- animation
GUARD = dict(arm_r=(12, -14, 12), fore_r=(46, 0, 0), hand_r=(0, 0, 0), arm_l=(10, 0, -12), fore_l=(50, 0, 0), hand_l=(0, 0, 0))
STANCE = dict(GUARD, body_p=(0, -.5, 0), thigh_r=(-10, 0, 6), shin_r=(-14, 0, 0), thigh_l=(18, 0, -6), shin_l=(-24, 0, 0),
              hips=(0, -8, 0), chest=(-4, -4, 0), head=(3, 12, 0))
SHUT = dict(lids_s=(1, 1, 1))
OPEN = dict(lids_s=(.001, .001, .001))
SEAT = dict(hips_p=(0, -8.6, 0), thigh_r=(66, 0, 42), shin_r=(-58, 0, 0), thigh_l=(66, 0, -42), shin_l=(-58, 0, 0))

# Overhead blows: when they lie on the ground, and the points that strike it.
RIG = "hero"
HEAVY = {"mace_3": (.5, .56, .7), "quake": (.55, .62, .82), "leap_land": (.06, .22)}
STRIKES = [("hand_r", (7.2, 6.3, -14)), ("hand_r", (7.2, 10.3, -20))]


def both(name, x, y=0, z=0):
    """The same pose on both sides, mirrored."""
    return {name + "_r": (x, y, z), name + "_l": (x, -y, -z)}


def plant(m, pose, z_r=0, z_l=0, x=0, y_r=0, y_l=0):
    """Set the legs so the feet stay on the ground wherever the body went."""
    p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
    m.leg_ik(p, "thigh_r", "shin_r", SOLE_R, (2.8 + x, y_r, z_r), 1)
    m.leg_ik(p, "thigh_l", "shin_l", SOLE_L, (-2.8 - x, y_l, z_l), 1)
    return {**pose, **{k: p[k] for k in ("thigh_r", "shin_r", "foot_r", "thigh_l", "shin_l", "foot_l")}}


def moves(m, names):
    """Some of the hero's clips for somebody else on this skeleton, with strides to suit their size."""
    unit, m.unit = m.unit, .05
    out = [c for c in clips(m) if c.name in names]
    m.unit = unit
    for c in out:
        c.stride = round(c.stride * unit / .05, 3)
    return out


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **kw)
        out.append(c)
        return c

    def P(z_r=1.5, z_l=-1.5, **pose):
        return plant(m, pose, z_r, z_l)

    # ---- moving about ----
    n = 12
    c = add("idle", 2.4, loop=True, mask="full")
    for i in range(n + 1):
        u = i / n
        c.key(round(u * 2.4, 4), "l", P(1, -1, body_p=(0, wave(u, .16, 0, -.3), 0), hips=(0, -6, 0), chest=(wave(u, 1.4, .1, -2), 0, 0),
              head=(wave(u, 1.5, -.1, 1), 6, 0), arm_r=(wave(u, 2.5, .1, 10), -14, wave(u, 1.5, .2, 12)), fore_r=(wave(u, 3, 0, 44), 0, 0), hand_r=(0, 0, 0),
              arm_l=(wave(u, 2.5, .15, 8), 0, wave(u, -1.5, .2, -11)), fore_l=(wave(u, 3, .05, 46), 0, 0), hand_l=(0, 0, 0)))
    c = add("idle_look", 3.2, mask="full")
    c.key(0, _pose=P(1, -1, body_p=(0, -.3, 0), hips=(0, -6, 0), chest=(-2, 0, 0), head=(1, 6, 0), **GUARD))
    c.key(.5, chest=(-2, 14, 0), head=(4, 34, 4)).key(1.2, chest=(-2, 14, 0), head=(2, 38, 4))
    c.key(1.7, chest=(-2, -14, 0), head=(4, -34, -4)).key(2.5, chest=(-2, -14, 0), head=(8, -38, -4)).key(3.2, chest=(-2, 0, 0), head=(1, 6, 0))

    def walk(u):
        s = wave(u, 1)
        return dict(body_p=(wave(u, .25, .0), wave(u, .25, .1, -1.05, 2), 0), hips=(-2, wave(u, 7, .25), wave(u, 2, 0)), chest=(-3, wave(u, -11, .25), 0),
                    head=(wave(u, 1.5, 0, 3, 2), wave(u, 5, .25), 0), arm_r=(wave(u, 26, .75, 4), 0, 9), fore_r=(wave(u, 10, .75, 34), 0, 0),
                    arm_l=(wave(u, 26, .25, 4), 0, -9), fore_l=(wave(u, 10, .25, 34), 0, 0), hand_r=(0, 0, 0), hand_l=(0, 0, 0))
    out.append(cycle(m, "walk", .5, walk, LEGS(), stride=.8, stance=.5, lift=2))

    def run(u):
        return dict(body_p=(0, wave(u, .75, .1, -1.1, 2), 0), hips=(-9, wave(u, 12, .25), wave(u, 3)), chest=(-9, wave(u, -24, .25), 0),
                    head=(wave(u, 3, .1, 15, 2), wave(u, 12, .25), 0), arm_r=(wave(u, 52, .75, -2), 0, 12), fore_r=(wave(u, 14, .75, 78), 0, 0),
                    arm_l=(wave(u, 52, .25, -2), 0, -12), fore_l=(wave(u, 14, .25, 78), 0, 0), hand_r=(-12, 0, 0), hand_l=(-12, 0, 0))
    out.append(cycle(m, "run", .36, run, LEGS(), stride=2.16, stance=.18, lift=4.6, over=2.6))

    def back(u):
        return dict(body_p=(0, wave(u, .2, .1, -1.1, 2), 0), hips=(3, wave(u, -6, .25), 0), chest=(-8, wave(u, 8, .25), 0), head=(6, 0, 0), **GUARD)
    c = cycle(m, "back", .5, back, LEGS(), stride=.95, stance=.4, lift=2.2)
    c.keys = [(round(.5 - t, 4), e, p) for t, e, p in reversed(c.keys)]       # the walk, played backwards
    c.events = [(round((t + .4 * .5) % .5, 3), n_) for t, n_ in []]
    c.event(.2, "step", "foot_r").event(.45, "step", "foot_l")
    c.backward = True
    out.append(c)

    def strafe(u, d):
        sway = wave(u, 1)
        return P(wave(u, 1.2, .5), wave(u, 1.2, 0), body_p=(0, wave(u, .5, .1, -.6, 2), 0), body=(0, 0, -5 * d), chest=(-5, 0, 3 * d), head=(4, 0, 2 * d),
                 **dict(GUARD, thigh_r=(0, 0, 0))) | dict(_=sway)
    for name, d in ("strafe_r", 1), ("strafe_l", -1):
        c = Clip(name, .42, loop=True, mask="full", stride=1.5)
        for i in range(17):
            u = i / 16
            p = strafe(u, d)
            p.pop("_")
            for s, ph in ("r", 0), ("l", .5):
                sx = 1 if s == "r" else -1
                f = (u + ph) % 1
                swing = f >= .4
                z = (1 - 2 * f / .4) if not swing else -1 + 2 * (f - .4) / .6
                th, sh = p["thigh_" + s], p["shin_" + s]
                k = __import__("math").sin(__import__("math").pi * (f - .4) / .6) if swing else 0
                p["thigh_" + s] = (th[0] + 26 * k, 0, z * d * 21 + 3 * sx)
                p["shin_" + s] = (sh[0] - 50 * k, 0, 0)
                p["foot_" + s] = (-th[0] - sh[0] - 12 * k, 0, -z * d * 21 * (1 - k))
            c.key(round(u * .42, 4), "l", p)
        c.event(.36, "step", "foot_r").event(.15, "step", "foot_l")
        out.append(c)

    add("jump", .45, mask="full").key(0, _pose=dict(P(0, 0, body_p=(0, -2.6, 0), chest=(-16, 0, 0), head=(10, 0, 0)), **both("arm", -40, 0, 14), **both("fore", 40))) \
        .key(.1, "o", body_p=(0, .6, 0), chest=(4, 0, 0), head=(-6, 0, 0), thigh_r=(34, 0, 3), shin_r=(-70, 0, 0), thigh_l=(-18, 0, -3), shin_l=(-22, 0, 0), **both("arm", 70, 0, 34)) \
        .key(.45, "o", chest=(-4, 0, 0), head=(4, 0, 0), thigh_r=(48, 0, 4), shin_r=(-86, 0, 0), thigh_l=(4, 0, -4), shin_l=(-40, 0, 0), **both("arm", 40, 0, 50)).event(0, "jump")
    c = add("fall", .5, loop=True, mask="full")
    for i in range(9):
        u = i / 8
        c.key(round(u * .5, 4), "l", dict(chest=(-8, 0, wave(u, 2)), head=(10, 0, 0), arm_r=(wave(u, 9, 0, 20), 0, wave(u, 10, .25, 96)), fore_r=(24, 0, 0),
              arm_l=(wave(u, 9, .5, 20), 0, wave(u, -10, .3, -96)), fore_l=(24, 0, 0), thigh_r=(wave(u, 10, 0, 24), 0, 6), shin_r=(-48, 0, 0),
              thigh_l=(wave(u, 10, .5, 4), 0, -6), shin_l=(-36, 0, 0)))
    c = add("land", .28, mask="auto").key(0, _pose=P(.5, -.5, body_p=(0, -1, 0), chest=(-10, 0, 0), head=(4, 0, 0), **both("arm", 24, 0, 66), **both("fore", 30)))
    c.key(.08, "o", P(.5, -.5, body_p=(0, -3.4, 0), chest=(-24, 0, 0), head=(18, 0, 0), **both("arm", -12, 0, 34), **both("fore", 48)))
    c.key(.28, "s", P(1, -1, body_p=(0, -.3, 0), chest=(-2, 0, 0), head=(1, 0, 0), **GUARD)).event(0, "land")

    c = add("dodge", .42, mask="full").key(0, _pose=dict(P(0, 0, body=(0, 0, 0), body_p=(0, -2, 0), chest=(-20, 0, 0), head=(-10, 0, 0)), **both("arm", 50, 0, 10), **both("fore", 90)))
    tuck = dict(chest=(-52, 0, 0), head=(-34, 0, 0), **both("arm", 62, 0, 4), **both("fore", 108), **both("thigh", 118, 0, 6), **both("shin", -128))
    c.key(.09, "l", tuck, body=(-85, 0, 0), body_p=(0, -4.6, 0)).key(.2, "l", body=(-215, 0, 0), body_p=(0, -6.2, 0)).key(.3, "l", body=(-320, 0, 0), body_p=(0, -5, 0))
    c.key(.42, "o", P(1.5, -1.5, body=(0, 0, 0), body_p=(0, -1, 0), chest=(-10, 0, 0), head=(6, 0, 0), **GUARD), body=(-360, 0, 0)).event(0, "dodge")

    c = add("hurt", .34).key(0, _pose=P(body_p=(0, -.4, 0), chest=(6, 10, 0), head=(12, 8, 0), **GUARD), **SHUT)
    c.key(.07, "o", P(2.5, -1, body_p=(0, -1, 1.4), chest=(20, 22, 6), head=(-16, -10, 8), **both("arm", 26, 0, 48), **both("fore", 70)))
    c.key(.22, "s", lids_s=(1, 1, 1)).key(.34, "s", P(body_p=(0, -.4, 0), chest=(-4, 0, 0), head=(2, 0, 0), **GUARD), **OPEN).event(0, "hurt")
    c = add("knocked", .7, mask="full").key(0, _pose=P(body=(0, 0, 0), body_p=(0, 0, 0), chest=(20, 0, 0), head=(-20, 0, 0), **GUARD), **SHUT)
    c.key(.16, "o", dict(body=(42, 0, 0), body_p=(0, 1.5, 0), chest=(-20, 0, 0), head=(-26, 0, 0), **both("arm", 100, 0, 20), **both("fore", 20), **both("thigh", 62, 0, 8), **both("shin", -40)))
    c.key(.38, "i", body=(88, 0, 0), body_p=(0, -9.6, 0), chest=(0, 0, 0), head=(-8, 0, 0), **both("arm", 90, 0, 80), **both("thigh", 34, 0, 10))
    c.key(.48, "o", body_p=(0, -8.6, 0), **both("thigh", 48, 0, 10)).key(.7, "s", body_p=(0, -9.6, 0), **both("arm", 20, 0, 80), **both("thigh", 8, 0, 10), **both("shin", -14)).event(.38, "thud")
    down = dict(c.pose)
    c = add("get_up", .6, mask="full").key(0, _pose=down).key(.26, "s", dict(P(4, -3, body=(0, 0, 0), body_p=(0, -4.4, 1)), chest=(-34, 0, 0), head=(8, 0, 0), **both("arm", 30, 0, 22), **both("fore", 40)), **OPEN)
    c.key(.6, "s", P(1, -1, body=(0, 0, 0), body_p=(0, -.3, 0), chest=(-2, 0, 0), head=(1, 0, 0), **GUARD))
    c = add("defeated", 1.3, mask="full").key(0, _pose=P(body=(0, 0, 0), body_p=(0, -.4, 0), chest=(12, 0, 0), head=(-12, 0, 0), **GUARD), **SHUT)
    c.key(.4, "s", dict(body_p=(0, -4.4, 0), chest=(-22, 0, 0), head=(-26, 0, 0), **both("arm", 4, 0, 6), **both("fore", 14), **both("thigh", 6, 0, 4), **both("shin", -96)))
    c.key(.62, "s", chest=(-16, 0, 4), head=(-20, 0, 8)).key(1.0, "i", body=(-86, 8, 0), body_p=(0, -9.4, -3), chest=(0, 0, 0), head=(6, 24, 0), **both("arm", 120, 0, 40), **both("thigh", 2, 0, 5), **both("shin", -8))
    c.key(1.1, "o", body_p=(0, -9, -3)).key(1.3, "s", body_p=(0, -9.4, -3)).event(.4, "thud").event(1.0, "thud")

    # ---- climb, swim, glide ----
    c = add("climb", .8, loop=True, mask="full", stride=.9)
    s_ = add("swim", 1.0, loop=True, mask="full", stride=2.2)
    g = add("glide", 1.6, loop=True, mask="full")
    t_ = add("tread", 1.4, loop=True, mask="full")
    for i in range(17):
        u = i / 16
        c.key(round(u * .8, 4), "l", dict(body_p=(wave(u, .7, .25), wave(u, .4, 0, 0, 2), 0), chest=(2, wave(u, 8, 0), 0), head=(14, 0, 0),
              arm_r=(wave(u, 32, 0, 132), 0, 8), fore_r=(wave(u, -26, 0, 34), 0, 0), arm_l=(wave(u, 32, .5, 132), 0, -8), fore_l=(wave(u, -26, .5, 34), 0, 0),
              thigh_r=(wave(u, 28, .5, 52), 0, 14), shin_r=(wave(u, -26, .5, -66), 0, 0), thigh_l=(wave(u, 28, 0, 52), 0, -14), shin_l=(wave(u, -26, 0, -66), 0, 0)))
        # front crawl: face down, an arm reaches ahead (170), pulls down (90) and back to the hip (0), and comes over the top with a bent elbow
        s_.key(round(u, 4), "l", dict(body=(-68, 0, wave(u, 6)), body_p=(0, wave(u, .5, 0, 0, 2), 0), chest=(4, wave(u, 12, 0), 0), head=(46, wave(u, -8, 0), 0),
               arm_r=(170 - 360 * u, 0, 14), fore_r=(wave(-u, 24, .9, 28), 0, 0), arm_l=(-10 - 360 * u, 0, -14), fore_l=(wave(-u, 24, .4, 28), 0, 0),
               thigh_r=(wave(u, 24, 0, 0, 3), 0, 3), shin_r=(wave(u, 14, .75, -18, 3), 0, 0), thigh_l=(wave(u, 24, .5, 0, 3), 0, -3), shin_l=(wave(u, 14, .25, -18, 3), 0, 0)))
        g.key(round(u * 1.6, 4), "l", dict(body=(-26, 0, wave(u, 2)), chest=(6, 0, 0), head=(24, 0, 0), **both("arm", 172, 0, 16), **both("fore", 8),
              thigh_r=(wave(u, 5, 0, -8), 0, 4), shin_r=(wave(u, 6, .1, -26), 0, 0), thigh_l=(wave(u, 5, .4, -2), 0, -4), shin_l=(wave(u, 6, .5, -34), 0, 0)))
        t_.key(round(u * 1.4, 4), "l", dict(body=(-10, 0, 0), body_p=(0, wave(u, .7), 0), head=(12, 0, 0), arm_r=(wave(u, 16, 0, 50), wave(u, 26, .25), 40), fore_r=(24, 0, 0),
               arm_l=(wave(u, 16, 0, 50), wave(u, -26, .25), -40), fore_l=(24, 0, 0), thigh_r=(wave(u, 24, 0, 24), 0, 8), shin_r=(-44, 0, 0), thigh_l=(wave(u, 24, .5, 24), 0, -8), shin_l=(-44, 0, 0)))
    c.event(.0, "grab").event(.4, "grab")
    s_.event(.2, "stroke").event(.7, "stroke")

    # ---- riding: the root sits on the saddle ----
    reins = dict(arm_r=(34, 0, 10), fore_r=(58, 0, 0), arm_l=(38, 0, -6), fore_l=(48, 0, 10), hand_r=(0, 0, 0), hand_l=(0, 0, 0))
    for name, length, bob, lean, lag in ("ride_idle", 2.4, .15, 0, 1.5), ("ride_walk", .8, .35, -3, 3), ("ride_run", .34, .95, -16, 5), ("ride_charge", .3, .8, -30, 4), ("ride_air", .8, .3, -8, 3):
        c = add(name, length, loop=True, mask="full")
        for i in range(13):
            u = i / 12
            p = dict(SEAT, hips=(lean * .45, 0, 0), chest=(wave(u, lag, .1, lean * .55), 0, 0), head=(wave(u, -lag, 0, -lean * .8 + 2), 0, 0))
            p["hips_p"] = (0, wave(u, bob, 0, -8.6 + bob), 0)
            p |= {k: (v[0] + (wave(u, lag, .3) if k[0] in "af" else 0), v[1], v[2]) for k, v in reins.items()}
            if name == "ride_charge":        # any one-handed weapon levelled like a lance
                p |= dict(arm_r=(wave(u, 2, .2, 18), 0, 16), fore_r=(68, 0, 0), hand_r=(-76, 0, 0), arm_l=(52, 20, -8), fore_l=(20, 0, 62))
            if name == "ride_air":
                p |= both("arm", 60, 0, 22)
            c.key(round(u * length, 4), "l", p)
    # Up a cliff the whole animal stands on end, so the rider lies along its neck to stay upright.
    for name, length, sway in ("ride_climb", .44, 3), ("ride_cling", 2.4, 1):
        c = add(name, length, loop=True, mask="full")
        for i in range(13):
            u = i / 12
            c.key(round(u * length, 4), "l", dict(SEAT, hips=(-34 + wave(u, sway * .6), 0, wave(u, sway)), hips_p=(0, wave(u, .3, 0, -8.4), 0), chest=(-20 + wave(u, sway, .1), 0, wave(u, -sway, .1)), head=(-4 if name == "ride_climb" else 8, wave(u, 0 if name == "ride_climb" else 14), 0),
                arm_r=(74 + wave(u, sway), 0, 4), fore_r=(34, 0, 0), arm_l=(66 - wave(u, sway), 0, -4), fore_l=(44, 0, 0), hand_r=(-20, 0, 0), hand_l=(0, 0, 0)))
    c = add("couch", .3, loop=True, mask="upper")      # the same hold, as an action over any riding clip
    for i in range(7):
        u = i / 6
        c.key(round(u * .3, 4), "l", dict(chest=(wave(u, 2, .1, -16), -8, 0), head=(wave(u, -2, 0, 18), 8, 0), arm_r=(wave(u, 2, .2, 18), 0, 16), fore_r=(68, 0, 0), hand_r=(-76, 0, 0), arm_l=(52, 20, -8), fore_l=(20, 0, 62), hand_l=(0, 0, 0)))
    c = add("mount_up", .4, mask="full").key(0, _pose=P(body_p=(0, -2, 0), chest=(-14, 0, 0), head=(8, 0, 0), **both("arm", 80, 0, 10), **both("fore", 20)))
    c.key(.2, "o", dict(body_p=(0, 4, 0), hips=(-20, 0, 0), chest=(-20, 0, 0), thigh_r=(20, 0, 78), shin_r=(-40, 0, 0), thigh_l=(-14, 0, -8), shin_l=(-14, 0, 0)))
    c.key(.4, "i", dict(SEAT, body_p=(0, 0, 0), hips=(0, 0, 0), chest=(-10, 0, 0), head=(4, 0, 0), **reins)).event(0, "jump").event(.4, "mount")
    c = add("leap_off", .62, mask="full").key(0, _pose=dict(SEAT, body=(0, 0, 0), hips_p=(0, -9.6, 0), chest=(-26, 0, 0), head=(12, 0, 0), **both("arm", -20, 0, 20), **both("fore", 40)))
    c.key(.12, "o", hips_p=(0, 0, 0), body=(20, 0, 0), chest=(14, 0, 0), head=(-8, 0, 0), **both("arm", 120, 0, 30), **both("thigh", 10, 0, 10), **both("shin", -30))
    c.key(.24, "i", tuck, body=(-90, 0, 0)).key(.44, "l", body=(-330, 0, 0))
    c.key(.62, "o", dict(body=(-360, 0, 0), chest=(22, 0, 0), head=(6, 0, 0), hand_r=(10, 0, 0), arm_r=(188, 0, 14), fore_r=(34, 0, 0), arm_l=(176, 0, -14), fore_l=(40, 0, 0), thigh_r=(-22, 0, 8), shin_r=(-60, 0, 0), thigh_l=(38, 0, -8), shin_l=(-70, 0, 0)))
    c.event(0, "jump").event(.24, "swing")
    air = {k: v for k, v in c.pose.items() if k != "body"}
    c = add("leap_land", .62, mask="full", active=.06, recover=.22).key(0, _pose=air)
    smash = P(4, -5, body_p=(0, -4.6, 0), chest=(-46, 14, 0), head=(22, -8, 0), arm_r=(52, 10, 6), fore_r=(16, 0, 0), hand_r=(-58, 0, 0), arm_l=(30, 0, -50), fore_l=(30, 0, 0))
    c.key(.06, "i", smash).key(.22, "s", body_p=(0, -4.9, 0)).key(.62, "s", P(1.5, -1.5, body_p=(0, -.5, 0), chest=(-4, 0, 0), head=(3, 0, 0), **GUARD)).event(.06, "hit").event(.06, "land")

    # ---- small actions ----
    c = add("whistle", .7).key(0, _pose=P(body_p=(0, -.3, 0), chest=(-2, 0, 0), head=(1, 0, 0), **GUARD))
    c.key(.16, "s", chest=(6, 0, 0), head=(4, 0, 0), arm_l=(74, -30, -6), fore_l=(112, 0, 26)).key(.28, "o", chest=(-8, 0, 0), head=(12, 0, 0), **SHUT).key(.52, "s", head=(14, 0, 0)).key(.7, "s", chest=(-2, 0, 0), head=(1, 0, 0), arm_l=GUARD["arm_l"], fore_l=GUARD["fore_l"], **OPEN).event(.28, "whistle")
    c = add("drink", .9).key(0, _pose=P(body_p=(0, -.3, 0), chest=(-2, 0, 0), head=(1, 0, 0), **GUARD))
    c.key(.22, "s", chest=(4, 0, 0), arm_l=(70, -26, -4), fore_l=(98, 0, 22)).key(.4, "s", chest=(12, 0, 0), head=(22, 0, 0), arm_l=(92, -26, -4), **SHUT).key(.66, "s", head=(26, 0, 0)).key(.9, "s", chest=(-2, 0, 0), head=(1, 0, 0), arm_l=GUARD["arm_l"], fore_l=GUARD["fore_l"], **OPEN).event(.45, "drink")
    c = add("interact", .5).key(0, _pose=P(body_p=(0, -.3, 0), chest=(-2, 0, 0), head=(1, 0, 0), **GUARD))
    c.key(.18, "o", P(1.5, -1.5, body_p=(0, -1.4, 0), chest=(-18, 18, 0), head=(4, -14, 0), **dict(GUARD, arm_r=(78, 0, 4), fore_r=(12, 0, 0)))).key(.5, "s", P(1, -1, body_p=(0, -.3, 0), chest=(-2, 0, 0), head=(1, 0, 0), **GUARD)).event(.18, "use")
    c = add("offer", 2.4, loop=True, mask="full")
    for i in range(9):
        u = i / 8
        c.key(round(u * 2.4, 4), "l", P(4, -4, body_p=(0, wave(u, .12, 0, -3.8), 0), hips=(0, 0, 0), chest=(wave(u, 1.2, 0, -14), 6, 0), head=(10, -4, 0), arm_r=(wave(u, 1.5, .1, 70), 0, 2), fore_r=(16, 0, 0), hand_r=(28, 0, 0), arm_l=(20, 0, -10), fore_l=(50, 0, 20)))
    c = add("cheer", .9, mask="full").key(0, _pose=P(0, 0, body_p=(0, -2.4, 0), chest=(-12, 0, 0), head=(4, 0, 0), **GUARD))
    c.key(.2, "o", dict(body_p=(0, 6, 0), chest=(8, 0, 0), head=(12, 0, 0), arm_r=(176, 0, 18), fore_r=(10, 0, 0), arm_l=(150, 0, -44), fore_l=(30, 0, 0), thigh_r=(28, 0, 6), shin_r=(-80, 0, 0), thigh_l=(-10, 0, -6), shin_l=(-50, 0, 0)))
    c.key(.42, "i", P(0, 0, body_p=(0, -1.8, 0), chest=(-4, 0, 0), arm_r=(168, 0, 18), arm_l=(20, 0, -30), fore_l=(80, 0, 0))).key(.62, "s", P(1, -1, body_p=(0, -.3, 0), chest=(4, 0, 0), arm_r=(176, 0, 14))).key(.9, "s", P(1, -1, body_p=(0, -.3, 0), chest=(-2, 0, 0), head=(1, 0, 0), **GUARD)).event(0, "jump").event(.42, "land")

    fight(m, add, P)
    for c in out:
        if c.name in ("dodge", "backspring", "knocked", "get_up", "defeated"):
            m.keep_above_ground(c, rolling=c.name == "dodge", lying=1.0 if c.name == "defeated" else None)
        m.land_blow(c, HEAVY.get(c.name, ()), STRIKES, ["arm_r"])
    # Without a direction the hero dodges backwards, still facing the enemy: the same roll, the other way round.
    roll = next(c for c in out if c.name == "dodge")
    back = add("dodge_back", roll.length, mask="full").event(0, "dodge")
    for t, e, p in reversed(roll.keys):
        x, y, z = p["body"]
        back.keys.append((round(roll.length - t, 4), e, dict(p, body=(x + 360, y, z))))
    return out


def fight(m, add, P):
    def swing(name, length, active, recover, *keys, hit=None, mask="auto", ev="swing", loop=False):
        c = add(name, length, active=active, recover=recover, mask=mask, loop=loop)
        for t, e, p in keys:
            c.key(t, e, p)
        c.event(max(0, active - .04), ev).event(hit if hit is not None else round((active + recover) / 2, 3), "hit")
        return c

    end = P(1.5, -1.5, body_p=(0, -.5, 0), hips=(0, -8, 0), chest=(-4, -4, 0), head=(3, 12, 0), **GUARD)
    shield = dict(arm_l=(38, 10, -16), fore_l=(40, 0, 40), hand_l=(0, 0, 0))

    # Warden: heavy. Long wind-up, the hips lead, the head of the mace arrives last.
    swing("mace_1", .74, .3, .42,
          (0, "s", end),
          (.2, "o", P(4.5, -2, body_p=(0, -1.2, .8), hips=(0, -26, 0), chest=(4, -44, 0), head=(2, 58, 0), arm_r=(82, -62, 0), fore_r=(72, 0, 0), hand_r=(24, 0, 0), **shield)),
          (.3, "s", P(4.5, -2.4, body_p=(0, -1.4, .4), hips=(0, -18, 0), chest=(0, -40, 0), head=(2, 50, 0), arm_r=(86, -66, 0), fore_r=(62, 0, 0), hand_r=(34, 0, 0), **shield)),
          (.36, "i", P(3, -4.6, body_p=(0, -1.6, -1), hips=(0, 14, 0), chest=(-12, 18, 0), head=(4, -22, 0), arm_r=(82, 6, 0), fore_r=(8, 0, 0), hand_r=(-46, 0, 0), arm_l=(-10, 0, -34), fore_l=(50, 0, 0), hand_l=(0, 0, 0))),
          (.42, "l", P(3, -4.8, body_p=(0, -1.8, -1.2), hips=(0, 24, 0), chest=(-14, 48, 0), head=(4, -52, 0), arm_r=(74, 52, 0), fore_r=(14, 0, 0), hand_r=(-70, 0, 0), arm_l=(-24, 0, -40), fore_l=(50, 0, 0), hand_l=(0, 0, 0))),
          (.52, "o", P(3, -4.8, body_p=(0, -1.8, -1.2), hips=(0, 26, 0), chest=(-14, 54, 0), head=(4, -56, 0), arm_r=(68, 60, 0), fore_r=(30, 0, 0), hand_r=(-60, 0, 0), arm_l=(-22, 0, -38), fore_l=(50, 0, 0), hand_l=(0, 0, 0))),
          (.74, "s", end))
    swing("mace_2", .72, .27, .39,
          (0, "s", P(3, -4.8, body_p=(0, -1.6, -1), hips=(0, 24, 0), chest=(-12, 48, 0), head=(4, -52, 0), arm_r=(70, 54, 0), fore_r=(26, 0, 0), hand_r=(-60, 0, 0), arm_l=(-22, 0, -38), fore_l=(50, 0, 0), hand_l=(0, 0, 0))),
          (.17, "o", P(3, -4, body_p=(0, -1.2, -.4), hips=(0, 28, 0), chest=(-4, 56, 0), head=(2, -62, 0), arm_r=(88, 72, 0), fore_r=(64, 0, 0), hand_r=(16, 0, 0), arm_l=(-10, 0, -20), fore_l=(60, 0, 0), hand_l=(0, 0, 0))),
          (.27, "s", P(3, -4, body_p=(0, -1.3, -.4), hips=(0, 24, 0), chest=(-4, 54, 0), head=(2, -58, 0), arm_r=(90, 74, 0), fore_r=(54, 0, 0), hand_r=(24, 0, 0), **shield)),
          (.33, "i", P(-2, 3, body_p=(0, -.9, -1), hips=(0, -10, 0), chest=(-12, -8, 0), head=(4, 16, 0), arm_r=(84, -8, 0), fore_r=(6, 0, 0), hand_r=(-50, 0, 0), **shield)),
          (.39, "l", P(-3, 3.5, body_p=(0, -1.7, -1), hips=(0, -26, 0), chest=(-8, -40, 0), head=(4, 56, 0), arm_r=(80, -64, 0), fore_r=(10, 0, 0), hand_r=(-66, 0, 0), **shield)),
          (.5, "o", P(-3, 3.5, body_p=(0, -1.6, -.8), hips=(0, -28, 0), chest=(-6, -46, 0), head=(4, 62, 0), arm_r=(72, -74, 0), fore_r=(26, 0, 0), hand_r=(-50, 0, 0), **shield)),
          (.72, "s", end))
    swing("mace_3", 1.0, .44, .54,
          (0, "s", P(-3, 3.5, body_p=(0, -1.6, -.8), hips=(0, -26, 0), chest=(-6, -40, 0), head=(4, 56, 0), arm_r=(72, -66, 0), fore_r=(26, 0, 0), hand_r=(-50, 0, 0), **shield)),
          (.28, "o", P(4, -1, body_p=(0, .2, 1.2), hips=(0, -10, 0), chest=(22, -14, 0), head=(-6, 20, 0), arm_r=(186, 0, 8), fore_r=(48, 0, 0), hand_r=(20, 0, 0), arm_l=(168, 0, 6), fore_l=(62, 0, 0), hand_l=(0, 0, 0))),
          (.44, "s", P(4, -2, body_p=(0, .4, 1.4), hips=(0, -10, 0), chest=(27, -14, 0), head=(-8, 20, 0), arm_r=(194, 0, 8), fore_r=(56, 0, 0), hand_r=(26, 0, 0), arm_l=(176, 0, 6), fore_l=(66, 0, 0), hand_l=(0, 0, 0))),
          (.5, "i", P(4.5, -6, body_p=(0, -4, -1.6), hips=(-10, 0, 0), chest=(-40, 6, 0), head=(26, -4, 0), arm_r=(58, 8, 4), fore_r=(10, 0, 0), hand_r=(-48, 0, 0), arm_l=(44, 0, -14), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (.56, "o", P(4.5, -6, body_p=(0, -4.6, -1.7), hips=(-12, 0, 0), chest=(-46, 6, 0), head=(28, -4, 0), arm_r=(52, 8, 4), fore_r=(12, 0, 0), hand_r=(-44, 0, 0), arm_l=(20, 0, -34), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (.7, "s", P(4.5, -6, body_p=(0, -4.3, -1.6), hips=(-12, 0, 0), chest=(-42, 6, 0), head=(26, -4, 0), arm_r=(50, 8, 4), fore_r=(16, 0, 0), hand_r=(-44, 0, 0), arm_l=(20, 0, -34), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (1.0, "s", end), hit=.5)
    # The sword is quicker and stays in front: a flat cut each way, then a thrust from behind the shield.
    swing("sword_1", .6, .2, .3,
          (0, "s", end),
          (.2, "o", P(4, -2, body_p=(0, -1, .6), hips=(0, -20, 0), chest=(2, -34, 0), head=(2, 48, 0), arm_r=(98, -56, 0), fore_r=(58, 0, 0), hand_r=(10, 0, 0), **shield)),
          (.26, "i", P(3.6, -4, body_p=(0, -1.4, -1), hips=(0, 10, 0), chest=(-10, 12, 0), head=(4, -18, 0), arm_r=(88, 0, 0), fore_r=(4, 0, 0), hand_r=(-70, 0, 0), arm_l=(6, 0, -30), fore_l=(60, 0, 0), hand_l=(0, 0, 0))),
          (.31, "l", P(3.6, -4.2, body_p=(0, -1.5, -1), hips=(0, 18, 0), chest=(-12, 36, 0), head=(4, -46, 0), arm_r=(80, 50, 0), fore_r=(10, 0, 0), hand_r=(-80, 0, 0), arm_l=(-6, 0, -34), fore_l=(60, 0, 0), hand_l=(0, 0, 0))),
          (.6, "s", end))
    swing("sword_2", .58, .19, .29,
          (0, "s", P(3.6, -4.2, body_p=(0, -1.4, -.8), hips=(0, 16, 0), chest=(-10, 34, 0), head=(4, -44, 0), arm_r=(80, 50, 0), fore_r=(24, 0, 0), hand_r=(-60, 0, 0), arm_l=(-6, 0, -34), fore_l=(60, 0, 0), hand_l=(0, 0, 0))),
          (.19, "o", P(3, -3.6, body_p=(0, -1, -.2), hips=(0, 22, 0), chest=(0, 44, 0), head=(2, -52, 0), arm_r=(104, 70, 0), fore_r=(56, 0, 0), hand_r=(0, 0, 0), **shield)),
          (.25, "i", P(-2, 3, body_p=(0, -.8, -1), hips=(0, -8, 0), chest=(-8, -8, 0), head=(4, 14, 0), arm_r=(94, -10, 0), fore_r=(4, 0, 0), hand_r=(-70, 0, 0), **shield)),
          (.3, "l", P(-3, 3.4, body_p=(0, -1.2, -1), hips=(0, -20, 0), chest=(-6, -34, 0), head=(4, 48, 0), arm_r=(100, -60, 0), fore_r=(8, 0, 0), hand_r=(-76, 0, 0), **shield)),
          (.58, "s", end))
    swing("sword_3", .78, .32, .42,
          (0, "s", end),
          (.32, "o", P(4, -1.4, body_p=(0, -2.2, 1.6), hips=(0, -24, 0), chest=(-2, -40, 0), head=(4, 58, 0), arm_r=(20, -20, 10), fore_r=(96, 0, 0), hand_r=(-110, 0, 0), arm_l=(74, 0, -6), fore_l=(30, 0, 50), hand_l=(0, 0, 0))),
          (.38, "i", P(4.5, -6, body_p=(0, -3, -2), hips=(-6, 20, 0), chest=(-24, 34, 0), head=(16, -46, 0), arm_r=(98, 20, 0), fore_r=(2, 0, 0), hand_r=(-88, 0, 0), arm_l=(-20, 0, -40), fore_l=(50, 0, 0), hand_l=(0, 0, 0))),
          (.5, "o", P(4.5, -6, body_p=(0, -3.1, -2.1), hips=(-6, 22, 0), chest=(-26, 36, 0), head=(17, -48, 0), arm_r=(97, 22, 0), fore_r=(4, 0, 0), hand_r=(-88, 0, 0), arm_l=(-20, 0, -40), fore_l=(50, 0, 0), hand_l=(0, 0, 0))),
          (.78, "s", end))
    brace = dict(body_p=(0, -2.4, .6), hips=(-4, -14, 0), chest=(-12, -10, 0), head=(12, 24, 0), arm_l=(72, -4, -4), fore_l=(14, 0, 76), hand_l=(0, 0, 0), arm_r=(-24, 0, 26), fore_r=(76, 0, 0), hand_r=(0, 0, 0))
    c = add("brace", 1.2, loop=True)
    for i in range(7):
        u = i / 6
        c.key(round(u * 1.2, 4), "l", P(5, -3.5, **dict(brace, body_p=(0, wave(u, .12, 0, -2.4), .6))))
    c = add("brace_hit", .3).key(0, _pose=P(5, -3.5, **brace))
    c.key(.05, "o", P(5.5, -3, **dict(brace, body_p=(0, -3, 2.4), chest=(4, -10, 0), head=(-2, 24, 0), arm_l=(56, -4, -4)))).key(.3, "s", P(5, -3.5, **brace)).event(0, "block")
    c = swing("whirl", 1.0, .26, .74,
              (0, "s", end),
              (.18, "o", P(3, -3, body=(0, 0, 0), body_p=(0, -2.6, 0), chest=(-10, -50, 0), head=(4, 44, 0), arm_r=(84, -50, 0), fore_r=(30, 0, 0), hand_r=(-30, 0, 0), **shield)),
              (.26, "s", P(3, -3, body=(0, -20, 0), body_p=(0, -2.8, 0), chest=(-10, -50, 0), head=(4, 30, 0), arm_r=(84, -40, 0), fore_r=(12, 0, 0), hand_r=(-60, 0, 0), arm_l=(80, 60, 0), fore_l=(20, 0, 0), hand_l=(0, 0, 0))),
              (.36, "i", P(2, -2, body=(0, 100, 0), body_p=(0, -1.4, 0), chest=(-6, 10, 0), head=(4, 20, 0), arm_r=(88, -60, 0), fore_r=(4, 0, 0), hand_r=(-78, 0, 0), arm_l=(80, 60, 0), fore_l=(20, 0, 0), hand_l=(0, 0, 0))),
              (.74, "l", P(2, -2, body=(0, 690, 0), body_p=(0, -1.6, 0), chest=(-6, 14, 0), head=(4, 20, 0), arm_r=(86, -60, 0), fore_r=(4, 0, 0), hand_r=(-78, 0, 0), arm_l=(80, 60, 0), fore_l=(20, 0, 0), hand_l=(0, 0, 0))),
              (.84, "o", P(5, -4, body=(0, 720, 0), body_p=(0, -2.6, 0), chest=(-10, 40, 0), head=(4, -30, 0), arm_r=(72, 30, 0), fore_r=(20, 0, 0), hand_r=(-60, 0, 0), **shield)),
              (1.0, "s", end | dict(body=(0, 720, 0))), hit=.38, mask="full")
    c.event(.52, "swing").event(.6, "hit")
    swing("quake", 1.15, .55, .66,
          (0, "s", end),
          (.18, "o", P(1, -1, body_p=(0, -3.6, 0), hips=(0, 0, 0), chest=(-26, 0, 0), head=(16, 0, 0), arm_r=(-20, 0, 24), fore_r=(60, 0, 0), hand_r=(0, 0, 0), arm_l=(-20, 0, -24), fore_l=(60, 0, 0), hand_l=(0, 0, 0))),
          (.38, "o", dict(body_p=(0, 11, 0), chest=(24, 0, 0), head=(-4, 0, 0), arm_r=(196, 0, 4), fore_r=(40, 0, 0), hand_r=(16, 0, 0), arm_l=(180, 0, 4), fore_l=(48, 0, 0), thigh_r=(20, 0, 8), shin_r=(-90, 0, 0), thigh_l=(20, 0, -8), shin_l=(-90, 0, 0))),
          (.55, "i", P(5, -5, body_p=(0, -4.8, 0), chest=(-48, 0, 0), head=(32, 0, 0), arm_r=(54, 6, 2), fore_r=(8, 0, 0), hand_r=(-46, 0, 0), arm_l=(40, -14, -6), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (.62, "o", P(5, -5, body_p=(0, -5.3, 0), chest=(-52, 0, 0), head=(34, 0, 0))),
          (.82, "s", P(5, -5, body_p=(0, -5, 0), chest=(-48, 0, 0), head=(30, 0, 0))),
          (1.15, "s", end), hit=.55, mask="full")
    c = add("rally", .95, active=.34, recover=.5).key(0, _pose=end)
    c.key(.2, "o", P(2, -2, body_p=(0, -2, 0), hips=(0, 0, 0), chest=(-16, 0, 0), head=(4, 0, 0), arm_r=(40, 0, 10), fore_r=(100, 0, 0), arm_l=(50, 0, -8), fore_l=(80, 0, 40)))
    c.key(.36, "e", P(2, -2, body_p=(0, .4, 0), chest=(14, 0, 0), head=(16, 0, 0), arm_r=(178, 0, 12), fore_r=(6, 0, 0), hand_r=(-86, 0, 0), arm_l=(60, 0, -60), fore_l=(30, 0, 20))).key(.66, "s", chest=(12, 0, 0)).key(.95, "s", end).event(.34, "shout").event(.34, "hit")

    # Fletcher: side-on, bow arm at the target. The right hand draws to the cheek.
    side = dict(hips=(0, -34, 0), chest=(0, -40, 0), head=(0, 72, 0), arm_l=(90, 72, 0), fore_l=(2, 0, 0), hand_l=(0, 0, 0), hand_r=(0, 0, 0))
    nock = dict(side, arm_r=(84, 34, 0), fore_r=(22, 0, -34))
    full = dict(side, arm_r=(92, -44, 0), fore_r=(0, 0, -128), chest=(3, -44, 0), head=(-2, 76, 0))
    loose = dict(full, arm_r=(84, -84, 0), fore_r=(20, 0, -70), chest=(6, -52, 0), head=(-2, 84, 0))

    def shot(name, length, active, recover, *extra, **tw):
        lean = tw.get("lean", 0)
        t = lambda p, **k: P(3.4, -3.4, body_p=(0, tw.get("low", -.8), 0), body=(lean, 0, 0), **dict(p, **k))
        c = add(name, length, active=active, recover=recover)
        c.key(0, "s", P(1.5, -1.5, body=(0, 0, 0), **{k: v for k, v in end.items() if not k.startswith(("thigh", "shin", "foot"))}))
        c.key(active * .35, "o", t(nock)).key(active * .8, "s", t(full)).key(active, "s", t(full)).key(active + .04, "o", t(loose))
        c.key(recover + .06, "s", t(loose)).key(length, "s", P(1.5, -1.5, body=(0, 0, 0), **{k: v for k, v in end.items() if not k.startswith(("thigh", "shin", "foot"))}))
        c.event(round(active * .35, 3), "draw").event(active, "loose").event(active, "hit")
        return c
    shot("bow_shot", .62, .3, .38)
    shot("pinning_shot", .9, .52, .62, low=-2.8)
    shot("split_volley", .8, .4, .5, lean=8)
    c = add("bow_aim", 1.6, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * 1.6, 4), "l", P(3.4, -3.4, **dict(full, body_p=(0, wave(u, .1, 0, -.8), 0), chest=(3 + wave(u, .5), -44, 0))))
    # The crossbow is held out in the right hand and kicks. The left hand works the string between shots.
    def bolt(name, length, active, recover, turn, both_hands, kick, low):
        aim = dict(hips=(0, turn * .4, 0), chest=(-2, turn, 0), head=(0, -turn * 1.4, 0), arm_r=(92, -turn * 1.4, 0), fore_r=(0, 0, 0), hand_r=(0, 0, 0))
        away = dict(arm_l=(70, 40, 0), fore_l=(50, 0, 0), hand_l=(0, 0, 0)) if both_hands else dict(arm_l=(-16, 0, -26), fore_l=(70, 0, 0), hand_l=(0, 0, 0))
        jolt = dict(aim, chest=(8 * kick, turn, 0), arm_r=(92 + 20 * kick, -turn * 1.4, 0), fore_r=(26 * kick, 0, 0))
        stand = lambda p, z=0: P(3, -3, body_p=(0, -low, z), **p, **away)
        c = add(name, length, active=active, recover=recover)
        c.key(0, "s", end).key(active * .7, "o", stand(aim)).key(active, "s", stand(aim)).key(active + .05, "o", stand(jolt, .8 * kick)).key(recover + .05, "s", stand(aim))
        load = dict(aim, arm_r=(58, -10, 0), fore_r=(66, 0, 0), arm_l=(62, 34, 0), fore_l=(74, 0, 0), hand_l=(0, 0, 0), head=(-14, 6, 0), chest=(-4, 0, 0))
        c.key(recover + (length - recover) * .5, "s", P(2, -2, body_p=(0, -.8, 0), **load)).key(length, "s", end)
        c.event(active, "loose").event(active, "hit")
    bolt("crossbow_1", .56, .2, .27, 14, False, .7, .8)
    bolt("crossbow_2", .56, .2, .27, -10, False, .7, 1.4)
    bolt("crossbow_3", .8, .32, .42, 4, True, 1.3, 2.6)
    c = add("hawkeye", .8, active=.4, recover=.5).key(0, _pose=end).key(.3, "o", P(1.5, -1.5, chest=(4, 0, 0), head=(-4, 0, 0), arm_r=(66, 30, 4), fore_r=(104, 0, -14), **SHUT)).key(.42, "e", P(1.5, -1.5, chest=(-6, 0, 0), head=(4, 0, 0), arm_r=(80, -20, 10), fore_r=(60, 0, 0), **OPEN)).key(.8, "s", end).event(.4, "shout").event(.4, "hit")
    c = add("backspring", .6, mask="full", active=.12, recover=.44).key(0, _pose=P(0, 0, body=(0, 0, 0), body_p=(0, -3, 0), chest=(-20, 0, 0), head=(12, 0, 0), **GUARD))
    c.key(.12, "o", dict(body=(40, 0, 0), body_p=(0, 5, 0), chest=(22, 0, 0), head=(-10, 0, 0), **both("arm", 170, 0, 20), **both("thigh", 20, 0, 4), **both("shin", -30)))
    c.key(.32, "l", dict(body=(230, 0, 0), body_p=(0, 7, 0), chest=(-20, 0, 0), **both("thigh", 84, 0, 4), **both("shin", -96), **both("arm", 90, 0, 24)))
    c.key(.46, "l", P(3, -3, body=(360, 0, 0), body_p=(0, -3, 0), chest=(-18, 0, 0), head=(12, 0, 0), **GUARD)).key(.6, "s", end | dict(body=(360, 0, 0))).event(0, "dodge").event(.46, "land")

    # Stormhand: the staff leads and the off hand throws.
    swing("staff_1", .58, .24, .32,
          (0, "s", end),
          (.18, "o", P(3.5, -2, body_p=(0, -.8, .8), hips=(0, -16, 0), chest=(8, -30, 0), head=(0, 42, 0), arm_r=(60, -40, 10), fore_r=(110, 0, 0), hand_r=(10, 0, 0), arm_l=(78, 10, 0), fore_l=(20, 0, 0), hand_l=(0, 0, 0))),
          (.28, "i", P(3.5, -4.5, body_p=(0, -1.4, -1), hips=(0, 10, 0), chest=(-14, 28, 0), head=(6, -36, 0), arm_r=(86, 0, 0), fore_r=(12, 0, 0), hand_r=(-56, 0, 0), arm_l=(-20, 0, -36), fore_l=(60, 0, 0), hand_l=(0, 0, 0))),
          (.38, "o", P(3.5, -4.5, body_p=(0, -1.4, -1), hips=(0, 12, 0), chest=(-14, 32, 0), head=(6, -40, 0), arm_r=(82, 6, 0), fore_r=(16, 0, 0), hand_r=(-60, 0, 0), arm_l=(-20, 0, -36), fore_l=(60, 0, 0), hand_l=(0, 0, 0))),
          (.58, "s", end), hit=.28, ev="cast")
    swing("staff_2", .6, .24, .32,
          (0, "s", end),
          (.18, "o", P(3.5, -2, body_p=(0, -.8, .6), hips=(0, 14, 0), chest=(6, 30, 0), head=(0, -40, 0), arm_l=(70, 50, 0), fore_l=(110, 0, 0), hand_l=(0, 0, 0), arm_r=(20, 0, 24), fore_r=(80, 0, 0), hand_r=(0, 0, 0))),
          (.28, "i", P(-3.6, 3, body_p=(0, -1.1, -1), hips=(0, -12, 0), chest=(-12, -34, 0), head=(6, 44, 0), arm_l=(90, 30, 0), fore_l=(4, 0, 0), hand_l=(40, 0, 0), arm_r=(6, 0, 34), fore_r=(80, 0, 0), hand_r=(0, 0, 0))),
          (.4, "o", P(-3.6, 3, body_p=(0, -1.1, -1), hips=(0, -12, 0), chest=(-12, -36, 0), head=(6, 46, 0), arm_l=(94, 32, 0), fore_l=(4, 0, 0), hand_l=(40, 0, 0), arm_r=(6, 0, 34), fore_r=(80, 0, 0), hand_r=(0, 0, 0))),
          (.6, "s", end), hit=.28, ev="cast")
    swing("arc", .8, .38, .5,
          (0, "s", end),
          (.28, "o", P(4.5, -2, body_p=(0, -1.6, 1), hips=(0, -20, 0), chest=(10, -44, 0), head=(0, 60, 0), arm_r=(100, -80, 0), fore_r=(70, 0, 0), hand_r=(0, 0, 0), arm_l=(84, 30, 0), fore_l=(10, 0, 0), hand_l=(30, 0, 0))),
          (.38, "s", P(4.5, -2, body_p=(0, -1.8, 1), hips=(0, -20, 0), chest=(12, -48, 0), head=(0, 62, 0), arm_r=(104, -84, 0), fore_r=(76, 0, 0))),
          (.46, "i", P(4, -5, body_p=(0, -2, -1.2), hips=(0, 16, 0), chest=(-16, 40, 0), head=(6, -50, 0), arm_r=(82, 20, 0), fore_r=(4, 0, 0), hand_r=(-78, 0, 0), arm_l=(-20, 0, -50), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (.58, "o", P(4, -5, body_p=(0, -2, -1.2), hips=(0, 18, 0), chest=(-16, 44, 0), head=(6, -54, 0), arm_r=(80, 24, 0))),
          (.8, "s", end), hit=.46, ev="cast")
    # The storm lantern is slung, not pointed: under, across, and up over the head.
    swing("lantern_1", .56, .22, .3,
          (0, "s", end),
          (.18, "o", P(3.5, -2, body_p=(0, -1.6, .8), hips=(0, -16, 0), chest=(-6, -28, 0), head=(4, 40, 0), arm_r=(-46, -6, 16), fore_r=(20, 0, 0), hand_r=(-20, 0, 0), arm_l=(60, 10, 0), fore_l=(40, 0, 0), hand_l=(0, 0, 0))),
          (.27, "i", P(3.5, -4.5, body_p=(0, -.8, -1), hips=(0, 10, 0), chest=(4, 22, 0), head=(4, -30, 0), arm_r=(108, 0, 0), fore_r=(16, 0, 0), hand_r=(-30, 0, 0), arm_l=(-30, 0, -36), fore_l=(40, 0, 0), hand_l=(0, 0, 0))),
          (.37, "o", P(3.5, -4.5, body_p=(0, -.6, -1), hips=(0, 12, 0), chest=(8, 24, 0), head=(4, -32, 0), arm_r=(128, 0, 0), fore_r=(20, 0, 0), hand_r=(-20, 0, 0), arm_l=(-30, 0, -36), fore_l=(40, 0, 0), hand_l=(0, 0, 0))),
          (.56, "s", end), hit=.27, ev="cast")
    swing("lantern_2", .56, .22, .3,
          (0, "s", end),
          (.18, "o", P(3, -3.4, body_p=(0, -1, .2), hips=(0, 20, 0), chest=(0, 42, 0), head=(2, -52, 0), arm_r=(84, 70, 0), fore_r=(60, 0, 0), hand_r=(0, 0, 0), arm_l=(-10, 0, -20), fore_l=(60, 0, 0), hand_l=(0, 0, 0))),
          (.27, "i", P(3, -3.6, body_p=(0, -1, -1), hips=(0, -10, 0), chest=(-6, -14, 0), head=(4, 22, 0), arm_r=(92, -14, 0), fore_r=(10, 0, 0), hand_r=(-30, 0, 0), arm_l=(20, 0, -40), fore_l=(50, 0, 0), hand_l=(0, 0, 0))),
          (.37, "o", P(3, -3.6, body_p=(0, -1, -1), hips=(0, -18, 0), chest=(-6, -32, 0), head=(4, 46, 0), arm_r=(90, -50, 0), fore_r=(14, 0, 0), hand_r=(-30, 0, 0), arm_l=(20, 0, -40), fore_l=(50, 0, 0), hand_l=(0, 0, 0))),
          (.56, "s", end), hit=.27, ev="cast")
    swing("lantern_3", .82, .36, .48,
          (0, "s", end),
          (.32, "o", P(2, -2, body_p=(0, .6, .8), hips=(0, -10, 0), chest=(20, -16, 0), head=(4, 24, 0), arm_r=(186, 0, 12), fore_r=(30, 0, 0), hand_r=(10, 0, 0), arm_l=(120, 0, -30), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (.44, "i", P(4, -5, body_p=(0, -2.2, -1.4), hips=(-4, 12, 0), chest=(-26, 20, 0), head=(16, -28, 0), arm_r=(94, 4, 0), fore_r=(6, 0, 0), hand_r=(-30, 0, 0), arm_l=(-20, 0, -50), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (.56, "o", P(4, -5, body_p=(0, -2.4, -1.4), hips=(-4, 14, 0), chest=(-28, 22, 0), head=(17, -30, 0), arm_r=(84, 6, 0), fore_r=(8, 0, 0), hand_r=(-34, 0, 0), arm_l=(-20, 0, -50), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (.82, "s", end), hit=.44, ev="cast")
    swing("downburst", 1.1, .56, .68,
          (0, "s", end),
          (.3, "o", P(2, -2, body_p=(0, .4, 0), hips=(0, 0, 0), chest=(18, 0, 0), head=(14, 0, 0), arm_r=(176, 0, 10), fore_r=(10, 0, 0), hand_r=(-88, 0, 0), arm_l=(168, 0, -24), fore_l=(20, 0, 0), hand_l=(0, 0, 0))),
          (.56, "s", P(2, -2, body_p=(0, .6, .4), hips=(0, 0, 0), chest=(24, 0, 0), head=(16, 0, 0), arm_r=(184, 0, 10), arm_l=(178, 0, -20))),
          (.62, "i", P(4, -4, body_p=(0, -3.4, 0), hips=(0, 0, 0), chest=(-34, 0, 0), head=(24, 0, 0), arm_r=(64, 0, 10), fore_r=(24, 0, 0), hand_r=(4, 0, 0), arm_l=(60, 0, -20), fore_l=(20, 0, 0), hand_l=(0, 0, 0))),
          (.8, "o", P(4, -4, body_p=(0, -3.6, 0), hips=(0, 0, 0), chest=(-36, 0, 0), head=(26, 0, 0))),
          (1.1, "s", end), hit=.62, ev="cast")
    c = add("mending_rain", 1.3, active=.5, recover=.9).key(0, _pose=end)
    raised = P(1, -1, body_p=(0, .3, 0), hips=(0, 0, 0), chest=(10, 0, 0), head=(18, 0, 0), arm_r=(150, 0, 20), fore_r=(24, 0, 0), hand_r=(-82, 0, 0), arm_l=(140, 0, -40), fore_l=(20, 0, 0), hand_l=(40, 0, 0))
    c.key(.36, "s", raised, **SHUT).key(.62, "s", chest=(13, -8, 0), arm_l=(150, 0, -30)).key(.9, "s", chest=(10, 8, 0), arm_l=(140, 0, -46)).key(1.3, "s", end, **OPEN).event(.2, "cast").event(.5, "hit")
    c = add("thunderstep", .4, mask="full", active=.12, recover=.2).key(0, _pose=end).key(.12, "o", P(4, -4, body_p=(0, -4.6, 0), hips=(0, 0, 0), chest=(-40, 0, 0), head=(20, 0, 0), **both("arm", -30, 0, 30), **both("fore", 40)))
    c.key(.2, "i", P(4, -5, body_p=(0, -3.6, 0), chest=(-20, 30, 0), head=(14, -26, 0), arm_r=(80, 0, 20), arm_l=(-30, 0, -40))).key(.4, "s", end).event(.12, "blink")

    # Slipknife: short wind-ups, both blades busy.
    def cut(name, length, active, recover, a, b, mirror=False):
        def flip(p):
            if not mirror:
                return p
            q = {}
            for k, v in p.items():
                o = k.replace("_r", "_#").replace("_l", "_r").replace("_#", "_l") if k[-2:] in ("_r", "_l") else k
                q[o] = (v[0], -v[1], -v[2])
            return q
        zr, zl = (-3.4, 3) if mirror else (3, -3.4)
        A, B = flip(a), flip(b)
        start = P(zr / 2, zl / 2, body_p=(0, -1, 0), hips=(0, 0, 0), chest=(-8, 0, 0), head=(6, 0, 0), **GUARD)
        return swing(name, length, active, recover, (0, "s", start), (active, "o", P(zr / 2, zl / 2, body_p=(0, -1.6, .4), **A)),
                     (recover, "i", P(zr, zl, body_p=(0, -2.4, -1.2), **B)), (recover + .08, "o", P(zr, zl, body_p=(0, -2.4, -1.2), **B)), (length, "s", start), hit=round(active + (recover - active) * .6, 3))
    wind = dict(hips=(0, -14, 0), chest=(-4, -34, 0), head=(4, 42, 0), arm_r=(96, -58, 0), fore_r=(70, 0, 0), hand_r=(0, 0, 0), arm_l=(40, 0, -8), fore_l=(80, 0, 20), hand_l=(0, 0, 0))
    cutp = dict(hips=(0, 16, 0), chest=(-18, 38, 0), head=(8, -46, 0), arm_r=(66, 42, 0), fore_r=(8, 0, 0), hand_r=(-70, 0, 0), arm_l=(-14, 0, -30), fore_l=(70, 0, 0), hand_l=(0, 0, 0))
    cut("blades_1", .42, .15, .23, wind, cutp)
    cut("blades_2", .42, .15, .23, wind, cutp, mirror=True)
    cross = dict(hips=(0, 0, 0), chest=(10, 0, 0), head=(-2, 0, 0), **both("arm", 130, -34), **both("fore", 60), **both("hand", 0))
    out_ = dict(hips=(0, 0, 0), chest=(-26, 0, 0), head=(16, 0, 0), **both("arm", 52, 34), **both("fore", 6), **both("hand", -60))
    cut("blades_3", .6, .24, .34, cross, out_)
    # The sickle takes the whole body round with it: a wide reap, back again from below, and a hook brought down from overhead.
    free = dict(arm_l=(-20, 0, -44), fore_l=(50, 0, 0), hand_l=(0, 0, 0))
    swing("sickle_1", .64, .24, .35,
          (0, "s", end),
          (.24, "o", P(4, -2, body_p=(0, -2, .8), hips=(0, -30, 0), chest=(-8, -54, 0), head=(6, 72, 0), arm_r=(80, -84, 0), fore_r=(30, 0, 0), hand_r=(-30, 0, 0), arm_l=(60, 20, 0), fore_l=(70, 0, 0), hand_l=(0, 0, 0))),
          (.3, "i", P(3, -4.4, body_p=(0, -2.4, -1), hips=(0, 10, 0), chest=(-16, 10, 0), head=(8, -16, 0), arm_r=(78, -4, 0), fore_r=(4, 0, 0), hand_r=(-60, 0, 0), **free)),
          (.36, "l", P(3, -4.6, body_p=(0, -2.5, -1), hips=(0, 28, 0), chest=(-18, 54, 0), head=(8, -64, 0), arm_r=(70, 60, 0), fore_r=(16, 0, 0), hand_r=(-70, 0, 0), **free)),
          (.64, "s", end))
    swing("sickle_2", .62, .22, .33,
          (0, "s", P(3, -4.6, body_p=(0, -2.3, -.8), hips=(0, 26, 0), chest=(-18, 50, 0), head=(8, -60, 0), arm_r=(66, 58, 0), fore_r=(20, 0, 0), hand_r=(-66, 0, 0), **free)),
          (.22, "o", P(3, -4, body_p=(0, -3.4, 0), hips=(0, 30, 0), chest=(-26, 56, 0), head=(14, -62, 0), arm_r=(34, 60, 0), fore_r=(30, 0, 0), hand_r=(-40, 0, 0), **free)),
          (.28, "i", P(3, -4, body_p=(0, -1.6, -1), hips=(0, -8, 0), chest=(-4, -8, 0), head=(4, 14, 0), arm_r=(96, -10, 0), fore_r=(4, 0, 0), hand_r=(-50, 0, 0), **free)),
          (.34, "l", P(3, -3.8, body_p=(0, -1.2, -.8), hips=(0, -26, 0), chest=(8, -44, 0), head=(0, 62, 0), arm_r=(134, -60, 0), fore_r=(10, 0, 0), hand_r=(-40, 0, 0), **free)),
          (.62, "s", end))
    swing("sickle_3", .86, .36, .48,
          (0, "s", end),
          (.36, "o", P(3, -2, body_p=(0, .6, 1), hips=(0, -14, 0), chest=(22, -26, 0), head=(-4, 36, 0), arm_r=(190, -10, 10), fore_r=(50, 0, 0), hand_r=(0, 0, 0), arm_l=(90, 10, -10), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (.43, "i", P(4.5, -5.6, body_p=(0, -3.6, -1.6), hips=(-8, 10, 0), chest=(-34, 16, 0), head=(22, -20, 0), arm_r=(70, 10, 0), fore_r=(6, 0, 0), hand_r=(-30, 0, 0), arm_l=(-40, 0, -40), fore_l=(30, 0, 0), hand_l=(0, 0, 0))),
          (.56, "o", P(4.5, -5.6, body_p=(0, -3.8, -.8), hips=(-8, -4, 0), chest=(-32, -10, 0), head=(22, 10, 0), arm_r=(30, -10, 10), fore_r=(60, 0, 0), hand_r=(-20, 0, 0), arm_l=(-20, 0, -40), fore_l=(40, 0, 0), hand_l=(0, 0, 0))),
          (.86, "s", end), hit=.43)
    low = dict(hips=(0, -20, 0), chest=(-30, -30, 0), head=(24, 44, 0), arm_r=(-50, -20, 20), fore_r=(60, 0, 0), hand_r=(0, 0, 0), arm_l=(-40, 0, -20), fore_l=(60, 0, 0), hand_l=(0, 0, 0))
    thru = dict(hips=(-10, 20, 0), chest=(-30, 30, 0), head=(30, -40, 0), arm_r=(96, 40, 0), fore_r=(0, 0, 0), hand_r=(-80, 0, 0), arm_l=(-60, 0, -40), fore_l=(20, 0, 0), hand_l=(-40, 0, 0))
    cut("slipcut", .6, .18, .32, low, thru)
    fan = dict(hips=(0, 0, 0), chest=(8, 0, 0), head=(0, 0, 0), **both("arm", 80, 62), **both("fore", 90), **both("hand", 0))
    fanned = dict(hips=(0, 0, 0), chest=(-14, 0, 0), head=(10, 0, 0), **both("arm", 88, -70), **both("fore", 4), **both("hand", -40))
    cut("fan_of_knives", .7, .26, .36, fan, fanned)
    up = dict(hips=(0, 0, 0), chest=(26, 0, 0), head=(-6, 0, 0), **both("arm", 190, 0, 6), **both("fore", 60), **both("hand", -140))
    stab = dict(hips=(-10, 0, 0), chest=(-50, 0, 0), head=(34, 0, 0), **both("arm", 62, 0, -2), **both("fore", 30), **both("hand", -150))
    cut("finish", .9, .4, .5, up, stab)
    c = add("smoke_fold", .5, mask="full", active=.1, recover=.34).key(0, _pose=P(1, -1, body=(0, 0, 0), body_p=(0, -2, 0), chest=(-20, 0, 0), head=(10, 0, 0), **GUARD))
    c.key(.12, "o", P(4, -4, body=(0, 120, 0), body_p=(0, -5.4, 0), chest=(-50, 0, 0), head=(10, 0, 0), arm_r=(70, 40, 0), fore_r=(90, 0, 0), arm_l=(80, -40, 0), fore_l=(90, 0, 0)))
    c.key(.34, "l", body=(0, 330, 0)).key(.5, "o", end | dict(body=(0, 360, 0))).event(.1, "smoke")
