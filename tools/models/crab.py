"""Crabs of the Belltide Sea. The wreck crab carries a slab of deck on its back and runs sideways; the hull crab has grown into a whole
rowing boat and is as big as a cart. They share one skeleton and all of their moves."""
import math

from boxkit import Clip, Model, wave

RIG = "enemy.wreck_crab"
LEGS = [(1, -3.4), (2, .4), (3, 4.2)]


def crab(hull=False):
    m = Model("enemy.hull_crab" if hull else RIG, rig=RIG, unit=.094 if hull else .05,
              palette=dict(shell="#e0633f", shell_dark="#a93f30", shell_light="#f28a5c", belly="#f3dcb6", eye="#fffaf0", pupil="#1b1716", tip="#4b2028", plank="#9a7148", plank_dark="#6d4a30", barnacle="#efe6d0", weed="#5f9a4a", iron="#5b6670"))
    if hull:
        m.palette.update(shell="#3f7fa0", shell_dark="#285a78", shell_light="#6aa9bd", tip="#1d3345", paint="#d9503f", trim="#f2e4c4")
    m.bone("body", None, 0, 7.4, 1)
    m.bone("jaw", "body", 0, 6.4, -7)
    for s, x in ("r", 1), ("l", -1):
        m.bone("eye_" + s, "body", 3 * x, 10, -7)
        m.bone("arm_" + s, "body", 9 * x, 7.6, -5)
        m.bone("claw_" + s, "arm_" + s, 13 * x, 7.6, -10)
        m.bone("pinch_" + s, "claw_" + s, 12.4 * x, 9, -14)
        for n, z in LEGS:
            m.bone(f"leg{n}_{s}", "body", 9.6 * x, 7, z)
            m.bone(f"shin{n}_{s}", f"leg{n}_{s}", 15.6 * x, 9, z * 1.3)
    m.upper = ["eye_r", "eye_l", "arm_r", "arm_l"]
    m.socket("mouth", "jaw", 0, 6.4, -9)

    # carapace: broad in front, stepped over the back, notched along the brow
    m.mid("body", 4.6, -6.6, 15, 2.4, 13.6, "belly")
    m.mid("body", 6.6, -8, 21, 3.6, 12, "shell")
    m.mid("body", 6.8, 3.6, 16.6, 3, 5, "shell")
    m.mid("body", 10, -6.6, 17.4, 1.8, 12.4, "shell_light")
    for x in -8.8, -5.2, 3.4, 7:
        m.box("body", x, 7.4, -9, 1.8, 2, 1.2, "shell_light")
    m.pair("body", 10.3, 7.6, -5.6, 1.8, 1.8, 3, "shell_dark")
    m.pair("body", 10.3, 7.6, -.4, 1.8, 1.8, 3, "shell_dark")
    m.pair("jaw", .4, 5, -8.6, 2.2, 2.4, 1.4, "belly")
    m.pair("jaw", .8, 4.2, -9.1, 1.2, 1.6, 1, "shell_dark")
    if hull:
        # a rowing boat worn upside down, keel to the sky, with a hole stove in one side
        m.mid("body", 11, -7.6, 22.4, 1.4, 17.2, "trim")
        m.mid("body", 12.2, -7, 21, 3.4, 16, "paint")
        m.mid("body", 15.4, -8.4, 17, 2.8, 18, "plank")
        m.mid("body", 18, -9.6, 12, 2.4, 20, "plank_dark")
        m.mid("body", 20.2, -11, 7, 1.6, 22.6, "plank")
        m.mid("body", 21.6, -12, 1.8, 1.6, 24.6, "trim")
        m.mid("body", 12.6, -9.4, 13, 5.4, 2.6, "paint")
        m.box("body", 7.2, 13.2, .4, 3.8, 3.6, 4.6, "tip")
        m.box("body", 5.4, 12.8, 6.6, 5.8, 1.1, 1.4, "plank_dark")
        for x, y, z, s in (-9.4, 15.4, -4, 2.2), (-8, 17.6, 3.4, 1.8), (4.4, 20, 2, 1.7), (-3.6, 21.2, -7.6, 1.5):
            m.box("body", x, y, z, s, s, s, "barnacle")
            m.box("body", x + s * .3, y + s, z + s * .3, s * .4, .5, s * .4, "tip")
        for z, h in (-3, 6), (0, 4), (6, 7):
            m.box("body", -11.6, 13.6 - h, z, .8, h, 1.6, "weed")
        m.box("body", 10.9, 11.7, -6, 1, 1.2, 1.2, "iron")
    else:
        # a slab of deck, broken at both ends, held on with weed
        m.box("body", -7.6, 11.6, -4.6, 5, 1.6, 12.6, "plank")
        m.box("body", -2.4, 11.6, -6, 4.8, 1.8, 13, "plank_dark")
        m.box("body", 2.6, 11.6, -3.4, 5, 1.5, 11.8, "plank")
        m.mid("body", 13.2, -1.6, 16, .8, 1.8, "iron")
        m.box("body", -6.4, 13.1, 3, 2.6, 2.2, 2.6, "barnacle")
        m.box("body", -5.6, 15.2, 3.8, 1, .5, 1, "tip")
        m.box("body", 4, 13, 3.6, 2, 1.7, 2, "barnacle")
        m.box("body", -8.6, 8.4, 5, 1, 5, 2, "weed")
        m.box("body", 7.4, 9, 1.4, 1, 4.4, 1.6, "weed")
    # eyes on long stalks
    m.pair("eye_{}", 2.4, 9.6, -8.15, 1.4, 5, 1.4, "shell_dark")
    m.pair("eye_{}", 1.5, 14, -9.2, 3.4, 3.6, 3.4, "eye")
    m.pair("eye_{}", 2.3, 14.7, -9.6, 1.6, 2.2, .6, "pupil")
    m.pair("eye_{}", 1.3, 16.8, -9.5, 3.8, 1.3, 3.9, "shell")
    # claws: the right one is for breaking, the left for holding
    m.pair("arm_{}", 8.8, 5.8, -10, 4, 3.6, 6, "shell_dark")
    m.box("claw_r", 8.6, 4.6, -17, 8.4, 5, 8.4, "shell")
    m.box("claw_r", 9.4, 4.2, -23.4, 6.6, 3, 7, "shell_light")
    m.box("claw_r", 10.2, 7, -23, 5, 1, 1.4, "tip")
    m.box("claw_r", 10.6, 6.8, -19.4, 4.2, .8, 1.4, "tip")
    m.box("pinch_r", 9.6, 9.4, -22.6, 6.2, 3.2, 9, "shell")
    m.box("pinch_r", 10.4, 8.4, -23.8, 4.6, 2.6, 1.8, "tip")
    m.box("claw_l", -15.4, 5.4, -15.4, 5.2, 3.6, 6, "shell")
    m.box("claw_l", -14.8, 5, -20.6, 3.8, 1.9, 5.6, "shell_light")
    m.box("pinch_l", -14.9, 8.6, -20.8, 4, 1.7, 7, "shell")
    m.box("pinch_l", -14.3, 7.6, -21.4, 2.8, 1.4, 1.2, "tip")
    for n, z in LEGS:
        m.pair(f"leg{n}_{{}}", 9.4, 6.2, z - 1.4, 7, 2.6, 2.8, "shell")
        m.pair(f"shin{n}_{{}}", 14.8, 3.6, z * 1.3 - 1.1, 2.2, 6, 2.2, "shell_dark")
        m.pair(f"shin{n}_{{}}", 15.6, 0, z * 1.3 - .8, 1.6, 4, 1.6, "tip")
    return m


def clips(m):
    out = []

    def add(name, length, **kw):
        c = Clip(name, length, **dict(dict(mask="full"), **kw))
        out.append(c)
        return c

    def arms(up=0, out_=0, open_=8, left=None):
        """Both claws raised by `up`, spread by `out_`, jaws open by `open_`."""
        lu, lo = left or (up, out_)
        return dict(arm_r=(up, -out_, 0), arm_l=(lu, lo, 0), claw_r=(0, 14, 0), claw_l=(0, -14, 0), pinch_r=(open_, 0, 0), pinch_l=(open_, 0, 0))

    def legs(u, step, lift, spread=0, turn=0):
        """Two sets of three, half a turn apart. Shins stay near upright. With the body turned side on, the feet reach across it instead of along it."""
        along, across = math.cos(math.radians(turn)), math.sin(math.radians(turn))
        p = {}
        for s, x in ("r", 1), ("l", -1):
            for n, _ in LEGS:
                ph = u + (.5 if (n + (s == "l")) % 2 else 0)
                up = max(0, wave(ph, lift, .25))
                p[f"leg{n}_{s}"] = (0, wave(ph, step) * x * along, (up - spread) * x)
                p[f"shin{n}_{s}"] = (0, 0, (-up * .7 + spread + wave(ph, step * .3, .5) * along) * x + wave(ph, step * 1.5) * across)
        return p
    calm = dict(body=(0, 0, 0), body_p=(0, 0, 0), jaw=(0, 0, 0), eye_r=(0, 0, 0), eye_l=(0, 0, 0), **arms(4, 6), **legs(0, 0, 0))
    P = lambda **k: dict(calm, **k)
    REST = P()
    c = add("idle", 2.4, loop=True)
    for i in range(17):
        u = i / 16
        snap = max(0, 1 - abs(u - .7) / .07)
        c.key(round(u * 2.4, 4), "l", P(body_p=(0, wave(u, .3, 0, 0, 2), 0), jaw=(wave(u, 14, 0, 0, 5), 0, 0), eye_r=(wave(u, 10), wave(u, 20, .2), 0), eye_l=(wave(u, 10, .3), wave(u, 20, .45), 0), **arms(4 + wave(u, 3, .1), 6, 8 + 26 * snap)))

    def scuttle(name, length, stride, turn, step, lift, up, lean=0):
        c = add(name, length, loop=True, stride=stride)
        for i in range(17):
            u = i / 16
            c.key(round(u * length, 4), "l", P(body=(0, turn, wave(u, 4, 0, lean, 2)), body_p=(0, wave(u, .5, .1, .3, 2), 0), eye_r=(-lean, -turn * .7, wave(u, 8, 0, 0, 2)), eye_l=(-lean, -turn * .7, wave(u, 8, .1, 0, 2)), **arms(up + wave(u, 5, 0, 0, 2), 10, 14), **legs(u, step, lift, turn=turn)))
    scuttle("walk", .36, .5, 0, 16, 16, 6)
    scuttle("run", .26, 1.3, 58, 24, 26, 14)
    scuttle("charge", .18, 2.2, 88, 30, 30, 30, 9)
    up = P(body=(14, 0, 0), body_p=(0, 1.6, 1), **arms(62, 34, 44))
    c = add("alert", .7).key(0, _pose=REST).key(.16, "o", P(body=(-6, 0, 0), body_p=(0, -1.6, 0), **arms(-6, 0, 0))).key(.32, "e", up).key(.42, "s", pinch_r=(0, 0, 0), pinch_l=(0, 0, 0)).key(.5, "s", pinch_r=(44, 0, 0), pinch_l=(44, 0, 0)).key(.7, "s", REST).event(.3, "chirp")
    # Pinch: the big claw is cocked back, wide open. Then it shuts where you were.
    c = add("pinch", 1.1, active=.55, recover=.75).key(0, _pose=REST)
    c.key(.3, "o", P(body=(4, -20, 0), body_p=(0, 0, 2), arm_r=(34, -44, 0), claw_r=(10, 6, 0), pinch_r=(58, 0, 0), arm_l=(20, 30, 0), claw_l=(0, -40, 0), pinch_l=(20, 0, 0))).key(.55, "s", arm_r=(38, -50, 0), pinch_r=(64, 0, 0), body_p=(0, 0, 2.6))
    c.key(.63, "i", P(body=(-6, 24, 0), body_p=(0, -.6, -4), arm_r=(0, 26, 0), claw_r=(0, 10, 0), pinch_r=(0, 0, 0), arm_l=(10, -10, 0), claw_l=(0, 0, 0))).key(.78, "s", body_p=(0, -.6, -3.6)).key(1.1, "s", REST).event(.05, "growl").event(.6, "hit")
    # Set to run: turned side on, feet drumming, the claw held up like a flag.
    c = add("brace", 1.2, active=.85, recover=.92).key(0, _pose=REST)
    side = P(body=(0, 84, -8), body_p=(0, -1.4, 0), eye_r=(0, -70, 0), eye_l=(0, -70, 0), **arms(70, 20, 50, (10, 10)))
    c.key(.22, "o", side)
    for i in range(6):
        c.key(round(.3 + i * .09, 3), "l", dict(side, body_p=(0, -1.4 - .4 * (i % 2), 0), **legs(.25 * (i % 2 * 2 - 1), 18, 22))).event(round(.3 + i * .09, 3), "thump")
    c.key(.85, "s", side).key(.92, "i", dict(side, body=(0, 88, 8))).key(1.2, "s", REST).event(.05, "growl")
    # Digging in: it shuffles down until only the eyes show.
    c = add("dig", 1.0, active=.7, recover=.9).key(0, _pose=REST)
    for i in range(7):
        t = .1 + .1 * i
        c.key(round(t, 3), "l", P(body=(0, 12 * (1 if i % 2 else -1), 0), body_p=(0, -1 - i * 1.1, 0), **arms(-4, 20, 0), **legs(.25 * (i % 2 * 2 - 1), 10, 0, -i * 5)))
    c.key(.9, "i", body_p=(0, -20, 0)).key(1.0, "s").event(.05, "dig")
    # Slam, both claws: the hull crab's great blow.
    c = add("slam", 1.8, active=.95, recover=1.1).key(0, _pose=REST).key(.4, "o", P(body=(20, 0, 0), body_p=(0, 2, 3), **arms(80, 26, 30))).key(.95, "s", body=(26, 0, 0), arm_r=(92, -20, 0), arm_l=(92, 20, 0))
    c.key(1.05, "i", P(body=(-12, 0, 0), body_p=(0, -2, -3), **arms(-6, 2, 0))).key(1.15, "o", body_p=(0, -2.6, -3)).key(1.4, "s", body_p=(0, -2.2, -2.6)).key(1.8, "s", REST).event(.05, "growl").event(.95, "swing").event(1.04, "hit")
    c = add("sweep", 1.5, active=.75, recover=.98).key(0, _pose=REST).key(.4, "o", P(body=(0, -42, 0), body_p=(0, -.6, 1), arm_r=(6, -66, 0), pinch_r=(36, 0, 0), arm_l=(20, 20, 0))).key(.75, "s", body=(0, -50, 0), arm_r=(6, -74, 0))
    c.key(.86, "i", P(body=(0, 20, 0), body_p=(0, -.8, -2), arm_r=(2, 10, 0), pinch_r=(10, 0, 0))).key(.98, "o", body=(0, 66, 0), arm_r=(0, 44, 0)).key(1.5, "s", REST).event(.05, "growl").event(.74, "swing").event(.86, "hit")
    c = add("hurt", .32, mask="auto").key(0, _pose=REST).key(.07, "o", P(body=(12, 8, 6), body_p=(0, -.6, 1.8), eye_r=(50, 0, 10), eye_l=(50, 0, -10), **arms(40, 40, 30))).key(.32, "s", REST).event(0, "hurt")
    c = add("stagger", 1.2, loop=True)
    for i in range(17):
        u = i / 16
        c.key(round(u * 1.2, 4), "l", P(body=(0, wave(u, 6, .25), wave(u, 9)), body_p=(wave(u, .8), -2, 0), jaw=(20, 0, 0), eye_r=(wave(u, 30), 0, wave(u, 30, .25)), eye_l=(wave(u, 30, .5), 0, wave(u, 30, .75)), **arms(-8 + wave(u, 6), 40, 30), **legs(u, 4, 6, 14)))
    # Beaten: over it goes, legs folded.
    fold = {f"{b}{n}_{s}": (0, 0, z * x) for s, x in (("r", 1), ("l", -1)) for n, _ in LEGS for b, z in (("leg", 50), ("shin", -120))}
    c = add("defeated", 1.1).key(0, _pose=P(body=(16, 0, 0))).key(.3, "o", body=(0, 0, 90), body_p=(0, 13, 0), **arms(40, 50, 40)).key(.55, "i", body=(0, 0, 180), body_p=(0, 14, 0)).key(.7, "o", body=(0, 0, 176), body_p=(0, 15, 0), **arms(20, 60, 20))
    c.key(1.1, "s", dict(fold, body=(0, 0, 180), body_p=(0, 14, 0), arm_r=(10, 30, 0), arm_l=(10, -30, 0))).event(.55, "thud")
    m.keep_above_ground(c, lying=.55)
    return out


MODELS = [(crab, clips), (lambda: crab(hull=True), None)]
