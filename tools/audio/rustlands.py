"""Voices of the Rustlands. The quarryfolk are stone: a slow voice in a big hollow chest, millstones grinding under it, and two
knocks where a word would end. Old Quarry is the same voice an octave down, and the shard in his chest hums a true A over him.
The skitter is dry legs on slate; the lizard hisses and rattles."""
from catalog import sound
from dsp import *
from instruments import *
from voices import cracked

CHOP_TELL, SLING_TELL, MAUL_TELL, BASH_TELL, WHISTLE_TELL = .7, .8, .95, .6, 1.1
RAKE_TELL, DIG_TELL, BITE_TELL, RATTLE_TELL = .5, .7, .45, .85
BUTT_TELL, CRANE_TELL, LIFT_TELL, SHRUG_TELL, CHEST_TELL, TUCK_TELL = .8, 1.1, 1.1, 1.0, 1.2, 1.15


def grind(rng, sec, lo, hi, rate=14, amp=None):
    """One stone dragged over another: band noise that catches and slips."""
    e = np.ones(n(sec)) if amp is None else amp
    r = np.full(n(sec), float(rate)) if np.isscalar(rate) else rate
    catch = np.clip(np.sin(phase(r)) * .5 + .5, 0, 1) ** 2.2
    return sweep(rng.standard_normal(n(sec)), "bp", curve(sec, (0, lo), (sec, hi)), 1.1) * (.25 + catch) * e


def knock(rng, f=240, g=1.0):
    """Stone on stone."""
    x = tone(.16, f, f * .82, .01) * decay(.16, .022) + .6 * tone(.16, f * 2.76, f * 2.5, .01) * decay(.16, .011)
    return g * (x + .5 * filt(rng.standard_normal(n(.16)), "bp", f * 4, .8) * decay(.16, .006))


def speak(rng, sec, a, b, amp=None, size=1.0, rough=.5):
    """A word in stone: a hollow vowel over a slow grind."""
    e = curve(sec, (0, 0), (min(.06, sec / 4), 1), (sec * .7, .8), (sec, 0)) if amp is None else amp
    x = throat(sec, curve(sec, (0, a), (sec, b)), [(290 / size, 90, 1), (640 / size, 150, .6), (1150 / size, 240, .2)], rng, e, .1, rough, 27, 1.2)
    return filt(x + .5 * grind(rng, sec, 210 / size, 330 / size, 17, e), "hp", 40)


# ---- hewers and slingers -----------------------------------------------------------------------------------------
FOLK = dict(jitter=.06, range=45)


@sound("folk.idle", 3, lufs=-29, **FOLK)
def _(rng):
    """Two bars of a work song, hummed by somebody who has forgotten the rest."""
    x = np.zeros(n(1.3))
    for i, (m, d) in enumerate(((38, .32), (45, .3), (47, .42))[: int(rng.integers(2, 4))]):
        place(x, speak(rng, d, hz(m), hz(m) * .98, np.hanning(n(d)), 1, .25), .38 * i)
    return fade(x, .005, .05)


@sound("folk.alert", 2, lufs=-19, caption="[quarryfolk calls out]", **FOLK)
def _(rng):
    x = np.zeros(n(.95))
    place(x, speak(rng, .2, 96, 120), 0, .8)
    place(x, speak(rng, .48, 120, 88, None, .9, .8), .24)
    place(x, knock(rng, 260), .74, .5)
    place(x, knock(rng, 210), .83, .6)
    return fade(x, .002, .03)


@sound("folk.windup", 2, lufs=-20, tell=CHOP_TELL, caption="[quarryfolk lifts a pick]", jitter=.02, range=40)
def _(rng):
    """Millstones coming up to speed under a held breath. It stops where the pick lands."""
    sec = CHOP_TELL
    e = curve(sec, (0, 0), (.08, .35), (sec * .93, 1), (sec, 0))
    return fade(speak(rng, sec, 78, 132, e, 1, .7) + 1.1 * grind(rng, sec, 200, 520, curve(sec, (0, 8), (sec, 26)), e), .003, .02)


@sound("folk.sling", 2, lufs=-19, tell=SLING_TELL, caption="[quarryfolk swings a stone]", jitter=.02, range=55)
def _(rng):
    """A stone going round on the end of a long arm: three passes, each quicker."""
    sec = SLING_TELL
    x = .5 * grind(rng, sec, 180, 300, 12, curve(sec, (0, .3), (sec * .9, .8), (sec, 0)))
    for i, (at, d) in enumerate(((0, .32), (.3, .26), (.54, .24))):
        place(x, whoosh(rng, d, 220 + 60 * i, 620 + 170 * i, 1.6, .6), at, .5 + .35 * i)
    place(x, speak(rng, .24, 105, 150, curve(.24, (0, 0), (.2, 1), (.24, 0))), .54, .8)
    return fade(x, .003, .02)


@sound("folk.hurt", 3, lufs=-21, **FOLK)
def _(rng):
    x = np.zeros(n(.34))
    place(x, knock(rng, rng.uniform(250, 330)), 0, 1)
    place(x, speak(rng, .28, rng.uniform(150, 170), 105), .02, .8)
    return fade(x, .001, .02)


@sound("folk.defeat", 2, lufs=-18, caption="[quarryfolk beaten]", **FOLK)
def _(rng):
    """A long breath out, and then a wall coming down."""
    x = np.zeros(n(1.5))
    place(x, speak(rng, .7, 120, 62, None, 1.1, .7), 0, .9)
    place(x, drum(rng, 58, .5, .12, .7, 2.6), .6, .9)
    for i in range(7):
        place(x, knock(rng, rng.uniform(170, 420)), .58 + .75 * (i / 7) ** 1.3, .7 - .08 * i)
    return fade(x, .002, .08)


@sound("folk.bite", 2, lufs=-17, jitter=.05, range=50)
def _(rng):
    """Iron into rock."""
    x = np.zeros(n(.4))
    place(x, knock(rng, rng.uniform(300, 340), 1.2), 0)
    place(x, bell(hz(74), .3, rng, .05, 1.2, .6), 0, .2)
    place(x, scatter(rng, .3, 6, .03, (260, 800), 1.4, .012), 0, .5)
    return fade(x, .0005, .04)


@sound("folk.stone", 3, lufs=-18, jitter=.08, range=60)
def _(rng):
    """A thrown stone breaks where it lands."""
    x = np.zeros(n(.5))
    place(x, knock(rng, rng.uniform(190, 230), 1.4), 0)
    place(x, drum(rng, 92, .2, .05, .7), 0, .7)
    place(x, scatter(rng, .45, 10, .02, (300, 1200), 1.3, .012), 0, .8)
    return fade(x, .0005, .04)


# ---- the foreman -------------------------------------------------------------------------------------------------
BOSS_ = dict(jitter=.04, range=55)


@sound("foreman.idle", 2, lufs=-27, **BOSS_)
def _(rng):
    """Counting under the breath."""
    x = np.zeros(n(1.3))
    for i in range(4):
        place(x, speak(rng, .2, 72, 66, None, 1.35, .5), .3 * i, .8)
    return fade(x, .005, .05)


@sound("foreman.alert", 2, lufs=-16, caption="[foreman bellows]", **BOSS_)
def _(rng):
    x = np.zeros(n(1.4))
    place(x, speak(rng, .22, 84, 98, None, 1.3, .8), 0, .8)
    place(x, speak(rng, .8, 118, 76, None, 1.2, .95), .28)
    place(x, drum(rng, 60, .5, .12, .8, 2.6), .8, .9)
    return fade(x, .002, .06)


@sound("foreman.windup", 2, lufs=-18, tell=MAUL_TELL, caption="[foreman raises the maul]", jitter=.02, range=50)
def _(rng):
    sec = MAUL_TELL
    e = curve(sec, (0, 0), (.1, .3), (sec * .93, 1), (sec, 0))
    return fade(speak(rng, sec, 58, 112, e, 1.35, .8) + 1.2 * grind(rng, sec, 140, 420, curve(sec, (0, 6), (sec, 24)), e) + .3 * whoosh(rng, sec, 160, 700, 1.2, .93), .003, .02)


@sound("foreman.bash", 2, lufs=-18, tell=BASH_TELL, caption="[foreman braces the slab]", jitter=.02, range=45)
def _(rng):
    """The slab scrapes along the ground, faster and faster."""
    sec = BASH_TELL
    e = curve(sec, (0, .1), (sec * .9, 1), (sec, 0))
    return fade(1.5 * grind(rng, sec, 170, 640, curve(sec, (0, 18), (sec, 42)), e) + .6 * speak(rng, sec, 70, 104, e, 1.3), .003, .02)


@sound("foreman.whistle", 1, lufs=-16, tell=WHISTLE_TELL, caption="[shift whistle: the quarryfolk work harder]", jitter=.01, range=80)
def _(rng):
    """The shift horn, a flat and weary D that will not let go."""
    sec = WHISTLE_TELL
    e = curve(sec, (0, 0), (.3, .25), (.5, .7), (sec * .92, 1), (sec, 0))
    f = curve(sec, (0, hz(48)), (.35, hz(50) * .98), (sec, hz(50) * .985))
    x = throat(sec, f, [(420, 160, 1), (900, 240, .45)], rng, e, .16, .35, 31, .9)
    return fade(x + .3 * grind(rng, sec, 160, 260, 10, e), .003, .02)


@sound("foreman.hurt", 2, lufs=-19, **BOSS_)
def _(rng):
    x = np.zeros(n(.4))
    place(x, knock(rng, rng.uniform(180, 220), 1.1), 0)
    place(x, speak(rng, .32, 118, 78, None, 1.3, .6), .02)
    return fade(x, .001, .02)


@sound("foreman.defeat", 2, lufs=-16, caption="[foreman beaten]", **BOSS_)
def _(rng):
    x = np.zeros(n(1.9))
    place(x, speak(rng, .9, 104, 48, None, 1.35, .8), 0)
    place(x, drum(rng, 46, .8, .2, .8, 3), .85, 1.2)
    for i in range(9):
        place(x, knock(rng, rng.uniform(130, 340)), .85 + .8 * (i / 9) ** 1.2, .8 - .07 * i)
    return fade(x, .002, .1)


# ---- dust skitter ------------------------------------------------------------------------------------------------
SKIT = dict(jitter=.07, range=40)


def patter(rng, sec, count, lo=260, hi=620, grow=0.0):
    """Many small hard feet."""
    x = np.zeros(n(sec))
    for i in range(count):
        u = i / count
        place(x, knock(rng, rng.uniform(lo, hi) * (1 + .3 * u * grow), .35 + grow * u * .7), (u ** (1 / (1 + .6 * grow))) * (sec - .1))
    return x


def rasp(rng, sec, lo, hi, rate, amp=None):
    e = curve(sec, (0, 0), (sec * .2, 1), (sec, 0)) if amp is None else amp
    return grind(rng, sec, lo, hi, rate, e)


@sound("skitter.idle", 3, lufs=-30, **SKIT)
def _(rng):
    return fade(patter(rng, .7, int(rng.integers(6, 10))) + .4 * rasp(rng, .7, 300, 260, 22), .003, .05)


@sound("skitter.alert", 2, lufs=-20, caption="[skitter rattles its claws]", **SKIT)
def _(rng):
    x = np.zeros(n(.7))
    place(x, rasp(rng, .22, 300, 520, 38), 0, 1.2)
    place(x, patter(rng, .42, 9, 300, 560), .24, 1.2)
    return fade(x, .002, .03)


@sound("skitter.windup", 2, lufs=-20, tell=RAKE_TELL, caption="[skitter lifts its claws]", jitter=.02, range=36)
def _(rng):
    sec = RAKE_TELL
    e = curve(sec, (0, .1), (sec * .92, 1), (sec, 0))
    return fade(1.3 * grind(rng, sec, 240, 620, curve(sec, (0, 20), (sec, 52)), e) + .7 * patter(rng, sec, 9, 260, 480, 1), .003, .02)


@sound("skitter.dig", 2, lufs=-19, tell=DIG_TELL, caption="[skitter digs in]", jitter=.02, range=45)
def _(rng):
    """Five shovels of earth, deeper each time."""
    sec = DIG_TELL
    x = .4 * grind(rng, sec, 420, 160, 16, curve(sec, (0, .4), (sec * .9, 1), (sec, 0)))
    for i in range(5):
        place(x, filt(rng.standard_normal(n(.12)), "bp", 520 - 60 * i, .8) * decay(.12, .035, .006), .02 + .118 * i, .6 + .24 * i)
        place(x, drum(rng, 96 - 8 * i, .12, .04, .4), .02 + .118 * i, .3 + .12 * i)
    return fade(x, .003, .02)


@sound("skitter.hurt", 2, lufs=-22, **SKIT)
def _(rng):
    x = np.zeros(n(.26))
    place(x, rasp(rng, .2, 520, 260, 44), 0)
    place(x, knock(rng, 340), 0, .8)
    return fade(x, .001, .02)


@sound("skitter.defeat", 2, lufs=-19, caption="[skitter beaten]", **SKIT)
def _(rng):
    x = np.zeros(n(1.0))
    place(x, rasp(rng, .5, 560, 170, curve(.5, (0, 46), (.5, 9))), 0, 1.3)
    place(x, knock(rng, 200, 1.3), .42)
    place(x, patter(rng, .5, 6), .46, .6)
    return fade(x, .002, .05)


# ---- fraught frill lizard ----------------------------------------------------------------------------------------
LIZ = dict(jitter=.05, range=45)


def hiss(rng, sec, lo, hi, amp=None, flutter=31):
    e = curve(sec, (0, 0), (sec * .15, 1), (sec * .7, .8), (sec, 0)) if amp is None else amp
    x = sweep(rng.standard_normal(n(sec)), "bp", curve(sec, (0, lo), (sec, hi)), 1.5)
    return x * e * (.7 + .3 * np.sin(phase(np.full(n(sec), float(flutter)))))


def bark(rng, sec, a, b, amp=None):
    e = curve(sec, (0, 0), (.02, 1), (sec * .5, .8), (sec, 0)) if amp is None else amp
    return throat(sec, curve(sec, (0, a), (sec, b)), [(480, 150, 1), (980, 220, .5)], rng, e, .3, .85, 39)


@sound("lizard.idle", 2, lufs=-29, **LIZ)
def _(rng):
    x = np.zeros(n(.9))
    place(x, hiss(rng, .5, 500, 420), 0, .5)
    place(x, cracked(rng, .1)[: n(.4)] * decay(.4, .1), .45)
    return fade(x, .01, .05)


@sound("lizard.alert", 2, lufs=-19, caption="[fraught lizard flares its frill]", **LIZ)
def _(rng):
    x = np.zeros(n(.85))
    place(x, bark(rng, .16, 150, 190), 0, .8)
    place(x, whoosh(rng, .14, 200, 900, 1.2, .5), .14, .7)
    place(x, hiss(rng, .58, 720, 480), .2, 1)
    place(x, cracked(rng, .18)[: n(.5)] * decay(.5, .12), .22)
    return fade(x, .002, .03)


@sound("lizard.windup", 2, lufs=-20, tell=BITE_TELL, caption="[fraught lizard draws back]", jitter=.02, range=40)
def _(rng):
    sec = BITE_TELL
    e = curve(sec, (0, .05), (sec * .92, 1), (sec, 0))
    return fade(bark(rng, sec, 105, 175, e) + .7 * hiss(rng, sec, 380, 760, e, 24), .003, .02)


@sound("lizard.rattle", 2, lufs=-18, tell=RATTLE_TELL, caption="[fraught lizard rattles, about to spring]", jitter=.02, range=55)
def _(rng):
    """The frill snaps open; the tail rattles quicker and quicker, and stops as it leaves the ground."""
    sec = RATTLE_TELL
    e = curve(sec, (0, .15), (sec * .93, 1), (sec, 0))
    x = .5 * hiss(rng, sec, 420, 700, e) + .6 * bark(rng, sec, 90, 140, e)
    at, i = .05, 0
    while at < sec - .08:
        place(x, knock(rng, 330 + 8 * i, .4 + .7 * at / sec), at)
        at += .085 - .05 * at / sec
        i += 1
    return fade(x, .003, .02)


@sound("lizard.hurt", 2, lufs=-21, **LIZ)
def _(rng):
    return fade(bark(rng, .22, rng.uniform(230, 260), 140) + .3 * hiss(rng, .22, 800, 500), .002, .02)


@sound("lizard.defeat", 2, lufs=-19, caption="[fraught lizard beaten]", **LIZ)
def _(rng):
    x = np.zeros(n(1.1))
    place(x, bark(rng, .5, 240, 90), 0)
    place(x, hiss(rng, .6, 700, 250), .2, .7)
    place(x, drum(rng, 66, .4, .1, .6, 2.4), .44, .8)
    place(x, cracked(rng, .35)[: n(.6)] * decay(.6, .12), .46)
    return fade(x, .002, .06)


# ---- Old Quarry --------------------------------------------------------------------------------------------------
OQ = dict(jitter=.03, range=110)


def mountain(rng, sec, a, b, amp=None, rough=.7):
    """The quarryfolk's voice in a chest you could keep horses in."""
    e = curve(sec, (0, 0), (min(.12, sec / 4), 1), (sec * .75, .85), (sec, 0)) if amp is None else amp
    x = throat(sec, curve(sec, (0, a), (sec, b)), [(190, 70, 1), (420, 120, .7), (860, 220, .28)], rng, e, .14, rough, 19, 1.2, sub=.4)
    return filt(x + .8 * grind(rng, sec, 120, 260, 11, e) + .25 * grind(rng, sec, 500, 640, 15, e), "hp", 32)


def shard(sec, g=1.0, m=57):
    """The note the shard has been humming all this time: a clear A."""
    e = np.hanning(n(sec))
    return g * e * (tone(sec, hz(m)) + .4 * tone(sec, hz(m + 12)) + .15 * tone(sec, hz(m + 19)))


def rockfall(rng, sec, count, lo=110, hi=420):
    x = np.zeros(n(sec))
    for i in range(count):
        place(x, knock(rng, rng.uniform(lo, hi), rng.uniform(.4, 1)), (sec - .2) * (i / count) ** 1.25, 1 - .6 * i / count)
    return x


@sound("quarry.idle", 2, lufs=-24, **OQ)
def _(rng):
    x = np.zeros(n(2.2))
    place(x, mountain(rng, 1.2, 46, 40, np.hanning(n(1.2))), 0)
    place(x, shard(1.8, .12), .3)
    place(x, rockfall(rng, .8, 5), 1.0, .3)
    return fade(x, .01, .1)


@sound("quarry.alert", 1, lufs=-14, caption="[Old Quarry wakes]", jitter=.02, range=140)
def _(rng):
    x = np.zeros(n(2.8))
    place(x, rockfall(rng, 1.0, 12), 0, .6)
    place(x, mountain(rng, 1.9, 48, 82, curve(1.9, (0, 0), (.5, .7), (1.4, 1), (1.9, 0)), .85), .6)
    place(x, shard(1.8, .16), .9)
    return fade(x, .003, .1)


@sound("quarry.roar", 2, lufs=-12, caption="[Old Quarry will not stop]", jitter=.02, range=140)
def _(rng):
    x = np.zeros(n(2.5))
    place(x, mountain(rng, 2.0, 92, 52, curve(2.0, (0, 0), (.07, 1), (1.4, .9), (2.0, 0)), .95), 0)
    place(x, rockfall(rng, 1.8, 16), .3, .5)
    place(x, shard(2.2, .2), .2)
    return fade(x, .002, .12)


@sound("quarry.windup", 2, lufs=-16, tell=BUTT_TELL, caption="[Old Quarry leans back]", jitter=.02, range=90)
def _(rng):
    sec = BUTT_TELL
    e = curve(sec, (0, 0), (.1, .4), (sec * .93, 1), (sec, 0))
    return fade(mountain(rng, sec, 44, 92, e) + .8 * grind(rng, sec, 150, 460, curve(sec, (0, 7), (sec, 26)), e), .003, .02)


@sound("quarry.crane", 2, lufs=-15, tell=CRANE_TELL, caption="[Old Quarry raises the hammer]", jitter=.02, range=100)
def _(rng):
    """A crane taking a load: the ratchet clicks closer and closer together, then lets go."""
    sec = CRANE_TELL
    e = curve(sec, (0, 0), (.1, .3), (sec * .93, 1), (sec, 0))
    x = .8 * mountain(rng, sec, 40, 78, e) + .7 * grind(rng, sec, 170, 380, 13, e)
    at = .04
    while at < sec - .08:
        place(x, knock(rng, 260 + 160 * at, .5 + .8 * at / sec), at)
        at += .15 - .09 * at / sec
    return fade(x, .003, .02)


@sound("quarry.lift", 2, lufs=-15, tell=LIFT_TELL, caption="[Old Quarry lifts a foot]", jitter=.02, range=100)
def _(rng):
    """Everything in him shifts to one side, and hangs."""
    sec = LIFT_TELL
    e = curve(sec, (0, .1), (.35, .5), (sec * .92, 1), (sec, 0))
    return fade(mountain(rng, sec, 62, 104, e, .5) + .9 * whoosh(rng, sec, 110, 620, .9, .93) + .5 * rockfall(rng, sec, 7) * e, .003, .02)


@sound("quarry.shrug", 2, lufs=-16, tell=SHRUG_TELL, caption="[Old Quarry's back rumbles]", jitter=.02, range=90)
def _(rng):
    """The spoil heap starting to slide."""
    sec = SHRUG_TELL
    e = curve(sec, (0, .1), (sec * .93, 1), (sec, 0))
    x = .5 * mountain(rng, sec, 50, 60, e) + 1.1 * filt(rng.standard_normal(n(sec)), "lp", 260) * e
    for i in range(22):
        u = (i / 22) ** .7
        place(x, knock(rng, rng.uniform(150, 420), .3 + .7 * u), u * (sec - .1))
    return fade(x, .003, .02)


@sound("quarry.call", 1, lufs=-14, tell=CHEST_TELL, caption="[Old Quarry beats on his chest]", jitter=.01, range=130)
def _(rng):
    """Three blows on his own chest, and the shard rings to each: D, A, B. The quarryfolk come to it as they always have."""
    x = np.zeros(n(CHEST_TELL))
    for i, m in enumerate((50, 57, 59)):
        at = .06 + .36 * i
        place(x, drum(rng, 54 + 4 * i, .3, .1, .8, 2.8), at, .7 + .25 * i)
        place(x, bell(hz(m), CHEST_TELL - at, rng, .5, .8, .3) * curve(CHEST_TELL - at, (0, 1), (CHEST_TELL - at, 0)), at, .3 + .16 * i)
    place(x, mountain(rng, .45, 70, 100, curve(.45, (0, 0), (.4, 1), (.45, 0))), .74, .9)
    return fade(x, .002, .02)


@sound("quarry.tuck", 2, lufs=-15, tell=TUCK_TELL, caption="[Old Quarry curls up to roll]", jitter=.02, range=100)
def _(rng):
    """Slabs folding in on one another, one, two, three, four, and then the whole hill rocks."""
    sec = TUCK_TELL
    e = curve(sec, (0, .1), (sec * .93, 1), (sec, 0))
    x = 1.1 * grind(rng, sec, 130, 400, curve(sec, (0, 5), (sec, 30)), e) + .5 * mountain(rng, sec, 46, 74, e)
    for i in range(4):
        place(x, knock(rng, 150 + 40 * i, 1), .1 + .24 * i, .7 + .25 * i)
        place(x, drum(rng, 58, .3, .08, .6, 2.6), .1 + .24 * i, .5 + .2 * i)
    return fade(x, .003, .02)


@sound("quarry.bite", 2, lufs=-13, **OQ)
def _(rng):
    """His arm, or his forehead, arriving."""
    x = np.zeros(n(.8))
    place(x, knock(rng, rng.uniform(150, 180), 1.6), 0)
    place(x, drum(rng, 52, .6, .14, .9, 3), 0, 1.2)
    place(x, rockfall(rng, .7, 7, 200, 600), .04, .6)
    return fade(x, .0005, .06)


@sound("quarry.hurt", 3, lufs=-19, **OQ)
def _(rng):
    x = np.zeros(n(.5))
    place(x, knock(rng, rng.uniform(170, 230), 1.2), 0)
    place(x, mountain(rng, .42, rng.uniform(96, 108), 66), .02)
    return fade(x, .001, .03)


@sound("quarry.topple", 1, lufs=-13, caption="[Old Quarry goes down on one knee]", **OQ)
def _(rng):
    x = np.zeros(n(2.2))
    place(x, mountain(rng, .7, 112, 54, None, .8), 0, .9)
    place(x, drum(rng, 36, 1.0, .28, .9, 3.6), .5, 1.4)
    place(x, rockfall(rng, 1.5, 18), .5, .9)
    place(x, shard(1.4, .18), .7)
    return fade(x, .001, .12)


@sound("quarry.limb", 1, lufs=-13, caption="[part of Old Quarry breaks away]", **OQ)
def _(rng):
    """A crack, a long tearing, and a great deal of stone arriving on the ground."""
    x = np.zeros(n(2.0))
    place(x, knock(rng, 330, 1.8), 0)
    place(x, knock(rng, 210, 1.6), .06)
    place(x, grind(rng, .5, 620, 180, 34, curve(.5, (0, 1), (.5, .2))), .05, 1.1)
    place(x, drum(rng, 40, .9, .24, .9, 3.4), .52, 1.4)
    place(x, rockfall(rng, 1.3, 20), .5, 1)
    return fade(x, .0005, .1)


@sound("quarry.defeat", 1, lufs=-13, caption="[Old Quarry sits down]", jitter=.01, range=140)
def _(rng):
    """No roar. A breath let go after a hundred years, the ground taking his weight, and the shard's three notes going free."""
    x = np.zeros(n(5.2))
    place(x, mountain(rng, 1.8, 72, 38, None, .45), 0)
    place(x, drum(rng, 34, 1.2, .32, .9, 3.8), 1.8, 1.5)
    place(x, rockfall(rng, 1.6, 16), 1.8, .7)
    for i, m in enumerate((62, 69, 71)):
        place(x, bell(hz(m), 2.2, rng, .9, .8, .25), 2.6 + .42 * i, .34)
    return fade(x, .002, .3)


@sound("quarry.ring", 2, lufs=-13, range=100, jitter=.04)
def _(rng):
    x = np.zeros(n(1.7))
    place(x, drum(rng, 38, 1.0, .28, .9, 3.8), 0, 1.5)
    place(x, knock(rng, 140, 1.5), 0)
    place(x, grind(rng, 1.4, 260, 620, 18, curve(1.4, (0, 1), (1.4, 0))), .04, .9)
    place(x, rockfall(rng, 1.4, 12), .06, .6)
    return fade(x, .0003, .1)


@sound("quarry.splat", 3, lufs=-17, range=80, jitter=.07)
def _(rng):
    """A boulder off his back lands and bursts."""
    x = np.zeros(n(.9))
    place(x, knock(rng, rng.uniform(150, 190), 1.6), 0)
    place(x, drum(rng, 66, .4, .1, .8, 2.6), 0, 1)
    place(x, scatter(rng, .7, 12, .03, (220, 900), 1.2, .014), 0, .9)
    return fade(x, .0005, .05)


@sound("folk.shoot", 2, lufs=-20, jitter=.06, range=50)
def _(rng):
    """The stone leaves the hand."""
    return fade(whoosh(rng, .3, 260, 1000, 1.4, .3) + .4 * speak(rng, .3, 150, 100), .002, .03)
