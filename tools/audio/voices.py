"""Creature voices. The Emberjack is a warm, high, quick fox-runner; its calls land on notes of the score (D, F#, A).
Snappers are low, wet and hard-edged, so friend and foe are never confused by ear alone."""
from catalog import sound
from dsp import *
from instruments import *


# ---- Emberjack --------------------------------------------------------------------------------------------------

def yip(rng, sec, a, top, b, breath=.10, rough=0.0, open_=1.0):
    """One bark-chirp: the mouth opens and shuts, so the formants rise and fall with it."""
    f = curve(sec, (0, a), (sec * .35, top), (sec, b))
    m = curve(sec, (0, .6), (sec * .4, open_), (sec, .65))
    e = curve(sec, (0, 0), (min(.02, sec * .2), 1), (sec * .55, .8), (sec, 0))
    return fade(throat(sec, f, [(1150 * m, 260, 1), (2300 * m, 380, .7), (4100, 600, .28)], rng, e, breath, rough, 75, .9, .008), .002, .02)


def huff(rng, sec, fc=1500, g=1.0):
    return g * fade(filt(rng.standard_normal(n(sec)), "bp", fc, .9) * curve(sec, (0, 0), (sec * .3, 1), (sec, 0)))


EJ = dict(jitter=.03, range=60)


@sound("emberjack.idle", 4, lufs=-26, caption="[Emberjack chirrs]", **EJ)
def _(rng):
    """A soft rolled chirr through the nose, then a breath."""
    sec = rng.uniform(.4, .55)
    f = curve(sec, (0, hz(66)), (sec * .5, hz(69) * rng.uniform(.97, 1.03)), (sec, hz(64)))
    x = np.zeros(n(sec + .3))
    e = np.hanning(n(sec)) ** .7
    place(x, throat(sec, f, [(780, 200, 1), (1900, 320, .3)], rng, e, .12, .85, rng.uniform(23, 28), 1.3), 0)
    place(x, huff(rng, .22, 1300, .25), sec + .02)
    return fade(x)


@sound("emberjack.happy", 3, lufs=-20, caption="[Emberjack yips happily]", **EJ)
def _(rng):
    x = np.zeros(n(.75))
    at = 0
    for i in range(3):
        top = hz((78, 81, 86)[i])
        d = .11 + .03 * i
        place(x, yip(rng, d, top * .75, top, top * .86), at, .75 + .12 * i)
        at += d + rng.uniform(.035, .06)
    return fade(x)


@sound("emberjack.answer", 2, lufs=-17, caption="[Emberjack answers]", jitter=.01, range=120)
def _(rng):
    """Reply to player.whistle: two notes, A then D, the interval the whistle asks with."""
    x = np.zeros(n(.95))
    place(x, yip(rng, .17, hz(76), hz(81), hz(79)), 0, .8)
    place(x, yip(rng, .48, hz(81), hz(86), hz(84), .08, .12, 1.12), .22, 1)
    return fade(x)


@sound("emberjack.charge", 2, lufs=-15, caption="[Emberjack barks]", **EJ)
def _(rng):
    x = np.zeros(n(.7))
    place(x, yip(rng, .5, hz(66), hz(76), hz(69), .3, .5, 1.25), 0)
    f = curve(.5, (0, 130), (.15, 190), (.5, 120))
    place(x, throat(.5, f, [(600, 200, 1), (1300, 300, .6)], rng, curve(.5, (0, 0), (.05, 1), (.5, 0)), .2, .6, 48), 0, .55)
    return fade(x)


@sound("emberjack.tired", 2, lufs=-22, caption="[Emberjack pants]", **EJ)
def _(rng):
    x = np.zeros(n(1.35))
    for i in range(4):
        place(x, huff(rng, .13, 1900, .8), .27 * i)
        place(x, huff(rng, .12, 1150, .55), .27 * i + .135)
    f = curve(.4, (0, hz(74)), (.4, hz(67)))
    place(x, throat(.4, f, [(900, 220, 1), (2100, 320, .35)], rng, np.hanning(n(.4)), .15), .9, .6)
    return fade(x)


@sound("emberjack.hurt", 3, lufs=-18, caption="[Emberjack hurt]", **EJ)
def _(rng):
    return yip(rng, rng.uniform(.24, .3), hz(85) * rng.uniform(.97, 1.03), hz(83), hz(70), .2, .3, 1.1)


@sound("emberjack.retreat", 1, lufs=-18, caption="[Emberjack retreats]", **EJ)
def _(rng):
    """Three falling whines. Sad, not a death: it ends on a breath."""
    x = np.zeros(n(1.7))
    for i, (a, b) in enumerate(((81, 76), (78, 73), (76, 69))):
        d = .28 + .09 * i
        f = curve(d, (0, hz(a)), (d, hz(b)))
        place(x, throat(d, f, [(1000, 240, 1), (2200, 350, .4)], rng, np.hanning(n(d)) ** .7, .14), .36 * i + .02 * i * i, 1 - .15 * i)
    place(x, huff(rng, .35, 1000, .4), 1.3)
    return fade(x)


# ---- snappers ---------------------------------------------------------------------------------------------------

def croak(rng, sec, a, b, size=1.0, rough=.8, rate=34, amp=None, breath=.18):
    """Pulsed low call from a wide mouth. Bigger size means lower formants."""
    f = curve(sec, (0, a), (sec, b))
    e = curve(sec, (0, 0), (.03, 1), (sec * .7, .8), (sec, 0)) if amp is None else amp
    fm = [(420 / size, 110, 1), (980 / size, 170, .8), (2100 / size, 280, .3)]
    return throat(sec, f, fm, rng, e, breath, rough, rate, .8, .02, .35)


def jaw(rng, f=620, g=1.0):
    """Jaws shutting: two hard knocks nearly together and a wet slap."""
    x = np.zeros(n(.16))
    place(x, cube(rng, f, .12, .02), 0, 1)
    place(x, cube(rng, f * 1.43, .1, .014), .007, .8)
    place(x, filt(rng.standard_normal(n(.07)), "bp", 1700, .8) * decay(.07, .013), 0, .5)
    return g * x


SN = dict(jitter=.07, range=35)


@sound("snapper.idle", 3, lufs=-28, **SN)
def _(rng):
    x = np.zeros(n(.6))
    place(x, croak(rng, .3, 105, 88, 1, .95, rng.uniform(17, 22)), 0)
    for i in range(rng.integers(1, 3)):
        place(x, jaw(rng, rng.uniform(560, 720), .3), .34 + .09 * i)
    return fade(x)


@sound("snapper.alert", 2, lufs=-20, caption="[snapper calls the pack]", **SN)
def _(rng):
    x = np.zeros(n(.7))
    place(x, croak(rng, .2, 130, 185, 1, .6, 40), 0, .8)
    place(x, croak(rng, .36, 150, 235, .9, .6, 44), .25)
    return fade(x)


SNAPPER_TELL, SPITTER_TELL, BRUISER_TELL = .5, .7, .9


@sound("snapper.windup", 2, lufs=-20, tell=SNAPPER_TELL, caption="[snapper winds up]", jitter=.02, range=35)
def _(rng):
    """Rising rattle that quickens and stops dead where the bite lands."""
    sec = SNAPPER_TELL
    e = curve(sec, (0, 0), (.06, .5), (sec * .9, 1), (sec, .0))
    x = croak(rng, sec, 95, 230, .95, .9, curve(sec, (0, 16), (sec, 46)), e)
    return fade(x + .25 * whoosh(rng, sec, 500, 2600, 1.5, .93), .003, .02)


@sound("snapper.bite", 3, lufs=-18, **SN)
def _(rng):
    x = np.zeros(n(.26))
    place(x, whoosh(rng, .09, 600, 2600, 1, .7), 0, .4)
    place(x, jaw(rng, rng.uniform(560, 680)), .05)
    return fade(x)


@sound("snapper.hurt", 3, lufs=-21, **SN)
def _(rng):
    return fade(croak(rng, .2, rng.uniform(250, 290), 150, .85, .35, 60))


@sound("snapper.defeat", 2, lufs=-19, caption="[snapper defeated]", **SN)
def _(rng):
    sec = .55
    x = croak(rng, sec, 260, 70, 1, .85, curve(sec, (0, 50), (sec, 12)))
    return fade(x, .002, .05)


@sound("spitter.windup", 2, lufs=-20, tell=SPITTER_TELL, caption="[spitter gurgles]", jitter=.02, range=45)
def _(rng):
    """Gargle filling up: unlike the snapper's rattle, it bubbles."""
    sec = SPITTER_TELL
    x = .5 * croak(rng, sec, 120, 175, 1.1, .5, 25, curve(sec, (0, 0), (.1, .5), (sec * .92, 1), (sec, 0)))
    for i in range(16):
        u = (i / 16) ** .8
        f, d = 300 + 650 * u, .055
        place(x, tone(d, f, f * 1.7, d) * np.hanning(n(d)), u * (sec - .06), .35 + .5 * u)
    return fade(x, .003, .02)


@sound("spitter.spit", 2, lufs=-20, **SN)
def _(rng):
    x = whoosh(rng, .24, 500, 3000, 1, .15)
    place(x, tone(.12, 700, 240, .03) * decay(.12, .03), 0, 1)
    return fade(x)


@sound("spitter.splat", 3, lufs=-20, **SN)
def _(rng):
    x = splash(rng, .4, 1.1)
    place(x, drum(rng, 130, .16, .035, .4), 0, .8)
    return fade(x, .0005)


@sound("bruiser.windup", 2, lufs=-17, tell=BRUISER_TELL, caption="[bruiser rears up]", jitter=.02, range=60)
def _(rng):
    """Deep indrawn growl climbing to a held note: heavy, so get out of the way."""
    sec = BRUISER_TELL
    e = curve(sec, (0, 0), (.15, .45), (sec * .92, 1), (sec, 0))
    x = croak(rng, sec, 58, 118, 1.7, .75, curve(sec, (0, 11), (sec, 34)), e, .25)
    return fade(x + .35 * whoosh(rng, sec, 200, 1100, 1, .93), .003, .02)


@sound("bruiser.slam", 2, lufs=-13, range=70, jitter=.05)
def _(rng):
    x = np.zeros(n(.95))
    place(x, drum(rng, 43, .9, .22, .8, 3.8), 0, 1.4)
    place(x, filt(rng.standard_normal(n(.4)), "lp", 420) * decay(.4, .09, .003), 0, 1)
    place(x, scatter(rng, .9, 12, .05, (240, 900), 1.5, .02), 0, .45)
    return fade(x, .0003, .1)


# ---- Mother Snapper ---------------------------------------------------------------------------------------------
# The snapper's croak from a body the size of a cart, over a chest rumble, with the cracked bell on her tail swinging behind.

MS = dict(jitter=.03, range=90)
SNAP_TELL, REAR_TELL, GURGLE_TELL, CALL_TELL = .72, 1.0, .9, 1.1


def cracked(rng, g=1.0):
    """A bell with a split in it: two strokes a quarter-tone apart that beat against each other, and a rattle."""
    x = bell(hz(50), 1.3, rng, .35, 1.2, .8) + .8 * bell(hz(50.55), 1.3, rng, .28, 1.2, .5)
    place(x, scatter(rng, .3, 6, 0, (900, 2100), 1.2, .008), .004, .3)
    return g * x


def beast(rng, sec, a, b, rough=.8, rate=26, amp=None, size=2.1, breath=.3):
    x = croak(rng, sec, a, b, size, rough, rate, amp, breath)
    e = np.ones(n(sec)) if amp is None else amp
    low = filt(rng.standard_normal(n(sec)), "lp", 170) * e
    return filt(x + 1.6 * low * (1 + .7 * np.sin(phase(np.full(n(sec), 23.0)))), "hp", 32)


@sound("mother.idle", 2, lufs=-24, **MS)
def _(rng):
    x = np.zeros(n(1.7))
    place(x, beast(rng, .8, 62, 50, .95, rng.uniform(11, 14)), 0)
    place(x, cracked(rng, .16), .5 + rng.uniform(0, .15))
    return fade(x, .01, .1)


@sound("mother.alert", 1, lufs=-13, caption="[Mother Snapper roars]", jitter=.02, range=140)
def _(rng):
    """The snapper pack call, twice as slow and an octave and a half down: a grunt, then the long rising roar."""
    x = np.zeros(n(2.2))
    place(x, beast(rng, .32, 70, 92, .7, 30), 0, .7)
    e = curve(1.5, (0, 0), (.12, 1), (.9, .9), (1.5, 0))
    place(x, beast(rng, 1.5, 82, 128, .85, curve(1.5, (0, 24), (.6, 38), (1.5, 18)), e, 1.8), .42)
    place(x, throat(1.4, curve(1.4, (0, 240), (.4, 330), (1.4, 190)), [(700, 200, 1), (1500, 300, .5)], rng, curve(1.4, (0, 0), (.2, 1), (1.4, 0)), .35, .9, 41), .46, .35)
    place(x, cracked(rng, .2), .5)
    return fade(x, .002, .1)


@sound("mother.roar", 2, lufs=-12, caption="[Mother Snapper is furious]", jitter=.02, range=140)
def _(rng):
    x = np.zeros(n(2.0))
    e = curve(1.7, (0, 0), (.06, 1), (1.1, .95), (1.7, 0))
    place(x, beast(rng, 1.7, 118, 74, .95, curve(1.7, (0, 44), (1.7, 17)), e, 1.7), 0)
    place(x, throat(1.6, curve(1.6, (0, 380), (.3, 430), (1.6, 210)), [(850, 220, 1), (1700, 320, .6)], rng, curve(1.6, (0, 0), (.08, 1), (1.6, 0)), .4, .95, 47), .02, .45)
    for i in range(3):
        place(x, cracked(rng, .22), .2 + .33 * i)
    return fade(x, .002, .1)


@sound("mother.windup", 2, lufs=-16, tell=SNAP_TELL, caption="[Mother Snapper winds up]", jitter=.02, range=90)
def _(rng):
    """The pack's rising rattle, big: it still stops dead where the bite lands."""
    sec = SNAP_TELL
    e = curve(sec, (0, 0), (.06, .45), (sec * .92, 1), (sec, 0))
    return fade(beast(rng, sec, 52, 138, .9, curve(sec, (0, 12), (sec, 40)), e, 1.6) + .3 * whoosh(rng, sec, 250, 1500, 1.3, .94), .003, .02)


@sound("mother.rear", 2, lufs=-15, tell=REAR_TELL, caption="[Mother Snapper rears]", jitter=.02, range=100)
def _(rng):
    """One long indrawn breath up to a held note, then nothing: she is at the top of it."""
    sec = REAR_TELL
    e = curve(sec, (0, 0), (.2, .35), (sec * .9, 1), (sec, 0))
    x = beast(rng, sec, 44, 96, .7, curve(sec, (0, 9), (sec, 30)), e, 2.0, .4)
    return fade(x + .55 * whoosh(rng, sec, 160, 1300, .9, .92) + .1 * cracked(rng)[:n(sec)] * e, .003, .02)


@sound("mother.gurgle", 2, lufs=-16, tell=GURGLE_TELL, caption="[Mother Snapper gurgles]", jitter=.02, range=90)
def _(rng):
    """The spitter's gargle from a barrel instead of a cup."""
    sec = GURGLE_TELL
    x = .5 * beast(rng, sec, 60, 92, .5, 18, curve(sec, (0, 0), (.1, .5), (sec * .92, 1), (sec, 0)))
    for i in range(20):
        u = (i / 20) ** .8
        f, d = 150 + 380 * u, .085
        place(x, tone(d, f, f * 1.8, d) * np.hanning(n(d)), u * (sec - .09), .45 + .6 * u)
    return fade(x, .003, .02)


@sound("mother.call", 1, lufs=-14, tell=CALL_TELL, caption="[Mother Snapper calls her young]", jitter=.02, range=120)
def _(rng):
    """Four quickening barks, each higher, like the pack call: come here."""
    x = np.zeros(n(CALL_TELL))
    for i, at in enumerate((0, .32, .58, .8)):
        d = .29 - .01 * i
        place(x, beast(rng, d, 78 + 14 * i, 104 + 22 * i, .7, 34 + 4 * i, size=1.7), at, .55 + .15 * i)
    return fade(x, .003, .02)


@sound("mother.bite", 2, lufs=-14, **MS)
def _(rng):
    x = np.zeros(n(.6))
    place(x, whoosh(rng, .1, 300, 1500, 1, .7), 0, .4)
    place(x, jaw(rng, rng.uniform(300, 350)), .04, 1)
    place(x, drum(rng, 62, .5, .11, .8, 2.6), .045, 1)
    return fade(x, .001, .05)


@sound("mother.hurt", 3, lufs=-19, **MS)
def _(rng):
    return fade(beast(rng, .3, rng.uniform(140, 160), 88, .5, 42, size=1.5))


@sound("mother.topple", 1, lufs=-13, caption="[Mother Snapper topples]", **MS)
def _(rng):
    """Feet lost, a heavy fall, and her bell clanking after it."""
    x = np.zeros(n(1.7))
    place(x, beast(rng, .5, 190, 74, .6, 30, size=1.5), 0, .8)
    place(x, drum(rng, 40, .9, .24, .9, 3.4), .3, 1.3)
    place(x, scatter(rng, .9, 14, .05, (200, 800), 1.5, .02), .3, .5)
    for i in range(3):
        place(x, cracked(rng, .4 - .1 * i), .34 + .27 * i)
    return fade(x, .001, .1)


@sound("mother.defeat", 1, lufs=-13, caption="[Mother Snapper is beaten]", jitter=.01, range=140)
def _(rng):
    """A roar that runs out of breath, the fall, and the bell coming to rest."""
    x = np.zeros(n(4.0))
    sec = 1.35
    place(x, beast(rng, sec, 128, 46, .9, curve(sec, (0, 40), (sec, 8)), curve(sec, (0, 0), (.05, 1), (.7, .8), (sec, 0)), 1.7), 0)
    place(x, drum(rng, 38, 1.0, .28, .9, 3.6), 1.4, 1.5)
    place(x, scatter(rng, 1.0, 16, .05, (200, 800), 1.5, .02), 1.4, .5)
    for i in range(4):
        place(x, cracked(rng, .5 - .11 * i), 1.45 + .38 * i + .03 * i * i)
    return fade(x, .001, .3)


@sound("mother.ring", 2, lufs=-13, range=90, jitter=.04)
def _(rng):
    """Her weight comes down, and the wave rolls away from it."""
    x = np.zeros(n(1.5))
    place(x, drum(rng, 41, 1.0, .26, .9, 3.8), 0, 1.5)
    place(x, filt(rng.standard_normal(n(.4)), "lp", 420) * decay(.4, .09, .003), 0, 1)
    place(x, sweep(rng.standard_normal(n(1.3)), "bp", curve(1.3, (0, 260), (1.3, 700)), .9) * curve(1.3, (0, 1), (1.3, 0)), .04, .8)
    place(x, scatter(rng, 1.3, 20, .05, (240, 900), 1.1, .02), 0, .45)
    return fade(x, .0003, .1)


@sound("mother.splat", 3, lufs=-17, range=70, jitter=.07)
def _(rng):
    x = splash(rng, .7, 1.8)
    place(x, drum(rng, 82, .3, .07, .6), 0, 1)
    return fade(x, .0005)
