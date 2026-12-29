"""The snapper: a squat green pack hunter that is mostly mouth. Eyes on top, pink stripes down the back."""
from boxkit import Clip, Model, cycle, wave

LEGS = [(s + "leg_" + r, s + "foot_" + r, (x * 5.6, 0, z), k) for s, z, k in (("f", -4.5, 1), ("h", 5, -1)) for r, x in (("r", 1), ("l", -1))]


def snapper(spitter=False):
    m = Model("enemy.snapper_spitter" if spitter else "enemy.snapper", rig="enemy.snapper", palette=dict(green="#3f9156", green_dark="#2c6e42", pink="#f08a98", cream="#efdcb2", eye="#fffaf0", pupil="#1b1716",
                                            glint="#ffffff", tooth="#fffdf0", mouth="#a23b4c", tongue="#e8707f", claw="#24503a", lid="#357d49"))
    if spitter:
        m.palette.update(green="#6a9a3c", green_dark="#476f2a", pink="#f2a33c", claw="#3a5226", lid="#588434", tongue="#f2a33c", sac="#f7cf5e", sac_dark="#e0a53a")
    m.bone("body", None, 0, 6.5, 1)
    m.bone("head", "body", 0, 8, -4)
    m.bone("jaw", "body", 0, 6.4, -4)
    for s, x in ("r", 1), ("l", -1):
        m.bone("eye_" + s, "head", 3.8 * x, 11.6, -6)
        m.bone("lid_" + s, "eye_" + s, 3.8 * x, 16.4, -8.7, scale=(.001, .001, .001))
    for u, f, s, _ in LEGS:
        m.bone(u, "body", s[0], 6, s[2])
        m.bone(f, u, s[0], 3.4, s[2])
        toes = f.replace("foot", "toes")
        m.bone(toes, f, s[0], 1.2, s[2])
        m.feet[f] = (toes, s)
    m.bone("tail1", "body", 0, 7, 8)
    m.bone("tail2", "tail1", 0, 6.6, 13)
    m.bone("sac", "jaw", 0, 5.6, -6)
    m.blink, m.upper, m.drag = "lid", ["head", "jaw"], ["tail1", "tail2"]
    m.socket("mouth", "jaw", 0, 7, -13)

    m.mid("body", 5.2, -4, 12.4, 5.8, 13, "green")
    m.mid("body", 11, -3, 10, 1.4, 10.6, "green")
    m.mid("body", 12.4, -1.4, 6.4, 1, 7, "green_dark")
    m.mid("body", 3, -3.6, 10.8, 2.3, 12, "cream")
    for z in -1.6, 2, 5.4:                                # stripes wrap over the back
        m.mid("body", 11.2, z, 10.3, 1.45, 1.5, "pink")
        m.mid("body", 7.6, z, 12.8, 3.7, 1.5, "pink")
    # upper jaw
    m.mid("head", 8.2, -14, 13.6, 2.6, 11.4, "green")
    m.mid("head", 10.8, -12.6, 11.8, 1.6, 10, "green")
    m.mid("head", 9.6, -14.6, 8, 1.7, 1, "green")
    m.pair("head", 1.2, 10.2, -14.9, 1.1, .8, .6, "green_dark")
    m.mid("head", 7.7, -13, 11.6, .6, 9.6, "mouth")
    m.mid("head", 12.3, -9.8, 1.9, .5, 6.6, "pink")
    # lower jaw
    m.mid("jaw", 3.4, -13.4, 13, 2.5, 10.4, "cream")
    m.mid("jaw", 5.2, -13.7, 13.3, 1, 10.6, "green_dark")
    m.mid("jaw", 6.1, -12.4, 11, .5, 9, "mouth")
    m.mid("jaw", 6.5, -11.4, 5, .6, 7.6, "tongue")
    for x in -6, -2.9, 1.7, 4.8:
        m.box("head", x, 6.4, -13.9, 1.2, 1.9, 1.2, "tooth")
    for x in -4.5, -.6, 3.3:
        m.box("jaw", x, 6, -13.6, 1.2, 1.7, 1.2, "tooth")
    for z in -10.6, -7.4:
        m.pair("head", 5.5, 6.7, z, 1.1, 1.6, 1.3, "tooth")
    # eyes on stalks
    m.pair("eye_{}", 1.6, 11, -8.2, 4.1, 5.2, 4.2, "eye")
    m.pair("eye_{}", 1.5, 14.6, -7.4, 4.6, 2.2, 4, "green")
    m.pair("eye_{}", 2.4, 11.8, -8.7, 2.1, 3.2, .6, "pupil")
    for s, x in ("r", 2.5), ("l", -4.4):
        m.box("eye_" + s, x, 13.7, -8.95, .9, 1, .4, "glint")
    m.pair("lid_{}", 1.6, 11, -9.2, 4.4, 5.4, .8, "lid")
    for u, f, s, _ in LEGS:
        r, x = u[-1], s[0]
        m.box(u, x - 1.9, 2.4, s[2] - 2, 3.8, 5, 4, "green", )
        m.box(f, x - 1.7, .8, s[2] - 1.8, 3.4, 3.6, 3.6, "green_dark")
        m.box(f.replace("foot", "toes"), x - 2.2, 0, s[2] - 3.4, 4.4, 1.3, 5.4, "claw")
    m.mid("tail1", 4.6, 7.4, 8, 4.6, 6.4, "green")
    m.mid("tail1", 9, 9.6, 8.4, .6, 1.5, "pink")
    m.mid("tail2", 4.8, 12.8, 5.4, 3.2, 5, "green")
    m.mid("tail2", 5.2, 17.4, 3, 2, 3, "green_dark")
    if spitter:
        # the sac hangs under the chin and swells before a shot; a crest makes the shape readable from behind
        m.blob("sac", 0, 4.1, -8.4, 5, 2.4, 4.4, lambda x, y, z: "sac_dark" if y < 2.9 else "sac", cell=1.2, power=2.6)
        for z, h in (-2.4, 2), (.3, 3), (3.2, 2.2):
            m.mid("body", 12.8, z, 1.6, h + 1, 2, "pink")
    return m


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def P(f=0, h=0, **pose):
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for u, l, s, k in LEGS:
            m.leg_ik(p, u, l, s, (s[0], 0, s[2] + (f if u[0] == "f" else h)), k)
        return {k.replace(".p", "_p"): v for k, v in p.items()}

    eyes = lambda x=0, z=0: dict(eye_r=(x, 0, -z), eye_l=(x, 0, z))
    calm = dict(body_p=(0, -.5, 0), body=(0, 0, 0), head=(3, 0, 0), jaw=(-3, 0, 0), tail1=(6, 0, 0), tail2=(8, 0, 0), **eyes())
    REST = P(**calm)
    shut, opened = dict(lid_r_s=(1, 1, 1), lid_l_s=(1, 1, 1)), dict(lid_r_s=(.001, .001, .001), lid_l_s=(.001, .001, .001))

    c = add("idle", 2.0, loop=True)
    for i in range(17):
        u = i / 16
        snap = max(0, 1 - abs(u - .7) / .08)
        c.key(round(u * 2, 4), "l", P(**dict(calm, body_p=(0, wave(u, .25, 0, -.6, 2), 0), head=(wave(u, 2, .1, 3, 2) + 12 * snap, 0, 0), jaw=(-3 - 8 * snap, 0, 0), eye_r=(wave(u, 4), 0, 0), eye_l=(wave(u, 4, .4), 0, 0),
              tail1=(6, wave(u, 12), 0), tail2=(8, wave(u, 16, -.15), 0))))

    def gait(amp, lean, mouth):
        def pose(u):
            return dict(body_p=(0, wave(u, .4 * amp, .05, -1.1, 2), 0), body=(lean, wave(u, 5 * amp), wave(u, 4 * amp, .25)), head=(wave(u, 3 * amp, .2, mouth, 2), 0, 0), jaw=(wave(u, -3 * amp, .2, -mouth, 2), 0, 0),
                        eye_r=(wave(u, 8 * amp, .4, 0, 2), 0, 0), eye_l=(wave(u, 8 * amp, .5, 0, 2), 0, 0), tail1=(8, wave(u, -16 * amp), 0), tail2=(8, wave(u, -20 * amp, -.12), 0))
        return pose
    ls = lambda a, b, c_, d: [(u, l, s, ph, k) for (u, l, s, k), ph in zip(LEGS, (a, b, c_, d))]
    out.append(cycle(m, "walk", .42, gait(.7, 0, 3), ls(0, .5, .5, 0), stride=.45, stance=.5, lift=1.5))
    out.append(cycle(m, "run", .3, gait(1.2, -4, 9), ls(0, .5, .5, 0), stride=1.35, stance=.16, lift=2.4, over=1.6))
    c = add("alert", .6).key(0, _pose=REST).key(.1, "o", P(body_p=(0, -1.6, .6), body=(0, 0, 0), head=(-2, 0, 0), jaw=(0, 0, 0), tail1=(-6, 0, 0), tail2=(-4, 0, 0), **eyes()), eye_r_p=(0, -1, 0), eye_l_p=(0, -1, 0))
    c.key(.22, "e", dict(body_p=(0, 2.4, 0), body=(12, 0, 0), head=(22, 0, 0), jaw=(-16, 0, 0), tail1=(34, 0, 0), tail2=(20, 0, 0), eye_r_p=(0, 1.6, 0), eye_l_p=(0, 1.6, 0), fleg_r=(30, 0, 0), fleg_l=(30, 0, 0), ffoot_r=(-30, 0, 0), ffoot_l=(-30, 0, 0)))
    c.key(.38, "i", P(**dict(calm, body_p=(0, -1.4, 0)))).key(.6, "s", REST, eye_r_p=(0, 0, 0), eye_l_p=(0, 0, 0)).event(.1, "chirp").event(.38, "land")
    # The mouth opening wide is the warning; the snap is the hit.
    c = add("bite", .95, active=.5, recover=.62).key(0, _pose=REST)
    c.key(.3, "o", P(f=0, h=0, body_p=(0, -1.3, 3), body=(9, 0, 0), head=(46, 0, 0), jaw=(-26, 0, 0), tail1=(-10, 0, 0), tail2=(-6, 0, 0), **eyes(-24, 8))).key(.5, "s", body_p=(0, -1.5, 3.5), head=(52, 0, 0), jaw=(-30, 0, 0))
    c.key(.56, "i", P(f=-2, h=-1, body_p=(0, -.8, -4), body=(-6, 0, 0), head=(26, 0, 0), jaw=(-22, 0, 0), tail1=(24, 0, 0), tail2=(16, 0, 0), **eyes(10))).key(.6, "i", head=(-3, 0, 0), jaw=(3, 0, 0), body_p=(0, -1.2, -4.6)).key(.72, "o", head=(5, 0, 0), jaw=(-4, 0, 0)).key(.95, "s", REST).event(.05, "growl").event(.6, "hit")
    # Spitter only: the sac fills, the head tips back, then it all comes forward.
    c = add("spit", 1.3, active=.7, recover=.82).key(0, _pose=REST, sac_s=(1, 1, 1))
    c.key(.35, "s", P(f=0, h=0, body_p=(0, -.4, 1.4), body=(12, 0, 0), head=(6, 0, 0), jaw=(2, 0, 0), tail1=(-4, 0, 0), tail2=(0, 0, 0), **eyes(-10)), sac_s=(1.3, 1.5, 1.2))
    c.key(.6, "s", P(f=0, h=0, body_p=(0, -.2, 2.4), body=(20, 0, 0), head=(4, 0, 0), jaw=(4, 0, 0), tail1=(-12, 0, 0), tail2=(-8, 0, 0), **eyes(-18, 6)), sac_s=(1.5, 2, 1.4)).key(.7, "s", body_p=(0, -.2, 2.7), sac_s=(1.45, 1.9, 1.35))
    c.key(.76, "i", P(f=-1, h=-1, body_p=(0, -1.2, -2.6), body=(-7, 0, 0), head=(34, 0, 0), jaw=(-20, 0, 0), tail1=(28, 0, 0), tail2=(20, 0, 0), **eyes(12)), sac_s=(.8, .6, .9)).key(.92, "o", head=(26, 0, 0), sac_s=(.85, .7, .9)).key(1.3, "s", REST, sac_s=(1, 1, 1))
    c.event(.05, "inflate").event(.7, "spit").event(.74, "hit")
    c = add("lunge", 1.15, active=.6, recover=.86).key(0, _pose=REST)
    c.key(.34, "o", P(f=1, h=-1, body_p=(0, -2.5, 3), body=(-7, 0, 0), head=(12, 0, 0), jaw=(-6, 0, 0), tail1=(30, 0, 0), tail2=(24, 0, 0), **eyes(14))).key(.5, "s", body=(-7, 0, 5), tail1=(30, 16, 0)).key(.6, "s", body=(-7, 0, -5), tail1=(30, -16, 0))
    c.key(.68, "o", dict(body_p=(0, 3, -2), body=(12, 0, 0), head=(44, 0, 0), jaw=(-28, 0, 0), tail1=(-10, 0, 0), tail2=(-10, 0, 0), fleg_r=(64, 0, 0), fleg_l=(64, 0, 0), ffoot_r=(-20, 0, 0), ffoot_l=(-20, 0, 0), hleg_r=(-60, 0, 0), hleg_l=(-60, 0, 0), hfoot_r=(10, 0, 0), hfoot_l=(10, 0, 0), **eyes(-20)))
    c.key(.84, "i", P(f=-2, h=-1, body_p=(0, -1.8, -2), body=(-6, 0, 0), head=(-2, 0, 0), jaw=(2, 0, 0), tail1=(26, 0, 0), tail2=(16, 0, 0), **eyes(16))).key(1.15, "s", REST).event(.05, "growl").event(.6, "jump").event(.8, "hit").event(.84, "land")
    c = add("hurt", .32, mask="auto").key(0, _pose=REST, **shut).key(.06, "o", P(body_p=(0, -1.6, 2), body=(10, 8, 6), head=(16, 0, 0), jaw=(-10, 0, 0), tail1=(-16, 0, 0), tail2=(-12, 0, 0), **eyes(20, 14))).key(.2, "s", **shut).key(.32, "s", REST, **opened).event(0, "hurt")
    c = add("stagger", 1.2, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.2, 4), "l", P(body_p=(wave(u, .8), -1.4, 0), body=(0, wave(u, 6, .25), wave(u, 7)), head=(8, 0, wave(u, 5, .1)), jaw=(-14, wave(u, 5), 0), eye_r=(wave(u, 16, 0), 0, wave(u, 16, .25)), eye_l=(wave(u, 16, .5), 0, wave(u, 16, .75)), tail1=(-14, wave(u, 10), 0), tail2=(-10, 0, 0)))
    # The sim throws the body; this only spins it, then leaves it on its back.
    c = add("defeated", 1.1).key(0, _pose=P(**dict(calm, body_p=(0, 0, 0), head=(24, 0, 0), jaw=(-20, 0, 0))), **shut)
    splay = dict(body_p=(0, 3, 0), head=(18, 0, 0), jaw=(-20, 0, 0), fleg_r=(20, 0, 50), fleg_l=(20, 0, -50), hleg_r=(-20, 0, 50), hleg_l=(-20, 0, -50), ffoot_r=(0, 0, 0), ffoot_l=(0, 0, 0), hfoot_r=(0, 0, 0), hfoot_l=(0, 0, 0), tail1=(24, 0, 0), tail2=(24, 0, 0))
    c.key(.14, "o", splay, body=(70, 0, 20)).key(.6, "l", body=(400, 30, 60), body_p=(0, 2.4, 0)).key(.78, "o", body=(530, 20, 0), body_p=(0, 4.6, 0)).key(.88, "s", body=(545, 20, 0), body_p=(0, 5.6, 0)).key(1.1, "s", body=(540, 20, 0), body_p=(0, 4.8, 0), fleg_r=(40, 0, 20), fleg_l=(10, 0, -24)).event(.78, "thud")
    c = add("spawn", .7).key(0, _pose=dict(body_p=(0, -14, 0), body=(50, 0, 0), head=(0, 0, 0), jaw=(0, 0, 0), tail1=(0, 0, 0), tail2=(0, 0, 0))).key(.3, "o", dict(body_p=(0, 5, 0), body=(20, 0, 0), head=(34, 0, 0), jaw=(-20, 0, 0), tail1=(-20, 0, 0))).key(.46, "i", P(**dict(calm, body_p=(0, -2, 0)))).key(.7, "s", REST).event(0, "dig").event(.46, "land")
    for c in out:
        c.raise_tail()
        if c.name == "defeated":
            m.keep_above_ground(c)
    return out


MODELS = [(snapper, clips), (lambda: snapper(spitter=True), None)]
