"""The Bramble Bully, boss of Fernreach: every thorn in the Thornworks grown into one bull round the clapper of the forest bell.
3 m at the hump. One unit here is 10 cm. Its horns are the groups horn_r and horn_l, and break off."""
from boxkit import Model, wave
from fraught import Moves, frame


def bully():
    m = Model("enemy.bramble_bully", unit=.1, palette=dict(vine="#5f9040", vine_dark="#3f6629", wood="#76533a", wood_dark="#4c3423", leaf="#e08a34", leaf_red="#c9482c", leaf_gold="#f0bd4a", thorn="#f3e2b4", eye="#ffd84a", maw="#7d2233",
                                                              bark="#8d6a48", copper="#c98a4a", copper_dark="#8b5a2c", rope="#c9342e", hoof="#33251b"))
    m.glow = ["eye"]
    frame(m, (0, 16, 2), (0, 19, -11), (0, 14.4, -14), (6.4, 24, -13), (6.4, 13, 7.6, 2.6, -7), (5.8, 12.6, 7.4, 2.6, 12), (0, 20, 16))
    coil = lambda a, b, n: lambda x, y, z: b if (int(x + 60) + int(y * 1.3) * 2 + int(z + 60)) % n == 0 else a
    m.blob("body", 0, 19.4, -4.6, 10.6, 9.4, 9.4, coil("vine", "vine_dark", 4), cell=2.1, power=2.7)
    m.blob("body", 0, 16.8, 9, 8.75, 7, 7.8, coil("vine", "vine_dark", 5), cell=2.1, power=2.7)
    # bent boughs hold the coil together, like the hoops of a barrel
    for z, w, y, h in (-10.6, 20.4, 11, 16.8), (-4.8, 22.1, 9.9, 19.4), (1.3, 19.5, 10.9, 14.9), (7.6, 17.9, 9.6, 14.7), (13.2, 14.7, 11.1, 12.1):
        m.mid("body", y, z, w, h, 1.7, "wood")
    m.mid("body", 26.9, -9.4, 12.3, 2.7, 9.7, "vine_dark")   # the hump, with its mane of leaves
    for i, (x, z) in enumerate([(-5, -9), (-1.4, -10), (2.6, -9.4), (-6, -5.4), (-2, -5.8), (2, -5.2), (5, -6.4), (-4, -1.8), (0, -1.4), (3.4, -2.2)]):
        h = 2.2 + (i * 7 % 5) * .62
        m.box("body", x - 1.2, 29.3 + i * .013, z - 1.1, 2.9, h, 2.7, ("leaf", "leaf_red", "leaf_gold")[i % 3])
    for x, y, z in (10.4, 20, -7.6), (10.9, 16.6, -1.8), (10.4, 22.8, -2), (9, 17.4, 4.9), (8.6, 20.6, 10.8), (8.2, 14.6, 11):
        m.pair("body", x, y, z, 3.1, 1.5, 1.5, "thorn")
    for z, h in (3.6, 3.6), (7, 3), (10.8, 2.6):
        m.mid("body", 23.4, z, 1.8, h, 1.8, "thorn")
    # head: a stump of a face, all brow
    m.mid("head", 14.8, -22.6, 12.4, 10, 11.6, "wood")
    m.mid("head", 22.6, -23.6, 14, 3.4, 9.4, "bark")
    m.mid("head", 25.7, -21, 9, 2, 8, "vine_dark")
    m.mid("head", 14.2, -26.4, 9.2, 5.6, 4.6, "bark")
    m.pair("head", 1.5, 16.6, -26.8, 1.9, 1.6, .8, "hoof")
    m.pair("head", 2.6, 19.6, -23.2, 3.1, 2.7, 1, "eye")
    m.pair("head", 5.9, 14.6, -21.4, 1.1, 5, 6, "vine")
    m.mid("jaw", 11.6, -25.6, 8.6, 2.7, 11, "wood_dark")
    m.mid("jaw", 14.1, -24.6, 6.8, .5, 9, "maw")
    m.pair("jaw", 2.7, 13.6, -26, 1.3, 2.2, 1.3, "thorn")
    for x, y, h in (-3.4, 27.4, 2.4), (-.6, 27.5, 3.6), (2.2, 27.4, 2.6):
        m.box("head", x, y, -19.6, 1.9, h, 2.2, "leaf_red" if h > 3 else "leaf")
    # horns: two crooked boughs, out, forward and up
    for s, k in ("r", 1), ("l", -1):
        def horn(x, y, z, w, h, d, c, g="horn_" + s, k=k):
            m.box("head", x if k > 0 else -x - w, y, z, w, h, d, c, g)
        horn(6.4, 22, -20.4, 5, 3.4, 3.6, "wood_dark")
        horn(10.6, 22.6, -21.8, 3.6, 3.4, 4.2, "bark")
        horn(12, 24.4, -25.8, 2.8, 3, 5.2, "bark")
        horn(12.2, 26.8, -28, 2.2, 4, 3, "thorn")
        horn(12.5, 30.6, -28.6, 1.5, 2.6, 1.9, "thorn")
        horn(9.2, 25.8, -20.6, 1.4, 2.4, 1.4, "thorn")
    m.pair("ear_{}", 6, 20.6, -14.2, 4.8, 2.8, 1.6, "leaf")
    m.pair("ear_{}", 10.6, 21, -14, 2.4, 1.9, 1.2, "leaf_red")
    # the clapper of the forest bell, tied at its throat with a length of red rope
    m.mid("body", 10.4, -13.6, 13, 2, 2.2, "rope")
    m.mid("bell", 9.6, -14.6, 1.9, 6.4, 1.9, "rope")
    m.mid("bell", 4.8, -14.35, 1.4, 5, 1.4, "copper_dark")
    m.blob("bell", 0, 3.7, -13.65, 2.3, 2.2, 2.3, "copper", cell=1.1)
    for p, z in ("f", -7), ("h", 12):
        x, big = (6.4, .8) if p == "f" else (5.8, 0)
        m.pair(p + "leg_{}", x - 3 - big / 2, 6.8, z - 3.4, 6 + big, 9.4, 6.8, "vine_dark")
        m.pair(p + "leg_{}", x - 3.5 - big / 2, 9.4, z - 2.2, 7 + big, 1.5, 4.4, "wood")
        m.pair(p + "shin_{}", x - 2.4, 1.9, z - 2.4, 4.8, 6.3, 4.8, "wood")
        m.pair(p + "shin_{}", x + 1.8, 5, z - .7, 1.9, 1.3, 1.3, "thorn")
        m.pair(p + "foot_{}", x - 2.9, 0, z - 3.6, 5.8, 2.7, 6.6, "hoof")
    m.mid("tail1", 18.8, 15.8, 1.8, 1.8, 8.6, "vine_dark")
    m.mid("tail1", 17.9, 23.8, 3.8, 3.6, 3.8, "leaf_gold")
    return m


def clips(m):
    ears = lambda x, z=6: dict(ear_r=(0, -x, -z), ear_l=(0, x, z))
    k = Moves(m, dict(body_p=(0, -.7, 0), body=(0, 0, 0), head=(-6, 0, 0), jaw=(0, 0, 0), bell=(0, 0, 0), tail1=(-40, 0, 0), **ears(0)))
    P, REST = k.P, k.rest
    c = k.add("idle", 3.0, loop=True)
    for i in range(25):
        u = i / 24
        c.key(round(u * 3, 4), "l", P(**dict(k.calm, body_p=(0, wave(u, .35, 0, -.9), 0), body=(0, 0, wave(u, 1)), head=(wave(u, 3, .1, -8), wave(u, 9), wave(u, 3, .2)), jaw=(wave(u, 4, .2, -5), 0, 0), bell=(wave(u, 8, 0, 0, 2), 0, wave(u, 10)), tail1=(-40, wave(u, 26, 0, 0, 2), 0), ear_r=(0, 0, wave(u, 8, 0, -8, 2)))))

    def tread(amp, down):
        return lambda u: dict(body_p=(wave(u, .4 * amp), wave(u, .5 * amp, .05, -1.3, 2), 0), body=(wave(u, 1.5 * amp, 0, 0, 2), wave(u, 2 * amp), wave(u, 3 * amp)), head=(wave(u, 3 * amp, .2, down, 2), wave(u, -4 * amp), 0), jaw=(-4, 0, 0),
                              bell=(wave(u, 16 * amp, .2, 0, 2), 0, wave(u, 12)), tail1=(-20, wave(u, 18), 0), **ears(10))
    k.gait("walk", 1.0, tread(.8, -8), phases=(0, .5, .5, 0), stride=1.7, stance=.54, lift=2.2)
    k.gait("run", .62, tread(1.2, -14), phases=(0, .5, .5, 0), stride=3.0, stance=.26, lift=4, over=1.6)

    def gallop(u):
        return dict(body_p=(0, wave(u, 1.1, .02, -2.4), 0), body=(wave(u, 5, .45, -5), 0, 0), head=(wave(u, 4, .9, -34), 0, 0), jaw=(-10, 0, 0), bell=(wave(u, 24, .2, -30), 0, 0), tail1=(26, wave(u, 12), 0), **ears(40))
    k.gait("charge", .44, gallop, phases=(.5, .6, 0, .08), stride=6, stance=.1, lift=4.6, over=3.4, toe=50)
    roar = dict(body=(9, 0, 0), body_p=(0, .2, 2), head=(34, 0, 0), jaw=(-40, 0, 0), bell=(-34, 0, 0), tail1=(20, 0, 0))
    c = k.add("alert", 1.7).key(0, _pose=REST).key(.4, "o", P(**dict(k.calm, body_p=(0, -2.6, -.6), head=(-30, 0, 0), **ears(30)))).key(.68, "e", P(**dict(k.calm, **roar)))
    for i in range(6):
        c.key(round(.78 + .1 * i, 3), "l", P(**dict(k.calm, **dict(roar, head=(34, 5 * (-1) ** i, 0), bell=(-34, 0, 24 * (-1) ** i)))))
    c.key(1.7, "s", REST).event(.6, "roar")
    # Hooks: the head drops to the far side, one horn low, then rips up and across. One for each horn.
    for name, s in ("hook_r", 1), ("hook_l", -1):
        c = k.add(name, 1.65, active=.75, recover=.95).key(0, _pose=REST)
        c.key(.45, "o", P(f=.6, h=0, **dict(k.calm, body_p=(0, -2, 2.4), body=(-3, 12 * s, -4 * s), head=(-34, 26 * s, 26 * s), jaw=(-6, 0, 0), bell=(20, 0, 20 * s), **ears(30)))).key(.75, "s", body_p=(0, -2.3, 3), head=(-38, 32 * s, 32 * s))
        c.key(.85, "i", P(f=-1.6, h=-1, **dict(k.calm, body_p=(0, 0, -3.4), body=(2, -8 * s, 4 * s), head=(20, -16 * s, -24 * s), jaw=(-20, 0, 0), bell=(50, 0, -30 * s)))).key(.95, "o", head=(28, -30 * s, -26 * s)).key(1.65, "s", REST).event(.05, "growl").event(.74, "swing").event(.84, "hit")
    # Stamp: rears high and comes down with everything. Rings run out from it.
    up = lambda a: P(only="h", h=2.4, **dict(k.calm, body=(36 * a, 0, 0), body_p=(0, 5 * a, 3), head=(-16, 0, 0), jaw=(-30, 0, 0), bell=(-36, 0, 0), tail1=(-50, 0, 0), fleg_r=(50, 0, 4), fshin_r=(-76, 0, 0), ffoot_r=(-20, 0, 0), fleg_l=(38, 0, -4), fshin_l=(-70, 0, 0), ffoot_l=(-20, 0, 0)))
    land = P(f=-1, h=-1, **dict(k.calm, body_p=(0, -3.4, -1.4), body=(-5, 0, 0), head=(-12, 0, 0), jaw=(-6, 0, 0), bell=(40, 0, 0)))
    c = k.add("stamp", 2.1, active=1.0, recover=1.2).key(0, _pose=REST).key(.3, "o", P(**dict(k.calm, body_p=(0, -2.6, .6), head=(-20, 0, 0)))).key(.68, "o", up(1)).key(.9, "s", up(1.05)).key(.96, "l", up(.72)).key(1.03, "i", land).key(1.14, "o", body_p=(0, -3.8, -1.4)).key(2.1, "s", REST).event(.1, "growl").event(1.0, "hit").event(1.0, "land")
    # Buck: hindquarters up and round, for anyone behind it.
    c = k.add("buck", 1.7, active=.8, recover=1.05).key(0, _pose=REST)
    c.key(.45, "o", P(f=.5, h=2.4, **dict(k.calm, body_p=(0, -2.8, .5), body=(6, 14, 0), head=(-10, 34, 0), tail1=(10, 0, 0), **ears(30)))).key(.8, "s", body=(8, 18, 0), head=(-10, 42, 0))
    c.key(.9, "o", P(only="f", f=-1, **dict(k.calm, body_p=(0, 1.4, -2), body=(-24, -10, 0), head=(10, -10, 0), jaw=(-20, 0, 0), bell=(40, 0, 0), tail1=(40, 0, 0), hleg_r=(-70, 0, 10), hshin_r=(16, 0, 0), hfoot_r=(-20, 0, 0), hleg_l=(-60, 0, -10), hshin_l=(16, 0, 0), hfoot_l=(-20, 0, 0)))).key(1.05, "i", P(**dict(k.calm, body_p=(0, -2, 0), body=(0, -14, 0)))).key(1.7, "s", REST).event(.05, "growl").event(.78, "swing").event(.88, "hit").event(1.05, "land")
    # Paw: horns to the ground and one great hoof raking. The rush follows.
    c = k.add("paw", 1.2, active=1.1, recover=1.13).key(0, _pose=REST)
    set_ = dict(k.calm, body_p=(0, -2, 2.4), body=(-6, 0, 0), head=(-34, 0, 0), jaw=(-5, 0, 0), bell=(20, 0, 0), tail1=(10, 0, 0), **ears(40))
    c.key(.2, "o", P(f=1, h=1, **set_))
    for i in range(3):
        rake = P(f=1, h=1, **set_)
        reach = P(only="h", h=1, **set_) | dict(fleg_l=rake["fleg_l"], fshin_l=rake["fshin_l"], ffoot_l=rake["ffoot_l"], fleg_r=(60, 0, 0), fshin_r=(-66, 0, 0), ffoot_r=(-10, 0, 0))
        back = dict(reach, fleg_r=(-20, 0, 0), fshin_r=(-60, 0, 0), ffoot_r=(-30, 0, 0), body_p=(0, -2.6, 2.8))
        c.key(round(.32 + .24 * i, 3), "s", reach).key(round(.45 + .24 * i, 3), "i", back).event(round(.38 + .24 * i, 3), "scrape")
    c.key(1.05, "s", P(f=1, h=2, **dict(set_, body_p=(0, -3, 3.4)))).key(1.2, "s").event(.05, "growl")
    # Briar: both horns driven into the ground, and held there while the thorns run.
    c = k.add("briar", 2.1, active=1.0, recover=1.4).key(0, _pose=REST).key(.4, "o", P(f=.5, h=.5, **dict(k.calm, body=(10, 0, 0), body_p=(0, .4, 2), head=(24, 0, 0), jaw=(-24, 0, 0), bell=(-30, 0, 0), **ears(-10)))).key(.72, "s", head=(30, 0, 0))
    c.key(.86, "i", P(f=-.6, h=0, **dict(k.calm, body_p=(0, -3.4, -2), body=(-9, 0, 0), head=(-46, 0, 0), jaw=(0, 0, 0), bell=(40, 0, 0), tail1=(30, 0, 0), **ears(40))))
    for i in range(5):
        c.key(round(.92 + .08 * i, 3), "l", body_p=(.25 * (-1) ** i, -3.5, -2), head=(-46, 3 * (-1) ** i, 0))
    c.key(1.4, "s", body_p=(0, -3.4, -2), head=(-46, 0, 0)).key(2.1, "s", REST).event(.05, "growl").event(.86, "land").event(1.0, "hit")
    # Shake: like a wet dog, and seeds the size of heads fly off its mane.
    c = k.add("shake", 2.6, active=.9, recover=1.9).key(0, _pose=REST).key(.4, "o", P(**dict(k.calm, body_p=(0, -2.8, 0), head=(-16, 0, 0), **ears(30))))
    for i in range(18):
        a = (4, 9)[i > 5] * (-1) ** i
        c.key(round(.5 + .08 * i, 3), "l", P(**dict(k.calm, body_p=(0, -2.4 + (.6 if i > 5 else 0), 0), body=(3, 0, a), head=(-4, a, -a * 2), jaw=(-14, 0, 0), bell=(0, 0, -a * 4), **ears(20))))
    c.key(2.6, "s", REST).event(.05, "growl").event(.9, "spit").event(.96, "hit").event(1.3, "spit").event(1.6, "spit")
    c = k.add("call", 2.4, active=1.1, recover=1.7).key(0, _pose=REST).key(.35, "o", P(**dict(k.calm, body_p=(0, -2.4, -.6), head=(-24, 0, 0)))).key(.7, "e", P(**dict(k.calm, **roar)))
    for i in range(8):
        c.key(round(.8 + .11 * i, 3), "l", P(**dict(k.calm, **dict(roar, head=(36, 7 * (-1) ** i, 0), bell=(-34, 0, 34 * (-1) ** i)))))
    c.key(2.4, "s", REST).event(.05, "inflate").event(.65, "roar").event(1.1, "hit")
    k.common(5)
    k.out.pop()
    # It does not die so much as come undone: down on its knees, over, and the coil goes slack.
    c = k.add("defeated", 2.8).key(0, _pose=P(**dict(k.calm, **roar))).key(.5, "s", P(**dict(k.calm, body_p=(1, -1.6, 0), body=(-3, 0, 6), head=(10, 14, 0), jaw=(-20, 0, 0), bell=(0, 0, -30))))
    kneel = dict(k.calm, body_p=(0, -7, -1), body=(-10, 0, 4), head=(-10, -8, 0), jaw=(-10, 0, 0), bell=(30, 0, 0), fleg_r=(30, 0, 8), fshin_r=(-110, 0, 0), ffoot_r=(-20, 0, 0), fleg_l=(30, 0, -8), fshin_l=(-110, 0, 0), ffoot_l=(-20, 0, 0))
    limp = dict(jaw=(-16, 0, 0), bell=(0, 0, 60), tail1=(-20, 0, 0), **{f"{p}leg_{s}": (x, 0, z) for p, x in (("f", 24), ("h", -20)) for s, z in (("r", 12), ("l", -4))},
                **{f"{p}shin_{s}": (-30 if p == "f" else 24, 0, 0) for p in "fh" for s in "rl"}, **{f"{p}foot_{s}": (0, 0, 0) for p in "fh" for s in "rl"})
    c.key(1.0, "i", P(only="h", h=1, **kneel)).key(1.4, "s", body_p=(0, -7.4, -1), head=(8, 10, 6)).key(1.95, "i", limp, body=(0, 0, 84), body_p=(4, -9, 0), head=(4, 0, -16)).key(2.08, "o", body_p=(4, -8, 0)).key(2.2, "i", body_p=(4, -9, 0)).key(2.8, "s", head=(-4, 0, -24)).event(1.0, "land").event(1.95, "thud")
    return k.done()


MODELS = [(bully, clips)]
