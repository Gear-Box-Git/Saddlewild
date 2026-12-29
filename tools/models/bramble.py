"""The brambles of Fernreach that got up and walked: the thornling, the sower that throws its seed, and the knight, which is
an old suit of armour with nobody in it but thorns."""
import hero
from boxkit import Clip, Model, wave
from fraught import Moves, frame

GREEN = dict(vine="#5f9040", vine_dark="#416a2a", leaf="#7fa63c", leaf_red="#c8662c", wood="#6b4a2e", wood_dark="#47301e", thorn="#f0d9a0", berry="#d23a4e", eye="#ffd84a", pupil="#2a1a12")


def thornling(sower=False):
    m = Model("enemy.thornling_sower" if sower else "enemy.thornling", rig="enemy.thornling", palette=dict(GREEN))
    if sower:
        m.palette.update(vine="#7a5a86", vine_dark="#543d60", leaf="#b98ab0", pod="#e8b04a", pod_dark="#b57c2c")
    frame(m, (0, 8, 0), (0, 9, -3), (0, 7, -4), (3, 15, -2), (4, 5, 3, 1.1, -3.6), (4, 5, 3, 1.1, 4), (0, 8, 6))
    m.glow = ["eye"]
    # a ball of coiled stems: it rolls on this
    m.blob("body", 0, 9, .65, 6.8, 5.6, 6.6, lambda x, y, z: "vine_dark" if (int(x + 40) + int(y * 1.4) + int(z + 40)) % 5 == 0 else "vine", cell=1.5, power=2.7)
    for y, w, d in (6.3, 14.4, 11.3), (11.3, 13.3, 10.7):
        m.mid("body", y, .6 - d / 2, w, 1.2, d, "wood")
    for x, y, z, w, h, d in (6.6, 9, -2, 2.4, 1, 1), (6.6, 7.6, 3, 2.4, 1, 1), (3.6, 14, 2, 1, 2.2, 1), (1, 14.2, -1.2, 1, 2, 1), (4.4, 13.4, -2, 1, 2, 1), (2.4, 9.8, 6.9, 1, 1, 2.2):
        m.pair("body", x, y, z, w, h, d, "thorn")
    # face: a split in the coil, with two lights in it
    m.mid("head", 7.6, -7.6, 10.9, 6.6, 3.8, "vine")
    m.mid("head", 13.8, -8.4, 11.6, 1.6, 5, "wood")
    m.pair("head", 1.2, 9.4, -7.9, 3, 3.2, .7, "eye")
    m.pair("head", 1.9, 9.8, -8.2, 1.4, 1.9, .8, "pupil")
    m.mid("jaw", 4.4, -7.5, 9.8, 2.8, 3.9, "vine_dark")
    for x in -4, -1.9, .9, 3:
        m.box("jaw", x, 6.6, -7.9, 1, 1.5, .8, "thorn")
    for x in -2.9, 1.9:
        m.box("head", x, 6.6, -8, 1, 1.3, .8, "thorn")
    # two leaves for ears, red at the tips as everything here turns
    for s, x in ("r", 1), ("l", -1):
        a = lambda w, lx: lx if x > 0 else -lx - w
        m.box("ear_" + s, a(1, 2.8), 14.6, -2.6, 1, 2.4, 1, "vine_dark")
        m.box("ear_" + s, a(3.6, 1.8), 16.6, -2.9, 3.6, 3, 1.2, "leaf")
        m.box("ear_" + s, a(2.4, 2.6), 19.6, -2.8, 2.4, 2, 1, "leaf_red")
    m.mid("bell", 4.2, -8.4, 1.6, 2.4, 1.6, "berry")
    for p, z in ("f", -3.6), ("h", 4):
        m.pair(p + "leg_{}", 2.8, 2.4, z - 1.2, 2.4, 4.6, 2.4, "wood")
        m.pair(p + "shin_{}", 2.9, .9, z - 1.1, 2.2, 2.6, 2.2, "wood_dark")
        m.pair(p + "foot_{}", 2.3, 0, z - 2.4, 3.4, 1.2, 3.8, "wood")
    m.mid("tail1", 7.2, 6.6, 1.8, 1.8, 4, "vine_dark")
    m.mid("tail1", 7.6, 10.4, 3, 1, 3.4, "leaf_red")
    if sower:
        # a flower head of seed pods on a stalk, held over its back
        m.mid("body", 13.8, 1, 2.6, 5, 2.6, "wood")
        m.blob("body", 0, 20.4, 2.2, 5.2, 2.8, 5.2, lambda x, y, z: "pod_dark" if y < 19 else "pod", cell=1.3, power=2.4)
        for x, z in (-3, 0), (1.6, -2), (1.4, 3.4), (-2.2, 4), (-.6, .8):
            m.box("body", x, 22.7, z, 1.5, 1.6, 1.5, "berry")
    return m


def thornling_clips(m):
    ears = lambda x, z=10: dict(ear_r=(x, 0, -z), ear_l=(x, 0, z))
    k = Moves(m, dict(body_p=(0, -.4, 0), body=(0, 0, 0), head=(0, 0, 0), jaw=(-4, 0, 0), bell=(0, 0, 0), tail1=(10, 0, 0), **ears(0)))
    P, REST = k.P, k.rest
    c = k.add("idle", 1.8, loop=True)
    for i in range(25):
        u = i / 24
        c.key(round(u * 1.8, 4), "l", P(**dict(k.calm, body_p=(0, wave(u, .35, 0, -.8, 2), 0), body=(0, 0, wave(u, 3)), head=(wave(u, 3, .2), wave(u, 10), wave(u, 6, .1)), jaw=(wave(u, 4, .1, -6, 2), 0, 0), ear_r=(wave(u, 10, .2), 0, -10), ear_l=(wave(u, 10, .5), 0, 10), bell=(0, 0, wave(u, 14, .3)), tail1=(10, wave(u, 24, 0, 0, 2), 0))))

    def scuttle(amp, lean):
        return lambda u: dict(body_p=(0, wave(u, .5 * amp, .05, -.9, 2), 0), body=(lean, wave(u, 6 * amp), wave(u, 7 * amp, .25)), head=(wave(u, 4 * amp, .2, 0, 2), 0, 0), jaw=(wave(u, 5, .1, -8, 2), 0, 0),
                              bell=(wave(u, 20 * amp, .2, 0, 2), 0, 0), tail1=(12, wave(u, 20), 0), **ears(-20 * amp))
    k.gait("walk", .34, scuttle(.8, 0), phases=(0, .5, .5, 0), stride=.36, stance=.5, lift=1.3)
    k.gait("run", .24, scuttle(1, -5), phases=(0, .5, .5, 0), stride=1.0, stance=.16, lift=2, over=1.2)
    tuck = dict(head=(0, 0, 0), jaw=(0, 0, 0), bell=(-60, 0, 0), tail1=(80, 0, 0), fleg_r=(60, 0, 0), fleg_l=(60, 0, 0), fshin_r=(-120, 0, 0), fshin_l=(-120, 0, 0), ffoot_r=(0, 0, 0), ffoot_l=(0, 0, 0), hleg_r=(-60, 0, 0), hleg_l=(-60, 0, 0), hshin_r=(120, 0, 0), hshin_l=(120, 0, 0), hfoot_r=(0, 0, 0), hfoot_l=(0, 0, 0), **ears(-100, 0))
    c = k.add("charge", .36, loop=True, stride=2.6)       # rolled up and bowling along
    for i in range(13):
        c.key(round(.03 * i, 3), "l", dict(tuck, body_p=(0, -.4, 0), body=(-30 * i, 0, 0)))
    c.event(0, "scrape").event(.18, "scrape")
    c = k.add("alert", .6).key(0, _pose=REST).key(.12, "o", P(**dict(k.calm, body_p=(0, -1.8, .4), **ears(-50)))).key(.26, "e", dict(k.calm, body_p=(0, 3, 0), body=(10, 0, 0), head=(14, 0, 0), jaw=(-34, 0, 0), fleg_r=(20, 0, 14), fleg_l=(20, 0, -14), hleg_r=(-20, 0, 14), hleg_l=(-20, 0, -14), **ears(20)))
    c.key(.42, "i", P(**dict(k.calm, body_p=(0, -1.6, 0)))).key(.6, "s", REST).event(.14, "chirp").event(.42, "land")
    # Snap: leans right back with its mouth open, then throws the whole ball forward.
    c = k.add("snap", .95, active=.48, recover=.64).key(0, _pose=REST)
    c.key(.28, "o", P(f=.5, h=0, **dict(k.calm, body_p=(0, -.6, 2.6), body=(18, 0, 0), head=(16, 0, 0), jaw=(-44, 0, 0), bell=(-30, 0, 0), tail1=(-10, 0, 0), **ears(30)))).key(.48, "s", body_p=(0, -.7, 3), jaw=(-50, 0, 0))
    c.key(.55, "i", P(f=-1.5, h=-1, **dict(k.calm, body_p=(0, -.5, -3.6), body=(-14, 0, 0), head=(-4, 0, 0), jaw=(4, 0, 0), bell=(40, 0, 0), **ears(-50)))).key(.66, "s").key(.95, "s", REST).event(.04, "growl").event(.54, "hit")
    # Curl: draws in legs and leaves, and spins on the spot, faster, before it lets go.
    c = k.add("curl", .95, active=.85, recover=.88).key(0, _pose=REST).key(.2, "o", dict(tuck, body=(0, 0, 0), body_p=(0, .6, 1)))
    c.key(.45, "i", body=(-360, 0, 0), body_p=(0, -.4, 1.6)).key(.65, "l", body=(-720, 0, 0), body_p=(0, -.4, 2)).key(.8, "l", body=(-1080, 0, 0)).key(.95, "l", body=(-1440, 0, 0), body_p=(0, -.4, 0)).event(.05, "growl").event(.3, "scrape").event(.5, "scrape").event(.68, "scrape").event(.8, "scrape")
    # Fling: squats, swells, and bucks; what it throws comes off the crown.
    c = k.add("fling", 1.3, active=.7, recover=.85).key(0, _pose=REST)
    c.key(.35, "o", P(**dict(k.calm, body_p=(0, -2, 1), body=(-14, 0, 0), head=(6, 0, 0), jaw=(-6, 0, 0), **ears(-60))))
    for i in range(4):
        c.key(round(.42 + .07 * i, 3), "l", P(**dict(k.calm, body_p=(0, -2.2, 1), body=(-14, 0, 5 * (-1) ** i), head=(6, 0, 0), **ears(-60)))).event(round(.42 + .07 * i, 3), "scrape")
    c.key(.7, "s", P(**dict(k.calm, body_p=(0, -2.3, 1.2), body=(-16, 0, 0), head=(6, 0, 0), **ears(-60)))).key(.78, "o", P(only="h", **dict(k.calm, body_p=(0, .8, -.6), body=(26, 0, 0), head=(10, 0, 0), jaw=(-30, 0, 0), fleg_r=(24, 0, 8), fshin_r=(-30, 0, 0), ffoot_r=(0, 0, 0), fleg_l=(24, 0, -8), fshin_l=(-30, 0, 0), ffoot_l=(0, 0, 0), **ears(40)))).key(1.3, "s", REST).event(.05, "inflate").event(.7, "spit").event(.74, "hit")
    k.common(1)
    return k.done()


def knight():
    m = Model("enemy.bramble_knight", unit=.066, palette=dict(GREEN, steel="#8d9a9c", steel_dark="#616e72", steel_light="#b6c2c0", rust="#a65a34", gold="#d9a944", void="#1a1714", cloth="#8c3340", cloth_dark="#64222e"))
    m.palette.pop("pupil")
    m.glow = ["eye"]
    hero.skeleton(m)
    m.blink = None
    m.pair("thigh_{}", .5, 4.6, -2.2, 4.4, 4.9, 4.4, "vine_dark")
    m.pair("thigh_{}", .25, 5.6, -2.6, 4.9, 2.6, 3.4, "steel")
    m.pair("shin_{}", .4, 2, -2.4, 4.6, 3.8, 4.8, "steel_dark")
    m.pair("shin_{}", .9, 4.8, -3.1, 3.6, 1.8, 1.4, "gold")
    m.pair("foot_{}", .2, 0, -3.6, 5, 2.6, 6.4, "steel")
    m.mid("hips", 8.2, -3, 10.8, 2.2, 6, "vine")
    m.mid("hips", 4.6, -3.7, 12, 4, 7.4, "steel_dark")     # tassets
    m.mid("hips", 3.4, -4, 4.4, 6, .8, "cloth")
    m.mid("hips", 3.4, 3.4, 8, 6.4, .9, "cloth_dark")
    m.mid("chest", 10.2, -3.5, 12, 1.5, 7, "wood")
    m.mid("chest", 11.6, -3.6, 12.6, 6.4, 7.2, "steel")
    m.mid("chest", 12.4, -4.3, 8.4, 4.8, .8, "steel_light")
    m.mid("chest", 13, -4.7, 1.4, 4.4, .6, "gold")
    m.box("chest", 2, 12, -4.75, 3.2, 1, .8, "rust")
    m.mid("chest", 17.8, -2.8, 9, 1.2, 5.6, "vine_dark")   # thorns where a neck should be
    # brambles have burst the plates on the left, and stand up behind like a banner
    m.box("chest", -7.1, 11.8, -4.2, 3, 3, 8, "vine")
    m.box("chest", -7.5, 12.8, -1, 1, 1, 1, "thorn")
    m.box("chest", -4.4, 10.6, 3.3, 2, 14, 2, "vine")
    m.box("chest", -6.4, 23.4, 3.4, 4, 1.8, 1.6, "vine")
    m.box("chest", -8.2, 24.4, 3, 3, 3.4, 2.4, "leaf_red")
    m.box("chest", -4.9, 18, 5, 1, 1, 1.6, "thorn")
    m.box("chest", 1.4, 11.4, 3.3, 2, 16.6, 2, "vine_dark")
    m.box("chest", 2.6, 26.8, 3, 4, 3, 2.4, "leaf")
    m.box("chest", 3.2, 20, 4, 1.6, 1, 1, "thorn")
    m.pair("arm_{}", 5.6, 12.2, -1.8, 3.4, 4.6, 3.6, "vine_dark")
    m.pair("arm_{}", 5, 14.4, -3.2, 5.6, 3.8, 6.4, "steel")
    m.pair("arm_{}", 5.4, 18.2, -2.4, 4.4, 1, 4.8, "steel_light")
    m.box("arm_r", 7, 19, -.8, 1.4, 2.4, 1.4, "thorn")
    m.box("arm_r", 9.9, 16.6, -.6, 2, 1.2, 1.2, "thorn")
    m.pair("fore_{}", 5.3, 8.9, -2.3, 4, 4, 4.6, "steel_dark")
    m.pair("fore_{}", 5.1, 11.2, -2.6, 4.4, 1.2, 5.2, "gold")
    m.pair("hand_{}", 5.4, 6.6, -2, 3.6, 2.7, 4, "steel")
    # a bucket helm, dark inside, with two lights and a crown of leaves
    m.mid("head", 18.6, -5.4, 10.4, 10.6, 10.6, "steel")
    m.mid("head", 29.2, -4.2, 8, 1.5, 8.2, "steel_dark")
    m.mid("head", 18.2, -5.9, 11.2, 1.6, 11.6, "steel_dark")
    m.mid("head", 23.8, -5.8, 9, 2.6, .9, "void")
    m.mid("head", 19.8, -6, 1.6, 10, .9, "gold")
    m.pair("head", 1.5, 24.3, -6.05, 2, 1.6, .6, "eye")
    for x, h in (-4.6, 4.4), (-2, 3), (1.2, 5), (3.6, 3.4):
        m.box("head", x, 30.1, -1.6, 1.3, h, 1.3, "vine")
        m.box("head", x - .8, 30.1 + h, -2.2 + h * .1, 2.9, 1.8, 2.6, "leaf_red" if h > 4 else "leaf")
    # greatsword along -Z from the hanging hand, its edge grown with thorns
    m.box("hand_r", 6.4, 7.3, -3, 1.6, 1.6, 8.4, "wood_dark")
    m.box("hand_r", 6, 6.9, 5.2, 2.4, 2.4, 2, "gold")
    m.box("hand_r", 6.2, 3.4, -4.8, 2, 9.4, 2, "gold")
    m.box("hand_r", 6.7, 6.1, -25, 1, 4, 20.4, "steel_light")
    m.box("hand_r", 6.5, 7.4, -23, 1.4, 1.4, 18.4, "steel_dark")
    m.box("hand_r", 6.75, 6.8, -27.4, .9, 2.6, 2.6, "steel_light")
    for z in -21, -16, -11:
        m.box("hand_r", 6.75, 4.6, z, .9, 1.7, 1.4, "thorn")
    m.box("hand_r", 6.4, 5.8, -9.6, 1.6, 4.6, 1.4, "vine")
    m.box("hand_r", 6.4, 5.8, -18.6, 1.6, 4.6, 1.4, "vine")
    # the shield is a woven hurdle of bramble: what the guard is made of, so it goes when the guard is broken
    m.box("fore_l", -11, 3.5, -5.4, 1.6, 15.5, 11.4, "wood", "guard")
    for y in 4.4, 8, 11.6, 15.2:
        m.box("fore_l", -11.9, y, -6, 2, 1.8, 12.6, "vine", "guard")
    for y, z in (6.4, -3.6), (6.4, 3), (10, -.4), (13.6, -3.6), (13.6, 3):
        m.box("fore_l", -13.4, y, z, 2.6, 1.2, 1.2, "thorn", "guard")
    m.box("fore_l", -12.6, 9.2, -1.2, 1.4, 2.8, 2.8, "berry", "guard")
    return m


def gardener():
    """The Head Gardener of the Thornworks: a knight in an apron and a straw hat, still pruning."""
    m = knight()
    m.id, m.rig = "enemy.head_gardener", "enemy.bramble_knight"
    m.palette.update(steel="#b8763f", steel_dark="#7f4b28", steel_light="#dc9c58", rust="#4f7a54", cloth="#3f6e5c", cloth_dark="#2c5145", straw="#e3bd62", straw_dark="#b98d3c", ribbon="#8c3340")
    m.mid("hips", 2, -4.5, 9.4, 9.8, .8, "cloth")           # the apron
    m.mid("chest", 11.6, -5, 7.2, 5.6, .6, "cloth")
    m.box("hips", 1.2, 5, -4.9, 2.6, 2.6, .5, "straw_dark")
    m.mid("head", 29.6, -10.4, 20.8, 1.2, 20.8, "straw")    # the hat
    m.mid("head", 30.8, -5.6, 11.2, 3.6, 11.2, "straw_dark")
    m.mid("head", 34.4, -5, 10, 1.4, 10, "straw")
    m.mid("head", 30.9, -5.9, 11.8, 1.3, 11.8, "ribbon")
    m.box("head", 4.7, 31.1, -4.6, 2.4, 6, 1.2, "leaf_red")
    return m


def knight_clips(m):
    guard = dict(arm_r=(-10, 0, 16), fore_r=(52, 0, 0), hand_r=(-20, 0, 0), arm_l=(34, 26, -8), fore_l=(48, 0, 0), hand_l=(0, 0, 0))
    out = hero.moves(m, ("idle", "walk", "run"))
    for c in out:
        c.length, slow = round(c.length * 1.35, 3), 1.35     # heavier than a person, and slower with it
        c.keys = [(round(t * slow, 4), e, dict(p, **guard)) for t, e, p in c.keys]
        c.keys[-1] = (c.length, *c.keys[-1][1:])
        c.events = [(round(t * slow, 3), n, f) for t, n, f in c.events]

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c
    P = lambda r=2, l=-2, **pose: hero.plant(m, pose, r, l)
    REST = P(1, -1, body_p=(0, -.4, 0), body=(0, 0, 0), hips=(0, -6, 0), chest=(-2, 0, 0), head=(1, 6, 0), **guard)
    c = add("alert", 1.0).key(0, _pose=REST).key(.3, "o", P(2, -2, body_p=(0, -1, 0), hips=(0, 0, 0), chest=(-16, 0, 0), head=(-14, 0, 0), **guard)).key(.55, "o", P(3, -3, body_p=(0, -.4, .6), chest=(10, 0, 0), head=(12, 0, 0), **dict(guard, arm_r=(150, 0, 30), fore_r=(20, 0, 0), hand_r=(-10, 0, 0)))).key(.75, "s", head=(14, 8, 0)).key(1.0, "s", REST).event(.5, "roar")
    # Cleave: over the shoulder in both senses, and slow enough to walk round.
    c = add("cleave", 1.6, active=.85, recover=1.05).key(0, _pose=REST)
    c.key(.45, "o", P(4, -4, body_p=(0, -.6, 2), hips=(4, -12, 0), chest=(14, -20, 0), head=(-6, 26, 0), arm_r=(170, 0, 8), fore_r=(12, 0, 0), hand_r=(-70, 0, 0), arm_l=(60, 20, -10), fore_l=(30, 0, 0))).key(.85, "s", body_p=(0, -.5, 2.6), chest=(18, -24, 0), arm_r=(178, 0, 8), fore_r=(20, 0, 0))
    c.key(.95, "i", P(6, -6, body_p=(0, -3.6, -2.6), hips=(-10, 6, 0), chest=(-34, 12, 0), head=(24, -12, 0), arm_r=(62, 0, 0), fore_r=(6, 0, 0), hand_r=(-32, 0, 0), arm_l=(-20, 0, -24), fore_l=(40, 0, 0))).key(1.15, "s", body_p=(0, -3.8, -2.6)).key(1.6, "s", REST).event(.05, "growl").event(.85, "swing").event(.95, "hit").event(.96, "land")
    # Reap: from the far side, level, all the way round.
    c = add("reap", 1.35, active=.62, recover=.84).key(0, _pose=REST)
    c.key(.36, "o", P(-3, 3, body_p=(0, -2, .8), hips=(0, 26, 0), chest=(-6, 50, 4), head=(6, -66, 0), arm_r=(74, 60, 10), fore_r=(24, 0, 0), hand_r=(-50, 0, 60), arm_l=(20, 0, -40), fore_l=(40, 0, 0))).key(.62, "s", chest=(-6, 56, 4))
    c.key(.68, "l", P(0, 0, body_p=(0, -2.4, -.8), hips=(0, 0, 0), chest=(-10, 8, 0), head=(6, -8, 0), arm_r=(70, 6, 30), fore_r=(8, 0, 0), hand_r=(-56, 0, 70), arm_l=(10, 0, -50), fore_l=(30, 0, 0)))
    c.key(.8, "o", P(3, -3, body_p=(0, -2.2, -1), hips=(0, -28, 0), chest=(-8, -52, -6), head=(6, 62, 0), arm_r=(44, -20, 70), fore_r=(6, 0, 0), hand_r=(-30, 0, 70))).key(1.35, "s", REST).event(.04, "growl").event(.6, "swing").event(.69, "hit")
    # Plant: the sword goes into the ground point first, and thorns run out along it.
    c = add("plant", 1.8, active=1.0, recover=1.2).key(0, _pose=REST)
    c.key(.4, "o", P(3, -3, body_p=(0, 0, 1), chest=(12, 0, 0), head=(-10, 0, 0), arm_r=(150, 0, -10), fore_r=(30, 0, 0), hand_r=(-150, 0, 0), arm_l=(150, 0, 10), fore_l=(30, 0, 0))).key(.72, "s", body_p=(0, .2, 1.4), arm_r=(160, 0, -10), arm_l=(160, 0, 10))
    c.key(.84, "i", P(5, -5, body_p=(0, -3.4, -.6), hips=(-6, 0, 0), chest=(-22, 0, 0), head=(16, 0, 0), arm_r=(74, 0, -12), fore_r=(20, 0, 0), hand_r=(-150, 0, 0), arm_l=(74, 0, 12), fore_l=(20, 0, 0)))
    for i in range(3):
        c.key(round(.89 + .05 * i, 3), "l", body_p=(.2 * (-1) ** i, -3.5, -.6))
    c.key(1.25, "s", body_p=(0, -3.4, -.6)).key(1.8, "s", REST).event(.05, "growl").event(.84, "land").event(1.0, "hit")
    c = add("hurt", .36, mask="auto").key(0, _pose=REST).key(.07, "o", P(2, -2, body_p=(0, -.8, 1.4), chest=(8, 12, 4), head=(6, 10, 8), **guard)).key(.36, "s", REST).event(0, "hurt")
    c = add("stagger", 1.4, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.4, 4), "l", P(3, -3, body_p=(wave(u, .7), -2.4, 0), chest=(-22, wave(u, 10), wave(u, 7, .2)), head=(-10, wave(u, 20, .15), wave(u, 12, .3)), arm_r=(wave(u, 8, 0, 12), 0, 20), fore_r=(12, 0, 0), hand_r=(-26, 0, 0), arm_l=(wave(u, 8, .5, 12), 0, -22), fore_l=(16, 0, 0), hand_l=(0, 0, 0)))
    # Defeat: what held it up lets go, and the armour sits down in a heap.
    c = add("defeated", 1.5).key(0, _pose=REST).key(.25, "o", P(2, -2, body_p=(0, .4, 1), chest=(14, 0, 0), head=(20, 0, 0), arm_r=(60, 0, 50), fore_r=(20, 0, 0), arm_l=(60, 0, -50), fore_l=(20, 0, 0)))
    down = dict(body_p=(0, -7.2, 2), body=(0, 0, 0), hips=(-10, 0, 0), chest=(-40, 6, 6), head=(-34, 10, 14), arm_r=(20, 0, 24), fore_r=(6, 0, 0), hand_r=(22, 0, 0), arm_l=(20, 0, -24), fore_l=(6, 0, 0), thigh_r=(80, 0, 26), shin_r=(-20, 0, 0), foot_r=(0, 0, 0), thigh_l=(80, 0, -26), shin_l=(-20, 0, 0), foot_l=(0, 0, 0))
    c.key(.7, "i", down).key(.8, "o", body_p=(0, -6.4, 2)).key(.92, "i", body_p=(0, -7.2, 2)).key(1.5, "s", chest=(-48, 6, 8), head=(-44, 10, 18), hand_r=(32, 0, 0)).event(.7, "thud").event(.92, "scrape")
    for c in out:
        if c.name == "defeated":
            m.keep_above_ground(c)
    return out


MODELS = [(thornling, thornling_clips), (lambda: thornling(sower=True), None), (knight, knight_clips), (gardener, None)]
