"""The finback: a long-jawed hunter of the shallows. All that shows above the water is a violet sail with ragged ribs."""
from boxkit import Clip, Model, wave


def finback():
    m = Model("enemy.finback", palette=dict(back="#4a4a86", back_dark="#33335f", side="#6f78b4", belly="#e9dfd0", sail="#a45fc0", rib="#6d3a86", eye="#ffd45e", pupil="#1b1716", tooth="#fffdf0", mouth="#a23b4c", gill="#33335f"))
    m.glow = ["eye"]
    m.bone("body", None, 0, 9, 0)
    m.bone("head", "body", 0, 9, -8)
    m.bone("jaw", "head", 0, 7, -10)
    m.bone("sail", "body", 0, 15, 0)
    for s, x in ("r", 1), ("l", -1):
        m.bone("fin_" + s, "body", 5 * x, 7, -3)
    m.bone("tail1", "body", 0, 9, 9)
    m.bone("tail2", "tail1", 0, 9, 17)
    m.upper, m.drag = ["head"], ["tail1", "tail2"]
    m.socket("mouth", "jaw", 0, 7, -22)
    m.mid("body", 4, -8, 9, 2.6, 17, "belly")
    m.mid("body", 6.4, -9, 11, 5.4, 18.4, "side")
    m.mid("body", 11.2, -8.4, 8.4, 3.4, 17.2, "back")
    m.mid("body", 14.4, -6, 4.4, 1.4, 13, "back_dark")
    for z in -7, -5.2, -3.4:
        m.pair("body", 5.2, 7.4, z, .8, 3.4, .8, "gill")
    # sail: ribs with skin between, each taller than the last and then falling away
    for i, h in enumerate((4, 8.6, 11.6, 10.4, 7, 3.6)):
        z = -5.4 + 2.6 * i
        m.mid("sail", 14.6, z, 1.5, h + 1.4, 1, "rib")
        m.mid("sail", 14.6, z + 1, .8, h, 1.6, "sail")
    # head: flat, with a long under-jaw
    m.mid("head", 9, -17, 9.4, 3.8, 9.6, "side")
    m.mid("head", 12.6, -14.6, 7.4, 1.4, 7.4, "back")
    m.mid("head", 8.6, -22, 6.6, 2.8, 5.4, "side")
    m.mid("head", 11.2, -20.4, 4.6, 1, 5.8, "back")
    m.mid("head", 8.1, -21, 5.4, .6, 12, "mouth")
    m.mid("jaw", 5, -23.4, 6.9, 2, 14.4, "belly")
    m.mid("jaw", 6.9, -22, 5.2, .6, 12, "mouth")
    for z in -21.4, -18, -14.6:
        m.pair("head", 2.2, 6.8, z, 1, 1.75, 1.2, "tooth")
    for z in -23.2, -19.7, -16.3:
        m.pair("jaw", 2.25, 6.6, z, 1, 2.2, 1.2, "tooth")
    m.pair("head", 4.3, 10.4, -15.4, .8, 1.8, 2.4, "eye")
    m.pair("head", 4.7, 10.7, -14.7, .7, 1.3, .9, "pupil")
    m.pair("fin_{}", 5, 5.8, -4.6, 6.6, 1.2, 5, "back")
    m.pair("fin_{}", 11.4, 5.6, -2.4, 3, 1, 4, "sail")
    m.mid("tail1", 5.8, 8.6, 7.6, 6.8, 9, "side")
    m.mid("tail1", 12.4, 9, 4.6, 1.6, 8, "back")
    m.mid("tail2", 7, 16.6, 4.4, 4.4, 6.6, "back")
    m.mid("tail2", 10.8, 21, 1.3, 8, 4, "sail")
    m.mid("tail2", 2.6, 21, 1.3, 5.4, 3.4, "sail")
    m.mid("tail2", 17, 23.4, 1.2, 4, 3, "rib")
    return m


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c
    calm = dict(body=(0, 0, 0), body_p=(0, 0, 0), head=(0, 0, 0), jaw=(0, 0, 0), sail=(0, 0, 0), fin_r=(0, 0, 0), fin_l=(0, 0, 0), tail1=(0, 0, 0), tail2=(0, 0, 0))
    P = lambda **k: dict(calm, **k)
    REST = P()

    def swim(name, length, amp, stride=0, lift=0, gape=0):
        c = add(name, length, loop=True, stride=stride)
        for i in range(17):
            u = i / 16
            c.key(round(u * length, 4), "l", P(body=(0, wave(u, 5 * amp), wave(u, 3 * amp, .2)), body_p=(0, wave(u, .5, .1, lift), 0), head=(gape * .4, wave(u, -7 * amp, .1), 0), jaw=(-gape, 0, 0), sail=(0, 0, wave(u, 4 * amp, .3)), fin_r=(0, 0, wave(u, 12, .2)), fin_l=(0, 0, wave(u, -12, .2)), tail1=(0, wave(u, 14 * amp, -.1), 0), tail2=(0, wave(u, 22 * amp, -.22), 0)))
    swim("idle", 2.2, .6)
    swim("walk", .9, 1, 1.4)
    swim("run", .5, 1.4, 2.8)
    swim("charge", .3, 1.6, 4, 2.4, 26)
    c = add("alert", .6).key(0, _pose=REST).key(.2, "e", P(body=(16, 0, 0), body_p=(0, 4, 0), head=(10, 0, 0), jaw=(-30, 0, 0), sail=(-8, 0, 0))).key(.3, "s", jaw=(-4, 0, 0)).key(.6, "s", REST).event(.16, "chirp")
    c = add("bite", 1.0, active=.5, recover=.68).key(0, _pose=REST).key(.3, "o", P(body=(12, -16, 0), body_p=(0, 3, 4), head=(20, -14, 0), jaw=(-36, 0, 0), tail1=(0, 24, 0), tail2=(0, 30, 0))).key(.5, "s", body_p=(0, 3.4, 5), jaw=(-42, 0, 0))
    c.key(.58, "i", P(body=(-4, 10, 0), body_p=(0, 3, -6), head=(-4, 6, 0), jaw=(2, 0, 0), tail1=(0, -20, 0), tail2=(0, -26, 0))).key(.7, "s", body_p=(0, 1.6, -5)).key(1.0, "s", REST).event(.05, "growl").event(.56, "hit")
    # It turns side on so that the whole sail shows, shakes it, and comes.
    c = add("ram", 1.3, active=.95, recover=1.0).key(0, _pose=REST)
    for i in range(6):
        k = 1 if i % 2 else -1
        c.key(round(.2 + .12 * i, 3), "s", P(body=(6, 34, 6 * k), body_p=(0, 3.4, 3), head=(0, -36, 0), jaw=(-14, 0, 0), sail=(0, 0, 9 * k), tail1=(0, 20 * k, 0), tail2=(0, 26 * k, 0)))
    c.key(.95, "s", P(body=(4, 0, 0), body_p=(0, 2, 5), jaw=(-20, 0, 0))).key(1.0, "i", body_p=(0, 2, -2)).key(1.3, "s", REST).event(.05, "growl")
    c = add("hurt", .32, mask="auto").key(0, _pose=REST).key(.07, "o", P(body=(8, 14, 16), body_p=(0, 1, 2), head=(6, -16, 0), jaw=(-24, 0, 0), tail1=(0, -22, 0))).key(.32, "s", REST).event(0, "hurt")
    c = add("stagger", 1.2, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.2, 4), "l", P(body=(0, wave(u, 8), wave(u, 34, .2)), head=(0, wave(u, 14, .3), 0), jaw=(-18, 0, 0), tail1=(0, wave(u, 10, .4), 0), tail2=(0, wave(u, 14, .3), 0)))
    c = add("defeated", 1.2).key(0, _pose=P(jaw=(-30, 0, 0))).key(.3, "o", body=(20, 20, 60), body_p=(0, 6, 0)).key(.7, "s", body=(0, 40, 104), body_p=(0, 4, 0), tail1=(0, 10, 0), fin_l=(0, 0, 60)).key(.85, "o", body=(0, 43, 92), body_p=(0, 5, 0)).key(1.2, "s", body=(0, 46, 98), body_p=(0, 3, 0), jaw=(-12, 0, 0), fin_r=(0, 0, -30), fin_l=(0, 0, 70)).event(.7, "thud")
    m.keep_above_ground(c, lying=.7)
    return out


MODELS = [(finback, clips)]
