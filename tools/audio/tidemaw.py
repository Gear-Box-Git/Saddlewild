"""Tidemaw's theme, original, written for this game.

Four beats to the bar, where everything on land goes in three: this is the sea's own time. Eight notes walk up out of the low strings
and slide back, a wave that never quite breaks, and the horns call D A B-flat across it. E flat over D is its jaw closing.
40 bars at 132 crotchets a minute = 73 s, form: swell, A, B, A.

  bed    the wave, deep drum, drowned bell     always
  lead   horns, then fiddles                   down a little as the fight grows
  ride   frame drums and shaker                up with speed
  fight  big drums, driven strings, low horns  up with each phase"""
import music
from belltide import deep_bell
from music import *

EIGHTH = 60 / 132 / 2
BAR = 8 * EIGHTH
BARS = 40
LENGTH = BARS * BAR
PARTS = ("tidemaw.bed", "tidemaw.lead", "tidemaw.ride", "tidemaw.fight")
MANIFEST = {"tidemaw": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 132, "beatsPerBar": 4}}
NOTE = {**music.NOTE, "Bb": 10, "Eb": 3}


def midi(s): return NOTE[s[:-1]] + 12 * (int(s[-1]) + 1)


CH = {k: [midi(x) for x in v.split()] for k, v in {
    "Dm": "D2 A2 D3 F3 A3", "Eb": "Eb2 Bb2 Eb3 G3 Bb3", "Cm": "C2 G2 C3 Eb3 G3", "Bb": "Bb1 F2 Bb2 D3 F3", "Gm": "G1 D2 G2 Bb2 D3", "A": "A1 E2 A2 C#3 E3"}.items()}
SWELL = "Dm Dm Eb Dm Dm Dm Eb A".split()
A_CH = "Dm Cm Dm Eb Gm Dm Eb A Dm Cm Bb Gm".split()
B_CH = "Bb Cm Gm Dm Bb Cm Eb A".split()
CHORDS = SWELL + A_CH + B_CH + A_CH
A_TUNE = ["D4:3 A3:3 Bb3:2", "G3:6 C4:2", "D4:3 F4:3 E4:2", "Eb4:6 D4:1 C4:1", "Bb3:3 D4:3 G4:2", "F4:5 E4:1 D4:2", "Eb4:3 G4:3 Bb4:2", "A4:8",
          "D4:3 A4:3 G4:2", "Eb4:5 D4:1 C4:2", "D4:3 Bb3:3 F3:2", "G3:4 Bb3:2 C#4:2"]
B_TUNE = ["F4:4 D4:2 Bb3:2", "Eb4:4 G4:4", "D4:2 G4:2 Bb4:4", "A4:8", "F4:2 G4:2 F4:2 D4:2", "Eb4:4 C4:4", "Bb4:3 G4:3 Eb4:2", "C#4:4 E4:4"]


def lines(bars, first):
    for b, bar in enumerate(bars):
        pos = 0
        for tok in bar.split():
            name, k = tok.split(":")
            if name != "-":
                yield (first + b) * BAR + pos * EIGHTH, int(k) * EIGHTH, midi(name)
            pos += int(k)
        assert pos == 8, bar


class Mix(music.Mix):
    length = LENGTH


def bed(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        for i, k in enumerate((0, 1, 2, 3, 4, 3, 2, 1)):                               # up and back: the wave
            m.add(strings(hz(notes[k]), EIGHTH * 1.1, rng, 900 + 150 * k, .03, .15, 3), at + i * EIGHTH, .17 + .02 * k, -.3 + .15 * k, .35, .004)
        m.add(drum(rng, 44, 1.2, .3, .4, 2.6), at, .55, 0, .35, .002)
        m.add(drum(rng, 58, .7, .16, .3, 2.2), at + 5 * EIGHTH, .26, .2, .3, .003)
        m.add(strings(hz(notes[0]), BAR * .98, rng, 600, .1, .3, 3), at, .11, 0, .3)
        if b % 8 in (0, 4):
            for i, q in enumerate(("D4", "A3", "Bb3")):
                m.add(deep_bell(hz(midi(q)), rng), at + i * BAR / 2, .26, (i - 1) * .4, .7, .003)
    return m.done(1.2, 3800)


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, up=0):
        for at, d, note in lines(bars, first):
            m.add(inst(hz(note + up), d), at, gain, where, .4, .004)

    def horn(f, d): return brass(f, d * .92, rng, .9)
    def fiddle(f, d): return strings(f, d * .94, rng, 2300, .05, .12, 3)
    play(A_TUNE, 8, horn, .17, -.2)
    play(B_TUNE, 20, fiddle, .22, .2, 12)
    play(B_TUNE, 20, horn, .10, -.3, -12)
    play(A_TUNE, 28, horn, .16, -.25)
    play(A_TUNE, 28, fiddle, .17, .2, 12)
    return m.done(1.0)


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        at = b * BAR
        for i, v in enumerate((1, 0, .4, .7, 0, .5, .8, .35) if b % 4 != 3 else (1, .4, .6, .8, .5, .7, .9, .8)):
            if v:
                low = i in (0, 3, 6)
                m.add(drum(rng, 86 if low else 150, .4, .12 if low else .05, .4, 1.7), at + i * EIGHTH, .42 * v, -.1, .16, .003)
        for i in range(8):
            m.add(shaker(rng), at + i * EIGHTH, .19 if i in (0, 3, 6) else .09, .45, .1, .004)
        for i in (3, 6):
            m.add(pluck(hz(CH[c][0] + 24), .3, rng, .6, .2, .2), at + i * EIGHTH, .16, .3, .15, .002)
    return m.done(.5)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, v in enumerate((1, 0, .5, .9, 0, .5, .9, .4) if b % 4 != 3 else (1, .5, .7, 1, .6, .8, 1, 1)):
            if v:
                m.add(drum(rng, 49 if i in (0, 3, 6) else 71, .9, .22, .5, 2.4), at + i * EIGHTH, .6 * v, -.25 if i % 2 else .2, .35, .003)
        for i in range(16):
            q = root + (12 if i % 6 not in (0, 3) else 0) + (1 if i in (7, 15) else 0)           # its jaw, a half step up
            m.add(strings(hz(q), EIGHTH / 2 * .75, rng, 2900, .01, .05, 3), at + i * EIGHTH / 2, .25 if i in (0, 6, 12) else .15, 0, .2, .003)
        for i, q in ((0, root), (0, root + 7), (3, root), (6, root)) if b % 2 == 0 else ((0, root), (3, root + 1), (6, root), (6, root + 7)):
            m.add(brass(hz(q), EIGHTH * (2 if i == 0 else 1.2), rng, 1.2), at + i * EIGHTH, .11, -.3 if q == root else .3, .35)
    return m.done(.8, 4000)


def render(part, rng):
    name = part.split(".")[1]
    return level({"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng), music.LOUDNESS[name])
