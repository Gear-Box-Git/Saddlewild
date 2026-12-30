"""Fraught beasts: gentle animals driven half mad when the bells fell silent. All of them share three marks, so a player
knows one on sight: a snapped bell-cord with half a bell on it, plum hackles standing on end, and eyes shown white all round."""
from boxkit import Clip, Model, cycle, wave

# Everything in the group "fraught" goes once the beast is calmed; the pupils reach back to the head, so they stay as plain dark eyes.
MARKS = dict(hackle="#7a4390", hackle_dark="#57306a", cord="#c9503f", bell="#d8a83c", bell_dark="#8c6a24", eye="#fffaf0", pupil="#1b1716")


def frame(m, body, head, jaw, ear, front, hind, tail):
    """Bones shared by every four-legged one. front and hind: (x, hip height, knee height, ankle height, z)."""
    m.bone("body", None, *body)
    m.bone("head", "body", *head)
    m.bone("jaw", "head", *jaw)
    for s, x in ("r", 1), ("l", -1):
        m.bone("ear_" + s, "head", ear[0] * x, *ear[1:])
        for p, (lx, hip, knee, ankle, z) in ("f", front), ("h", hind):
            m.bone(f"{p}leg_{s}", "body", lx * x, hip, z)
            m.bone(f"{p}shin_{s}", f"{p}leg_{s}", lx * x, knee, z)
            m.bone(f"{p}foot_{s}", f"{p}shin_{s}", lx * x, ankle, z)
            m.feet[f"{p}shin_{s}"] = (f"{p}foot_{s}", (lx * x, 0, z))
    m.bone("bell", "body", 0, body[1] - 1, head[2] + .6)
    m.bone("tail1", "body", *tail)
    m.upper, m.drag = ["head"], ["tail1", "ear_r", "ear_l"]
    m.legs = [(f"{p}leg_{s}", f"{p}shin_{s}", (lx * x, 0, z), k) for p, (lx, _, _, _, z), k in (("f", front, 1), ("h", hind, -1)) for s, x in (("r", 1), ("l", -1))]
    m.socket("mouth", "jaw", 0, jaw[1], jaw[2] - 4)


def half_bell(m, y, z):
    """Hangs under the throat, broken off down one side."""
    m.mid("bell", y - 1.6, z - .5, 1, 1.8, 1, "cord", "fraught")
    m.box("bell", -1.6, y - 4.4, z - 1.6, 2.6, 2.9, 3.2, "bell", "fraught")
    m.box("bell", -2, y - 5.3, z - 2, 2.2, 1, 4, "bell_dark", "fraught")


def hare():
    m = Model("enemy.fraught_hare", palette=dict(MARKS, coat="#b98d5e", coat_dark="#8f6942", cream="#f0e2c6", ear="#d98a86", nose="#5a2f33", paw="#6f5034", tooth="#fffdf0"))
    frame(m, (0, 9, 3), (0, 13, -4), (0, 13.6, -8.4), (2, 21, -5.4), (2.7, 8, 4.2, 1.4, -3.6), (3.7, 8.4, 4.6, 1.5, 5.4), (0, 10, 10))
    m.mid("body", 6.6, -5.6, 8, 7.6, 8.4, "coat")
    m.mid("body", 6, -4.8, 6.8, 1.6, 12, "cream")
    m.mid("body", 6.8, 1.4, 9.6, 8.8, 8.8, "coat")
    m.mid("body", 15.2, 2.4, 7.4, 1.1, 6.6, "coat")
    m.mid("body", 8, 10, 7, 5.4, .8, "coat_dark")
    m.mid("body", 8.2, -6.4, 5.4, 5, 1.2, "cream")
    for z, h in (-4.4, 2.4), (-1.8, 3.4), (.8, 2.9), (3.4, 2.3), (6, 1.5):
        m.mid("body", 13.7 if z < 1 else 16, z, 1.8, h, 1.7, "hackle" if z != -1.8 else "hackle_dark", "fraught")
    m.mid("body", 11.6, -6.9, 8.8, 1.3, 3.2, "cord", "fraught")
    half_bell(m, 11.6, -7.7)
    # head: long, with big white-ringed eyes at the sides of the brow
    m.mid("head", 13, -10, 8.4, 7.4, 8, "coat")
    m.mid("head", 20.2, -9, 6.6, 1, 6.2, "coat")
    m.mid("head", 13.4, -12.6, 5.4, 3.8, 3.4, "cream")
    m.mid("head", 16.2, -13, 2, 1.4, 1, "nose")
    m.mid("jaw", 12.3, -11.8, 4.4, 1.4, 4.4, "cream")
    m.mid("head", 12.2, -12.3, 1.9, 1.7, .6, "tooth")
    m.pair("head", 1.9, 16.6, -10.5, 2.9, 3.6, .8, "eye", "fraught")
    m.pair("head", 2.8, 17.7, -10.8, 1.2, 1.6, .9, "pupil")
    m.pair("head", 4, 13.6, -8.6, .8, 2.4, 4, "cream")
    m.mid("head", 21, -7.4, 1.6, 2.2, 2, "hackle", "fraught")
    # ears as long as the body is high; the left one is torn short
    m.box("ear_r", 1, 20.6, -6.4, 2.8, 10.4, 1.8, "coat")
    m.box("ear_r", 1.4, 21.8, -6.8, 2, 7.8, .6, "ear")
    m.box("ear_r", 1.4, 31, -6.2, 2, 1.4, 1.4, "coat_dark")
    m.box("ear_l", -3.8, 20.6, -6.4, 2.8, 6.6, 1.8, "coat")
    m.box("ear_l", -3.4, 21.8, -6.8, 2, 4.6, .6, "ear")
    m.box("ear_l", -3.8, 27.2, -6.3, 1.3, 1.8, 1.5, "coat_dark")
    m.pair("fleg_{}", 1.4, 3.8, -4.9, 2.6, 5.4, 2.8, "coat")
    m.pair("fshin_{}", 1.55, 1, -4.7, 2.3, 3.6, 2.4, "coat_dark")
    m.pair("ffoot_{}", 1.3, 0, -6, 2.8, 1.5, 4, "paw")
    m.pair("hleg_{}", 3, 4.4, 1.8, 3, 7.4, 7.2, "coat")
    m.pair("hshin_{}", 2.6, 1.1, 4, 2.4, 4.2, 2.8, "coat_dark")
    m.pair("hfoot_{}", 2.2, 0, -.4, 3.2, 1.7, 7.6, "paw")
    m.blob("tail1", 0, 10.6, 11.9, 2.5, 2.5, 2.2, "cream", cell=1.2)
    return m


def boar():
    m = Model("enemy.fraught_boar", palette=dict(MARKS, coat="#6b4632", coat_dark="#4a2f24", cream="#a07a58", snout="#d18a80", nose="#4c2529", tusk="#fff3d2", hoof="#2b1f1c", ear="#8d5a4c"))
    frame(m, (0, 11, 1), (0, 12.6, -8), (0, 8.8, -13), (4.6, 17.4, -9.6), (4.2, 8, 4.4, 1.5, -6), (4.2, 8, 4.4, 1.5, 9), (0, 14, 13))
    m.mid("body", 6.2, -9, 13.4, 11.4, 13, "coat")
    m.mid("body", 17.4, -8.4, 10, 2, 11.4, "coat")
    m.mid("body", 6.6, 3.2, 11.8, 9.6, 10, "coat")
    m.mid("body", 15.9, 3.6, 8.6, 1.2, 8.6, "coat")
    m.mid("body", 5.2, -8, 10.4, 1.8, 20, "cream")
    for i in range(8):                                   # a ragged comb from brow to rump
        z = -8.6 + 2.5 * i
        h = (3.2, 4.2, 4.8, 4.4, 3.8, 3, 2.4, 1.8)[i]
        m.mid("body", (18.9 if z < 3 else 16.6), z, 2.6, h, 1.9, "hackle" if i % 3 else "hackle_dark", "fraught")
    m.mid("body", 8.1, -10.2, 11.2, 7, 1.7, "cord", "fraught")
    half_bell(m, 8.8, -10.4)
    m.mid("head", 8.4, -16, 10.6, 9.4, 8.2, "coat")
    m.mid("head", 17.4, -14.8, 8, 1.2, 6.8, "coat_dark")
    m.mid("head", 8.8, -20.6, 6.8, 5.4, 5, "coat_dark")
    m.mid("head", 9.2, -21.6, 5.6, 4.6, 1.2, "snout")
    m.pair("head", .8, 10.8, -21.85, 1.2, 1.6, .5, "nose")
    m.mid("jaw", 6.9, -19.4, 6.2, 2.1, 7.4, "cream")
    m.pair("jaw", 3, 7.6, -19, 1.5, 3, 1.7, "tusk")
    m.pair("jaw", 3.7, 10, -20, 1.4, 3.6, 1.5, "tusk")
    m.pair("head", 2, 13.7, -16.5, 2.6, 2.6, .8, "eye", "fraught")
    m.pair("head", 2.6, 14.3, -16.8, 1.2, 1.3, .9, "pupil")
    m.pair("ear_{}", 3.6, 16.6, -11.4, 2.8, 3.8, 1.8, "ear")
    for p, z in ("f", -6), ("h", 9):
        m.pair(p + "leg_{}", 2.3, 3.8, z - 2.2, 4, 5.8, 4.6, "coat")
        m.pair(p + "shin_{}", 2.6, 1.3, z - 1.7, 3.3, 3.6, 3.4, "coat_dark")
        m.pair(p + "foot_{}", 2.4, 0, z - 2.2, 3.7, 1.8, 4, "hoof")
    m.mid("tail1", 13.4, 12.9, 1.3, 1.3, 4.4, "coat_dark")
    m.mid("tail1", 12.6, 16.8, 2.2, 2.4, 1.8, "hackle", "fraught")
    return m


class Moves:
    """Clip helpers for one beast."""

    def __init__(self, m, calm):
        self.m, self.calm, self.out = m, calm, []
        self.rest = self.P(**calm)

    def add(self, name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        self.out.append(c)
        return c

    def P(self, f=0, h=0, only="fh", **pose):
        """Feet planted, the front pair slid by f and the hind pair by h. only='h' leaves the front legs as posed."""
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for u, l, s, k in self.m.legs:
            if u[0] in only:
                self.m.leg_ik(p, u, l, s, (s[0], 0, s[2] + (f if u[0] == "f" else h)), k)
        return {k.replace(".p", "_p"): v for k, v in p.items()}

    def gait(self, *a, phases, **kw):
        self.out.append(cycle(self.m, *a, [(u, l, s, ph, k) for (u, l, s, k), ph in zip(self.m.legs, phases)], **kw))

    def common(self, high):
        """Hurt, stagger and defeat are the same for all: thrown about, legs splayed, on its back."""
        P, calm = self.P, self.calm
        c = self.add("hurt", .32, mask="auto").key(0, _pose=self.rest).key(.06, "o", P(**dict(calm, body_p=(0, -1.6, 1.8), body=(8, 8, 6), head=(18, 10, 0), jaw=(-16, 0, 0), ear_r=(-50, 0, -12), ear_l=(-50, 0, 12), bell=(-40, 0, 20)))).key(.32, "s", self.rest).event(0, "hurt")
        c = self.add("stagger", 1.2, loop=True)
        for i in range(17):
            u = i / 16
            c.key(round(u * 1.2, 4), "l", P(**dict(calm, body_p=(wave(u, .7), -1.7, 0), body=(0, wave(u, 6, .25), wave(u, 7)), head=(-14, wave(u, 12, .1), wave(u, 8)), jaw=(-10, 0, 0), ear_r=(-30, 0, wave(u, 14, .2, -18)), ear_l=(-30, 0, wave(u, 14, .2, 18)), bell=(wave(u, 24, .1), 0, wave(u, 30)))))
        limp = dict(jaw=(-16, 0, 0), head=(16, 0, 0), ear_r=(-96, 0, -20), ear_l=(-96, 0, 20), bell=(-60, 0, 0), tail1=(20, 0, 0), **{f"{p}leg_{s}": (x, 0, z) for p, x in (("f", 34), ("h", -30)) for s, z in (("r", 30), ("l", -30))},
                    **{f"{p}shin_{s}": (-30 if p == "f" else 30, 0, 0) for p in "fh" for s in "rl"}, **{f"{p}foot_{s}": (0, 0, 0) for p in "fh" for s in "rl"})
        c = self.add("defeated", 1.1).key(0, _pose=P(**dict(calm, head=(20, 0, 0))))
        c.key(.14, "o", limp, body=(60, 0, 20), body_p=(0, 3, 0)).key(.6, "l", body=(400, 30, 60), body_p=(0, 2.4, 0)).key(.78, "o", body=(530, 20, 0), body_p=(0, high, 0)).key(.88, "s", body=(545, 20, 0), body_p=(0, high + 1, 0)).key(1.1, "s", body=(540, 20, 0), body_p=(0, high, 0)).event(.78, "thud")

    def done(self):
        for c in self.out:
            c.raise_tail()
            if c.name == "defeated":
                self.m.keep_above_ground(c, lying=.78)
        return self.out


def hare_clips(m):
    ears = lambda x, z=5: dict(ear_r=(x, 0, -z), ear_l=(x, 0, z))
    k = Moves(m, dict(body_p=(0, -1, 0), body=(0, 0, 0), head=(0, 0, 0), jaw=(0, 0, 0), bell=(0, 0, 0), tail1=(0, 0, 0), **ears(-8)))
    P, REST = k.P, k.rest
    c = k.add("idle", 1.6, loop=True)                     # never still: it trembles, and looks behind itself
    for i in range(33):
        u = i / 32
        look = 34 * max(0, 1 - abs(u - .3) / .14) - 30 * max(0, 1 - abs(u - .72) / .12)
        c.key(round(u * 1.6, 4), "l", P(**dict(k.calm, body_p=(wave(u, .13, 0, 0, 8), wave(u, .2, 0, -1.1, 2), 0), head=(wave(u, 2, 0, 4, 4), look, 0), jaw=(wave(u, 2, 0, -3, 8), 0, 0), ear_r=(-8 + abs(look) * .5, look * .4, -5), ear_l=(-8, 0, 5 + abs(look) * .3), bell=(0, 0, wave(u, 5, 0, 0, 2)))))

    def bound(amp, ear):
        return lambda u: dict(body_p=(0, wave(u, 1.5 * amp, .02, -1.9 + .5 * amp), 0), body=(wave(u, 9 * amp, .42), 0, wave(u, 1.5)), head=(wave(u, -8 * amp, .4, 4), 0, 0), jaw=(-4, 0, 0),
                              bell=(wave(u, 26 * amp, .2, -20), 0, 0), tail1=(wave(u, 12, .3, 10), 0, 0), ear_r=(wave(u, 16 * amp, .15, ear), 0, -5), ear_l=(wave(u, 16 * amp, .2, ear), 0, 5))
    k.gait("walk", .4, bound(.3, -14), phases=(.5, .6, 0, 0), stride=.5, stance=.4, lift=1.8)
    k.gait("run", .3, bound(1, -52), phases=(.52, .64, 0, .06), stride=2.3, stance=.13, lift=3.4, over=3, toe=60)
    c = k.add("alert", .6).key(0, _pose=REST).key(.1, "o", P(**dict(k.calm, body_p=(0, -2.4, .6), **ears(-40))))
    up = dict(body=(40, 0, 0), body_p=(0, 3, 2.4), head=(-24, 0, 0), jaw=(-14, 0, 0), bell=(-40, 0, 0), fleg_r=(10, 0, 6), fshin_r=(-70, 0, 0), ffoot_r=(-30, 0, 0), fleg_l=(24, 0, -6), fshin_l=(-80, 0, 0), ffoot_l=(-30, 0, 0))
    c.key(.24, "e", P(only="h", h=1.4, **dict(k.calm, **up, **ears(14, 2)))).key(.42, "s", head=(-24, 20, 0)).key(.6, "s", REST).event(.12, "chirp")
    # Boxing: rears right up on its hind feet and holds there; both forepaws come down.
    c = k.add("box", 1.0, active=.45, recover=.62).key(0, _pose=REST)
    high = dict(up, body=(56, 0, 0), body_p=(0, 4, 3.4), head=(-44, 0, 0), fleg_r=(66, 0, 10), fshin_r=(-50, 0, 0), fleg_l=(54, 0, -10), fshin_l=(-60, 0, 0))
    c.key(.28, "o", P(only="h", h=1.4, **dict(k.calm, **high, **ears(20, 14)))).key(.45, "s", body=(61, 0, 0), fleg_r=(80, 0, 10), fleg_l=(70, 0, -10))
    c.key(.52, "i", P(only="h", h=-1, **dict(k.calm, body=(10, 0, 0), body_p=(0, .2, -4.4), head=(-16, 0, 0), jaw=(-18, 0, 0), bell=(40, 0, 0), fleg_r=(78, 0, 4), fshin_r=(-8, 0, 0), ffoot_r=(20, 0, 0), fleg_l=(60, 0, -4), fshin_l=(-14, 0, 0), ffoot_l=(20, 0, 0), **ears(-50)))).key(.62, "s", fleg_r=(52, 0, 4), fleg_l=(80, 0, -4)).key(1.0, "s", REST).event(.05, "growl").event(.5, "hit")
    # Pounce: flattens to the ground with its ears back while a hind foot drums, then it is in the air.
    c = k.add("pounce", 1.3, active=.65, recover=1.0).key(0, _pose=REST)
    low = dict(k.calm, body=(-7, 0, 0), body_p=(0, -3.1, 2.6), head=(10, 0, 0), jaw=(-6, 0, 0), **ears(-74, 10))
    c.key(.18, "o", P(f=-1.5, h=0, **low))
    for i in range(6):
        c.key(round(.25 + .07 * i, 3), "l", P(f=-1.5, h=0, **dict(low, body_p=(.25 * (-1) ** i, -3.1, 2.8), tail1=(18 * (-1) ** i, 0, 0)))).event(round(.25 + .07 * i, 3), "thump")
    c.key(.65, "l", P(f=-1.5, h=0, **dict(low, body_p=(0, -3.4, 3.2))))
    c.key(.74, "o", dict(body=(20, 0, 0), body_p=(0, 5, -1), head=(-6, 0, 0), jaw=(-22, 0, 0), bell=(-60, 0, 0), fleg_r=(70, 0, 0), fshin_r=(-20, 0, 0), ffoot_r=(10, 0, 0), fleg_l=(62, 0, 0), fshin_l=(-26, 0, 0), ffoot_l=(10, 0, 0), hleg_r=(-64, 0, 0), hshin_r=(6, 0, 0), hfoot_r=(-40, 0, 0), hleg_l=(-58, 0, 0), hshin_l=(6, 0, 0), hfoot_l=(-40, 0, 0), **ears(-66)))
    c.key(.9, "s", body=(-8, 0, 0), body_p=(0, 4, -1), hleg_r=(20, 0, 0), hleg_l=(26, 0, 0)).key(1.0, "i", P(f=-1, h=-2, **dict(k.calm, body=(-6, 0, 0), body_p=(0, -2.6, 0), head=(8, 0, 0), **ears(20)))).key(1.3, "s", REST).event(.65, "jump").event(.78, "hit").event(1.0, "land")
    k.common(9)
    return k.done()


def boar_clips(m):
    ears = lambda x, z=10: dict(ear_r=(x, 0, -z), ear_l=(x, 0, z))
    k = Moves(m, dict(body_p=(0, -.7, 0), body=(0, 0, 0), head=(-6, 0, 0), jaw=(0, 0, 0), bell=(0, 0, 0), tail1=(-30, 0, 0), **ears(0)))
    P, REST = k.P, k.rest
    c = k.add("idle", 2.0, loop=True)
    for i in range(25):
        u = i / 24
        toss = max(0, 1 - abs(u - .6) / .1)
        c.key(round(u * 2, 4), "l", P(**dict(k.calm, body_p=(0, wave(u, .3, 0, -.9, 2), 0), head=(wave(u, 3, 0, -10, 2) + 22 * toss, wave(u, 9, .2), 10 * toss), jaw=(-10 * toss, 0, 0), ear_r=(-24 * toss, 0, -10), bell=(wave(u, 7, 0, 0, 2), 0, wave(u, 6)), tail1=(-30, wave(u, 34, 0, 0, 3), 0))))

    def trot(amp, down):
        return lambda u: dict(body_p=(0, wave(u, .5 * amp, .05, -1.2, 2), 0), body=(wave(u, 2 * amp, 0, -1, 2), 0, wave(u, 2.4 * amp)), head=(wave(u, 4 * amp, .2, down, 2), 0, 0), jaw=(-3, 0, 0),
                              bell=(wave(u, 18 * amp, .2, -8, 2), 0, 0), tail1=(-10, wave(u, 20), 0), **ears(-20))
    k.gait("walk", .4, trot(.6, -8), phases=(0, .5, .5, 0), stride=.5, stance=.5, lift=1.5)
    k.gait("run", .34, trot(1.1, -10), phases=(0, .5, .5, 0), stride=1.7, stance=.2, lift=2.6, over=1.6)

    def gallop(u):
        return dict(body_p=(0, wave(u, 1, .02, -1.7), 0), body=(wave(u, 5, .45, -4), 0, 0), head=(wave(u, 3, .9, -24), 0, 0), jaw=(-6, 0, 0), bell=(wave(u, 20, .2, -50), 0, 0), tail1=(10, wave(u, 12), 0), **ears(-54))
    k.gait("charge", .28, gallop, phases=(.5, .6, 0, .08), stride=3.6, stance=.1, lift=3.2, over=3, toe=60)
    c = k.add("alert", .7).key(0, _pose=REST).key(.2, "o", P(**dict(k.calm, body_p=(0, -.4, 1), body=(5, 0, 0), head=(26, 0, 0), jaw=(-26, 0, 0), **ears(16)))).key(.34, "s", head=(30, -12, 0)).key(.46, "i", P(**dict(k.calm, body_p=(0, -1.8, -.6), head=(-18, 0, 0), **ears(-20)))).key(.7, "s", REST).event(.16, "chirp").event(.46, "land")
    # Gore: the head goes right down to one side, then hooks upward.
    c = k.add("gore", 1.05, active=.55, recover=.72).key(0, _pose=REST)
    c.key(.34, "o", P(f=.5, h=0, **dict(k.calm, body_p=(0, -1.9, 2.4), body=(-5, 8, 0), head=(-26, 14, 26), jaw=(-6, 0, 0), bell=(-20, 0, 0), **ears(-40)))).key(.55, "s", body_p=(0, -2.1, 3), head=(-28, 16, 30))
    c.key(.62, "i", P(f=-1.5, h=-1, **dict(k.calm, body_p=(0, -.7, -3.6), body=(7, -8, 0), head=(34, -12, -24), jaw=(-10, 0, 0), bell=(50, 0, 0), **ears(20)))).key(.74, "s", head=(26, -8, -14)).key(1.05, "s", REST).event(.05, "growl").event(.6, "hit")
    # The charge is read from far off: head down, hackles over it, one hoof raking the ground.
    c = k.add("paw", 1.0, active=.9, recover=.93).key(0, _pose=REST)
    set_ = dict(k.calm, body_p=(0, -1.6, 2.2), body=(-6, 0, 0), head=(-22, 0, 0), jaw=(-5, 0, 0), **ears(-50))
    c.key(.16, "o", P(f=1, h=1, **set_))
    for i in range(3):
        rake = P(f=1, h=1, **set_)
        reach = P(only="h", h=1, **set_) | dict(fleg_l=rake["fleg_l"], fshin_l=rake["fshin_l"], ffoot_l=rake["ffoot_l"], fleg_r=(70, 0, 0), fshin_r=(-64, 0, 0), ffoot_r=(-10, 0, 0))
        back = dict(reach, fleg_r=(-26, 0, 0), fshin_r=(-68, 0, 0), ffoot_r=(-30, 0, 0), body_p=(0, -1.8, 2.6))
        c.key(round(.25 + .2 * i, 3), "s", reach).key(round(.36 + .2 * i, 3), "i", back).event(round(.3 + .2 * i, 3), "scrape")
    c.key(.84, "s", P(f=1, h=2, **dict(set_, body_p=(0, -2.3, 3.2)))).key(1.0, "s").event(.05, "growl")
    k.common(11)
    return k.done()


MODELS = [(hare, hare_clips), (boar, boar_clips)]
