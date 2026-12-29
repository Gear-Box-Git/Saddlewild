"""The fraught beasts of Fernreach: a stag with bramble caught in its antlers, and a badger that comes at you from below.
Both wear the marks every fraught beast has; see fraught.py."""
from boxkit import Model, wave
from fraught import MARKS, Moves, frame, half_bell


def stag():
    m = Model("enemy.fraught_stag", palette=dict(MARKS, coat="#a8602f", coat_dark="#7c4322", cream="#edd9b0", muzzle="#5b3524", nose="#2a1a18", antler="#e2cfa4", antler_dark="#b99f6c", hoof="#2b1f1c", ear="#d6a07c", vine="#4e6b2c", thorn="#d4473f"))
    frame(m, (0, 18, 1), (0, 21, -8), (0, 30, -13), (3, 33.4, -9.6), (3.1, 15, 8.4, 2.6, -6.4), (3.3, 16, 9, 2.6, 9), (0, 23, 12.6))
    m.mid("body", 14.4, -9.4, 9.6, 9.8, 10.6, "coat")
    m.mid("body", 15, .8, 8.6, 8.6, 5.4, "coat")
    m.mid("body", 14.6, 5.8, 9.8, 9.2, 7.2, "coat")
    m.mid("body", 24, -8.6, 7, 1, 20.4, "coat_dark")
    m.mid("body", 13.4, -8.4, 7, 1.2, 19.6, "cream")
    m.pair("body", 4.75, 19.6, 1.6, .4, 1.6, 1.6, "cream")
    m.pair("body", 4.75, 17, 7.8, .5, 1.6, 1.6, "cream")
    m.pair("body", 4.75, 21, 9.4, .5, 1.4, 1.4, "cream")
    m.mid("body", 16, 12.8, 7.4, 6.4, .8, "cream")
    for z, h in (-8.4, 4), (-5.6, 4.6), (-2.8, 3.6), (0, 2.6):
        m.mid("body", 24.8, z, 2, h, 1.8, "hackle" if z != -5.6 else "hackle_dark", "fraught")
    # neck, thick with a winter ruff
    m.mid("head", 18.6, -13, 7.6, 7, 6.8, "coat")
    m.mid("head", 24.6, -13.8, 6, 7.4, 6, "coat")
    m.mid("head", 19, -14, 6.4, 8.6, 1.4, "cream")
    m.mid("head", 23.4, -14.4, 7, 1.4, 7.2, "cord", "fraught")
    m.mid("head", 29.6, -17, 7.4, 6.4, 8.6, "coat")
    m.mid("head", 35.8, -15.8, 5.6, .9, 6.4, "coat_dark")
    m.mid("head", 30, -22.4, 4.6, 4, 5.8, "muzzle")
    m.mid("head", 31.8, -23.2, 3.2, 1.8, 1, "nose")
    m.mid("jaw", 28.6, -21.4, 4, 1.6, 7, "cream")
    m.pair("head", 3, 31.6, -15.8, 1.1, 2.9, 2.8, "eye", "fraught")
    m.pair("head", 3.4, 32.4, -15.2, .9, 1.3, 1.4, "pupil")
    m.pair("ear_{}", 3, 32.8, -10.6, 4.8, 2.2, 1.6, "coat_dark")
    m.pair("ear_{}", 3.6, 33.1, -10.9, 3.6, 1.4, .5, "ear")
    m.mid("bell", 20.6, -15.9, 1, 3, 1, "cord", "fraught")
    m.box("bell", -1.7, 17.6, -17, 2.8, 3.2, 3.2, "bell", "fraught")
    m.box("bell", -2.1, 16.6, -17.4, 2.4, 1.1, 4, "bell_dark", "fraught")
    # antlers: a beam that climbs outward, three tines forward, a crown
    for x, y, w, h in (1.4, 36.4, 1.9, 4.6), (3, 40.2, 2, 4), (4.8, 43.6, 2, 4.2), (6.6, 47.2, 1.9, 4.4):
        m.pair("head", x, y, -12.6 + (y < 40) * .12, w, h, 2 - (y < 40) * .24, "antler_dark" if y < 40 else "antler")
    m.pair("head", 1.5, 38.4, -16.6, 1.6, 1.6, 4.2, "antler")
    m.pair("head", 1.55, 39.6, -17, 1.5, 2.6, 1.4, "antler")
    m.pair("head", 3.4, 42.6, -16.4, 1.5, 1.5, 4, "antler")
    m.pair("head", 3.45, 43.8, -16.8, 1.4, 2.4, 1.4, "antler")
    m.pair("head", 8.2, 46.8, -12.4, 3, 1.5, 1.6, "antler")
    m.pair("head", 10, 48.1, -12.3, 1.3, 2.8, 1.4, "antler")
    # what drove it wild: a loop of thorn vine wound through them
    m.mid("head", 41.2, -13.2, 15, 1.1, 3.1, "vine", "fraught")
    m.box("head", -7.8, 45, -13.1, 14, 1, 1, "vine", "fraught")
    for x, y in (-5.4, 42.2), (.2, 42.2), (4.6, 46), (-2.6, 46):
        m.box("head", x, y, -13.5, 1, 1.4, 1, "thorn", "fraught")
    for p, z in ("f", -6.4), ("h", 9):
        big = p == "h"
        m.pair(p + "leg_{}", 1.4, 7.8, z - 2.2 - big * .8, 3.6, 9.4, 4.4 + big * 1.8, "coat")
        m.pair(p + "shin_{}", 1.9, 2.4, z - 1.3, 2.5, 6.6, 2.6, "coat_dark")
        m.pair(p + "foot_{}", 1.7, 0, z - 1.9, 2.9, 2.8, 3.4, "hoof")
    m.mid("tail1", 20.6, 12.9, 3, 3.6, 2.6, "coat_dark")
    m.mid("tail1", 19.4, 13.5, 2.6, 2.4, 2.1, "cream")
    return m


def stag_clips(m):
    ears = lambda x, z=8: dict(ear_r=(0, -x, -z), ear_l=(0, x, z))
    k = Moves(m, dict(body_p=(0, -.9, 0), body=(0, 0, 0), head=(4, 0, 0), jaw=(0, 0, 0), bell=(0, 0, 0), tail1=(-20, 0, 0), **ears(0)))
    P, REST = k.P, k.rest
    c = k.add("idle", 2.4, loop=True)                     # tosses its head at the vine it cannot shake off
    for i in range(33):
        u = i / 32
        toss = max(0, 1 - abs(u - .62) / .09)
        c.key(round(u * 2.4, 4), "l", P(**dict(k.calm, body_p=(0, wave(u, .25, 0, -1.1, 2), 0), head=(wave(u, 3, 0, 4, 2) + 14 * toss, wave(u, 14, .1), 16 * toss), jaw=(-8 * toss, 0, 0), **ears(18 * toss, 8), bell=(wave(u, 9, 0, 0, 2), 0, wave(u, 8)), tail1=(-20, wave(u, 26, 0, 0, 3), 0))))

    def trot(amp, up):
        return lambda u: dict(body_p=(0, wave(u, .7 * amp, .05, -1.6, 2), 0), body=(wave(u, 2 * amp, 0, 0, 2), 0, wave(u, 1.6 * amp)), head=(wave(u, 4 * amp, .2, up, 2), 0, 0), jaw=(-3, 0, 0),
                              bell=(wave(u, 18 * amp, .2, -8, 2), 0, 0), tail1=(-6, wave(u, 14), 0), **ears(10))
    k.gait("walk", .62, trot(.6, 2), phases=(0, .5, .5, 0), stride=1.0, stance=.5, lift=2.6)
    k.gait("run", .42, trot(1.3, -4), phases=(0, .5, .5, 0), stride=2.5, stance=.19, lift=5, over=2.6)

    def gallop(u):
        return dict(body_p=(0, wave(u, 1.6, .02, -2.4), 0), body=(wave(u, 6, .45, -5), 0, 0), head=(wave(u, 4, .9, -58), 0, 0), jaw=(-6, 0, 0), bell=(wave(u, 20, .2, 20), 0, 0), tail1=(24, wave(u, 12), 0), **ears(34))
    k.gait("charge", .34, gallop, phases=(.5, .6, 0, .08), stride=5.0, stance=.1, lift=5.4, over=5, toe=60)
    c = k.add("alert", .9).key(0, _pose=REST).key(.22, "o", P(**dict(k.calm, body_p=(0, -.8, 1.4), body=(6, 0, 0), head=(24, 0, 0), jaw=(-24, 0, 0), **ears(26)))).key(.5, "s", head=(30, 10, 6)).key(.66, "i", P(**dict(k.calm, body_p=(0, -2, -.8), head=(-16, 0, 0)))).key(.9, "s", REST).event(.2, "chirp").event(.66, "land")
    # Sweep: the crown goes low to one side and is dragged right across.
    c = k.add("sweep", 1.35, active=.7, recover=.92).key(0, _pose=REST)
    c.key(.4, "o", P(f=1, h=0, **dict(k.calm, body_p=(0, -2.6, 2.2), body=(-6, 14, 0), head=(-34, 40, 20), bell=(20, 0, 0), **ears(30)))).key(.7, "s", body_p=(0, -2.8, 2.8), head=(-38, 46, 24))
    c.key(.8, "i", P(f=-1.5, h=-1, **dict(k.calm, body_p=(0, -2.2, -3), body=(-4, -4, 0), head=(-44, -6, 0), jaw=(-10, 0, 0), bell=(30, 0, 20), **ears(20)))).key(.92, "o", body=(-2, -16, 0), head=(-26, -46, -20)).key(1.35, "s", REST).event(.05, "growl").event(.68, "swing").event(.8, "hit")
    # Rear: up on its hind legs, both hooves flailing, then down. For anyone close under it.
    c = k.add("rear", 1.5, active=.8, recover=1.0).key(0, _pose=REST)
    up = dict(body=(46, 0, 0), body_p=(0, 5, 4), head=(-30, 0, 0), jaw=(-18, 0, 0), bell=(-30, 0, 0), fleg_r=(60, 0, 4), fshin_r=(-80, 0, 0), ffoot_r=(-20, 0, 0), fleg_l=(40, 0, -4), fshin_l=(-70, 0, 0), ffoot_l=(-20, 0, 0))
    c.key(.4, "o", P(only="h", h=2, **dict(k.calm, **up, **ears(24)))).key(.6, "s", fleg_r=(36, 0, 4), fleg_l=(66, 0, -4)).key(.8, "s", body=(50, 0, 0), fleg_r=(66, 0, 4), fleg_l=(56, 0, -4))
    c.key(.84, "l", body=(38, 0, 0), body_p=(0, 4.6, 2)).key(.9, "i", P(f=-2, h=-1, **dict(k.calm, body_p=(0, -3.2, -2.4), body=(-8, 0, 0), head=(-10, 0, 0), bell=(40, 0, 0), **ears(0)))).key(1.0, "o", body_p=(0, -3.8, -2.4)).key(1.5, "s", REST).event(.05, "growl").event(.9, "hit").event(.9, "land")
    # The charge: crown to the ground, one hoof striking sparks.
    c = k.add("paw", 1.15, active=1.05, recover=1.08).key(0, _pose=REST)
    set_ = dict(k.calm, body_p=(0, -2.6, 2.6), body=(-7, 0, 0), head=(-54, 0, 0), jaw=(-5, 0, 0), bell=(20, 0, 0), **ears(34))
    c.key(.2, "o", P(f=1, h=1, **set_))
    for i in range(3):
        rake = P(f=1, h=1, **set_)
        reach = P(only="h", h=1, **set_) | dict(fleg_l=rake["fleg_l"], fshin_l=rake["fshin_l"], ffoot_l=rake["ffoot_l"], fleg_r=(64, 0, 0), fshin_r=(-66, 0, 0), ffoot_r=(-10, 0, 0))
        back = dict(reach, fleg_r=(-20, 0, 0), fshin_r=(-64, 0, 0), ffoot_r=(-30, 0, 0), body_p=(0, -2.8, 3))
        c.key(round(.3 + .22 * i, 3), "s", reach).key(round(.42 + .22 * i, 3), "i", back).event(round(.36 + .22 * i, 3), "scrape")
    c.key(1.0, "s", P(f=1, h=2, **dict(set_, body_p=(0, -3.4, 3.6)))).key(1.15, "s").event(.05, "growl")
    k.common(17)
    k.out.pop()                                           # with that crown it cannot roll: it goes over on its side
    c = k.add("defeated", 1.2).key(0, _pose=P(**dict(k.calm, head=(24, 0, 0), jaw=(-20, 0, 0))))
    limp = dict(jaw=(-16, 0, 0), bell=(-20, 0, 40), tail1=(20, 0, 0), **{f"{p}leg_{s}": (x, 0, z) for p, x in (("f", 24), ("h", -20)) for s, z in (("r", 12), ("l", -4))},
                **{f"{p}shin_{s}": (-30 if p == "f" else 24, 0, 0) for p in "fh" for s in "rl"}, **{f"{p}foot_{s}": (0, 0, 0) for p in "fh" for s in "rl"})
    c.key(.2, "o", body_p=(0, 2, 2), body=(14, 0, 20)).key(.62, "i", limp, body=(0, 0, 88), body_p=(4, -12, 0), head=(10, 0, -24)).key(.74, "o", body_p=(4, -11, 0)).key(.86, "i", body_p=(4, -12, 0)).key(1.2, "s", head=(4, 0, -30)).event(.62, "thud")
    return k.done()


def badger():
    m = Model("enemy.fraught_badger", palette=dict(MARKS, coat="#6e6a70", coat_dark="#47434b", belly="#2c282e", white="#f3ecdc", black="#262228", nose="#8a4d4d", claw="#efe0bd", soil="#7a5233"))
    frame(m, (0, 7, 1), (0, 8.4, -8), (0, 6.4, -13), (3.6, 13, -9.6), (4.8, 6, 3.6, 1.3, -5.4), (4.6, 6, 3.6, 1.3, 7.4), (0, 9, 12))
    m.mid("body", 4, -8.4, 12.6, 8.4, 10, "coat")
    m.mid("body", 3.8, 1, 14.4, 8.8, 9.6, "coat")
    m.mid("body", 12.2, -7.4, 9.6, 1.3, 9, "coat_dark")
    m.mid("body", 12.4, 1.4, 11, 1.3, 8.6, "coat_dark")
    m.mid("body", 4.4, 10.4, 10.6, 6.6, 1.8, "coat")
    m.mid("body", 2.65, -7.7, 10.6, 1.4, 17.3, "belly")
    for z, h in (-6.6, 2.6), (-4, 3.4), (-1.4, 3.2), (1.6, 2.8), (4.4, 2.2), (7.2, 1.6):
        m.mid("body", 13.3, z, 2.8, h, 2, "hackle" if z not in (-4, 4.4) else "hackle_dark", "fraught")
    m.box("body", 2.4, 13.5, 3, 2.6, .9, 2.4, "soil")
    m.box("body", -5, 13.5, -3, 2, .8, 3, "soil")
    m.mid("body", 5, -9.5, 10.4, 6.6, 1.6, "cord", "fraught")
    half_bell(m, 6.6, -10)
    # the face: white, with two black bars through the eyes
    m.mid("head", 5.8, -15.4, 9.6, 7.4, 7.6, "white")
    m.mid("head", 12.8, -14.2, 7.6, 1, 6, "white")
    m.mid("head", 6.2, -20.6, 5, 4.4, 5.6, "white")
    m.pair("head", 1.6, 8.4, -15.9, 2.6, 5, .8, "black")
    m.pair("head", 1.65, 13, -15.2, 2.5, 1.2, 6.8, "black")
    m.pair("head", 1.5, 8.2, -19.6, 1.35, 2.6, 4.2, "black")
    m.mid("head", 9, -21.6, 3, 2, 1.2, "nose")
    m.pair("head", 1.7, 9.8, -16.4, 2.2, 2.2, .7, "eye", "fraught")
    m.pair("head", 2.3, 10.3, -16.7, 1, 1.1, .8, "pupil")
    m.mid("jaw", 4.6, -19.8, 4.2, 1.7, 7, "white")
    m.pair("jaw", 1.1, 6.1, -19.6, .9, 1.4, .9, "claw")
    m.pair("ear_{}", 2.6, 12.6, -10.4, 2.4, 2.4, 1.4, "black")
    m.pair("ear_{}", 2.9, 14.4, -10.6, 1.8, .9, 1.2, "white")
    for p, z in ("f", -5.4), ("h", 7.4):
        x = 4.8 if p == "f" else 4.6
        m.pair(p + "leg_{}", x - 2.1, 2.8, z - 2.2, 4.2, 4.8, 4.6, "coat_dark")
        m.pair(p + "shin_{}", x - 1.9, 1, z - 1.9, 3.8, 3.2, 3.8, "black")
        m.pair(p + "foot_{}", x - 2.1, 0, z - 2.8, 4.2, 1.5, 4.6, "black")
        for a in -1.9, -.5, .9:                           # digging claws, longer in front
            m.pair(p + "foot_{}", x + a, .1, z - (5.6 if p == "f" else 4), 1, 1, 3 if p == "f" else 1.4, "claw")
    m.mid("tail1", 7.2, 11.8, 3.6, 3.4, 4.6, "coat_dark")
    m.mid("tail1", 7.6, 16.2, 2.6, 2.6, 1.8, "white")
    return m


def badger_clips(m):
    ears = lambda x, z=6: dict(ear_r=(x, 0, -z), ear_l=(x, 0, z))
    k = Moves(m, dict(body_p=(0, -.5, 0), body=(0, 0, 0), head=(-4, 0, 0), jaw=(0, 0, 0), bell=(0, 0, 0), tail1=(0, 0, 0), **ears(0)))
    P, REST = k.P, k.rest
    c = k.add("idle", 1.8, loop=True)                     # nose down, casting about
    for i in range(25):
        u = i / 24
        c.key(round(u * 1.8, 4), "l", P(**dict(k.calm, body_p=(0, wave(u, .2, 0, -.7, 2), 0), head=(wave(u, 3, 0, -13, 6), wave(u, 22), 0), jaw=(wave(u, 2, 0, -2, 3), 0, 0), bell=(0, 0, wave(u, 12, .2)), tail1=(6, wave(u, 12, .3), 0), ear_r=(wave(u, 8, 0, 0, 3), 0, -6))))

    def trot(amp, down):
        return lambda u: dict(body_p=(0, wave(u, .4 * amp, .05, -.9, 2), 0), body=(0, wave(u, 5 * amp), wave(u, 5 * amp, .25)), head=(wave(u, 3 * amp, .2, down, 2), wave(u, -5 * amp), 0), jaw=(-4, 0, 0),
                              bell=(wave(u, 18 * amp, .2, -8, 2), 0, 0), tail1=(8, wave(u, 16), 0), **ears(-16))
    k.gait("walk", .4, trot(.8, -6), phases=(0, .5, .5, 0), stride=.44, stance=.5, lift=1.2)
    k.gait("run", .28, trot(1, -2), phases=(0, .5, .5, 0), stride=1.25, stance=.18, lift=2, over=1.4)
    c = k.add("alert", .7).key(0, _pose=REST).key(.2, "o", P(only="h", h=1, **dict(k.calm, body=(26, 0, 0), body_p=(0, 1.6, 1.6), head=(-6, 0, 0), jaw=(-26, 0, 0), fleg_r=(30, 0, 14), fshin_r=(-30, 0, 0), ffoot_r=(10, 0, 0), fleg_l=(30, 0, -14), fshin_l=(-30, 0, 0), ffoot_l=(10, 0, 0), **ears(10)))).key(.44, "i", P(**dict(k.calm, body_p=(0, -1.4, -.4), **ears(-20)))).key(.7, "s", REST).event(.16, "chirp").event(.44, "land")
    # Rake: one paw goes right back over the shoulder, claws spread. The second paw follows as its own attack.
    for name, r, l, s in ("rake", "r", "l", 1), ("rake_back", "l", "r", -1):
        c = k.add(name, 1.0, active=.5, recover=.66).key(0, _pose=REST)
        base = P(f=.6, h=0, **dict(k.calm, body_p=(0, -.4, 2), body=(8, -14 * s, 8 * s), head=(2, 16 * s, 0), jaw=(-16, 0, 0), bell=(-20, 0, 0), **ears(-20)))
        c.key(.3, "o", base, **{f"fleg_{r}": (96, 0, 34 * s), f"fshin_{r}": (-40, 0, 0), f"ffoot_{r}": (30, 0, 0)}).key(.5, "s", body=(10, -18 * s, 10 * s), **{f"fleg_{r}": (106, 0, 40 * s)})
        c.key(.58, "i", P(f=-1, h=-1, **dict(k.calm, body_p=(0, -.4, -3), body=(-4, 14 * s, -4 * s), head=(4, -14 * s, 0), jaw=(-20, 0, 0), bell=(40, 0, 0))), **{f"fleg_{r}": (60, 0, -30 * s), f"fshin_{r}": (-10, 0, 0), f"ffoot_{r}": (-10, 0, 0)}).key(.66, "o", **{f"fleg_{r}": (40, 0, -24 * s)}).key(1.0, "s", REST).event(.04, "growl").event(.5, "swing").event(.57, "hit")
    # Dig: head down, both paws throwing earth back, rump sinking last.
    c = k.add("dig", 1.2, active=.7, recover=1.0).key(0, _pose=REST)
    low = dict(k.calm, body=(-20, 0, 0), body_p=(0, .2, 1), head=(-26, 0, 0), bell=(30, 0, 0), tail1=(24, 0, 0), **ears(-40))
    for i in range(6):
        a, b = (80, 20) if i % 2 else (20, 80)
        c.key(round(.12 + .1 * i, 3), "l", P(only="h", h=-1, **low), fleg_r=(a, 0, 0), fshin_r=(-30, 0, 0), ffoot_r=(0, 0, 0), fleg_l=(b, 0, 0), fshin_l=(-30, 0, 0), ffoot_l=(0, 0, 0)).event(round(.12 + .1 * i, 3), "scrape")
    c.key(.7, "s", P(only="h", h=-1, **low), body_p=(0, -3, 0)).key(.8, "i", body_p=(0, -14, -4), body=(-50, 0, 0)).key(1.0, "l").key(1.2, "s", REST).event(.05, "growl").event(.75, "hit")
    k.common(3)
    return k.done()


MODELS = [(stag, stag_clips), (badger, badger_clips)]
