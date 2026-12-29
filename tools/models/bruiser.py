"""The snapper bruiser: an elite that walks upright on short legs and fights with its arms. 1.8 m tall."""
from boxkit import Clip, Model, cycle, wave

SR, SL = (5, 0, 0), (-5, 0, 0)
LEGS = [("thigh_r", "shin_r", SR, 0, 1), ("thigh_l", "shin_l", SL, .5, 1)]
# Overhead blows: when they lie on the ground, and the points that strike it.
RIG = "enemy.snapper_bruiser"
HEAVY = {"slam": (.99, 1.06, 1.3)}
STRIKES = [("hand_r", (12.5, 2, 0)), ("hand_l", (-12.5, 2, 0)), ("hand_r", (12.5, 3.5, -4.4))]


def bruiser():
    m = Model("enemy.snapper_bruiser", palette=dict(green="#357f4f", green_dark="#235a3b", pink="#e2697f", cream="#e6cf9f", eye="#fffaf0", pupil="#1b1716", glint="#ffffff",
              tooth="#fffdf0", mouth="#8c2f41", claw="#1d4030", plate="#6d5a49", plate_light="#8b7560", lid="#2d6f45", strap="#5b3319", copper="#c9793e"))
    m.bone("body", None, 0, 16, 0)
    m.bone("hips", "body", 0, 10, 0)
    m.bone("chest", "hips", 0, 13, 0)
    m.bone("head", "chest", 0, 25, -4)
    m.bone("jaw", "head", 0, 24.4, -5)
    for s, x in ("r", 1), ("l", -1):
        m.bone("eye_" + s, "head", 4.4 * x, 30, -7)
        m.bone("lid_" + s, "eye_" + s, 4.4 * x, 35, -9.8, scale=(.001, .001, .001))
        m.bone("arm_" + s, "chest", 11.5 * x, 23, 0)
        m.bone("fore_" + s, "arm_" + s, 12.5 * x, 15.6, 0)
        m.bone("hand_" + s, "fore_" + s, 12.5 * x, 8, 0)
        m.bone("thigh_" + s, "hips", 5 * x, 10.5, 0)
        m.bone("shin_" + s, "thigh_" + s, 5 * x, 6.2, 0)
        m.bone("foot_" + s, "shin_" + s, 5 * x, 2.2, .4)
        m.feet["shin_" + s] = ("foot_" + s, (5 * x, 0, 0))
    m.bone("tail1", "hips", 0, 12, 7)
    m.bone("tail2", "tail1", 0, 10, 14)
    m.blink, m.upper, m.drag = "lid", ["chest"], ["tail1", "tail2"]
    m.socket("hand_r", "hand_r", 12.5, 6, 0, rx=-90)
    m.socket("hand_l", "hand_l", -12.5, 6, 0, rx=-90)

    m.mid("hips", 8.4, -5.6, 16, 6.2, 12, "green")
    m.mid("hips", 8, -6.4, 12, 6, 1.2, "cream")
    m.mid("hips", 12.6, -6.9, 17.4, 1.9, 14, "strap")
    m.mid("hips", 12.2, -7.5, 4, 2.8, 1, "copper")
    m.mid("chest", 13.4, -6.4, 19, 11.4, 13.6, "green")
    m.mid("chest", 24.7, -5, 15, 1.7, 11.6, "green")
    m.mid("chest", 14.2, -7.2, 13, 9.6, 1.2, "cream")
    for y in 15.4, 18.4, 21.4:
        m.mid("chest", y, -5, 19.7, 1.4, 11, "pink")
    # stone-hard back plates
    for y, w, d in (14.6, 13, 1.8), (18.2, 15, 2.6), (21.8, 12, 2.2):
        m.mid("chest", y, 6.6, w, 3.4, d, "plate")
        m.mid("chest", y + 2.2, 6.5, w - 3, 1.3, d + .9, "plate_light")
    # head: the snapper's, heavier in the jaw
    m.mid("head", 25.6, -16, 16, 3.6, 14.6, "green")
    m.mid("head", 29, -14.2, 13.6, 1.7, 12.4, "green")
    m.mid("head", 27, -16.7, 9.6, 2.2, 1, "green")
    m.pair("head", 1.5, 27.8, -17.1, 1.3, .9, .7, "green_dark")
    m.mid("head", 25, -14.8, 13.6, .8, 12, "mouth")
    m.mid("head", 30.4, -11, 2.4, .7, 8.6, "pink")
    m.mid("jaw", 20, -15.6, 16.6, 3.6, 13.6, "cream")
    m.mid("jaw", 22.8, -16.1, 17, 1.3, 14, "green_dark")
    m.mid("jaw", 24, -14, 13, .6, 11, "mouth")
    for x in -5.2, -1, 3.2:
        m.box("jaw", x, 23.8, -15.7, 2, 2.2, 1.6, "tooth")
    m.pair("jaw", 6.2, 23.8, -16.3, 2, 4.6, 1.8, "tooth")        # tusks
    m.pair("head", 2.6, 23.6, -15.7, 1.7, 2.2, 1.4, "tooth")
    m.pair("eye_{}", 2, 29.8, -9.4, 4.7, 5, 4.8, "eye")
    m.pair("eye_{}", 1.8, 33.4, -10.2, 5.2, 2.5, 5.8, "green_dark")   # heavy brows
    m.pair("eye_{}", 2.8, 30.4, -9.9, 2.2, 3, .6, "pupil")
    for s, x in ("r", 2.9), ("l", -4.9):
        m.box("eye_" + s, x, 32, -10.1, .9, 1, .4, "glint")
    m.pair("lid_{}", 1.95, 29.8, -10.4, 4.7, 5, .8, "lid")
    # arms: thin above, club-like below
    m.pair("arm_{}", 9.2, 14.8, -3, 5.2, 10, 6, "green")
    m.pair("arm_{}", 8.8, 21.6, -3.8, 6.4, 4.2, 7.6, "plate")
    m.pair("arm_{}", 9.4, 25.6, -2.8, 5, 1, 5.6, "plate_light")
    m.pair("fore_{}", 8.7, 7.6, -4, 7.6, 8.8, 8, "green")
    m.pair("fore_{}", 8.4, 11, -4.3, 8.2, 1.6, 8.6, "pink")
    m.pair("hand_{}", 8.3, 3.2, -4.4, 8.4, 5, 8.8, "green_dark")
    for z in -3.8, -1.1, 1.6:
        m.pair("hand_{}", 9.4, 1.8, z, 5, 1.8, 2, "claw")
    m.pair("thigh_{}", 1.9, 5.2, -3.2, 6.2, 6.6, 6.6, "green")
    m.pair("shin_{}", 2.1, 1.8, -3, 5.8, 5, 6, "green_dark")
    m.pair("foot_{}", 1.4, 0, -5.4, 7.2, 2.4, 8.8, "claw")
    m.mid("tail1", 7.6, 5.8, 10, 6.4, 9, "green")
    m.mid("tail1", 13.8, 8, 6, 1, 5, "plate")
    m.mid("tail2", 7.6, 13.6, 6.4, 4.4, 7, "green")
    m.mid("tail2", 8.2, 20, 3.6, 2.8, 3.6, "green_dark")
    return m


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def P(zr=2, zl=-2, **pose):
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for (u, l, s, _, k), z in zip(LEGS, (zr, zl)):
            m.leg_ik(p, u, l, s, (s[0], 0, z), k)
        return {k.replace(".p", "_p"): v for k, v in p.items()}

    def arms(x, y=0, z=0, fx=0, fz=0):
        return dict(arm_r=(x, y, z), arm_l=(x, -y, -z), fore_r=(fx, 0, fz), fore_l=(fx, 0, -fz), hand_r=(0, 0, 0), hand_l=(0, 0, 0))

    calm = dict(body=(0, 0, 0), body_p=(0, -.7, 0), hips=(0, 0, 0), chest=(-8, 0, 0), head=(6, 0, 0), jaw=(-3, 0, 0), tail1=(4, 0, 0), tail2=(8, 0, 0), eye_r=(0, 0, 0), eye_l=(0, 0, 0), **arms(8, 0, 10, 22))
    REST = P(**calm)
    shut, opened = dict(lid_r_s=(1, 1, 1), lid_l_s=(1, 1, 1)), dict(lid_r_s=(.001,) * 3, lid_l_s=(.001,) * 3)
    c = add("idle", 2.6, loop=True)
    for i in range(13):
        u = i / 12
        c.key(round(u * 2.6, 4), "l", P(**dict(calm, body_p=(0, wave(u, .3, 0, -.9), 0), chest=(wave(u, 2.4, .1, -8), 0, 0), head=(wave(u, -2, .05, 6), wave(u, 6), 0), jaw=(wave(u, 2, .2, -4), 0, 0),
              arm_r=(wave(u, 3, .2, 8), 0, wave(u, 2, .1, 11)), arm_l=(wave(u, 3, .3, 8), 0, wave(u, -2, .1, -11)), tail1=(4, wave(u, 10), 0), tail2=(8, wave(u, 14, -.15), 0))))

    def gait(lean, sway, amp, mouth):
        return lambda u: dict(body_p=(wave(u, sway * .12), wave(u, .5, .1, -1.4, 2), 0), body=(lean * .4, 0, wave(u, -sway * .5)), hips=(0, wave(u, sway, .25), 0), chest=(lean * .6 - 6, wave(u, -sway * 1.6, .25), wave(u, sway * .5)),
                              head=(6 - lean, wave(u, sway * .6, .25), 0), jaw=(-mouth + wave(u, 3, 0, 0, 2), 0, 0), arm_r=(wave(u, amp, .75, 12), 0, 12), fore_r=(30, 0, 0), arm_l=(wave(u, amp, .25, 12), 0, -12), fore_l=(30, 0, 0),
                              tail1=(6, wave(u, -sway * 1.6), 0), tail2=(8, wave(u, -sway * 2, -.12), 0))
    out.append(cycle(m, "walk", .9, gait(-4, 8, 20, 3), LEGS, stride=.9, stance=.52, lift=2.4, toe=25))
    out.append(cycle(m, "run", .52, gait(-18, 9, 40, 8), LEGS, stride=2.0, stance=.24, lift=4, over=1.5, toe=40))
    c = add("alert", 1.1).key(0, _pose=REST)
    c.key(.3, "o", P(5, -5, body_p=(0, -2.4, 0), chest=(-30, 0, 0), head=(12, 0, 0), jaw=(0, 0, 0), **arms(-20, 0, 30, 50))).key(.5, "o", P(5, -5, body_p=(0, -.6, 1), chest=(16, 0, 0), head=(26, 0, 0), jaw=(-34, 0, 0), **arms(20, 0, 66, 60))).key(.85, "s", chest=(14, 0, 0), head=(24, 6, 0)).key(1.1, "s", REST).event(.46, "roar")
    # Both arms go up and stay up: the whole wind-up is the warning.
    c = add("slam", 1.7, active=.9, recover=1.06).key(0, _pose=REST)
    c.key(.45, "o", P(4, -4, body_p=(0, .2, 2), hips=(4, 0, 0), chest=(20, 0, 0), head=(-4, 0, 0), jaw=(-20, 0, 0), tail1=(-14, 0, 0), tail2=(-8, 0, 0), **arms(176, 0, 4, 40))).key(.9, "s", P(4, -4, body_p=(0, .4, 2.6), chest=(26, 0, 0), head=(-8, 0, 0), jaw=(-28, 0, 0), **arms(186, 0, 4, 50)))
    c.key(.99, "i", P(5, -6, body_p=(0, -3.6, -3), hips=(-14, 0, 0), chest=(-46, 0, 0), head=(38, 0, 0), jaw=(-6, 0, 0), tail1=(34, 0, 0), tail2=(20, 0, 0), **arms(74, 0, 2, 8))).key(1.06, "o", body_p=(0, -4.2, -3.2)).key(1.3, "s", body_p=(0, -4, -3)).key(1.7, "s", REST).event(.05, "growl").event(.9, "swing").event(.98, "hit")
    c = add("sweep", 1.5, active=.8, recover=.98).key(0, _pose=REST)
    c.key(.45, "o", P(6, -4, body_p=(0, -1.6, 1), hips=(0, -24, 0), chest=(-4, -48, 0), head=(6, 58, 0), jaw=(-10, 0, 0), arm_r=(80, -70, 0), fore_r=(24, 0, 0), arm_l=(40, 0, -10), fore_l=(60, 0, 0), tail1=(4, 30, 0), tail2=(6, 24, 0))).key(.8, "s", chest=(-4, -54, 0), arm_r=(82, -76, 0))
    c.key(.89, "i", P(4, -6, body_p=(0, -2.4, -1.4), hips=(0, 10, 0), chest=(-18, 14, 0), head=(12, -14, 0), jaw=(-20, 0, 0), arm_r=(72, 10, 0), fore_r=(4, 0, 0), arm_l=(-10, 0, -40), tail1=(4, -20, 0), tail2=(6, -10, 0))).key(.98, "o", P(4, -6, body_p=(0, -2.6, -1.4), hips=(0, 24, 0), chest=(-18, 50, 0), head=(12, -54, 0), arm_r=(66, 50, 0), tail1=(4, -34, 0), tail2=(6, -30, 0))).key(1.5, "s", REST).event(.05, "growl").event(.8, "swing").event(.89, "hit")
    c = add("hurt", .36, mask="auto").key(0, _pose=REST, **shut).key(.07, "o", P(body_p=(0, -1, 1.4), chest=(6, 12, 4), head=(-4, 8, 6), jaw=(-14, 0, 0))).key(.2, "s", **shut).key(.36, "s", REST, **opened).event(0, "hurt")
    c = add("stagger", 1.4, loop=True)
    for i in range(13):
        u = i / 12
        c.key(round(u * 1.4, 4), "l", P(5, -4, body_p=(wave(u, 1), -2.6, 0), body=(0, 0, wave(u, 4)), chest=(-26, wave(u, 6, .25), 0), head=(-8, 0, wave(u, 10, .1)), jaw=(-22, 0, 0), eye_r=(wave(u, 14), 0, 0), eye_l=(wave(u, 14, .5), 0, 0), arm_r=(24, 0, wave(u, 6, 0, 8)), arm_l=(24, 0, wave(u, 6, 0, -8)), fore_r=(8, 0, 0), fore_l=(8, 0, 0), tail1=(-6, wave(u, 8), 0)))
    c = add("defeated", 1.6).key(0, _pose=REST, **shut).key(.3, "o", P(5, 3, body_p=(0, -1, 3), chest=(18, 0, 6), head=(20, 0, 10), jaw=(-26, 0, 0), **arms(60, 0, 60, 30)))
    c.key(.7, "s", dict(body=(20, 0, 0), tail1=(-50, 0, 0), body_p=(0, -3, 4), **arms(80, 0, 60, 20))).key(1.1, "i", dict(body=(88, 0, 0), body_p=(0, -6.4, 8), hips=(0, 0, 0), chest=(0, 0, 0), head=(-6, 0, 16), thigh_r=(40, 0, 10), thigh_l=(30, 0, -14), shin_r=(-30, 0, 0), shin_l=(-20, 0, 0), foot_r=(0, 0, 0), foot_l=(0, 0, 0), tail1=(-86, 0, 0), tail2=(0, 0, 0), **arms(60, 0, 80, 10)))
    c.key(1.2, "o", body_p=(0, -5.6, 8)).key(1.32, "i", body_p=(0, -6.4, 8)).key(1.6, "s", head=(-10, 0, 20)).event(1.1, "thud")
    c = add("spawn", 1.2).key(0, _pose=REST, body_p=(0, -40, 0)).key(.7, "o", body_p=(0, -20, 0), **arms(170, 0, 20, 20)).key(1.2, "s", REST).event(0, "dig").event(1.1, "roar")
    for c in out:
        c.raise_tail()
        if c.name == "defeated":
            m.keep_above_ground(c)
        m.land_blow(c, HEAVY.get(c.name, ()), STRIKES, ["arm_r", "arm_l"])
    return out


MODELS = [(bruiser, clips)]
