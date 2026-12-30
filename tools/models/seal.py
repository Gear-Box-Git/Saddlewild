"""The fraught seal: a round, whiskered thing that slides at you on its belly. It wears the marks of every fraught beast (see fraught.py)."""
from boxkit import Clip, Model, wave
from fraught import MARKS, half_bell


def seal():
    m = Model("enemy.fraught_seal", palette=dict(MARKS, coat="#a3b2c4", coat_dark="#7f91a8", spot="#64748c", cream="#dfe3e0", nose="#2b2a33", whisker="#fffdf0", tooth="#fffdf0", mouth="#c25a68"))
    m.bone("body", None, 0, 6, 3)
    m.bone("chest", "body", 0, 7, -2)
    m.bone("head", "chest", 0, 13, -7)
    m.bone("jaw", "head", 0, 12.4, -11)
    m.bone("tail1", "body", 0, 5, 10)
    m.bone("tail2", "tail1", 0, 3.6, 17)
    for s, x in ("r", 1), ("l", -1):
        m.bone("fin_" + s, "chest", 6.4 * x, 5, -4)
        m.bone("fluke_" + s, "tail2", 1.6 * x, 3, 20)
    m.bone("bell", "chest", 0, 9, -10)
    m.upper, m.drag = ["head"], ["tail1", "tail2"]
    m.socket("mouth", "jaw", 0, 12.6, -17)
    shade = lambda x, y, z: "cream" if y < 3.4 else "coat_dark" if y > 11 else "spot" if (int(x * 1.3 + 40) * 7 + int(z * 1.1 + 40) * 5) % 13 == 0 and y > 6 else "coat"
    m.blob("body", 0, 6.6, 4.4, 8.2, 6.6, 8.6, shade, cell=1.35, power=2.8)
    m.blob("chest", 0, 8.4, -4, 7, 7, 6, shade, cell=1.35, power=2.8)
    m.mid("tail1", 1.6, 10.6, 10.4, 7.2, 5.6, "coat")
    m.mid("tail1", 1.2, 11, 9, 1.4, 5, "cream")
    m.mid("tail2", 1.4, 15.6, 6.8, 4.8, 5.2, "coat_dark")
    m.pair("fluke_{}", .4, 1.6, 19.6, 4.4, 1.6, 6.4, "spot")
    m.pair("fluke_{}", 1.4, 1.3, 25.4, 4.4, 1.3, 2.4, "coat_dark")
    m.pair("fin_{}", 6, 1.2, -5.8, 3.2, 5, 4.6, "coat_dark")
    m.pair("fin_{}", 6.6, 0, -5.2, 6.6, 1.5, 5, "spot")
    # head: all brow and whiskers
    m.mid("head", 11.6, -15, 9.8, 8.6, 9.4, "coat")
    m.mid("head", 20, -14, 7.6, 1.2, 7.4, "coat_dark")
    m.mid("head", 11, -18, 7.4, 4.4, 3.6, "cream")
    m.mid("head", 14.6, -18.5, 2.8, 1.6, 1.2, "nose")
    m.mid("jaw", 9.4, -17, 6, 1.8, 6, "cream")
    m.mid("jaw", 11.1, -16.6, 4.8, .5, 5, "mouth")
    m.pair("head", 1.6, 10, -17.6, .9, 1.5, .9, "tooth")
    for y, w in (12, 3.6), (13.4, 4.4):
        m.pair("head", 3.6, y, -17.2, w, .4, .4, "whisker")
    m.pair("head", 1.7, 16, -15.6, 3, 3.2, .9, "eye", "fraught")
    m.pair("head", 2.5, 16.8, -15.95, 1.5, 1.7, 1.2, "pupil")
    for z, h, y in (-12.6, 2.6, 20.6), (-9.8, 3.4, 20.4), (-5.6, 3.6, 15), (-2.4, 4, 15), (1, 3.2, 12.6), (4.4, 2.6, 12.8), (7.6, 2, 12):
        m.mid("chest" if -7 < z < 0 else "head" if z < 0 else "body", y, z, 1.8, h, 1.9, "hackle" if z != -5.6 else "hackle_dark", "fraught")
    m.mid("chest", 8.6, -10.6, 9.6, 5, 1.6, "cord", "fraught")
    half_bell(m, 9, -11)
    return m


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c
    fins = lambda x=0, y=0, z=0: dict(fin_r=(x, -y, z), fin_l=(x, y, -z))
    calm = dict(body_p=(0, 0, 0), body=(0, 0, 0), chest=(6, 0, 0), head=(-4, 0, 0), jaw=(0, 0, 0), bell=(0, 0, 0), tail1=(0, 0, 0), tail2=(4, 0, 0), fluke_r=(0, 0, 0), fluke_l=(0, 0, 0), **fins())
    P = lambda **k: dict(calm, **k)
    REST = P()
    c = add("idle", 2.0, loop=True)
    for i in range(25):
        u = i / 24
        look = 26 * max(0, 1 - abs(u - .35) / .12) - 26 * max(0, 1 - abs(u - .75) / .12)
        c.key(round(u * 2, 4), "l", P(chest=(6 + wave(u, 1.4, 0, 0, 2), 0, 0), head=(-4, look, look * .2), jaw=(wave(u, 3, 0, -3, 6), 0, 0), bell=(wave(u, 6, 0, 0, 2), 0, wave(u, 6)), tail1=(0, wave(u, 8), 0), tail2=(4 + 10 * max(0, wave(u, 1, 0, 0, 2)), wave(u, 10, -.1), 0)))

    def pose_of(p):
        return {k[:-2] + ".p" if k.endswith("_p") else k: v for k, v in p.items()}

    def hump(name, length, stride, amp):
        c = add(name, length, loop=True, stride=stride)
        for i in range(17):
            u = i / 16
            pose = P(body_p=(0, max(0, wave(u, 2.2 * amp)), 0), body=(wave(u, 9 * amp, .1), 0, 0), chest=(wave(u, 12 * amp, .4, 6), 0, 0), head=(wave(u, 10 * amp, .85, -4), 0, 0), jaw=(-4, 0, 0), bell=(wave(u, 24 * amp, .2), 0, 0),
                  tail1=(wave(u, 16 * amp, .6), 0, 0), tail2=(wave(u, 20 * amp, .5, 4), 0, 0), **fins(wave(u, 34 * amp, .3), wave(u, 14 * amp, .3)))
            # the flippers stay on the ground while they push back and the body is up, and lift to reach ahead
            want = max(0, -wave(u, 2.4 * amp, .05))
            for _ in range(12):
                x, y, z = pose["fin_r"]
                z = max(-48, min(40, z + 7 * (want - m.place(m.world(pose_of(pose)), "fin_r", (12.5, 0, -3))[1])))
                pose |= dict(fin_r=(x, y, z), fin_l=(x, -y, -z))
            c.key(round(u * length, 4), "l", pose)
        c.event(0, "step", "body")
    hump("walk", .56, .6, .6)
    hump("run", .4, 1.7, 1)
    c = add("charge", .5, loop=True, stride=5)            # flat out on its belly, spray to either side
    for i in range(9):
        u = i / 8
        c.key(round(u * .5, 4), "l", P(body_p=(0, wave(u, .3, 0, -.2, 2), 0), body=(0, 0, wave(u, 5)), chest=(-14, 0, 0), head=(12, 0, 0), jaw=(-16, 0, 0), bell=(-60, 0, wave(u, 20)), tail1=(wave(u, 8), 0, 0), tail2=(wave(u, 12, .2), 0, 0), **fins(-60, 40, 10)))
    up = P(body=(6, 0, 0), chest=(26, 0, 0), head=(16, 0, 0), jaw=(-24, 0, 0), bell=(-30, 0, 0), tail2=(24, 0, 0), **fins(0, 0, 0))
    c = add("alert", .7).key(0, _pose=REST).key(.18, "e", up).key(.28, "s", jaw=(-4, 0, 0)).key(.38, "s", jaw=(-26, 0, 0)).key(.7, "s", REST).event(.14, "chirp")
    # Slap: reared up high on its tail, both flippers wide, then down flat.
    c = add("slap", 1.1, active=.55, recover=.72).key(0, _pose=REST).key(.32, "o", P(body=(30, 0, 0), body_p=(0, 3, 2), chest=(30, 0, 0), head=(-20, 0, 0), jaw=(-14, 0, 0), tail1=(26, 0, 0), tail2=(8, 0, 0), bell=(-40, 0, 0), **fins(0, 0, 70))).key(.55, "s", body=(34, 0, 0), fin_r=(0, 0, 84), fin_l=(0, 0, -84))
    c.key(.63, "i", P(body=(-4, 0, 0), body_p=(0, .6, -3.6), chest=(-10, 0, 0), head=(14, 0, 0), jaw=(-10, 0, 0), tail2=(30, 0, 0), bell=(40, 0, 0), **fins(0, 30, -4))).key(.76, "s", body_p=(0, .2, -3.4)).key(1.1, "s", REST).event(.05, "growl").event(.6, "hit")
    # It rocks back on its tail and flaps for a grip, then it is on its way.
    c = add("rock", 1.1, active=.85, recover=.9).key(0, _pose=REST)
    for i in range(5):
        k = 1 if i % 2 else -1
        c.key(round(.14 + .15 * i, 3), "s", P(body_p=(0, 1, 1.6 + i * .4), body=(12, 0, 5 * k), chest=(14, 0, 0), head=(-12, 0, 0), jaw=(-8, 0, 0), bell=(-20, 0, 20 * k), tail1=(12, 0, 0), tail2=(30 * (i % 2), 0, 0), **fins(20 * k, 0, 24 + 16 * k))).event(round(.14 + .15 * i, 3), "thump")
    c.key(.85, "s", body_p=(0, 1.2, 4)).key(.9, "i", P(body_p=(0, 0, -2), chest=(-12, 0, 0), head=(10, 0, 0))).key(1.1, "s", REST).event(.05, "growl")
    c = add("bark", 1.4, active=.7, recover=.95).key(0, _pose=REST).key(.35, "o", P(body=(-4, 0, 0), chest=(-10, 0, 0), head=(-14, 0, 0), bell=(20, 0, 0), **fins(0, 0, 10))).key(.7, "s", chest=(-13, 0, 0), body_p=(0, 0, 1.6))
    c.key(.76, "i", up)
    for i in range(3):
        c.key(round(.82 + .06 * i, 3), "l", jaw=(-34 if i % 2 else -14, 0, 0), head=(20 if i % 2 else 12, 0, 0))
    c.key(1.4, "s", REST).event(.05, "growl").event(.72, "roar")
    c = add("hurt", .32, mask="auto").key(0, _pose=REST).key(.07, "o", P(body_p=(0, .4, 1.8), body=(4, 8, 6), chest=(16, 0, 0), head=(16, 12, 0), jaw=(-20, 0, 0), bell=(-40, 0, 20), **fins(0, 0, 30))).key(.32, "s", REST).event(0, "hurt")
    c = add("stagger", 1.2, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.2, 4), "l", P(body=(0, wave(u, 7, .25), wave(u, 10)), chest=(-6, 0, wave(u, 8, .1)), head=(-10, wave(u, 14, .1), wave(u, 12)), jaw=(-12, 0, 0), bell=(wave(u, 20), 0, wave(u, 30)), tail2=(wave(u, 14), 0, 0), **fins(0, 20, 14)))
    c = add("defeated", 1.1).key(0, _pose=P(head=(20, 0, 0))).key(.3, "o", body=(10, 20, 80), body_p=(0, 6, 0), **fins(0, 0, 50)).key(.6, "i", body=(0, 40, 180), body_p=(0, 7, 0), jaw=(-16, 0, 0)).key(.75, "o", body=(0, 44, 172), body_p=(0, 8, 0), **fins(0, 0, 20)).key(1.1, "s", body=(0, 44, 180), body_p=(0, 7, 0), tail2=(-10, 0, 0), **fins(0, 0, 0)).event(.6, "thud")
    for c in out:
        c.raise_tail()
    m.keep_above_ground(c)
    return out


MODELS = [(seal, clips)]
