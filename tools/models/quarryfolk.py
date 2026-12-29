"""The quarryfolk of the Rustlands: people of stacked red stone who never heard the bell for the end of the shift.
All of them share a skeleton shape and one family of moves: hewer and slinger (1.7 m), the foreman (2.5 m), and Old Quarry,
who is 5 m tall, wears a whole quarry on his shoulders, and can lose both arms and the spoil heap on his back."""
from boxkit import Clip, Model, cycle, wave

STONE = dict(rust="#b5603a", rust_dark="#86422a", rust_light="#cf8354", band="#e3b780", core="#5f5552", eye="#ffc65c", slot="#2a1d1b", copper="#4fa58c", copper_dark="#35776a", wood="#7d5530", wood_dark="#5b3b22", iron="#4b5058", iron_light="#7f8892")


class Frame:
    """Where the joints are, and how far the body travels: `k` is the reach of its steps and leans, in cubes."""

    def __init__(self, leg, arm, chest, head, k):
        (self.lx, self.hip, self.knee, self.ankle), (self.ax, self.shoulder, self.elbow, self.wrist) = leg, arm
        self.chest, self.head, self.k = chest, head, k
        self.legs = [("thigh_r", "shin_r", (self.lx, 0, 0), 0, 1), ("thigh_l", "shin_l", (-self.lx, 0, 0), .5, 1)]

    def build(self, m):
        m.bone("body", None, 0, self.chest, 0)
        m.bone("hips", "body", 0, self.hip, 0)
        m.bone("chest", "hips", 0, self.chest, 0)
        m.bone("head", "chest", 0, *self.head)
        for s, x in ("r", 1), ("l", -1):
            m.bone("arm_" + s, "chest", self.ax * x, self.shoulder, 0)
            m.bone("fore_" + s, "arm_" + s, self.ax * x, self.elbow, 0)
            m.bone("hand_" + s, "fore_" + s, self.ax * x, self.wrist, 0)
            m.bone("thigh_" + s, "hips", self.lx * x, self.hip, 0)
            m.bone("shin_" + s, "thigh_" + s, self.lx * x, self.knee, 0)
            m.bone("foot_" + s, "shin_" + s, self.lx * x, self.ankle, 0)
            m.feet["shin_" + s] = ("foot_" + s, (self.lx * x, 0, 0))
        m.upper = ["chest"]
        m.socket("hand_r", "hand_r", self.ax, self.wrist - 2, 0, rx=-90)
        m.socket("hand_l", "hand_l", -self.ax, self.wrist - 2, 0, rx=-90)


SMALL = Frame((3.8, 10, 5.8, 2), (9.6, 23, 16.4, 9.6), 12, (25, -1), 1)
LARGE = Frame((5.4, 14, 8, 2.8), (14.2, 33, 23.4, 13.4), 17, (35.6, -3), 1.45)
GIANT = Frame((6.4, 12.6, 7.2, 2.8), (17, 33, 22.4, 11.4), 16, (34, -7), 1.4)


def small(id, colours):
    m = Model(id, palette=dict({k: v for k, v in STONE.items() if k in colours}), rig="enemy.quarryfolk_hewer")
    m.glow = ["eye"]
    SMALL.build(m)
    # legs like stacked bricks
    m.pair("thigh_{}", 1.5, 5.2, -2.4, 4.6, 5.4, 5, "rust_dark")
    m.pair("shin_{}", 1.2, 1.8, -2.7, 5.2, 4, 5.4, "rust")
    m.pair("foot_{}", .9, 0, -4, 5.8, 2.2, 7, "rust_dark")
    m.mid("hips", 9.6, -3.2, 10.6, 3.2, 6.4, "core")
    # three slabs, none quite square on the one below
    m.box("chest", -6.6, 12.4, -4, 13, 3.8, 8, "rust")
    m.box("chest", -7, 16.2, -4.4, 14.4, 1.3, 9, "band")
    m.box("chest", -7.8, 17.5, -4.8, 15.4, 4.6, 9.8, "rust")
    m.box("chest", -7.2, 22.1, -4.2, 14.8, 2.6, 8.8, "rust_light")
    m.box("chest", 2.2, 18.7, -5.2, 3.4, 2, .8, "rust_dark")
    # head: a wide block with two lamps in a slot
    m.box("head", -5, 25, -5.8, 10, 7.4, 9.4, "rust")
    m.box("head", -5.6, 30.2, -6.6, 11.2, 2.8, 10.6, "rust_light")
    m.mid("head", 27.4, -6, 8.4, 2.4, .8, "slot")
    m.pair("head", 1.3, 27.7, -6.3, 2.1, 1.8, .7, "eye")
    m.mid("head", 25.4, -6.3, 5.4, .9, .9, "rust_dark")
    m.pair("arm_{}", 7.4, 16.4, -2.4, 4.6, 7, 4.8, "rust_dark")
    m.pair("arm_{}", 7, 21.8, -3.2, 5.8, 3.4, 6.4, "rust_light")
    m.pair("fore_{}", 7, 9.8, -2.8, 5.4, 6.8, 5.6, "rust")
    m.pair("hand_{}", 6.8, 6, -3.1, 5.8, 4, 6.2, "rust_dark")
    return m


def hewer():
    m = small("enemy.quarryfolk_hewer", STONE)
    # a copper cap with a lamp bracket, and a rope of tally notches
    m.mid("head", 33, -5.4, 9, 1.4, 8.4, "copper")
    m.mid("head", 34.4, -3.6, 5.4, 1, 5, "copper_dark")
    m.mid("hips", 12, -4.4, 12, 1.2, 8.8, "copper_dark")
    # pick: a shaft along -Z from the hanging hand, its head across it
    m.box("hand_r", 8.8, 7.2, -21, 1.6, 1.6, 28, "wood")
    m.box("hand_r", 8.6, 7, -4.6, 2, 2, 9.2, "wood_dark")
    m.box("hand_r", 8.3, 4.6, -21.6, 2.6, 6.8, 3.2, "iron")
    m.box("hand_r", 8.7, 11.4, -21, 1.8, 4.4, 2.2, "iron_light")
    m.box("hand_r", 9.05, 15.8, -20.4, 1.1, 2.6, 1.3, "iron_light")
    m.box("hand_r", 8.7, .4, -21, 1.8, 4.2, 2.2, "iron_light")
    return m


def tuff():
    """One who put the pick down: moss on the shoulders, a chipped brow, and a scarf somebody knitted."""
    m = small("person.tuff", [c for c in STONE if c not in ("iron", "iron_light", "copper", "copper_dark", "wood", "wood_dark")])
    m.palette.update(moss="#7f9a48", moss_light="#a3b85e", wool="#3f8f96", wool_dark="#2c6b72")
    m.box("head", -4.6, 33, -4.4, 6.2, 1, 6.3, "moss")
    m.box("head", -3.4, 34, -2.8, 3, 1.2, 3.2, "moss_light")
    m.box("chest", -8.4, 24.7, -3.4, 5, 1, 6.8, "moss")
    m.box("chest", 4.4, 24.7, -1.6, 3.4, .8, 4.4, "moss_light")
    m.mid("chest", 23.3, -5.6, 12.4, 2, 11, "wool")
    m.box("chest", 2.6, 15.8, -5.7, 3.4, 7.6, .8, "wool")
    m.box("chest", 2.6, 14.6, -5.65, 3.4, 1.2, .7, "wool_dark")
    return m


def slinger():
    m = small("enemy.quarryfolk_slinger", [c for c in STONE if c not in ("iron", "iron_light", "copper", "copper_dark")])
    # a basket of throwing stones on the back, a chipped crown, and one long throwing hand
    m.mid("chest", 14.2, 4.9, 12.6, 9.4, 6.4, "wood")
    m.mid("chest", 15.6, 4.8, 13.2, 1.2, 7, "wood_dark")
    m.mid("chest", 20.6, 4.8, 13.2, 1.2, 7, "wood_dark")
    for x, y, z, w in (-5, 23.4, 6, 4), (-.6, 23.2, 7, 5), (.4, 25.4, 5.6, 3.2), (-4.4, 25.8, 7, 3):
        m.box("chest", x, y, z, w, 2.6, 3.4, "core" if w > 4 or w == 3 else "band")
    m.box("chest", -7.3, 13, -4.9, 2, 10, .8, "wood_dark")
    m.box("chest", 5.1, 13, -4.9, 2, 10, .8, "wood_dark")
    m.box("head", -4, 33, -4.6, 3.4, 2.2, 4, "rust_dark")
    m.box("head", .8, 33, -2, 3, 1.2, 4, "rust_dark")
    m.box("hand_r", 7.4, 3, -3.8, 4.6, 4.2, 5, "band")
    return m


def foreman():
    m = Model("enemy.quarryfolk_foreman", palette=dict(STONE, chalk="#efe3cd", brass="#d9a441", brass_dark="#93672a"))
    m.glow = ["eye"]
    LARGE.build(m)
    m.pair("thigh_{}", 2.2, 7.2, -3.4, 6.4, 7.6, 7, "rust_dark")
    m.pair("shin_{}", 1.8, 2.6, -3.8, 7.2, 5.4, 7.6, "rust")
    m.pair("foot_{}", 1.4, 0, -5.6, 8, 3, 9.8, "rust_dark")
    m.mid("hips", 13, -4.6, 15, 4.6, 9.2, "core")
    m.mid("hips", 16.4, -6.1, 18, 2, 12.4, "wood_dark")
    m.mid("hips", 15.8, -7, 4.6, 3.2, 1.4, "brass")
    m.box("chest", -9, 18.4, -5.4, 18.4, 5, 11, "rust")
    m.box("chest", -10, 23.4, -6.2, 19.6, 1.6, 12.4, "band")
    m.box("chest", -11, 25, -6.8, 22, 6.4, 13.4, "rust")
    m.box("chest", -10, 31.4, -6, 21, 1.4, 12, "band")
    m.box("chest", -11.4, 32.8, -5.6, 22.4, 3.2, 11.6, "rust_light")
    for i, x in enumerate((-8.4, -7, -5.6, -4.2)):       # the tally of a shift that never ended
        m.box("chest", x, 26.4, -7.2, .7, 3.6, .8, "chalk")
    m.box("chest", -8.8, 27.8, -7.4, 5.8, .7, .8, "chalk")
    # the shift whistle, a little bell-mouthed horn
    m.box("chest", 3, 27, -8.2, 2, 2, 1.8, "brass")
    m.box("chest", 5, 26.4, -8.6, 3.2, 3.2, 2.4, "brass_dark")
    m.mid("head", 35.6, -9.6, 13.4, 9.4, 12.4, "rust")
    m.mid("head", 41.6, -11, 15.6, 3.2, 14.8, "rust_light")     # a brow like a doorstep
    m.mid("head", 38.6, -9.9, 11.4, 2.8, .9, "slot")
    m.pair("head", 1.7, 38.9, -10.3, 2.9, 2.2, .8, "eye")
    m.mid("head", 35.2, -10.4, 9, 2.2, 2.4, "band")             # moustache of pale stone
    m.pair("head", 3.4, 33.8, -10.2, 2, 2.6, 2, "band")
    m.mid("head", 44.8, -7.6, 11, 3, 9.6, "copper")
    m.mid("head", 44.7, -10.2, 13.2, 1, 14, "copper_dark")
    m.pair("arm_{}", 11, 23.4, -3.6, 6.6, 10, 7, "rust_dark")
    m.pair("arm_{}", 10.6, 31, -4.6, 8, 5, 9.2, "rust_light")
    m.pair("fore_{}", 10.2, 13.8, -4.2, 8, 9.6, 8.4, "rust")
    m.pair("fore_{}", 9.9, 17, -4.5, 8.6, 1.6, 9, "band")
    m.pair("hand_{}", 9.8, 8.4, -4.6, 8.6, 5.6, 9, "rust_dark")
    # maul
    m.box("hand_r", 13.2, 10.2, -27, 2.2, 2.2, 37, "wood")
    m.box("hand_r", 11.2, 5.4, -35, 6.2, 11.8, 8, "iron")
    m.box("hand_r", 10.8, 3.6, -35.5, 7, 2.4, 9, "iron_light")
    m.box("hand_r", 10.8, 16.6, -35.5, 7, 2.4, 9, "iron_light")
    # a doorstep for a shield, kept even when his guard is down
    m.box("hand_l", -20.6, -1, -10.6, 3.4, 27, 20, "band")
    m.box("hand_l", -21.4, 1, -8.6, 1, 23, 16, "rust_light")
    m.box("hand_l", -21.8, 10, -3.4, .8, 6, 6, "copper")
    return m


def quarry():
    m = Model("enemy.old_quarry", unit=.1, palette=dict(STONE, shard="#9df3ff", shard_deep="#48b9d8", rope="#c9a56a", window="#ffe08a", roof="#5d7f8c", grass="#8f9a4a"))
    m.glow = ["eye", "shard", "window"]
    GIANT.build(m)
    m.pair("thigh_{}", 2.2, 6.4, -4.2, 8.4, 7.4, 8.6, "rust_dark")
    m.pair("shin_{}", 1.6, 2.4, -4.8, 9.4, 5, 9.8, "rust")
    m.pair("foot_{}", 1.1, 0, -6.6, 10.4, 2.8, 12.4, "rust_dark")
    for x in 1.9, 5, 8.1:
        m.pair("foot_{}", x, .2, -7.7, 2.6, 1.8, 1.6, "band")
    m.mid("hips", 11.6, -5.6, 17, 5, 11.4, "core")
    # terraces, wider as they rise, cut like his own quarry
    m.mid("chest", 16, -7.4, 23, 5, 15.4, "rust")
    m.mid("chest", 21, -8, 25, 1.4, 16.8, "band")
    m.pair("chest", 4.2, 22.4, -9, 9.6, 7.4, 18.4, "rust")
    m.mid("chest", 22.45, -5.6, 9, 7.3, 14.9, "slot")               # the hollow he cut for the shard
    m.mid("chest", 29.8, -9.6, 28.6, 1.6, 19.8, "band")
    m.mid("chest", 31.4, -9, 27.6, 4.6, 19.2, "rust_light")
    m.box("chest", -1.8, 23.2, -7.6, 3.6, 5.8, 2.4, "shard")
    m.box("chest", -3.2, 24.2, -7, 1.6, 3.2, 1.6, "shard_deep")
    m.box("chest", 1.6, 23.8, -7, 1.4, 4, 1.6, "shard_deep")
    for y in 23.6, 27.4:                                          # copper staples hold it in
        m.mid("chest", y, -9.3, 9.6, .9, .8, "copper")
    # the spoil heap, the crane and the foreman's hut: all on his back, all in the group "spoil"
    m.mid("chest", 20, 9.6, 21, 14, 6.6, "core", "spoil")
    m.mid("chest", 24, 15.4, 15, 8, 3.2, "rust_dark", "spoil")
    for x, y, z, w in (-9, 34, 9.8, 7), (-1.4, 34, 10.4, 8.4), (-5, 37, 10.6, 6), (6.4, 33.8, 12, 5), (-9.4, 30.4, 15.6, 5), (3.4, 29.6, 16, 6.2):
        m.box("chest", x, y, z, w, 3.4, w * .7, "rust" if w > 6 else "band", "spoil")
    m.box("chest", 7.6, 36, 1.6, 1.4, 16, 1.4, "wood", "spoil")
    m.box("chest", 7.9, 50, -11, .9, 1.2, 20, "wood_dark", "spoil")
    m.box("chest", 8.15, 43, -9.8, .4, 7, .4, "rope", "spoil")
    m.box("chest", 7.1, 40.6, -11, 2.4, 2.4, 2.4, "band", "spoil")
    m.box("chest", -11.6, 36, .2, 6.6, 4.6, 6.4, "wood", "spoil")
    m.box("chest", -12.4, 40.6, -.6, 8.2, 1, 8, "roof", "spoil")
    m.box("chest", -11.2, 41.6, 1, 5.8, 1, 4.8, "roof", "spoil")
    m.box("chest", -9.6, 37.4, -.1, 1.8, 1.8, .6, "window", "spoil")
    m.pair("chest", 5, 36, -7.8, 7, .7, 5, "grass")
    # ladders up his front, a size to be reckoned by
    for x in 9.8, 11.8:
        m.box("chest", x, 16.4, -9.9, .5, 13.4, .5, "wood")
    for y in range(17, 29, 2):
        m.box("chest", 10, y, -9.8, 2, .4, .3, "wood_dark")
    # head: sunk between the shoulders, a jaw like a lintel
    m.mid("head", 32.4, -17, 14.6, 10, 12, "rust")
    m.mid("head", 40, -18.6, 17, 2.75, 14.6, "rust_light")
    m.mid("head", 42.65, -15.6, 13.4, 1.8, 11, "band")
    m.mid("head", 36.4, -17.3, 12.4, 3.4, 1, "slot")
    m.pair("head", 1.8, 36.8, -17.8, 3.4, 2.4, .9, "eye")
    m.mid("head", 31.6, -18, 12.8, 4, 9.4, "band")
    m.pair("head", 3.7, 29.4, -17.6, 2.4, 3, 3, "band")
    m.mid("head", 29, -17.4, 4, 3, 2.8, "rust_light")
    m.mid("head", 44.6, -13, 4, 2, 5, "grass")
    # right arm: a masonry hammer. Left arm: three pick fingers.
    for s, g, x in ("r", "hammer_arm", 1), ("l", "pick_arm", -1):
        def b(bone, x0, y, z, w, h, d, c):
            m.box(bone + s, x0 if x > 0 else -x0 - w, y, z, w, h, d, c, g)
        b("arm_", 14.4, 30.2, -6, 9, 7, 12, "rust_light")
        b("arm_", 15, 36.6, -4.4, 6.6, 1.4, 8.4, "band")
        b("arm_", 14.6, 22.4, -4.4, 7.2, 8.4, 8.8, "rust_dark")
        b("fore_", 14, 11.6, -5.4, 9, 11, 10.8, "rust")
        b("fore_", 13.6, 16.6, -5.8, 9.8, 1.8, 11.6, "copper")
        if s == "r":
            b("hand_", 11.4, 3, -7.6, 13.4, 9, 15.2, "iron")
            b("hand_", 11, 1.4, -8.2, 14.2, 2.4, 16.4, "iron_light")
            b("hand_", 12.6, 5.6, -8.2, 11, 2, 16.4, "copper_dark")
        else:
            b("hand_", 13.4, 7, -6, 10.2, 5, 12, "rust_dark")
            for z in -5.4, -1.2, 3:
                b("hand_", 14.4, 2.2, z, 7.6, 5, 2.6, "iron")
                b("hand_", 16.2, -.2, z + .5, 3.6, 2.6, 1.6, "iron_light")
    return m


class Stone:
    """Poses and moves for one frame. Offsets are in units of the frame's own size."""

    def __init__(self, m, f, hold):
        self.m, self.f, self.out = m, f, []
        self.calm = dict(body=(0, 0, 0), body_p=(0, -.5, 0), hips=(0, 0, 0), chest=(-4, 0, 0), head=(3, 0, 0), **hold)
        self.rest = self.P(**self.calm)

    def P(self, r=1, l=-1, up_r=0, up_l=0, **pose):
        """Feet planted, the right one r and the left one l steps back; up lifts a foot. Offsets grow with the frame."""
        k = self.f.k
        p = {}
        for n, v in pose.items():
            n = n.replace("_p", ".p") if n.endswith("_p") else n
            p[n] = tuple(a * k for a in v) if n.endswith(".p") else v
        for (u, s, sole, _, kn), z, y in zip(self.f.legs, (r, l), (up_r, up_l)):
            self.m.leg_ik(p, u, s, (sole[0], 0, 0), (sole[0], y * k, z * k), kn, -15 if y else 0)
        return {n.replace(".p", "_p"): v for n, v in p.items()}

    def on(self, r=1, l=-1, up_r=0, up_l=0, **changes):
        return self.P(r, l, up_r, up_l, **dict(self.calm, **changes))

    def add(self, name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        self.out.append(c)
        return c

    def common(self, slow=1.0, walk=(.9, .9), run=(.56, 2.0), swing=(14, 24), alert=None):
        """Idle, gaits, hurt, stagger, defeat, rising. They move like masonry: late to start, and then all at once."""
        P, on, calm, f = self.P, self.on, self.calm, self.f
        n = round(2.8 * slow, 2)
        c = self.add("idle", n, loop=True)
        for i in range(13):
            u = i / 12
            nod = max(0, 1 - abs(u - .55) / .15)
            c.key(round(u * n, 4), "l", on(body_p=(0, wave(u, .2, 0, -.7), 0), chest=(wave(u, 1.4, .1, -4), wave(u, 2), 0), head=(wave(u, 1.5, .05, 3) - 6 * nod, wave(u, 9), 0)))

        def gait(lean, sway, amp, bob):
            def pose(u):
                a = {k: v for k, v in calm.items() if k.startswith(("arm", "fore", "hand"))}
                a["arm_r"] = tuple(p + q for p, q in zip(calm["arm_r"], (wave(u, amp * .5, .75), 0, 0)))
                a["arm_l"] = tuple(p + q for p, q in zip(calm["arm_l"], (wave(u, amp, .25), 0, 0)))
                return dict(body_p=(wave(u, sway * .07 * f.k), (wave(u, bob, .1, -1.75, 2)) * f.k, 0), body=(lean * .3, 0, wave(u, -sway * .4)), hips=(0, wave(u, sway * .8, .25), 0),
                            chest=(lean * .7 - 4, wave(u, -sway * 1.4, .25), wave(u, sway * .6)), head=(4 - lean * .8, wave(u, sway * .6, .25), 0), **a)
            return pose
        self.out.append(cycle(self.m, "walk", walk[0], gait(-3, 9, swing[0], .3), f.legs, stride=walk[1], stance=.56, lift=1.8 * f.k, toe=20))
        self.out.append(cycle(self.m, "run", run[0], gait(-15, 9, swing[1], .5), f.legs, stride=run[1], stance=.26, lift=3 * f.k, over=1.2 * f.k, toe=35))
        c = self.add("hurt", .36, mask="auto").key(0, _pose=self.rest).key(.07, "o", on(body_p=(0, -.9, 1.2), chest=(8, 14, 5), head=(-6, 10, 8))).key(.36, "s", self.rest).event(0, "hurt")
        s = round(1.5 * slow, 2)
        c = self.add("stagger", s, loop=True)
        for i in range(17):
            u = i / 16
            c.key(round(u * s, 4), "l", on(4, -3, body_p=(wave(u, .8), -1.9, 0), body=(0, 0, wave(u, 4)), chest=(-22, wave(u, 8, .25), wave(u, 5)), head=(-12, wave(u, 10, .1), wave(u, 9)),
                                           arm_r=(22, 0, wave(u, 5, 0, 9)), arm_l=(22, 0, wave(u, 5, 0, -9)), fore_r=(6, 0, 0), fore_l=(6, 0, 0), hand_r=(0, 0, 0), hand_l=(0, 0, 0)))
        c = self.add("spawn", 1.2).key(0, _pose=dict(self.rest, body_p=(0, -38 * f.k, 0))).key(.75, "o", dict(self.rest, body_p=(0, -14 * f.k, 0)), chest=(-20, 0, 0)).key(1.2, "s", self.rest).event(0, "dig")

    def topple(self):
        """Falls stiffly on its back, like a wall."""
        k = self.f.k
        c = self.add("defeated", 1.4).key(0, _pose=self.rest).key(.3, "o", self.on(3, 1, body_p=(0, -.8, 2), chest=(14, 0, 5), head=(16, 0, 8), arm_r=(40, 0, 40), arm_l=(40, 0, -40)))
        c.key(.95, "i", dict(body=(88, 0, 0), body_p=(0, -7 * k, 8 * k), hips=(0, 0, 0), chest=(0, 0, 0), head=(-4, 0, 14), thigh_r=(8, 0, 8), thigh_l=(4, 0, -10), shin_r=(-10, 0, 0), shin_l=(-6, 0, 0), foot_r=(0, 0, 0), foot_l=(0, 0, 0), arm_r=(16, 0, 60), arm_l=(10, 0, -60), fore_r=(0, 0, 0), fore_l=(0, 0, 0), hand_r=(0, 0, 0), hand_l=(0, 0, 0)))
        c.key(1.05, "o", body=(84, 0, 0)).key(1.15, "i", body=(88, 0, 0)).key(1.4, "s", head=(-8, 0, 18)).event(.95, "thud")

    def done(self):
        for c in self.out:
            if c.name in ("defeated", "charge"):
                self.m.keep_above_ground(c, steps=24 if c.loop else 14, rolling=c.loop)
        return self.out


def small_clips(m):
    k = Stone(m, SMALL, dict(arm_r=(2, 0, 8), fore_r=(24, 0, 0), hand_r=(-14, 0, 0), arm_l=(8, 0, -8), fore_l=(18, 0, 0), hand_l=(0, 0, 0)))
    on, REST = k.on, k.rest
    k.common()
    # A slow nod, one hand out, palm up.
    k.add("interact", 1.1).key(0, _pose=REST).key(.35, "s", on(body_p=(0, -.6, 0), chest=(-6, 8, 0), head=(-12, 0, 0), arm_r=(42, 0, 10), fore_r=(46, 0, 0))).key(.7, "s", on(body_p=(0, -.4, 0), chest=(-3, 8, 0), head=(4, 0, 0), arm_r=(46, 0, 12), fore_r=(40, 0, 0))).key(1.1, "s", REST)
    k.add("alert", .8).key(0, _pose=REST).key(.2, "o", on(body_p=(0, -1.6, 0), chest=(-14, 0, 0), head=(-10, 0, 0))).key(.4, "o", on(3, -3, body_p=(0, -.2, 0), chest=(10, 0, 0), head=(12, 0, 0), arm_r=(120, 0, 24), fore_r=(40, 0, 0), arm_l=(30, 0, -50), fore_l=(60, 0, 0))).key(.55, "s", head=(12, 10, 0)).key(.8, "s", REST).event(.2, "chirp")
    # Chop: the pick goes right back over the head and waits there; then it is in the ground.
    c = k.add("chop", 1.45, active=.7, recover=.86).key(0, _pose=REST)
    c.key(.36, "o", on(4, -3, body_p=(0, .1, 1.8), chest=(18, -8, 0), head=(-8, 0, 0), arm_r=(172, 0, 6), fore_r=(34, 0, 0), hand_r=(20, 0, 0), arm_l=(150, 20, 0), fore_l=(30, 0, 0))).key(.7, "s", chest=(23, -8, 0), arm_r=(180, 0, 6), body_p=(0, .2, 2.2))
    c.key(.78, "i", on(4, -5, body_p=(0, -2.6, -2.4), hips=(-8, 0, 0), chest=(-34, 4, 0), head=(26, 0, 0), arm_r=(84, 0, 2), fore_r=(6, 0, 0), hand_r=(-50, 0, 0), arm_l=(56, 10, 0), fore_l=(10, 0, 0))).key(.86, "o", body_p=(0, -2.8, -2.4)).key(1.1, "s", chest=(-32, 4, 0)).key(1.45, "s", REST).event(.05, "growl").event(.7, "swing").event(.77, "hit")
    # Swing: wound right round to one side, pick held out flat.
    c = k.add("swing", 1.35, active=.65, recover=.85).key(0, _pose=REST)
    c.key(.36, "o", on(-2, 3, body_p=(0, -1.6, 1), hips=(0, -26, 0), chest=(-4, -50, -6), head=(4, 66, 0), arm_r=(28, 0, 74), fore_r=(10, 0, 0), hand_r=(-20, 0, 0), arm_l=(60, 0, 30), fore_l=(60, 0, 0))).key(.65, "s", chest=(-4, -56, -6), arm_r=(28, 0, 80))
    c.key(.74, "i", on(1, -1, body_p=(0, -2, -1), chest=(-10, 0, 0), arm_r=(56, 0, 40), fore_r=(6, 0, 0), hand_r=(-30, 0, 0), arm_l=(10, 0, -30), fore_l=(30, 0, 0))).key(.85, "o", on(4, -4, body_p=(0, -2, -1.4), hips=(0, 26, 0), chest=(-10, 50, 6), head=(6, -56, 0), arm_r=(60, 0, 6), fore_r=(6, 0, 0), hand_r=(-30, 0, 0))).key(1.35, "s", REST).event(.05, "growl").event(.65, "swing").event(.73, "hit")
    # Sling: takes a stone from the basket behind, leans away, and the long arm comes over.
    c = k.add("sling", 1.55, active=.8, recover=.92).key(0, _pose=REST)
    c.key(.28, "o", on(2, -2, body_p=(0, -.8, .6), chest=(2, -20, 0), head=(0, 18, 0), arm_r=(196, 0, 12), fore_r=(60, 0, 0), hand_r=(0, 0, 0), arm_l=(40, 0, -20), fore_l=(30, 0, 0))).key(.55, "o", on(5, -5, up_l=2, body_p=(0, -.4, 3), hips=(0, -14, 0), chest=(20, -34, -6), head=(-12, 44, 0), arm_r=(212, 0, 24), fore_r=(24, 0, 0), arm_l=(100, 0, -8), fore_l=(4, 0, 0))).key(.8, "s", chest=(24, -38, -6))
    c.key(.88, "i", on(3, -5, body_p=(0, -1.6, -2.4), hips=(-4, 16, 0), chest=(-24, 26, 4), head=(18, -34, 0), arm_r=(70, 0, 0), fore_r=(4, 0, 0), hand_r=(0, 0, 0), arm_l=(-20, 0, -26), fore_l=(20, 0, 0))).key(1.0, "o", arm_r=(30, 0, -14)).key(1.55, "s", REST).event(.05, "growl").event(.8, "swing").event(.86, "hit")
    k.topple()
    return k.done()


def foreman_clips(m):
    # the shield is carried across the front, edge to the ground
    k = Stone(m, LARGE, dict(arm_r=(-6, 0, 10), fore_r=(22, 0, 0), hand_r=(-14, 0, 0), arm_l=(26, -34, 0), fore_l=(34, -28, 0), hand_l=(-52, 0, 0)))
    on, REST = k.on, k.rest
    k.common(slow=1.15, walk=(1.05, 1.2), run=(.62, 2.4), swing=(8, 16))
    blow = dict(arm_l=(150, 24, 0), fore_l=(70, 0, 0), hand_l=(-40, 0, 0))
    k.add("alert", 1.2).key(0, _pose=REST).key(.3, "o", on(body_p=(0, -1.4, 0), chest=(-12, 0, 0), head=(-8, 0, 0))).key(.55, "o", on(3, -3, body_p=(0, 0, 1), chest=(10, 0, 0), head=(16, 0, 0), arm_r=(150, 0, 20), fore_r=(30, 0, 0))).key(.8, "i", on(3, -3, body_p=(0, -1.4, 0), chest=(-8, 0, 0), arm_r=(40, 0, 10), fore_r=(30, 0, 0), hand_r=(-60, 0, 0))).key(1.2, "s", REST).event(.4, "roar").event(.8, "thud")
    # Maul: straight up, held, and a crack runs along the ground from where it lands.
    c = k.add("maul", 2.0, active=.95, recover=1.12).key(0, _pose=REST)
    c.key(.5, "o", on(4, -4, body_p=(0, .2, 1.8), hips=(4, 0, 0), chest=(18, 0, 0), head=(-6, 0, 0), arm_r=(176, 0, 4), fore_r=(30, 0, 0), hand_r=(24, 0, 0), arm_l=(166, 16, 0), fore_l=(36, 0, 0), hand_l=(0, 0, 0))).key(.95, "s", chest=(24, 0, 0), body_p=(0, .4, 2.2), arm_r=(186, 0, 4))
    c.key(1.04, "i", on(5, -6, body_p=(0, -3.2, -2.6), hips=(-10, 0, 0), chest=(-40, 0, 0), head=(34, 0, 0), arm_r=(94, 0, 2), fore_r=(6, 0, 0), hand_r=(-50, 0, 0), arm_l=(84, 10, -20), fore_l=(20, 0, 0), hand_l=(-60, 0, 0))).key(1.12, "o", body_p=(0, -3.4, -2.6)).key(1.5, "s", chest=(-38, 0, 0)).key(2.0, "s", REST).event(.05, "growl").event(.95, "swing").event(1.02, "hit")
    # Bash: tucks in behind the slab, then the slab arrives.
    c = k.add("bash", 1.3, active=.6, recover=.78).key(0, _pose=REST)
    c.key(.32, "o", on(5, -2, body_p=(0, -2.6, 2.6), hips=(0, 16, 0), chest=(-6, 34, 0), head=(4, -46, 0), arm_l=(10, -40, 0), fore_l=(70, -20, 0), hand_l=(-70, 0, 0))).key(.6, "s", body_p=(0, -2.9, 3.2))
    c.key(.68, "i", on(5, -7, body_p=(0, -2, -4), hips=(-4, -16, 0), chest=(-14, -30, 0), head=(10, 40, 0), arm_l=(80, -20, 0), fore_l=(10, 0, 0), hand_l=(-70, 0, 0), arm_r=(-20, 0, 20))).key(.78, "o", arm_l=(84, -20, 0)).key(1.3, "s", REST).event(.05, "growl").event(.66, "hit")
    # Whistle: head back, horn up. Everyone who hears it works harder.
    c = k.add("whistle", 2.1, active=1.1, recover=1.5).key(0, _pose=REST)
    high = dict(body_p=(0, .2, 1.4), chest=(14, 0, 0), head=(30, 0, 0), arm_r=(168, 0, 26), fore_r=(16, 0, 0), hand_r=(20, 0, 0))
    c.key(.3, "s", on(body_p=(0, -1.8, 0), chest=(-16, 0, 0), head=(-10, 0, 0))).key(.7, "o", on(3, -3, **high))
    for i in range(6):
        c.key(round(.85 + .11 * i, 3), "l", head=(30 + (3 if i % 2 else 0), 6 if i % 2 else -6, 0), arm_r=(168 + (8 if i % 2 else -8), 0, 26))
    c.key(2.1, "s", REST).event(.6, "roar")
    k.topple()
    return k.done()


def quarry_clips(m):
    k = Stone(m, GIANT, dict(arm_r=(8, 0, 10), fore_r=(24, 0, 0), hand_r=(0, 0, 0), arm_l=(8, 0, -10), fore_l=(24, 0, 0), hand_l=(0, 0, 0)))
    on, REST = k.on, k.rest
    both = lambda x, y=0, z=0, f=0: dict(arm_r=(x, y, z), arm_l=(x, -y, -z), fore_r=(f, 0, 0), fore_l=(f, 0, 0), hand_r=(0, 0, 0), hand_l=(0, 0, 0))
    k.common(slow=1.4, walk=(1.35, 1.9), run=(.9, 3.6), swing=(12, 18))
    # Charge: he tucks in his head and comes as a boulder.
    c = k.add("charge", .7, loop=True, stride=8.5)
    ball = dict(hips=(-40, 0, 0), chest=(-52, 0, 0), head=(-46, 0, 0), thigh_r=(118, 0, 0), thigh_l=(118, 0, 0), shin_r=(-120, 0, 0), shin_l=(-120, 0, 0), foot_r=(0, 0, 0), foot_l=(0, 0, 0), **both(34, 0, -8, 96))
    for i in range(13):
        c.key(round(i / 12 * .7, 4), "l", dict(ball, body=(-360 * i / 12, 0, 0), body_p=(0, 6, 0)))
    c = k.add("alert", 2.0).key(0, _pose=REST).key(.5, "s", on(body_p=(0, -2, 0), chest=(-18, 0, 0), head=(-14, 0, 0)))
    c.key(.95, "o", on(4, -4, body_p=(0, .2, 1), chest=(14, 0, 0), head=(26, 0, 0), **both(50, 0, 60, 50)))
    for i in range(5):
        c.key(round(1.05 + .1 * i, 3), "l", chest=(14 + (2 if i % 2 else -2), 0, 0), head=(26, 5 if i % 2 else -5, 0))
    c.key(2.0, "s", REST).event(.1, "growl").event(.85, "roar")
    # Headbutt: needs no arms at all.
    c = k.add("headbutt", 2.0, active=.8, recover=.96).key(0, _pose=REST)
    c.key(.45, "o", on(4, -3, body_p=(0, .2, 3), hips=(8, 0, 0), chest=(22, 0, 0), head=(30, 0, 0), **both(-24, 0, 26, 30))).key(.8, "s", chest=(27, 0, 0), body_p=(0, .2, 3.6))
    c.key(.9, "i", on(4, -6, body_p=(0, -4, -4), hips=(-16, 0, 0), chest=(-50, 0, 0), head=(10, 0, 0), **both(-10, 0, 34, 20))).key(1.0, "o", body_p=(0, -4.2, -4)).key(1.4, "s", chest=(-46, 0, 0)).key(2.0, "s", REST).event(.05, "growl").event(.88, "hit")
    # Hammer: the right arm goes up like a crane, and the ground marks where it will fall.
    c = k.add("hammer", 2.6, active=1.1, recover=1.3).key(0, _pose=REST)
    c.key(.6, "o", on(4, -4, body_p=(0, .2, 2), hips=(4, -8, 0), chest=(16, -22, 0), head=(-4, 28, 0), arm_r=(178, 0, 6), fore_r=(16, 0, 0), arm_l=(40, 0, -30), fore_l=(30, 0, 0))).key(1.1, "s", chest=(22, -26, 0), arm_r=(186, 0, 6))
    c.key(1.22, "i", on(5, -6, body_p=(0, -4, -3), hips=(-10, 6, 0), chest=(-34, 10, 0), head=(24, -14, 0), arm_r=(82, 0, 0), fore_r=(4, 0, 0), arm_l=(-20, 0, -30), fore_l=(20, 0, 0))).key(1.32, "o", body_p=(0, -4.2, -3)).key(1.8, "s", chest=(-32, 10, 0)).key(2.6, "s", REST).event(.05, "growl").event(1.1, "swing").event(1.2, "hit")
    # Backhand: the pick arm is drawn right across him, then swept out wide.
    c = k.add("backhand", 2.2, active=.9, recover=1.16).key(0, _pose=REST)
    c.key(.5, "o", on(2, -3, body_p=(0, -1.6, 1), hips=(0, -24, 0), chest=(-8, -44, 0), head=(6, 60, 0), arm_l=(72, -56, 0), fore_l=(40, 0, 0), arm_r=(-10, 0, 20))).key(.9, "s", chest=(-8, -50, 0), arm_l=(74, -62, 0))
    c.key(1.03, "i", on(0, 0, body_p=(0, -2.4, -1), chest=(-14, 10, 0), head=(8, -10, 0), arm_l=(74, 0, 0), fore_l=(4, 0, 0))).key(1.16, "o", on(-3, 4, body_p=(0, -2.4, -1), hips=(0, 24, 0), chest=(-10, 54, 0), head=(6, -56, 0), arm_l=(60, 60, 0), fore_l=(4, 0, 0))).key(2.2, "s", REST).event(.05, "growl").event(.9, "swing").event(1.02, "hit")

    # Stomp: one foot up, held, and down. A ring runs out from it.
    def stomp(c, t, up=.55):
        if t > 1.2:
            c.key(round(t - .45, 3), "s", on(2, 0, body_p=(0, -1.4, 0)))
        c.key(round(t - .3, 3), "o", on(2, 0, up_r=9 * up / .55, body_p=(-2.4, .4, .6), body=(0, 0, 7), chest=(6, 0, 4), head=(-4, 0, 0), **both(30, 0, 50, 30))).key(round(t - .08, 3), "s", body=(0, 0, 9))
        c.key(round(t - .03, 3), "i", on(1.2, -.6, up_r=1.6, body_p=(0, -1.8, -.2), chest=(-10, 0, 0), head=(6, 0, 0), **both(16, 0, 30, 20)))
        c.key(t, "l", on(1, -1, body_p=(.6, -3.4, -.6), chest=(-18, 0, 0), head=(10, 0, 0), **both(10, 0, 24, 20))).key(round(t + .1, 3), "o", body_p=(.4, -3.6, -.4))
    c = k.add("stomp", 2.4, active=1.1, recover=1.2).key(0, _pose=REST).key(.25, "s", on(body_p=(0, -1.6, 0)))
    stomp(c, 1.1)
    c.key(1.6, "s", chest=(-16, 0, 0)).key(2.4, "s", REST).event(.05, "growl").event(1.1, "hit")
    c = k.add("tremor", 4.2, active=1.1, recover=2.9).key(0, _pose=REST).key(.25, "s", on(body_p=(0, -1.6, 0)))
    for t in 1.1, 1.7, 2.3:
        stomp(c, t)
    c.key(2.9, "s", chest=(-20, 0, 0)).key(4.2, "s", REST).event(.05, "growl").event(1.1, "hit")
    # Shrug: hunches till the spoil on his back stands over his head, then heaves it off.
    c = k.add("shrug", 2.8, active=1.0, recover=1.9).key(0, _pose=REST)
    c.key(.6, "s", on(3, -3, body_p=(0, -3.4, .6), hips=(-14, 0, 0), chest=(-40, 0, 0), head=(20, 0, 0), **both(20, 0, 10, 40))).key(1.0, "s", chest=(-46, 0, 0))
    for i in range(4):
        t = 1.0 + .22 * i
        c.key(round(t + .07, 3), "o", chest=(-22, 0, 8 if i % 2 else -8), body_p=(0, -1.6, 0)).key(round(t + .2, 3), "s", chest=(-38, 0, 0), body_p=(0, -3, .4))
    c.key(2.8, "s", REST).event(.05, "growl").event(1.05, "hit")
    # Throw: tears a block from the ground with the pick arm.
    c = k.add("throw", 2.4, active=1.05, recover=1.25).key(0, _pose=REST)
    c.key(.35, "o", on(2, -2, body_p=(0, -2.8, 0), hips=(-12, 0, 0), chest=(-46, 20, 0), head=(20, -10, 0), arm_l=(50, 0, -6), fore_l=(6, 0, 0))).key(.8, "o", on(-4, 5, body_p=(0, .2, 2.6), hips=(4, 16, 0), chest=(18, 34, 0), head=(-8, -44, 0), arm_l=(196, 0, -16), fore_l=(30, 0, 0), arm_r=(60, 0, 10))).key(1.05, "s", chest=(23, 38, 0))
    c.key(1.15, "i", on(-5, 4, body_p=(0, -2.4, -3), hips=(-6, -14, 0), chest=(-24, -26, 0), head=(16, 34, 0), arm_l=(66, 0, 0), fore_l=(4, 0, 0), arm_r=(-20, 0, 20))).key(1.3, "o", arm_l=(40, 0, 10)).key(1.8, "s", on(-2, 2, body_p=(0, -1.6, -1), chest=(-12, -10, 0), head=(8, 14, 0))).key(2.4, "s", REST).event(.1, "growl").event(1.05, "swing").event(1.12, "hit")
    # Call: he beats on his own chest, and the shard in it rings.
    c = k.add("call", 2.6, active=1.2, recover=1.8).key(0, _pose=REST).key(.4, "o", on(3, -3, body_p=(0, 0, 1), chest=(10, 0, 0), head=(20, 0, 0), **both(60, 0, 40, 60)))
    for i, t in enumerate((.6, .9, 1.2, 1.5)):
        c.key(t, "i", chest=(4, 0, 0), arm_r=((40, 30, 0) if i % 2 else (60, 0, 40)), fore_r=((110, 0, 0) if i % 2 else (60, 0, 0)), arm_l=((60, 0, -40) if i % 2 else (40, -30, 0)), fore_l=((60, 0, 0) if i % 2 else (110, 0, 0))).event(t, "thud")
    c.key(1.8, "o", on(3, -3, chest=(14, 0, 0), head=(28, 0, 0), **both(50, 0, 60, 40))).key(2.6, "s", REST).event(1.0, "roar")
    # Tuck: arms round his knees, rocking back. Then he rolls.
    c = k.add("tuck", 1.5, active=1.15, recover=1.2).key(0, _pose=REST).key(.4, "s", on(2, -2, body_p=(0, -4.4, 0), hips=(-14, 0, 0), chest=(-34, 0, 0), head=(-20, 0, 0), **both(50, 0, -4, 50)))
    c.key(.75, "o", on(2, -2, body_p=(0, -4.8, 3), hips=(-10, 0, 0), chest=(-40, 0, 0), head=(-30, 0, 0), **both(56, 0, -6, 60))).key(1.0, "s", body_p=(0, -5, 4)).key(1.15, "i", dict(ball, body=(-30, 0, 0), body_p=(0, -2, 0))).key(1.5, "s", dict(ball, body=(-60, 0, 0), body_p=(0, -2, 0))).event(.05, "growl").event(.75, "scrape")
    # Leap: sinks, springs with everything raised, and lands on the mark.
    c = k.add("leap", 2.9, active=1.1, recover=2.0).key(0, _pose=REST).key(.5, "s", on(2, -2, body_p=(0, -4.8, 0), hips=(-12, 0, 0), chest=(-30, 0, 0), head=(20, 0, 0), **both(-40, 0, 14, 10))).key(1.1, "s", body_p=(0, -5.4, 0), chest=(-34, 0, 0))
    c.key(1.25, "o", dict(on(2, -2, body_p=(0, 2, 0), chest=(10, 0, 0), head=(-10, 0, 0), **both(160, 0, 20, 20)), thigh_r=(-10, 0, 0), thigh_l=(-14, 0, 0), shin_r=(-20, 0, 0), shin_l=(-20, 0, 0)))
    c.key(1.7, "s", thigh_r=(60, 0, 6), thigh_l=(60, 0, -6), shin_r=(-60, 0, 0), shin_l=(-60, 0, 0)).key(2.0, "i", on(2, -2, body_p=(0, -4.8, 0), chest=(-34, 0, 0), head=(20, 0, 0), **both(50, 0, 6, 10))).key(2.9, "s", REST).event(.05, "growl").event(1.12, "jump").event(2.0, "land")
    # Beaten: he looks at his hands, sits down, and lets his chin drop. The shift is over.
    c = k.add("defeated", 3.2).key(0, _pose=REST).key(.5, "o", on(3, -3, chest=(8, 0, 6), head=(16, 0, 0), **both(30, 0, 30, 40))).key(1.2, "s", on(body_p=(0, -2, 1), chest=(-12, 0, 0), head=(-14, 0, 0), **both(40, 0, 10, 70)))
    sat = dict(body_p=(0, -12.8, 5), body=(0, 0, 0), hips=(0, 0, 0), thigh_r=(78, 0, 14), thigh_l=(82, 0, -12), shin_r=(4, 0, 0), shin_l=(0, 0, 0), foot_r=(0, 0, 0), foot_l=(0, 0, 0))
    c.key(1.9, "i", dict(sat, chest=(-6, 0, 0), head=(0, 0, 0), **both(24, 0, 24, 20))).key(2.05, "o", chest=(-12, 0, 0)).key(3.2, "s", chest=(-10, 0, 0), head=(-20, 0, 0)).event(1.9, "thud")
    return k.done()


MODELS = [(hewer, small_clips), (slinger, None), (tuff, None), (foreman, foreman_clips), (quarry, quarry_clips)]
