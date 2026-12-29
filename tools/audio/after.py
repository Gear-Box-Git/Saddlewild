"""What comes after the story. A race has a small brass voice: three even notes and then the horn. The old bells of the Far Reach are huge and slow and
have been waiting for a very long time, so each begins with the breath it was holding.

The Far Reach's music is the town's call, D A B and a rest, played to nobody in particular; and in the rest, from a long way off, somebody plays it back."""
from types import SimpleNamespace
import music
from catalog import sound
from dsp import *
from instruments import *
from boss import midi
from music import Mix as TownMix

CH = {k: [midi(x) for x in v.split()] for k, v in {"Dadd": "D2 A3 D4 E4 A4", "Cadd": "C2 G3 D4 E4 G4", "Bb7": "Bb1 F3 D4 F4 A4", "Gadd": "G2 G3 A3 D4 B4", "F6": "F2 A3 C4 F4 D5", "Am7": "A1 G3 C4 E4 A4", "Em7": "E2 G3 D4 E4 B4"}.items()}
FLAT = dict(jitter=0, range=0)


@sound("race.count", 1, lufs=-17, caption="[count]", **FLAT)
def _(rng):
    x = np.zeros(n(.4))
    place(x, pluck(hz(69), .35, rng, .9, .7), 0, .8)
    place(x, drum(rng, 110, .25, .07, .5, 1.6), 0, .7)
    return fade(x, .001)


@sound("race.go", 1, lufs=-14, caption="[the horn: go]", **FLAT)
def _(rng):
    x = np.zeros(n(1.3))
    for q, g in ((62, .8), (69, .8), (74, .6)):
        place(x, brass(hz(q), .75, rng, 1.2), 0, g)
    place(x, drum(rng, 70, .6, .16, .6, 2), 0, 1)
    place(x, scatter(rng, .4, 10, 0, (900, 2600), 1.2, .01), .02, .25)
    return fade(x, .002, .3)


@sound("race.gate", 3, lufs=-19, caption="[gate]", jitter=.01, range=0)
def _(rng):
    x = np.zeros(n(.7))
    for i, q in enumerate((74, 81)):
        place(x, bell(hz(q), .5, rng, .22, .9, .3), .055 * i, .7)
    place(x, whoosh(rng, .22, 500, 2400, .9, .3), 0, .35)
    return fade(x, .001)


@sound("race.rival", 2, lufs=-22, caption="[a rider goes by]", jitter=.02, range=40)
def _(rng):
    return fade(whoosh(rng, .55, 300, 1500, 1, .5) + .4 * whoosh(rng, .55, 900, 2600, .6, .45), .01, .1)


@sound("race.medal", 1, lufs=-14, caption="[fanfare]", **FLAT)
def _(rng):
    x = np.zeros(n(2.6))
    for at, d, notes in ((0, .16, (62, 69)), (.18, .16, (69, 74)), (.36, .16, (71, 76)), (.56, 1.3, (62, 66, 69, 74, 78))):
        for q in notes:
            place(x, brass(hz(q), d, rng, 1.1), at, .6)
    for i, q in enumerate((86, 90, 93, 98)):
        place(x, bell(hz(q), 1.2, rng, .5, .8, .2), .6 + .07 * i, .35)
    place(x, drum(rng, 74, .8, .2, .6, 2), .56, 1)
    return fade(x, .002, .5)


@sound("race.home", 1, lufs=-16, caption="[over the line]", **FLAT)
def _(rng):
    x = np.zeros(n(1.4))
    for at, q in ((0, 69), (.16, 66), (.32, 62)):
        place(x, brass(hz(q), .3 if q > 62 else .8, rng, .9), at, .7)
    return fade(x, .002, .3)


def old_bell(rng, root, sec, soft=1.0):
    """A bell as large as a house: a slow swell, five partials that beat against each other, and iron at the very front."""
    t = tt(sec)
    x = np.zeros(len(t))
    for r, a, d in ((.5, .9, 1.8), (1, 1, 1.4), (1.19, .5, 1.1), (1.5, .4, .9), (2, .5, .8), (2.51, .25, .45), (3.01, .18, .35), (4.17, .12, .2)):
        for off in (-.45, .5):
            x += .5 * a * np.exp(-t / (2.4 * d)) * np.sin(TAU * (hz(root) * r + off) * t + rng.uniform(0, TAU))
    return x * np.clip(t / (.004 / soft), 0, 1) + soft * .3 * filt(rng.standard_normal(len(t)), "bp", 1100, 1.1) * np.exp(-t / .03)


@sound("far.bell", 2, lufs=-13, caption="[an old bell wakes]", jitter=.01, range=160)
def _(rng):
    sec = 6.5
    x = np.zeros(n(sec + .5))
    place(x, whoosh(rng, .5, 90, 420, 1, .95), 0, .5)
    place(x, old_bell(rng, 45, sec), .5, 1)
    return fade(x, .01, 1.6)


@sound("far.answer", 1, lufs=-19, caption="[another bell answers, far away]", **FLAT)
def _(rng):
    """The same question, from over the hills: D, A, B, and nothing after it."""
    x = np.zeros((2, n(9.5)))
    for i, (at, q) in enumerate(((0, 50), (1.25, 57), (2.5, 59))):
        v = filt(old_bell(rng, q, 6, .3), "lp", 1300, .7)
        for k, (late, g, where) in enumerate(((0, .8, .1), (.34, .3, -.6), (.61, .2, .7))):
            place(x, pan(filt(v, "lp", 1300 - 300 * k, .7), where), at + late, g)
    return fade(x, .05, 2)


@sound("far.wave", 1, lufs=-18, caption="[something heard it]", jitter=.02, range=120)
def _(rng):
    x = np.zeros(n(2.4))
    for i in range(5):
        place(x, drum(rng, 52, .7, .2, .6, 2.2), .2 * i * (1 - .06 * i), .4 + .14 * i)
    for q in (38, 45, 46):
        place(x, brass(hz(q), 1.0, rng, 1.1), .95, .5)
    return fade(x, .003, .5)


@sound("far.hoard", 1, lufs=-16, caption="[a hoard is free]", jitter=0, range=80)
def _(rng):
    x = np.zeros(n(2))
    for i, q in enumerate((62, 69, 71, 76, 81, 86)):
        place(x, bell(hz(q), 1.3, rng, .5, .8, .25), .07 * i, .5)
    place(x, scatter(rng, .7, 14, 0, (1400, 4200), 1.2, .012), .05, .35)
    return fade(x, .001, .5)


# ---------------------------------------------------------------- the Far Reach, in six at a walk
BPM, EIGHTH = 58, 60 / 58 / 3
BAR = 6 * EIGHTH
# Four bars of asking, and what comes back. A bar is six eighths.
CALL = ["D4:2 A4:1 B4:3", "-:6", "A4:2 G4:1 E4:3", "-:6", "D4:2 A4:1 B4:2 D5:1", "E5:3 D5:1 B4:2", "A4:2 B4:1 G4:3", "A4:6"]
WAY = ["F4:2 A4:1 C5:3", "D5:3 C5:1 A4:2", "Bb4:2 D5:1 F5:3", "E5:3 D5:3", "F5:3 E5:1 C5:2", "D5:3 A4:3", "G4:2 A4:1 Bb4:3", "A4:4 E4:2"]
BACK = {1: "D4:2 A4:1 B4:3", 3: "A4:2 G4:1 E4:3", 7: "D4:2 A4:1 B4:3"}
C1 = "Dadd Dadd Cadd Cadd Gadd Em7 Cadd Am7".split()
C2 = "F6 F6 Bb7 Cadd F6 Dadd Gadd Am7".split()
CHORDS = C1 + C1 + C2 + C1
LENGTH = len(CHORDS) * BAR


class Mix(TownMix):
    pass


Mix.length = LENGTH


def bed(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        for q in notes[1:]:                                  # wide open country: strings that hardly move
            m.add(strings(hz(q), BAR * 1.05, rng, 1100, .5, .7), at, .07, (q % 5 - 2) * .2, .6)
        m.add(strings(hz(notes[0] + 12), BAR, rng, 500, .3, .5), at, .1, 0, .4)
        for i, k in enumerate((0, 2, 3, 4, 3, 2)):
            m.add(pluck(hz(notes[k] + (12 if k else 24)), 1.4, rng, .35, .5, .2), at + i * EIGHTH, .13 if i in (0, 3) else .085, -.35 + .14 * i, .45, .001)
        if b % 8 in BACK and b < 16 or b >= 24 and b % 8 in BACK:           # somebody, over the hills
            pos = 0
            for tok in BACK[b % 8].split():
                q, k = tok.split(":")
                m.add(filt(bell(hz(midi(q)), 3.2, rng, 1.4, .7, .1), "lp", 1500, .7), at + pos * EIGHTH, .16, .65, 1.0, .002)
                pos += int(k)
    return m.done(1.3, 4600)


def lead(rng):
    m = Mix(rng)
    players = dict(pipe=lambda f, d: flute(f, d * .95, rng), fiddle=lambda f, d: strings(f, d * .96, rng, 2100, .07, .2, 3), horn=lambda f, d: brass(f, d * .94, rng, .7))
    for first, bars, inst, gain, where, up in ((8, CALL, "pipe", .2, -.15, 12), (16, WAY, "fiddle", .19, .15, 0), (16, WAY, "horn", .09, -.3, -12), (24, CALL, "fiddle", .17, .15, 0), (24, CALL, "pipe", .15, -.2, 12)):
        for b, line in enumerate(bars):
            pos = 0
            for tok in line.split():
                q, k = tok.split(":")
                if q != "-":
                    m.add(players[inst](hz(midi(q) + up), int(k) * EIGHTH), (first + b) * BAR + pos * EIGHTH, gain, where, .6, .01)
                pos += int(k)
            assert pos == 6, line
    return m.done(1.1)


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        at = b * BAR
        for i, v in enumerate((1, .3, .6, .85, .3, .6) if b % 4 != 3 else (1, .4, .6, .9, .7, .9)):       # an easy canter, two sixteenths to each step
            m.add(drum(rng, 82 if i in (0, 3) else 160, .35, .1 if i in (0, 3) else .045, .6, 1.7), at + i * EIGHTH, .4 * v, -.1, .2, .002)
            m.add(drum(rng, 190, .2, .03, .5, 1.6), at + (i + .5) * EIGHTH, .13 * v, .25, .2, .002)
            m.add(shaker(rng), at + i * EIGHTH, .1, .45, .1, .002)
            m.add(shaker(rng), at + (i + .5) * EIGHTH, .17, .45, .1, .002)
        for i in (0, 1.5, 3, 4.5):
            m.add(pluck(hz(CH[c][0] + 24), .4, rng, .6, .25, .2), at + i * EIGHTH, .16, .3, .2, .002)
    return m.done(.6)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + (12 if notes[0] < 38 else 0)
        for i in range(12):
            v = (1, 0, .4, .5, .7, .4, .9, 0, .5, .6, .8, .5)[i] if b % 4 != 3 else (1, .4, .6, .5, .8, .6, 1, .6, .7, .8, .9, 1)[i]
            if v:
                m.add(drum(rng, 48 if i % 6 == 0 else 78, .8, .2, .5, 2.3), at + i * EIGHTH / 2, .55 * v, -.25 if i % 2 else .2, .35, .002)
            m.add(strings(hz(root + (0, 12, 7, 12, 0, 12)[i % 6]), EIGHTH / 2 * .75, rng, 2900, .01, .05, 3), at + i * EIGHTH / 2, .23 if i % 3 == 0 else .14, 0, .2, .002)
        for i, up in ((0, 0), (0, 7), (3, 0)) if b % 2 == 0 else ((0, 0), (2, 0), (3, 7), (5, 2)):
            m.add(brass(hz(root + up), EIGHTH * (1.8 if i in (0, 3) else .8), rng, 1.2), at + i * EIGHTH, .11, -.3 if up else .3, .35)
    return m.done(.7, 4200)


LAYERS = dict(bed=bed, lead=lead, ride=ride, fight=fight)
FAR_PARTS = tuple(f"far_reach.{k}" for k in LAYERS)
THEMES = SimpleNamespace(PARTS=FAR_PARTS, LENGTH=LENGTH, render=lambda part, rng: level(LAYERS[part.split(".")[1]](rng), music.LOUDNESS[part.split(".")[1]]),
                         MANIFEST={"far_reach": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in FAR_PARTS}, "seconds": LENGTH, "beatsPerMinute": BPM, "beatsPerBar": 2}}),
