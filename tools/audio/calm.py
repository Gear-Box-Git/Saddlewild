"""Calming, and the moves any creature may borrow: digging, bursting out, a guard giving way."""
from catalog import sound
from dsp import *
from instruments import *


def hum(rng, sec, m, slide):
    """A person humming with closed lips: a round tone, a little breath, vibrato that comes late."""
    t = tt(sec)
    f = hz(m) * (1 + (slide - 1) * np.exp(-t / .06)) * (1 + np.clip((t - .3) / .4, 0, 1) * .006 * np.sin(TAU * 4.8 * t))
    e = curve(sec, (0, 0), (.09, 1), (sec * .7, .8), (sec, 0))
    return throat(sec, f, [(330, 170, 1), (900, 260, .16)], rng, e, .05, 0, tilt=1.5, jitter=.003)


@sound("calm.hum", 2, lufs=-22, jitter=0, range=45, caption="[humming]")
def _(rng):
    """The bell call, D A B, and the silence where the fourth bell should be."""
    x = np.zeros(n(2.3))
    for at, sec, m, s in ((0, .62, 62, .97), (.6, .62, 69, .93), (1.2, .95, 71, .97)):
        place(x, hum(rng, sec, m, s), at, .9)
        place(x, bell(hz(m + 12), 1, rng, .5, .3, .02), at + .02, .12)
    return fade(x, .01, .1)


@sound("calm.done", 1, lufs=-18, jitter=0, range=70, caption="[the beast is calm]")
def _(rng):
    """Two low bells home on D, and a long breath let go. Not the fourth bell: that is kept for the end of the story."""
    x = np.zeros(n(2.6))
    for at, m, g in ((0, 69, .5), (.16, 74, .7), (.16, 62, .5), (.2, 78, .25)):
        place(x, bell(hz(m), 2.3, rng, 1, .5, .06), at, g)
    place(x, filt(rng.standard_normal(n(.9)), "bp", 700, .8) * curve(.9, (0, 0), (.25, 1), (.9, 0)), .3, .16)
    return fade(x, .002, .4)


@sound("foe.dig", 2, lufs=-19, range=45, caption="[something digs under the ground]")
def _(rng):
    sec = 1.7
    x = filt(rng.standard_normal(n(sec)), "lp", 260, .9) * curve(sec, (0, 0), (.08, 1), (1.3, .7), (sec, 0)) * (1 + .5 * np.sin(TAU * 11 * tt(sec)))
    place(x, scatter(rng, 1.5, 26, 0, (180, 620), 1, .02), .03, .9)
    return fade(x, .004, .1)


@sound("foe.erupt", 2, lufs=-16, range=60, caption="[the ground bursts]")
def _(rng):
    x = np.zeros(n(.95))
    place(x, drum(rng, 58, .55, .15, .5, 2.6), 0, 1)
    place(x, filt(rng.standard_normal(n(.4)), "lp", 900) * decay(.4, .08, .002), 0, .5)
    place(x, scatter(rng, .8, 22, 0, (260, 1100), 1.6, .018), .02, .7)
    return fade(x, .001, .1)


@sound("foe.guard_break", 2, lufs=-15, range=60, caption="[guard breaks]")
def _(rng):
    """A crack, then pieces."""
    x = np.zeros(n(.9))
    place(x, cube(rng, 420, .16, .03), 0, 1)
    place(x, cube(rng, 640, .14, .025), .015, .9)
    place(x, filt(rng.standard_normal(n(.12)), "hp", 1500) * decay(.12, .018, .0008), 0, .7)
    place(x, drum(rng, 80, .35, .09, .5, 2.2), 0, .7)
    place(x, scatter(rng, .75, 16, .02, (500, 1700), 1.5, .016), .06, .6)
    return fade(x, .001, .08)
