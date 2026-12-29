"""The Pondback and the water it lives in. Its voice is round and hollow, a slow ocarina with a gulp in it:
lower than the Emberjack's when it hums to itself, but smooth and tuned where every foe is pulsed and rough."""
from catalog import sound
from dsp import *
from instruments import *
from sfx import make_step, noise


def hoom(rng, sec, a, b, top=None, breath=.08, g=1.0):
    """One hollow note that slides from a to b."""
    return _hoom(rng, sec, a, b, top, breath, g)


def toot(rng, sec, a, b, top=None, breath=.08, g=1.0):
    """The same an octave up, with the edge of the whistle in it. For whatever it says to its rider, which must stand clear of any threat."""
    return _hoom(rng, sec, a + 12, b + 12, (top or a) + 12, breath, g, edge=.5)


def _hoom(rng, sec, a, b, top, breath, g, edge=0):
    f = curve(sec, (0, hz(a) * .94), (sec * .18, hz(top or a)), (sec * .7, hz(b)), (sec, hz(b) * .985))
    e = curve(sec, (0, 0), (min(.05, sec * .2), 1), (sec * .65, .75), (sec, 0))
    x = throat(sec, f, [(f * 1.0, 150, 1), (f * 2.02, 160, .35), (1250, 260, .22)], rng, e, breath, 0, 60, 1.0, .004)
    if edge:
        x = x / np.abs(x).max() + edge * e * (np.sin(2 * phase(f)) + .7 * np.sin(3 * phase(f)))
    return g * fade(x, .003, .03)


def gulp(rng, f=300, g=1.0):
    d = rng.uniform(.06, .09)
    return g * tone(d, f, f * 2.1, d) * np.hanning(n(d))


PB = dict(jitter=.025, range=60)


@sound("pondback.idle", 4, lufs=-26, caption="[Pondback hums]", **PB)
def _(rng):
    x = np.zeros(n(1.0))
    place(x, hoom(rng, rng.uniform(.5, .65), rng.choice((62, 64)), 62), 0)
    for i in range(rng.integers(1, 3)):
        place(x, gulp(rng, rng.uniform(260, 380), .4), .66 + .11 * i)
    return fade(x)


@sound("pondback.happy", 3, lufs=-20, caption="[Pondback hoots happily]", **PB)
def _(rng):
    x = np.zeros(n(1.15))
    for i, m in enumerate((66, 69, 74)):
        place(x, toot(rng, .24 + .07 * i, m - 2, m), .24 * i + rng.uniform(0, .02), .8 + .1 * i)
    return fade(x)


@sound("pondback.answer", 2, lufs=-17, caption="[Pondback answers]", jitter=.01, range=120)
def _(rng):
    """Reply to player.whistle: A then D."""
    x = np.zeros(n(1.2))
    place(x, toot(rng, .3, 69, 69), 0, .85)
    place(x, toot(rng, .75, 71, 74, 74.5), .33)
    return fade(x)


@sound("pondback.charge", 2, lufs=-16, caption="[Pondback digs in]", **PB)
def _(rng):
    x = np.zeros(n(.6))
    place(x, hoom(rng, .45, 57, 62, 58, .2), 0)
    place(x, throat(.4, curve(.4, (0, 150), (.4, 220)), [(480, 160, 1), (1000, 240, .5)], rng, np.hanning(n(.4)), .2), 0, .4)
    return fade(x)


@sound("pondback.tired", 2, lufs=-22, caption="[Pondback needs air]", **PB)
def _(rng):
    x = np.zeros(n(1.4))
    for i in range(3):
        place(x, gulp(rng, 330 - 30 * i, .8), .16 * i)
        place(x, gulp(rng, 420 - 30 * i, .6), .16 * i + .06)
    place(x, hoom(rng, .65, 69, 62, 69, .22), .6, .7)
    return fade(x)


@sound("pondback.hurt", 3, lufs=-18, caption="[Pondback hurt]", **PB)
def _(rng):
    return toot(rng, rng.uniform(.32, .4), 74 + rng.uniform(-.4, .4), 65, 76, .2)


@sound("pondback.retreat", 1, lufs=-18, caption="[Pondback retreats]", **PB)
def _(rng):
    x = np.zeros(n(2.0))
    for i, (a, b) in enumerate(((71, 69), (69, 66), (66, 61))):
        place(x, toot(rng, .42 + .12 * i, a, b, None, .14), .48 * i + .04 * i * i, 1 - .14 * i)
    return fade(x)


for _k, _q in (("grass", 0), ("stone", 1), ("water", 2)):
    make_step("pondback", _k, -28 + _q, 1.0, False)


@sound("step.pondback.wood", 5, lufs=-27, jitter=.07, range=40)
def _(rng):
    """A broad foot on planks: a low knock and a creak that is never twice the same."""
    x = np.zeros(n(.3))
    f = rng.uniform(100, 145)
    for r, a in ((1, 1), (rng.uniform(2.1, 2.6), .5), (rng.uniform(3.5, 4.4), .3)):
        place(x, tone(.26, f * r) * decay(.26, .05 / r ** .5), 0, a)
    place(x, filt(noise(rng, .06), "bp", rng.uniform(700, 1400), .8) * decay(.06, .009), 0, .7)
    return fade(x, .0005, .03)


# ---- Shell Wall -------------------------------------------------------------------------------------------------

@sound("skill.shell_wall", 1, lufs=-14, range=70, caption="[shell wall goes up]")
def _(rng):
    """Five scutes snapping up one after another, over a heavy settling thump."""
    x = np.zeros(n(1.2))
    place(x, drum(rng, 52, .8, .18, .6, 3), .05, 1.2)
    for i, m in enumerate((62, 66, 69, 71, 74)):
        place(x, cube(rng, 420 + 90 * i, .1, .022), .06 + .035 * i, .8)
        place(x, bell(hz(m), 1.0 - .04 * i, rng, .3, .5, .3), .06 + .035 * i, .22)
    return fade(x, .001, .2)


@sound("shell.block", 3, lufs=-14, range=60, caption="[shell blocks]")
def _(rng):
    x = np.zeros(n(.7))
    place(x, drum(rng, 95, .4, .07, .7), 0, 1)
    place(x, cube(rng, rng.uniform(380, 460), .14, .03), 0, 1)
    place(x, bell(hz(rng.choice((62, 66, 69))), .65, rng, .2, .6, .4), .003, .4)
    return fade(x, .0003, .08)


@sound("shell.down", 1, lufs=-24, range=40)
def _(rng):
    x = np.zeros(n(.5))
    for i, f in enumerate((640, 540, 450)):
        place(x, cube(rng, f, .09, .018), .05 * i, .8 - .15 * i)
    return fade(x + .3 * whoosh(rng, .5, 300, 900, 1, .3))


# ---- water ------------------------------------------------------------------------------------------------------

@sound("water.splash", 3, lufs=-18, range=60, caption="[splash]")
def _(rng):
    """Someone heavy goes in."""
    x = np.zeros(n(1.2))
    place(x, splash(rng, .9, 2.6), 0, 1)
    place(x, tone(.3, 150, 60, .06) * decay(.3, .08), 0, .9)
    for _i in range(9):
        place(x, gulp(rng, rng.uniform(220, 520), .35), rng.uniform(.15, .95))
    return fade(x, .001, .15)


@sound("water.dive", 2, lufs=-19, range=50, caption="[dives]")
def _(rng):
    """The surface closes overhead: the brightness goes and bubbles are left."""
    sec = 1.5
    x = sweep(rng.standard_normal(n(sec)), "lp", curve(sec, (0, 4200), (.25, 900), (sec, 220)), .7) * curve(sec, (0, 0), (.03, 1), (.3, .5), (sec, 0))
    for _i in range(26):
        at = rng.uniform(.05, 1.35)
        place(x, gulp(rng, rng.uniform(240, 700), .5 * (1 - at / 1.6)), at)
    return fade(x, .002, .2)


@sound("water.surface", 2, lufs=-19, range=50, caption="[surfaces]")
def _(rng):
    x = np.zeros(n(1.3))
    place(x, whoosh(rng, .3, 250, 2600, .8, .85), 0, .7)
    place(x, splash(rng, 1.0, 2.0), .2, 1)
    for i in range(7):                      # drops running off the shell
        place(x, gulp(rng, rng.uniform(700, 1300), .16), .5 + .1 * i + rng.uniform(0, .05))
    return fade(x, .002, .2)


@sound("water.stroke", 4, lufs=-29, jitter=.08, range=30)
def _(rng):
    x = np.zeros(n(.7))
    place(x, whoosh(rng, .6, 180, 850, .9, .4), 0, .9)
    place(x, splash(rng, .4, .8), .1, .3)
    return fade(x, .004, .1)


@sound("amb.underwater", 1, "Ambience", lufs=-27, jitter=0, range=0, loop=True, caption="[underwater]")
def _(rng):
    sec = 10.0
    x = filt(loop_noise(sec, rng, -5)[0], "lp", 260, circular=True)
    x = x / x.std() * loop_wander(sec, rng, 9, .5, 1) + .1 * (lambda w: w / w.std())(filt(loop_noise(sec, rng, -3)[0], "bp", 900, .6, True))
    for _i in range(34):
        at = rng.uniform(0, sec)
        for k in range(rng.integers(1, 4)):
            place(x, gulp(rng, rng.uniform(260, 620), rng.uniform(.4, 1.4)), (at + .08 * k) % sec, 1, wrap=True)
    return x
