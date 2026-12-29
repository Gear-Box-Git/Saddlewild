"""Tidemaw, the boss of the Belltide Sea: the beast that was told to stay, and stayed until the bell broke. A hill of dark hide that is
half mouth, with a wreck grown into its back, a ship's lamp hanging before its eyes and a shard of the Sunkbell shining in its throat.
3.4 m tall without the mast and 7 m long. One unit here is 10 cm."""
from boxkit import Clip, Model, wave


def tidemaw():
    m = Model("enemy.tidemaw", unit=.1, palette=dict(hide="#48578f", hide_dark="#333e6b", hide_light="#6679b5", belly="#e8d9c0", belly_dark="#c4ab8c", gum="#d8587a", mouth="#7c2745", tongue="#f08a98", tooth="#fff6dc", eye="#ffd45e", pupil="#1b1716", lid="#333e6b", spot="#5fe0d0",
              plank="#8d6a45", plank_dark="#5f432c", rope="#c9a263", sail="#e4d6b4", sail_dark="#b8a27c", iron="#4d5862", lamp="#ffe08a", shard="#ffcf52", shard_dark="#c98a2e", coral="#ff8a5c", barnacle="#efe6d0"))
    m.glow = ["eye", "spot", "lamp", "shard"]
    m.bone("body", None, 0, 14, 4)
    m.bone("neck", "body", 0, 15, -8)
    m.bone("head", "neck", 0, 19, -10)
    m.bone("jaw", "neck", 0, 10, -9)
    m.bone("tongue", "jaw", 0, 11, -12)
    m.bone("shard", "neck", 0, 14, -15)
    m.bone("spar", "head", 0, 30, -13)
    m.bone("lamp", "spar", 0, 37, -30)
    for s, x in ("r", 1), ("l", -1):
        m.bone("eye_" + s, "head", 9.6 * x, 27, -17)
        m.bone("lid_" + s, "eye_" + s, 10 * x, 30, -20.6, scale=(.001, .001, .001))
        m.bone("arm_" + s, "body", 13 * x, 12, -4)
        m.bone("fin_" + s, "arm_" + s, 20 * x, 6, -8)
        m.bone("hind_" + s, "body", 11 * x, 6, 15)
    m.bone("mast", "body", 0, 28, 5)
    m.bone("cloth", "mast", 0, 44, 6)
    m.bone("tail1", "body", 0, 11, 18)
    m.bone("tail2", "tail1", 0, 9, 28)
    m.bone("fluke", "tail2", 0, 8, 36)
    m.blink, m.upper, m.drag = "lid", ["neck"], ["tail1", "tail2", "cloth"]
    m.socket("mouth", "jaw", 0, 14, -30)

    def hide(x, y, z):
        if y < 6.4:
            return "belly" if int(abs(x) / 2.2) % 2 else "belly_dark"
        if y > 25.4:
            return "hide_dark"
        return "hide_light" if (int(x + 60) * 5 + int(z + 60) * 3 + int(y) * 7) % 23 == 0 else "hide"
    m.blob("body", 0, 15, 5, 15, 13.6, 14.6, hide, cell=2.1, power=2.9)
    for x, y, z in (14.55, 17, 0), (14.8, 13, 5), (14, 18, 10), (12.6, 14, 15):
        m.pair("body", x - .3, y, z, 1.4, 1.8, 1.8, "spot")
    # neck: the folds behind the mouth
    m.mid("neck", 5, -13, 25.4, 18, 7.2, "hide")
    m.mid("neck", 3.6, -12, 21, 1.6, 6, "belly")
    m.mid("neck", 22.6, -12.4, 21, 3, 7, "hide_dark")
    m.mid("neck", 9, -14, 19, 9, 1.4, "mouth")
    # upper jaw and brow
    m.mid("head", 17.6, -30, 27, 5, 20, "hide")
    m.mid("head", 22.4, -27, 23, 4.4, 17.4, "hide")
    m.mid("head", 26.6, -23, 16, 2.4, 13, "hide_dark")
    m.mid("head", 18.6, -31.4, 21, 2.6, 1.8, "hide_light")
    m.pair("head", 3, 20.8, -31.8, 2.6, 1.8, 1, "hide_dark")
    m.mid("head", 16.6, -28.8, 24, 1.2, 18, "gum")
    m.mid("head", 16.2, -26, 17, .8, 14, "mouth")
    # lower jaw: an underbite like a rowing boat
    m.mid("jaw", 4.6, -33, 28, 6, 23.4, "belly")
    m.mid("jaw", 3.4, -30, 22, 1.6, 19, "belly_dark")
    m.mid("jaw", 9.4, -33.8, 29.4, 2.4, 24, "hide")
    m.mid("jaw", 11.6, -31.6, 25, .9, 20.4, "gum")
    m.mid("jaw", 12.1, -28, 18, .7, 16, "mouth")
    m.mid("tongue", 12.4, -28.4, 11, 1.6, 15, "tongue")
    m.mid("tongue", 13.6, -26, 2, .7, 11, "gum")
    for x, h in (-12.6, 7.4), (-7, 4.4), (-1.4, 5.4), (4.4, 4), (9.8, 7.8):
        m.box("jaw", x, 11, -33.2, 2.8, h, 2.8, "tooth")
        m.box("jaw", x + .6, 11 + h - .2, -32.6, 1.6, 1.2, 1.6, "tooth")
    for z, h in (-27, 4.6), (-21.4, 3.6), (-16.4, 3):
        m.pair("jaw", 11, 11, z, 2.4, h, 2.6, "tooth")
    for x, h in (-10, 3.4), (-4.4, 4.6), (1.6, 3.2), (7.2, 4.4):
        m.box("head", x, 17.4 - h, -30.2, 2.6, h, 2.6, "tooth")
    for z in -24.4, -18.8:
        m.pair("head", 10.6, 13.6, z, 2.2, 3.8, 2.4, "tooth")
    # the shard, wedged in the throat
    m.box("shard", -3, 11.4, -17.2, 5.6, 6.6, 2, "shard")
    m.box("shard", -1.6, 9.6, -17, 2.6, 2.4, 1.6, "shard")
    m.box("shard", -3.6, 12.8, -17.5, 6.8, 1.3, 2.7, "shard_dark")
    # eyes, small and old, under ledges of barnacle
    m.pair("eye_{}", 7.4, 24.6, -20.2, 5, 4.6, 5, "eye")
    m.pair("eye_{}", 9.2, 25, -20.7, 1.5, 3.8, .7, "pupil")
    m.pair("eye_{}", 6.8, 28.4, -21.2, 6.6, 2.2, 7, "hide_dark")
    m.pair("eye_{}", 10.6, 30.2, -19.4, 2.6, 1.8, 2.6, "barnacle")
    m.pair("lid_{}", 7.2, 24.4, -21, 5.4, 4.8, 1, "lid")
    # a broken spar is a lure, with the ship's own lamp on it
    m.mid("spar", 28.6, -15, 2.4, 9, 2.4, "plank_dark")
    m.mid("spar", 36.6, -31.4, 2, 2, 18.6, "plank")
    m.mid("spar", 36.2, -17.6, 2.8, 2.8, 1.6, "rope")
    m.mid("lamp", 34, -30.6, .7, 3, .7, "rope")
    m.mid("lamp", 29.4, -31.9, 3.4, 4, 3.4, "lamp")
    m.mid("lamp", 33.2, -32.4, 4.4, 1.2, 4.4, "iron")
    m.mid("lamp", 28.4, -32.4, 4.4, 1.2, 4.4, "iron")
    # the wreck on its back: a slope of deck, a rib or two, a mast with a rag of sail
    m.box("body", -11, 26.6, -3, 9, 2.4, 17, "plank")
    m.box("body", -2.6, 27.5, -5, 6, 2.4, 20, "plank_dark")
    m.box("body", 3, 26.4, -2, 8, 2.4, 15, "plank")
    for z, h in (0, 7), (5, 9), (10, 6):
        m.box("body", 10.4, 21, z, 1.8, h + 4, 1.8, "plank_dark")
        m.box("body", -12.4, 21, z + 1, 1.8, h + 2.3, 1.8, "plank_dark")
    m.box("body", 10.8, 28.4, -1.3, 1, 1.6, 14, "plank")
    m.mid("mast", 27, 3.6, 2.8, 26, 2.8, "plank")
    m.mid("mast", 46.6, 3.9, 19, 1.6, 1.6, "plank_dark")
    m.mid("mast", 42, 3.2, 3.6, 1.8, 3.6, "rope")
    m.mid("mast", 31, 3.2, 3.6, 1.6, 3.6, "iron")
    for x, w, h in (-8.6, 4, 9), (-4.6, 4.4, 12), (-.2, 3.6, 7), (3.4, 4.6, 10.6):
        m.box("cloth", x, 46.6 - h, 5.8, w, h, .7, "sail" if h > 9.5 else "sail_dark")
    for x, y, z, s in (-9, 28.8, 9, 3), (6.4, 28.6, 9.6, 2.6), (-7.6, 28.8, -1.4, 2.2):
        m.box("body", x, y, z, s, s + 1.4, s, "coral")
        m.box("body", x + s, y + 1.2, z + .5, 1.6, 1.4, 1.4, "coral")
        m.box("body", x + s + .2, y + 2.4, z + .6, 1.2, 1.8, 1.2, "coral")
    # flippers it drags itself with, and small ones behind
    m.pair("arm_{}", 12, 8, -8.4, 8, 7, 9, "hide")
    m.pair("arm_{}", 12.6, 14.6, -7.4, 6, 1.6, 7, "hide_dark")
    m.pair("fin_{}", 18, 2.4, -12, 7, 7, 9, "hide")
    m.pair("fin_{}", 19, 0, -18, 10.6, 3, 12.4, "hide_dark")
    for x in 19.8, 23.4, 27:
        m.pair("fin_{}", x, .2, -20.6, 2, 2, 3, "tooth")
    m.pair("fin_{}", 21, 2.7, -14.6, 5, .9, 6, "spot")
    m.pair("hind_{}", 9.4, 0, 12.4, 8.6, 6.4, 9, "hide_dark")
    m.pair("hind_{}", 10, -.1, 10.4, 6.6, 2, 2.4, "tooth")
    m.mid("tail1", 3.4, 17.4, 18, 14, 11.4, "hide")
    m.mid("tail1", 2.2, 18, 14, 1.6, 10.4, "belly")
    m.mid("tail1", 17, 19, 10, 2, 8, "hide_dark")
    m.mid("tail2", 4, 28, 12, 9.6, 9, "hide")
    m.mid("tail2", 13.2, 28.6, 6.4, 1.6, 7, "hide_dark")
    m.mid("tail2", 5, 31, 12.8, 7, 2, "rope")
    m.mid("fluke", 5.6, 35.6, 15, 3.4, 6, "hide_dark")
    m.pair("fluke", 6.6, 5.2, 37.6, 8, 3, 7, "hide")
    m.pair("fluke", 13, 5, 41, 4.6, 2.4, 6.6, "hide_dark")
    return m


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def fins(x=0, y=0, z=0, tip=0):
        """Flippers: x swings forward, y sweeps forward along the ground, z lifts."""
        return dict(arm_r=(x, y, z), arm_l=(x, -y, -z), fin_r=(0, 0, tip), fin_l=(0, 0, -tip))
    calm = dict(body_p=(0, 0, 0), body=(0, 0, 0), neck=(0, 0, 0), head=(4, 0, 0), jaw=(-5, 0, 0), tongue=(0, 0, 0), shard=(0, 0, 0), spar=(0, 0, 0), lamp=(0, 0, 0), eye_r=(0, 0, 0), eye_l=(0, 0, 0), hind_r=(0, 0, 0), hind_l=(0, 0, 0),
                mast=(0, 0, 0), cloth=(0, 0, 0), tail1=(0, 0, 0), tail2=(0, 0, 0), fluke=(0, 0, 0), **fins())
    P = lambda **k: dict(calm, **k)
    REST = P()
    shut, opened = dict(lid_r_s=(1, 1, 1), lid_l_s=(1, 1, 1)), dict(lid_r_s=(.001,) * 3, lid_l_s=(.001,) * 3)
    c = add("idle", 3.6, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 3.6, 4), "l", P(body_p=(0, wave(u, .4), 0), neck=(wave(u, 2), wave(u, 4, .2), 0), head=(wave(u, 3, .1, 6), 0, 0), jaw=(wave(u, 4, .15, -9), 0, 0), spar=(wave(u, 2, .3), 0, 0), lamp=(wave(u, 9, .4), 0, wave(u, 12)), mast=(0, 0, wave(u, 1.6)), cloth=(wave(u, 8, .3), 0, 0), tail1=(0, wave(u, 6), 0), tail2=(0, wave(u, 8, -.12), 0), fluke=(wave(u, 8, .3), 0, 0)))

    def haul(name, length, stride, amp, gape, lean=0):
        """It drags itself: both flippers reach, plant, and pull."""
        c = add(name, length, loop=True, stride=stride)
        for i in range(17):
            u = i / 16
            lift = max(0, wave(u, 1, .5))
            c.key(round(u * length, 4), "l", P(body_p=(0, wave(u, .8 * amp, .1, .7 * amp), 0), body=(wave(u, 4 * amp, .3, lean), 0, wave(u, 1.5)), neck=(wave(u, -4 * amp, .3, -lean * .5), 0, 0), head=(4 + gape + wave(u, 4 * amp, .4), 0, 0), jaw=(-5 - gape + wave(u, 3 * amp, .4), 0, 0), lamp=(wave(u, 26 * amp, .2), 0, 0), spar=(wave(u, 4 * amp, .3), 0, 0),
                      mast=(wave(u, 3 * amp, .6), 0, 0), cloth=(wave(u, 16 * amp, .5), 0, 0), hind_r=(wave(u, 16 * amp), 0, 0), hind_l=(wave(u, 16 * amp, .5), 0, 0), tail1=(wave(u, 6 * amp, .1), 0, 0), tail2=(wave(u, 9 * amp), 0, 0), fluke=(wave(u, 16 * amp, -.1), 0, 0), **fins(0, wave(u, 26 * amp, .25), lift * 16 * amp)))
        for t in 0, .5:
            c.event(round(t * length, 3), "step", "body")
    haul("walk", 1.2, 1.6, .7, 2)
    haul("run", .8, 3, 1, 8, -2)
    haul("charge", .46, 5, 1.2, 26, -3)
    crouch = dict(body_p=(0, -.8, 1.5), body=(-3, 0, 0), neck=(-8, 0, 0), head=(-6, 0, 0), jaw=(0, 0, 0), lamp=(20, 0, 0), **fins(0, 10, 0))
    roar = dict(body_p=(0, 2, 2), body=(10, 0, 0), neck=(8, 0, 0), head=(30, 0, 0), jaw=(-26, 0, 0), tongue=(10, 0, 0), spar=(-10, 0, 0), lamp=(-20, 0, 0), tail1=(-10, 0, 0), tail2=(-6, 0, 0), cloth=(20, 0, 0), **fins(0, -16, 10))
    c = add("alert", 2.0).key(0, _pose=REST).key(.4, "o", P(**crouch)).key(.75, "e", P(**roar))
    for i in range(6):
        k = 1 if i % 2 else -1
        c.key(round(.88 + i * .14, 3), "l", head=(30 + 3 * k, 4 * k, 0), jaw=(-26 - 3 * k, 0, 0), shard=(0, 0, 12 * k), mast=(0, 0, 3 * k))
    c.key(2.0, "s", REST).event(.05, "growl").event(.68, "roar")

    # Chomp: rises, all mouth and light, and shuts.
    c = add("chomp", 1.9, active=.75, recover=.92).key(0, _pose=REST).key(.4, "o", P(body_p=(0, 1.6, 4), body=(8, 0, 0), neck=(8, 0, 0), head=(34, 0, 0), jaw=(-30, 0, 0), tongue=(8, 0, 0), lamp=(-20, 0, 0), tail1=(-8, 0, 0), **fins(0, -20, 6))).key(.75, "s", head=(38, 0, 0), jaw=(-33, 0, 0), body_p=(0, 2, 5))
    c.key(.85, "i", P(body_p=(0, -.4, -5), body=(-3, 0, 0), neck=(-6, 0, 0), head=(18, 0, 0), jaw=(-16, 0, 0), lamp=(40, 0, 0), **fins(0, 24, 0))).key(.9, "i", head=(-2, 0, 0), jaw=(1, 0, 0)).key(1.05, "o", head=(3, 0, 0), jaw=(-3, 0, 0), lamp=(-20, 0, 0)).key(1.9, "s", REST).event(.05, "growl").event(.89, "hit")
    # Fluke: coils, then the whole bulk goes round.
    c = add("fluke", 2.0, active=.85, recover=1.12).key(0, _pose=REST).key(.5, "o", P(body=(0, 24, 0), body_p=(0, 1, 0), neck=(0, 14, 0), jaw=(-10, 0, 0), tail1=(0, 26, 0), tail2=(4, 26, 0), fluke=(10, 14, 0), **fins(0, 10, 8))).key(.85, "s", body=(0, 30, 0), tail1=(0, 32, 0), tail2=(6, 32, 0))
    c.key(.92, "i", body=(0, -70, 0), neck=(0, -10, 0), tail1=(0, 30, 0), tail2=(0, 30, 0), **fins(0, 0, 20)).key(1.02, "l", body=(0, -230, 0)).key(1.12, "o", body=(0, -350, 0), tail1=(0, 8, 0), tail2=(0, 0, 0)).key(1.35, "o", P(body=(0, -366, 0), tail1=(0, -18, 0), tail2=(0, -22, 0))).key(2.0, "s", P(body=(0, -360, 0))).event(.05, "growl").event(.9, "hit")
    # Slam: both flippers and its chin go up, and come down together. The ring leaves from there.
    high = lambda k=1: P(body_p=(0, 5 * k, 3 * k), body=(20 * k, 0, 0), neck=(4 * k, 0, 0), head=(14 * k, 0, 0), jaw=(-18 * k, 0, 0), lamp=(-20, 0, 0), cloth=(-14, 0, 0), tail1=(-20 * k, 0, 0), tail2=(-4, 0, 0), **fins(20 * k, 0, 38 * k, 14 * k))
    down = P(body_p=(0, -.6, -1), body=(-3, 0, 0), neck=(-6, 0, 0), head=(-3, 0, 0), jaw=(0, 0, 0), lamp=(40, 0, 0), cloth=(24, 0, 0), **fins(0, 6, -3))
    c = add("slam", 2.3, active=1.0, recover=1.1).key(0, _pose=REST).key(.3, "o", P(**crouch)).key(.72, "o", high()).key(.92, "s", high(1.05)).key(1.0, "i", down).key(1.5, "s", down).key(2.3, "s", REST).event(.05, "growl").event(1.0, "hit")
    c = add("pound", 4.1, active=1.0, recover=2.7).key(0, _pose=REST).key(.3, "o", P(**crouch)).key(.72, "o", high()).key(.92, "s", high(1.05)).key(1.0, "i", down)
    for t in 1.567, 2.133:
        c.key(round(t - .3, 3), "o", high(.8)).key(round(t - .08, 3), "s", high(.85)).key(t, "i", down)
    c.key(2.7, "s", P(jaw=(-18, 0, 0), tongue=(-6, 0, 0), neck=(-8, 0, 0))).key(4.1, "s", REST).event(.05, "growl").event(1.0, "hit")
    # Spout: it swallows, swells, and throws its head back.
    c = add("spout", 2.8, active=.95, recover=1.95).key(0, _pose=REST).key(.5, "s", P(body_p=(0, -.4, 2), neck=(-10, 0, 0), head=(-4, 0, 0), jaw=(-20, 0, 0))).key(.95, "s", P(body_p=(0, 1, 2), body=(10, 0, 0), neck=(16, 0, 0), head=(16, 0, 0), jaw=(-4, 0, 0), lamp=(-30, 0, 0)))
    for i in range(4):
        t = .95 + .25 * i
        c.key(round(t + .07, 3), "i", P(body_p=(0, .4, -.6), body=(9, 0, 0), neck=(15, 0, 0), head=(34, 0, 0), jaw=(-22, 0, 0), tongue=(10, 0, 0))).key(round(t + .23, 3), "o", P(body_p=(0, 1, 1.4), body=(10, 0, 0), neck=(16, 0, 0), head=(20, 0, 0), jaw=(-10, 0, 0)))
    c.key(2.8, "s", REST).event(.05, "inflate").event(1.0, "hit")
    # Jet: flat to the ground, mouth just open, the shard blazing. Straight ahead.
    c = add("jet", 2.4, active=1.05, recover=1.35).key(0, _pose=REST).key(.4, "o", P(body_p=(0, -1, 3), body=(-4, 0, 0), neck=(-4, 0, 0), head=(6, 0, 0), jaw=(-6, 0, 0), **fins(0, 26, 0)))
    for i in range(5):
        c.key(round(.5 + .11 * i, 3), "l", shard=(0, 0, 14 if i % 2 else -14), lamp=(0, 0, 20 if i % 2 else -20))
    c.key(1.05, "s", body_p=(0, -1, 4)).key(1.12, "i", P(body_p=(0, -.6, -2), body=(-3, 0, 0), neck=(2, 0, 0), head=(26, 0, 0), jaw=(-18, 0, 0), tongue=(-4, 0, 0), lamp=(-40, 0, 0), **fins(0, 30, 0))).key(1.35, "l", body_p=(0, -.6, -1), head=(24, 3, 0)).key(2.4, "s", REST).event(.05, "inflate").event(1.08, "hit")
    # Dive: nose down, tail up, gone.
    c = add("dive", 1.8, active=1.1, recover=1.5).key(0, _pose=REST).key(.4, "o", high(.7)).key(.8, "i", P(body=(-24, 0, 0), body_p=(0, -4, -4), jaw=(0, 0, 0), head=(-6, 0, 0), tail1=(30, 0, 0), tail2=(20, 0, 0), fluke=(20, 0, 0), **fins(0, -30, 0))).key(1.1, "i", body=(-34, 0, 0), body_p=(0, -34, -8)).key(1.5, "s", body=(10, 0, 0), body_p=(0, -20, 0)).key(1.8, "o", REST).event(.05, "growl").event(.75, "dig")
    # Breach: gathered low, shaking; then all of it is in the air.
    c = add("breach", 3.0, active=1.0, recover=1.9).key(0, _pose=REST).key(.35, "o", P(**dict(crouch, body_p=(0, -1.6, 3))))
    for i in range(6):
        c.key(round(.42 + .09 * i, 3), "l", body_p=(.3 if i % 2 else -.3, -1.7, 3.2), mast=(0, 0, 3 if i % 2 else -3))
    c.key(1.0, "s", body_p=(0, -2, 3.4), mast=(0, 0, 0)).key(1.2, "o", P(body=(26, 0, 0), body_p=(0, 2, 0), head=(24, 0, 0), jaw=(-22, 0, 0), tail1=(-14, 0, 0), cloth=(-30, 0, 0), lamp=(-40, 0, 0), **fins(0, -30, 30))).key(1.6, "s", body=(0, 0, 0), jaw=(-10, 0, 0), head=(6, 0, 0)).key(1.86, "i", P(body=(-10, 0, 0), jaw=(0, 0, 0), tail1=(16, 0, 0), **fins(0, 10, 20))).key(1.95, "o", down).key(3.0, "s", REST).event(.05, "growl").event(1.0, "jump").event(1.88, "hit")
    c = add("call", 2.6, active=1.1, recover=1.7).key(0, _pose=REST).key(.35, "o", P(**crouch)).key(.7, "o", P(**dict(roar, head=(20, 0, 0))))
    for i in range(6):
        k = 1 if i % 2 else -1
        c.key(round(.85 + i * .14, 3), "l", jaw=(-22 + 7 * k, 0, 0), lamp=(0, 0, 50 * k), spar=(0, 6 * k, 0))
    c.key(2.6, "s", REST).event(.1, "growl").event(.7, "roar")
    c = add("rush", 2.1, active=1.05, recover=1.15).key(0, _pose=REST)
    for i, y in enumerate((0, 8, -8, 8)):
        c.key(round(.3 + i * .17, 3), "s", P(**dict(crouch, body_p=(0, -1, 3 + i * .4), body=(-3, y, 0), neck=(-6, -y, 0), head=(8, 0, 0), jaw=(-8, 0, 0), tail1=(4, y * 2, 0), tail2=(8, y * 2, 0), **fins(0, 20 + y, 0))))
    c.key(1.05, "s", P(**dict(crouch, body_p=(0, -1.2, 5)))).key(1.15, "i", P(body_p=(0, .6, -3), head=(28, 0, 0), jaw=(-24, 0, 0), **fins(0, 30, 12))).key(2.1, "s", REST).event(.05, "growl").event(1.08, "hit")
    c = add("hurt", .4, mask="auto").key(0, _pose=REST, **shut).key(.08, "o", P(body_p=(0, .4, 1.4), neck=(4, 5, 3), head=(14, 0, 4), jaw=(-14, 0, 0), lamp=(-40, 0, 20), mast=(4, 0, 0))).key(.24, "s", **shut).key(.4, "s", REST, **opened).event(0, "hurt")
    # Toppled: jaw on the sand, wide open, and the shard is right there.
    c = add("stagger", 1.8, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.8, 4), "l", P(body_p=(wave(u, .3), -.8, 0), body=(-3, 0, wave(u, 2.4)), neck=(-6, wave(u, 6, .25), wave(u, 3)), head=(26, 0, wave(u, 4, .1)), jaw=(1, wave(u, 2), 0), tongue=(-2, wave(u, 12), 0), shard=(0, 0, wave(u, 16, .2)), lamp=(wave(u, 20), 0, wave(u, 40, .25)), eye_r=(wave(u, 12), 0, wave(u, 12, .25)), eye_l=(wave(u, 12, .5), 0, wave(u, 12, .75)), mast=(0, 0, wave(u, 5)), tail1=(0, wave(u, 4), 0), **fins(0, -20, -2)))
    # Beaten: it coughs the shard out, sighs, and settles like a hill.
    c = add("defeated", 3.0).key(0, _pose=P(**roar)).key(.5, "s", P(body=(4, 0, 7), body_p=(0, 1, 0), head=(20, 0, 0), jaw=(-20, 0, 0))).key(.9, "s", P(body=(-2, 0, -6), neck=(-6, 0, 0), head=(24, 0, 0), jaw=(-14, 0, 0))).key(1.05, "i", shard_p=(0, 1, -10)).key(1.25, "i", shard_p=(0, -9, -24), shard=(-80, 0, 20)).key(1.7, "i", P(body_p=(0, -1, 0), neck=(-6, 8, 2), head=(0, 0, 0), jaw=(1, 0, 0), lamp=(0, 0, 0), cloth=(0, 0, 0), tail1=(0, 10, 0), tail2=(0, 14, 0), shard=(-90, 0, 20), **fins(0, -24, -2)), **shut).key(3.0, "s", body_p=(0, -1.4, 0)).event(1.05, "growl").event(1.7, "thud")
    return out


MODELS = [(tidemaw, clips)]
