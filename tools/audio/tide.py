"""Creatures of the Belltide Sea, and Tidemaw. Shells knock, the drowned speak through water, seals keep their own bark under the
fraught ones' pulse, and everything stays darker than a mount's call."""
from catalog import sound
from dsp import *
from instruments import *
from voices import beast, clank, cracked, croak, jaw


def bubbles(rng, sec, count, lo, hi, d=.06, g=1.0, grow=True):
    """Rising bubbles that quicken towards the end."""
    x = np.zeros(n(sec))
    for i in range(count):
        u = (i / count) ** (.7 if grow else 1)
        f = lo + (hi - lo) * u * rng.uniform(.8, 1.1)
        place(x, tone(d, f, f * 1.7, d) * np.hanning(n(d)), u * max(.01, sec - d), g * (.35 + .6 * u))
    return x


def rattle(rng, sec, count, f, g=1.0, tau=.012):
    """Shell on shell, quickening."""
    x = np.zeros(n(sec))
    for i in range(count):
        u = (i / count) ** .65
        place(x, cube(rng, f * rng.uniform(.85, 1.2), .08, tau), u * (sec - .05), g * (.25 + .75 * u))
    return x


def rise(sec): return curve(sec, (0, 0), (sec * .12, .35), (sec * .92, 1), (sec, 0))


def drowned(rng, sec, a, b, amp=None, size=1.35, rough=.35, rate=12, wet=1.0):
    """A man's voice from inside a flooded helmet."""
    e = curve(sec, (0, 0), (.05, 1), (sec * .7, .8), (sec, 0)) if amp is None else amp
    f = curve(sec, (0, a), (sec, b))
    x = throat(sec, f, [(430 / size, 110, 1), (820 / size, 150, .7), (1900 / size, 260, .15)], rng, e, .12, rough, rate, 1.0, .012)
    x = filt(x, "lp", 1100)
    return x + wet * .5 * bubbles(rng, sec, int(16 * sec) + 2, 260, 620, .07, .6) * e


# ---- crabs ------------------------------------------------------------------------------------------------------
CB = dict(jitter=.06, range=38)


@sound("crab.idle", 3, lufs=-28, **CB)
def _(rng):
    x = np.zeros(n(.6))
    for i in range(rng.integers(3, 6)):
        place(x, cube(rng, rng.uniform(520, 820), .09, .012), .02 + .085 * i + rng.uniform(0, .02), rng.uniform(.4, 1))
    place(x, bubbles(rng, .3, 5, 400, 700, .05, .4), .25)
    return fade(x)


@sound("crab.alert", 2, lufs=-20, caption="[crab clacks a warning]", **CB)
def _(rng):
    x = np.zeros(n(.75))
    for i, at in enumerate((0, .16, .27, .36)):
        place(x, jaw(rng, 430 + 40 * i, .7 + .1 * i), at)
    place(x, croak(rng, .5, 95, 130, 1.4, .9, 26), .1, .5)
    return fade(filt(x, "lp", 2200))


@sound("crab.windup", 2, lufs=-20, tell=.55, caption="[crab opens its claw]", jitter=.02, range=38)
def _(rng):
    sec = .55
    x = rattle(rng, sec, 10, 460, .8) + .7 * croak(rng, sec, 80, 170, 1.4, .9, curve(sec, (0, 14), (sec, 40)), rise(sec))
    return fade(filt(x, "lp", 1900), .003, .02)


@sound("crab.drum", 2, lufs=-19, tell=.85, caption="[crab drums its legs]", jitter=.02, range=42)
def _(rng):
    """Legs drumming on the sand before it scuttles."""
    sec = .85
    x = np.zeros(n(sec))
    for i in range(14):
        u = (i / 14) ** .7
        place(x, drum(rng, 105, .1, .03, .35), u * (sec - .1), .3 + .7 * u)
    return fade(x + .35 * rattle(rng, sec, 12, 420), .001, .02)


@sound("crab.hurt", 3, lufs=-21, **CB)
def _(rng):
    x = np.zeros(n(.25))
    place(x, cube(rng, rng.uniform(380, 470), .16, .03), 0)
    place(x, croak(rng, .2, 230, 130, 1.2, .5, 55), .01, .6)
    return fade(x)


@sound("crab.defeat", 2, lufs=-19, caption="[crab defeated]", **CB)
def _(rng):
    x = np.zeros(n(.9))
    place(x, croak(rng, .4, 190, 62, 1.4, .9, curve(.4, (0, 44), (.4, 11))), 0)
    place(x, scatter(rng, .75, 11, 0, (300, 900), 1.4, .016), .12, .7)
    return fade(x, .002, .05)


# ---- hull crab: a boat's planks for a shell ---------------------------------------------------------------------
HC = dict(jitter=.05, range=60)


def plank(rng, sec, a, b, g=1.0):
    """Wet timber taking a strain: a stick-slip creak."""
    f = curve(sec, (0, a), (sec * .7, b), (sec, b * .9))
    p = phase(f)
    pulse = np.maximum(0, np.sin(p)) ** 12 - .1
    return g * filt(filt(pulse, "bp", 420, .8) + .5 * filt(pulse, "bp", 900, 1.5), "lp", 2000) * 3 * np.hanning(n(sec)) ** .4


@sound("hull.idle", 2, lufs=-26, **HC)
def _(rng):
    x = np.zeros(n(1.2))
    place(x, plank(rng, .7, rng.uniform(24, 30), 44), 0)
    place(x, bubbles(rng, .4, 6, 220, 420, .08, .5), .7)
    return fade(x, .01, .08)


@sound("hull.alert", 1, lufs=-15, caption="[hull crab rears its timbers]", range=90)
def _(rng):
    x = np.zeros(n(1.4))
    place(x, plank(rng, .8, 30, 90, .8), 0)
    place(x, beast(rng, .9, 58, 88, .85, 20), .3)
    for i in range(3):
        place(x, cube(rng, 230 + 30 * i, .25, .045), .1 + .16 * i, 1.1)
    return fade(x, .003, .1)


@sound("hull.windup", 2, lufs=-17, tell=.85, caption="[hull crab heaves up]", jitter=.02, range=65)
def _(rng):
    sec = .85
    x = beast(rng, sec, 48, 104, .8, curve(sec, (0, 10), (sec, 32)), rise(sec), 1.9)
    return fade(x + .8 * plank(rng, sec, 22, 105) * rise(sec), .003, .02)


@sound("hull.drum", 2, lufs=-16, tell=.95, caption="[hull crab stamps]", jitter=.02, range=70)
def _(rng):
    sec = .95
    x = np.zeros(n(sec))
    for i in range(9):
        u = (i / 9) ** .75
        place(x, drum(rng, 62 * rng.uniform(.92, 1.08), .2, .06, .4, 2.4), u * (sec - .19) + rng.uniform(0, .02), (.3 + .8 * u) * rng.uniform(.8, 1.1))
    return fade(filt(x, "hp", 45) + .4 * plank(rng, sec, 30, 80) * rise(sec), .001, .02)


@sound("hull.hurt", 3, lufs=-19, **HC)
def _(rng):
    x = np.zeros(n(.4))
    place(x, cube(rng, rng.uniform(210, 260), .3, .05), 0, 1.2)
    place(x, beast(rng, .3, 120, 78, .5, 38), .01, .6)
    return fade(x)


@sound("hull.defeat", 1, lufs=-15, caption="[hull crab breaks up]", range=80)
def _(rng):
    x = np.zeros(n(1.8))
    place(x, beast(rng, .8, 110, 42, .9, curve(.8, (0, 36), (.8, 8))), 0)
    place(x, plank(rng, .7, 90, 24, .7), .2)
    place(x, drum(rng, 46, .8, .2, .7, 3), .6, 1.2)
    place(x, scatter(rng, 1.1, 18, .02, (170, 620), 1.4, .03), .6, .8)
    return fade(x, .002, .1)


# ---- the drowned crew -------------------------------------------------------------------------------------------
DR = dict(jitter=.06, range=42)


@sound("drowned.idle", 3, lufs=-28, **DR)
def _(rng):
    sec = rng.uniform(.7, 1.0)
    return fade(drowned(rng, sec, rng.uniform(88, 100), 74, np.hanning(n(sec)) ** .8, wet=1.4), .01, .05)


@sound("drowned.alert", 2, lufs=-20, caption="[the drowned stir]", **DR)
def _(rng):
    """Two rising calls, as one hand hails another across a deck."""
    x = np.zeros(n(1.0))
    place(x, drowned(rng, .3, 105, 125), 0, .8)
    place(x, drowned(rng, .6, 118, 176), .32)
    return fade(x, .003, .05)


@sound("drowned.windup", 2, lufs=-20, tell=.65, caption="[a drowned sailor draws back]", jitter=.02, range=42)
def _(rng):
    sec = .65
    return fade(drowned(rng, sec, 82, 165, rise(sec), rough=.6, rate=18) + .25 * whoosh(rng, sec, 250, 1200, 1.2, .93), .003, .02)


@sound("drowned.heave", 2, lufs=-18, tell=.95, caption="[a drowned sailor heaves]", jitter=.02, range=50)
def _(rng):
    """Two hauls on a rope: a short one, and the long one that lets go."""
    sec = .95
    x = np.zeros(n(sec))
    place(x, drowned(rng, .32, 90, 110), 0, .5)
    place(x, drowned(rng, .6, 86, 182, rise(.6), rough=.6, rate=20), .35, 1)
    return fade(x + .3 * whoosh(rng, sec, 200, 1000, 1.1, .94), .003, .02)


@sound("drowned.hurt", 3, lufs=-21, **DR)
def _(rng):
    return fade(drowned(rng, .24, rng.uniform(190, 215), 120, rough=.2))


@sound("drowned.defeat", 2, lufs=-20, caption="[drowned sailor sinks]", **DR)
def _(rng):
    """The voice runs down and the water is let go."""
    x = np.zeros(n(1.3))
    place(x, drowned(rng, .8, 150, 62, wet=.6), 0)
    place(x, splash(rng, .7, 1.4), .5, .5)
    place(x, bubbles(rng, .5, 7, 300, 700, .07, .5, False), .75)
    return fade(filt(x, "lp", 2600), .002, .08)


# ---- the mate: the same crew, a size up, with a bosun's drum ----------------------------------------------------
MT = dict(jitter=.04, range=70)


@sound("mate.idle", 2, lufs=-25, **MT)
def _(rng):
    return fade(drowned(rng, 1.1, 66, 54, np.hanning(n(1.1)) ** .8, 1.7, .6, 10, 1.3), .01, .06)


@sound("mate.alert", 1, lufs=-15, caption="[the mate shouts all hands]", range=100)
def _(rng):
    x = np.zeros(n(1.7))
    for at, d, a, b in ((0, .24, 82, 92), (.3, .24, 86, 98), (.62, .95, 92, 138)):
        place(x, drowned(rng, d, a, b, None, 1.6, .6, 24, .7), at)
        place(x, drum(rng, 60, .4, .1, .5), at, .7)
    return fade(x, .003, .1)


@sound("mate.windup", 2, lufs=-18, tell=.7, caption="[the mate draws back]", jitter=.02, range=65)
def _(rng):
    sec = .7
    return fade(drowned(rng, sec, 60, 126, rise(sec), 1.7, .75, 22, .8) + .4 * whoosh(rng, sec, 180, 950, 1.1, .93), .003, .02)


@sound("mate.heave", 2, lufs=-16, tell=.95, caption="[the mate heaves the anchor]", jitter=.02, range=75)
def _(rng):
    """Chain running out, then the long haul."""
    sec = .95
    chain = np.zeros(n(sec))
    for i in range(13):
        place(chain, cube(rng, rng.uniform(300, 420), .1, .02), (i / 13) ** .8 * (sec - .08), .25 + .04 * i)
    return fade(drowned(rng, sec, 54, 132, rise(sec), 1.8, .75, 20, .6) + .7 * chain + .4 * whoosh(rng, sec, 150, 800, 1, .94), .003, .02)


@sound("mate.call", 1, lufs=-15, tell=1.1, caption="[the mate calls the watch]", jitter=.02, range=100)
def _(rng):
    """The watch bell, struck twice in pairs, with his voice climbing under it."""
    sec = 1.1
    x = .8 * drowned(rng, sec, 70, 150, rise(sec), 1.6, .6, 26, .5)
    for i, at in enumerate((.05, .25, .6, .8)):
        place(x, filt(cracked(rng), "lp", 1500)[:n(.9)], at, .28 + .14 * i)
    return fade(x, .003, .03)


@sound("mate.hurt", 3, lufs=-19, **MT)
def _(rng):
    return fade(drowned(rng, .32, rng.uniform(130, 150), 84, None, 1.6, .4, 30, .6))


@sound("mate.defeat", 1, lufs=-15, caption="[the mate goes under]", range=90)
def _(rng):
    x = np.zeros(n(2.0))
    place(x, drowned(rng, 1.2, 120, 44, None, 1.7, .6, 16, .8), 0)
    place(x, drum(rng, 44, .9, .24, .7, 3), .8, 1.2)
    place(x, scatter(rng, .8, 9, .02, (260, 520), 1.4, .03), .8, .6)
    place(x, bubbles(rng, .9, 12, 180, 460, .1, .7, False), 1.0)
    return fade(x, .002, .12)


# ---- fraught seal -----------------------------------------------------------------------------------------------
SL = dict(jitter=.05, range=50)


def bark(rng, sec, a, top, b, rough=.7, rate=36, amp=None):
    """Short, round and hoarse, from a barrel chest."""
    f = curve(sec, (0, a), (sec * .3, top), (sec, b))
    e = curve(sec, (0, 0), (.02, 1), (sec * .6, .8), (sec, 0)) if amp is None else amp
    return throat(sec, f, [(480, 150, 1), (950, 220, .6), (2000, 300, .12)], rng, e, .18, rough, rate, 1.0, .012, .2)


@sound("seal.idle", 3, lufs=-26, **SL)
def _(rng):
    x = np.zeros(n(.8))
    place(x, bark(rng, .5, 130, 165, 110, .5, 14, np.hanning(n(.5)) ** .8), 0)
    place(x, clank(rng, .1), .3)
    return fade(x)


@sound("seal.alert", 2, lufs=-18, caption="[fraught seal barks]", **SL)
def _(rng):
    x = np.zeros(n(.95))
    for i in range(3):
        place(x, bark(rng, .2 + .05 * i, 150, 225 + 18 * i, 150), .24 * i, .7 + .15 * i)
    place(x, clank(rng, .16), .05)
    return fade(x)


@sound("seal.windup", 2, lufs=-19, tell=.6, caption="[seal lifts a flipper]", jitter=.02, range=50)
def _(rng):
    sec = .6
    return fade(bark(rng, sec, 105, 150, 225, .8, 30, rise(sec)), .003, .02)


@sound("seal.drum", 2, lufs=-18, tell=.85, caption="[seal slaps the ground]", jitter=.02, range=55)
def _(rng):
    sec = .85
    x = np.zeros(n(sec))
    for i in range(6):
        u = (i / 6) ** .8
        place(x, drum(rng, 95, .16, .045, .5), u * (sec - .14), .35 + .75 * u)
        place(x, filt(noise_hit(rng), "lp", 1300), u * (sec - .14), .2 + .4 * u)
    return fade(x + .4 * bark(rng, sec, 95, 130, 190, .8, 26, rise(sec)), .001, .02)


def noise_hit(rng): return rng.standard_normal(n(.08)) * decay(.08, .016)


@sound("seal.hurt", 3, lufs=-20, **SL)
def _(rng):
    return fade(bark(rng, .22, rng.uniform(280, 320), 300, 170, .4, 55))


@sound("seal.defeat", 2, lufs=-19, caption="[seal lies still]", **SL)
def _(rng):
    x = np.zeros(n(1.0))
    place(x, bark(rng, .7, 260, 270, 90, .6, 22), 0)
    place(x, clank(rng, .25), .45)
    return fade(x, .002, .06)


# ---- finback: mostly the water it moves -------------------------------------------------------------------------
FN = dict(jitter=.05, range=50)


@sound("finback.idle", 2, lufs=-28, **FN)
def _(rng):
    return fade(filt(splash(rng, .8, 1.6), "lp", 1300) + .5 * bubbles(rng, .8, 8, 180, 420, .09, .6, False), .02, .1)


@sound("finback.alert", 2, lufs=-19, caption="[a fin cuts the water]", **FN)
def _(rng):
    sec = .9
    x = croak(rng, sec, 62, 98, 2.0, .7, 16) + .8 * sweep(rng.standard_normal(n(sec)), "bp", curve(sec, (0, 220), (sec, 700)), 1.1) * curve(sec, (0, 0), (sec * .8, 1), (sec, 0))
    return fade(x, .003, .05)


@sound("finback.windup", 2, lufs=-18, tell=.6, caption="[finback gathers itself]", jitter=.02, range=50)
def _(rng):
    sec = .6
    x = croak(rng, sec, 58, 135, 1.9, .8, curve(sec, (0, 12), (sec, 36)), rise(sec)) + .8 * whoosh(rng, sec, 160, 850, 1, .93)
    return fade(x + .4 * bubbles(rng, sec, 9, 220, 500), .003, .02)


@sound("finback.hurt", 3, lufs=-20, **FN)
def _(rng):
    x = croak(rng, .28, rng.uniform(150, 175), 90, 1.6, .5, 44)
    return fade(x + .3 * filt(splash(rng, .28, .8), "lp", 1800))


@sound("finback.defeat", 1, lufs=-18, caption="[finback rolls over]", **FN)
def _(rng):
    x = np.zeros(n(1.4))
    place(x, croak(rng, .8, 140, 48, 1.9, .8, curve(.8, (0, 36), (.8, 9))), 0)
    place(x, filt(splash(rng, .9, 2.2), "lp", 2200), .45, .8)
    return fade(x, .002, .1)


# ---- tide caller: a conch, and what comes when it is blown ------------------------------------------------------
TC = dict(jitter=.03, range=70)


def conch(rng, sec, a, b, amp=None, air=.2):
    """A shell blown like a horn: a round tone that finds its pitch late."""
    f = curve(sec, (0, a), (min(.12, sec * .3), a * 1.06), (sec, b)) * (1 + .004 * np.sin(TAU * 5 * tt(sec)))
    e = curve(sec, (0, 0), (min(.1, sec * .3), 1), (sec * .75, .9), (sec, 0)) if amp is None else amp
    x = harmonics(phase(f), [np.exp(-k * f / 420) / k ** .4 for k in range(1, 14)])
    return (x / (np.abs(x).max() + 1e-9) + air * filt(rng.standard_normal(n(sec)), "bp", 600, .8)) * e


@sound("caller.idle", 2, lufs=-27, **TC)
def _(rng):
    return fade(conch(rng, 1.0, 98, 92, np.hanning(n(1.0)), .5), .01, .06)


@sound("caller.alert", 1, lufs=-17, caption="[a conch sounds]", range=100)
def _(rng):
    x = np.zeros(n(1.6))
    place(x, conch(rng, .35, hz(45), hz(45)), 0, .7)
    place(x, conch(rng, 1.1, hz(45), hz(50)), .4)
    return fade(x, .003, .1)


@sound("caller.fill", 2, lufs=-20, tell=.7, caption="[a caller draws water]", jitter=.02, range=55)
def _(rng):
    sec = .7
    return fade(1.2 * bubbles(rng, sec, 18, 220, 720, .06) + .4 * conch(rng, sec, 110, 165, rise(sec), .4), .003, .02)


@sound("caller.windup", 2, lufs=-18, tell=1.0, caption="[the water draws back]", jitter=.02, range=70)
def _(rng):
    """An ebb: the wash runs out and up in pitch, and stops."""
    sec = 1.0
    x = sweep(rng.standard_normal(n(sec)), "bp", curve(sec, (0, 180), (sec, 900)), 1.2) * rise(sec)
    return fade(x + .8 * conch(rng, sec, hz(43), hz(50), rise(sec)), .003, .02)


@sound("caller.horn", 1, lufs=-17, tell=1.2, caption="[a caller mends the crew]", jitter=.02, range=80)
def _(rng):
    """The town's call on a shell, D A B, held on the last note. Interrupt this one."""
    x = np.zeros(n(1.2))
    for at, d, q, g in ((0, .3, 50, .55), (.3, .3, 45, .6), (.6, .6, 47, 1)):
        place(x, conch(rng, d, hz(q), hz(q), rise(d) if d > .5 else None), at, g)
    return fade(x + .15 * bubbles(rng, 1.2, 14, 260, 600), .003, .03)


@sound("caller.shoot", 2, lufs=-20, **TC)
def _(rng):
    return fade(filt(whoosh(rng, .35, 250, 1600, .9, .2), "lp", 2400) + .6 * filt(splash(rng, .35, 1.0), "lp", 2600))


@sound("caller.hurt", 3, lufs=-20, **TC)
def _(rng):
    return fade(conch(rng, .28, rng.uniform(205, 235), 140, None, .5))


@sound("caller.defeat", 1, lufs=-18, caption="[the conch falls silent]", **TC)
def _(rng):
    x = np.zeros(n(1.5))
    place(x, conch(rng, .9, 190, 70, None, .5), 0)
    place(x, scatter(rng, .5, 6, 0, (420, 900), 1.3, .02), .75, .6)
    place(x, bubbles(rng, .6, 8, 240, 520, .08, .5, False), .8)
    return fade(x, .002, .1)


# ---- Tidemaw ----------------------------------------------------------------------------------------------------
# An old whale's song pulled out of tune: long slides that split into a growl, the sea moving round it, and the stolen bell in its jaw.
TM = dict(jitter=.03, range=100)


def song(rng, sec, a, b, amp=None, growl=.5, rate=17, wet=.6):
    e = curve(sec, (0, 0), (min(.15, sec * .25), 1), (sec * .75, .9), (sec, 0)) if amp is None else amp
    f = curve(sec, (0, a), (sec * .35, a * 1.08), (sec, b))
    x = throat(sec, f, [(190, 90, 1), (430, 140, .8), (900, 240, .25)], rng, e, .16, growl, rate, .8, .008, .4)
    return filt(x + wet * filt(rng.standard_normal(n(sec)), "lp", 240) * e, "hp", 32)


def sea(rng, sec, lo, hi, amp): return sweep(rng.standard_normal(n(sec)), "bp", curve(sec, (0, lo), (sec, hi)), .9) * amp


@sound("tidemaw.idle", 2, lufs=-24, **TM)
def _(rng):
    x = np.zeros(n(2.4))
    place(x, song(rng, 1.9, 92, 66, np.hanning(n(1.9)) ** .7, .3, 9), 0)
    place(x, filt(cracked(rng), "lp", 900), .8, .1)
    return fade(x, .02, .15)


@sound("tidemaw.alert", 1, lufs=-13, caption="[Tidemaw sings]", jitter=.02, range=160)
def _(rng):
    x = np.zeros(n(3.0))
    place(x, song(rng, 1.0, 74, 110, None, .3, 14), 0, .7)
    place(x, song(rng, 1.8, 124, 70, None, .7, curve(1.8, (0, 30), (1.8, 12))), .85)
    place(x, song(rng, 1.6, 246, 150, None, .4, 31, .2), .95, .4)
    place(x, filt(cracked(rng), "lp", 1300), 1.0, .3)
    return fade(x, .003, .2)


@sound("tidemaw.roar", 2, lufs=-12, caption="[Tidemaw is furious]", jitter=.02, range=160)
def _(rng):
    x = np.zeros(n(2.4))
    place(x, song(rng, 2.1, 132, 62, curve(2.1, (0, 0), (.06, 1), (1.4, .95), (2.1, 0)), .9, curve(2.1, (0, 42), (2.1, 14)), 1.0), 0)
    place(x, song(rng, 1.9, 300, 160, None, .9, 45, .2), .03, .45)
    for i in range(3):
        place(x, filt(cracked(rng), "lp", 1500), .2 + .4 * i, .25)
    return fade(x, .002, .15)


@sound("tidemaw.windup", 2, lufs=-16, tell=.8, caption="[Tidemaw opens its jaw]", jitter=.02, range=100)
def _(rng):
    sec = .8
    return fade(song(rng, sec, 58, 142, rise(sec), .85, curve(sec, (0, 12), (sec, 38))) + .3 * whoosh(rng, sec, 180, 1000, 1.1, .94), .003, .02)


@sound("tidemaw.rear", 2, lufs=-15, tell=1.0, caption="[Tidemaw heaves itself up]", jitter=.02, range=110)
def _(rng):
    """Water pouring off it as it rises, up to a held note, then nothing."""
    sec = 1.0
    return fade(song(rng, sec, 46, 108, rise(sec), .5, curve(sec, (0, 9), (sec, 28))) + .7 * sea(rng, sec, 170, 900, rise(sec)), .003, .02)


@sound("tidemaw.gurgle", 2, lufs=-16, tell=1.0, caption="[Tidemaw draws in the sea]", jitter=.02, range=100)
def _(rng):
    sec = 1.0
    x = .6 * song(rng, sec, 56, 88, rise(sec), .5, 15) + 1.1 * bubbles(rng, sec, 24, 120, 480, .1)
    return fade(x + .3 * sea(rng, sec, 500, 200, rise(sec)), .003, .02)


@sound("tidemaw.call", 1, lufs=-14, tell=1.1, caption="[Tidemaw calls the drowned]", jitter=.02, range=130)
def _(rng):
    """Three strokes on the bell in its jaw, each louder, and a song that climbs to meet them."""
    sec = 1.1
    x = .7 * song(rng, sec, 70, 146, rise(sec), .4, 22)
    for i, at in enumerate((0, .4, .8)):
        place(x, filt(cracked(rng), "lp", 1400), at, .4 + .2 * i)
    return fade(x, .003, .03)


@sound("tidemaw.shoot", 2, lufs=-16, **TM)
def _(rng):
    return fade(filt(whoosh(rng, .6, 160, 1300, .8, .2), "lp", 2200) + .7 * filt(splash(rng, .6, 1.8), "lp", 2400), .002, .05)


@sound("tidemaw.bite", 2, lufs=-14, **TM)
def _(rng):
    x = np.zeros(n(.8))
    place(x, whoosh(rng, .12, 200, 1200, 1, .7), 0, .4)
    place(x, jaw(rng, rng.uniform(230, 270)), .05, 1.1)
    place(x, drum(rng, 52, .6, .14, .8, 2.8), .055, 1.1)
    place(x, filt(splash(rng, .6, 1.6), "lp", 2000), .08, .4)
    return fade(x, .001, .06)


@sound("tidemaw.hurt", 3, lufs=-19, **TM)
def _(rng):
    return fade(song(rng, .4, rng.uniform(165, 190), 98, None, .5, 38, .3))


@sound("tidemaw.topple", 1, lufs=-13, caption="[Tidemaw is stranded]", **TM)
def _(rng):
    x = np.zeros(n(2.0))
    place(x, song(rng, .7, 200, 78, None, .5, 28), 0, .8)
    place(x, drum(rng, 37, 1.1, .3, .9, 3.4), .45, 1.4)
    place(x, filt(splash(rng, 1.3, 3.0), "lp", 2400), .45, .9)
    for i in range(3):
        place(x, filt(cracked(rng), "lp", 1500), .5 + .3 * i, .32 - .08 * i)
    return fade(x, .001, .15)


@sound("tidemaw.ring", 2, lufs=-13, range=100, jitter=.04)
def _(rng):
    """It comes down and the sea goes out from under it in a wall."""
    x = np.zeros(n(1.9))
    place(x, drum(rng, 38, 1.1, .3, .8, 3.6), 0, 1.5)
    place(x, sweep(rng.standard_normal(n(1.8)), "bp", curve(1.8, (0, 260), (.5, 800), (1.8, 420)), .8) * curve(1.8, (0, .3), (.25, 1), (1.8, 0)), .02, 1.1)
    place(x, filt(splash(rng, 1.2, 2.6), "lp", 2600), .05, .7)
    return fade(x, .0003, .15)


@sound("tidemaw.splat", 3, lufs=-17, range=75, jitter=.07)
def _(rng):
    x = filt(splash(rng, .9, 2.2), "lp", 3200)
    place(x, drum(rng, 70, .35, .08, .5), 0, 1)
    return fade(x, .0005, .05)


@sound("tidemaw.defeat", 1, lufs=-13, caption="[Tidemaw is at rest]", jitter=.01, range=160)
def _(rng):
    """The same song with the growl gone out of it, the fall, and then the bell, ringing clean at last."""
    x = np.zeros(n(5.6))
    place(x, song(rng, 1.8, 150, 82, None, .6, curve(1.8, (0, 34), (1.8, 6))), 0)
    place(x, drum(rng, 36, 1.2, .32, .8, 3.4), 1.7, 1.4)
    place(x, filt(splash(rng, 1.5, 3.2), "lp", 2200), 1.7, .8)
    place(x, song(rng, 1.7, 98, 73, np.hanning(n(1.7)) ** .7, 0, 9, .2), 2.6, .5)
    place(x, bell(hz(57), 2.6, rng, 1.6, .7, .15), 3.0, .5)
    return fade(x, .001, .5)
