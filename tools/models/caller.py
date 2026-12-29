"""The tide caller: a thing the deep sent up when the Sunkbell fell silent. Its head is a great glass bell of jelly with a light for a
clapper, it walks on its own trailing arms, and it leads the drowned with a horn made from a shell. 2.4 m tall."""
import math

from boxkit import Clip, Model, wave

ARMS = [(-6, -4), (0, -6), (6, -4), (6, 3), (0, 5.6), (-6, 3)]


def caller():
    m = Model("enemy.tide_caller", palette=dict(bell="#7fd3d8", bell_light="#c4f1ea", bell_dark="#3f8fa8", rim="#e46f9a", heart="#fff1a8", robe="#2f4f7f", robe_dark="#223a61", robe_light="#4a72a8", skin="#a9dcd6", shell="#f3dcb6", shell_dark="#c98f62", cord="#d8a83c", eye="#1b2740"))
    m.glow = ["heart", "rim"]
    m.bone("body", None, 0, 14, 0)
    m.bone("chest", "body", 0, 20, 0)
    m.bone("head", "chest", 0, 30, 0)
    m.bone("heart", "head", 0, 40, 0)
    for s, x in ("r", 1), ("l", -1):
        m.bone("arm_" + s, "chest", 6.6 * x, 27, 0)
        m.bone("fore_" + s, "arm_" + s, 8 * x, 20.6, 0)
        m.bone("hand_" + s, "fore_" + s, 8 * x, 14.4, 0)
    for i, (x, z) in enumerate(ARMS):
        m.bone(f"leg{i}", "body", x, 13, z)
        m.bone(f"tip{i}", f"leg{i}", x, 6, z)
    for i in range(8):
        a = math.radians(45 * i + 22.5)
        m.bone(f"hem{i}", "head", 8.6 * math.sin(a), 34.4, 8.6 * math.cos(a))
    m.upper = ["chest"]
    m.socket("mouth", "hand_r", 8, 14, -14)
    # robe: a stepped skirt over the walking arms, belted with bell-cord
    m.blob("body", 0, 15, 0, 8.6, 5, 7.8, lambda x, y, z: "robe_dark" if y < 12.4 else "robe", cell=1.5, power=3)
    m.mid("chest", 18.6, -4.6, 12, 9.6, 9.2, "robe")
    m.mid("chest", 19.4, -5.2, 5, 8, 1, "robe_light")
    m.mid("chest", 18.2, -5, 12.8, 1.4, 10, "cord")
    m.mid("chest", 26.6, -5.4, 15, 2.4, 10.8, "robe_dark")
    m.mid("chest", 28.6, -3, 6, 3, 6, "skin")
    for i, (x, z) in enumerate(ARMS):
        m.box(f"leg{i}", x - 1.7, 5.6, z - 1.75, 3.4, 8, 3.5, "bell_dark" if i % 2 else "skin")
        m.box(f"tip{i}", x - 1.3, 0, z - 1.3, 2.6, 6.2, 2.6, "bell" if i % 2 else "bell_dark")
        m.box(f"tip{i}", x - 1.5, -.1, z - 3.4, 3, 1.4, 3.4, "rim")
    # the bell
    shade = lambda x, y, z: "bell_light" if y > 43.4 or (abs(x) < 2 and y > 40) else "bell_dark" if y < 36.6 else "bell"
    m.blob("head", 0, 40, 0, 10.4, 6.6, 10.4, shade, cell=1.75, power=2.7)
    m.mid("head", 33.2, -9.8, 19.6, 1.6, 19.6, "rim")
    m.mid("heart", 30.4, -2, 4, 4, 4, "heart")
    m.pair("head", 2.8, 37.6, -11.1, 3, 3.6, 1.4, "eye")
    m.pair("head", 3.4, 39.2, -11.4, 1.1, 1.1, .6, "heart")
    for i in range(8):
        a = math.radians(45 * i + 22.5)
        x, z = 8.6 * math.sin(a), 8.6 * math.cos(a)
        m.box(f"hem{i}", x - .8, 34.4 - (9 if i % 2 else 6), z - .8, 1.6, 9 if i % 2 else 6, 1.6, "bell_light" if i % 2 else "rim")
    for s in "rl":
        x = 8 if s == "r" else -8
        m.box("arm_" + s, x - 2.5, 20, -2.6, 5, 7.6, 5.2, "robe")
        m.box("fore_" + s, x - 3.2, 14, -3.2, 6.4, 6.6, 6.4, "robe_dark")
        m.box("hand_" + s, x - 1.5, 11, -1.6, 3, 3.6, 3.2, "skin")
    # the horn: a long shell, mouth forward
    for i, (r, d) in enumerate(((1, 3), (1.6, 3), (2.4, 3.4), (3.3, 3.2))):
        m.box("hand_r", 8 - r, 12.5 - r, 4 - 4 * i - d, r * 2, r * 2, d + .8, "shell" if i % 2 else "shell_dark")
    m.box("hand_r", 5.6, 10, -12, 4.8, 4.8, .8, "rim")
    return m


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def legs(u, step, lift):
        p = {}
        for i in range(6):
            ph = u + i % 3 / 3 + (.5 if i > 2 else 0)
            p[f"leg{i}"] = (wave(ph, step), 0, 0)
            p[f"tip{i}"] = (wave(ph, lift, .2, -lift), 0, 0)
        return p

    def hem(u, amp, open_=0):
        p = {}
        for i in range(8):
            a = math.radians(45 * i + 22.5)
            k = open_ + wave(u, amp, i / 8)
            p[f"hem{i}"] = (-k * math.cos(a), 0, k * math.sin(a))
        return p
    calm = dict(body=(0, 0, 0), body_p=(0, 0, 0), chest=(-4, 0, 0), head=(4, 0, 0), head_s=(1, 1, 1), heart_p=(0, 0, 0), arm_r=(16, 0, 8), fore_r=(44, 0, 0), hand_r=(-50, 0, 0), arm_l=(10, 0, -12), fore_l=(24, 0, 0), hand_l=(0, 0, 0), **legs(0, 0, 0), **hem(0, 0))
    P = lambda **k: dict(calm, **k)
    REST = P()
    pulse = lambda u, a=.06: (1 + wave(u, a), 1 - wave(u, a), 1 + wave(u, a))
    c = add("idle", 2.8, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 2.8, 4), "l", P(body_p=(0, wave(u, .5, 0, .2), 0), head_s=pulse(u), head=(4, wave(u, 8), 0), heart_p=(wave(u, 1.2), 0, 0), arm_l=(10 + wave(u, 6, .2), 0, -12), **legs(u, 3, 4), **hem(u, 7)))
    for name, length, stride, step, lean in ("walk", .9, .9, 18, -4), ("run", .55, 2, 28, -14):
        c = add(name, length, loop=True, stride=stride)
        for i in range(17):
            u = i / 16
            c.key(round(u * length, 4), "l", P(body=(lean, 0, wave(u, 3)), body_p=(0, wave(u, .5, 0, .4, 2), 0), head=(4 - lean, 0, 0), head_s=pulse(u, .07), heart_p=(wave(u, 1.6), 0, 0), **legs(u, step, step * .7), **hem(u, 10, -lean)))
    up = P(chest=(14, 0, 0), head=(10, 0, 0), body_p=(0, 1, 1), arm_r=(150, 0, 14), fore_r=(50, 0, 0), hand_r=(-20, 0, 0), arm_l=(120, 0, -50), fore_l=(20, 0, 0))
    c = add("alert", .9).key(0, _pose=REST).key(.3, "o", dict(up, **hem(0, 0, 40)), head_s=(1.14, .9, 1.14)).key(.6, "s", head_s=(.94, 1.08, .94), heart_p=(3, 0, 0)).key(.9, "s", REST).event(.28, "chirp")
    # Jet: horn to the front, the bell filling behind it.
    c = add("jet", 1.5, active=.7, recover=.95).key(0, _pose=REST)
    c.key(.35, "o", P(body_p=(0, -.6, 2), chest=(8, -18, 0), head=(2, 16, 0), head_s=(1.22, 1.12, 1.22), arm_r=(40, 0, 10), fore_r=(80, 0, 0), hand_r=(-60, 0, 0), arm_l=(50, 0, -10), **hem(0, 0, 24))).key(.7, "s", head_s=(1.28, 1.16, 1.28), body_p=(0, -.8, 2.6))
    c.key(.76, "i", P(body_p=(0, -.4, -2), chest=(-14, 10, 0), head=(10, -8, 0), head_s=(.88, .9, .88), arm_r=(70, 0, 2), fore_r=(16, 0, 0), hand_r=(-10, 0, 0), arm_l=(-20, 0, -30), **hem(0, 0, -10))).key(.95, "s", body_p=(0, -.4, -1.4)).key(1.5, "s", REST).event(.05, "inflate").event(.72, "hit")
    # The tide line: horn high in both hands, then its mouth to the ground.
    c = add("ebb", 1.9, active=1.0, recover=1.15).key(0, _pose=REST).key(.45, "o", dict(up, arm_l=(150, 0, -10), fore_l=(50, 0, 0), **hem(0, 0, 50)), head_s=(1.1, 1.1, 1.1)).key(1.0, "s", body_p=(0, 2, 1.6), chest=(20, 0, 0))
    c.key(1.08, "i", P(body_p=(0, -2, -2), body=(-8, 0, 0), chest=(-30, 0, 0), head=(26, 0, 0), arm_r=(56, 0, 0), fore_r=(8, 0, 0), hand_r=(-34, 0, 0), arm_l=(60, 0, 10), fore_l=(8, 0, 0), **hem(0, 0, -12))).key(1.3, "s", body_p=(0, -2, -2)).key(1.9, "s", REST).event(.05, "growl").event(1.02, "hit")
    # Mending: the horn is blown to the sky and the heart swings like a clapper.
    c = add("mend", 2.2, active=1.2, recover=1.6).key(0, _pose=REST)
    c.key(.3, "o", P(chest=(12, 0, 0), head=(-6, 0, 0), arm_r=(100, 0, 0), fore_r=(90, 0, 0), hand_r=(-20, 0, 0), arm_l=(90, 0, -60), **hem(0, 0, 30)))
    for i in range(8):
        k = 1 if i % 2 else -1
        c.key(round(.45 + .15 * i, 3), "s", heart_p=(3.4 * k, 0, 0), head=(-6, 0, 7 * k), head_s=(1.1, .95, 1.1) if i % 2 else (.96, 1.06, .96), arm_l=(90 + 14 * k, 0, -60))
    c.key(2.2, "s", REST).event(.3, "roar")
    c = add("hurt", .36, mask="auto").key(0, _pose=REST).key(.08, "o", P(chest=(12, 10, 0), body_p=(0, 0, 1.6), head=(-8, 0, 10), head_s=(1.16, .8, 1.16), **hem(0, 0, 36))).key(.36, "s", REST).event(0, "hurt")
    c = add("stagger", 1.4, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.4, 4), "l", P(body=(0, 0, wave(u, 6)), body_p=(wave(u, 1), -1.4, 0), chest=(-22, wave(u, 8, .2), 0), head=(-10, 0, wave(u, 16, .1)), head_s=pulse(u, .12), heart_p=(wave(u, 3, .3), 0, 0), arm_r=(6, 0, 10), fore_r=(10, 0, 0), arm_l=(6, 0, -10), fore_l=(10, 0, 0), **hem(u, 16)))
    c = add("defeated", 1.6).key(0, _pose=P(chest=(16, 0, 0), head_s=(1.2, .9, 1.2))).key(.5, "s", body_p=(0, -5, 0), chest=(-14, 0, 8), head=(0, 0, 14), **legs(.2, 40, 20)).key(1.0, "i", body_p=(0, -10, 0), body=(0, 0, 6), chest=(-30, 0, 14), head_s=(1.3, .55, 1.3), arm_r=(30, 0, 50), arm_l=(30, 0, -50), fore_r=(0, 0, 0), fore_l=(0, 0, 0)).key(1.6, "s", head_s=(1.36, .45, 1.36), heart_p=(0, 2, 0)).event(1.0, "thud")
    m.keep_above_ground(c)
    return out


MODELS = [(caller, clips)]
