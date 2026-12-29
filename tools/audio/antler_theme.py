"""The Pale Antler's theme, original, written for this game.

A hunt, but it is the stag who hunts. Horns call in fifths across the ice, answered a bar later from the other side, over a gallop that
never gets a full breath: every fourth bar loses its last beat to a stroke of the bell it stole. D A B is there, low and whole, and the
tune leans on the same three notes in the minor. Where Mother Snapper's music limps, this one runs.
48 bars at 128 dotted crotchets a minute = 45 s, form: hoofs, A, B, A.

  bed    gallop, low strings, the hung bell    always
  lead   horns and their echo, fiddle          down a little as the fight grows
  ride   frame drum and harness                up with speed
  fight  big drums, driven strings, brass      up with each phase"""
import music
from music import *

EIGHTH = 60 / 128 / 3
BAR = 6 * EIGHTH
BARS = 48
LENGTH = BARS * BAR
PARTS = ("pale_antler.bed", "pale_antler.lead", "pale_antler.ride", "pale_antler.fight")
MANIFEST = {"pale_antler": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 128, "beatsPerBar": 2}}
NOTE = {**music.NOTE, "Bb": 10}


def midi(s): return NOTE[s[:-1]] + 12 * (int(s[-1]) + 1)


CH = {k: [midi(x) for x in v.split()] for k, v in {
    "Dm": "D2 A2 D3 F3 A3", "Bm": "B1 F#2 B2 D3 F#3", "Gm": "G1 D2 G2 Bb2 D3", "Am": "A1 E2 A2 C3 E3", "C": "C2 G2 C3 E3 G3", "Bb": "Bb1 F2 Bb2 D3 F3", "A": "A1 E2 A2 C#3 E3"}.items()}
HOOF = "Dm Dm Dm Bm Dm Dm C A".split()
A_CH = "Dm Dm C Dm Bb Gm Am A Dm Dm C Dm Gm Bb A Dm".split()
B_CH = "Bm Bm Dm Dm C C Am Am Bb Bb C Dm Gm Bb A A".split()
CHORDS = HOOF + A_CH + B_CH + A_CH[8:]
A_TUNE = ["D4:3 A4:3", "D5:4 C5:1 A4:1", "G4:3 C5:3", "A4:6", "F4:2 D4:1 Bb4:3", "G4:2 Bb4:1 D5:3", "C5:2 B4:1 A4:3", "E4:3 C#4:3",
          "D4:3 A4:3", "F5:4 E5:1 D5:1", "E5:2 C5:1 G4:3", "A4:3 D5:3", "Bb4:2 A4:1 G4:3", "D5:2 Bb4:1 F4:3", "E4:2 A4:1 C#5:3", "D5:5 -:1"]
B_TUNE = ["B4:2 D5:1 F#5:3", "F#5:2 D5:1 B4:3", "A4:6", "F4:2 A4:1 D5:3", "E5:3 G5:3", "E5:2 C5:1 G4:3", "A4:6", "-:3 A4:1 B4:1 C5:1",
          "D5:3 F5:3", "D5:2 Bb4:1 F4:3", "G4:2 C5:1 E5:3", "F5:4 D5:2", "G5:3 Bb4:3", "F5:2 D5:1 Bb4:3", "A4:6", "E4:2 G4:1 C#5:3"]


class Mix(music.Mix):
    length = LENGTH


def lines(bars, first):
    for b, bar in enumerate(bars):
        pos = 0
        for tok in bar.split():
            name, k = tok.split(":")
            k = int(k)
            if name != "-":
                yield (first + b) * BAR + pos * EIGHTH, k * EIGHTH, midi(name)
            pos += k
        assert pos == 6, bar


def bed(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        short = b % 4 == 3
        for i, v in ((0, 1), (2, .45), (3, .8), (5, .45)):          # da, da-dum, da: four hoofs
            if short and i == 5:
                continue
            m.add(drum(rng, 54 if i in (0, 3) else 78, .5, .13, .4, 2.3), at + i * EIGHTH, .42 * v, -.15 if i < 3 else .15, .3, .003)
            m.add(pluck(hz(notes[0] + 12), .5, rng, .25, .4, .4), at + i * EIGHTH, .24 * v, 0, .15)
        for q in notes[1:4]:
            m.add(strings(hz(q), BAR * .98, rng, 1000, .1, .3), at, .08, 0, .45)
        if short:
            m.add(bell(hz(midi(("D3", "A2", "B2")[b // 4 % 3])), 2.6, rng, 1.1, 1.0, .6), at + 4.5 * EIGHTH, .30, 0, .7, .002)
    return m.done(1.0, 4400)


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, up=0, late=0.0, send=.4):
        for at, d, note in lines(bars, first):
            m.add(inst(hz(note + up), d), at + late, gain, where, send, .004)

    def fiddle(f, d): return strings(f, d * .93, rng, 2400, .035, .1, 3)
    def horn(f, d): return brass(f, d * .92, rng, .9)
    def pipe(f, d): return flute(f, d * .9, rng)
    for b in (0, 4):                                                # the hunt is called, and called back
        play(["D4:2 A4:1 D5:3"], b, horn, .15, -.45, 0, 0, .5)
        play(["D4:2 A4:1 D5:3"], b + 2, horn, .08, .6, 0, 0, 1.1)
    play(A_TUNE, 8, horn, .15, -.2)
    play(A_TUNE, 8, fiddle, .14, .25)
    play(B_TUNE, 24, fiddle, .21, .15)
    play(B_TUNE, 24, pipe, .11, -.3)
    play(A_TUNE[8:], 40, horn, .15, -.2)
    play(A_TUNE[8:], 40, fiddle, .17, .25, 0)
    return m.done(.9)


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        at = b * BAR
        for i, v in enumerate((1, .3, .5, .85, .3, .6) if b % 4 != 3 else (1, .5, .6, .9, .3, 0)):
            if v:
                m.add(drum(rng, 90 if i in (0, 3) else 160, .35, .11 if i in (0, 3) else .05, .4, 1.7), at + i * EIGHTH, .42 * v, -.1, .16, .003)
        for i in range(6):
            m.add(shaker(rng, .06, 6400), at + i * EIGHTH, .18 if i % 3 == 0 else .10, .45, .1, .004)
        for i in (0, 2, 3, 5):
            m.add(pluck(hz(CH[c][0] + 24), .3, rng, .6, .2, .2), at + i * EIGHTH, .16, .3, .15, .002)
    return m.done(.5)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, v in enumerate((1, 0, .6, 1, .5, .7) if b % 4 != 3 else (1, .6, .7, 1, .9, 0)):
            if v:
                m.add(drum(rng, 48 if i in (0, 3) else 70, .8, .2, .5, 2.4), at + i * EIGHTH, .62 * v, -.25 if i % 2 else .2, .35, .003)
        for i in range(12):
            q = root + (0, 12, 7, 12, 7, 12)[i % 6]
            m.add(strings(hz(q), EIGHTH / 2 * .7, rng, 3000, .01, .05, 3), at + i * EIGHTH / 2, .26 if i % 3 == 0 else .16, 0, .2, .003)
        for i, q in ((0, root), (0, root + 7), (3, root), (3, root + 7)) if b % 2 == 0 else ((0, root), (2, root), (3, root + 7), (5, root + 7)):
            m.add(brass(hz(q), EIGHTH * (1.6 if i in (0, 3) else .7), rng, 1.2), at + i * EIGHTH, .10, -.3 if q == root else .3, .35)
    return m.done(.7, 4400)


def render(part, rng):
    name = part.split(".")[1]
    return level({"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng), music.LOUDNESS[name])
