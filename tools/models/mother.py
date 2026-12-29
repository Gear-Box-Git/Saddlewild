"""Mother Snapper, the boss of Marrow Ford: the pack's shape grown old and enormous. 2.9 m tall and nearly 6 m long.
Her clutch rides in the moss on her back; a cracked bell is still roped to her tail. One unit here is 10 cm."""
from boxkit import Clip, Model, cycle, wave

LEGS = [(s + "leg_" + r, s + "foot_" + r, (x * 10.5, 0, z), k) for s, z, k in (("f", -6, 1), ("h", 9, -1)) for r, x in (("r", 1), ("l", -1))]


def mother():
    m = Model("enemy.mother_snapper", unit=.1, palette=dict(green="#3a7f4c", green_dark="#27573a", green_light="#54995a", pink="#ec7f90", cream="#ecd7a8", eye="#fff6dc", iris="#f2b134", pupil="#1b1716", glint="#ffffff",
              tooth="#fffdf0", mouth="#8c2f41", tongue="#e8707f", claw="#20412f", plate="#6d5a49", plate_light="#8b7560", lid="#2f6b41", moss="#8fae3c", moss_dark="#6d8a30", egg="#f7ecd4", egg_spot="#f08a98", rope="#7a4b26", copper="#c9793e", copper_dark="#8f4f27", cap="#7be0c8", sac="#f0b9a0"))
    m.glow = ["cap"]
    m.bone("body", None, 0, 11, 4)
    m.bone("neck", "body", 0, 13, -7)
    m.bone("head", "neck", 0, 14, -9)
    m.bone("jaw", "neck", 0, 12, -9)
    m.bone("tongue", "jaw", 0, 12, -12)
    m.bone("sac", "jaw", 0, 8, -14)
    for s, x in ("r", 1), ("l", -1):
        m.bone("eye_" + s, "head", 6.4 * x, 20, -13)
        m.bone("lid_" + s, "eye_" + s, 6.4 * x, 26, -16.6, scale=(.001, .001, .001))
    for u, f, s, _ in LEGS:
        m.bone(u, "body", s[0], 9.5, s[2])
        m.bone(f, u, s[0], 5.2, s[2])
        toes = f.replace("foot", "toes")
        m.bone(toes, f, s[0], 1.8, s[2])
        m.feet[f] = (toes, s)
    m.bone("tail1", "body", 0, 11, 14)
    m.bone("tail2", "tail1", 0, 10, 21.5)
    m.bone("tail3", "tail2", 0, 9.4, 28)
    m.bone("bell", "tail2", 0, 6.6, 22.4)
    m.blink, m.upper, m.drag = "lid", ["neck"], ["tail1", "tail2", "tail3"]
    m.socket("mouth", "jaw", 0, 13, -25)

    # body: belly, barrel, a humped back
    m.mid("body", 4.4, -8, 19, 4, 21, "cream")
    m.mid("body", 7.6, -9, 23, 9.8, 23.4, "green")
    m.mid("body", 17, -7.6, 18.6, 2.6, 20.4, "green")
    m.mid("body", 19.2, -4.8, 12.6, 1.6, 15, "green_dark")
    for z in -6.4, -.6, 5.2, 11:
        m.mid("body", 9.4, z, 23.8, 6.4, 2.2, "pink")
        m.mid("body", 15.4, z + .02, 19.6, 3.9, 2.16, "pink")
    for z, w in (-3.4, 24.6), (2.4, 25), (8.2, 24.6):
        m.mid("body", 11, z, w, 3, 2, "green_dark")
    # stone-hard shoulders, and the nest of moss with her clutch in it
    m.pair("body", 8.4, 15.6, -8.4, 4.6, 3.8, 6, "plate")
    m.pair("body", 8.9, 19, -7.8, 3.4, 1, 4.4, "plate_light")
    m.pair("body", 8.2, 15.4, 7, 4.2, 3.4, 6, "plate")
    m.pair("body", 8.7, 18.4, 7.8, 3, 1, 4.4, "plate_light")
    m.mid("body", 20.4, -3.4, 11, 1.4, 12.4, "moss")
    m.mid("body", 21.6, -3.9, 12.2, 1, 2.4, "moss_dark")
    m.mid("body", 21.6, 7.2, 12.2, 1, 2.4, "moss_dark")
    m.pair("body", 4.2, 21.5, -1.8, 2.1, 1.1, 9.2, "moss_dark")
    for x, z, h in (-2.6, .6, 3.4), (1.2, -.8, 4), (.4, 3.4, 3.2), (-3.2, 4.2, 2.8):
        m.box("body", x - 1.3, 21.4, z - 1.3, 2.6, h - .6, 2.6, "egg")
        m.box("body", x - .8, 21.4 + h - .7, z - .8, 1.6, .7, 1.6, "egg")
        m.box("body", x - 1.42, 22.1, z - .5, 2.84, .8, .9, "egg_spot")
    for x, z, h in (7.2, 1.2, 1.6), (-7.4, 3.2, 1.2), (-6.9, -2.6, 1.8):
        m.box("body", x - .3, 19.5, z - .3, .6, h, .6, "cream")
        m.box("body", x - 1, 19.5 + h, z - 1, 2, .7, 2, "cap")
    # neck
    m.mid("neck", 7.4, -11.4, 20.4, 10, 5.6, "green")
    m.mid("neck", 6.2, -10.9, 15, 1.5, 5, "cream")
    # upper jaw, wide as the body
    m.mid("head", 13.6, -26, 23.4, 4.6, 18, "green")
    m.mid("head", 18, -23.4, 19.4, 2.6, 15.6, "green")
    m.mid("head", 15.3, -26.9, 14, 3, 1.2, "green_light")
    m.pair("head", 2.2, 16.4, -27.5, 1.9, 1.4, .9, "green_dark")
    m.mid("head", 12.9, -24.6, 20.1, .9, 15.8, "mouth")
    m.mid("head", 20.4, -19, 3.4, .9, 10.6, "pink")
    m.pair("head", 7.4, 18.4, -21.6, 2.4, .9, 8, "pink")
    m.pair("head", 9.4, 14.6, -13.4, 2.9, 2, 5, "plate")
    # lower jaw with a pouch that swells
    m.mid("jaw", 6.9, -24.8, 22, 4.4, 16.4, "cream")
    m.mid("jaw", 10.4, -25.4, 22.8, 1.8, 17, "green_dark")
    m.mid("jaw", 11.9, -23.4, 19, .7, 14.6, "mouth")
    m.blob("sac", 0, 6.4, -15.6, 8.6, 2.7, 6.8, "sac", cell=1.7, power=2.8)
    m.mid("tongue", 12.3, -21.4, 8.6, 1, 11, "tongue")
    m.mid("tongue", 12.5, -22.6, 6.4, .7, 1.6, "tongue")
    for x in -9.8, -5.4, 3.4, 7.8:
        m.box("head", x, 10.7, -25.8, 2, 3.2, 2, "tooth")
    m.pair("head", 9, 11.3, -20.6, 1.9, 2.6, 2.2, "tooth")
    m.pair("head", 9, 11.7, -15.4, 1.9, 2.2, 2.2, "tooth")
    for x in -7.6, -1, 5.6:
        m.box("jaw", x, 12, -25.2, 2, 2.8, 1.9, "tooth")
    m.pair("jaw", 9.8, 11.8, -23.6, 2.1, 4.6, 2.2, "tooth")
    # eyes on stalks under heavy brows, with lashes
    m.pair("eye_{}", 2.7, 19.6, -16, 7.4, 7.4, 7, "eye")
    m.pair("eye_{}", 2.4, 24.8, -16.4, 8, 4, 8, "green")
    m.pair("eye_{}", 3.7, 20.6, -16.6, 4.6, 4.6, .8, "iris")
    m.pair("eye_{}", 4.7, 20.8, -17, 2.4, 4.2, .6, "pupil")
    for s, x in ("r", 4.9), ("l", -5.9):
        m.box("eye_" + s, x, 23.4, -17.3, 1.1, 1.1, .5, "glint")
    m.pair("eye_{}", 9.8, 25.6, -17.6, 1, .7, 3, "pupil")
    m.pair("eye_{}", 10.1, 24.2, -17.2, 1.8, .7, .8, "pupil")
    m.pair("lid_{}", 2.6, 19.5, -17.5, 7.6, 6.2, 1, "lid")
    for u, f, s, _ in LEGS:
        x, z, big = s[0], s[2], u[0] == "h"
        m.box(u, x - 3.5, 4.2, z - 4, 7, 9, 8 + big, "green")
        m.box(u, x - 3.8, 8.6, z - 3.1, 7.6, 1.7, 6.4 + big, "pink")
        m.box(f, x - 3.1, 1.2, z - 3.3, 6.2, 5, 6.6, "green_dark")
        t = f.replace("foot", "toes")
        m.box(t, x - 3.8, 0, z - 4.6, 7.6, 2.2, 8.6, "claw")
        for a in -3.2, -.8, 1.6:
            m.box(t, x + a, .1, z - 6, 1.6, 1.5, 1.9, "tooth")
    # tail: three thick segments, plated on top, ending in a knobbed club
    m.mid("tail1", 6.2, 13.4, 15, 8.8, 9, "green")
    m.mid("tail1", 14.7, 14.8, 7, 1.7, 6.6, "plate")
    m.mid("tail1", 7.4, 16.6, 15.8, 5.4, 2.2, "pink")
    m.mid("tail2", 6.4, 21.4, 10.4, 6.6, 7.6, "green")
    m.mid("tail2", 12.7, 22.4, 5, 1.5, 5, "plate")
    m.mid("tail2", 7.2, 24, 11.2, 4.4, 2, "pink")
    # the rope and the cracked bell
    m.mid("tail2", 6.1, 21.8, 11.6, 7.2, 1.3, "rope")
    m.mid("bell", 2.3, 20.7, 4, 3.4, 3.4, "copper")
    m.mid("bell", 1.5, 20.3, 4.8, 1, 4.2, "copper_dark")
    m.mid("bell", 5.6, 21.5, 1.2, .9, 1.7, "rope")
    m.box("bell", 1.7, 2.2, 21.6, .36, 2.4, .5, "pupil")
    m.mid("tail3", 6.8, 28, 6.6, 4.8, 5, "green_dark")
    m.mid("tail3", 5.8, 32, 9.4, 6.8, 5.2, "plate")
    m.mid("tail3", 7.4, 33, 11, 3.4, 3, "plate_light")
    m.mid("tail3", 12.2, 33, 3, 1.8, 3, "plate_light")
    return m


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def P(f=0, h=0, lift=0, **pose):
        """Feet planted; `lift` raises the front pair by that many units."""
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for u, l, s, k in LEGS:
            front = u[0] == "f"
            m.leg_ik(p, u, l, s, (s[0], lift if front else 0, s[2] + (f if front else h)), k, -20 if front and lift else 0)
        return {k.replace(".p", "_p"): v for k, v in p.items()}

    eyes = lambda x=0, z=0: dict(eye_r=(x, 0, -z), eye_l=(x, 0, z))
    calm = dict(body_p=(0, -.7, 0), body=(0, 0, 0), neck=(0, 0, 0), head=(3, 0, 0), jaw=(-3, 0, 0), tongue=(0, 0, 0), bell=(0, 0, 0), tail1=(-4, 0, 0), tail2=(4, 0, 0), tail3=(6, 0, 0), sac_s=(1, 1, 1), **eyes())
    REST = P(**calm)
    shut, opened = dict(lid_r_s=(1, 1, 1), lid_l_s=(1, 1, 1)), dict(lid_r_s=(.001,) * 3, lid_l_s=(.001,) * 3)

    c = add("idle", 3.2, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 3.2, 4), "l", P(**dict(calm, body_p=(0, wave(u, .3, 0, -.9), 0), neck=(wave(u, 1.6, .1), wave(u, 5), 0), head=(wave(u, 2, .2, 4), 0, 0), jaw=(wave(u, 1.5, .3, -4), 0, 0), bell=(wave(u, 3), 0, wave(u, 6)), sac_s=(1, wave(u, .12, .1, 1.05), 1),
              eye_r=(wave(u, 3), wave(u, 6, .1), 0), eye_l=(wave(u, 3, .4), wave(u, 6, .1), 0), tail1=(-4, wave(u, 7), 0), tail2=(4, wave(u, 9, -.12), 0), tail3=(6, wave(u, 12, -.22), 0))))

    def gait(amp, lean, mouth):
        def pose(u):
            return dict(body_p=(wave(u, .5 * amp), wave(u, .4 * amp, .05, -2.4, 2), 0), body=(lean, wave(u, 3 * amp), wave(u, 3 * amp, .25)), neck=(wave(u, 2 * amp, .3, -lean, 2), wave(u, -5 * amp), 0), head=(wave(u, 2 * amp, .2, mouth, 2), 0, 0), jaw=(wave(u, -3 * amp, .2, -mouth, 2), 0, 0),
                        bell=(wave(u, 9 * amp, 0, 0, 2), 0, wave(u, 12 * amp)), tail1=(-3, wave(u, -9 * amp), 0), tail2=(4, wave(u, -11 * amp, -.1), 0), tail3=(6, wave(u, -13 * amp, -.2), 0), sac_s=(1, wave(u, .08 * amp, 0, 1, 2), 1))
        return pose
    ls = lambda a, b, c_, d: [(u, l, s, ph, k) for (u, l, s, k), ph in zip(LEGS, (a, b, c_, d))]
    out.append(cycle(m, "walk", 1.05, gait(1, 0, 3), ls(0, .5, .75, .25), stride=1.35, stance=.6, lift=2.2, toe=25))
    out.append(cycle(m, "run", .72, gait(1.5, -3, 8), ls(0, .5, .5, 0), stride=2.6, stance=.34, lift=3, over=1.2, toe=30))
    out.append(cycle(m, "charge", .44, gait(1.9, -1, 18), ls(0, .12, .5, .62), stride=4.4, stance=.2, lift=3.6, over=2, toe=35))

    roar = dict(body=(9, 0, 0), body_p=(0, -.4, 1.5), neck=(10, 0, 0), head=(34, 0, 0), jaw=(-30, 0, 0), tongue=(14, 0, 0), tail1=(12, 0, 0), tail2=(12, 0, 0), tail3=(14, 0, 0), bell=(-10, 0, 0), sac_s=(1.1, 1.5, 1.1), **eyes(-14, 6))
    crouch = dict(body_p=(0, -2.6, 0), body=(-4, 0, 0), neck=(-10, 0, 0), head=(-2, 0, 0), jaw=(1, 0, 0), tail1=(-10, 0, 0), tail2=(-4, 0, 0), tail3=(0, 0, 0), **eyes(10))
    c = add("alert", 1.7).key(0, _pose=REST).key(.35, "o", P(**dict(calm, **crouch))).key(.6, "e", P(**dict(calm, **roar)))
    for i in range(5):
        c.key(round(.72 + i * .14, 3), "l", head=(34 + (3 if i % 2 else -3), 4 if i % 2 else -4, 0), jaw=(-30 - (3 if i % 2 else 0), 0, 0), bell=(-10, 0, 14 if i % 2 else -14))
    c.key(1.7, "s", REST).event(.05, "growl").event(.55, "roar")

    # The whole head goes back and up, mouth wide: then it is where you were.
    c = add("snap", 1.81, active=.65, recover=.81).key(0, _pose=REST)
    c.key(.36, "o", P(f=1, h=0, **dict(calm, body_p=(0, -1.4, 4), body=(6, 0, 0), neck=(14, 0, 0), head=(38, 0, 0), jaw=(-30, 0, 0), tongue=(10, 0, 0), tail1=(-10, 0, 0), bell=(16, 0, 0), **eyes(-20, 8)))).key(.65, "s", body_p=(0, -1.6, 4.6), head=(42, 0, 0), jaw=(-33, 0, 0))
    c.key(.74, "i", P(f=-1.5, h=-1, **dict(calm, body_p=(0, -1.6, -4), body=(-5, 0, 0), neck=(-9, 0, 0), head=(26, 0, 0), jaw=(-22, 0, 0), tail1=(10, 0, 0), tail2=(10, 0, 0), bell=(-20, 0, 0), **eyes(10)))).key(.79, "i", head=(-3, 0, 0), jaw=(3, 0, 0))
    c.key(.95, "o", head=(4, 0, 0), jaw=(-3, 0, 0), bell=(12, 0, 0)).key(1.3, "s", neck=(-6, 0, 0)).key(1.81, "s", REST).event(.05, "growl").event(.79, "hit")

    # She coils away from the blow, tail drawn round, then whips right about. The body turns a full circle.
    c = add("tail", 1.85, active=.8, recover=1.05).key(0, _pose=REST)
    c.key(.45, "o", P(**dict(calm, body_p=(0, -2, 0), body=(0, 24, 0), neck=(0, 18, 0), head=(6, 0, 0), jaw=(-8, 0, 0), tail1=(4, 26, 0), tail2=(6, 30, 0), tail3=(8, 34, 0), **eyes(0, 4)))).key(.8, "s", body=(0, 30, 0), tail1=(4, 30, 0), tail2=(6, 34, 0), tail3=(8, 38, 0))
    legs = {k: v for k, v in REST.items() if "leg" in k or "foot" in k or "toes" in k}
    c.key(.86, "i", dict(legs, body=(0, -70, 0), body_p=(0, -1, 0), neck=(0, -14, 0), tail1=(0, 34, 0), tail2=(0, 34, 0), tail3=(0, 30, 0))).key(.96, "l", body=(0, -230, 0)).key(1.05, "o", dict(legs, body=(0, -352, 0), neck=(0, 6, 0), tail1=(0, 10, 0), tail2=(2, 4, 0), tail3=(4, -8, 0)))
    c.key(1.25, "o", P(**dict(calm, body_p=(0, -2, 0), body=(0, -366, 0), neck=(-8, 4, 0), tail1=(-6, -16, 0), tail2=(0, -18, 0), tail3=(0, -20, 0)))).key(1.85, "s", P(**dict(calm, body=(0, -360, 0)))).event(.05, "growl").event(.82, "hit")

    # Front feet high, a held breath, then all her weight.
    up = lambda k=1: P(h=1, lift=9 * k, **dict(calm, body_p=(0, 2.6 * k, 3 * k), body=(25 * k, 0, 0), neck=(-6 * k, 0, 0), head=(10 * k, 0, 0), jaw=(-16 * k, 0, 0), tail1=(-26 * k, 0, 0), tail2=(4, 0, 0), tail3=(8, 0, 0), bell=(-22 * k, 0, 0), **eyes(12)))
    down = P(f=-1, h=0, **dict(calm, body_p=(0, -3, -1), body=(-5, 0, 0), neck=(-6, 0, 0), head=(-2, 0, 0), jaw=(1, 0, 0), tail1=(12, 0, 0), tail2=(12, 0, 0), tail3=(12, 0, 0), bell=(16, 0, 0), sac_s=(1.15, .8, 1.1), **eyes(18)))
    c = add("stomp", 2.2, active=1.0, recover=1.1).key(0, _pose=REST).key(.3, "o", P(**dict(calm, **crouch))).key(.7, "o", up()).key(.92, "s", up(1.05)).key(1.0, "i", down).key(1.1, "l", body_p=(0, -3.2, -1)).key(1.5, "s", down).key(2.2, "s", REST).event(.05, "growl").event(1.0, "hit")
    c = add("stampede", 4.0, active=1.0, recover=2.7).key(0, _pose=REST).key(.3, "o", P(**dict(calm, **crouch))).key(.7, "o", up()).key(.92, "s", up(1.05)).key(1.0, "i", down)
    for t in 1.567, 2.133:
        c.key(round(t - .3, 3), "o", up(.8)).key(round(t - .08, 3), "s", up(.85)).key(t, "i", down)
    c.key(2.7, "s", P(**dict(calm, body_p=(0, -2.4, 0), neck=(-8, 0, 0), jaw=(-14, 0, 0), tongue=(-6, 0, 0)))).key(4.0, "s", REST).event(.05, "growl").event(1.0, "hit")

    # The pouch fills under her chin, the head tips back, and it comes up in gulps.
    full = (1.35, 2.1, 1.25)
    c = add("spray", 2.7, active=.9, recover=1.9).key(0, _pose=REST).key(.5, "s", P(**dict(calm, body_p=(0, -1.8, 1), neck=(-6, 0, 0), head=(4, 0, 0), sac_s=full))).key(.9, "s", P(**dict(calm, body_p=(0, -1, 2.4), body=(8, 0, 0), neck=(16, 0, 0), head=(20, 0, 0), jaw=(-6, 0, 0), sac_s=full, **eyes(-16, 6))))
    for i in range(4):
        t = .9 + .25 * i
        k = 1 - i * .22
        c.key(round(t + .07, 3), "i", P(**dict(calm, body_p=(0, -1.8, -.6), body=(4, 0, 0), neck=(10, 0, 0), head=(38, 0, 0), jaw=(-26, 0, 0), tongue=(12, 0, 0), sac_s=(1 + .3 * k, 1 + .8 * k, 1 + .2 * k)))).key(round(t + .23, 3), "o", P(**dict(calm, body_p=(0, -1.2, 1.4), body=(7, 0, 0), neck=(14, 0, 0), head=(26, 0, 0), jaw=(-14, 0, 0), sac_s=(1 + .3 * k, 1 + .9 * k, 1 + .2 * k))))
    c.key(2.7, "s", REST).event(.05, "inflate").event(.95, "hit")

    c = add("call", 2.4, active=1.1, recover=1.7).key(0, _pose=REST).key(.35, "o", P(**dict(calm, **crouch))).key(.7, "o", P(lift=0, **dict(calm, **dict(roar, neck=(26, 0, 0), head=(30, 0, 0)))))
    for i in range(6):
        c.key(round(.85 + i * .14, 3), "l", jaw=(-32 if i % 2 else -18, 0, 0), head=(32 if i % 2 else 26, 0, 0), sac_s=(1.15, 1.6 if i % 2 else 1.2, 1.1), bell=(-10, 0, 16 if i % 2 else -16))
    c.key(2.4, "s", REST).event(.1, "growl").event(.7, "roar")

    # She backs up, head low, one foot raking the ground. The charge clip takes over when she goes.
    c = add("rush", 1.95, active=.95, recover=1.05).key(0, _pose=REST)
    low = lambda y, yaw: P(f=1, h=-1, **dict(calm, body_p=(0, -3, 2.6), body=(-4, yaw, 0), neck=(-9, -yaw, 0), head=(12, 0, 0), jaw=(-6, 0, 0), tail1=(14, y, 0), tail2=(14, y, 0), tail3=(16, y, 0), bell=(12, 0, 0), **eyes(18)))
    c.key(.3, "o", low(0, 0))
    for i, y in enumerate((12, -12, 12)):
        c.key(round(.45 + i * .15, 3), "s", low(y, y / 3))
    c.key(.95, "s", low(0, 0)).key(1.05, "i", P(f=-1, h=-1, **dict(calm, body_p=(0, -1, -3), neck=(4, 0, 0), head=(26, 0, 0), jaw=(-20, 0, 0)))).key(1.95, "s", REST).event(.05, "growl").event(.98, "hit")

    c = add("hurt", .4, mask="auto").key(0, _pose=REST, **shut).key(.08, "o", P(**dict(calm, body_p=(0, -1.4, 1), neck=(4, 6, 4), head=(12, 0, 4), jaw=(-12, 0, 0), bell=(0, 0, 18), **eyes(14, 10)))).key(.24, "s", **shut).key(.4, "s", REST, **opened).event(0, "hurt")
    # Toppled: down on her belly, eyes rolling, tongue out. This is the time to strike.
    c = add("stagger", 1.6, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.6, 4), "l", P(f=-3, h=1, **dict(calm, body_p=(wave(u, .3), -4, 0), body=(0, 0, wave(u, 2)), neck=(-9, wave(u, 6, .25), wave(u, 5)), head=(9, 0, wave(u, 4, .1)), jaw=(-4, wave(u, 4), 0), tongue=(-6, wave(u, 16), 0), bell=(0, 0, wave(u, 14, .2)), eye_r=(wave(u, 18), 0, wave(u, 18, .25)), eye_l=(wave(u, 18, .5), 0, wave(u, 18, .75)), tail1=(-22, wave(u, 5), 0), tail2=(4, 0, 0), tail3=(12, 0, 0))))
    # Beaten: she sways, sinks, and lays her head down. The bell falls quiet last.
    c = add("defeated", 2.6).key(0, _pose=P(**dict(calm, **roar))).key(.5, "s", P(**dict(calm, body_p=(1, -1.5, 0), body=(2, 0, 7), neck=(6, 12, 0), head=(20, 0, 0), jaw=(-20, 0, 0), bell=(0, 0, -20)))).key(.95, "s", P(**dict(calm, body_p=(-1, -2.6, 0), body=(-2, 0, -7), neck=(-2, -10, 0), head=(12, 0, 0), jaw=(-14, 0, 0), bell=(0, 0, 18))))
    c.key(1.4, "i", P(f=-3, h=2, **dict(calm, body_p=(0, -4.1, 0), neck=(-10, 6, 6), head=(6, 0, 0), jaw=(0, 0, 0), tongue=(-4, 10, 0), tail1=(-24, 10, 0), tail2=(4, 10, 0), tail3=(12, 10, 0))), **shut).key(1.6, "o", neck=(-8, 6, 6)).key(2.6, "s", neck=(-10, 6, 8), bell=(0, 0, 0)).event(1.4, "thud")
    for c in out:
        c.raise_tail()
        if c.name in ("defeated", "tail"):
            m.keep_above_ground(c, steps=40 if c.name == "tail" else 14)
    return out


MODELS = [(mother, clips)]
