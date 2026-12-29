"""Fernreach theme, original, written for this game.

A wood in autumn, in three and unhurried. D dorian: neither sad nor glad. The harp falls a step at a time, like leaves, and never lands on
the beat you expect. The bell call D A B is here too, but on hollow logs, because the forest bell is broken. The fourth stroke is missing, as always.
48 bars at 100 crotchets a minute = 86 s, form: call, A, B, A.

  bed    falling harp, soft strings, log call     always
  lead   low flute, then viola and flute          down a little in a fight
  ride   log drum, frame drum, plucked bass        up with speed
  fight  big drums, short strings, low horns"""
import music
from music import *

EIGHTH = 60 / 100 / 2
BAR = 6 * EIGHTH
BARS = 48
LENGTH = BARS * BAR
PARTS = ("fernreach.bed", "fernreach.lead", "fernreach.ride", "fernreach.fight")
MANIFEST = {"fernreach": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 100, "beatsPerBar": 3}}

CH = {k: [midi(x) for x in v.split()] for k, v in {
    "Dm": "D2 A3 D4 F4 A4", "G": "G2 G3 B3 D4 G4", "C": "C2 G3 C4 E4 G4", "Am": "A1 A3 C4 E4 A4", "F": "F2 A3 C4 F4 A4", "Em": "E2 G3 B3 E4 G4", "Dsus": "D2 A3 D4 G4 A4", "Bm": "B1 F3 B3 D4 F4"}.items()}
CALL = "Dm G Dm G Dm C G Dsus".split()
A_CH = "Dm Dm G G F C Dm Am Dm Dm G G F Em Am Dm".split()
B_CH = "F F C C G G Dm Am".split()
CHORDS = CALL + A_CH + B_CH + A_CH
A_TUNE = ["D4:3 F4:1 A4:2", "G4:4 F4:1 E4:1", "D4:2 B3:4", "-:2 D4:2 G4:2", "A4:3 C5:1 A4:2", "G4:4 E4:2", "F4:2 E4:2 D4:2", "E4:5 -:1",
          "D4:3 F4:1 A4:2", "D5:4 C5:1 B4:1", "B4:2 G4:4", "-:2 A4:2 B4:2", "C5:3 A4:1 F4:2", "G4:3 E4:3", "C4:2 E4:2 F4:1 E4:1", "D4:5 -:1"]
B_TUNE = ["C5:4 A4:2", "F5:4 E5:1 D5:1", "E5:3 C5:3", "G4:6", "B4:2 D5:2 G5:2", "F5:2 E5:1 D5:1 B4:2", "A4:4 D5:2", "C5:3 B4:1 C5:1 E5:1"]


class Mix(music.Mix):
    length = LENGTH


def lines(bars, first, eighth=EIGHTH, beats=6):
    """music.tune at another tempo and metre."""
    prev = None
    for b, bar in enumerate(bars):
        pos = 0
        for tok in bar.split():
            name, k = tok.split(":")
            k = int(k)
            m = None if name == "-" else midi(name)
            if m is not None:
                yield (first + b) * beats * eighth + pos * eighth, k * eighth, m, prev
            prev, pos = m, pos + k
        assert pos == beats, bar


def log(f, rng):
    """A hollow log struck with something soft."""
    return cube(rng, f, .5, .11) + .5 * tone(.5, f * .5, f * .5, .1) * np.exp(-tt(.5) / .14)


def bed(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        fall = ((0, 4), (1, 3), (3, 2), (4, 1)) if b % 2 == 0 else ((1, 4), (2, 3), (3, 2), (5, 1))
        for i, k in fall:
            m.add(pluck(hz(notes[k] + (12 if b % 4 == 3 and k > 2 else 0)), 1.7, rng, .3, .85), at + i * EIGHTH, .24, .45 - .25 * k, .5, .012)
        m.add(pluck(hz(notes[0] + 12), 2.4, rng, .2, 1.2), at, .26, 0, .3)
        if b % 2 == 0:
            two = CHORDS[b:b + 2]
            for q in notes[1:4] if two[0] == two[1] else notes[1:3]:
                m.add(strings(hz(q), BAR * (2 if two[0] == two[1] else 1) - .1, rng, 1200, .6, .9), at, .085, 0, .55)
        elif CHORDS[b - 1] != c:
            for q in notes[1:3]:
                m.add(strings(hz(q), BAR - .1, rng, 1200, .5, .9), at, .085, 0, .55)
        if b % 8 == 0:                                  # the call, on wood: three strokes and a gap
            for i, q in enumerate(("D4", "A3", "B3")):
                m.add(log(hz(midi(q)), rng), at + i * 2 * EIGHTH, .30, (i - 1) * .5, .6, .003)
    return m.done(1.1, 4600)


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, up=0):
        for at, d, note, prev in lines(bars, first):
            m.add(inst(hz(note + up), d, None if prev is None else hz(prev + up)), at, gain, where, .5, .005)

    def pipe(f, d, prev): return flute(f, d * .97, rng, prev, .16)
    def viola(f, d, prev): return strings(f, d * .95, rng, 1900, .07, .16, 3)
    play(A_TUNE, 8, pipe, .20, .15)
    play(B_TUNE, 24, viola, .23, -.2, -12)
    play(B_TUNE, 24, pipe, .13, .3)
    play(A_TUNE, 32, viola, .19, -.25)
    play(A_TUNE[8:], 40, pipe, .16, .2, 12)
    return m.done(1.0)


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        for i, v in enumerate((1, 0, .5, .35, .7, .4) if b % 8 != 7 else (1, .5, .7, .6, .9, .8)):
            if v:
                m.add(drum(rng, 82 if i == 0 else 132, .4, .13 if i == 0 else .06, .3, 1.7), at + i * EIGHTH, .42 * v, -.1, .18, .003)
        for i, f in ((1, 520), (2, 390), (4, 520), (5, 620 if b % 2 else 390)):
            m.add(cube(rng, f, .16, .035), at + i * EIGHTH, .17, .4 if f > 400 else -.4, .2, .004)
        for i in range(6):
            m.add(shaker(rng, .08, 6200), at + i * EIGHTH, .16 if i in (0, 3) else .08, .5, .12, .004)
        for i, up in (0, 12), (3, 19), (4, 12):
            m.add(pluck(hz(notes[0] + up), .5, rng, .3, .4, .4), at + i * EIGHTH, .30 if i == 0 else .2, 0, .08, .002)
    return m.done(.5)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, v in enumerate((1, .4, .7, 0, .9, .5) if b % 4 != 3 else (1, .6, .8, .6, 1, .9)):
            if v:
                m.add(drum(rng, 52 if i in (0, 4) else 76, .9, .22, .45, 2.4), at + i * EIGHTH, .62 * v, .2 if i % 2 else -.2, .35, .003)
        for i in range(12):
            q = root + (12 if i % 4 else 0) + (7 if i % 6 == 5 else 0)
            m.add(strings(hz(q), EIGHTH / 2 * .75, rng, 2600, .012, .05, 3), at + i * EIGHTH / 2, .25 if i % 4 == 0 else .16, 0, .2, .003)
        for i, q in ((0, root), (0, root + 7), (4, root)) if b % 2 == 0 else ((0, root), (2, root + 7), (4, root)):
            m.add(brass(hz(q), EIGHTH * 1.4, rng, 1.0), at + i * EIGHTH, .10, -.3 if q == root else .3, .4)
        if b % 2:
            m.add(cube(rng, 300, .3, .06), at + 5 * EIGHTH, .34, -.3, .3)
    return m.done(.7, 4200)


def render(part, rng):
    name = part.split(".")[1]
    return level({"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng), music.LOUDNESS[name])
