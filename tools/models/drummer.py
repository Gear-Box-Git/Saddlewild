"""The mushroom drummer: waist-high, round, and never alone. It beats a log drum with two fern-heads and everything near it
gets braver. Shares the hero's skeleton at a smaller size."""
import hero
from boxkit import Clip, Model, wave

RIG = "enemy.mushroom_drummer"


def drummer():
    m = Model(RIG, unit=.042, palette=dict(cap="#d8743a", cap_dark="#a84f28", spot="#fff0cf", gill="#e9cfa4", stem="#f3e4c6", stem_dark="#cdb48c", eye="#2a1a18", glint="#ffffff", cheek="#e79a86", moss="#7d9a3e", moss_dark="#5c7430",
              log="#7a5334", log_dark="#523622", skin="#e6c994", stick="#8a6238", fern="#5f8a34"))
    hero.skeleton(m)
    m.blink = None
    m.pair("thigh_{}", .6, 4.6, -2, 4, 4.4, 4, "stem_dark")
    m.pair("shin_{}", .8, 2.2, -1.9, 3.6, 3.4, 3.8, "stem_dark")
    m.pair("foot_{}", .3, 0, -3.4, 4.8, 2.6, 6, "moss_dark")
    m.mid("hips", 7.2, -4.6, 12.6, 4, 9.2, "moss")          # a kilt of moss
    m.mid("hips", 6, -4, 11, 1.4, 8, "moss_dark")
    m.mid("chest", 11.1, -4.2, 11.8, 7.6, 8.4, "stem")
    m.mid("chest", 11.6, -4.9, 8.6, 5.6, .8, "stem")
    # the face is on the stem, under the brim
    m.mid("head", 18, -4.4, 11, 7, 8.6, "stem")
    m.pair("head", 1.7, 20, -4.75, 2, 3, .5, "eye")
    for x in 1.9, -3.5:
        m.box("head", x, 21.9, -4.95, .9, .9, .4, "glint")
    m.pair("head", 3.6, 18.6, -4.7, 1.6, 1, .5, "cheek")
    m.mid("head", 18.6, -4.7, 2.2, .9, .5, "cap_dark")
    m.mid("head", 24.8, -9.4, 19, 1.4, 19, "gill")
    m.blob("head", 0, 26, .1, 12.4, 8.4, 12.2, lambda x, y, z: "cap_dark" if y < 27.4 else "cap", cell=1.7, power=2.4, clip=lambda x, y, z: y > 26)
    for x, y, z, w, d in (-7, 30.8, -7.6, 4, 2.6), (3.4, 29.4, -10, 3.6, 2.2), (-2.4, 33.4, -2, 4.4, 4), (5.6, 31.4, 1.6, 4, 4), (-7.4, 31, 4, 3.4, 3.4):
        m.box("head", x, y, z, w, 1.8, d, "spot")
    m.pair("arm_{}", 6, 12.4, -1.7, 3, 4.6, 3.4, "stem_dark")
    m.pair("fore_{}", 6.1, 9.3, -1.6, 2.8, 3.8, 3.2, "stem_dark")
    m.pair("hand_{}", 5.8, 6.8, -1.8, 3.2, 2.9, 3.6, "stem")
    for s, x in ("r", 6.9), ("l", -7.9):                  # curled fern-heads for beaters
        m.box("hand_" + s, x, 7.8, -10.5, 1, 1, 12, "stick")
        m.box("hand_" + s, x - .9, 6.9, -13.4, 2.8, 2.8, 3, "fern")
    # the drum: a hollow log slung on a strap, one skin forward and up
    m.mid("chest", 10.4, -12.6, 11, 7.2, 7.2, "log")
    m.mid("chest", 17.6, -12, 9.8, .8, 6, "skin")
    m.mid("chest", 15.9, -12.9, 11.6, 1.3, 7.8, "log_dark")
    m.mid("chest", 11.2, -12.9, 11.6, 1.1, 7.8, "log_dark")
    m.box("chest", 3, 17.4, -6, 1.8, 1.2, 10.8, "moss_dark")
    m.box("chest", -4.8, 17.4, -6, 1.8, 1.2, 10.8, "moss_dark")
    return m


def clips(m):
    hold = lambda r=0, l=0: dict(arm_r=(38 + r, 0, 8), fore_r=(50, 0, -10), hand_r=(-20, 0, 0), arm_l=(38 + l, 0, -8), fore_l=(50, 0, 10), hand_l=(-20, 0, 0))
    out = hero.moves(m, ("idle", "walk", "run", "hurt", "defeated"))
    for c in out:                                         # it taps the time wherever it goes
        if c.name in ("idle", "walk", "run"):
            for t, _, p in c.keys:
                u, times = t / c.length, 2 if c.name == "idle" else 1
                p.update(hold(wave(u, 12, 0, 0, times), wave(u, 12, .5, 0, times)))
        if c.name == "idle":
            for t, _, p in c.keys:
                p["head"] = (wave(t / c.length, 5, 0, 0, 2), 0, wave(t / c.length, 6))

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c
    P = lambda r=1.5, l=-1.5, **pose: hero.plant(m, pose, r, l)
    REST = P(1, -1, body_p=(0, -.4, 0), body=(0, 0, 0), hips=(0, 0, 0), chest=(0, 0, 0), head=(0, 0, 0), **hold())
    c = add("alert", .7).key(0, _pose=REST).key(.16, "o", P(body_p=(0, -2, 0), chest=(-6, 0, 0), head=(-14, 0, 0), **hold(-10, -10))).key(.34, "e", dict(body_p=(0, 3, 0), chest=(8, 0, 0), head=(12, 0, 0), arm_r=(130, 0, 24), arm_l=(130, 0, -24), thigh_r=(20, 0, 10), thigh_l=(-10, 0, -10))).key(.5, "i", P(body_p=(0, -1.8, 0), chest=(0, 0, 0), head=(0, 0, 0), **hold())).key(.7, "s", REST).event(.2, "chirp").event(.5, "land")
    c = add("stagger", 1.2, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.2, 4), "l", P(2, -2, body_p=(wave(u, .7), -1.4, 0), chest=(-6, wave(u, 10), wave(u, 8, .2)), head=(wave(u, 6, 0, -6), wave(u, 20, .15), wave(u, 14, .3)), arm_r=(20, 0, wave(u, 12, 0, 30)), fore_r=(20, 0, 0), hand_r=(-20, 0, 0), arm_l=(20, 0, wave(u, 12, .5, -30)), fore_l=(20, 0, 0), hand_l=(-20, 0, 0)))
    # Rally: arms right up, then a roll on the drum that gets louder. Stop it before the last stroke.
    c = add("rally", 2.1, active=1.2, recover=1.6).key(0, _pose=REST).key(.25, "o", P(body_p=(0, .1, 0), chest=(10, 0, 0), head=(14, 0, 0), arm_r=(150, 0, 14), fore_r=(20, 0, 0), arm_l=(150, 0, -14), fore_l=(20, 0, 0)))
    for i in range(7):
        r, l = (0, 60) if i % 2 == 0 else (60, 0)
        c.key(round(.42 + .1 * i, 3), "l", P(body_p=(0, -.5 - .1 * i, 0), chest=(-6, 0, 4 * (-1) ** i), head=(6, 0, 10 * (-1) ** i), **hold(r, l))).event(round(.42 + .1 * i, 3), "thump")
    c.key(1.14, "o", P(body_p=(0, .4, 0), chest=(12, 0, 0), head=(16, 0, 0), arm_r=(160, 0, 14), fore_r=(20, 0, 0), arm_l=(160, 0, -14), fore_l=(20, 0, 0)))
    c.key(1.24, "i", P(2, -2, body_p=(0, -2.4, 0), chest=(-14, 0, 0), head=(-8, 0, 0), **hold(-4, -4))).key(1.6, "s", body_p=(0, -2, 0)).key(2.1, "s", REST).event(.05, "inflate").event(1.24, "hit").event(1.24, "land")
    # Spores: the cap tips down, squeezes, and puffs.
    c = add("puff", 1.4, active=.8, recover=1.0).key(0, _pose=REST)
    c.key(.4, "o", P(2, -2, body_p=(0, -1.6, 1), chest=(12, 0, 0), head=(22, 0, 0), arm_r=(10, 0, 50), fore_r=(60, 0, 0), arm_l=(10, 0, -50), fore_l=(60, 0, 0)), head_s=(1.06, .92, 1.06)).key(.8, "s", body_p=(0, -2.4, 1.2), head=(26, 0, 0), head_s=(1.12, .82, 1.12))
    c.key(.88, "i", P(3, -3, body_p=(0, -1.2, -1.6), chest=(-20, 0, 0), head=(-34, 0, 0), arm_r=(-20, 0, 50), arm_l=(-20, 0, -50)), head_s=(.94, 1.12, .94)).key(1.0, "o", head_s=(1, 1, 1)).key(1.4, "s", REST).event(.05, "inflate").event(.8, "spit").event(.87, "hit")
    return out


MODELS = [(drummer, clips)]
