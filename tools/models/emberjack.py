"""The Emberjack: a coral fox-runner with dark socks and a huge white-tipped tail."""
from boxkit import Clip, Model, cycle, wave
from tack import EXTRA, Fit, dress

FL, FR = ("fleg_l", "fshin_l", (-3.9, 0, -10), 1), ("fleg_r", "fshin_r", (3.9, 0, -10), 1)
HL, HR = ("hleg_l", "hshin_l", (-3.9, 0, 10.5), -1), ("hleg_r", "hshin_r", (3.9, 0, 10.5), -1)


def legs(fl, fr, hl, hr):
    return [(u, l, s, ph, k) for (u, l, s, k), ph in ((FL, fl), (FR, fr), (HL, hl), (HR, hr))]


def emberjack():
    m = Model("mount.emberjack", palette=dict(
        coat="#e2603f", coat_dark="#c04a30", cream="#f6e6c8", sock="#5a1f33", eye="#1c1512", glint="#fff6e4", nose="#2a1a1c",
        ear="#7a2a3a", saddle="#5e2c1a", saddle_dark="#43200f", roll="#e08a2c", roll_dark="#b96a1c", buckle="#ffce4a", lid="#b34229",
        barding="#4b63b8", barding_dark="#36498c", bell="#ffce4a", **EXTRA))
    m.glow = ["shine"]
    m.bone("body", None, 0, 17, 1)
    m.bone("rear", "body", 0, 18, 3)
    m.bone("neck", "body", 0, 19, -10)
    m.bone("head", "neck", 0, 25, -14)
    m.bone("jaw", "head", 0, 23.4, -21)
    m.bone("lids", "head", 0, 30, -21.6, scale=(.001, .001, .001))
    for s, x in ("r", 1), ("l", -1):
        m.bone("ear_" + s, "head", 4.6 * x, 32.5, -14)
        m.bone("fleg_" + s, "body", 3.9 * x, 14, -10)
        m.bone("fshin_" + s, "fleg_" + s, 3.9 * x, 7, -10)
        m.bone("fpaw_" + s, "fshin_" + s, 3.9 * x, 2, -9.6)
        m.bone("hleg_" + s, "rear", 3.9 * x, 14, 10.5)
        m.bone("hshin_" + s, "hleg_" + s, 3.9 * x, 7, 10.5)
        m.bone("hpaw_" + s, "hshin_" + s, 3.9 * x, 2, 10.9)
        m.feet["fshin_" + s], m.feet["hshin_" + s] = ("fpaw_" + s, (3.9 * x, 0, -10)), ("hpaw_" + s, (3.9 * x, 0, 10.5))
    m.bone("tail1", "rear", 0, 20, 12.5)
    m.bone("tail2", "tail1", 0, 20, 19)
    m.bone("tail3", "tail2", 0, 20, 27)
    m.bone("tail4", "tail3", 0, 20, 35)
    m.blink, m.upper, m.drag = "lids", ["neck"], ["tail1", "tail2", "tail3", "tail4"]
    m.socket("saddle", "body", 0, 24.4, 1)
    m.socket("mouth", "jaw", 0, 23, -25)

    # body: two halves that overlap at the waist, stepped at the edges
    m.mid("body", 12.8, -13.5, 13, 8.6, 17, "coat")
    m.mid("body", 21.4, -12.6, 11, 1, 16, "coat")
    m.mid("body", 11.4, -12.8, 11.6, 1.6, 16, "cream")
    m.mid("body", 13.4, -14.4, 8.4, 6.2, 1.2, "cream")
    m.mid("rear", 12.9, 2.6, 12.6, 8.4, 11, "coat")
    m.mid("rear", 21.3, 2.8, 10.6, 1, 10, "coat")
    m.mid("rear", 11.6, 2.8, 11.2, 1.5, 9.6, "cream")
    m.mid("rear", 14, 13.6, 9, 6, 1, "coat_dark")
    # neck, head
    m.mid("neck", 17, -15.6, 9, 9.5, 8, "coat")
    m.mid("neck", 16.4, -16.6, 7, 8, 1.6, "cream")
    m.mid("head", 22.5, -21, 14, 4.2, 11.6, "cream")
    m.mid("head", 26.4, -21.2, 14.4, 6.4, 12, "coat")
    m.mid("head", 32.8, -20.2, 12, .9, 10, "coat")
    m.mid("head", 24, -27.4, 7.4, 3.6, 6.6, "cream")
    m.mid("head", 27.4, -26, 3.4, 1, 5, "coat")
    m.mid("head", 26.2, -28, 3, 2, 1.2, "nose")
    m.mid("jaw", 22.4, -26.4, 6.4, 1.7, 6, "cream")
    m.pair("head", 7, 23.6, -17, .9, 4, 5, "cream")
    m.pair("head", 4, 26.8, -21.6, 2.1, 3.9, .6, "eye")
    for x in (4, -6.1):
        m.box("head", x + .15, 29.3, -21.9, 1, 1.2, .5, "glint")
    m.pair("lids", 3.8, 26.6, -22.1, 2.5, 4.2, .7, "lid")
    m.pair("ear_{}", 2.6, 32.4, -15.4, 4.2, 3.6, 2.8, "coat")
    m.pair("ear_{}", 3, 36, -15.2, 3.4, 2.2, 2.4, "coat")
    m.pair("ear_{}", 3.4, 38.2, -15, 2.5, 2.2, 2, "ear")
    m.pair("ear_{}", 3.7, 33.4, -15.7, 2, 3.4, .6, "ear")
    # legs
    for u, l, z in ("fleg", "fshin", -10), ("hleg", "hshin", 10.5):
        big = u == "hleg"
        if big:
            m.pair(u + "_{}", 1.6, 9.4, z - 3.2, 5.2, 6.6, 6.6, "coat")
        m.pair(u + "_{}", 1.75, 6.2, z - 2.4, 4.5, 9.4, 4.8, "coat")
        m.pair(l + "_{}", 1.9, 4.6, z - 2.2, 4.2, 3.4, 4.4, "coat_dark")
        m.pair(l + "_{}", 1.8, 1.2, z - 2.4, 4.4, 3.8, 4.8, "sock")
        m.pair(l.replace("shin", "paw") + "_{}", 1.6, 0, z - 3.7, 4.8, 2.3, 6.2, "sock")
    # tail: thin at the root, huge past the middle
    tip = lambda x, y, z: "cream" if z > 38.4 + (abs(x) + abs(y - 20)) * .28 else ("coat_dark" if y < 16.6 else "coat")
    m.mid("tail1", 17.6, 11.8, 4.8, 4.8, 8, "coat")
    m.blob("tail2", 0, 20, 23, 4.2, 4.2, 5.4, "coat", cell=1.4, power=3)
    m.blob("tail3", 0, 20, 31, 6, 6, 6.2, tip, cell=1.5, power=3)
    m.blob("tail4", 0, 20, 39.4, 5.4, 5.4, 6.6, tip, cell=1.5, power=2.3)
    # tack, hidden on wild ones
    t = "tack"
    m.mid("body", 22.2, -5.4, 10, 1.4, 13, "saddle", t)
    m.mid("body", 23.4, -6.2, 8, 1.8, 2, "saddle_dark", t)
    m.mid("body", 23.4, 6, 9, 2.4, 1.8, "saddle_dark", t)
    m.pair("body", 6.45, 14.6, -3.4, .8, 8.4, 7.4, "saddle", t)
    m.pair("body", 7.1, 15.2, -1, .9, 2.4, 2.6, "saddle_dark", t)
    m.mid("body", 11.1, -1.2, 13.3, 12, 2.2, "saddle_dark", t)
    m.pair("body", 6.7, 17.6, -1.5, .9, 1.8, 2.8, "buckle", t)
    t = "saddle.plain+trail"
    m.mid("rear", 22, 6.9, 13, 4.2, 4.4, "roll", t)
    m.pair("rear", 6.3, 22.4, 7.3, .6, 3.4, 3.6, "roll_dark", t)
    m.pair("rear", 3, 21.8, 6.7, 1.2, 4.7, 4.8, "saddle_dark", t)
    m.pair("rear", 6.2, 14.8, 5.2, 2.2, 6, 5.4, "roll_dark", t)
    m.pair("rear", 6, 18.6, 4.9, 2.7, 2.6, 6, "saddle", t)
    # worn only when its owner has some: a coat over chest, shoulders, hips and brow, and a collar with a bell
    b = "barding"
    m.mid("body", 14.2, -15.3, 9.6, 5.8, 1.1, "barding", b)
    m.mid("body", 13.2, -15.1, 7, 1.1, .9, "barding_dark", b)
    m.pair("body", 6.4, 14.6, -12.9, .9, 7.4, 8.6, "barding", b)
    m.pair("body", 6.3, 13.4, -12.5, .8, 1.3, 7.8, "barding_dark", b)
    m.pair("rear", 6.2, 15.4, 11.1, .9, 6.2, 2.7, "barding", b)
    m.mid("rear", 22.2, 11.6, 9.4, .7, 2.2, "barding", b)
    m.mid("head", 33.6, -19.6, 4.6, .8, 7.4, "barding", b)
    m.mid("head", 30.4, -21.9, 3.2, 3.6, .8, "barding_dark", b)
    b = "bell"
    m.mid("neck", 19.4, -17.1, 9.9, 1.3, 10, "saddle_dark", b)
    dress(m, Fit(panels=[("body", 6.4, 14.6, -12.9, .9, 7.4, 8.6), ("rear", 6.2, 15.4, 11.1, .9, 6.2, 2.7)], chest=("body", 14.2, -15.3, 9.6, 5.8), brow=("head", 34.4, -19.6, 7.4),
                 flap=("body", 7.25, 14.6, 23, -3.4, 4), cantle=("body", 23.4, 7.8, 9), collar=("neck", 15.9, -18.1), pack=("rear", 22.2, 7.6)))
    breeds(m)
    return m


def breeds(m):
    # Ashbrush: a deep ruff round the neck and a brush of dark hair down the back of it
    g = "breed.1"
    m.mid("neck", 15, -15.2, 12.4, 9.4, 3, "sock", g)
    m.mid("neck", 14.2, -13.9, 10, 1, 3.6, "sock", g)
    m.mid("neck", 24.3, -12.3, 4.6, 2, 5, "sock", g)
    m.mid("body", 22.4, -10.6, 3.4, 1.4, 4, "sock", g)
    # Dunfire: ears half as long again, and stripes over the hips
    g = "breed.2"
    m.pair("ear_{}", 3.2, 40.3, -14.9, 2.8, 3.6, 1.8, "coat", g)
    m.pair("ear_{}", 3.6, 43.8, -14.7, 2, 1.9, 1.4, "ear", g)
    for i, z in enumerate((3.4, 6, 8.6, 11.2)):
        m.pair("rear", 5.95, 16.2 + i * .3, z, .6, 5, 1.2, "coat_dark", g)
    # Frostember: thick cheeks, a tuft between the ears and long fur over the paws
    g = "breed.3"
    m.pair("head", 7.05, 21.6, -18.6, 1.7, 6.6, 6.4, "cream", g)
    m.pair("head", 7.15, 20.2, -17.4, 1.2, 1.6, 4, "cream", g)
    m.mid("head", 33.6, -15.8, 4.6, 1.8, 4, "cream", g)
    m.mid("head", 35.3, -15, 2.4, 1.2, 2.6, "cream", g)
    m.pair("fpaw_{}", 1.3, 1.9, -13.1, 5.4, 1.5, 5.4, "cream", g)
    m.pair("hpaw_{}", 1.3, 1.9, 7.4, 5.4, 1.5, 5.4, "cream", g)


def tail(up, u=0, sway=0, curl=8, lag=.12, bob=0):
    """Tail raised by `up` degrees, a wave running down it."""
    p = {}
    for i in range(4):
        base = up if i == 0 else (curl if i < 3 else -curl)
        p[f"tail{i + 1}"] = (wave(u, bob, -lag * i, base), wave(u, sway, .25 - lag * i), 0)
    return p


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    feet = {"f": -10, "h": 10.5}

    def P(f=0, h=0, spread=0, **pose):
        """Feet stay planted; f and h slide the front and hind pairs, spread staggers left and right."""
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for (u, l, s, k) in (FL, FR, HL, HR):
            off = (f if u[0] == "f" else h) + spread * (1 if u.endswith("r") == (u[0] == "f") else -1)
            m.leg_ik(p, u, l, s, (s[0], 0, s[2] + off), k)
        return {k.replace(".p", "_p"): v for k, v in p.items()}

    ears = lambda x, z=6: dict(ear_r=(x, 0, -z), ear_l=(x, 0, z))
    calm = dict(body_p=(0, -.6, 0), body=(0, 0, 0), rear=(0, 0, 0), neck=(0, 0, 0), head=(0, 0, 0), jaw=(0, 0, 0), **ears(0), **tail(34))
    REST = P(spread=.6, **calm)

    c = add("idle", 3.2, loop=True)
    for i in range(17):
        u = i / 16
        flick = max(0, 1 - abs(u - .62) / .06)
        c.key(round(u * 3.2, 4), "l", P(spread=.6, **dict(calm, body_p=(0, wave(u, .18, 0, -.7, 2), 0), neck=(wave(u, 1.6, .1, 0, 2), 0, 0), head=(wave(u, 1.6, .3, 0, 2), wave(u, 5), 0),
              ear_r=(-26 * flick, 0, -6 - 14 * flick), ear_l=(0, 0, 6), **tail(34, u, sway=13, bob=3))))

    def walk(u):
        return dict(body_p=(0, wave(u, .25, .1, -1.6, 2), 0), body=(wave(u, 1.2, 0, 0, 2), wave(u, 1.5), wave(u, 1.6, .2)), rear=(0, wave(u, -4), 0),
                    neck=(wave(u, 3, .2, -3, 2), 0, 0), head=(wave(u, -3, .15, 3, 2), 0, 0), **ears(4), **tail(28, u, sway=11, bob=4))
    out.append(cycle(m, "walk", .8, walk, legs(.25, .75, 0, .5), stride=1.05, stance=.55, lift=2.4, over=1))

    def trot(u):
        return dict(body_p=(0, wave(u, .7, .05, -1.6, 2), 0), body=(-1, 0, wave(u, 1.4)), rear=(wave(u, 2, 0, 0, 2), wave(u, -3), 0),
                    neck=(-4, 0, 0), head=(wave(u, 2.5, .2, 5, 2), 0, 0), **ears(-6), **tail(22, u, sway=8, bob=5))
    out.append(cycle(m, "trot", .5, trot, legs(0, .5, .5, 0), stride=2.2, stance=.25, lift=4, over=2))

    # Gallop: hind pair, then front pair, then all four gathered in the air. The waist folds and opens.
    def gallop(lean, stretch, tail_up, ear):
        def pose(u):
            fold = wave(u, 1, .30)
            return dict(body_p=(0, wave(u, 1.2, .02, -1.9), 0), body=(wave(u, 5, .45, lean), 0, wave(u, 1)), rear=(fold * stretch, 0, 0),
                        neck=(wave(u, 7, .95, -10), 0, 0), head=(wave(u, -8, .92, 12 - lean), 0, 0), **ears(ear), **tail(tail_up, u, sway=4, curl=4, bob=9, lag=.16))
        return pose
    out.append(cycle(m, "run", .36, gallop(0, 9, 12, -34), legs(.52, .64, 0, .12), stride=4.68, stance=.12, lift=5.5, over=6, toe=75))
    out.append(cycle(m, "charge", .3, gallop(-5, 11, 4, -62), legs(.52, .6, 0, .08), stride=5.4, stance=.1, lift=6, over=7, toe=80))
    out[-1].event(.15, "flame")
    for t in 0, .1, .2:
        out[-1].event(t, "flame")

    c = add("charge_windup", .35, active=.35, recover=.35).key(0, _pose=REST)
    c.key(.24, "o", P(f=-3, h=-1, body_p=(0, -3.4, 2.6), body=(-9, 0, 0), rear=(6, 0, 0), neck=(-14, 0, 0), head=(20, 0, 0), jaw=(-10, 0, 0), **ears(-60), **tail(62))).key(.35, "s", body_p=(0, -3.7, 3)).event(.04, "growl")
    c = add("charge_hit", .3, mask="upper").key(0, _pose=P(f=1, h=0, body_p=(0, -1, -1), body=(-6, 0, 0), rear=(-6, 0, 0), neck=(-24, 0, 0), head=(-6, 0, 0), **ears(-60), **tail(14)))
    c.key(.1, "o", neck=(24, 0, 0), head=(12, 0, 0), body=(5, 0, 0)).key(.3, "s", neck=(-8, 0, 0), head=(10, 0, 0), body=(0, 0, 0)).event(.02, "hit")
    air = lambda **k: dict(ears(-30), **k)
    c = add("jump", .5).key(0, _pose=P(f=0, h=-2, body_p=(0, -3, 1), body=(4, 0, 0), rear=(-2, 0, 0), neck=(-6, 0, 0), head=(6, 0, 0), **ears(-20), **tail(16)))
    leap = dict(body_p=(0, 1, 0), body=(17, 0, 0), rear=(8, 0, 0), neck=(-4, 0, 0), head=(-8, 0, 0), fleg_r=(58, 0, 0), fshin_r=(-84, 0, 0), fleg_l=(48, 0, 0), fshin_l=(-76, 0, 0),
                hleg_r=(-52, 0, 0), hshin_r=(10, 0, 0), hleg_l=(-44, 0, 0), hshin_l=(12, 0, 0))
    c.key(.05, "o", body_p=(0, .4, 0)).key(.12, "o", leap, **tail(-8)).key(.5, "s", body=(4, 0, 0), rear=(0, 0, 0), fleg_r=(66, 0, 0), fshin_r=(-60, 0, 0), fleg_l=(56, 0, 0), fshin_l=(-56, 0, 0), hleg_r=(-40, 0, 0), hshin_r=(30, 0, 0), hleg_l=(-32, 0, 0), hshin_l=(30, 0, 0), **tail(8)).event(0, "jump")
    c = add("fall", .6, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * .6, 4), "l", dict(body=(wave(u, 1.5, 0, -7), 0, 0), rear=(-6, 0, 0), neck=(6, 0, 0), head=(4, 0, 0), fleg_r=(wave(u, 6, 0, 40), 0, 4), fshin_r=(-28, 0, 0), fleg_l=(wave(u, 6, .4, 32), 0, -4), fshin_l=(-24, 0, 0),
              hleg_r=(wave(u, 6, .2, 14), 0, 4), hshin_r=(26, 0, 0), hleg_l=(wave(u, 6, .7, 22), 0, -4), hshin_l=(26, 0, 0), **ears(-14), **tail(48, u, sway=5, bob=6)))
    c = add("land", .34).key(0, _pose=P(f=-2, body_p=(0, -.6, 0), body=(-8, 0, 0), rear=(0, 0, 0), neck=(4, 0, 0), head=(4, 0, 0), **ears(0), **tail(44)))
    c.key(.09, "o", P(f=-1, h=-1, body_p=(0, -4.4, 0), body=(-3, 0, 0), rear=(4, 0, 0), neck=(-20, 0, 0), head=(14, 0, 0), **ears(-24), **tail(16))).key(.34, "s", REST).event(0, "land")
    c = add("skid", .5).key(0, _pose=P(f=-4, h=-3, body_p=(0, -1.4, 1), body=(4, 0, 0), rear=(-6, 0, 0), neck=(6, 0, 0), head=(-6, 0, 0), **ears(10), **tail(20)))
    c.key(.1, "o", P(f=-6, h=-6, body_p=(0, -3, 3.4), body=(10, 0, 0), rear=(-14, 0, 0), neck=(-4, 0, 0), head=(-10, 0, 0), **ears(24), **tail(50))).key(.3, "s", body_p=(0, -2.8, 3)).key(.5, "s", REST).event(0, "skid")
    c = add("bite", .75, mask="auto", active=.4, recover=.52).key(0, _pose=REST)
    c.key(.3, "o", P(f=-1, h=0, body_p=(0, -2.4, 3), body=(-5, 0, 0), rear=(4, 0, 0), neck=(26, 0, 0), head=(-14, 0, 0), jaw=(-20, 0, 0), **ears(-50), **tail(50))).key(.4, "s", body_p=(0, -2.6, 3.3))
    c.key(.46, "i", P(f=-2, h=1, body_p=(0, -1.6, -4), body=(-4, 0, 0), rear=(-4, 0, 0), neck=(-36, 0, 0), head=(26, 0, 0), jaw=(-34, 0, 0), **ears(-50), **tail(20))).key(.52, "i", jaw=(0, 0, 0), head=(22, 0, 8)).key(.75, "s", REST).event(.05, "growl").event(.48, "hit")
    c = add("hurt", .4, mask="auto").key(0, _pose=REST).key(.08, "o", P(spread=.6, body_p=(0, -1.4, 2), body=(5, 0, 5), rear=(0, 8, 0), neck=(10, 14, 0), head=(-10, 10, 10), jaw=(-16, 0, 0), **ears(-50, 20), **tail(10)), lids_s=(1, 1, 1)).key(.24, "s", lids_s=(1, 1, 1)).key(.4, "s", REST, lids_s=(.001, .001, .001)).event(0, "hurt")
    # Never dies: lies down to recover, then slips away.
    lie = dict(body_p=(0, -10.6, 0), body=(0, 0, 0), rear=(0, 0, 0), neck=(-18, 0, 0), head=(12, 0, 4), fleg_r=(84, 0, 0), fshin_r=(4, 0, 0), fleg_l=(84, 0, 0), fshin_l=(4, 0, 0), hleg_r=(84, 0, 8), hshin_r=(3, 0, 0), hleg_l=(84, 0, -8), hshin_l=(3, 0, 0),
               jaw=(0, 0, 0), **ears(-40, 18), tail1=(-8, 24, 0), tail2=(0, 30, 0), tail3=(0, 30, 0), tail4=(0, 26, 0))
    c = add("lie_down", .8).key(0, _pose=REST).key(.4, "s", P(f=-3, h=-3, body_p=(0, -6, 0), body=(-4, 0, 0), rear=(0, 0, 0), neck=(-14, 0, 0), head=(10, 0, 0), jaw=(0, 0, 0), **ears(-20), **tail(10))).key(.8, "s", lie)
    c = add("rest", 3.0, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * 3, 4), "l", dict(lie, neck=(wave(u, 1.6, 0, -18), 0, 0)), lids_s=(1, 1, 1))
    sit = P(h=-7, body_p=(0, -1.6, 2), body=(26, 0, 0), rear=(16, 0, 0), neck=(-14, 0, 0), head=(-12, 0, 0), jaw=(0, 0, 0), **ears(4), tail1=(-34, 20, 0), tail2=(2, 26, 0), tail3=(4, 26, 0), tail4=(0, 20, 0))
    c = add("sit", 2.6, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * 2.6, 4), "l", dict(sit, head=(-12 + wave(u, 1.4), wave(u, 14), wave(u, 5)), tail4=(0, 20 + wave(u, 16, 0, 0, 2), 0)))
    c = add("eat", 1.2, loop=True)
    for i in range(13):
        u = i / 12
        c.key(round(u * 1.2, 4), "l", P(f=-3, body_p=(0, -3.4, 0), body=(-11, 0, 0), rear=(8, 0, 0), neck=(wave(u, 3, 0, -52), 0, 0), head=(wave(u, 4, .1, 26, 2), 0, 0), jaw=(-9 + wave(u, 9, 0, 0, 3), 0, 0), **ears(-4), **tail(44, u, sway=14)))
    c.event(.2, "chew").event(.6, "chew").event(1.0, "chew")
    c = add("alert", .5).key(0, _pose=REST).key(.12, "o", P(spread=.6, body_p=(0, -.1, 1), body=(3, 0, 0), rear=(0, 0, 0), neck=(16, 0, 0), head=(-10, 0, 0), jaw=(0, 0, 0), **ears(16, 0), **tail(56))).key(.5, "s", neck=(12, 0, 0), head=(-10, 0, 10)).event(0, "chirp")
    c = add("happy", 1.0).key(0, _pose=REST)
    for t, y, s, e in (.15, -3.4, 0, "s"), (.32, 5, 1, "o"), (.5, -3, 0, "i"), (.67, 4, -1, "o"), (.84, -2.4, 0, "i"):
        if y < 0:
            c.key(t, e, P(body_p=(0, y, 0), body=(0, 0, 0), rear=(0, 0, 0), neck=(-4, 0, 0), head=(4, 0, 0), jaw=(-14, 0, 0), **ears(-12), tail1=(50, 30 * (1 if t < .4 else -1), 0), tail2=(8, 10, 0)))
        else:
            c.key(t, e, dict(body_p=(0, y, 0), body=(8, 8 * s, 6 * s), rear=(-8, -10 * s, 0), neck=(12, 0, 0), head=(-6, 0, 10 * s), fleg_r=(44, 0, 0), fshin_r=(-70, 0, 0), fleg_l=(36, 0, 0), fshin_l=(-70, 0, 0), hleg_r=(-10, 0, 0), hshin_r=(40, 0, 0), hleg_l=(-10, 0, 0), hshin_l=(40, 0, 0), tail1=(50, -34 * s, 0)))
    c.key(1.0, "s", REST).event(.15, "chirp").event(.5, "step").event(.84, "step")
    for c in out:
        c.raise_tail()
    return out


MODELS = [(emberjack, clips)]
