"""Mother Snapper's theme, original, written for this game.

The town's bell call is D A B and a missing fourth. She stole the bell, so her music is that call gone wrong: D A B-flat, on a cracked
bell, in the minor. 6/8 again but it limps, with all the weight on the first beat, like something huge walking.
48 bars at 112 dotted crotchets a minute = 51 s, form: tread, A, B, A.

The same four layers as the town, so the game drives both alike:
  bed    tread, low strings, cracked bell     always
  lead   the tune on low fiddle and horn       down a little as the fight grows
  ride   frame drum and shaker                 up with speed
  fight  big drums, driven strings, horns      up with each phase"""
import music
from music import *

EIGHTH = 60 / 112 / 3
BAR = 6 * EIGHTH
BARS = 48
LENGTH = BARS * BAR
PARTS = ("mother_snapper.bed", "mother_snapper.lead", "mother_snapper.ride", "mother_snapper.fight")
MANIFEST = {"mother_snapper": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 112, "beatsPerBar": 2}}
NOTE = {**music.NOTE, "Bb": 10, "Eb": 3, "G#": 8}


def midi(s): return NOTE[s[:-1]] + 12 * (int(s[-1]) + 1)


CH = {k: [midi(x) for x in v.split()] for k, v in {
    "Dm": "D2 A2 D3 F3 A3", "Eb": "Eb2 Bb2 Eb3 G3 Bb3", "Gm": "G1 G2 D3 G3 Bb3", "Bb": "Bb1 F2 D3 F3 Bb3", "A": "A1 E2 C#3 E3 A3", "F": "F2 C3 F3 A3 C4"}.items()}
TREAD = "Dm Dm Eb Dm Dm Dm Eb A".split()
A_CH = "Dm Dm Eb Dm Gm Dm Eb A Dm Dm Bb Gm Eb A Dm Dm".split()
B_CH = "Bb F Gm Dm Bb F Eb A".split()
CHORDS = TREAD + A_CH + B_CH + A_CH
A_TUNE = ["D4:3 A3:3", "Bb3:4 A3:1 G3:1", "G3:3 Bb3:3", "A3:6", "Bb3:2 A3:1 G3:3", "F3:3 A3:3", "Eb4:4 D4:1 Bb3:1", "C#4:6",
          "D4:3 A3:3", "F4:4 E4:1 D4:1", "D4:3 Bb3:3", "G4:4 F4:1 D4:1", "Eb4:2 D4:1 Bb3:2 G3:1", "A3:3 C#4:3", "D4:6", "-:3 A3:1 Bb3:1 C#4:1"]
B_TUNE = ["F4:4 D4:2", "C4:6", "D4:2 Eb4:1 D4:2 Bb3:1", "A3:6", "F4:4 G4:2", "A4:4 F4:2", "G4:3 Eb4:3", "E4:3 C#4:3"]


def cracked_bell(f, rng):
    return bell(f, 2.6, rng, 1.0, .9) + .7 * bell(f * 1.03, 2.6, rng, .7, 1.0, .5)


class Mix(music.Mix):
    length = LENGTH


def lines(bars, first):
    """music.tune at this theme's tempo and with its notes."""
    prev = None
    for b, bar in enumerate(bars):
        pos = 0
        for tok in bar.split():
            name, k = tok.split(":")
            k = int(k)
            m = None if name == "-" else midi(name)
            if m is not None:
                yield (first + b) * BAR + pos * EIGHTH, k * EIGHTH, m, prev
            prev, pos = m, pos + k
        assert pos == 6, bar


def bed(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        m.add(drum(rng, 46, 1.0, .26, .5, 2.8), at, .55, 0, .3, .002)                  # the tread: a heavy foot, and the other one dragging
        m.add(drum(rng, 60, .6, .14, .3, 2.2), at + 4 * EIGHTH, .26, .2, .3, .003)
        for i in (0, 2, 3, 5):
            m.add(pluck(hz(notes[0] + 12), .5, rng, .25, .4, .4), at + i * EIGHTH, .24 if i in (0, 3) else .13, -.1, .15)
        for q in notes[1:4]:
            m.add(strings(hz(q), BAR * .98, rng, 1000, .12, .3), at, .085, 0, .4)
        if b % 8 in (0, 4):
            for i, q in enumerate(("D4", "A3", "Bb3")):
                m.add(cracked_bell(hz(midi(q)), rng), at + i * BAR / 2, .17, (i - 1) * .4, .6, .003)
    return m.done(1.1, 4200)


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, up=0):
        for at, d, note, prev in lines(bars, first):
            m.add(inst(hz(note + up), d), at, gain, where, .4, .004)

    def fiddle(f, d): return strings(f, d * .93, rng, 2300, .04, .12, 3)
    def horn(f, d): return brass(f, d * .9, rng, .8)
    def pipe(f, d): return flute(f, d * .9, rng)
    play(A_TUNE, 8, fiddle, .24, .15)
    play(A_TUNE[8:], 16, horn, .11, -.3, -12)
    play(B_TUNE, 24, pipe, .17, .2, 12)
    play(B_TUNE, 24, fiddle, .16, -.2)
    play(A_TUNE, 32, fiddle, .22, .15)
    play(A_TUNE, 32, horn, .13, -.25)
    return m.done(.9)


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        at = b * BAR
        for i, v in enumerate((1, 0, .5, .8, .35, .55) if b % 4 != 3 else (1, .5, .6, .9, .7, .9)):
            if v:
                m.add(drum(rng, 88 if i in (0, 3) else 158, .4, .12 if i in (0, 3) else .05, .4, 1.7), at + i * EIGHTH, .42 * v, -.1, .16, .003)
        for i in range(6):
            m.add(shaker(rng), at + i * EIGHTH, .10 if i % 3 else .2, .45, .1, .004)
        for i in (2, 5):
            m.add(pluck(hz(CH[c][0] + 24), .3, rng, .6, .2, .2), at + i * EIGHTH, .16, .3, .15, .002)
    return m.done(.5)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, v in enumerate((1, 0, .5, .9, .5, .6) if b % 4 != 3 else (1, .6, .7, 1, .8, 1)):
            if v:
                m.add(drum(rng, 50 if i in (0, 3) else 72, .9, .22, .5, 2.4), at + i * EIGHTH, .62 * v, -.25 if i % 2 else .2, .35, .003)
        for i in range(12):
            q = root + (12 if i % 3 else 0) + (1 if i in (5, 11) else 0)          # the half step up is her teeth
            m.add(strings(hz(q), EIGHTH / 2 * .7, rng, 3000, .01, .05, 3), at + i * EIGHTH / 2, .26 if i % 3 == 0 else .16, 0, .2, .003)
        for i, q in ((0, root), (0, root + 7), (3, root)) if b % 2 == 0 else ((0, root), (2, root + 1), (3, root), (5, root + 7)):
            m.add(brass(hz(q), EIGHTH * (1.6 if i in (0, 3) else .7), rng, 1.2), at + i * EIGHTH, .11, -.3 if q == root else .3, .35)
    return m.done(.7, 4200)


def render(part, rng):
    name = part.split(".")[1]
    return level({"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng), music.LOUDNESS[name])
