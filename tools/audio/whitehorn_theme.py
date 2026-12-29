"""Whitehorn, original, written for this game.

The town's bell call again, D A B and a rest, but struck very high and far off, with the echo of it coming back from another cliff a bar
later. Nothing underneath but open fifths, so it is neither glad nor sad until the tune arrives. The tune climbs: every phrase starts a
step above the one before, like someone going up a stair, and only the last comes down.
64 bars at 75 dotted crotchets a minute = 102 s, form: snow, A, A with company, B, A.

  bed    high bells and their echo, open strings, a slow low pluck    always
  lead   whistle-flute, low fiddle, bells                             down a little in a fight
  ride   sleigh shaker, frame drum, strummed fifths                   up with speed
  fight  big drums, low horns, driven strings                         up with danger"""
import music
from music import *

EIGHTH = 60 / 75 / 3
BAR = 6 * EIGHTH
BARS = 64
LENGTH = BARS * BAR
PARTS = ("whitehorn.bed", "whitehorn.lead", "whitehorn.ride", "whitehorn.fight")
MANIFEST = {"whitehorn": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 75, "beatsPerBar": 2}}

CH = {k: [midi(x) for x in v.split()] for k, v in {
    "D5": "D2 A2 D3 A3 D4", "Bm": "B1 F#2 D3 F#3 B3", "G": "G1 D2 G2 B2 D3", "A": "A1 E2 A2 E3 A3", "Em": "E2 B2 E3 G3 B3",
    "F#m": "F#1 C#2 A2 C#3 F#3", "G2": "G1 D2 A2 B2 D3", "C": "C2 G2 C3 G3 C4"}.items()}
SNOW = "D5 D5 G2 D5 D5 D5 Bm A".split()
A_CH = "D5 D5 G2 D5 Bm G2 A A D5 F#m G2 Bm Em C A D5".split()
B_CH = "Bm F#m G2 D5 Em Bm C A Bm F#m G2 D5 Em C G2 A".split()
CHORDS = SNOW + A_CH + A_CH + B_CH + SNOW[:-1] + ["D5"]
A_TUNE = ["D4:3 A4:3", "B4:2 A4:4", "E4:3 B4:3", "A4:6", "F#4:3 B4:2 C#5:1", "D5:3 B4:3", "A4:2 B4:1 C#5:3", "-:3 E4:3",
          "F#4:3 A4:3", "C#5:2 A4:1 F#4:3", "G4:3 D5:3", "F#5:4 E5:1 D5:1", "B4:3 E5:3", "G5:2 E5:1 C5:3", "A4:2 B4:1 E4:3", "D4:5 -:1"]
B_TUNE = ["F#5:4 D5:2", "C#5:6", "B4:2 D5:1 G5:3", "A5:6", "G5:3 E5:3", "D5:2 C#5:1 B4:3", "E5:3 G5:3", "E5:4 C#5:2",
          "F#5:4 D5:2", "C#5:3 A4:3", "B4:2 D5:1 G5:3", "F#5:6", "E5:2 D5:1 B4:3", "C5:3 E5:3", "D5:3 B4:3", "A4:4 -:2"]


class Mix(music.Mix):
    length = LENGTH


def lines(bars, first):
    prev = None
    for b, bar in enumerate(bars):
        pos = 0
        for tok in bar.split():
            name, k = tok.split(":")
            k, m = int(k), None if name == "-" else midi(name)
            if m is not None:
                yield (first + b) * BAR + pos * EIGHTH, k * EIGHTH, m, prev
            prev, pos = m, pos + k
        assert pos == 6, bar


def bed(rng):
    m = Mix(rng)
    for b in range(0, BARS, 8):                                     # the call, and the other cliff's answer
        for i, note in enumerate(("D5", "A4", "B4")):
            m.add(bell(hz(midi(note)), 4.5, rng, 2.0, .7), b * BAR + i * BAR / 2, .26, -.45, .7, .003)
            m.add(bell(hz(midi(note)), 4.0, rng, 1.6, .35, .05), (b + 2) * BAR + i * BAR / 2, .10, .65, 1.3, .003)
    b = 0
    while b < BARS:
        k = 1
        while b + k < BARS and CHORDS[b + k] == CHORDS[b] and (b + k) % 8:
            k += 1
        for i, q in enumerate(CH[CHORDS[b]][1:]):
            m.add(strings(hz(q + (12 if i else 0)), k * BAR - .1, rng, 1150, .7, .9), b * BAR, .075, 0, .6)
        b += k
    for b, c in enumerate(CHORDS):
        notes = CH[c]
        m.add(pluck(hz(notes[0] + 12), 2.4, rng, .22, 1.2), b * BAR, .26, 0, .3)
        for i, k in ((3, 3), (5, 4)) if b % 2 else ((2, 2), (3, 4)):
            m.add(pluck(hz(notes[k] + 12), 1.7, rng, .4, .8), b * BAR + i * EIGHTH, .16, .3 if k == 4 else -.3, .55)
        if b % 4 == 1:                                              # snow coming off a branch: a few small high notes, falling
            for i, q in enumerate(rng.permutation([4, 3, 2])):
                m.add(bell(hz(notes[q] + 24), 1.2, rng, .4, .3, .1), b * BAR + (3.5 + .5 * i) * EIGHTH, .045, .5 - .4 * i, .9)
    return m.done(1.3, 5600)


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, send, up=0):
        for at, d, note, prev in lines(bars, first):
            m.add(inst(hz(note + up), d, None if prev is None else hz(prev + up)), at, gain, where, send, .005)

    def whistle(f, d, prev): return flute(f, d * .97, rng, prev, .13)
    def fiddle(f, d, prev): return strings(f, d * .94, rng, 2100, .08, .18, 2)
    def ring(f, d, prev): return bell(f, d + 1.4, rng, 1.0, .6, .15)
    play(A_TUNE, 8, whistle, .20, .1, .6)
    play(A_TUNE, 24, whistle, .17, .15, .55)
    play(A_TUNE, 24, fiddle, .19, -.25, .5, -12)
    play(B_TUNE, 40, fiddle, .20, .1, .5, -12)
    play(B_TUNE, 40, ring, .12, -.3, .7)
    play(A_TUNE[8:], 56, ring, .13, .2, .7)
    play(A_TUNE[8:], 56, whistle, .14, -.1, .6)
    return m.done(1.1)


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        fill = b % 8 == 7
        for i, v in enumerate((1, 0, .4, .75, .3, .5) if not fill else (1, .4, .6, .8, .6, .9)):
            if v:
                low = i in (0, 3)
                m.add(drum(rng, 80 if low else 146, .4, .12 if low else .05, .35, 1.7), at + i * EIGHTH, .42 * v, -.1, .22, .003)
        for i in range(12):                                         # harness: twice as quick as the drum
            m.add(shaker(rng, .06, 6200), at + i * EIGHTH / 2, (.17 if i % 6 == 0 else .10 if i % 2 == 0 else .055), .4, .15, .004)
        for i in (0, 2, 3, 5):
            for j, q in enumerate(notes[1:4] if i in (0, 3) else notes[3:0:-1]):
                m.add(pluck(hz(q + 12), .5, rng, .7, .28, .15), at + i * EIGHTH + j * .01, .10 if i in (0, 3) else .065, .3, .25, .002)
        for i in (0, 3, 5):
            m.add(pluck(hz(notes[0] + 12), .42, rng, .3, .4, .4), at + i * EIGHTH, .28 if i in (0, 3) else .17, 0, .08, .002)
    return m.done(.6)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, v in enumerate((1, .35, .5, 1, 0, .6) if b % 4 != 3 else (1, .6, .6, 1, .8, 1)):
            if v:
                m.add(drum(rng, 50 if i in (0, 3) else 72, .9, .24, .45, 2.4), at + i * EIGHTH, .62 * v, -.25 if i % 2 else .2, .45, .003)
        for i in range(12):
            q = root + (12 if i % 3 else 0) + (7 if i % 6 == 4 else 0)
            m.add(strings(hz(q), EIGHTH / 2 * .72, rng, 2700, .012, .06, 3), at + i * EIGHTH / 2, .26 if i % 3 == 0 else .16, 0, .25, .003)
        for i, q in ((0, root), (0, root + 7)) if b % 2 == 0 else ((0, root), (3, root + 7), (5, root)):
            m.add(brass(hz(q), EIGHTH * (2.4 if b % 2 == 0 else .9), rng, 1.1), at + i * EIGHTH, .11, -.3 if q == root else .3, .5)
        if b % 4 == 3:
            m.add(bell(hz(root + 24), 1.4, rng, .4, 1.3, .8), at + 3 * EIGHTH, .14, .4, .6)
    return m.done(.8, 4400)


def render(part, rng):
    name = part.split(".")[1]
    return level({"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng), music.LOUDNESS[name])
