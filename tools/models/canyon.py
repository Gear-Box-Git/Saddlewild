"""Beasts of the Rustlands: the dust skitter, a shovel-clawed thing that swims through the ground, and the fraught frill lizard."""
from boxkit import Clip, Model, cycle, wave
from fraught import MARKS, Moves, frame, half_bell

# ---------------------------------------------------------------- dust skitter: 1.5 m long, 0.75 m high, six legs
LEGS = [(f"{p}leg_{s}", f"{p}foot_{s}", (x * 7.4, 0, z), k) for p, z, k in (("f", -4, 1), ("m", 1.5, -1), ("h", 7, -1)) for s, x in (("r", 1), ("l", -1))]


def skitter():
    m = Model("enemy.dust_skitter", palette=dict(shell="#c69258", shell_dark="#8d5f38", ridge="#e8c78e", under="#5d3f33", leg="#6f4a37", claw="#efe0bd", claw_dark="#a98a5e", eye="#ff7a4d", feeler="#4a3029"))
    m.glow = ["eye"]
    m.bone("body", None, 0, 6.4, 2)
    m.bone("head", "body", 0, 6.6, -5)
    m.bone("tail1", "body", 0, 7, 9)
    m.bone("tail2", "tail1", 0, 6.6, 13)
    for s, x in ("r", 1), ("l", -1):
        m.bone("arm_" + s, "head", 5 * x, 6.2, -7)
        m.bone("claw_" + s, "arm_" + s, 7 * x, 5.6, -11.4)
        m.bone("feel_" + s, "head", 2 * x, 9.6, -9)
    for u, f, (x, _, z), _ in LEGS:
        m.bone(u, "body", x, 6.4, z)
        m.bone(f, u, x, 3.4, z)
        m.feet[f] = (None, (x, 0, z))
    m.feet = {}
    m.upper, m.drag = ["head"], ["tail1", "tail2"]
    # shell: overlapping plates like roof tiles, each a step over the next
    m.mid("body", 3.2, -5.4, 10.6, 3, 14.4, "under")
    for i, (z, w, y, h) in enumerate(((-6, 13, 5.6, 6), (-2.2, 15.4, 5.8, 7.2), (1.8, 15, 5.6, 7), (5.8, 12.6, 5.4, 6))):
        m.mid("body", y, z, w, h, 4.6, "shell" if i % 2 else "shell_dark")
        m.mid("body", y + h, z + .5, w - 5, 1, 3.4, "ridge" if i % 2 else "shell")
        m.mid("body", y + h + 1, z + 1, 2.2, 1.5, 2.2, "ridge")
    m.mid("tail1", 5, 9.6, 9, 4.6, 5, "shell")
    m.mid("tail1", 9.6, 10.4, 4, 1, 3.4, "ridge")
    m.mid("tail2", 5.2, 14, 5.4, 3.4, 4.4, "shell_dark")
    m.pair("tail2", .6, 5.8, 18, 1.4, 1.4, 4.4, "claw")
    m.mid("head", 4.4, -10.4, 9.4, 5.2, 5.6, "shell")
    m.mid("head", 9.6, -9.8, 7, 1, 4.4, "ridge")
    m.pair("head", 1.2, 6.6, -10.9, 2.4, 1.6, .8, "eye")
    m.pair("head", 3.7, 8.1, -10.8, .9, .9, .7, "eye")
    m.mid("head", 4.5, -11.4, 5, 1.6, 1.4, "under")
    m.pair("feel_{}", 1.6, 9.4, -15.6, .8, .8, 7, "feeler")
    m.pair("feel_{}", 1.5, 9.2, -16.8, 1, 1.2, 1.2, "eye")
    # shovel claws, as broad as the head
    m.pair("arm_{}", 4.75, 4.4, -12, 3.4, 3.2, 6, "leg")
    m.pair("claw_{}", 4.6, 2.4, -15, 5.4, 6, 4.4, "shell_dark")
    m.pair("claw_{}", 4.2, 1.6, -16.6, 6.2, 5.6, 1.8, "claw_dark")
    for x in 4.4, 6.6, 8.8:
        m.pair("claw_{}", x, .8, -19, 1.4, 1.8, 3.4, "claw")
    for u, f, (x, _, z), _ in LEGS:
        s = 1 if x > 0 else -1
        m.box(u, x - 1.2 - (.8 if s > 0 else 0), 3, z - 1.3, 3.2, 3.8, 2.6, "leg")
        m.box(f, x - .9, .2, z - .9, 1.8, 3.6, 1.8, "claw_dark")
    return m


def skitter_clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def P(**pose):
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for u, l, s, k in LEGS:
            m.leg_ik(p, u, l, s, s, k)
        return {k.replace(".p", "_p"): v for k, v in p.items()}

    arms = lambda x, y=0, c=0: dict(arm_r=(x, y, 0), arm_l=(x, -y, 0), claw_r=(c, 0, 0), claw_l=(c, 0, 0))
    calm = dict(body=(0, 0, 0), body_p=(0, -.4, 0), head=(0, 0, 0), tail1=(8, 0, 0), tail2=(12, 0, 0), feel_r=(16, -10, 0), feel_l=(16, 10, 0), **arms(0, -6))
    on = lambda **ch: P(**dict(calm, **ch))
    REST = on()
    c = add("idle", 1.4, loop=True)
    for i in range(15):
        u = i / 14
        c.key(round(u * 1.4, 4), "l", on(body_p=(0, wave(u, .2, 0, -.6), 0), head=(0, wave(u, 7), 0), feel_r=(16 + wave(u, 14, 0, 0, 2), wave(u, 12, 0, -10), 0), feel_l=(16 + wave(u, 14, .3, 0, 2), wave(u, 12, .4, 10), 0), arm_r=(wave(u, 5, .1), -6, 0), arm_l=(wave(u, 5, .6), 6, 0), tail1=(8, wave(u, 8), 0)))
    ph = (0, .5, .5, 0, 0, .5)
    ls = [(u, l, s, p, k) for (u, l, s, k), p in zip(LEGS, ph)]

    def scuttle(a):
        return lambda u: dict(calm, body_p=(wave(u, .4 * a), wave(u, .2 * a, 0, -.8, 2), 0), body=(0, wave(u, 4 * a), 0), head=(0, wave(u, -6 * a), 0), tail1=(8, wave(u, -12 * a, .1), 0), tail2=(12, wave(u, -14 * a), 0), arm_r=(wave(u, 12 * a), -6, 0), arm_l=(wave(u, -12 * a), 6, 0))
    out.append(cycle(m, "walk", .36, scuttle(.7), ls, stride=.42, stance=.5, lift=1.3, toe=0))
    out.append(cycle(m, "run", .22, scuttle(1.2), ls, stride=.9, stance=.28, lift=1.8, over=.4, toe=0))
    c = add("alert", .7).key(0, _pose=REST).key(.2, "o", on(body=(18, 0, 0), body_p=(0, .4, 1), head=(12, 0, 0), feel_r=(60, -30, 0), feel_l=(60, 30, 0), **arms(70, 24, 20)))
    for i in range(4):
        c.key(round(.28 + .07 * i, 3), "l", **arms(70 + (14 if i % 2 else -10), 24 if i % 2 else 8, 20))
    c.key(.7, "s", REST).event(.12, "chirp")
    # Rake: both shovels up and apart, and then together.
    c = add("rake", 1.0, active=.5, recover=.66).key(0, _pose=REST).key(.26, "o", on(body=(14, 0, 0), body_p=(0, -.4, 2.4), head=(10, 0, 0), feel_r=(80, -20, 0), feel_l=(80, 20, 0), **arms(74, -46, 30))).key(.5, "s", body_p=(0, -.5, 3), **arms(80, -52, 34))
    c.key(.57, "i", on(body=(-6, 0, 0), body_p=(0, -1, -3.4), head=(-6, 0, 0), **arms(4, 18, -14))).key(.66, "s", **arms(-6, 24, -10)).key(1.0, "s", REST).event(.05, "growl").event(.55, "hit")
    # Dig: it throws earth out behind itself and goes under. What comes back up comes straight up.
    c = add("dig", 1.8, active=.7, recover=1.2).key(0, _pose=REST)
    for i in range(5):
        c.key(round(.1 + .11 * i, 3), "s", on(body=(-10 - 2 * i, 0, 0), body_p=(0, -.8 - .3 * i, -.4), head=(-10, 0, 0), arm_r=((50 if i % 2 else -34), 0, 0), arm_l=((-34 if i % 2 else 50), 0, 0))).event(round(.1 + .11 * i, 3), "scrape")
    c.key(.7, "i", body=(-42, 0, 0), body_p=(0, -7, -3)).key(.8, "l", body=(-50, 0, 0), body_p=(0, -18, -4)).key(1.15, "l", body=(60, 0, 0), body_p=(0, -14, 0)).key(1.25, "o", dict(calm, body=(50, 0, 0), body_p=(0, 7, 0), head=(20, 0, 0), **arms(90, 30, 20))).key(1.55, "i", on(body_p=(0, -1.6, 0))).key(1.8, "s", REST).event(1.2, "hit")
    c = add("hurt", .3, mask="auto").key(0, _pose=REST).key(.06, "o", on(body_p=(0, -1, 1.6), body=(6, 10, 4), head=(10, 12, 0), feel_r=(70, 0, 0), feel_l=(70, 0, 0))).key(.3, "s", REST).event(0, "hurt")
    c = add("stagger", 1.0, loop=True)
    for i in range(13):
        u = i / 12
        c.key(round(u, 4), "l", on(body_p=(wave(u, .6), -1.6, 0), body=(0, wave(u, 6, .2), wave(u, 8)), head=(-8, wave(u, 12, .1), 0), feel_r=(-10, wave(u, 30), 0), feel_l=(-10, wave(u, 30, .3), 0), **arms(-10, 10, 0)))
    c = add("defeated", 1.1).key(0, _pose=REST).key(.2, "o", dict(body=(40, 0, 30), body_p=(0, 5, 0))).key(.6, "i", dict(body=(0, 0, 180), body_p=(0, 5, 0), head=(20, 0, 0), **arms(40, 20, 30)))
    for u, l, _, _ in LEGS:
        c.pose[u], c.pose[l] = (20, 0, 0), (-60, 0, 0)
    c.key(.8, "o").key(1.1, "s", body=(0, 0, 176)).event(.6, "thud")
    c = add("spawn", 1.0).key(0, _pose=REST, body_p=(0, -16, 0)).key(.4, "o", dict(calm, body=(40, 0, 0), body_p=(0, 3, 0), **arms(80, 20, 0))).key(1.0, "s", REST).event(0, "dig")
    for c in out:
        c.raise_tail()
        if c.name == "defeated":
            m.keep_above_ground(c)
    return out


# ---------------------------------------------------------------- frill lizard: 2.6 m with its tail, 1.1 m high
def lizard():
    m = Model("enemy.fraught_lizard", palette=dict(MARKS, hide="#c98b3e", hide_dark="#8a5527", belly="#f0dcae", stripe="#3f7f78", frill="#e8643c", frill_dark="#a93f2a", frill_spot="#f7c84f", mouth="#d96a72", claw="#3b2a20", tooth="#fffdf0"))
    frame(m, (0, 9, 1), (0, 12, -7), (0, 11.4, -10), (3.4, 15, -10), (5, 8, 4.4, 1.4, -5), (5, 8, 4.4, 1.4, 7), (0, 9.4, 10))
    m.bone("tail2", "tail1", 0, 8.4, 18)
    m.bone("tail3", "tail2", 0, 7.4, 26)
    for s, x in ("r", 1), ("l", -1):                      # the frill folds back along the neck and swings out on these
        m.bone("frill_" + s, "head", 3.4 * x, 12, -7.4)
    m.drag = ["tail1", "tail2", "tail3"]
    m.mid("body", 6, -7, 9.6, 6.4, 9, "hide")
    m.mid("body", 5.4, -6, 8, 1.2, 15.6, "belly")
    m.mid("body", 6.2, 2, 10.4, 6.6, 8.4, "hide")
    m.mid("body", 12.4, -5.6, 6.4, 1, 7, "hide_dark")
    m.mid("body", 12.8, 2.4, 6.8, .9, 7, "hide_dark")
    for z in -4.4, .4, 5.2:
        m.mid("body", 7.4, z, 10.9, 4.2, 1.6, "stripe")
    for i, h in enumerate((3, 3.8, 3.4, 2.6, 2)):
        m.mid("body", 13.2, -5 + 2.7 * i, 1.4, h, 1.9, "hackle" if i % 2 else "hackle_dark", "fraught")
    m.mid("body", 8.6, -8.9, 7.4, 6, 2.4, "hide")
    m.mid("body", 8.2, -8.6, 8, 1.6, 1.8, "cord", "fraught")
    half_bell(m, 8.6, -8.6)
    # head: long and flat, wide at the back
    m.mid("head", 12, -14, 8.4, 4, 7.4, "hide")
    m.mid("head", 12, -18.4, 6, 3, 4.6, "hide")
    m.mid("head", 16, -13.4, 5, 1, 6, "hide_dark")
    m.mid("head", 11.7, -17.6, 5, .6, 10, "mouth")
    m.pair("head", .9, 14.4, -18.8, 1, .8, .6, "claw")
    m.mid("jaw", 9.8, -17.6, 5.6, 1.7, 9.6, "belly")
    for z in -17, -14.6:
        m.pair("head", 1.7, 10.7, z, .9, 1.3, .9, "tooth")
    m.pair("head", 3, 14, -13.6, 1.6, 2.4, 2.8, "eye", "fraught")
    m.pair("head", 4.1, 14.7, -13.1, .8, 1.2, 1.5, "pupil")
    m.pair("ear_{}", 2.6, 15.8, -11.6, 1.8, 1.6, 3, "hide_dark")
    # frill: three fans a side, stepped like a hand of cards. Folded, it lies back along the neck.
    m.pair("frill_{}", 3.4, 7, -7.8, 4, 10.6, .9, "frill")
    m.pair("frill_{}", 7.4, 8, -7.8, 3.4, 11.4, .9, "frill")
    m.pair("frill_{}", 10.8, 9.6, -7.8, 1.8, 8.4, .9, "frill_dark")
    m.pair("frill_{}", 3.4, 17.6, -7.8, 4, 3, .9, "frill_dark")
    m.pair("frill_{}", 6, 10.4, -8.1, 2.6, 2.6, .7, "frill_spot")
    m.pair("frill_{}", 6.6, 15, -8.1, 2, 2, .7, "frill_spot")
    for p, z in ("f", -5), ("h", 7):
        m.pair(p + "leg_{}", 3.4, 3.8, z - 1.9, 3.4, 5.4, 4, "hide")
        m.pair(p + "shin_{}", 3.7, 1.2, z - 1.5, 2.8, 3.4, 3, "stripe")
        m.pair(p + "foot_{}", 3.1, 0, z - 3.4, 4, 1.5, 5, "claw")
    m.mid("tail1", 6.2, 9.6, 7, 5.2, 9, "hide")
    m.mid("tail1", 7, 12, 7.5, 3.4, 1.8, "stripe")
    m.mid("tail2", 6, 17.6, 5, 3.8, 9, "hide_dark")
    m.mid("tail2", 6.6, 20.6, 5.5, 2.6, 1.8, "stripe")
    m.mid("tail3", 6.2, 25.8, 3, 2.4, 9, "hide")
    m.mid("tail3", 5.7, 33, 3.8, 3, 3, "stripe")
    return m


def lizard_clips(m):
    fold = lambda y: dict(frill_r=(0, y, 0), frill_l=(0, -y, 0))
    shut, wide = fold(-74), fold(8)
    k = Moves(m, dict(body_p=(0, -.8, 0), body=(0, 0, 0), head=(4, 0, 0), jaw=(0, 0, 0), bell=(0, 0, 0), ear_r=(0, 0, 0), ear_l=(0, 0, 0), tail1=(-3, 0, 0), tail2=(-2, 0, 0), tail3=(6, 0, 0), **shut))
    P, REST = k.P, k.rest
    on = lambda f=0, h=0, only="fh", **ch: P(f, h, only, **dict(k.calm, **ch))
    c = k.add("idle", 2.2, loop=True)                     # still as stone, then a jerk of the head
    for i in range(23):
        u = i / 22
        look = 26 if .2 < u < .45 else -22 if .6 < u < .85 else 0
        flick = 14 * max(0, 1 - abs(u - .5) / .06)
        c.key(round(u * 2.2, 4), "l", on(body_p=(0, wave(u, .2, 0, -.9, 2), 0), head=(4 + flick, look, 0), tail1=(-3, wave(u, 8), 0), tail2=(-2, wave(u, 12, -.1), 0), tail3=(6, wave(u, 20, -.2), 0), **fold(-74 + 1.6 * flick)))

    def slither(a, open_):
        return lambda u: dict(k.calm, body_p=(wave(u, .5 * a), wave(u, .3 * a, 0, -1.2, 2), 0), body=(0, wave(u, 2 * a), 0), head=(4, wave(u, -9 * a, .05), 0), jaw=(-6 * a, 0, 0), bell=(wave(u, 14 * a, 0, -10, 2), 0, 0),
                              tail1=(-3, wave(u, -14 * a, .02), 0), tail2=(-2, wave(u, -18 * a, -.1), 0), tail3=(6, wave(u, -22 * a, -.2), 0), **fold(open_))
    k.gait("walk", .5, slither(.8, -74), phases=(0, .5, .5, 0), stride=.6, stance=.5, lift=1.7)
    k.gait("run", .3, slither(1.3, -60), phases=(0, .5, .5, 0), stride=1.9, stance=.2, lift=2.8, over=1.8)
    c = k.add("alert", .8).key(0, _pose=REST).key(.16, "o", on(body_p=(0, -2.4, .8), head=(-6, 0, 0))).key(.3, "e", on(f=-.5, body=(8, 0, 0), body_p=(0, .1, 1), head=(16, 0, 0), jaw=(-34, 0, 0), **wide))
    for i in range(4):
        c.key(round(.36 + .06 * i, 3), "l", **fold(8 + (8 if i % 2 else -10)))
    c.key(.8, "s", REST).event(.2, "chirp")
    # Bite: the neck draws right back, frill shut tight, mouth open.
    c = k.add("bite", .95, active=.45, recover=.6).key(0, _pose=REST).key(.26, "o", on(f=1, body_p=(0, -1.6, 3), body=(-3, 14, 0), head=(26, -18, 0), jaw=(-40, 0, 0), tail1=(-3, -24, 0))).key(.45, "s", body_p=(0, -1.8, 3.6), jaw=(-46, 0, 0))
    c.key(.52, "i", on(f=-1.5, h=-1, body_p=(0, -.6, -4), body=(2, -6, 0), head=(0, 6, 0), jaw=(-4, 0, 0), tail1=(-3, 20, 0))).key(.6, "s", head=(-4, 10, 0)).key(.95, "s", REST).event(.05, "growl").event(.51, "hit")
    # Tail: curls round on itself like a spring, then right round.
    c = k.add("tail", 1.35, active=.6, recover=.85).key(0, _pose=REST).key(.34, "o", on(body_p=(0, -1.8, 0), body=(0, 26, 0), head=(10, 26, 0), jaw=(-10, 0, 0), tail1=(6, 30, 0), tail2=(8, 36, 0), tail3=(10, 40, 0))).key(.6, "s", body=(0, 32, 0))
    legs = {n: v for n, v in REST.items() if "leg" in n or "shin" in n or "foot" in n}
    c.key(.66, "i", dict(legs, body=(0, -70, 0), body_p=(0, -.4, 0), tail1=(0, 34, 0), tail2=(0, 36, 0), tail3=(0, 30, 0))).key(.76, "l", body=(0, -230, 0)).key(.85, "o", dict(legs, body=(0, -350, 0), tail1=(0, 8, 0), tail2=(0, 4, 0), tail3=(0, 0, 0)))
    c.key(1.35, "s", on(body=(0, -360, 0))).event(.05, "growl").event(.62, "hit")
    # Spring: the whole frill snaps open and rattles. It is about to land on something, and the red ring says what.
    c = k.add("spring", 2.0, active=.85, recover=1.45).key(0, _pose=REST).key(.14, "o", on(body_p=(0, -3, 1), head=(0, 0, 0), jaw=(0, 0, 0))).key(.26, "e", on(body_p=(0, -3.2, 2), head=(20, 0, 0), jaw=(-40, 0, 0), **wide))
    for i in range(8):
        c.key(round(.32 + .06 * i, 3), "l", tail3=(6, 26 if i % 2 else -26, 0), **fold(8 + (7 if i % 2 else -9)))
    c.key(.85, "s", on(body_p=(0, -3.6, 3), head=(16, 0, 0), jaw=(-40, 0, 0), **wide))
    fly = {n: v for p, x in (("f", 64), ("h", -50)) for s, z in (("r", 26), ("l", -26)) for n, v in ((f"{p}leg_{s}", (x, 0, z)), (f"{p}shin_{s}", (-20, 0, 0)), (f"{p}foot_{s}", (0, 0, 0)))}
    c.key(.98, "o", dict(fly, body=(18, 0, 0), body_p=(0, 3, 0), head=(10, 0, 0), **wide)).key(1.3, "s", body=(-14, 0, 0)).key(1.45, "i", on(f=-1, h=1, body_p=(0, -3, 0), head=(-4, 0, 0), jaw=(-10, 0, 0), **fold(-20))).key(2.0, "s", REST).event(.2, "rattle").event(.86, "jump").event(1.44, "land")
    k.common(9)
    return k.done()


MODELS = [(skitter, skitter_clips), (lizard, lizard_clips)]
