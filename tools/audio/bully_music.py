"""The Bramble Bully's theme, original, written for this game.

A big ram who was only ever told "come". Four square beats, all shoulder, and he puts his foot down half a beat early at the end of every
second bar, because he never stops where he means to. The clapper round his neck knocks along: a dull lump of iron with no bell to hit.
The tune starts from the call, D A B, and then cannot leave the note alone.
40 bars at 138 crotchets a minute = 70 s, form: tread, A, B, A.

The same four layers as every theme; the fight layer comes up with each phase."""
import music
from fernreach_music import lines
from music import *

EIGHTH = 60 / 138 / 2
BAR = 8 * EIGHTH
BARS = 40
LENGTH = BARS * BAR
PARTS = ("bramble_bully.bed", "bramble_bully.lead", "bramble_bully.ride", "bramble_bully.fight")
MANIFEST = {"bramble_bully": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 138, "beatsPerBar": 4}}

CH = {k: [midi(x) for x in v.split()] for k, v in {
    "D": "D2 A2 D3 A3 D4", "Dm": "D2 A2 D3 F3 A3", "G": "G1 G2 D3 G3 B3", "C": "C2 G2 C3 E3 G3", "F": "F1 F2 C3 F3 A3", "E": "E2 B2 E3 G3 B3", "A": "A1 E2 A2 C#3 E3"}.items()}
A_CH = "Dm Dm G Dm F C G A Dm Dm G Dm F E A Dm".split()
CHORDS = "D D D A".split() + A_CH + "F C G Dm".split() + A_CH
A_TUNE = ["D4:3 A3:1 B3:2 B3:2", "B3:1 A3:1 B3:2 D4:4", "G4:3 D4:1 B3:2 G3:2", "A3:6 A3:1 C#4:1", "C4:3 F4:1 E4:2 C4:2", "G4:3 E4:1 C4:4", "B3:2 D4:2 F4:2 D4:2", "E4:4 C#4:2 A3:2",
          "D4:3 A3:1 B3:2 B3:2", "B3:1 A3:1 B3:2 F4:4", "G4:2 G4:2 F4:1 E4:1 D4:2", "A4:6 G4:1 F4:1", "C5:3 A4:1 F4:4", "B4:3 G4:1 E4:4", "A4:2 G4:2 E4:2 C#4:2", "D4:5 -:1 D4:2"]
B_TUNE = ["A4:4 C5:4", "G4:4 E4:2 G4:2", "D5:4 B4:4", "A4:2 F4:2 D4:4"]


class Mix(music.Mix):
    length = LENGTH


def clapper(rng):
    """Iron with nothing to ring against."""
    t = tt(.5)
    x = sum(a * np.sin(TAU * f * t + p) * np.exp(-t / d) for f, a, d, p in ((311, 1, .07, 0), (497, .6, .05, 1), (842, .4, .03, 2), (1290, .25, .02, 3)))
    return fade(x + .3 * cube(rng, 240, .5, .04), .0005, .05)


def bed(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        feet = (0, 4) if b % 2 == 0 else (0, 4, 7)      # the early foot
        for i in feet:
            m.add(drum(rng, 48 if i != 4 else 58, .9, .22, .5, 2.6), at + i * EIGHTH, .5 if i != 7 else .6, 0, .3, .002)
        for i in (0, 1, 2, 4, 5, 6):
            m.add(pluck(hz(notes[0] + (12 if i % 4 else 24) - (12 if notes[0] > 38 else 0)), .4, rng, .3, .3, .4), at + i * EIGHTH, .24 if i % 4 == 0 else .14, -.1, .12, .003)
        for q in notes[1:4]:
            m.add(strings(hz(q), BAR * .97, rng, 1100, .1, .25), at, .085, 0, .35)
        m.add(clapper(rng), at + 2 * EIGHTH, .20, .35, .3, .012)
        m.add(clapper(rng), at + 6 * EIGHTH, .14, .25, .3, .012)
    return m.done(.8, 4200)


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, up=0):
        for at, d, note, prev in lines(bars, first, EIGHTH, 8):
            m.add(inst(hz(note + up), d), at, gain, where, .35, .004)

    def horn(f, d): return brass(f, d * .88, rng, 1.0)
    def fiddle(f, d): return strings(f, d * .9, rng, 2500, .03, .1, 3)
    def pipe(f, d): return flute(f, d * .9, rng)
    play(A_TUNE, 4, horn, .13, -.2)
    play(A_TUNE[8:], 12, fiddle, .19, .2)
    play(B_TUNE, 20, pipe, .17, .2, 12)
    play(B_TUNE, 20, fiddle, .19, -.15)
    play(A_TUNE, 24, fiddle, .21, .2)
    play(A_TUNE, 24, horn, .12, -.25, -12)
    return m.done(.8)


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        at = b * BAR
        for i, v in enumerate((1, .4, .6, .4, .9, .4, .6, .5) if b % 4 != 3 else (1, .5, .7, .7, 1, .7, .9, 1)):
            m.add(drum(rng, 90 if i % 4 == 0 else 165, .35, .11 if i % 4 == 0 else .045, .4, 1.7), at + i * EIGHTH, .4 * v, -.1, .15, .003)
            m.add(shaker(rng), at + i * EIGHTH, .19 if i % 2 == 0 else .1, .45, .1, .004)
        for i in (1, 3, 6):
            m.add(pluck(hz(CH[c][2] + 12), .25, rng, .6, .18, .2), at + i * EIGHTH, .16, .3, .15, .002)
    return m.done(.5)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, v in enumerate((1, 0, .5, .5, .9, 0, .6, .5 if b % 2 == 0 else 1) if b % 4 != 3 else (1, .6, .7, .7, 1, .7, .8, 1)):
            if v:
                m.add(drum(rng, 50 if i in (0, 4, 7) else 74, .8, .2, .5, 2.4), at + i * EIGHTH, .6 * v, -.25 if i % 2 else .2, .3, .003)
        for i in range(16):
            q = root + (0, 12, 12, 7, 12, 12, 9, 12)[i % 8]
            m.add(strings(hz(q), EIGHTH / 2 * .7, rng, 2900, .01, .05, 3), at + i * EIGHTH / 2, .25 if i % 4 == 0 else .15, 0, .18, .003)
        for i, q in ((0, root), (0, root + 7), (3, root), (4, root)) if b % 2 == 0 else ((0, root), (4, root + 7), (6, root), (7, root)):
            m.add(brass(hz(q), EIGHTH * (1.5 if i in (0, 4) else .7), rng, 1.2), at + i * EIGHTH, .10, -.3 if q == root else .3, .3)
    return m.done(.6, 4200)


def render(part, rng):
    name = part.split(".")[1]
    return level({"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng), music.LOUDNESS[name])
