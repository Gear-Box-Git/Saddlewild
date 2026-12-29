"""The Pale Antler: an old stag as big as a barn, with a stolen bell hung between its antlers.
Its breath is a bellows, its call is one low throat, and the bell answers whatever it does. Even beaten, it rings three notes and never the fourth."""
from catalog import sound
from dsp import *
from instruments import *
from voices import beast, jaw
from whitehorn import dark, rise

PA = dict(jitter=.03, range=100)
SWEEP_TELL, REAR_TELL, SNORT_TELL, SCRAPE_TELL, BELL_TELL = .75, 1.0, .9, 1.0, 1.1


def hung(rng, note=50, g=1.0, sec=1.6):
    """The bell in its antlers: whole, but packed with snow, so the ring is short and dark."""
    return g * filt(bell(hz(note), sec, rng, .5, .7, .5), "lp", 1500)


def bellow(rng, sec, a, b, amp=None, rate=20, size=2.3):
    """A stag's roar has a ragged floor and a hollow top."""
    e = curve(sec, (0, 0), (.08, 1), (sec * .7, .85), (sec, 0)) if amp is None else amp
    return beast(rng, sec, a, b, .8, rate, e, size, .35) + .3 * throat(sec, curve(sec, (0, a * 2), (sec, b * 2)), [(520, 140, 1), (1050, 200, .5)], rng, e, .3, .6, 31)


@sound("antler.idle", 2, lufs=-24, **PA)
def _(rng):
    x = np.zeros(n(1.8))
    place(x, whoosh(rng, .8, 120, 480, .8, .45), 0, .8)
    place(x, bellow(rng, .6, 56, 46, None, 12), .7, .6)
    place(x, hung(rng, 50, .15), .4 + rng.uniform(0, .2))
    return fade(x, .01, .1)


@sound("antler.alert", 1, lufs=-13, caption="[The Pale Antler lifts its head]", jitter=.02, range=140)
def _(rng):
    """One stroke of the bell, a silence, then the roar."""
    x = np.zeros(n(2.6))
    place(x, hung(rng, 50, .55, 2.0), 0)
    e = curve(1.6, (0, 0), (.25, 1), (1.1, .9), (1.6, 0))
    place(x, bellow(rng, 1.6, 66, 104, e, curve(1.6, (0, 15), (.7, 32), (1.6, 16))), .75)
    return fade(dark(x), .001, .12)


@sound("antler.roar", 2, lufs=-12, caption="[The Pale Antler is furious]", jitter=.02, range=140)
def _(rng):
    x = np.zeros(n(2.1))
    e = curve(1.8, (0, 0), (.06, 1), (1.2, .9), (1.8, 0))
    place(x, bellow(rng, 1.8, 124, 70, e, curve(1.8, (0, 40), (1.8, 15)), 1.9), 0)
    for i, note in enumerate((50, 45, 47)):
        place(x, hung(rng, note, .3), .15 + .4 * i)
    return fade(x, .002, .12)


@sound("antler.windup", 2, lufs=-16, tell=SWEEP_TELL, caption="[The Pale Antler swings its head]", jitter=.02, range=90)
def _(rng):
    sec = SWEEP_TELL
    return fade(dark(bellow(rng, sec, 58, 124, rise(sec, .4), curve(sec, (0, 14), (sec, 36))) + .35 * whoosh(rng, sec, 180, 1000, 1.1, .93)), .003, .02)


@sound("antler.rear", 2, lufs=-15, tell=REAR_TELL, caption="[The Pale Antler rears]", jitter=.02, range=110)
def _(rng):
    """Breath going up and up, and the bell swinging back as the hooves leave the ground."""
    sec = REAR_TELL
    x = bellow(rng, sec, 46, 108, rise(sec, .3), curve(sec, (0, 9), (sec, 28))) + .5 * whoosh(rng, sec, 150, 1100, .9, .92)
    return fade(dark(x + .12 * hung(rng, 50)[:n(sec)] * rise(sec, .4)), .003, .02)


@sound("antler.snort", 2, lufs=-16, tell=SNORT_TELL, caption="[The Pale Antler snorts frost]", jitter=.02, range=100)
def _(rng):
    """Two short snorts and a long one: look up, or look out."""
    sec = SNORT_TELL
    x = .5 * bellow(rng, sec, 60, 92, rise(sec, .2), 18)
    for at, d, g in (0, .16, .4), (.22, .16, .55), (.44, sec - .45, 1.1):
        flap = .6 + .4 * np.sin(np.linspace(0, TAU * 28 * d, n(d)))
        place(x, filt(rng.standard_normal(n(d)), "bp", 560, .8) * flap * curve(d, (0, 0), (d * .8, 1), (d, 0)), at, g)
    return fade(dark(x), .003, .02)


@sound("antler.scrape", 2, lufs=-15, tell=SCRAPE_TELL, caption="[The Pale Antler paws the ice]", jitter=.02, range=110)
def _(rng):
    """Three rakes of a hoof on ice, each harder: it is about to run, or to tear the ground open."""
    sec = SCRAPE_TELL
    x = .8 * bellow(rng, sec, 50, 116, rise(sec, .25), curve(sec, (0, 11), (sec, 34)))
    for i in range(3):
        place(x, whoosh(rng, .2, 240, 1100, 1, .6), .12 + .25 * i, .55 + .25 * i)
        place(x, scatter(rng, .16, 6, 0, (260, 1000), 1.4, .012), .22 + .25 * i, .3)
    return fade(dark(x), .003, .02)


@sound("antler.bell", 1, lufs=-14, tell=BELL_TELL, caption="[The stolen bell calls the ice]", jitter=.01, range=140)
def _(rng):
    """D, A, B, each louder, over a rising growl. Where the fourth should be, the ice gets up."""
    sec = BELL_TELL
    x = .6 * bellow(rng, sec, 52, 98, rise(sec, .2), curve(sec, (0, 12), (sec, 30)))
    e = curve(sec, (0, 1), (sec * .93, 1), (sec, 0))
    for i, note in enumerate((50, 45, 47)):
        place(x, hung(rng, note, .35 + .2 * i, 1.0), .02 + .34 * i)
    return fade(x[:n(sec)] * e, .002, .02)


@sound("antler.bite", 2, lufs=-14, **PA)
def _(rng):
    """Antlers landing: bone on whatever was there."""
    x = np.zeros(n(.7))
    place(x, whoosh(rng, .12, 260, 1300, 1, .7), 0, .5)
    place(x, cube(rng, 250, .2, .035), .04, 1.2)
    place(x, cube(rng, 390, .16, .024), .055, .8)
    place(x, drum(rng, 58, .55, .12, .8, 2.6), .045, 1.1)
    return fade(filt(x, "hp", 34), .001, .05)


@sound("antler.ring", 2, lufs=-13, range=100, jitter=.04)
def _(rng):
    """Both hooves come down and the crack runs outward."""
    x = np.zeros(n(1.5))
    place(x, drum(rng, 43, 1.0, .25, .9, 3.8), 0, 1.5)
    place(x, filt(rng.standard_normal(n(.4)), "lp", 480) * decay(.4, .08, .003), 0, 1)
    place(x, sweep(rng.standard_normal(n(1.2)), "bp", curve(1.2, (0, 300), (1.2, 900)), .9) * curve(1.2, (0, 1), (1.2, 0)), .04, .7)
    place(x, scatter(rng, 1.3, 26, .03, (320, 1300), 1.1, .014), 0, .55)
    return fade(x, .0003, .1)


@sound("antler.splat", 3, lufs=-17, range=75, jitter=.07)
def _(rng):
    """An icicle meets the floor."""
    x = np.zeros(n(.6))
    place(x, drum(rng, 96, .3, .06, .8, 2.3), 0, 1)
    place(x, filt(rng.standard_normal(n(.1)), "bp", 1300, .7) * decay(.1, .02), 0, .8)
    place(x, scatter(rng, .55, 14, 0, (420, 1600), 1.6, .012), 0, .9)
    return fade(x, .0005, .04)


@sound("antler.hurt", 3, lufs=-19, **PA)
def _(rng):
    return fade(bellow(rng, .32, rng.uniform(132, 150), 84, None, 40, 1.7))


@sound("antler.topple", 1, lufs=-13, caption="[The Pale Antler falls]", **PA)
def _(rng):
    """Hooves going out on ice, the fall, and the bell thrown about."""
    x = np.zeros(n(1.9))
    place(x, bellow(rng, .5, 176, 78, None, 32, 1.7), 0, .8)
    place(x, scatter(rng, .4, 9, 0, (260, 900), 1, .015), .05, .5)
    place(x, drum(rng, 40, .9, .24, .9, 3.4), .36, 1.4)
    place(x, scatter(rng, .9, 16, .02, (260, 1000), 1.5, .016), .36, .5)
    for i in range(3):
        place(x, hung(rng, (50, 45, 47)[i], .4 - .1 * i), .4 + .27 * i)
    return fade(x, .001, .1)


@sound("antler.defeat", 1, lufs=-13, caption="[The Pale Antler is beaten]", jitter=.01, range=140)
def _(rng):
    """The roar becomes a breath. Then the fall, and the bell: D, A, B, each slower than the last."""
    x = np.zeros(n(4.6))
    sec = 1.5
    place(x, bellow(rng, sec, 118, 46, curve(sec, (0, 0), (.05, 1), (.8, .7), (sec, 0)), curve(sec, (0, 36), (sec, 7))), 0)
    place(x, whoosh(rng, .8, 130, 460, .8, .3), 1.1, .6)
    place(x, drum(rng, 38, 1.0, .28, .9, 3.6), 1.65, 1.5)
    place(x, scatter(rng, 1.0, 18, .02, (240, 900), 1.5, .018), 1.65, .5)
    for i, note in enumerate((50, 45, 47)):
        place(x, hung(rng, note, .6 - .12 * i, 1.7), 1.75 + .5 * i + .06 * i * i)
    return fade(x, .001, .3)
