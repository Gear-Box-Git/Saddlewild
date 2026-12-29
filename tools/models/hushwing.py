"""The Hushwing: a great blue owl with a cream face and cream bars on its wings. It carries its rider between them."""
from boxkit import Clip, Model, cycle, wave
from tack import EXTRA, Fit, dress

LL, LR = ("leg_l", "shin_l", (-4, 0, 1), 1), ("leg_r", "shin_r", (4, 0, 1), 1)
FOLD = (90, -90, 0)          # a wing laid back along the body, its leading edge up


def hushwing():
    m = Model("mount.hushwing", palette=dict(
        coat="#3d55b8", coat_dark="#2a3a8c", tip="#232a6e", cream="#f4e6c6", belly="#d9cfb8", bar="#efdcae", eye="#17131c", glint="#fff6e4", iris="#ffce4a",
        beak="#f2982c", beak_dark="#c8741c", claw="#e0a040", nail="#3a2a22", saddle="#5e2c1a", saddle_dark="#43200f", roll="#e08a2c", roll_dark="#b96a1c", buckle="#ffce4a", lid="#33489f",
        barding="#8f3f4e", barding_dark="#6a2c3a", bell="#ffce4a", **EXTRA))
    m.glow = ["shine"]
    m.bone("body", None, 0, 16, 1)
    m.bone("neck", "body", 0, 20, -7)
    m.bone("head", "neck", 0, 23, -9)
    m.bone("jaw", "head", 0, 24, -16.4)
    m.bone("lids", "head", 0, 30.6, -16.6, scale=(.001, .001, .001))
    m.bone("tail1", "body", 0, 17, 11)
    m.bone("tail2", "tail1", 0, 17, 18)
    for s, x in ("r", 1), ("l", -1):
        m.bone("ear_" + s, "head", 5.4 * x, 34, -10)
        m.bone("wing1_" + s, "body", 6.6 * x, 19.4, -4)
        m.bone("wing2_" + s, "wing1_" + s, 17 * x, 19.4, -4)
        m.bone("wing3_" + s, "wing2_" + s, 29 * x, 19.4, -4)
        m.bone("leg_" + s, "body", 4 * x, 10.5, 1.4)
        m.bone("shin_" + s, "leg_" + s, 4 * x, 5.6, 1.4)
        m.bone("foot_" + s, "shin_" + s, 4 * x, 1.6, 1.6)
        m.feet["shin_" + s] = ("foot_" + s, (4 * x, 0, 1))
    m.blink, m.upper, m.drag = "lids", ["neck"], ["tail1", "tail2"]
    m.socket("saddle", "body", 0, 24, 2.4)
    m.socket("mouth", "jaw", 0, 23.4, -20)

    # body: a plump lump, pale underneath
    m.blob("body", 0, 16.2, 1.4, 8, 7, 11, lambda x, y, z: "belly" if y < 12.6 + abs(z) * .06 else "coat" if y < 21 else "coat_dark", cell=1.45, power=2.7)
    for z in -6.4, -3.6, -.8, 2:                     # flecks down the breast
        m.pair("body", 2.2, 8.9 + abs(z + 1) * .16, z, 1.6, .7, 1.2, "bar")
    # neck and head
    m.mid("neck", 16, -13.4, 11, 9, 8, "coat")
    m.mid("neck", 15.4, -14.2, 8.6, 7, 1.4, "belly")
    m.mid("head", 21.6, -17, 16, 12.4, 13, "coat")
    m.mid("head", 34, -15.6, 13, 1.1, 10.4, "coat_dark")
    m.pair("head", .6, 23, -18.2, 7, 9.4, 1.6, "cream")
    m.mid("head", 31.6, -18.6, 2.6, 2.8, 2, "coat_dark")
    m.pair("head", 2.2, 25.6, -18.8, 4.2, 5, 1, "eye")
    m.pair("head", 1.75, 25.1, -18.5, 5.1, 6, .6, "iris")
    for x in (2.4, -6):
        m.box("head", x + .4, 28.9, -19.1, 1.3, 1.3, .6, "glint")
    m.mid("head", 23.4, -20.6, 2.6, 4.4, 2.8, "beak")
    m.mid("jaw", 21.9, -20, 2, 1.7, 2, "beak_dark")
    m.pair("lids", 1.6, 25, -19.3, 5.3, 6.1, .8, "lid")
    m.pair("ear_{}", 4.2, 33.6, -12.2, 3.6, 3, 2.8, "coat_dark", "breed.0+3")
    m.pair("ear_{}", 5, 36.6, -11.9, 2.6, 2.6, 2.2, "tip", "breed.0+3")
    # wings: strips across the span, each a little shorter behind, so the trailing edge is stepped
    def strips(bone, x0, widths, back, front=-7.6, y=18.6, thick=1.7):
        x = x0
        for w, b in zip(widths, back):
            for a, c, col in (front, front + 2.6, "coat_dark"), (front + 2.6, front + 5.6, "coat"), (front + 5.6, front + 8.6, "bar"), (front + 8.6, b - 2.4, "coat"), (b - 2.4, b, "tip"):
                m.pair(bone, x, y, a, w, thick, c - a, col)
            x += w
            front += .3
        return front
    f = strips("wing1_{}", 6.8, (3.4, 3.4, 3.4), (9, 9.4, 9), y=18.5)
    f = strips("wing2_{}", 17, (3, 3, 3, 3), (9.2, 8.6, 8, 7.4), f, y=18.6)
    strips("wing3_{}", 29, (2.8, 2.8, 2.8, 2.8), (8, 7.2, 7.4, 6.6), f, y=18.7, thick=1.5)
    # legs
    m.pair("leg_{}", 1.9, 4.8, -1.2, 4.2, 6.6, 5, "belly")
    m.pair("shin_{}", 2.6, 1.4, .2, 2.8, 4.4, 2.8, "claw")
    m.pair("foot_{}", 1.4, 0, -3, 5.2, 1.6, 5.4, "claw")
    for x in 1.5, 3.3, 5.1:
        m.pair("foot_{}", x, .1, -4.4, 1.4, 1.2, 1.6, "nail")
    # tail: a barred fan
    m.mid("tail1", 16.2, 10.4, 9, 2, 8, "coat")
    m.mid("tail2", 16.3, 18, 11, 1.6, 6.4, "coat")
    m.mid("tail2", 16.2, 24.4, 11.6, 1.7, 1.6, "tip")
    for x in 1.1, 3.7:
        m.pair("tail2", x, 17.3, 17.4, 1.3, 1, 6.4, "bar")
    # tack, hidden on wild ones
    t = "tack"
    m.mid("body", 21.6, -4, 10.4, 1.7, 12.4, "saddle", t)
    m.mid("body", 23.2, -4.8, 8, 1.7, 2, "saddle_dark", t)
    m.mid("body", 23.2, 7.2, 9, 2.3, 1.8, "saddle_dark", t)
    m.mid("body", 22, 8.6, 12.4, 3.8, 3.6, "roll", "saddle.plain+trail")
    m.pair("body", 2.9, 21.8, 8.4, 1.2, 4.3, 4, "roll_dark", "saddle.plain+trail")
    m.mid("body", 8.5, 3.4, 16.8, 13.4, 2, "saddle_dark", t)
    m.pair("body", 8.1, 16.2, 3.1, .7, 2, 2.6, "buckle", t)
    # worn only when its owner has some: a coat over breast, flanks and brow, clear of the wings, and a collar with a bell
    b = "barding"
    m.mid("neck", 13.6, -15.4, 9.8, 5.4, 1.2, "barding", b)
    m.mid("neck", 12.6, -15.2, 7.2, 1.1, 1, "barding_dark", b)
    m.pair("body", 7.6, 11.6, -6.4, .9, 6, 7.6, "barding", b)
    m.pair("body", 7.5, 10.6, -6, .8, 1.2, 6.8, "barding_dark", b)
    m.pair("body", 7.4, 12, 5.8, .9, 5.4, 3.6, "barding", b)
    m.mid("head", 35.1, -15.8, 5, .8, 8.6, "barding", b)
    m.mid("head", 32.2, -19.2, 3.4, 3.4, .8, "barding_dark", b)
    b = "bell"
    m.mid("neck", 19.6, -14.9, 11.8, 1.3, 10, "saddle_dark", b)
    dress(m, Fit(panels=[("body", 7.6, 11.6, -6.4, .9, 6, 7.6), ("body", 7.4, 12, 5.8, .9, 5.4, 3.6)], chest=("neck", 13.6, -15.4, 9.8, 5.4), brow=("head", 35.9, -15.8, 8.6),
                 flap=("body", 8.4, 14.5, 20.5, 3.4, 5.4), cantle=("body", 23.2, 9, 9), collar=("neck", 15.9, -16.6), pack=("body", 21.9, 9.2), slim=True))
    breeds(m)
    return m


def breeds(m):
    # Barnlight: no ear tufts, and a pale heart-shaped ruff round its face
    g = "breed.1"
    m.pair("head", 7.7, 23.6, -18, 1.4, 9.4, 1.9, "bar", g)
    m.pair("head", 1.4, 32.5, -18, 5.4, 1.6, 1.9, "bar", g)
    m.pair("head", 2.6, 21.4, -18, 4.6, 1.5, 1.9, "bar", g)
    # Snowhush: round-headed, with dark flecks over the crown and trousers of down
    g = "breed.2"
    for x, z in ((1.2, -13.6), (4.2, -11.4), (2.2, -8.6)):
        m.pair("head", x, 35.12, z, 1.3, .5, 1.3, "tip", g)
    m.pair("head", 8.05, 28, -11, .5, 1.4, 1.4, "tip", g)
    m.pair("head", 8.05, 31, -8, .5, 1.4, 1.4, "tip", g)
    m.pair("shin_{}", 2, 1.7, -.5, 4, 4.3, 4.2, "cream", g)
    # Rowan: long tufts that sweep outward, over heavy brows
    g = "breed.3"
    m.pair("ear_{}", 5.9, 39, -11.7, 2.4, 2, 1.8, "tip", g)
    m.pair("ear_{}", 7.1, 40.6, -11.5, 1.9, 1.8, 1.4, "tip", g)
    m.pair("head", 1.5, 31.4, -19.4, 5.8, 1.3, 1.4, "coat_dark", g)


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def wings(a=0, b=0, c=0, sweep=0, pitch=0, u=None):
        """Spread wings. a, b and c raise each part; sweep lays the whole wing back; pitch tips its leading edge up."""
        p = {}
        for s, k in ("r", 1), ("l", -1):
            p["wing1_" + s], p["wing2_" + s], p["wing3_" + s] = (pitch, -k * sweep, k * a), (0, -k * sweep * .5, k * b), (0, -k * sweep * .7, k * c)
            p["wing2_" + s + "_s"] = p["wing3_" + s + "_s"] = (1, 1, 1)
        return p

    def folded(open_=0, lift=0):
        """Laid along the body. open_ from 0 to 1 loosens them."""
        p = {}
        for s, k in ("r", 1), ("l", -1):
            p["wing1_" + s] = (FOLD[0] - 34 * open_, k * (FOLD[1] + 40 * open_), k * (lift + 6))
            p["wing2_" + s], p["wing3_" + s] = (0, 0, 0), (0, 0, 0)
            p["wing2_" + s + "_s"] = (.5 + .3 * open_, 1, .94)
            p["wing3_" + s + "_s"] = (.8, 1, .94)
        return p

    def P(f=0, spread=0, **pose):
        """Both feet planted, slid along by f."""
        p = {k.replace("_p", ".p") if k.endswith("_p") else k: v for k, v in pose.items()}
        for (u, l, s, k) in (LL, LR):
            m.leg_ik(p, u, l, s, (s[0], 0, s[2] + f + spread * (1 if u.endswith("r") else -1)), k)
        return {k.replace(".p", "_p"): v for k, v in p.items()}

    ears = lambda x=0, z=4: dict(ear_r=(x, 0, -z), ear_l=(x, 0, z))
    tail = lambda up, sway=0: dict(tail1=(up, sway, 0), tail2=(up * .4, sway, 0))
    calm = dict(body_p=(0, -.5, 0), body=(6, 0, 0), neck=(-3, 0, 0), head=(-3, 0, 0), jaw=(0, 0, 0), **ears(), **tail(-8), **folded())
    REST = P(**calm)
    tuck = dict(leg_r=(-38, 0, 0), shin_r=(-30, 0, 0), foot_r=(-20, 0, 0), leg_l=(-38, 0, 0), shin_l=(-30, 0, 0), foot_l=(-20, 0, 0))
    reach = dict(leg_r=(62, 0, 4), shin_r=(6, 0, 0), foot_r=(34, 0, 0), leg_l=(62, 0, -4), shin_l=(6, 0, 0), foot_l=(34, 0, 0))

    c = add("idle", 4.0, loop=True)
    for i in range(33):      # an owl turns its whole head, quickly, and then keeps it still
        u = i / 32
        hold = lambda a, b: max(0, min(1, (u - a) / .05)) * max(0, min(1, (b - u) / .05))
        look, cock = 58 * hold(.18, .42) - 46 * hold(.56, .74), 16 * hold(.8, .94)
        c.key(round(u * 4, 4), "l", P(**dict(calm, body_p=(0, wave(u, .2, 0, -.6, 2), 0), head=(-3, look, cock), neck=(wave(u, 1.2, .1, -3, 2), look * .15, 0), **ears(-10 * hold(.56, .74)), **folded(0, wave(u, 1, 0, 0, 2)))))

    legs = lambda l, r: [(u, w, s, ph, k) for (u, w, s, k), ph in ((LL, l), (LR, r))]

    def walk(u):
        return dict(body_p=(wave(u, .7, .25), wave(u, .5, .1, -1.4, 2), 0), body=(4, wave(u, 4), wave(u, 5, .25)), neck=(wave(u, 5, .2, -4, 2), 0, 0), head=(wave(u, -5, .2, 0, 2), wave(u, -4), 0), **ears(2), **tail(-4, wave(u, 6)), **folded(.06))
    out.append(cycle(m, "walk", .7, walk, legs(0, .5), stride=.62, stance=.58, lift=2, over=.6))

    def trot(u):
        return dict(body_p=(0, wave(u, .8, .05, -1.2, 2), 0), body=(-2, wave(u, 3), wave(u, 5, .25)), neck=(-6, 0, 0), head=(wave(u, 3, .2, 6, 2), 0, 0), **ears(-10), **tail(4), **folded(.4, wave(u, 5, 0, 4, 2)))
    out.append(cycle(m, "trot", .44, trot, legs(0, .5), stride=1.5, stance=.26, lift=3, over=1.4))

    def run(u):              # long skipping steps with the wings held out and beating
        return dict(body_p=(0, wave(u, .8, .05, -1.6, 2), 0), body=(-9, 0, wave(u, 3, .25)), neck=(-6, 0, 0), head=(wave(u, 3, .2, 14, 2), 0, 0), **ears(-34), **tail(8), **wings(wave(u, 24, 0, 26), wave(u, 20, -.12, -26), wave(u, 18, -.22, -22), 34))
    out.append(cycle(m, "run", .42, run, legs(0, .5), stride=2.8, stance=.1, lift=4.4, over=3, toe=70))

    # ---- in the air ----
    level = dict(body_p=(0, 1, 0), neck=(8, 0, 0), head=(4, 0, 0), jaw=(0, 0, 0), **ears(-40), **tuck)
    c = add("glide", 2.4, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 2.4, 4), "l", dict(level, body=(-9 + wave(u, 1.2), 0, wave(u, 1.6, .3)), head=(5, wave(u, 7), 0), **tail(2 + wave(u, 3, .2), wave(u, 3)), **wings(wave(u, 2.4, 0, 9), wave(u, 2, -.1, -5), wave(u, 3, -.2, -10), 4)))
    # One wingbeat: up fast, then a long hard push down.
    c = add("flap", .56).key(0, _pose=dict(level, body=(-4, 0, 0), **tail(6), **wings(8, -5, -10, 4)))
    c.key(.12, "o", body=(8, 0, 0), body_p=(0, -.8, 0), **tail(-16), **wings(58, 14, 4, 12, 10)).key(.3, "i", body=(12, 0, 0), body_p=(0, 2.6, 0), neck=(-2, 0, 0), **tail(-20), **wings(-44, -16, -8, -6, -14))
    c.key(.38, "o", **wings(-50, -26, -26, 0, -8)).key(.56, "s", dict(level, body=(-9, 0, 0), **tail(2), **wings(9, -5, -10, 4))).event(.14, "beat")
    c = add("jump", .56)     # the same beat; what other mounts call a jump
    c.keys, c.events = [(t, e, dict(p)) for t, e, p in out[-2].keys], [(.14, "beat", None)]
    c = add("fall", 2.4, loop=True)
    c.keys = [(t, e, dict(p)) for t, e, p in next(x for x in out if x.name == "glide").keys]
    c = add("dive_windup", .26, active=.26, recover=.27).key(0, _pose=dict(level, body=(-4, 0, 0), **tail(4), **wings(9, -5, -10, 4)))
    c.key(.16, "o", dict(level, body=(22, 0, 0), body_p=(0, 2, 0), neck=(-22, 0, 0), head=(-18, 0, 0), **tail(-26), **wings(48, 16, 10, 8, 16)), **reach).key(.26, "s", body=(4, 0, 0)).event(.02, "screech")
    c = add("dive", .3, loop=True)
    for i in range(5):
        u = i / 4
        c.key(round(u * .3, 4), "l", dict(level, body=(-34, 0, wave(u, 1.5)), neck=(16, 0, 0), head=(16, 0, 0), jaw=(-18, 0, 0), **ears(-70), **tail(10), **wings(wave(u, 2, 0, 34), wave(u, 3, .2, -8), wave(u, 4, .4, -12), 52), **{k: (v[0] + 20, v[1], v[2]) if k.startswith("leg") else v for k, v in reach.items()}))
    c = add("land", .42).key(0, _pose=P(**dict(calm, body_p=(0, -.4, 0), body=(16, 0, 0), neck=(-10, 0, 0), **tail(-24), **wings(40, 6, 0, 8, 14))))
    c.key(.1, "o", P(**dict(calm, body_p=(0, -3.4, 0), body=(4, 0, 0), neck=(-12, 0, 0), head=(6, 0, 0), **ears(-20), **tail(-2), **wings(22, -20, -20, 30)))).key(.42, "s", REST).event(0, "land")
    c = add("swim", 1.6, loop=True, mask="full", stride=2)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.6, 4), "l", dict(calm, body_p=(0, wave(u, .7, .1, 0, 2), 0), body=(4 + wave(u, 2, 0, 0, 2), 0, wave(u, 4)), neck=(4, 0, 0), leg_r=(wave(u, 34), 0, 0), shin_r=(-20, 0, 0), leg_l=(wave(u, 34, .5), 0, 0), shin_l=(-20, 0, 0), **folded(.25, 6)))
    c.event(.4, "stroke").event(1.2, "stroke")

    # ---- on the ground ----
    c = add("skid", .5).key(0, _pose=P(f=-1, **dict(calm, body=(10, 0, 0), **wings(30, 0, 0, 10, 20))))
    c.key(.1, "o", P(f=-3, **dict(calm, body_p=(0, -2.4, 2.4), body=(20, 0, 0), neck=(-12, 0, 0), **tail(-26), **wings(20, -10, -10, 0, 40)))).key(.3, "s", body_p=(0, -2.2, 2)).key(.5, "s", REST).event(0, "skid")
    c = add("bite", .75, active=.4, recover=.52).key(0, _pose=REST)
    c.key(.3, "o", P(**dict(calm, body_p=(0, .2, 1.4), body=(20, 0, 0), neck=(18, 0, 0), head=(-8, 0, 0), jaw=(-20, 0, 0), **ears(-50), **tail(-20), **wings(46, 6, 0, 8, 10)))).key(.4, "s", body_p=(0, .4, 1.8))
    c.key(.46, "i", P(**dict(calm, body_p=(0, -1.8, -3), body=(-10, 0, 0), neck=(-34, 0, 0), head=(16, 0, 0), jaw=(-30, 0, 0), **ears(-50), **wings(10, -20, -20, 30)))).key(.52, "i", jaw=(0, 0, 0)).key(.75, "s", REST).event(.05, "screech").event(.48, "hit")
    c = add("hurt", .4, mask="auto").key(0, _pose=REST).key(.08, "o", P(**dict(calm, body_p=(0, -1.4, 2), body=(12, 0, 5), neck=(12, 14, 0), head=(-8, 10, 12), jaw=(-16, 0, 0), **ears(-50, 16), **folded(.7, 14))), lids_s=(1, 1, 1)).key(.24, "s", lids_s=(1, 1, 1)).key(.4, "s", REST, lids_s=(.001, .001, .001)).event(0, "hurt")
    lie = dict(calm, body_p=(0, -7.6, 0), body=(0, 0, 0), neck=(-6, 0, 0), head=(-10, 60, 0), leg_r=(70, 0, 0), shin_r=(-116, 0, 0), foot_r=(40, 0, 0), leg_l=(70, 0, 0), shin_l=(-116, 0, 0), foot_l=(40, 0, 0), **tail(6), **folded(.1))
    c = add("lie_down", .8).key(0, _pose=REST).key(.4, "s", P(**dict(calm, body_p=(0, -3.6, 0), **folded(.5)))).key(.8, "s", lie)
    c = add("rest", 3.0, loop=True)
    for i in range(9):
        u = i / 8
        c.key(round(u * 3, 4), "l", dict(lie, neck=(wave(u, 1.4, 0, -6), 0, 0)), lids_s=(1, 1, 1))
    c = add("sit", 2.6, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 2.6, 4), "l", P(**dict(calm, body_p=(0, -2.6, 0), body=(16, 0, 0), neck=(-8, 0, 0), head=(-8, max(-50, min(50, wave(u, 90))), 0), **ears(4), **tail(-20))))
    c = add("eat", 1.2, loop=True)
    for i in range(13):
        u = i / 12
        c.key(round(u * 1.2, 4), "l", P(**dict(calm, body_p=(0, -2.6, 0), body=(-16, 0, 0), neck=(wave(u, 5, 0, -40), 0, 0), head=(wave(u, 6, .1, 18, 2), 0, 0), jaw=(-9 + wave(u, 9, 0, 0, 3), 0, 0), **tail(20))))
    c.event(.2, "chew").event(.6, "chew").event(1.0, "chew")
    c = add("alert", .5).key(0, _pose=REST).key(.12, "o", P(**dict(calm, body_p=(0, .3, 1), body=(16, 0, 0), neck=(10, 0, 0), head=(-14, 0, 0), **ears(14, 0), **folded(.3, 8)))).key(.5, "s", head=(-10, 0, 18)).event(0, "chirp")
    c = add("happy", 1.0).key(0, _pose=REST)
    for t, a, s in (.15, 40, 1), (.32, -10, 0), (.5, 44, -1), (.67, -10, 0), (.84, 26, 1):
        c.key(t, "s", P(**dict(calm, body_p=(0, -.4 if a > 0 else -2.6, 0), body=(12, 0, 5 * s), head=(-6, 0, 20 * s), jaw=(-14, 0, 0), **ears(-10), **wings(a, 6, 4, 12))))
    c.key(1.0, "s", REST).event(.15, "chirp").event(.5, "chirp")
    for c in out:
        c.raise_tail()
    return out


MODELS = [(hushwing, clips)]
