"""The Hushwing: round, whistled hoots like a scops owl's, on notes of the score and well above any snapper, and a harsh cry only when it dives. Its wings are nearly silent, so a beat is a push of air."""
from catalog import sound
from dsp import *
from instruments import *
from sfx import surface

HW = dict(jitter=.02, range=60)


def hoot(rng, sec, a, b, breath=.10, swell=.35):
    """One round note, blown rather than barked, with a little warble as it fades."""
    t = tt(sec)
    f = curve(sec, (0, a * .94), (min(.05, sec * .2), a), (sec * .6, a), (sec, b)) * (1 + .008 * np.sin(TAU * 6.5 * t) * t / sec)
    e = curve(sec, (0, 0), (sec * swell, 1), (sec * .7, .75), (sec, 0))
    x = np.sin(phase(f)) + .30 * np.sin(2 * phase(f)) + .16 * np.sin(3 * phase(f))
    air = filt(rng.standard_normal(n(sec)), "bp", 1500, .9) * breath * 1.6
    return fade((x * .6 + air) * e, .004, .03)


def trill(rng, sec, a, b, rate=17):
    t = tt(sec)
    f = curve(sec, (0, a), (sec, b)) * (1 + .05 * np.sin(TAU * rate * t))
    e = np.hanning(n(sec)) ** .6 * (.62 + .38 * np.sin(TAU * rate * t))
    return fade((np.sin(phase(f)) + .35 * np.sin(2 * phase(f)) + .15 * np.sin(3 * phase(f))) * e, .004, .02)


def screech(rng, sec, a, top, b):
    f = curve(sec, (0, a), (sec * .3, top), (sec, b))
    e = curve(sec, (0, 0), (.03, 1), (sec * .6, .8), (sec, 0))
    return fade(throat(sec, f, [(1700, 400, 1), (3100, 500, .8), (4600, 700, .4)], rng, e, .5, .5, 90, .8), .002, .04)


@sound("hushwing.idle", 4, lufs=-26, caption="[Hushwing hoots softly]", **HW)
def _(rng):
    x = np.zeros(n(1.2))
    top = hz((76, 74, 78, 81)[int(rng.integers(4))])
    place(x, hoot(rng, .22, top, top * .98), 0, .6)
    place(x, hoot(rng, .6, top, top * .93), .34 + rng.uniform(0, .06), 1)
    return fade(x)


@sound("hushwing.happy", 3, lufs=-20, caption="[Hushwing trills happily]", **HW)
def _(rng):
    x = np.zeros(n(.95))
    place(x, trill(rng, .34, hz(81), hz(86), rng.uniform(15, 19)), 0, .8)
    place(x, trill(rng, .42, hz(86), hz(90), rng.uniform(18, 22)), .36, 1)
    return fade(x)


@sound("hushwing.answer", 2, lufs=-17, caption="[Hushwing answers]", jitter=.01, range=120)
def _(rng):
    """Reply to player.whistle, A then D."""
    x = np.zeros(n(1.2))
    place(x, hoot(rng, .24, hz(81), hz(81), .12, .2), 0, .8)
    place(x, hoot(rng, .75, hz(86), hz(85), .10 + rng.uniform(0, .04), .15), .3, 1)
    return fade(x)


@sound("hushwing.charge", 2, lufs=-15, caption="[Hushwing screeches]", **HW)
def _(rng):
    x = np.zeros(n(.75))
    place(x, screech(rng, rng.uniform(.5, .58), hz(81), hz(90), hz(83)), 0)
    return fade(x)


@sound("hushwing.tired", 2, lufs=-22, caption="[Hushwing tires]", **HW)
def _(rng):
    x = np.zeros(n(1.3))
    for i in range(2):
        place(x, hoot(rng, .4, hz(83 - 2 * i), hz(79 - 2 * i), .3 + rng.uniform(0, .1)), .5 * i, 1 - .25 * i)
    return fade(x)


@sound("hushwing.hurt", 3, lufs=-18, caption="[Hushwing hurt]", **HW)
def _(rng):
    return screech(rng, rng.uniform(.22, .28), hz(88) * rng.uniform(.97, 1.03), hz(86), hz(76))


@sound("hushwing.retreat", 1, lufs=-18, caption="[Hushwing retreats]", **HW)
def _(rng):
    x = np.zeros(n(1.9))
    for i, m in enumerate((90, 86, 81)):
        place(x, hoot(rng, .42 + .1 * i, hz(m), hz(m - 3), .16), .5 * i, 1 - .15 * i)
    return fade(x)


@sound("hushwing.beat", 4, lufs=-21, jitter=.05, range=45, caption="[Wingbeat]")
def _(rng):
    """Feathers muffle everything high: a soft lift, then a deep push of air."""
    x = np.zeros(n(.6))
    place(x, whoosh(rng, .16, 500, 900, 1.2, .5), 0, .25)
    place(x, whoosh(rng, .42, 900 * rng.uniform(.9, 1.1), 170, .8, .22), .1, 1)
    place(x, tone(.3, 95, 55, .1) * np.hanning(n(.3)), .14, .55)
    return fade(x, .004, .1)


@sound("skill.talon_drop", 1, lufs=-16, range=70, caption="[Talon Drop]")
def _(rng):
    """Air tearing past, rising all the way down."""
    x = whoosh(rng, .9, 300, 3200, 1.0, .72) + .5 * whoosh(rng, .9, 140, 700, .8, .7)
    return fade(x, .01, .12)


@sound("skill.talon_drop.hit", 2, lufs=-12, range=80)
def _(rng):
    x = np.zeros(n(1.0))
    place(x, drum(rng, 56, .8, .2, .9, 4), 0, 1.3)
    for i in range(3):       # three talons
        place(x, cube(rng, rng.uniform(420, 900), .14, .03), .006 * i, .9)
    place(x, whoosh(rng, .5, 1500, 260, .8, .1), .02, .6)
    place(x, scatter(rng, .9, 14, .05, (380, 1500), 1.5), 0, .5)
    return fade(x, .0003, .12)


for _k, _q in (("grass", 0), ("stone", 1), ("wood", 1), ("water", 2)):
    def _make(kind):
        @sound(f"step.hushwing.{kind}", 4, lufs=-33 + _q, jitter=.07, range=30)
        def _(rng):
            x = surface(rng, kind, .4)
            if kind in ("stone", "wood"):
                for i in range(2):
                    place(x, cube(rng, rng.uniform(1700, 2400), .03, .005), .004 + .012 * i, .3)
            return fade(x, .0005, .02)
    _make(_k)
