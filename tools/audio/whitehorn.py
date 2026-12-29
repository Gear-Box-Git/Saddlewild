"""Voices of the Whitehorn. Everything up here speaks through something cold: ice, a scarf, a bell with snow in it.
The wolf's howl lands on the notes of the bell call and stops where the fourth should be."""
from catalog import sound
from dsp import *
from instruments import *
from voices import clank, croak, beast, grunt, jaw, shout

WH = dict(jitter=.05, range=48)
BITE_TELL, HOWL_TELL, LANCE_TELL, BOW_TELL, KICK_TELL, SLAM_TELL, HEAVE_TELL = .5, 1.0, .8, .75, .45, .9, 1.0


def rise(sec, start=.35, held=.92):
    """The shape of every warning: there at once, loudest just before the blow, then nothing."""
    return curve(sec, (0, 0), (.05, start), (sec * held, 1), (sec, 0))


def dark(x, fc=1100):
    """Takes the hiss off a warning, so that a foe is never as bright as a friend."""
    return filt(x, "lp", fc)


# ---- fraught wolf: a long throat, pulsed low ------------------------------------------------------------------------

def howl(rng, sec, notes, amp=None):
    """A wolf's call on given notes, dull at the top so that it stays among the foes."""
    step = sec / len(notes)
    pts = [(0, hz(notes[0]) * .8)] + [(step * (i + .35), hz(q)) for i, q in enumerate(notes)] + [(sec, hz(notes[-1]) * .82)]
    e = curve(sec, (0, 0), (.08, .8), (sec * .6, 1), (sec, 0)) if amp is None else amp
    return filt(throat(sec, curve(sec, *pts), [(400, 130, 1), (820, 180, .5)], rng, e, .16, .35, 27, 1.5, .008, .2), "lp", 1300)


@sound("wolf.idle", 3, lufs=-28, **WH)
def _(rng):
    """Panting, and the bell on its neck."""
    x = np.zeros(n(.95))
    for i in range(3):
        place(x, filt(rng.standard_normal(n(.15)), "bp", 620 - 90 * (i % 2), .8) * np.hanning(n(.15)), .22 * i, .5)
    place(x, croak(rng, .3, 92, 80, 1.5, .9, 24), .6, .5)
    place(x, clank(rng, .1), .3 + rng.uniform(0, .1))
    return fade(x)


@sound("wolf.alert", 2, lufs=-18, caption="[fraught wolf growls]", **WH)
def _(rng):
    x = np.zeros(n(1.0))
    place(x, croak(rng, .62, 84, 118, 1.6, .95, curve(.62, (0, 22), (.62, 36))), 0)
    place(x, croak(rng, .2, 210, 150, 1.1, .6, 44), .62, 1.1)
    place(x, clank(rng, .16), .6)
    return fade(dark(x), .003, .05)


@sound("wolf.windup", 3, lufs=-19, tell=BITE_TELL, caption="[wolf snarls]", jitter=.02, range=42)
def _(rng):
    sec = BITE_TELL
    return fade(dark(croak(rng, sec, 96, 205, 1.35, .95, curve(sec, (0, 26), (sec, 56)), rise(sec, .4), .3)), .003, .02)


@sound("wolf.howl", 2, lufs=-17, tell=HOWL_TELL, caption="[wolf howls to the pack]", jitter=.01, range=90)
def _(rng):
    """D, A, B: the call the bells used to make, two octaves down, cut off."""
    sec = HOWL_TELL
    return fade(howl(rng, sec, (50, 57, 59), rise(sec, .5, .88)) + .25 * croak(rng, sec, 74, 98, 1.7, .9, 24, rise(sec, .3)), .004, .03)


@sound("wolf.hurt", 3, lufs=-20, **WH)
def _(rng):
    return fade(croak(rng, .22, rng.uniform(290, 330), 190, 1.0, .4, 60))


@sound("wolf.defeat", 2, lufs=-18, caption="[fraught wolf beaten]", **WH)
def _(rng):
    x = np.zeros(n(1.2))
    place(x, croak(rng, .6, 300, 82, 1.2, .7, curve(.6, (0, 50), (.6, 13))), 0)
    place(x, drum(rng, 62, .4, .09, .6, 2.4), .48, .7)
    place(x, clank(rng, .4), .5)
    return fade(x, .002, .06)


# ---- ice shard: nobody inside, only ice under strain --------------------------------------------------------------------

def creak(rng, sec, lo, hi, count, amp):
    """Ice giving way: ticks that crowd together, each one a small dull knock, over a groan."""
    x = np.zeros(n(sec + .06))
    for i in range(count):
        u = 1 - (1 - i / count) ** 1.7
        f = lo + (hi - lo) * u
        place(x, tone(.05, f * rng.uniform(.9, 1.1), f * .8, .02) * decay(.05, .012), u * (sec - .05), .3 + .7 * u)
    return x[:n(sec)] + .9 * croak(rng, sec, lo * .28, hi * .24, 1.5, .95, curve(sec, (0, 14), (sec, 48)), amp, .1)


def crash(rng, sec=.6, g=1.0):
    """Lumps of it hitting the ground, kept dull so that it is not taken for a chime."""
    x = np.zeros(n(sec))
    place(x, scatter(rng, sec, 16, 0, (380, 1500), 1.6, .012), 0, 1)
    place(x, filt(rng.standard_normal(n(.12)), "bp", 1100, .7) * decay(.12, .022), 0, .8)
    return g * x


@sound("shard.idle", 3, lufs=-29, **WH)
def _(rng):
    x = np.zeros(n(.7))
    for i in range(3):
        place(x, tone(.09, rng.uniform(420, 700), 380, .04) * decay(.09, .02), .17 * i + rng.uniform(0, .05), .6)
    return fade(x + .2 * croak(rng, .7, 74, 66, 1.6, .95, 13), .003, .05)


@sound("shard.alert", 2, lufs=-20, caption="[ice cracks and stands up]", **WH)
def _(rng):
    x = np.zeros(n(.8))
    place(x, creak(rng, .45, 230, 640, 12, curve(.45, (0, 0), (.4, 1), (.45, .5))), 0)
    place(x, crash(rng, .4, .8), .42)
    return fade(dark(x), .002, .05)


@sound("shard.windup", 2, lufs=-20, tell=LANCE_TELL, caption="[ice shard creaks]", jitter=.02, range=42)
def _(rng):
    """Slow cracks, then quick ones, then it goes."""
    return fade(dark(creak(rng, LANCE_TELL, 210, 680, 20, rise(LANCE_TELL, .3))), .003, .02)


@sound("shard.hurt", 3, lufs=-21, **WH)
def _(rng):
    return fade(crash(rng, .22) + .5 * croak(rng, .22, 190, 130, 1.2, .9, 50))


@sound("shard.defeat", 3, lufs=-17, caption="[ice shard shatters]", **WH)
def _(rng):
    x = np.zeros(n(1.0))
    place(x, crash(rng, .9, 1.2), 0)
    place(x, drum(rng, 92, .3, .07, .7, 2.4), 0, .8)
    return fade(x, .0005, .06)


# ---- frost archer: a person in a scarf, and a bow --------------------------------------------------------------------------

def limb(rng, sec, count=11):
    """Bow wood taking the strain."""
    x = np.zeros(n(sec))
    for i in range(count):
        u = (i / count) ** .75
        place(x, cube(rng, 210 + 26 * i, .05, .009), u * (sec - .07), .08 + .04 * i)
    return x


@sound("archer.idle", 2, lufs=-29, **WH)
def _(rng):
    """Blows into cupped hands and stamps."""
    x = np.zeros(n(.95))
    for i in range(2):
        place(x, whoosh(rng, .22, 300, 800, .8, .4), .28 * i, .6)
    for i in range(2):
        place(x, drum(rng, 88, .15, .035, .5, 2), .66 + .15 * i, .5)
    return fade(x)


@sound("archer.alert", 2, lufs=-19, caption="[archer calls out]", **WH)
def _(rng):
    """Two notes, falling. The bandits rise at the end; these do not."""
    x = np.zeros(n(.75))
    place(x, shout(rng, .2, 170, 205, 190, None, 1.1), 0, .9)
    place(x, shout(rng, .36, 160, 172, 118), .25)
    return fade(x)


@sound("archer.draw", 3, lufs=-20, tell=BOW_TELL, caption="[bow creaks]", jitter=.02, range=55)
def _(rng):
    sec = BOW_TELL
    return fade(dark(limb(rng, sec) + .55 * whoosh(rng, sec, 170, 560, 1.1, .92) + .5 * shout(rng, sec, 98, 112, 140, rise(sec, .2), .8)), .003, .02)


@sound("archer.windup", 2, lufs=-20, tell=KICK_TELL, caption="[archer steps in to kick]", jitter=.02, range=36)
def _(rng):
    sec = KICK_TELL
    return fade(dark(shout(rng, sec, 112, 150, 190, rise(sec, .35), 1.0) + .3 * whoosh(rng, sec, 220, 800, 1.2, .92)), .003, .02)


@sound("archer.shoot", 3, lufs=-19, **WH)
def _(rng):
    x = np.zeros(n(.4))
    place(x, drum(rng, 150, .2, .035, .9, 1.7), 0, 1)
    place(x, whoosh(rng, .28, 400, 1700, 1.2, .2), .01, .7)
    return fade(x, .001)


@sound("archer.hurt", 3, lufs=-21, **WH)
def _(rng):
    return fade(shout(rng, .2, rng.uniform(190, 215), 220, 150, None, 1.1))


@sound("archer.defeat", 2, lufs=-19, caption="[archer beaten]", **WH)
def _(rng):
    x = np.zeros(n(1.0))
    place(x, shout(rng, .5, 200, 190, 92), 0)
    place(x, drum(rng, 66, .35, .08, .6, 2.3), .42, .8)
    place(x, limb(rng, .3, 5), .5, .9)
    return fade(x, .002, .05)


# ---- snow ogre: a hill with a chest ------------------------------------------------------------------------------------------

OG = dict(jitter=.04, range=70)


@sound("ogre.idle", 2, lufs=-26, **OG)
def _(rng):
    """A long breath, and a grumble at the end of it."""
    x = np.zeros(n(1.5))
    place(x, whoosh(rng, .7, 120, 420, .8, .5), 0, .7)
    place(x, beast(rng, .7, 58, 46, .9, 13, size=2.2), .7, .9)
    return fade(x, .01, .08)


@sound("ogre.alert", 2, lufs=-15, caption="[snow ogre bellows]", jitter=.03, range=100)
def _(rng):
    x = np.zeros(n(1.5))
    place(x, beast(rng, .28, 74, 88, .7, 26, size=2.0), 0, .7)
    e = curve(1.05, (0, 0), (.1, 1), (.7, .85), (1.05, 0))
    place(x, beast(rng, 1.05, 92, 66, .85, curve(1.05, (0, 34), (1.05, 15)), e, 1.8), .34)
    return fade(dark(x), .003, .08)


@sound("ogre.windup", 2, lufs=-17, tell=SLAM_TELL, caption="[ogre raises its fists]", jitter=.02, range=70)
def _(rng):
    sec = SLAM_TELL
    return fade(dark(beast(rng, sec, 50, 112, .8, curve(sec, (0, 10), (sec, 32)), rise(sec, .4), 2.0, .4) + .35 * whoosh(rng, sec, 160, 900, 1, .93)), .003, .02)


@sound("ogre.heave", 2, lufs=-17, tell=HEAVE_TELL, caption="[ogre tears up a boulder]", jitter=.02, range=80)
def _(rng):
    """Frozen ground coming loose, then the effort of the lift."""
    sec = HEAVE_TELL
    x = beast(rng, sec, 56, 104, .7, curve(sec, (0, 18), (sec, 30)), rise(sec, .25), 1.9, .35)
    place(x, scatter(rng, .4, 12, 0, (200, 760), 1.3, .018), .12, .7)
    place(x, drum(rng, 58, .3, .07, .5, 2.2), .1, .5)
    return fade(dark(x), .003, .02)


@sound("ogre.hurt", 3, lufs=-19, **OG)
def _(rng):
    return fade(beast(rng, .3, rng.uniform(130, 150), 84, .5, 38, size=1.7))


@sound("ogre.defeat", 2, lufs=-15, caption="[snow ogre beaten]", jitter=.02, range=90)
def _(rng):
    x = np.zeros(n(2.0))
    sec = .95
    place(x, beast(rng, sec, 124, 44, .85, curve(sec, (0, 34), (sec, 8)), None, 1.9), 0)
    place(x, drum(rng, 40, .9, .24, .9, 3.4), .9, 1.4)
    place(x, filt(rng.standard_normal(n(.7)), "lp", 500) * decay(.7, .16, .01), .92, .7)
    place(x, scatter(rng, .8, 12, .05, (220, 820), 1.5, .02), .92, .4)
    return fade(x, .002, .12)
