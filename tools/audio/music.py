"""Marrow Ford theme, original, written for this game.

Idea: four bells fell silent. The call is four strokes, D A B and a rest where the fourth should be; it opens every section and the
fourth stroke is only ever heard on levelling up (and, one day, at the end of the story). 6/8 because the Emberjack gallops in three.
64 bars at 96 dotted crotchets a minute = 80 s, form: call, A, B, A with company.

The parts are the same length to the sample and share one clock, so the game fades them against each other:
  bed    harp, strings, tower bells      always
  lead   whistle-flute, fiddle, bells    down a little in a fight
  ride   frame drum, strum, bass         up with speed
  fight  big drums, low horns, driven strings"""
import numpy as np
from dsp import *
from instruments import *

EIGHTH = 60 / 96 / 3
BAR = 6 * EIGHTH
BARS = 64
LENGTH = BARS * BAR
PARTS = ("marrow_ford.bed", "marrow_ford.lead", "marrow_ford.ride", "marrow_ford.fight")
MANIFEST = {"marrow_ford": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 96, "beatsPerBar": 2}}

NOTE = {"C": 0, "C#": 1, "D": 2, "E": 4, "F": 5, "F#": 6, "G": 7, "A": 9, "B": 11}
def midi(s): return NOTE[s[:-1]] + 12 * (int(s[-1]) + 1)


# chord: bass, then the notes above it
CH = {k: [midi(x) for x in v.split()] for k, v in {
    "D": "D2 A3 D4 F#4 A4", "G": "G2 G3 B3 D4 G4", "G/D": "D2 G3 B3 D4 G4", "Bm": "B1 F#3 B3 D4 F#4", "A": "A1 A3 C#4 E4 A4",
    "Asus": "A1 A3 D4 E4 A4", "C": "C2 G3 C4 E4 G4", "Em": "E2 G3 B3 E4 G4", "D/F#": "F#2 A3 D4 F#4 A4"}.items()}
A_CH = "D D G/D D Bm G A A D D C G Bm G Asus D".split()
B_CH = "Bm Bm G G D D/F# A A G G D/F# D Em Em Asus A".split()
CHORDS = A_CH + A_CH + B_CH + A_CH

# melody: one string per bar, note:eighths, "-" is a rest
A_TUNE = ["A4:3 D5:2 E5:1", "F#5:4 E5:1 D5:1", "B4:3 D5:3", "A4:6", "D5:2 E5:1 F#5:3", "G5:2 F#5:1 E5:2 D5:1", "E5:6", "-:3 E5:1 D5:1 C#5:1",
          "A4:3 D5:2 E5:1", "F#5:3 A5:3", "G5:2 E5:1 C5:3", "D5:3 B4:3", "B4:2 D5:1 F#5:3", "E5:2 D5:1 B4:3", "A4:2 B4:1 E5:3", "D5:5 -:1"]
B_TUNE = ["F#5:6", "E5:3 D5:3", "B4:6", "D5:3 G5:3", "A5:4 F#5:2", "F#5:6", "E5:3 C#5:3", "A4:6",
          "B4:3 D5:3", "G5:4 F#5:2", "A5:3 F#5:3", "D5:6", "E5:2 F#5:1 G5:3", "B5:3 G5:3", "A5:6", "-:3 E5:1 C#5:1 B4:1"]


def tune(bars, first_bar):
    """Yields (start s, length s, midi, previous midi or None)."""
    prev = None
    for b, bar in enumerate(bars):
        pos = 0
        for tok in bar.split():
            name, k = tok.split(":")
            k = int(k)
            if name == "-":
                prev = None
            else:
                m = midi(name)
                yield (first_bar + b) * BAR + pos * EIGHTH, k * EIGHTH, m, prev
                prev = m
            pos += k
        assert pos == 6, bar


class Mix:
    """A stereo loop. Everything that rings past the end comes round to the start, so there is no seam."""
    length = LENGTH

    def __init__(self, rng):
        self.rng, self.dry, self.wet = rng, np.zeros((2, n(self.length))), np.zeros((2, n(self.length)))

    def add(self, x, at, gain=1.0, where=0.0, send=0.25, human=0.006):
        x = pan(x, where) if x.ndim == 1 else x
        at = (at + self.rng.uniform(-human, human)) % self.length
        g = gain * self.rng.uniform(.92, 1.06)
        place(self.dry, x, at, g, wrap=True)
        place(self.wet, x, at, g * send, wrap=True)

    def done(self, tau=.9, bright=5200):
        ir = room(tau * 3.2, np.random.default_rng(7), tau, bright, .02)
        return self.dry + convolve(self.wet, ir, True)


def bed(rng):
    m = Mix(rng)
    for sec in range(4):                                # the call: three strokes and a silence
        for i, note in enumerate(("D4", "A3", "B3")):
            m.add(bell(hz(midi(note)), 4.5, rng, 1.9, .8), sec * 16 * BAR + i * BAR / 2, .34, (i - 1) * .35, .6, .002)
    pattern = (1, 2, 3, 4, 3, 2)
    for b, c in enumerate(CHORDS):
        notes = CH[c]
        quiet = b < 8
        for i, k in enumerate(pattern):                 # harp
            if quiet and i % 2:
                continue
            m.add(pluck(hz(notes[k]), 1.5, rng, .35, .75), b * BAR + i * EIGHTH, .20 + .05 * (i == 0), -.3 + .15 * k, .4)
        m.add(pluck(hz(notes[0] + 12), 2.2, rng, .25, 1.1), b * BAR, .26, 0, .25)
    b = 0
    while b < BARS:                                     # strings hold a chord for as long as it lasts
        k = 1
        while b + k < BARS and CHORDS[b + k] == CHORDS[b] and (b + k) % 16:
            k += 1
        swell = 1.25 if 32 <= b < 48 else 1.0
        for m_ in CH[CHORDS[b]][1:4]:
            m.add(strings(hz(m_), k * BAR - .1, rng, 1500, .45, .7), b * BAR, .085 * swell, 0, .5)
        m.add(strings(hz(CH[CHORDS[b]][0] + 12), k * BAR - .1, rng, 900, .4, .7, 3), b * BAR, .10 * swell, 0, .3)
        b += k
    return m.done()


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, send, up=0):
        for at, d, note, prev in tune(bars, first):
            m.add(inst(hz(note + up), d, None if prev is None else hz(prev + up)), at, gain, where, send, .004)

    def whistle(f, d, prev): return flute(f, d * .96, rng, prev)
    def fiddle(f, d, prev): return strings(f, d * .92, rng, 2600, .06, .12, 2)
    def ring(f, d, prev): return bell(f, d + 1.2, rng, .9, .8, .2)
    play(A_TUNE[8:], 8, ring, .15, .2, .6)              # opening: only the second half of the tune, on bells
    play(A_TUNE, 16, whistle, .20, .1, .45)
    play(B_TUNE, 32, ring, .13, -.25, .6)
    play(B_TUNE, 32, fiddle, .20, .15, .5, -12)
    play(A_TUNE, 48, whistle, .20, .1, .45)
    play(A_TUNE, 48, fiddle, .15, -.3, .45, -12)
    return m.done()


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        fill = b % 8 == 7
        for i, v in enumerate((1, 0, .45, .75, 0, .5) if not fill else (1, .4, .6, .8, .7, .9)):       # da - da-dum: a gallop
            if v:
                low = i in (0, 3)
                m.add(drum(rng, 84 if low else 150, .4, .12 if low else .05, .35, 1.7), at + i * EIGHTH, .42 * v, -.1, .18, .003)
        for i in range(6):
            m.add(shaker(rng), at + i * EIGHTH, .10 if i % 3 else .19, .45, .1, .004)
        for i in (0, 2, 3, 5):                          # strum, low to high on the beat and back
            order = notes[1:] if i in (0, 3) else notes[:1:-1]
            for j, q in enumerate(order):
                m.add(pluck(hz(q), .5, rng, .7, .28, .15), at + i * EIGHTH + j * .009, .095 if i in (0, 3) else .06, .35, .2, .002)
        for i, up in ((0, 12), (2, 12), (3, 19 if c != "C" else 12), (5, 12)):
            m.add(pluck(hz(notes[0] + up), .42, rng, .3, .4, .4), at + i * EIGHTH, .30 if i in (0, 3) else .18, 0, .08, .002)
    return m.done(.5)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        hits = (1, 0, .5, 1, .5, .5) if b % 4 != 3 else (1, .6, .6, 1, .8, 1)
        for i, v in enumerate(hits):
            if v:
                m.add(drum(rng, 52 if i in (0, 3) else 74, .9, .24, .45, 2.4), at + i * EIGHTH, .62 * v, -.25 if i % 2 else .2, .4, .003)
        for i in range(12):                             # driven strings in sixteenths, root and fifth, open so it never fights the tune
            q = root + (12 if i % 3 else 0) + (7 if i % 6 == 4 else 0)
            m.add(strings(hz(q), EIGHTH / 2 * .7, rng, 2800, .012, .05, 3), at + i * EIGHTH / 2, .26 if i % 3 == 0 else .16, 0, .2, .003)
        for i, q in ((0, root), (3, root), (0, root + 7)) if b % 2 == 0 else ((0, root), (2, root), (3, root + 7), (5, root)):
            m.add(brass(hz(q), EIGHTH * (1.5 if i in (0, 3) else .7), rng, 1.1), at + i * EIGHTH, .10, -.3 if q == root else .3, .4)
        if b % 4 == 3:                                  # iron on the turn of the phrase
            m.add(bell(hz(root + 24), 1.4, rng, .4, 1.4, .8), at + 3 * EIGHTH, .16, .4, .5)
    return m.done(.7, 4200)


LOUDNESS = {"bed": -21.0, "lead": -21.0, "ride": -20.0, "fight": -18.0}


def render(part, rng):
    name = part.split(".")[1]
    x = {"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng)
    return level(x, LOUDNESS[name])
