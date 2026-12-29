"""The Pondback: a giant pond turtle with a domed green shell, spotted flippers and room for two."""
from tack import EXTRA, Fit, dress
from boxkit import Clip, Model, cycle, wave

FL, FR = ("fleg_l", "fshin_l", (-15, 0, -13), 1), ("fleg_r", "fshin_r", (15, 0, -13), 1)
HL, HR = ("hleg_l", "hshin_l", (-14, 0, 14), -1), ("hleg_r", "hshin_r", (14, 0, 14), -1)
PLATES = ["plate_c", "plate_l", "plate_r", "plate_ll", "plate_rr"]
GONE, HERE = (.001, .001, .001), (1, 1, 1)


def legs(fl, fr, hl, hr):
    return [(u, l, s, ph, k) for (u, l, s, k), ph in ((FL, fl), (FR, fr), (HL, hl), (HR, hr))]


def scute(x, y, z):
    """Broad plates with dark seams, paler towards the top."""
    row = int((z + 60) // 9)
    a, b = (x + 60 + (4.5 if row % 2 else 0)) % 9, (z + 60) % 9
    if a < 1.6 or b < 1.6:
        return "shell_dark"
    pick = (int((x + 60 + (4.5 if row % 2 else 0)) // 9) * 7 + row * 5) % 4
    return "shell_light" if y > 23 and pick else ("shell_mid" if pick < 2 else "shell")


def breeds(m):
    # Reefback: knobs and branches of coral along the shell
    g = "breed.1"
    for x, y, z, h in ((9.4, 23, -4, 4.4), (12.4, 19.6, 3, 3.6), (9.6, 23, 9, 3.4), (13.2, 18.6, -9, 3)):
        for k in (1, -1):
            m.mid("body", y, z * (1 if k > 0 else .8), 1.9, h, 1.9, "growth", g, x=x * k)
            m.mid("body", y + h * .45, z * (1 if k > 0 else .8) + .3, 4.4, 1.3, 1.3, "growth", g, x=x * k)
            m.mid("body", y + h, z * (1 if k > 0 else .8) + .2, 1.4, 1, 1.4, "bloom", g, x=x * k)
    # Mossback: cushions of moss with small flowers in them, and a sapling
    g = "breed.2"
    for x, y, z, w, d in ((10.6, 21.6, -7, 6, 6.4), (-11, 21.4, 2, 6, 7), (11.4, 20.6, 7, 6.4, 6), (-9.6, 21.8, -9, 5, 5), (-9, 21.6, 12, 6, 5)):
        m.mid("body", y, z, w, 2.6, d, "growth", g, x=x)
        m.mid("body", y + 2.6, z + d * .3, 1.2, 1.1, 1.2, "bloom", g, x=x + w * .2)
        m.mid("body", y + 2.6, z + d * .7, 1.2, .8, 1.2, "bloom", g, x=x - w * .25)
    m.box("body", 11.2, 23, 8.4, 1, 6, 1, "rim_dark", g)
    m.blob("body", 11.7, 30.2, 8.9, 2.6, 2.2, 2.6, "growth", cell=1.3, group=g)
    # Moonshell: a crest of pale crystal down each side of the saddle
    g = "breed.3"
    for i, z in enumerate((-12, -7, -2, 3, 8, 13)):
        h = 3.4 + 1.6 * (i % 2)
        m.pair("body", 8.7, 22, z, 2.2, h, 2.2, "growth", g)
        m.pair("body", 9.2, 22 + h, z + .4, 1.3, 1.5, 1.3, "bloom", g)


def pondback():
    m = Model("mount.pondback", palette=dict(
        shell="#3a8a45", shell_mid="#4a9f4c", shell_light="#6dc053", shell_dark="#1f5a37", rim="#dcc487", rim_dark="#bda264", belly="#cdb478",
        skin="#86c79a", skin_dark="#5fa67a", spot="#4c8f68", eye="#14171a", glint="#fff6e4", mouth="#4f9270", lid="#6fb488",
        saddle="#5e2c1a", saddle_dark="#43200f", roll="#d98a2b", roll_dark="#b06a1a", buckle="#ffce4a", barding="#4b63b8", barding_dark="#36498c", bell="#ffce4a", growth="#7fae4a", bloom="#ffe9a8", **EXTRA, plate="#4fc792", plate_edge="#d8fff6"))
    m.glow = ["plate", "plate_edge", "shine"]
    m.bone("body", None, 0, 14, 0)
    m.bone("neck", "body", 0, 13, -17)
    m.bone("head", "neck", 0, 14, -24)
    m.bone("jaw", "head", 0, 11.4, -27)
    m.bone("lids", "head", 0, 16, -30, scale=GONE)
    for s, x in ("r", 1), ("l", -1):
        for u, l, p, z, wx in ("fleg_", "fshin_", "fpaw_", -13, 15), ("hleg_", "hshin_", "hpaw_", 14, 14):
            m.bone(u + s, "body", wx * x, 12, z)
            m.bone(l + s, u + s, wx * x, 6.5, z)
            m.bone(p + s, l + s, wx * x, 2, z)
            m.feet[l + s] = (p + s, (wx * x, 0, z))
    m.bone("tail1", "body", 0, 10, 21)
    for i, name in enumerate(PLATES):
        m.bone(name, "body", 0, 2, 0, scale=GONE)
    m.blink, m.upper, m.drag = "lids", ["neck"], ["tail1"]
    m.socket("saddle", "body", 0, 27.6, -7)
    m.socket("saddle2", "body", 0, 27.6, 10)
    m.socket("mouth", "jaw", 0, 11, -35)

    # shell: a stepped dome over a sandy rim
    m.blob("body", 0, 11, 1, 18.5, 15.4, 21.5, scute, cell=2.15, power=2.25, clip=lambda x, y, z: y > 11)
    m.blob("body", 0, 9.4, 1, 20, 1.7, 23, lambda x, y, z: "rim" if int((x + z + 80) // 5) % 3 else "rim_dark", cell=2.4, power=2.6, clip=lambda x, y, z: True)
    m.mid("body", 5.4, -16, 27, 2.8, 33, "belly")
    m.mid("body", 6, -18, 18, 4, 37, "belly")
    # neck and head
    m.mid("neck", 9.6, -26, 8, 7.4, 11, "skin")
    m.mid("neck", 9, -25, 6, .8, 9, "skin_dark")
    m.mid("head", 11.6, -35, 13.6, 9.2, 13, "skin")
    m.mid("head", 20.8, -34, 11.4, .9, 11, "skin")
    m.mid("head", 12.4, -36, 10.6, 4, 1.2, "skin")
    m.mid("head", 12, -35.4, 11, .7, 3, "mouth")
    m.mid("jaw", 9.4, -34.6, 11.4, 2.1, 10.6, "skin_dark")
    m.pair("head", 6.45, 14.6, -33.4, .7, 4.4, 2.4, "eye")
    m.pair("head", 4, 14.6, -35.4, 2.9, 4.4, 1.6, "eye")
    for x in (4.3, -5.6):
        m.box("head", x, 17.4, -35.7, 1.3, 1.2, .5, "glint")
    m.pair("lids", 3.8, 14.4, -35.9, 3.6, 4.8, 5, "lid")
    m.pair("head", 1.6, 14.6, -36.3, .8, .8, .5, "spot")
    for x, z, w, d in ((-4, -31, 2.4, 2.4), (1.4, -29, 3, 2), (3, -33, 1.6, 1.6), (-1.6, -27, 2, 2)):
        m.box("head", x, 21.3, z, w, .6, d, "spot")
    m.pair("head", 6.6, 13, -28, .5, 2.4, 2.4, "spot")
    m.pair("head", 6.6, 17, -26, .5, 1.8, 1.6, "spot")
    # flippers: thick on land, and long paddles once the swimming clips stretch them
    for u, l, p, z, x, w in ("fleg", "fshin", "fpaw", -13, 15, 8), ("hleg", "hshin", "hpaw", 14, 14, 7):
        h, o = w / 2, x
        m.pair(u + "_{}", o - h + .4, 5.6, z - h + .4, w - .8, 7, w - .8, "skin_dark")
        m.pair(l + "_{}", o - h + .2, 1.8, z - h + .2, w - .4, 5.2, w - .4, "skin")
        m.pair(p + "_{}", o - h - .3, 0, z - h - 1.6, w + .6, 2.4, w + 2, "skin")
        m.pair(l + "_{}", o + h - .5, 3, z - 1.6, .6, 2, 2, "spot")
        m.pair(l + "_{}", o - 1, 4.4, z - h - .1, 2, 1.6, .6, "spot")
        m.pair(p + "_{}", o + h, 1, z - 3, .7, .9, 1.8, "spot")
        m.pair(p + "_{}", o - 2.6, 2.1, z - h - .8, 1.8, .6, 1.8, "spot")
    m.mid("tail1", 8.6, 21, 4, 3, 5, "skin_dark")
    m.mid("tail1", 9, 26, 2.4, 2, 3, "skin")
    # two saddles, hidden on wild ones
    t = "tack"
    m.mid("body", 25.2, -13.6, 13, 1.6, 33, "saddle", t)
    for z in (-13, 4):
        m.mid("body", 26.8, z, 10.6, 1, 12.4, "saddle_dark", t)
        m.mid("body", 26.8, z + 11, 12, 6, 2.2, "roll", t)
        m.mid("body", 32.8, z + 11.3, 9, .8, 1.6, "roll_dark", t)
        m.mid("body", 27, z - .6, 7, 3, 1.8, "roll_dark", t)
    for z in (-9, 12):
        for x, y, w in ((6.4, 22.8, 5), (11.4, 18.8, 4), (15.4, 12.4, 3)):
            m.pair("body", x, y, z, w, 4 if y > 13 else 6.4, 1.6, "saddle_dark", t)
        m.pair("body", 18.2, 13.8, z - .3, .8, 2, 2.2, "buckle", t)
    # worn only when its owner has some: cloths over the rim and a cap, and a collar with a bell
    b = "barding"
    for z in (-11, 3):
        m.pair("body", 20.1, 6.2, z, 1, 6, 10, "barding", b)
        m.pair("body", 19.9, 5, z - .3, 1.5, 1.3, 10.6, "barding_dark", b)
        m.pair("body", 16.4, 12.1, z + .4, 5, 1, 9.2, "barding", b)
    m.mid("head", 21.75, -32.5, 7.4, 1, 8.6, "barding", b)
    m.mid("head", 21.6, -34.4, 8.2, 1.5, 1.7, "barding_dark", b)
    b = "bell"
    m.mid("neck", 8.5, -21.6, 9.2, 9, 1.7, "saddle_dark", b)
    dress(m, Fit(panels=[("body", 20.1, 6.2, -11, 1, 6, 10), ("body", 20.1, 6.2, 3, 1, 6, 10)], chest=("body", 7.2, -19.2, 17, 4), brow=("head", 22.75, -32.5, 8.6),
                 flap=("body", 21, 12.4, 15.6, -9.6, -5.6), cantle=("body", 26.9, 17.2, 11), collar=("neck", 4.7, -21.4), pack=("body", 24.4, 18.6)))
    m.mid("body", 7.2, -19.2, 17, 4, .9, "barding", "barding")
    breeds(m)
    # the Shell Wall: glowing scutes that spring up in an arc ahead. Each hangs from the middle and swings out from there.
    for name, sway in zip(PLATES, (0, 0, 0, 0, 0)):
        for x, y, w, h in ((-8, 3, 16, 24), (-6, 1, 12, 2), (-6, 27, 12, 2)):
            m.box(name, x, y, -45, w, h, 1.4, "plate")
        for x, y, w, h in ((-9, 4, 1.2, 22), (7.8, 4, 1.2, 22), (-5, 28.6, 10, 1.2), (-5.4, 14, 10.8, 1.6)):
            m.box(name, x, y, -45.6, w, h, 1.6, "plate_edge")
    return m


SIDE = {"r": 1, "l": -1}


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def P(f=0, h=0, spread=0, **pose):
        """Feet stay planted; f and h slide the front and hind pairs."""
        p = {k[:-2] + ".p" if k.endswith("_p") else k: v for k, v in pose.items()}
        for (u, l, s, k) in (FL, FR, HL, HR):
            off = (f if u[0] == "f" else h) + spread * (1 if u.endswith("r") == (u[0] == "f") else -1)
            m.leg_ik(p, u, l, s, (s[0], 0, s[2] + off), k)
        return {k[:-2] + "_p" if k.endswith(".p") else k: v for k, v in p.items()}

    calm = dict(body_p=(0, -3, 0), body=(0, 0, 0), neck=(0, 0, 0), neck_p=(0, 0, 0), head=(0, 0, 0), jaw=(0, 0, 0), tail1=(0, 0, 0))
    REST = P(spread=.8, **calm)

    c = add("idle", 3.6, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 3.6, 4), "l", P(spread=.8, **dict(calm, body_p=(0, wave(u, .25, 0, -3, 2), 0), neck=(wave(u, 3, .1), wave(u, 6), 0), neck_p=(0, 0, wave(u, .5, .3)), head=(wave(u, 2, .3, 0, 2), wave(u, 7, .1), 0), tail1=(0, wave(u, 12, 0, 0, 3), 0))))

    def gait(roll, bob, reach, nod):
        def pose(u):
            return dict(body_p=(0, wave(u, bob, .05, -3.2, 2), 0), body=(wave(u, 1.2, .1, 0, 2), 0, wave(u, roll, .1)), neck=(wave(u, nod, .2, 2, 2), wave(u, -roll), 0), neck_p=(0, 0, wave(u, .5, 0, -reach, 2)),
                        head=(wave(u, -nod, .15, -2, 2), 0, wave(u, -roll, .1)), jaw=(0, 0, 0), tail1=(0, wave(u, 16), 0))
        return pose
    out.append(cycle(m, "walk", .9, gait(2.6, .25, .4, 2), legs(.25, .75, 0, .5), stride=.85, stance=.58, lift=2.2, over=.5, toe=25))
    out.append(cycle(m, "trot", .56, gait(3, .5, 1, 3), legs(0, .5, .5, 0), stride=1.7, stance=.32, lift=3, over=1, toe=35))
    out.append(cycle(m, "run", .36, gait(3.4, .9, 2.4, 4), legs(0, .5, .5, 0), stride=2.5, stance=.2, lift=3.6, over=2, toe=45))

    # ---- in the water: the flippers reach out as paddles ----
    def paddles(front, back, stretch=1.55):
        """front and back give (rise, sweep, feather) in degrees for one side: up is +, forward is +."""
        p = {}
        for s, x in SIDE.items():
            for u, l, w, f in ("fleg_", "fshin_", "fpaw_", front), ("hleg_", "hshin_", "hpaw_", back):
                rise, sweep, feather = f(s) if callable(f) else f
                p[u + s] = (feather, x * sweep, x * (90 + rise))
                p[l + s], p[w + s] = (0, 0, 0), (0, 0, 0)
                p[u + s + "_s"] = (1, stretch if u[0] == "f" else 1.25, 1)
        return p

    def swim(rise, sweep, lean, reach, sink=0):
        def pose(u):
            stroke = lambda s: (wave(u, rise, .25, -8), wave(u, sweep, 0, 4), wave(u, 30, .25))
            kick = lambda s: (wave(u, rise * .5, .75, -8), wave(u, sweep * .55, .5, -28), wave(u, 18, .75))
            return dict(body_p=(0, wave(u, .5, .4, sink), 0), body=(wave(u, 2, .3, lean), 0, 0), neck=(wave(u, 3, .6, -lean * .5), 0, 0), neck_p=(0, 0, wave(u, .9, .1, -reach)),
                        head=(wave(u, -3, .55, -lean * .3), 0, 0), jaw=(0, 0, 0), tail1=(0, wave(u, 14), 0), **paddles(stroke, kick))
        return pose
    for name, length, args in ("tread", 2.6, (9, 12, 0, 0)), ("swim", 1.05, (16, 42, 2, 2.4)), ("swim_fast", .7, (20, 50, 0, 3.4)), ("dive", .8, (24, 46, 0, 3.6)), ("drift", 2.4, (12, 9, 0, 1)):
        c = add(name, length, loop=True)
        for i in range(17):
            c.key(round(i / 16 * length, 4), "l", swim(*args)(i / 16))
        if name != "drift":
            c.event(round(length * .3, 3), "stroke")

    dry = {u + s + "_s": HERE for u in ("fleg_", "hleg_") for s in SIDE}
    air = lambda f, h, **k: dict(paddles((f, 20, 0), (h, -20, 0), 1.2), **k)
    c = add("jump", .5).key(0, _pose=P(body_p=(0, -2.2, 0), body=(0, 0, 0), neck=(-6, 0, 0), neck_p=(0, 0, 1), head=(6, 0, 0), jaw=(0, 0, 0)), **dry)
    c.key(.12, "o", air(-38, -44, body_p=(0, 1, 0), body=(12, 0, 0), neck=(10, 0, 0), neck_p=(0, 0, -2), head=(-14, 0, 0), jaw=(-10, 0, 0))).key(.5, "s", air(-10, -24, body=(3, 0, 0))).event(0, "jump")
    c = add("fall", .5, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * .5, 4), "l", air(wave(u, 26, 0, 10), wave(u, 20, .4, 0), body=(-6, 0, wave(u, 2)), neck=(12, 0, 0), neck_p=(0, 0, -2), head=(-4, 0, 0), jaw=(-12, 0, 0), tail1=(20, 0, 0)))
    c = add("land", .4).key(0, _pose=P(**dict(calm, body_p=(0, -2, 0), body=(-4, 0, 0))), **dry)
    c.key(.09, "o", P(**dict(calm, body_p=(0, -7, 0), neck=(-14, 0, 0), neck_p=(0, 0, 4), head=(8, 0, 0)))).key(.24, "o", P(**dict(calm, body_p=(0, -2, 0)))).key(.4, "s", REST).event(0, "land")
    c = add("skid", .5).key(0, _pose=P(f=-2, h=-2, **dict(calm, body_p=(0, -4, 1), body=(4, 0, 0)))).key(.12, "o", P(f=-4, h=-4, **dict(calm, body_p=(0, -4.6, 1), body=(7, 0, 0), neck_p=(0, 0, 3)))).key(.5, "s", REST).event(0, "skid")

    # ---- Shell Wall: the head goes in, the front dips, and five scutes spring up in an arc ----
    low = dict(body_p=(0, -5.4, 1.4), body=(-7, 0, 0), neck=(0, 0, 0), neck_p=(0, -1, 10), head=(0, 0, 0), jaw=(0, 0, 0), tail1=(-10, 0, 0))
    turn = dict(plate_c=(7, 0, 0), plate_l=(7, 23, 0), plate_r=(7, -23, 0), plate_ll=(7, 46, 0), plate_rr=(7, -46, 0))
    shut = {p + "_s": GONE for p in PLATES}
    c = add("shell_up", .3, active=.12, recover=.2).key(0, _pose=P(**dict(calm, **turn)), **shut)
    c.key(.05, "o", P(**dict(calm, body_p=(0, -1.6, 0), body=(5, 0, 0)))).key(.12, "i", P(**low), plate_c_s=HERE, plate_l_s=(.7, .7, .7), plate_r_s=(.7, .7, .7))
    c.key(.17, "o", plate_c_s=HERE, plate_l_s=HERE, plate_r_s=HERE, plate_ll_s=(.7, .7, .7), plate_rr_s=(.7, .7, .7)).key(.3, "o", plate_ll_s=HERE, plate_rr_s=HERE).event(.12, "hit")
    c = add("shell", 1.6, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * 1.6, 4), "l", P(**dict(low, **turn, body_p=(0, wave(u, .25, 0, -5.4), 1.4))), **{p + "_s": (wave(u, .025, .12 * k, 1),) * 3 for k, p in enumerate(PLATES)})
    c = add("shell_swim", 1.6, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * 1.6, 4), "l", dict(low, body_p=(0, wave(u, .4, 0, -.4), 0), body=(-3, 0, 0), **turn, **paddles((wave(u, 8, 0, -20), 34, 0), (wave(u, 8, .5, -20), -30, 0), 1.3)), **{p + "_s": (wave(u, .025, .12 * k, 1),) * 3 for k, p in enumerate(PLATES)})
    c = add("shell_block", .24, mask="upper").key(0, _pose=dict(neck_p=(0, -1, 10))).key(.05, "o", neck_p=(0, -1, 13)).key(.24, "s", neck_p=(0, -1, 10)).event(0, "hit")

    c = add("bite", .8, mask="auto", active=.42, recover=.54).key(0, _pose=REST)
    c.key(.34, "o", P(**dict(calm, body_p=(0, -3.4, 1.4), body=(2, 0, 0), neck=(8, 0, 0), neck_p=(0, 0, 6), head=(6, 0, 0), jaw=(-22, 0, 0))))
    c.key(.46, "i", P(**dict(calm, body_p=(0, -3.4, -1.6), body=(-4, 0, 0), neck=(-4, 0, 0), neck_p=(0, 0, -6), head=(-4, 0, 0), jaw=(-30, 0, 0)))).key(.54, "i", jaw=(0, 0, 0)).key(.8, "s", REST).event(.05, "growl").event(.5, "hit")
    c = add("hurt", .4, mask="auto").key(0, _pose=REST).key(.08, "o", P(**dict(calm, body_p=(0, -4.6, 1), body=(3, 0, 4), neck_p=(0, 0, 9), jaw=(-14, 0, 0))), lids_s=HERE).key(.26, "s", lids_s=HERE).key(.4, "s", REST, lids_s=GONE).event(0, "hurt")
    lie = dict(paddles((-26, 22, 0), (-26, -22, 0), 1), body_p=(0, -5.6, 0), body=(0, 0, 0), neck=(0, 0, 0), neck_p=(0, -2, 9), head=(0, 0, 0), jaw=(0, 0, 0), tail1=(0, 20, 0))
    c = add("lie_down", .8).key(0, _pose=REST, **dry).key(.8, "s", lie)
    c = add("rest", 3.4, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * 3.4, 4), "l", dict(lie, body_p=(0, wave(u, .25, 0, -5.4), 0)), lids_s=HERE)
    c = add("sit", 3.0, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * 3, 4), "l", dict(lie, neck=(wave(u, 3, 0, 8), wave(u, 20), 0), neck_p=(0, 0, 0), head=(-6, wave(u, 10, .1), 0)))
    c = add("eat", 1.4, loop=True)
    for i in range(13):
        u = i / 12
        c.key(round(u * 1.4, 4), "l", P(**dict(calm, body_p=(0, -4, 0), body=(-3, 0, 0), neck=(wave(u, 3, 0, -20), 0, 0), neck_p=(0, 0, -1.6), head=(wave(u, 3, .1, 6, 2), 0, 0), jaw=(-9 + wave(u, 9, 0, 0, 3), 0, 0))))
    c.event(.23, "chew").event(.7, "chew").event(1.17, "chew")
    c = add("alert", .5).key(0, _pose=REST).key(.14, "o", P(spread=.8, **dict(calm, body_p=(0, -2, 0), body=(3, 0, 0), neck=(18, 0, 0), neck_p=(0, 0, -2.4), head=(-14, 0, 0)))).key(.5, "s", neck=(14, 0, 0), head=(-10, 0, 9)).event(0, "chirp")
    c = add("happy", 1.2).key(0, _pose=REST)
    for t, s in (.15, 1), (.4, -1), (.65, 1), (.9, -1):
        c.key(t, "s", P(**dict(calm, body_p=(0, -2.2, 0), body=(0, 0, 6 * s), neck=(14, -8 * s, 0), neck_p=(0, 0, -2), head=(-6, 0, -12 * s), jaw=(-12, 0, 0), tail1=(10, 34 * s, 0))))
    c.key(1.2, "s", REST).event(.15, "chirp").event(.65, "chirp")
    for c in out:
        c.raise_tail()
    return out


MODELS = [(pondback, clips)]
