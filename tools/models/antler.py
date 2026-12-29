"""The Pale Antler, boss of Whitehorn: a stag as old as the mountain's bell, who has not let go of his antlers in years.
3.2 m at the brow and past five with his antlers on. Each antler is a group of its own, so it can be knocked off. One unit is 10 cm."""
from boxkit import Clip, Model, cycle, wave

LEGS = [(f"{p}leg_{s}", f"{p}shin_{s}", (3.6 * x, 0, z), k) for p, z, k in (("f", -6.5, 1), ("h", 9, -1)) for s, x in (("r", 1), ("l", -1))]


def antler():
    m = Model("enemy.pale_antler", unit=.1, palette=dict(coat="#e9ebf0", coat_shade="#c3cbda", mane="#ffffff", grey="#8d99b1", face="#aeb7c8", nose="#2b3044", eye="#8fe6ff", pupil="#1a2138", brow="#ffffff", horn="#d9c9a4", horn_dark="#a8906a",
              ice="#9fe0f4", hoof="#2f3650", ear="#d9a7a4", copper="#d08a3e", copper_dark="#8f5a2a", rope="#c9503f"))
    m.glow = ["eye"]
    m.bone("body", None, 0, 17, 1)
    m.bone("neck", "body", 0, 20, -8)
    m.bone("head", "neck", 0, 29, -13)
    m.bone("jaw", "head", 0, 27.6, -15)
    for s, x in ("r", 1), ("l", -1):
        m.bone("ear_" + s, "head", 3 * x, 31, -11.6)
        m.bone("horn_" + s, "head", 1.6 * x, 33, -13)
        for p, z, hip in ("f", -6.5, 15), ("h", 9, 16):
            m.bone(f"{p}leg_{s}", "body", 3.6 * x, hip, z)
            m.bone(f"{p}shin_{s}", f"{p}leg_{s}", 3.6 * x, 8, z)
            m.bone(f"{p}foot_{s}", f"{p}shin_{s}", 3.6 * x, 2.2, z)
            m.feet[f"{p}shin_{s}"] = (f"{p}foot_{s}", (3.6 * x, 0, z))
    m.bone("shard", "horn_l", -10, 44, -13)
    m.bone("tail1", "body", 0, 21, 13)
    m.upper, m.drag = ["neck"], ["tail1", "ear_r", "ear_l"]
    m.socket("mouth", "jaw", 0, 27, -20)
    # body
    m.mid("body", 13.4, -10, 11.6, 11.6, 11, "coat")
    m.mid("body", 14.6, 1, 10, 9.6, 6, "coat")
    m.mid("body", 14, 7, 10.8, 10.4, 7, "coat")
    m.mid("body", 24.8, -8, 8, 1.4, 20, "coat_shade")
    m.mid("body", 12.2, -9, 8.6, 1.4, 21, "coat_shade")
    for x, z, h in (-2.6, -4, 2.2), (1.4, -1, 3), (-1, 3, 2.4), (2, 7, 1.8):       # ice he has not shaken off
        m.box("body", x - 1, 26.1, z - 1, 2, h, 2, "ice")
    # mane: three hanging tiers
    m.mid("neck", 14.6, -13.4, 9.6, 6, 5.4, "mane")
    m.mid("neck", 18.6, -14.4, 10.6, 5, 7.4, "mane")
    m.mid("neck", 23, -15, 8.6, 5.6, 7.4, "coat")
    m.mid("neck", 11.4, -12.6, 6, 3.4, 3.4, "coat_shade")
    m.mid("neck", 22, -8.2, 4.6, 7.6, 2, "mane")
    m.mid("neck", 20, -14.95, 11.2, 1.3, 8.4, "rope")                               # a length of red bell rope
    # head
    m.mid("head", 28, -18, 7, 6.2, 7.6, "coat")
    m.mid("head", 27.8, -23.4, 4.8, 4, 5.8, "face")
    m.mid("head", 29.4, -24.2, 3.6, 2.2, 1.1, "nose")
    m.mid("head", 31.8, -21.6, 3, .9, 4.4, "coat_shade")
    m.pair("head", 2.2, 30.4, -18.55, 1.9, 1.9, .9, "eye")
    m.pair("head", 2.8, 30.8, -18.85, .8, 1.2, .6, "pupil")
    m.pair("head", 1.9, 32.2, -19, 2.6, 1, 2.2, "brow")
    m.mid("jaw", 26.2, -22.6, 4.2, 1.9, 8, "coat_shade")
    m.mid("jaw", 22.6, -20.8, 3, 3.8, 3, "mane")                                    # beard
    m.pair("ear_{}", 3, 30.2, -12.6, 4.6, 2, 1.4, "coat_shade")
    m.pair("ear_{}", 3.6, 30.6, -12.95, 3.2, 1.1, .5, "ear")
    m.pair("head", 1, 33.6, -14, 1.6, 1.2, 1.9, "horn_dark")                        # the stumps stay
    # antlers, wide as a gate
    for s, x in ("r", 1), ("l", -1):
        g = "antler_right" if s == "r" else "antler_left"

        def b(x0, y, z, w, h, d, c):
            m.box("horn_" + s, x0 if x > 0 else -x0 - w, y, z, w, h, d, c, g)
        b(.8, 34.8, -14.2, 2, 3.4, 2.2, "horn_dark")
        b(2, 37.4, -13.8, 3.6, 2, 2, "horn")
        b(4.8, 38.6, -13.6, 4.2, 2, 2, "horn")
        b(8.2, 39.8, -13.4, 3.4, 2.2, 2, "horn")
        b(10.6, 41.4, -13.2, 2, 5.4, 1.9, "horn")
        b(11.8, 46.4, -13, 1.8, 4.6, 1.7, "horn")
        b(12.8, 50.6, -12.8, 1.4, 3, 1.4, "ice")
        b(3.2, 39.2, -13.4, 1.6, 4.6, 1.6, "horn")
        b(3.5, 43.6, -13.2, 1.1, 2.4, 1.2, "ice")
        b(6.6, 40.4, -13.3, 1.6, 6.2, 1.6, "horn")
        b(6.9, 46.4, -13.1, 1.1, 2.8, 1.2, "ice")
        b(1.6, 36.4, -18.6, 1.5, 1.5, 5, "horn")                                    # brow tine
        b(1.8, 37.4, -20.4, 1.1, 2.4, 2, "ice")
        b(9.2, 41.4, -17.4, 1.5, 1.5, 4.6, "horn")
        b(12.2, 43.6, -13, 3, 1.4, 1.4, "horn_dark")
        b(14.4, 44.4, -12.9, 1.2, 3, 1.2, "ice")
    # the piece of the bell, caught where he cannot shake it out
    m.box("shard", -10.6, 38, -17, 4.4, 3.4, 1.2, "copper", "antler_left")
    m.box("shard", -9.9, 35.4, -17.2, 3, 2.7, 1.4, "copper_dark", "antler_left")
    for p, z, top in ("f", -6.5, 15), ("h", 9, 16):
        big = p == "h"
        m.pair(p + "leg_{}", 1.6, 7.6, z - 2.2, 4, top - 6, 4.4 + big * 1.6, "coat")
        m.pair(p + "shin_{}", 2.3, 2, z - 1.4, 2.6, 6.6, 2.8, "grey")
        m.pair(p + "shin_{}", 1.9, 2.4, z - 1.8, 3.4, 2.4, 3.6, "mane")
        m.pair(p + "foot_{}", 1.9, 0, z - 2.2, 3.4, 2.3, 4, "hoof")
    m.mid("tail1", 18.4, 12.6, 3.4, 4, 2.6, "mane")
    m.mid("tail1", 16, 13, 2.4, 2.6, 1.8, "coat_shade")
    return m


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def P(f=0, h=0, only="fh", **pose):
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for u, l, s, k in LEGS:
            if u[0] in only:
                m.leg_ik(p, u, l, s, (s[0], 0, s[2] + (f if u[0] == "f" else h)), k)
        return {k.replace(".p", "_p"): v for k, v in p.items()}
    ears = lambda x: dict(ear_r=(0, x, 0), ear_l=(0, -x, 0))
    calm = dict(body=(0, 0, 0), body_p=(0, -.7, 0), neck=(0, 0, 0), head=(0, 0, 0), jaw=(0, 0, 0), horn_r=(0, 0, 0), horn_l=(0, 0, 0), shard=(0, 0, 0), tail1=(-6, 0, 0), **ears(0))
    REST = P(**calm)
    c = add("idle", 3.6, loop=True)
    for i in range(19):
        u = i / 18
        c.key(round(u * 3.6, 4), "l", P(**dict(calm, body_p=(0, wave(u, .2, 0, -.8), 0), neck=(wave(u, 1.6, .1), wave(u, 7), 0), head=(wave(u, 2, .2), wave(u, 4, .1), 0), shard=(0, 0, wave(u, 8, 0, 0, 2)), ear_r=(0, wave(u, 12, .3, 0, 2), 0), tail1=(-6, wave(u, 8), 0))))

    def step(amp, low):
        return lambda u: dict(body_p=(0, wave(u, .35 * amp, .05, -1.2, 2), 0), body=(wave(u, 1.2 * amp, 0, 0, 2), 0, wave(u, 1.4 * amp)), neck=(wave(u, 3 * amp, .25, low, 2), 0, 0), head=(wave(u, -2 * amp, .25, -low * .5, 2), 0, 0), shard=(0, 0, wave(u, 18 * amp)), tail1=(0, wave(u, 10), 0))

    def gallop(low):
        return lambda u: dict(body_p=(0, wave(u, 1, .02, -1.5), 0), body=(wave(u, 6, .44), 0, 0), neck=(wave(u, -4, .4, low), 0, 0), head=(wave(u, -3, .4, -low * .5 - (low < -20) * 18), 0, 0), shard=(wave(u, 20), 0, 0), tail1=(16, wave(u, 8), 0), **ears(-30))
    ls = lambda *a: [(u, l, s, ph, k) for (u, l, s, k), ph in zip(LEGS, a)]
    out.append(cycle(m, "walk", 1.0, step(1, -4), ls(.25, .75, 0, .5), stride=1.7, stance=.56, lift=1.8, toe=30))
    out.append(cycle(m, "run", .56, gallop(-10), ls(.5, .62, 0, .1), stride=3.6, stance=.14, lift=3.4, over=2.4, toe=50))
    out.append(cycle(m, "charge", .46, gallop(-46), ls(.5, .62, 0, .1), stride=5.4, stance=.12, lift=3.6, over=3, toe=50))
    # He bells: neck out, mouth to the sky, long enough to feel it.
    c = add("alert", 1.7).key(0, _pose=REST).key(.4, "o", P(**dict(calm, body_p=(0, -1.6, .8), neck=(-24, 0, 0), head=(-10, 0, 0)))).key(.75, "o", P(**dict(calm, body_p=(0, -.6, 1), body=(4, 0, 0), neck=(10, 0, 0), head=(38, 0, 0), jaw=(-26, 0, 0), **ears(-40))))
    for i in range(5):
        c.key(round(.88 + i * .12, 3), "l", head=(39 + (2 if i % 2 else -2), 2 if i % 2 else -2, 0), jaw=(-28 - (3 if i % 2 else 0), 0, 0), shard=(0, 0, 14 if i % 2 else -14))
    c.key(1.7, "s", REST).event(.05, "growl").event(.72, "roar")
    c = add("call", 2.4, active=1.1, recover=1.7).key(0, _pose=REST).key(.4, "o", P(**dict(calm, body_p=(0, -1.6, .8), neck=(-24, 0, 0), head=(-10, 0, 0)))).key(.8, "o", P(**dict(calm, body_p=(0, -.6, 1), body=(4, 0, 0), neck=(14, 0, 0), head=(40, 0, 0), jaw=(-28, 0, 0), **ears(-40))))
    for i in range(7):
        c.key(round(.95 + i * .12, 3), "l", head=(41 + (2 if i % 2 else -2), 0, 0), jaw=(-30 - (3 if i % 2 else 0), 0, 0), shard=(0, 0, 14 if i % 2 else -14))
    c.key(2.4, "s", REST).event(.05, "growl").event(.78, "roar")
    # Sweep: head low to one side with the whole gate of his antlers, then across.
    c = add("sweep", 1.75, active=.75, recover=.98).key(0, _pose=REST)
    c.key(.42, "o", P(f=.6, h=.4, **dict(calm, body_p=(0, -1.8, 2), body=(0, 14, 0), neck=(-34, 30, 0), head=(-34, 10, 26), **ears(-30)))).key(.75, "s", neck=(-36, 38, 0), head=(-36, 14, 32), body_p=(0, -2, 2.4))
    c.key(.86, "i", P(f=-1, h=-.6, **dict(calm, body_p=(0, -1.8, -2.4), body=(0, -4, 0), neck=(-44, -8, 0), head=(-34, -4, -4), **ears(-30)))).key(.98, "o", P(f=-1, h=-.6, **dict(calm, body_p=(0, -1.6, -2), body=(0, -16, 0), neck=(-30, -40, 0), head=(-20, -10, -26)))).key(1.75, "s", REST).event(.05, "growl").event(.86, "hit")
    # Butt: what he has left when the antlers are gone. Quicker.
    c = add("butt", 1.3, active=.6, recover=.76).key(0, _pose=REST)
    c.key(.34, "o", P(f=.5, h=.6, **dict(calm, body_p=(0, -1.2, 2.8), body=(5, 0, 0), neck=(20, 0, 0), head=(-20, 0, 0), **ears(-30)))).key(.6, "s", neck=(24, 0, 0), body_p=(0, -1.4, 3.4))
    c.key(.69, "i", P(f=-1.2, h=-1, **dict(calm, body_p=(0, -1.6, -3.4), body=(-4, 0, 0), neck=(-46, 0, 0), head=(-30, 0, 0)))).key(.76, "l").key(1.3, "s", REST).event(.05, "growl").event(.68, "hit")
    # Kick: weight on the front feet, both hind hooves out.
    c = add("kick", 1.6, active=.75, recover=.95).key(0, _pose=REST)
    c.key(.45, "o", P(f=0, h=-2, **dict(calm, body_p=(0, -2, 1), body=(3, 0, 0), neck=(-16, 0, 0), head=(-4, 34, 0), **ears(-40)))).key(.75, "s", body_p=(0, -2.3, 1.2))
    back = dict(hleg_r=(-60, 0, 4), hshin_r=(-6, 0, 0), hfoot_r=(-20, 0, 0), hleg_l=(-66, 0, -4), hshin_l=(-6, 0, 0), hfoot_l=(-20, 0, 0))
    c.key(.84, "i", dict(P(f=-1, only="f", **dict(calm, body_p=(0, -.6, -2), body=(-17, 0, 0), neck=(20, 0, 0), head=(6, 20, 0), tail1=(40, 0, 0))), **back)).key(.95, "l").key(1.25, "s", P(f=0, h=0, **dict(calm, body_p=(0, -1.6, 0)))).key(1.6, "s", REST).event(.05, "growl").event(.84, "hit")
    # Stomp: up on his hind legs, a held breath, and down.
    fold = dict(fleg_r=(66, 0, 6), fshin_r=(-86, 0, 0), ffoot_r=(-20, 0, 0), fleg_l=(52, 0, -6), fshin_l=(-96, 0, 0), ffoot_l=(-20, 0, 0))
    up = lambda k=1: dict(P(h=-2.4, only="h", **dict(calm, body_p=(0, 3.4 * k, 4 * k), body=(38 * k, 0, 0), neck=(-14 * k, 0, 0), head=(-10 * k, 0, 0), jaw=(-14, 0, 0), tail1=(-30, 0, 0), **ears(-30))), **fold)
    down = P(f=-.4, h=-.6, **dict(calm, body_p=(0, -2.6, -.8), body=(-3, 0, 0), neck=(-20, 0, 0), head=(4, 0, 0), tail1=(20, 0, 0)))
    crouch = P(**dict(calm, body_p=(0, -2.4, .6), neck=(-10, 0, 0)))
    c = add("stomp", 2.2, active=1.0, recover=1.1).key(0, _pose=REST).key(.3, "o", crouch).key(.7, "o", up()).key(.92, "s", up(1.04)).key(1.0, "i", down).key(1.5, "s").key(2.2, "s", REST).event(.05, "growl").event(1.0, "hit")
    c = add("stampede", 4.0, active=1.0, recover=2.7).key(0, _pose=REST).key(.3, "o", crouch).key(.7, "o", up()).key(.92, "s", up(1.04)).key(1.0, "i", down)
    for t in 1.567, 2.133:
        c.key(round(t - .3, 3), "o", up(.7)).key(round(t - .08, 3), "s", up(.75)).key(t, "i", down)
    c.key(2.7, "s").key(4.0, "s", REST).event(.05, "growl").event(1.0, "hit")
    # Icefall: he tosses his head at the sky, and the sky answers.
    c = add("icefall", 2.7, active=.9, recover=1.9).key(0, _pose=REST).key(.4, "o", P(**dict(calm, body_p=(0, -1.8, 0), neck=(-40, 0, 0), head=(-20, 0, 0)))).key(.9, "s", P(**dict(calm, body_p=(0, -2, 0), neck=(-46, 0, 0), head=(-24, 0, 0))))
    for i in range(4):
        t = .9 + .25 * i
        c.key(round(t + .08, 3), "i", P(**dict(calm, body_p=(0, -.7, .4), neck=(16, 0, 0), head=(30, 0, 0), jaw=(-14, 0, 0), shard=(30, 0, 0), **ears(-30)))).key(round(t + .23, 3), "o", P(**dict(calm, body_p=(0, -1.3, .2), neck=(-12, 0, 0), head=(4, 0, 0))))
    c.key(2.7, "s", REST).event(.05, "growl").event(.97, "hit")
    # Furrow: one hoof draws the line before he strikes it.
    c = add("furrow", 1.9, active=1.0, recover=1.15).key(0, _pose=REST)
    set_ = dict(calm, body_p=(0, -1.4, 1.2), neck=(-22, 0, 0), head=(-10, 0, 0), **ears(-30))
    c.key(.16, "o", P(**set_))
    base = P(**set_)
    for i in range(3):
        c.key(round(.26 + .22 * i, 3), "s", dict(base, fleg_r=(58, 0, 0), fshin_r=(-50, 0, 0), ffoot_r=(0, 0, 0))).key(round(.38 + .22 * i, 3), "i", dict(base, fleg_r=(-18, 0, 0), fshin_r=(-44, 0, 0), ffoot_r=(-10, 0, 0))).event(round(.32 + .22 * i, 3), "scrape")
    c.key(1.0, "s", dict(P(h=-1, only="h", **dict(calm, body_p=(0, .6, 1.6), body=(12, 0, 0), neck=(-8, 0, 0))), **fold)).key(1.07, "i", down).key(1.15, "l").key(1.9, "s", REST).event(.05, "growl").event(1.05, "hit")
    # Rush: he paws, his head goes down, and the gallop takes over.
    c = add("rush", 1.95, active=.95, recover=1.05).key(0, _pose=REST)
    low = dict(calm, body_p=(0, -1.8, 2), body=(-3, 0, 0), neck=(-44, 0, 0), head=(-36, 0, 0), **ears(-40))
    b2 = P(**low)
    c.key(.25, "o", b2)
    for i in range(3):
        c.key(round(.34 + .2 * i, 3), "s", dict(b2, fleg_l=(50, 0, 0), fshin_l=(-52, 0, 0), ffoot_l=(0, 0, 0))).key(round(.44 + .2 * i, 3), "i", dict(b2, fleg_l=(-20, 0, 0), fshin_l=(-44, 0, 0), ffoot_l=(-10, 0, 0))).event(round(.4 + .2 * i, 3), "scrape")
    c.key(.95, "s", b2).key(1.05, "i", P(f=-1, h=-1, **dict(low, body_p=(0, -1.2, -2)))).key(1.95, "s", REST).event(.05, "growl").event(.98, "hit")
    # Bound: gathers himself and comes down where the snow is marked.
    c = add("bound", 2.2, active=.8, recover=1.5).key(0, _pose=REST).key(.4, "o", P(f=.4, h=-1.4, **dict(calm, body_p=(0, -3.4, 1.6), body=(6, 0, 0), neck=(-14, 0, 0), **ears(-30)))).key(.8, "s", body_p=(0, -3.8, 2))
    c.key(1.0, "o", dict(calm, body=(20, 0, 0), body_p=(0, 1, 0), neck=(-6, 0, 0), hleg_r=(-50, 0, 0), hshin_r=(10, 0, 0), hfoot_r=(-20, 0, 0), hleg_l=(-42, 0, 0), hshin_l=(6, 0, 0), hfoot_l=(-20, 0, 0), **fold))
    c.key(1.35, "s", body=(-14, 0, 0), fleg_r=(40, 0, 0), fshin_r=(-10, 0, 0), fleg_l=(32, 0, 0), fshin_l=(-14, 0, 0), hleg_r=(30, 0, 0), hshin_r=(40, 0, 0), hleg_l=(26, 0, 0), hshin_l=(40, 0, 0)).key(1.5, "i", down).key(2.2, "s", REST).event(.05, "growl").event(.82, "hit").event(1.5, "land")
    m.keep_above_ground(c)
    c = add("hurt", .4, mask="auto").key(0, _pose=REST).key(.08, "o", P(**dict(calm, body_p=(0, -1.2, .8), neck=(10, 10, 0), head=(14, 6, 6), jaw=(-14, 0, 0), shard=(0, 0, 30), **ears(-30)))).key(.4, "s", REST).event(0, "hurt")
    # Toppled: down on his knees, head swinging.
    c = add("stagger", 1.6, loop=True)
    knees = dict(fleg_r=(54, 0, 4), fshin_r=(-120, 0, 0), ffoot_r=(-30, 0, 0), fleg_l=(48, 0, -4), fshin_l=(-120, 0, 0), ffoot_l=(-30, 0, 0))
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.6, 4), "l", dict(P(h=-1, only="h", **dict(calm, body_p=(0, -6.6, -1), body=(-14, 0, wave(u, 2)), neck=(-8, wave(u, 10, .25), wave(u, 6)), head=(-8, 0, wave(u, 10, .1)), jaw=(-10, 0, 0), shard=(0, 0, wave(u, 30, .2)), tail1=(-20, 0, 0))), **knees))
    m.keep_above_ground(c, steps=16)
    # He yields: sinks to his knees, lays his bare head on the snow, and breathes out.
    c = add("defeated", 3.0).key(0, _pose=P(**dict(calm, neck=(16, 0, 0), head=(20, 0, 0), jaw=(-14, 0, 0)))).key(.6, "s", P(**dict(calm, body_p=(0, -1.6, 0), neck=(0, 12, 0), head=(6, 0, 8))))
    c.key(1.2, "s", dict(P(h=-1, only="h", **dict(calm, body_p=(0, -6.4, -1), body=(-14, 0, 0), neck=(-6, 6, 0), head=(-6, 0, 0))), **knees)).key(1.9, "s", dict(calm, body_p=(0, -9.4, 0), body=(0, 0, 0), neck=(-40, 14, 0), head=(4, 0, 6), hleg_r=(70, 0, 4), hshin_r=(-100, 0, 0), hfoot_r=(20, 0, 0), hleg_l=(70, 0, -4), hshin_l=(-100, 0, 0), hfoot_l=(20, 0, 0), **dict(knees, fleg_r=(76, 0, 4), fleg_l=(70, 0, -4)), **ears(-20)))
    c.key(3.0, "s", neck=(-46, 14, 0), head=(2, 0, 8)).event(1.2, "thud").event(1.9, "thud")
    m.keep_above_ground(c)
    for c in out:
        c.raise_tail()
    return out


MODELS = [(antler, clips)]
