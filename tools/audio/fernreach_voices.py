"""The voices of Fernreach. The brambles have no throats: they creak, rustle and snap, and the knight adds hollow iron.
The stag and the badger keep their own calls, pulsed and roughened like every fraught beast's, with half a bell behind."""
from catalog import sound as register
from dsp import *
from instruments import *
from voices import beast, clank, cracked, croak, grunt, thump

FV = dict(jitter=.05, range=45)
# how long each wind-up lasts: the same numbers as in data/enemies/fernreach.json
SNAP, CURL, BURRS, SOW, SWEEP, REAR, PAW, RAKE, DIG, ROLL, PUFF, CLEAVE, PLANT = .48, .85, .75, .9, .7, .8, 1.05, .5, .7, 1.2, .8, .85, 1.0
HOOK, TRAMPLE, BRIAR, SEEDS, STAMP, CALL = .75, 1.1, 1.0, .9, 1.0, 1.1


def sound(id, *a, tell=0.0, **kw):
    """Takes out what is too low to hear, and keeps warnings dark, so a foe is never taken for a friend."""
    def add(fn):
        def made(rng):
            x = filt(fn(rng), "hp", 40)
            if tell or id.endswith(".alert"):
                x = filt(x, "lp", 1500)
            return fade(x, .003, .03)
        register(id, *a, tell=tell, **kw)(made)
        return fn
    return add


def rise(sec, start=.35):
    """Loudest where the blow lands."""
    return curve(sec, (0, 0), (.05, start), (sec * .92, 1), (sec, 0))


def creak(rng, sec, a, b, r0=24, r1=70, amp=None):
    """A green bough bending: small sticky knocks, closer together as it strains."""
    x, at = np.zeros(n(sec)), 0.0
    e = np.hanning(n(sec)) if amp is None else amp
    while at < sec - .05:
        u = at / sec
        f = (a + (b - a) * u) * rng.uniform(.95, 1.05)
        place(x, cube(rng, f, .05, .009) + .5 * tone(.05, f * .5, f * .46) * decay(.05, .014), at, .7 + .3 * rng.random())
        at += 1 / (r0 + (r1 - r0) * u) * rng.uniform(.8, 1.25)
    return x * e


def rustle(rng, sec, fc=900, amp=None):
    """Dry leaves dragged over each other."""
    e = np.hanning(n(sec)) if amp is None else amp
    grain = np.clip(filt(rng.standard_normal(n(sec)), "lp", 55), 0, None)
    return filt(rng.standard_normal(n(sec)), "bp", fc, .7) * grain / (grain.max() + 1e-9) * e


def snap(rng, f=420, g=1.0):
    x = np.zeros(n(.2))
    place(x, cube(rng, f, .12, .02), 0, 1)
    place(x, cube(rng, f * 1.5, .08, .01), .006, .7)
    place(x, drum(rng, 90, .16, .04, .7, 2), 0, .7)
    return g * x


def iron(rng, f=150, sec=.8, g=1.0):
    """An empty breastplate, struck: partials that agree with nothing."""
    t, x = tt(sec), np.zeros(n(sec))
    for r, a, d in ((1, 1, .28), (1.47, .7, .2), (2.09, .55, .16), (2.96, .3, .1), (4.1, .16, .06)):
        x += a * np.sin(TAU * f * r * rng.uniform(.99, 1.01) * t + rng.uniform(0, 6)) * np.exp(-t / d)
    return g * x * curve(sec, (0, 0), (.003, 1), (sec, 1))


# ---- thornlings -------------------------------------------------------------------------------------------------

@sound("thornling.idle", 3, lufs=-28, **FV)
def _(rng):
    x = np.zeros(n(.8))
    place(x, creak(rng, .4, 300, 240, 20, 30), 0)
    place(x, rustle(rng, .4, 1000), .35, .7)
    return fade(x)


@sound("thornling.alert", 2, lufs=-20, caption="[thornling bristles]", **FV)
def _(rng):
    x = np.zeros(n(.62))
    place(x, creak(rng, .28, 260, 520, 30, 95), 0)
    place(x, croak(rng, .26, 150, 230, 1.1, .9, 48), .22, .7)
    place(x, rustle(rng, .4, 900), .15, .8)
    return fade(x)


@sound("thornling.windup", 2, lufs=-20, tell=SNAP, caption="[thornling creaks back]", jitter=.02, range=35)
def _(rng):
    return fade(creak(rng, SNAP, 200, 430, 24, 95, rise(SNAP)) + .4 * croak(rng, SNAP, 95, 170, 1.4, .9, 40, rise(SNAP)), .003, .02)


@sound("thornling.curl", 2, lufs=-18, tell=CURL, caption="[thornling curls up and spins]", jitter=.02, range=55)
def _(rng):
    """Round and round, each turn quicker: count them and step aside."""
    x, at, i = np.zeros(n(CURL)), .06, 0
    while at < CURL - .12:
        place(x, whoosh(rng, .13, 180, 620, 1.1, .5) + .5 * thump(rng, 78)[:n(.13)], at, .3 + .11 * i)
        at += .17 * .86 ** i
        i += 1
    return fade(x + .4 * creak(rng, CURL, 170, 330, 18, 60, rise(CURL, .2)), .003, .02)


@sound("thornling.hurt", 3, lufs=-21, **FV)
def _(rng):
    x = np.zeros(n(.28))
    place(x, snap(rng, rng.uniform(420, 520)), 0)
    place(x, rustle(rng, .24, 1100), .02, .8)
    return fade(x)


@sound("thornling.defeat", 2, lufs=-19, caption="[thornling falls apart]", **FV)
def _(rng):
    x = np.zeros(n(.95))
    place(x, creak(rng, .5, 460, 170, 80, 20), 0)
    place(x, scatter(rng, .7, 14, 0, (260, 900), 1.3, .014), .2, .8)
    place(x, rustle(rng, .7, 800), .2, .7)
    return fade(x, .002, .05)


@sound("sower.idle", 2, lufs=-28, **FV)
def _(rng):
    x = np.zeros(n(.9))
    place(x, creak(rng, .35, 230, 190, 16, 26), 0)
    place(x, scatter(rng, .4, 7, 0, (500, 1100), 1, .01), .4, .5)
    return fade(x)


@sound("sower.alert", 2, lufs=-20, caption="[sower rattles its pod]", **FV)
def _(rng):
    x = np.zeros(n(.7))
    for i in range(3):
        place(x, scatter(rng, .16, 6, 0, (380, 900), 1, .011), .17 * i, .7 + .2 * i)
    place(x, creak(rng, .4, 200, 340, 24, 60), .1, .7)
    return fade(x)


def rattle(rng, sec, k=1.0):
    x, at = np.zeros(n(sec)), .02
    while at < sec - .06:
        u = at / sec
        place(x, cube(rng, (330 + 300 * u) * k * rng.uniform(.9, 1.1), .05, .009), at, .3 + .7 * u)
        at += (.09 - .062 * u) * rng.uniform(.8, 1.2)
    return x


@sound("sower.windup", 2, lufs=-20, tell=BURRS, caption="[sower shakes its burrs loose]", jitter=.02, range=50)
def _(rng):
    return fade(rattle(rng, BURRS) + .4 * creak(rng, BURRS, 160, 300, 18, 50, rise(BURRS)), .003, .02)


@sound("sower.swell", 2, lufs=-19, tell=SOW, caption="[sower's pod swells]", jitter=.02, range=55)
def _(rng):
    """Something being blown up until it must burst."""
    f = curve(SOW, (0, 90), (SOW, 250))
    return fade(throat(SOW, f, [(380, 140, 1), (800, 200, .4)], rng, rise(SOW, .25), .25, .6, curve(SOW, (0, 14), (SOW, 44))) + .4 * rattle(rng, SOW, .8), .003, .02)


@sound("sower.shoot", 2, lufs=-20, **FV)
def _(rng):
    x = np.zeros(n(.32))
    place(x, snap(rng, 340), 0)
    place(x, whoosh(rng, .26, 400, 1500, 1.2, .25), .01, .8)
    return fade(x, .0005)


@sound("sower.hurt", 2, lufs=-21, **FV)
def _(rng):
    x = np.zeros(n(.3))
    place(x, snap(rng, rng.uniform(330, 400)), 0)
    place(x, scatter(rng, .28, 6, 0, (500, 1200), 1.2, .01), .01, .6)
    return fade(x)


@sound("sower.defeat", 2, lufs=-19, caption="[sower falls apart]", **FV)
def _(rng):
    x = np.zeros(n(1.1))
    place(x, creak(rng, .4, 380, 150, 70, 18), 0)
    place(x, drum(rng, 88, .3, .07, .7), .32, .7)
    place(x, scatter(rng, .75, 24, 0, (380, 1200), 1.2, .012), .33, .8)
    return fade(x, .002, .05)


# ---- the stag ---------------------------------------------------------------------------------------------------

def bellow(rng, sec, a, top, b, rough=.7, rate=30, amp=None, size=1.35):
    """A rutting stag: starts as a groan, climbs, and breaks."""
    f = curve(sec, (0, a), (sec * .45, top), (sec, b))
    e = curve(sec, (0, 0), (.05, .8), (sec * .5, 1), (sec, 0)) if amp is None else amp
    return throat(sec, f, [(460 / size, 130, 1), (1020 / size, 190, .7), (2000 / size, 280, .2)], rng, e, .16, rough, rate, .9, .012, .25)


@sound("stag.idle", 2, lufs=-26, **FV)
def _(rng):
    x = np.zeros(n(.9))
    place(x, grunt(rng, .3, 120, 96, 1.3, .7), 0)
    place(x, clank(rng, .12), .4)
    return fade(x)


@sound("stag.alert", 2, lufs=-17, caption="[fraught stag bellows]", jitter=.04, range=80)
def _(rng):
    x = np.zeros(n(1.25))
    place(x, bellow(rng, .95, 130, 235, 150), 0)
    place(x, clank(rng, .2), .3)
    return fade(x, .004, .05)


@sound("stag.windup", 2, lufs=-19, tell=SWEEP, caption="[stag lowers its crown]", jitter=.02, range=50)
def _(rng):
    return fade(bellow(rng, SWEEP, 90, 150, 190, .85, 34, rise(SWEEP)) + .35 * whoosh(rng, SWEEP, 180, 700, 1.2, .93), .003, .02)


@sound("stag.rear", 2, lufs=-18, tell=REAR, caption="[stag rears]", jitter=.02, range=55)
def _(rng):
    f = curve(REAR, (0, 150), (REAR * .9, 275), (REAR, 270))
    return fade(throat(REAR, f, [(430, 120, 1), (900, 180, .6)], rng, rise(REAR), .2, .7, curve(REAR, (0, 20), (REAR, 46)), 1.1) + .3 * whoosh(rng, REAR, 200, 800, 1.2, .92), .003, .02)


@sound("stag.scrape", 2, lufs=-16, tell=PAW, caption="[stag rakes the ground]", jitter=.02, range=80)
def _(rng):
    x = bellow(rng, PAW, 76, 110, 165, .85, curve(PAW, (0, 12), (PAW, 42)), rise(PAW, .25), 1.6)
    for i in range(3):
        place(x, whoosh(rng, .18, 260, 950, 1, .6), .2 + .22 * i, .55 + .2 * i)
        place(x, scatter(rng, .13, 5, 0, (250, 800), 1.4, .012), .3 + .22 * i, .3)
    return fade(x, .003, .02)


@sound("stag.hurt", 2, lufs=-20, **FV)
def _(rng):
    return fade(bellow(rng, .28, rng.uniform(250, 280), 290, 170, .5, 50))


@sound("stag.defeat", 2, lufs=-18, caption="[fraught stag beaten]", **FV)
def _(rng):
    x = np.zeros(n(1.4))
    place(x, bellow(rng, .8, 260, 230, 80, .8, curve(.8, (0, 44), (.8, 10))), 0)
    place(x, drum(rng, 50, .5, .12, .6, 2.6), .6, .9)
    place(x, clank(rng, .4), .66)
    return fade(x, .002, .08)


# ---- the badger -------------------------------------------------------------------------------------------------

@sound("badger.idle", 2, lufs=-27, **FV)
def _(rng):
    x = np.zeros(n(.8))
    for i in range(4):
        place(x, filt(rng.standard_normal(n(.07)), "bp", 900, 1) * np.hanning(n(.07)), .1 * i, .6)
    place(x, grunt(rng, .2, 100, 84, 1.2), .5, .6)
    return fade(x)


def churr(rng, sec, a, b, r0, r1, amp=None):
    return croak(rng, sec, a, b, 1.05, .97, curve(sec, (0, r0), (sec, r1)), amp, .25)


@sound("badger.alert", 2, lufs=-19, caption="[fraught badger churrs]", **FV)
def _(rng):
    x = np.zeros(n(.8))
    place(x, churr(rng, .6, 125, 185, 18, 34), 0)
    place(x, clank(rng, .15), .1)
    return fade(x)


@sound("badger.windup", 2, lufs=-20, tell=RAKE, caption="[badger draws back a paw]", jitter=.02, range=40)
def _(rng):
    return fade(churr(rng, RAKE, 95, 190, 20, 50, rise(RAKE)), .003, .02)


@sound("badger.dig", 2, lufs=-18, tell=DIG, caption="[badger digs in]", jitter=.02, range=60)
def _(rng):
    """Earth flying, faster and faster. After it the ground is what to watch."""
    x, at, i = .4 * churr(rng, DIG, 80, 120, 16, 30, rise(DIG)), .02, 0
    while at < DIG - .1:
        place(x, whoosh(rng, .1, 240, 900, 1, .4) + .4 * thump(rng, 84)[:n(.1)], at, .4 + .08 * i)
        at += .115 * .92 ** i
        i += 1
    return fade(x, .003, .02)


@sound("badger.hurt", 2, lufs=-21, **FV)
def _(rng):
    return fade(croak(rng, .22, rng.uniform(270, 300), 170, .95, .6, 56))


@sound("badger.defeat", 2, lufs=-19, caption="[fraught badger beaten]", **FV)
def _(rng):
    x = np.zeros(n(1.0))
    place(x, croak(rng, .55, 260, 80, 1.1, .85, curve(.55, (0, 50), (.55, 9))), 0)
    place(x, thump(rng, 66), .42)
    place(x, clank(rng, .4), .45)
    return fade(x, .002, .05)


# ---- the drummer ------------------------------------------------------------------------------------------------

def skin(rng, f=118, g=1.0):
    """Its log drum."""
    x = drum(rng, f, .3, .07, .3, 1.5)
    place(x, cube(rng, f * 3.1, .08, .014), 0, .35)
    return g * x


def pip(rng, sec, a, b):
    """A voice from inside a mushroom: small, round, behind the hand."""
    f = curve(sec, (0, a), (sec * .4, b), (sec, a * .9))
    return filt(throat(sec, f, [(480, 130, 1), (820, 170, .4)], rng, None, .08, .25, 24), "lp", 1300) * np.hanning(n(sec)) ** .6


@sound("drummer.idle", 2, lufs=-27, **FV)
def _(rng):
    x = np.zeros(n(1.1))
    for at, f, g in ((0, 110, .8), (.24, 110, .4), (.36, 146, .6), (.6, 110, .7)):
        place(x, skin(rng, f * rng.uniform(.94, 1.06), g), at + rng.uniform(0, .03))
    return fade(x)


@sound("drummer.alert", 2, lufs=-20, caption="[drummer beats a warning]", **FV)
def _(rng):
    x = np.zeros(n(.8))
    place(x, pip(rng, .22, 240, 330), 0, .8)
    for i in range(4):
        place(x, skin(rng, 110 + 12 * i), .2 + .1 * i, .6 + .13 * i)
    return fade(x)


@sound("drummer.roll", 2, lufs=-16, tell=ROLL, caption="[drum roll: its friends take heart]", jitter=.01, range=90)
def _(rng):
    """A roll that climbs. It must be heard through a fight, for this is the one to stop."""
    x, at = np.zeros(n(ROLL)), rng.uniform(.04, .1)
    while at < ROLL - .08:
        u = at / ROLL
        place(x, skin(rng, 98 + 60 * u), at, .25 + .75 * u)
        at += .15 - .085 * u
    return fade(x * curve(ROLL, (0, 1), (ROLL * .95, 1), (ROLL, 0)), .003, .02)


@sound("drummer.windup", 2, lufs=-20, tell=PUFF, caption="[drummer's cap swells]", jitter=.02, range=40)
def _(rng):
    f = curve(PUFF, (0, 130), (PUFF, 260))
    return fade(throat(PUFF, f, [(420, 130, 1), (760, 170, .35)], rng, rise(PUFF, .25), .3, .4, curve(PUFF, (0, 12), (PUFF, 36))) + .4 * whoosh(rng, PUFF, 160, 600, 1, .92), .003, .02)


@sound("drummer.hurt", 2, lufs=-21, **FV)
def _(rng):
    return fade(pip(rng, .2, rng.uniform(300, 330), 380) + 0)


@sound("drummer.defeat", 2, lufs=-19, caption="[drummer beaten]", **FV)
def _(rng):
    x = np.zeros(n(1.0))
    place(x, pip(rng, .4, 340, 210), 0)
    for i, at in enumerate((.35, .55, .68)):
        place(x, skin(rng, 130 - 16 * i), at, .9 - .2 * i)
    return fade(x, .002, .05)


# ---- the bramble knight -----------------------------------------------------------------------------------------

def hollow(rng, sec, a, b, amp=None):
    """Wind through the helm, shaped almost into a voice."""
    f = curve(sec, (0, a), (sec, b))
    e = np.hanning(n(sec)) if amp is None else amp
    return throat(sec, f, [(280, 70, 1), (620, 90, .6), (1250, 160, .15)], rng, e, .7, .6, 22, 1.2, .01, .4)


@sound("knight.idle", 2, lufs=-26, range=55)
def _(rng):
    x = np.zeros(n(1.4))
    place(x, hollow(rng, .9, 78, 66), 0)
    place(x, iron(rng, 128, .5, .25), .5)
    place(x, creak(rng, .4, 210, 170, 14, 24), .8, .6)
    return fade(x, .01, .05)


@sound("knight.alert", 2, lufs=-16, caption="[bramble knight wakes]", jitter=.03, range=90)
def _(rng):
    x = np.zeros(n(1.5))
    place(x, creak(rng, .6, 140, 300, 14, 60), 0, .8)
    place(x, hollow(rng, 1.0, 82, 120), .3)
    for i, at in enumerate((.35, .62, .7)):
        place(x, iron(rng, 118 + 17 * i, .7, .5), at)
    return fade(x, .003, .08)


@sound("knight.windup", 2, lufs=-18, tell=CLEAVE, caption="[bramble knight raises its sword]", jitter=.02, range=60)
def _(rng):
    e = rise(CLEAVE)
    x = hollow(rng, CLEAVE, 70, 135, e) + .7 * creak(rng, CLEAVE, 150, 330, 16, 70, e) + .3 * whoosh(rng, CLEAVE, 160, 700, 1.2, .93)
    return fade(x, .003, .02)


@sound("knight.plant", 2, lufs=-17, tell=PLANT, caption="[bramble knight lifts its sword point down]", jitter=.02, range=70)
def _(rng):
    """The blade goes in just before the thorns come up."""
    e = rise(PLANT, .3)
    x = hollow(rng, PLANT, 60, 104, e) + .6 * creak(rng, PLANT, 120, 380, 14, 95, e)
    place(x, iron(rng, 140, .2, 1.0) * curve(.2, (0, 1), (.2, 0)), PLANT * .8, 1.1)
    return fade(x, .003, .03)


@sound("knight.hurt", 3, lufs=-19, range=55)
def _(rng):
    x = np.zeros(n(.45))
    place(x, iron(rng, rng.uniform(150, 190), .42), 0)
    place(x, snap(rng, 300), 0, .5)
    return fade(x, .001, .04)


@sound("knight.defeat", 2, lufs=-16, caption="[the armour falls empty]", range=90)
def _(rng):
    x = np.zeros(n(1.9))
    place(x, hollow(rng, .9, 130, 50, curve(.9, (0, 0), (.05, 1), (.9, 0))), 0)
    for at, f, g in ((.42, 116, 1), (.5, 171, .7), (.68, 143, .6), (.86, 205, .4), (.94, 188, .3)):
        place(x, iron(rng, f, .8, g), at)
    place(x, rustle(rng, 1.0, 800), .6, .6)
    return fade(x, .002, .1)


# ---- the Bramble Bully ------------------------------------------------------------------------------------------

BB = dict(jitter=.04, range=90)


def bull(rng, sec, a, b, rate=26, amp=None, size=1.9):
    """A bull's chest with a hedge in its throat."""
    e = np.hanning(n(sec)) ** .5 if amp is None else amp
    return beast(rng, sec, a, b, .85, rate, amp=e, size=size) + .45 * creak(rng, sec, a * 2.2, b * 2.6, 18, 52, e)


@sound("bully.idle", 2, lufs=-23, **BB)
def _(rng):
    x = np.zeros(n(1.7))
    place(x, bull(rng, .8, 58, 48, 13), 0)
    place(x, filt(rng.standard_normal(n(.4)), "bp", 520, .8) * np.hanning(n(.4)), .85, .5)
    place(x, cracked(rng, .14), .5)
    return fade(x, .01, .1)


@sound("bully.alert", 1, lufs=-13, caption="[the Bramble Bully bellows]", jitter=.02, range=140)
def _(rng):
    """Two notes, as every bull has: down, then dragged up. The clapper at its throat has nothing to strike, and knocks."""
    x = np.zeros(n(2.4))
    place(x, bull(rng, .5, 92, 70, 30), 0, .8)
    e = curve(1.5, (0, 0), (.15, .9), (1.0, 1), (1.5, 0))
    place(x, bull(rng, 1.5, 70, 138, curve(1.5, (0, 20), (1.0, 44), (1.5, 18)), e, 1.7), .5)
    place(x, throat(1.4, curve(1.4, (0, 210), (.9, 330), (1.4, 220)), [(620, 180, 1), (1250, 260, .4)], rng, curve(1.4, (0, 0), (.6, 1), (1.4, 0)), .3, .9, 44), .56, .35)
    for at in (.5, .82, 1.2):
        place(x, cube(rng, 230, .2, .05), at, .6)
    return fade(x, .002, .1)


@sound("bully.roar", 2, lufs=-12, caption="[the Bramble Bully is furious]", jitter=.02, range=140)
def _(rng):
    x = np.zeros(n(2.0))
    e = curve(1.7, (0, 0), (.06, 1), (1.1, .95), (1.7, 0))
    place(x, bull(rng, 1.7, 128, 72, curve(1.7, (0, 46), (1.7, 16)), e, 1.6), 0)
    place(x, throat(1.5, curve(1.5, (0, 330), (.3, 370), (1.5, 190)), [(740, 200, 1), (1450, 300, .5)], rng, curve(1.5, (0, 0), (.08, 1), (1.5, 0)), .4, .95, 45), .02, .4)
    place(x, scatter(rng, 1.4, 26, .1, (240, 900), 1, .018), 0, .5)
    return fade(x, .002, .1)


@sound("bully.windup", 2, lufs=-16, tell=HOOK, caption="[the Bully drops a horn]", jitter=.02, range=90)
def _(rng):
    return fade(bull(rng, HOOK, 54, 128, curve(HOOK, (0, 12), (HOOK, 42)), rise(HOOK), 1.7) + .3 * whoosh(rng, HOOK, 200, 1000, 1.3, .94), .003, .02)


@sound("bully.scrape", 2, lufs=-14, tell=TRAMPLE, caption="[the Bully rakes the ground]", jitter=.02, range=110)
def _(rng):
    """Three rakes, each harder. Have something solid behind you when it runs, and do not be in front of it."""
    x = bull(rng, TRAMPLE, 46, 108, curve(TRAMPLE, (0, 9), (TRAMPLE, 38)), rise(TRAMPLE, .25), 1.9)
    for i in range(3):
        place(x, whoosh(rng, .22, 170, 760, 1, .6), .24 + .24 * i, .7 + .25 * i)
        place(x, scatter(rng, .16, 7, 0, (200, 640), 1.4, .016), .36 + .24 * i, .4)
    return fade(x, .003, .02)


@sound("bully.briar", 2, lufs=-15, tell=BRIAR, caption="[roots groan under the ground]", jitter=.02, range=100)
def _(rng):
    e = rise(BRIAR, .3)
    x = .7 * bull(rng, BRIAR, 60, 90, 20, e, 1.9) + creak(rng, BRIAR, 110, 340, 14, 100, e)
    place(x, drum(rng, 48, .14, .06, .7, 2.6), BRIAR * .84, 1.2)
    return fade(x, .003, .03)


@sound("bully.rattle", 2, lufs=-16, tell=SEEDS, caption="[seeds rattle in the Bully's mane]", jitter=.02, range=100)
def _(rng):
    return fade(1.1 * rattle(rng, SEEDS, .7) + .6 * bull(rng, SEEDS, 60, 96, 22, rise(SEEDS), 1.8) + .5 * rustle(rng, SEEDS, 700, rise(SEEDS)), .003, .02)


@sound("bully.rear", 2, lufs=-15, tell=STAMP, caption="[the Bully rears]", jitter=.02, range=110)
def _(rng):
    e = rise(STAMP, .3)
    return fade(bull(rng, STAMP, 44, 118, curve(STAMP, (0, 9), (STAMP, 32)), e, 1.9) + .5 * whoosh(rng, STAMP, 140, 900, .9, .92), .003, .02)


@sound("bully.call", 1, lufs=-14, tell=CALL, caption="[the Bully calls the brambles up]", jitter=.02, range=120)
def _(rng):
    x = np.zeros(n(CALL))
    place(x, bull(rng, .34, 104, 78, 30), 0, .7)
    place(x, bull(rng, .74, 82, 150, 36, curve(.74, (0, 0), (.1, .7), (.62, 1), (.74, 0)), 1.6), .35)
    return fade(x, .003, .02)


@sound("bully.bite", 2, lufs=-15, range=80, jitter=.05)
def _(rng):
    """A horn going home: wood on something that gives."""
    x = np.zeros(n(.5))
    place(x, snap(rng, 260, 1.2), 0)
    place(x, drum(rng, 62, .4, .1, .9, 3), 0, 1.1)
    place(x, scatter(rng, .4, 8, .01, (260, 800), 1.4, .014), 0, .5)
    return fade(x, .0004, .05)


@sound("bully.ring", 2, lufs=-13, range=90, jitter=.04)
def _(rng):
    x = np.zeros(n(1.4))
    place(x, drum(rng, 44, 1.0, .24, .9, 3.6), 0, 1.5)
    place(x, filt(rng.standard_normal(n(.35)), "lp", 480) * decay(.35, .08, .003), 0, 1)
    place(x, creak(rng, 1.2, 280, 120, 70, 18, curve(1.2, (0, 1), (1.2, 0))), .03, .8)
    place(x, scatter(rng, 1.2, 22, .05, (240, 860), 1.1, .02), 0, .5)
    return fade(x, .0003, .1)


@sound("bully.splat", 3, lufs=-17, range=70, jitter=.07)
def _(rng):
    """A seed as big as a head bursts, and is a bush."""
    x = np.zeros(n(.7))
    place(x, snap(rng, 330, 1.1), 0)
    place(x, drum(rng, 80, .3, .07, .7), 0, .9)
    place(x, creak(rng, .5, 200, 420, 60, 24, curve(.5, (0, 1), (.5, 0))), .04, .7)
    place(x, rustle(rng, .5, 900, curve(.5, (0, 1), (.5, 0))), .05, .6)
    return fade(x, .0004, .05)


@sound("bully.topple", 1, lufs=-13, caption="[the Bully goes down]", range=120)
def _(rng):
    x = np.zeros(n(1.7))
    place(x, bull(rng, .7, 150, 60, 40, curve(.7, (0, 0), (.03, 1), (.7, 0)), 1.6), 0)
    place(x, drum(rng, 40, 1.0, .26, .9, 3.4), .45, 1.5)
    place(x, scatter(rng, 1.1, 24, 0, (220, 820), 1.3, .02), .46, .7)
    place(x, cracked(rng, .3), .5)
    return fade(x, .002, .1)


@sound("bully.hurt", 2, lufs=-18, **BB)
def _(rng):
    x = np.zeros(n(.42))
    place(x, bull(rng, .34, rng.uniform(140, 160), 90, 44, curve(.34, (0, 0), (.02, 1), (.34, 0)), 1.5), 0)
    place(x, snap(rng, 300), 0, .6)
    return fade(x, .001, .04)


@sound("bully.defeat", 1, lufs=-13, caption="[the Bramble Bully comes undone]", range=140)
def _(rng):
    """It winds down like a bellows; the coil slackens; and the clapper, let go, rolls and is still."""
    x = np.zeros(n(3.4))
    place(x, bull(rng, 1.7, 140, 40, curve(1.7, (0, 40), (1.7, 6)), curve(1.7, (0, 0), (.04, 1), (1.7, 0)), 1.7), 0)
    place(x, drum(rng, 40, 1.0, .26, .8, 3.2), 1.3, 1.4)
    place(x, creak(rng, 1.5, 420, 110, 90, 8, curve(1.5, (0, 0), (.1, 1), (1.5, 0))), 1.2, .7)
    place(x, rustle(rng, 1.6, 750), 1.5, .8)
    for i, at in enumerate((2.3, 2.52, 2.68, 2.78)):
        place(x, bell(hz(50), .6, rng, .3, .7, .4), at, .5 - .1 * i)
    return fade(x, .002, .2)
