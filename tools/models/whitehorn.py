"""The creatures of Whitehorn: the ice shard, the fraught wolf, the frost archer and the snow ogre. The Pale Antler has a file of his own."""
import bruiser
import hero
from boxkit import Clip, Model, wave
from fraught import MARKS, Moves, frame, half_bell


# ---------------------------------------------------------------- the wolf
def wolf():
    m = Model("enemy.fraught_wolf", palette=dict(MARKS, coat="#a4aebd", coat_dark="#6b7587", cream="#e6e9ee", nose="#232833", paw="#4a5264", tooth="#fffdf0", ear="#c98f8b"))
    frame(m, (0, 14, 1), (0, 18, -9), (0, 15.4, -13), (3, 23, -10.5), (3.2, 11, 6, 1.8, -6), (3.2, 11.4, 6.6, 1.8, 8), (0, 16, 11))
    m.mid("body", 9.6, -9, 9.6, 10, 9.4, "coat")            # deep chest, narrow waist
    m.mid("body", 11, .4, 8, 7.4, 6.2, "coat")
    m.mid("body", 10.4, 6.4, 8.8, 8.2, 5.6, "coat")
    m.mid("body", 8.9, -8.4, 7.4, 1.6, 8, "cream")
    m.mid("body", 18.45, -6, 6.8, 1.2, 17, "coat_dark")
    m.mid("body", 11.4, -10.6, 11, 8.4, 3.4, "cream")       # ruff
    for i, h in enumerate((3.6, 4.4, 4, 3.2, 2.6, 2)):
        m.mid("body", 19.5, -8.4 + 2.9 * i, 2.2, h, 2, "hackle" if i % 2 else "hackle_dark", "fraught")
    m.mid("body", 12.6, -11.6, 11.8, 1.4, 3.6, "cord", "fraught")
    half_bell(m, 12.4, -11.9)
    m.mid("head", 16.2, -16.4, 9, 7.2, 8, "coat")
    m.mid("head", 23.4, -15, 6.8, .9, 6, "coat_dark")
    m.pair("head", 4.4, 15.6, -14.4, 1, 5.2, 4.6, "cream")
    m.mid("head", 16.6, -21.4, 4.8, 3.2, 5.2, "coat")
    m.mid("head", 19.4, -20.8, 2.6, .9, 5, "coat_dark")
    m.mid("head", 18, -22, 2.4, 1.6, 1, "nose")
    m.pair("head", 1.3, 15.4, -20.7, 1, 1.6, 1, "tooth")
    m.mid("jaw", 14.7, -20.4, 4, 1.7, 7.6, "cream")
    m.pair("jaw", 1.05, 16, -19.7, .8, 1.1, .8, "tooth")
    m.pair("head", 1.5, 19.6, -17, 2.4, 2.4, .8, "eye", "fraught")
    m.pair("head", 2, 20.2, -17.3, 1.1, 1.2, 1, "pupil")
    m.pair("ear_{}", 1.6, 22.6, -11.6, 3, 3, 1.8, "coat")
    m.pair("ear_{}", 2, 25.6, -11.4, 2, 1.8, 1.4, "coat_dark")
    m.pair("ear_{}", 2.2, 23, -11.9, 1.8, 2, .5, "ear")
    for p, z, top in ("f", -6, 9.4), ("h", 8, 10):
        m.pair(p + "leg_{}", 1.7, 5.4, z - 1.9, 3.1, top - 4, 3.9 + (p == "h") * 1.4, "coat")
        m.pair(p + "shin_{}", 2, 1.5, z - 1.3, 2.4, 4.6, 2.6, "coat_dark")
        m.pair(p + "foot_{}", 1.7, 0, z - 2.7, 3, 1.8, 4.2, "paw")
    m.mid("tail1", 13.6, 11, 3.6, 3.8, 7, "coat")
    m.mid("tail1", 13.3, 17.2, 4.4, 4.2, 4, "coat_dark")
    m.mid("tail1", 13.8, 21.2, 3, 3, 1.8, "cream")
    return m


def wolf_clips(m):
    ears = lambda x, z=6: dict(ear_r=(x, 0, -z), ear_l=(x, 0, z))
    k = Moves(m, dict(body_p=(0, -1.2, 0), body=(-2, 0, 0), head=(-8, 0, 0), jaw=(0, 0, 0), bell=(0, 0, 0), tail1=(-34, 0, 0), **ears(-6)))
    P, REST = k.P, k.rest
    c = k.add("idle", 2.4, loop=True)
    for i in range(25):
        u = i / 24
        c.key(round(u * 2.4, 4), "l", P(**dict(k.calm, body_p=(0, wave(u, .25, 0, -1.3, 2), 0), head=(wave(u, 3, .1, -9, 2), wave(u, 16), 0), jaw=(wave(u, 3, 0, -4, 6), 0, 0), ear_r=(-6, wave(u, 14, .1), -6), bell=(0, 0, wave(u, 6, 0, 0, 2)), tail1=(-34, wave(u, 10), 0))))

    def trot(amp, down):
        return lambda u: dict(body_p=(0, wave(u, .5 * amp, .05, -1.8, 2), 0), body=(-3, 0, wave(u, 2 * amp)), head=(wave(u, 3 * amp, .2, down, 2), 0, 0), jaw=(-6, 0, 0), bell=(wave(u, 16 * amp, .2, -8, 2), 0, 0), tail1=(-24, wave(u, 12), 0), **ears(-16))

    def lope(u):
        return dict(body_p=(0, wave(u, 1.3, .02, -2), 0), body=(wave(u, 8, .43, -2), 0, 0), head=(wave(u, -7, .4, -6), 0, 0), jaw=(-12, 0, 0), bell=(wave(u, 24, .2, -36), 0, 0), tail1=(wave(u, 12, .3, 4), 0, 0), **ears(-50))
    k.gait("walk", .62, trot(.7, -14), phases=(0, .5, .5, 0), stride=.8, stance=.5, lift=1.8)
    k.gait("run", .36, lope, phases=(.5, .6, 0, .08), stride=1.8, stance=.13, lift=3.6, over=3, toe=60)
    c = k.add("alert", .7).key(0, _pose=REST).key(.2, "o", P(**dict(k.calm, body_p=(0, -2.4, .8), body=(-6, 0, 0), head=(-4, 0, 0), jaw=(-14, 0, 0), **ears(-50)))).key(.45, "s", jaw=(-24, 0, 0), head=(4, 0, 0)).key(.7, "s", REST).event(.1, "growl")
    # Bite: the whole beast rocks back on its haunches with its lips off its teeth.
    c = k.add("bite", .95, active=.5, recover=.66).key(0, _pose=REST)
    c.key(.3, "o", P(f=.6, h=.4, **dict(k.calm, body_p=(0, -2.6, 3), body=(6, 0, 0), head=(14, 0, 0), jaw=(-30, 0, 0), tail1=(-50, 0, 0), **ears(-60)))).key(.5, "s", body_p=(0, -2.9, 3.6), jaw=(-36, 0, 0))
    c.key(.58, "i", P(f=-2, h=-1.4, **dict(k.calm, body_p=(0, -1.2, -4.4), body=(-3, 0, 0), head=(-10, 0, 0), jaw=(-2, 0, 0), bell=(40, 0, 0), tail1=(0, 0, 0), **ears(-30)))).key(.66, "s", head=(-4, 0, 14)).key(.95, "s", REST).event(.05, "growl").event(.57, "hit")
    # Tear: a second bite from the side, straight after the first.
    c = k.add("tear", .95, active=.42, recover=.58).key(0, _pose=REST)
    c.key(.22, "o", P(f=.4, h=0, **dict(k.calm, body_p=(1, -2.4, 1.6), body=(0, 14, -6), head=(4, 26, 24), jaw=(-32, 0, 0), **ears(-60)))).key(.42, "s", head=(6, 30, 28), jaw=(-38, 0, 0))
    c.key(.5, "i", P(f=-1.6, h=-1, **dict(k.calm, body_p=(-1, -1.6, -3.6), body=(-3, -14, 6), head=(-6, -26, -24), jaw=(-2, 0, 0), bell=(30, 0, 20), **ears(-30)))).key(.58, "s", head=(-6, -34, -10)).key(.95, "s", REST).event(.04, "growl").event(.49, "hit")
    # Spring: belly to the snow, then in the air.
    c = k.add("spring", 1.25, active=.65, recover=.98).key(0, _pose=REST)
    low = dict(k.calm, body=(-5, 0, 0), body_p=(0, -5, 2.6), head=(4, 0, 0), jaw=(-12, 0, 0), tail1=(-10, 0, 0), **ears(-70))
    c.key(.25, "o", P(f=-1.5, h=1, **low))
    for i in range(3):
        c.key(round(.35 + .1 * i, 3), "l", P(f=-1.5, h=1, **dict(low, body_p=(.4 * (-1) ** i, -5.2, 3), tail1=(-10, 18 * (-1) ** i, 0))))
    c.key(.65, "l", P(f=-1.5, h=1, **dict(low, body_p=(0, -5.4, 3.4))))
    c.key(.76, "o", dict(body=(16, 0, 0), body_p=(0, 5, -1), head=(2, 0, 0), jaw=(-34, 0, 0), bell=(-50, 0, 0), fleg_r=(74, 0, 0), fshin_r=(-24, 0, 0), fleg_l=(62, 0, 0), fshin_l=(-30, 0, 0), hleg_r=(-56, 0, 0), hshin_r=(10, 0, 0), hleg_l=(-48, 0, 0), hshin_l=(14, 0, 0), tail1=(10, 0, 0)))
    c.key(.98, "i", P(f=-1.5, h=-2, **dict(k.calm, body=(-5, 0, 0), body_p=(0, -2.8, 0), head=(-8, 0, 0), jaw=(-2, 0, 0)))).key(1.25, "s", REST).event(.05, "growl").event(.65, "jump").event(.8, "hit").event(.98, "land")
    # Howl: nose to the sky and held there, so it can be stopped.
    c = k.add("howl", 1.9, active=1.0, recover=1.3).key(0, _pose=REST).key(.3, "o", P(**dict(k.calm, body_p=(0, -2, 0), head=(-20, 0, 0)))).key(.6, "o", P(f=0, h=-1, **dict(k.calm, body_p=(0, -1.6, 1.6), body=(14, 0, 0), head=(46, 0, 0), jaw=(-20, 0, 0), bell=(-20, 0, 0), tail1=(-56, 0, 0), **ears(-30))))
    for i in range(5):
        c.key(round(.74 + i * .13, 3), "l", head=(48 + (2 if i % 2 else -2), 0, 0), jaw=(-24 - (3 if i % 2 else 0), 0, 0))
    c.key(1.9, "s", REST).event(.55, "roar").event(1.05, "hit")
    k.common(12)
    return k.done()


# ---------------------------------------------------------------- the ice shard
def shard():
    """A splinter of the mountain that has got up: a heart of light in a hanging crown of ice. It never touches the ground."""
    m = Model("enemy.ice_shard", palette=dict(ice="#a9e3f2", ice_light="#e2fbff", ice_dark="#5fa9cf", deep="#35679f", heart="#fff3c0", snow="#ffffff"))
    m.glow = ["heart"]
    m.bone("body", None, 0, 13, 0)
    m.bone("core", "body", 0, 13, 0)
    m.bone("ring", "body", 0, 12, 0)
    m.bone("point", "body", 0, 9, 0)
    for i, (x, z) in enumerate(((7, 0), (0, 7), (-7, 0), (0, -7))):
        m.bone(f"spike{i}", "ring", x, 12, z)
    m.upper, m.drag = ["core"], ["point"]
    m.socket("mouth", "core", 0, 13, -6)
    m.mid("core", 9, -4, 8, 9, 8, "ice")
    m.mid("core", 18, -3, 6, 3.4, 6, "ice_light")
    m.mid("core", 21.4, -1.8, 3.6, 3, 3.6, "ice")
    m.mid("core", 24.4, -.8, 1.6, 2.2, 1.6, "ice_light")
    m.pair("core", 3.2, 15.6, -2.4, 2.6, 5, 4, "ice_dark")
    m.mid("core", 11, -4.7, 5.6, 5.2, 1, "deep")
    m.pair("core", .9, 12, -5.2, 1.3, 2.6, .8, "heart")
    m.mid("core", 9.6, 3.4, 5, 6, 1.6, "ice_dark")
    m.mid("point", 5, -2.8, 5.6, 4.2, 5.6, "ice_dark")
    m.mid("point", 1.8, -1.7, 3.4, 3.4, 3.4, "ice")
    m.mid("point", -.6, -.8, 1.6, 2.6, 1.6, "ice_light")
    for i, (x, z) in enumerate(((7, 0), (0, 7), (-7, 0), (0, -7))):
        h = (5, 6.4, 5.6, 4.4)[i]
        m.box(f"spike{i}", x - 1.3, 12 - h / 2, z - 1.3, 2.6, h, 2.6, ("ice", "ice_dark")[i % 2])
        m.box(f"spike{i}", x - .8, 12 + h / 2, z - .8, 1.6, 2, 1.6, "ice_light")
        m.box(f"spike{i}", x - .8, 10 - h / 2, z - .8, 1.6, 2, 1.6, "ice_light")
    m.mid("core", 17.9, -3.6, 7, .6, 3, "snow")
    return m


LANCE = (-7.6, .4, -9), (.4, -.9, -20), (6.2, .9, -13), (-.8, 1.6, -7)       # where each splinter goes to make the lance


def shard_clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c
    spikes = lambda out_=0, up=0, tilt=0: {f"spike{i}_p": (x * out_, up, z * out_) for i, (x, z) in enumerate(((1, 0), (0, 1), (-1, 0), (0, -1)))} | {f"spike{i}": (z * -tilt, 0, x * -tilt) for i, (x, z) in enumerate(((1, 0), (0, 1), (-1, 0), (0, -1)))}
    rest = dict(body=(0, 0, 0), body_p=(0, 1.6, 0), core=(0, 0, 0), ring=(0, 0, 0), point=(0, 0, 0), point_p=(0, 0, 0), **spikes())

    def hover(name, length, lean, turn):
        c = add(name, length, loop=True)
        for i in range(25):
            u = i / 24
            c.key(round(u * length, 4), "l", dict(rest, body_p=(0, wave(u, .7, 0, 1.8), 0), body=(lean, 0, wave(u, 2)), ring=(0, turn * u, 0), core=(wave(u, 3, .2), wave(u, 5), 0), point_p=(0, wave(u, .4, .5), 0), **spikes(wave(u, .4, .3, .2))))
    hover("idle", 4, 0, 360)
    hover("walk", 2.4, -8, 360)
    hover("run", 1.2, -20, 360)
    c = add("alert", .6).key(0, _pose=rest).key(.18, "o", **spikes(-2.4), point_p=(0, 2, 0)).key(.34, "e", **spikes(3.4, 0, 20), body_p=(0, 4, 0)).key(.6, "s", rest).event(.3, "chirp")
    # Lance: the crown gathers in front of it, point after point.
    line = {f"spike{i}_p": p for i, p in enumerate(LANCE)} | {f"spike{i}": (90, 0, 0) for i in range(4)}
    c = add("lance", 1.5, active=.9, recover=1.05).key(0, _pose=rest).key(.5, "s", body_p=(0, 2.4, 3), core=(-8, 0, 0), **line).key(.9, "l", body_p=(0, 2.4, 4.6), core=(-14, 0, 0))
    c.key(.98, "i", body_p=(0, 1.4, -4), **{f"spike{i}_p": (p[0], p[1], p[2] - 14) for i, p in enumerate(LANCE)}).key(1.05, "l").key(1.5, "s", rest).event(.1, "growl").event(.94, "hit")
    c = add("spin", 1.15, active=.6, recover=.8).key(0, _pose=rest).key(.4, "o", ring=(0, -50, 0), body_p=(0, .6, 0), **spikes(-2)).key(.6, "s", ring=(0, -64, 0), **spikes(-2.6))
    c.key(.7, "l", ring=(0, 120, 0), body_p=(0, 1.6, 0), **spikes(7, 0, 80)).key(.8, "o", ring=(0, 270, 0)).key(1.15, "s", dict(rest, ring=(0, 360, 0))).event(.05, "growl").event(.66, "hit")
    c = add("hurt", .3, mask="auto").key(0, _pose=rest).key(.06, "o", core=(12, 14, 8), body_p=(0, 1, 2), **spikes(2.4, 0, 14)).key(.3, "s", rest).event(0, "hurt")
    c = add("stagger", 1.2, loop=True)
    for i in range(13):
        u = i / 12
        c.key(round(u * 1.2, 4), "l", dict(rest, body_p=(wave(u, .8), .4, 0), body=(wave(u, 8, .25), 0, wave(u, 14)), core=(0, wave(u, 20), 0), ring=(wave(u, 16), 0, wave(u, 16, .25)), **spikes(1.4, -2)))
    c = add("defeated", .9).key(0, _pose=rest).key(.2, "o", body_p=(0, 3, 0), **spikes(-3)).key(.36, "i", core=(30, 60, 20), point_p=(0, -1, 3), **spikes(9, -4, 60)).key(.6, "i", body_p=(0, -7, 0), core=(80, 90, 30), point=(70, 0, 0), point_p=(0, 2, 6), **spikes(12, -2, 90)).key(.9, "s").event(.6, "thud")
    m.keep_above_ground(c)
    return out


# ---------------------------------------------------------------- the frost archer
def archer():
    m = Model("enemy.frost_archer", palette=dict(skin="#c99b76", eye="#1c1512", glint="#fff6e4", coat="#8fa2c9", coat_dark="#6c7da6", fur="#eef1f5", fur_shade="#c9d2de", scarf="#d8763a", belt="#4a3320",
                                                 legs="#39405a", boots="#54402f", wood="#7c5a3a", ice="#8fe0f5", string="#f3ead2"))
    m.glow = ["ice"]
    hero.skeleton(m)
    m.blink = None
    m.pair("thigh_{}", .3, 4.6, -2.4, 4.8, 4.9, 4.8, "legs")
    m.pair("shin_{}", .5, 2.2, -2.2, 4.4, 3.4, 4.4, "boots")
    m.pair("shin_{}", .2, 4.6, -2.6, 5, 1.6, 5.2, "fur")
    m.pair("foot_{}", .2, 0, -3.2, 5, 3, 5.8, "boots")
    m.mid("hips", 4.8, -3.6, 11.6, 5.4, 7.2, "coat")
    m.mid("hips", 4, -3.8, 12, 1.6, 7.6, "fur_shade")
    m.mid("chest", 10, -3.3, 11.4, 1.5, 6.6, "belt")
    m.mid("chest", 11.5, -3.1, 11, 6.2, 6.2, "coat")
    m.mid("chest", 11.6, -3.5, 2.2, 5.4, .8, "fur_shade")
    m.mid("chest", 15.4, -4.4, 13.8, 3.2, 8.8, "fur")                        # a collar as thick as a loaf
    m.box("chest", -4.6, 15.8, -5.2, 9.2, 1.9, 1.2, "scarf")
    m.box("chest", 2, 10.6, -4.3, 2.4, 5.4, .9, "scarf")
    m.pair("arm_{}", 5.4, 12.4, -2.1, 4, 5, 4.2, "coat")
    m.pair("fore_{}", 5.3, 9.3, -2.2, 4.3, 4.3, 4.4, "coat_dark")
    m.pair("fore_{}", 5, 9.2, -2.5, 4.5, 1.5, 5, "fur")
    m.pair("hand_{}", 5.5, 6.7, -1.9, 3.4, 2.9, 3.8, "belt")
    m.mid("head", 18.4, -6, 13.6, 12, 12, "skin")
    m.pair("head", 2.4, 22.2, -6.35, 2.6, 3, .5, "eye")
    for x in 2.5, -4.9:
        m.box("head", x, 23.9, -6.55, 1, 1, .4, "glint")
    m.mid("head", 18.2, -6.6, 14.4, 3, 13.2, "scarf")
    # hood trimmed with fur, open at the face
    m.mid("head", 28.4, -6.6, 15.8, 3.4, 14, "coat")
    m.mid("head", 31.8, -4.4, 11, 1.6, 10, "coat_dark")
    m.pair("head", 6.6, 18.6, -5.4, 1.9, 10.4, 12.6, "coat")
    m.mid("head", 18.6, 5.8, 13.6, 10, 1.8, "coat")
    m.mid("head", 28, -8, 17.4, 2.6, 2.6, "fur")
    m.pair("head", 6.4, 20.8, -7.8, 2.4, 7.4, 2.4, "fur")
    # quiver of ice-tipped arrows
    m.box("chest", -1, 9, 3.6, 4, 9.4, 3.2, "belt")
    for x in -.7, .7, 2:
        m.box("chest", x, 18.4, 4.6, .8, 3.4, .8, "wood")
        m.box("chest", x - .2, 21.4, 4.4, 1.2, 1.6, 1.2, "ice")
    # the bow, held in the left hand: along the arm's way when it hangs, upright when the arm is raised
    def bow(a, b, w, d, z0, colour):
        m.box("hand_l", -7.2 - w / 2, 6.3 + z0, -b, w, d, b - a, colour)
    bow(-2.4, 2.4, 2, 2, -1, "belt")
    for a, b, z, c in (2.4, 5.8, -1.6, "wood"), (5.8, 9, -.6, "wood"), (9, 11.8, 1, "wood"), (11.8, 13.6, 2.4, "ice"):
        bow(a, b, 1.6, 1.8, z, c)
        bow(-b, -a, 1.6, 1.8, z, c)
    bow(-12.6, 12.6, .4, .4, 4.2, "string")
    m.socket("mouth", "hand_l", -7.2, 8, 0)
    return m


def archer_clips(m):
    shots = {"bow_shot": "shoot", "split_volley": "fan", "pinning_shot": "lob"}
    out = []
    for c in hero.clips(m):
        if c.name in ("idle", "walk", "run", "hurt", "defeated"):
            out.append(c)
        elif c.name in shots:                             # the wind-up is longer, so it can be read
            c.name = shots[c.name]
            c.mask = "full"
            k = 2.2
            c.keys = [(round(t * k, 4), e, p) for t, e, p in c.keys]
            c.events = [(round(t * k, 4), n, f) for t, n, f in c.events]
            c.length, c.active, c.recover = round(c.length * k, 4), round(c.active * k, 4), round(c.recover * k, 4)
            out.append(c)

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c
    P = lambda r=2, l=-2, **pose: hero.plant(m, pose, r, l)
    REST = P(1, -1, body_p=(0, -.4, 0), body=(0, 0, 0), hips=(0, 0, 0), chest=(-2, 0, 0), head=(1, 0, 0), **hero.GUARD)
    add("alert", .6).key(0, _pose=REST).key(.2, "o", P(2, -2, body_p=(0, -.4, 1), chest=(8, 0, 0), head=(-6, 0, 0), **dict(hero.GUARD, arm_r=(150, 0, 30), fore_r=(20, 0, 0)))).key(.4, "s", arm_r=(156, 0, 14)).key(.6, "s", REST).event(.2, "shout")
    # Kick: when someone gets too close, one boot and a hop back.
    c = add("kick", .95, active=.45, recover=.6).key(0, _pose=REST)
    c.key(.26, "o", dict(P(2, -2, body_p=(0, -1.4, 1.6), chest=(-14, 0, 0), head=(10, 0, 0), arm_r=(-20, 0, 40), fore_r=(60, 0, 0), arm_l=(-10, 0, -40), fore_l=(40, 0, 0)), thigh_r=(80, 0, 0), shin_r=(-110, 0, 0), foot_r=(20, 0, 0))).key(.45, "s", thigh_r=(88, 0, 0), shin_r=(-120, 0, 0))
    c.key(.52, "i", dict(P(2, -2, body_p=(0, -.8, -2), chest=(16, 0, 0), head=(-10, 0, 0), arm_r=(-40, 0, 50), fore_r=(30, 0, 0), arm_l=(-40, 0, -50), fore_l=(30, 0, 0)), thigh_r=(92, 0, 0), shin_r=(-4, 0, 0), foot_r=(30, 0, 0))).key(.6, "l").key(.95, "s", REST).event(.42, "swing").event(.5, "hit")
    c = add("stagger", 1.2, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.2, 4), "l", P(2, -2, body_p=(wave(u, .6), -1.6, 0), chest=(-16, wave(u, 12), wave(u, 9, .2)), head=(-14, wave(u, 16, .15), wave(u, 9, .3)), arm_r=(wave(u, 8, 0, 6), 0, 20), fore_r=(16, 0, 0), arm_l=(wave(u, 8, .5, 6), 0, -20), fore_l=(16, 0, 0)))
    return out


# ---------------------------------------------------------------- the snow ogre
def ogre():
    """Nearly two and a half metres of white wool, on the bruiser's bones. It carries half a frozen pine."""
    b = bruiser.bruiser()
    m = Model("enemy.snow_ogre", unit=.066, palette=dict(wool="#f2f5f8", wool_shade="#c5d2e0", skin="#6f93b8", skin_dark="#4c6d92", nose="#3f5878", eye="#fff4d0", pupil="#1b1716", glint="#ffffff", tusk="#fff3d2", mouth="#5a2f4a",
              claw="#2f4057", hide="#8a5f3c", cord="#c9503f", bark="#6b4a30", needle="#33634a", ice="#a9e3f2", lid="#5d7fa5"))
    m.bones, m.index, m.feet, m.blink, m.upper, m.drag = b.bones, b.index, b.feet, b.blink, b.upper, b.drag
    m.sockets = b.sockets
    m.mid("hips", 8.2, -6.6, 18.4, 6.8, 13.4, "wool")
    m.mid("hips", 6.4, -7.4, 13, 7, 1.6, "hide")
    m.mid("hips", 13.3, -7.8, 19.4, 1.7, 15.5, "cord")
    m.mid("chest", 14.4, -7.6, 21, 9.4, 15, "wool")
    m.mid("chest", 23.8, -6.2, 18.4, 3.2, 12.6, "wool")
    m.mid("chest", 14.6, -8.4, 12.4, 8.6, 1.2, "skin")            # a bare belly, proudly
    m.mid("chest", 17.4, -8.9, 1.8, 1.6, .8, "skin_dark")
    for x, y in (-8.6, 13), (-3, 12.4), (3.4, 12.8), (8, 13.2):
        m.box("chest", x - 1.6, y, 6.9, 3.2, 4, 1.4, "wool_shade")
    m.mid("chest", 26.9, -5, 12, 1, 10, "wool_shade")
    m.mid("head", 25, -14, 13.6, 8.4, 10.6, "skin")
    m.mid("head", 33.2, -13, 15, 3, 11.4, "wool")
    m.mid("head", 36.2, -10.6, 9, 2.2, 7, "wool")
    m.mid("head", 38.4, -9, 3.4, 2, 3.6, "wool_shade")
    m.pair("head", 6.7, 25.4, -9.4, 1.9, 8.4, 6.4, "wool")
    m.mid("head", 27.6, -16.2, 5.2, 3.6, 2.6, "nose")
    m.mid("head", 32.2, -15.2, 12.6, 1.9, 1.8, "wool_shade")       # one long eyebrow
    m.mid("jaw", 21.4, -15, 13, 4, 9.6, "skin_dark")
    m.mid("jaw", 18.8, -14.2, 11.4, 2.8, 5, "wool")                # beard
    m.mid("jaw", 16.6, -13.4, 6.4, 2.4, 3.4, "wool_shade")
    m.mid("jaw", 25.2, -14.2, 10.6, .5, 8, "mouth")
    m.pair("jaw", 3.6, 24.6, -15.8, 1.9, 4, 1.8, "tusk")
    m.pair("eye_{}", 2.6, 29.6, -14.7, 3, 2.8, 1.2, "eye")
    m.pair("eye_{}", 3.3, 30, -15.1, 1.4, 1.8, .9, "pupil")
    for s, x in ("r", 3.4), ("l", -4):
        m.box("eye_" + s, x, 31.1, -15.3, .6, .6, .4, "glint")
    m.pair("lid_{}", 2.5, 29.5, -15.7, 3.2, 3, .7, "lid")
    m.pair("arm_{}", 8.6, 14.8, -3.8, 6.6, 11.8, 7.6, "wool")
    m.pair("fore_{}", 8.8, 7.8, -4.2, 7.4, 8.4, 8.4, "wool")
    m.pair("fore_{}", 8.4, 7.4, -4.6, 8.2, 2, 9.2, "wool_shade")
    m.pair("hand_{}", 9, 3.4, -3.8, 7, 4.6, 7.6, "skin")
    for z in -3.4, -.9, 1.6:
        m.pair("hand_{}", 9.6, 1.8, z, 5, 2, 1.8, "claw")
    # the club
    m.box("hand_r", 10.6, 4, -23, 4, 4, 32, "bark")
    m.box("hand_r", 9.6, 3, -27, 6, 6, 8, "bark")
    m.box("hand_r", 9, 2.4, -22.2, 7.2, 2.6, 2.8, "ice")
    m.box("hand_r", 11.8, 8.2, -25.4, 2.6, 3.2, 2.6, "ice")
    m.box("hand_r", 14.6, 5, -20, 3, 1.6, 3, "needle")
    m.box("hand_r", 8.4, 6, -13, 2.4, 1.6, 2.6, "needle")
    m.pair("thigh_{}", 1.4, 5.2, -3.8, 7.4, 6.6, 7.6, "wool")
    m.pair("shin_{}", 1.6, 1.8, -3.4, 6.6, 5, 6.8, "wool_shade")
    m.pair("foot_{}", 1.2, 0, -6, 7.6, 2.4, 9.6, "skin_dark")
    m.mid("tail1", 10, 6.6, 4.6, 4.4, 4, "wool_shade")
    return m


def ogre_clips(m):
    keep = {"idle": 0, "walk": 0, "run": 0, "alert": 0, "slam": 0, "sweep": 0, "hurt": 0, "stagger": 0, "defeated": 0}
    out = [c for c in bruiser.clips(m) if c.name in keep]
    rest = dict(out[0].keys[0][2])
    rest = {k.replace(".p", "_p").replace(".s", "_s"): v for k, v in rest.items()}

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def P(zr=2, zl=-2, **pose):
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for (u, l, s, _, k), z in zip(bruiser.LEGS, (zr, zl)):
            m.leg_ik(p, u, l, s, (s[0], 0, z), k)
        return {k.replace(".p", "_p"): v for k, v in p.items()}

    def arms(x, z=0, fx=0):
        return dict(arm_r=(x, 0, z), arm_l=(x, 0, -z), fore_r=(fx, 0, 0), fore_l=(fx, 0, 0))
    # Boulder: digs both hands into the snow, heaves a lump overhead, and lets go.
    c = add("boulder", 2.0, active=1.0, recover=1.25).key(0, _pose=rest)
    c.key(.3, "s", P(5, -4, body_p=(0, -4, -1), chest=(-44, 0, 0), head=(30, 0, 0), **arms(60, 6, 10))).key(.75, "o", P(5, -5, body_p=(0, -.4, 2), chest=(16, 0, 0), head=(6, 0, 0), jaw=(-22, 0, 0), **arms(166, 2, 30))).key(1.0, "s", chest=(22, 0, 0), body_p=(0, -.6, 2.8))
    c.key(1.1, "i", P(5, -6, body_p=(0, -2, -2.4), chest=(-34, 0, 0), head=(24, 0, 0), jaw=(-6, 0, 0), **arms(70, 0, 4))).key(1.25, "o", chest=(-38, 0, 0)).key(2.0, "s", rest).event(.05, "growl").event(1.06, "hit")
    # Flop: a run-up on the spot, then all of it leaves the ground at once.
    c = add("flop", 2.4, active=.85, recover=1.55).key(0, _pose=rest).key(.4, "o", P(3, -3, body_p=(0, -4.6, 1), chest=(-26, 0, 0), head=(20, 0, 0), **arms(-40, 20, 20))).key(.85, "s", body_p=(0, -5.2, 1.4), chest=(-30, 0, 0))
    c.key(1.05, "o", dict(body=(-20, 0, 0), body_p=(0, 5, 0), chest=(10, 0, 0), head=(16, 0, 0), jaw=(-30, 0, 0), thigh_r=(-20, 0, 14), thigh_l=(-20, 0, -14), shin_r=(-40, 0, 0), shin_l=(-40, 0, 0), foot_r=(0, 0, 0), foot_l=(0, 0, 0), **arms(120, 60, 10))).key(1.4, "s", body=(-60, 0, 0), body_p=(0, 5, 0))
    c.key(1.55, "i", body=(-84, 0, 0), body_p=(0, -6.6, 0), head=(40, 0, 0), jaw=(-4, 0, 0)).key(1.8, "s").key(2.4, "s", rest).event(.05, "growl").event(.9, "jump").event(.95, "hit").event(1.55, "land")
    m.keep_above_ground(c, steps=40)
    return out



# ---------------------------------------------------------------- things to read
def note():
    """A post with a paper on it, held by a turn of red rope."""
    m = Model("prop.note", palette=dict(wood="#6e4c30", wood_dark="#523724", paper="#f6ecd2", ink="#5a5668", rope="#c9503f"))
    m.bone("post", None, 0, 0, 0)
    m.mid("post", -2, -.2, 3, 22, 3, "wood")
    m.mid("post", 20, -.5, 4, 1.6, 4, "wood_dark")
    m.mid("post", 10.6, -1.1, 9.4, 9.2, .9, "wood_dark")
    m.mid("post", 11.4, -1.5, 7.6, 7.8, .5, "paper")
    for y, w in (17, 5.4), (15.6, 4.6), (14.2, 5.2), (12.8, 2.6):
        m.box("post", -2.9, y, -1.75, w, .5, .35, "ink")
    m.mid("post", 8, -.6, 4, 1.3, 4, "rope")
    m.box("post", 1.1, 4.4, -1.1, 1, 3.8, .8, "rope")
    m.box("post", -1.8, 5.6, -1.1, 1, 2.6, .8, "rope")
    return m


def plate():
    """A small brass plate on a stone, with a year on it."""
    m = Model("prop.plate", palette=dict(stone="#8b919c", stone_dark="#6d7380", brass="#d9a441", ink="#6b4a1c", snow="#f4f8fc"))
    m.bone("post", None, 0, 0, 0)
    m.mid("post", -1, -2.4, 9, 6, 5, "stone")
    m.mid("post", 5, -1.6, 7, 2, 3.6, "stone_dark")
    m.mid("post", 7, -1.2, 6, .8, 3, "snow")
    m.mid("post", 1.4, -2.9, 6, 3, .6, "brass")
    m.mid("post", 2.4, -3.15, 3.6, .9, .4, "ink")
    return m


MODELS = [(wolf, wolf_clips), (shard, shard_clips), (archer, archer_clips), (ogre, ogre_clips), (note, None), (plate, None)]
