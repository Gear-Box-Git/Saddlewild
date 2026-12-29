"""The Cragram: a heavy woolly ram with a dark face, small hooves and great curled horns. It walks up cliffs."""
import math

from tack import EXTRA, Fit, dress
from boxkit import Clip, Model, cycle, wave

X, FZ, HZ = 4.3, -8, 8.5
FL, FR = ("fleg_l", "fshin_l", (-X, 0, FZ), 1), ("fleg_r", "fshin_r", (X, 0, FZ), 1)
HL, HR = ("hleg_l", "hshin_l", (-X, 0, HZ), -1), ("hleg_r", "hshin_r", (X, 0, HZ), -1)


def legs(fl, fr, hl, hr):
    return [(u, l, s, ph, k) for (u, l, s, k), ph in ((FL, fl), (FR, fr), (HL, hl), (HR, hr))]


def cragram():
    m = Model("mount.cragram", palette=dict(
        wool="#e9dfc6", wool_dark="#cbbfa4", wool_deep="#aaa08c", leg="#d8c39c", hoof="#33262f", face="#66545f", face_dark="#54434e", muzzle="#dcc191",
        horn="#f0d28e", horn_dark="#cfa964", eye="#1c1512", glint="#fff6e4", nose="#2a1a1c", ear="#7d6873",
        saddle="#6e3420", saddle_dark="#43200f", roll="#e08a2c", roll_dark="#b96a1c", buckle="#ffce4a", lid="#4a3a45",
        barding="#4b63b8", barding_dark="#36498c", bell="#ffce4a", **EXTRA))
    m.glow = ["shine"]
    m.bone("body", None, 0, 15, 0)
    m.bone("rear", "body", 0, 16, 2)
    m.bone("neck", "body", 0, 19, -9)
    m.bone("head", "neck", 0, 24, -13)
    m.bone("jaw", "head", 0, 20.6, -18)
    m.bone("lids", "head", 0, 27, -20.6, scale=(.001, .001, .001))
    for s, x in ("r", 1), ("l", -1):
        m.bone("ear_" + s, "head", 6 * x, 25.6, -13)
        m.bone("fleg_" + s, "body", X * x, 12, FZ)
        m.bone("fshin_" + s, "fleg_" + s, X * x, 6.4, FZ)
        m.bone("fpaw_" + s, "fshin_" + s, X * x, 2, FZ + .2)
        m.bone("hleg_" + s, "rear", X * x, 12.4, HZ)
        m.bone("hshin_" + s, "hleg_" + s, X * x, 6.4, HZ)
        m.bone("hpaw_" + s, "hshin_" + s, X * x, 2, HZ + .2)
        m.feet["fshin_" + s], m.feet["hshin_" + s] = ("fpaw_" + s, (X * x, 0, FZ)), ("hpaw_" + s, (X * x, 0, HZ))
    m.bone("tail1", "rear", 0, 20, 13)
    m.blink, m.upper, m.drag = "lids", ["neck"], ["tail1"]
    m.socket("saddle", "body", 0, 25.6, 1)
    m.socket("mouth", "jaw", 0, 20, -22.6)

    # wool: two lumps of curls that overlap at the waist, shaded towards the belly
    def wool(x, y, z):
        curl = (round(x / 2.2) * 7 + round(y / 2.2) * 13 + round(z / 2.2) * 5) % 9
        return "wool_deep" if y < 11.6 else "wool_dark" if y < 14.4 or curl == 0 else "wool"
    m.blob("body", 0, 17, -4.4, 8.8, 7.8, 9.2, wool, cell=2.2, power=3.4)
    m.blob("rear", 0, 17, 6.4, 8.4, 7.4, 8, wool, cell=2.15, power=3.2)
    m.blob("neck", 0, 20.4, -11.4, 6.6, 6.4, 4.6, "wool", cell=2.1, power=3)
    m.blob("tail1", 0, 19.4, 15, 2.2, 2.6, 2.4, "wool", cell=1.5, power=2.6)
    # head: a dark wedge, cream muzzle, a tuft between the horns
    m.mid("head", 20.8, -19.6, 10.4, 9.6, 10.4, "face")
    m.mid("head", 30.3, -18.6, 9, 1, 8.6, "face_dark")
    m.mid("head", 20.1, -24, 7.6, 4.6, 5.4, "muzzle")
    m.mid("head", 24.6, -22.6, 5.6, 1.4, 3.4, "face_dark")
    m.mid("head", 22.5, -24.7, 3.4, 1.8, 1, "nose")
    m.mid("jaw", 18.7, -23.2, 6.4, 1.8, 5.6, "muzzle")
    m.pair("head", 2.9, 24.7, -20.1, 1.9, 3.7, .7, "eye")
    for x in (2.9, -4.8):
        m.box("head", x + .2, 27.1, -20.4, .9, 1, .5, "glint")
    m.pair("lids", 2.7, 24.5, -20.6, 2.3, 4.1, .7, "lid")
    m.blob("head", 0, 31.6, -14.2, 4.2, 2.2, 3.8, "wool", cell=1.7, power=2.5)
    m.pair("ear_{}", 5.4, 22.6, -13.9, 5.1, 2.4, 1.8, "ear")
    # horns: out of the crown, back, down, and forward again beside the cheek
    n = 11
    for i in range(n):
        u = i / (n - 1)
        a = math.radians(72 - 372 * u)
        r = 7 - 2.2 * u
        s = 4.7 - 2.1 * u
        x = 4.6 + 4 * min(1, u * 2.4) + 2.4 * u
        y, z = 26.2 + r * math.sin(a), -10.2 - r * math.cos(a) * .95
        m.pair("head", x - s / 2 + .013 * i, y - s / 2 + .017 * i + .13, z - s / 2 + .011 * i, s, s, s, "horn_dark" if i % 2 else "horn")
    # legs
    for u, l, z in ("fleg", "fshin", FZ), ("hleg", "hshin", HZ):
        m.pair(u + "_{}", X - 2.7, 9.4, z - 2.9, 5.4, 5, 5.8, "wool_dark")
        m.pair(u + "_{}", X - 2, 5.8, z - 2, 4, 5, 4, "leg")
        m.pair(l + "_{}", X - 1.8, 1.7, z - 1.8, 3.6, 5.2, 3.6, "leg")
        m.pair(l.replace("shin", "paw") + "_{}", X - 2.1, 0, z - 2.7, 4.2, 2.6, 4.9, "hoof")
    # tack, hidden on wild ones
    t = "tack"
    m.mid("body", 24.1, -5.6, 11, 1.5, 12.6, "saddle", t)
    m.mid("body", 25.3, -6.3, 8.4, 1.9, 2, "saddle_dark", t)
    m.mid("body", 25.3, 5.2, 9.4, 2.5, 1.8, "saddle_dark", t)
    m.pair("body", 8.5, 14.8, -3.8, .9, 9.6, 7.6, "saddle", t)
    m.pair("body", 9.2, 14.2, -1.2, .8, 2.4, 2.6, "saddle_dark", t)
    m.pair("body", 9.3, 18, -1.6, .8, 1.9, 3, "buckle", t)
    m.mid("body", 8.7, -1.3, 14, 1.2, 2.2, "saddle_dark", t)
    t = "saddle.plain+trail"
    m.mid("rear", 24, 6.8, 14.4, 4.3, 4.5, "roll", t)
    m.pair("rear", 6.9, 24.4, 7.2, .7, 3.5, 3.7, "roll_dark", t)
    m.pair("rear", 3.2, 23.8, 6.6, 1.2, 4.8, 4.9, "saddle_dark", t)
    m.pair("rear", 8, 15.2, 5, 2.4, 6.4, 5.6, "roll_dark", t)
    m.pair("rear", 7.8, 19.3, 4.7, 2.9, 2.7, 6.2, "saddle", t)
    # worn only when its owner has some: a coat over chest, shoulders, hips and brow, and a collar with a bell
    b = "barding"
    m.mid("body", 10.6, -14.9, 11, 5, 1.2, "barding", b)
    m.mid("body", 9.7, -14.7, 8.6, 1, 1, "barding_dark", b)
    m.pair("body", 8.7, 11.7, -12.7, 1.1, 8.6, 8.2, "barding", b)
    m.pair("body", 8.6, 10.6, -12.3, .9, 1.3, 7.4, "barding_dark", b)
    m.pair("rear", 8.2, 12.7, 11.3, 1.1, 7.2, 2.7, "barding", b)
    m.mid("rear", 24.3, 11.6, 10, .8, 2.3, "barding", b)
    m.mid("head", 28.5, -20.7, 4.2, 3.2, 1.3, "barding", b)
    b = "bell"
    m.mid("neck", 17.1, -16.8, 14.1, 1.4, 10.6, "saddle_dark", b)
    dress(m, Fit(panels=[("body", 8.7, 11.7, -12.7, 1.1, 8.6, 8.2), ("rear", 8.2, 12.7, 11.3, 1.1, 7.2, 2.7)], chest=("body", 10.6, -14.9, 11, 5), brow=("head", 31.7, -20.2, 5),
                 flap=("body", 9.4, 14.8, 24.4, -3.8, 3.8), cantle=("body", 25.3, 7, 9.4), collar=("neck", 13.4, -17.5), pack=("rear", 24, 7.2)))
    breeds(m)
    return m


def breeds(m):
    # Slatehorn: a second pair of horns, straight and tall
    g = "breed.1"
    for i, (y, s) in enumerate(((30.4, 3), (33, 2.6), (35.4, 2.1), (37.4, 1.5))):
        m.pair("head", 1.5 + i * .55, y, -13.6 + i * .5, s, 2.8, s, "horn_dark" if i % 2 else "horn", g)
    # Rustfleece: a long beard and a mane down the chest
    g = "breed.2"
    m.mid("jaw", 14.6, -22.6, 4.8, 4.3, 3.4, "wool_dark", g)
    m.mid("jaw", 12.4, -22, 3, 2.4, 2.2, "wool_deep", g)
    m.mid("neck", 12.2, -16.6, 8.6, 5, 2.4, "wool_dark", g)
    m.mid("neck", 10, -16.1, 5.6, 2.4, 1.8, "wool_deep", g)
    # Snowcrown: a heavy fringe, and a skirt of wool that hides its knees
    g = "breed.3"
    m.mid("head", 29.2, -21.1, 9.2, 2.6, 3.4, "wool", g)
    m.pair("head", 1.2, 27.7, -20.9, 1.6, 1.8, 1, "wool_dark", g)
    m.pair("body", 7.6, 7.6, -11, 1.7, 5.4, 6.4, "wool_dark", g)
    m.pair("body", 7.5, 8.8, -4.2, 1.6, 4.6, 6, "wool", g)
    m.pair("rear", 7.4, 7.8, 4.6, 1.6, 5.4, 7.4, "wool_dark", g)


def clips(m):
    out = []

    def add(name, length, **kw):
        out.append(Clip(name, length, **dict(dict(mask="full"), **kw)))
        return out[-1]

    def P(f=0, h=0, spread=0, wide=0, **pose):
        """Feet stay planted; f and h slide the front and hind pairs, spread staggers left and right."""
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for (u, l, s, k) in (FL, FR, HL, HR):
            off = (f if u[0] == "f" else h) + spread * (1 if u.endswith("r") == (u[0] == "f") else -1)
            m.leg_ik(p, u, l, s, (s[0], 0, s[2] + off), k)
        return {k.replace(".p", "_p"): v for k, v in p.items()}

    ears = lambda z=0, y=0: dict(ear_r=(0, -y, -z), ear_l=(0, y, z))
    calm = dict(body_p=(0, -.5, 0), body=(0, 0, 0), rear=(0, 0, 0), neck=(0, 0, 0), head=(0, 0, 0), jaw=(0, 0, 0), tail1=(0, 0, 0), **ears(12))
    REST = P(spread=.5, **calm)

    c = add("idle", 3.6, loop=True)
    for i in range(17):
        u = i / 16
        flick = max(0, 1 - abs(u - .4) / .06)
        chew = wave(u, 5, 0, -5, 5) if u < .6 else 0
        c.key(round(u * 3.6, 4), "l", P(spread=.5, **dict(calm, body_p=(0, wave(u, .16, 0, -.6, 2), 0), neck=(wave(u, 1.4, .1, 0, 2), 0, 0), head=(wave(u, 1.4, .3, 0, 2), wave(u, 6), 0),
              jaw=(chew if 0 < u < .6 else 0, 0, 0), tail1=(0, wave(u, 10, 0, 0, 4), 0), ear_r=(0, 0, -12 - 34 * flick), ear_l=(0, 0, 12))))

    def walk(u):
        return dict(body_p=(0, wave(u, .25, .1, -1.1, 2), 0), body=(wave(u, 1, 0, 0, 2), wave(u, 1), wave(u, 2, .2)), rear=(0, wave(u, -3), wave(u, -1, .2)),
                    neck=(wave(u, 4, .2, -4, 2), 0, 0), head=(wave(u, -4, .15, 4, 2), 0, 0), tail1=(0, wave(u, 12), 0), **ears(16))
    out.append(cycle(m, "walk", .84, walk, legs(.25, .75, 0, .5), stride=.86, stance=.58, lift=2.2, over=.6))

    def trot(u):
        return dict(body_p=(0, wave(u, .8, .05, -1.2, 2), 0), body=(-1, 0, wave(u, 2)), rear=(wave(u, 2, 0, 0, 2), wave(u, -2), 0),
                    neck=(-5, 0, 0), head=(wave(u, 3, .2, 5, 2), 0, 0), tail1=(wave(u, 12, 0, 0, 2), 0, 0), **ears(wave(u, 9, .1, 14, 2)))
    out.append(cycle(m, "trot", .46, trot, legs(0, .5, .5, 0), stride=1.85, stance=.25, lift=3.4, over=1.6))

    # A bounding canter: the whole barrel of the body rocks, the head stays low and level.
    def bound(rock, low, neck, ear):
        def pose(u):
            fold = wave(u, 1, .30)
            return dict(body_p=(0, wave(u, 1.5, .02, low), 0), body=(wave(u, rock, .45, -1), 0, wave(u, 1.2)), rear=(fold * 6, 0, 0),
                        neck=(wave(u, 6, .95, neck), 0, 0), head=(wave(u, -9, .92, 9 - neck * .6), 0, 0), tail1=(wave(u, 16, .1, -10), 0, 0), **ears(wave(u, 12, .1, ear)))
        return pose
    out.append(cycle(m, "run", .38, bound(5, -2.5, -10, 4), legs(.5, .64, 0, .14), stride=3.8, stance=.1, lift=4.6, over=4.4, toe=65))
    out.append(cycle(m, "charge", .3, bound(4, -1.9, -34, -20), legs(.52, .6, 0, .08), stride=4.6, stance=.1, lift=4.6, over=5, toe=70))

    c = add("charge_windup", .4, active=.4, recover=.4).key(0, _pose=REST)
    c.key(.26, "o", P(f=-1, h=-2, body_p=(0, -2.6, 3), body=(7, 0, 0), rear=(-4, 0, 0), neck=(22, 0, 0), head=(-4, 0, 0), jaw=(0, 0, 0), tail1=(-20, 0, 0), **ears(-20)))
    c.key(.4, "i", P(f=-1, h=-2, body_p=(0, -3, 1.4), body=(-5, 0, 0), rear=(4, 0, 0), neck=(-26, 0, 0), head=(-16, 0, 0))).event(.04, "growl")
    c = add("charge_hit", .5, mask="upper").key(0, _pose=P(f=1, body_p=(0, -.7, -1), body=(-3, 0, 0), rear=(-4, 0, 0), neck=(-44, 0, 0), head=(-20, 0, 0), jaw=(0, 0, 0), tail1=(0, 0, 0), **ears(-20)))
    c.key(.09, "o", neck=(30, 0, 0), head=(14, 0, 0), body=(4, 0, 0)).key(.24, "s", neck=(8, 0, 9), head=(2, 0, 12)).key(.36, "s", neck=(0, 0, -5), head=(2, 0, -8)).key(.5, "s", REST).event(.02, "hit")

    c = add("jump", .5).key(0, _pose=P(h=-2, body_p=(0, -2.8, 1), body=(6, 0, 0), rear=(-3, 0, 0), neck=(-6, 0, 0), head=(6, 0, 0), tail1=(0, 0, 0), **ears(-10)))
    c.key(.05, "o", body_p=(0, .8, 0)).key(.12, "o", dict(body_p=(0, 2.4, 0), body=(20, 0, 0), rear=(6, 0, 0), neck=(-6, 0, 0), head=(-10, 0, 0), fleg_r=(66, 0, 0), fshin_r=(-100, 0, 0), fleg_l=(58, 0, 0), fshin_l=(-94, 0, 0),
          hleg_r=(-46, 0, 0), hshin_r=(8, 0, 0), hleg_l=(-40, 0, 0), hshin_l=(10, 0, 0), **ears(-24)))
    c.key(.5, "s", body=(6, 0, 0), rear=(0, 0, 0), fleg_r=(60, 0, 0), fshin_r=(-66, 0, 0), fleg_l=(52, 0, 0), fshin_l=(-62, 0, 0), hleg_r=(-34, 0, 0), hshin_r=(28, 0, 0), hleg_l=(-28, 0, 0), hshin_l=(28, 0, 0), **ears(10)).event(0, "jump")
    c = add("fall", .6, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * .6, 4), "l", dict(body=(wave(u, 1.5, 0, -6), 0, 0), rear=(-4, 0, 0), neck=(6, 0, 0), head=(4, 0, 0), fleg_r=(wave(u, 7, 0, 34), 0, 4), fshin_r=(-30, 0, 0), fleg_l=(wave(u, 7, .4, 28), 0, -4), fshin_l=(-26, 0, 0),
              hleg_r=(wave(u, 7, .2, 12), 0, 4), hshin_r=(26, 0, 0), hleg_l=(wave(u, 7, .7, 18), 0, -4), hshin_l=(26, 0, 0), tail1=(-30, 0, 0), **ears(-30)))
    c = add("land", .36).key(0, _pose=P(f=-2, body_p=(0, -.6, 0), body=(-6, 0, 0), rear=(0, 0, 0), neck=(4, 0, 0), head=(4, 0, 0), tail1=(0, 0, 0), **ears(0)))
    c.key(.09, "o", P(f=-1, h=-1, body_p=(0, -3.8, 0), body=(-3, 0, 0), rear=(3, 0, 0), neck=(-22, 0, 0), head=(14, 0, 0), **ears(34))).key(.36, "s", REST).event(0, "land")
    c = add("skid", .5).key(0, _pose=P(f=-3, h=-2, body_p=(0, -1.2, 1), body=(3, 0, 0), rear=(-4, 0, 0), neck=(6, 0, 0), head=(-6, 0, 0), tail1=(0, 0, 0), **ears(10)))
    c.key(.1, "o", P(f=-4.5, h=-4.5, body_p=(0, -2.6, 2.6), body=(8, 0, 0), rear=(-10, 0, 0), neck=(2, 0, 0), head=(-10, 0, 0), **ears(-10))).key(.3, "s", body_p=(0, -2.4, 2.4)).key(.5, "s", REST).event(0, "skid")

    # What it does to a foe without a rider: a short butt from the shoulders. Named as on every mount.
    c = add("bite", .78, mask="auto", active=.42, recover=.54).key(0, _pose=REST)
    c.key(.32, "o", P(f=-1, h=-1, body_p=(0, -1.6, 3), body=(6, 0, 0), rear=(-3, 0, 0), neck=(30, 0, 0), head=(-10, 0, 0), jaw=(0, 0, 0), tail1=(-10, 0, 0), **ears(-10))).key(.42, "s", body_p=(0, -1.8, 3.3))
    c.key(.48, "i", P(f=-1, h=1, body_p=(0, -1, -3), body=(-3.4, 0, 0), rear=(-2, 0, 0), neck=(-42, 0, 0), head=(-14, 0, 0))).key(.54, "s", neck=(-38, 0, 0)).key(.78, "s", REST).event(.05, "growl").event(.5, "hit")
    c = add("hurt", .4, mask="auto").key(0, _pose=REST).key(.08, "o", P(spread=.5, body_p=(0, -1.2, 2), body=(4, 0, 5), rear=(0, 6, 0), neck=(10, 12, 0), head=(-8, 10, 10), jaw=(-14, 0, 0), tail1=(0, 0, 0), **ears(-20)), lids_s=(1, 1, 1))
    c.key(.24, "s", lids_s=(1, 1, 1)).key(.4, "s", REST, lids_s=(.001, .001, .001)).event(0, "hurt")
    lie = dict(body_p=(0, -7.6, 0), body=(0, 0, 0), rear=(0, 0, 0), neck=(-14, 0, 0), head=(8, 0, 4), fleg_r=(84, 0, 0), fshin_r=(4, 0, 0), fleg_l=(84, 0, 0), fshin_l=(4, 0, 0), hleg_r=(84, 0, 6), hshin_r=(3, 0, 0), hleg_l=(84, 0, -6), hshin_l=(3, 0, 0),
               jaw=(0, 0, 0), tail1=(0, 0, 0), **ears(34))
    c = add("lie_down", .8).key(0, _pose=REST).key(.4, "s", P(f=-2, h=-2, body_p=(0, -4, 0), body=(-4, 0, 0), rear=(0, 0, 0), neck=(-12, 0, 0), head=(8, 0, 0), jaw=(0, 0, 0), tail1=(0, 0, 0), **ears(20))).key(.8, "s", lie)
    c = add("rest", 3.4, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * 3.4, 4), "l", dict(lie, neck=(wave(u, 1.6, 0, -14), 0, 0)), lids_s=(1, 1, 1))
    c = add("sit", 3.0, loop=True)              # waiting: down on its knees, looking round
    for i in range(9):
        u = i / 8
        c.key(round(u * 3, 4), "l", dict(lie, neck=(2, 0, 0), head=(wave(u, 2), wave(u, 18), wave(u, 4)), ear_r=(0, 0, wave(u, 10, 0, -14, 2)), ear_l=(0, 0, 14)))
    c = add("eat", 1.2, loop=True)
    for i in range(13):
        u = i / 12
        c.key(round(u * 1.2, 4), "l", P(f=-2, body_p=(0, -2, 0), body=(-8, 0, 0), rear=(6, 0, 0), neck=(wave(u, 3, 0, -48), 0, 0), head=(wave(u, 4, .1, 14, 2), 0, 0), jaw=(-8 + wave(u, 8, 0, 0, 3), wave(u, 3, 0, 0, 3), 0), tail1=(0, wave(u, 14, 0, 0, 2), 0), **ears(16)))
    c.event(.2, "chew").event(.6, "chew").event(1.0, "chew")
    c = add("alert", .5).key(0, _pose=REST).key(.12, "o", P(spread=.5, body_p=(0, -.1, 1), body=(3, 0, 0), rear=(0, 0, 0), neck=(14, 0, 0), head=(-8, 0, 0), jaw=(-6, 0, 0), tail1=(-20, 0, 0), **ears(-16))).key(.5, "s", neck=(10, 0, 0), head=(-8, 0, 8), jaw=(0, 0, 0)).event(0, "chirp")
    c = add("happy", 1.0).key(0, _pose=REST)
    for t, y, s, e in (.15, -2.8, 0, "s"), (.32, 4.6, 1, "o"), (.5, -2.4, 0, "i"), (.67, 3.6, -1, "o"), (.84, -2, 0, "i"):
        if y < 0:
            c.key(t, e, P(body_p=(0, y, 0), body=(0, 0, 0), rear=(0, 0, 0), neck=(-4, 0, 0), head=(4, 0, 0), jaw=(-12, 0, 0), tail1=(0, 24 * (1 if t < .4 else -1), 0), **ears(30)))
        else:       # all four feet off the ground at once, as lambs do
            c.key(t, e, dict(body_p=(0, y, 0), body=(4, 10 * s, 8 * s), rear=(-10, -12 * s, 0), neck=(10, 0, 0), head=(-8, 0, 12 * s), fleg_r=(20, 0, 0), fshin_r=(-30, 0, 0), fleg_l=(14, 0, 0), fshin_l=(-30, 0, 0), hleg_r=(-14, 0, 0), hshin_r=(26, 0, 0), hleg_l=(-14, 0, 0), hshin_l=(26, 0, 0), tail1=(30, -24 * s, 0), **ears(-20)))
    c.key(1.0, "s", REST).event(.15, "chirp").event(.5, "step").event(.84, "step")

    # On a cliff. The game stands the whole animal against the wall; here the ground is the wall.
    def climb(u):
        return dict(body_p=(0, wave(u, .5, .05, -2.9, 2), 0), body=(wave(u, 2, .1, 1, 2), wave(u, 3), wave(u, 4)), rear=(wave(u, 3, .3, -1, 2), wave(u, -5), 0),
                    neck=(wave(u, 6, .2, 12, 2), 0, 0), head=(wave(u, -5, .15, -8, 2), 0, wave(u, 3)), tail1=(wave(u, 14, 0, 0, 2), 0, 0), **ears(wave(u, 12, .1, 26, 2)))
    out.append(cycle(m, "climb", .44, climb, legs(0, .5, .55, .05), stride=1.5, stance=.36, lift=2.6, over=1, toe=30))
    c = add("cling", 1.2, loop=True)
    for i in range(13):
        u = i / 12
        c.key(round(u * 1.2, 4), "l", P(f=-1.5, h=1.5, spread=1, body_p=(0, wave(u, .25, 0, -2.6, 2), 0), body=(2, wave(u, 1.4), 0), rear=(-2, 0, 0), neck=(12, 0, 0), head=(-8, wave(u, 12), 0), jaw=(0, 0, 0), tail1=(0, wave(u, 10, 0, 0, 2), 0), **ears(26)))
    c = add("slide", .4, loop=True)             # grip gone: hooves dug in, scraping down
    for i in range(9):
        u = i / 8
        c.key(round(u * .4, 4), "l", P(f=-3 + wave(u, .5), h=2.5 + wave(u, .5, .5), spread=wave(u, .9, .2), body_p=(0, wave(u, .3, 0, -3.4, 2), 0), body=(3, wave(u, 2.4), 0), rear=(-3, 0, 0), neck=(16, 0, 0), head=(-14, wave(u, 6, .3), 0), jaw=(-8, 0, 0), tail1=(-24, 0, 0), **ears(-26)))
    return out


MODELS = [(cragram, clips)]
