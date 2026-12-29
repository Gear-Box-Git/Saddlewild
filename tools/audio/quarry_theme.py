"""Old Quarry's theme, original, written for this game.

He has the shard in his chest, so his is the one boss tune with the bell call in it whole and in tune: D, A, B, as slow as he walks,
and still no fourth note. Under it three hammer blows and a rest, over and over, because no one has rung the end of the shift.
D minor with a raised sixth, 4/4. 32 bars at 96 = 80 s, form: tread, A, B, A.

  bed    hammers, low strings, the shard's A          always
  lead   low horns, then fiddle over them             down a little as the fight grows
  ride   hand drums, shaker                           up with speed
  fight  big drums, driven strings, iron, horns       up with each phase"""
import music
from music import *
from rustlands_theme import iron, lines

EIGHTH = 60 / 96 / 2
BAR = 8 * EIGHTH
BARS = 32
LENGTH = BARS * BAR
PARTS = ("old_quarry.bed", "old_quarry.lead", "old_quarry.ride", "old_quarry.fight")
MANIFEST = {"old_quarry": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 96, "beatsPerBar": 4}}

CH = {k: [midi(x) for x in v.split()] for k, v in {
    "Dm": "D2 A2 D3 F3 A3", "G": "G1 G2 D3 G3 B3", "F": "F1 F2 C3 F3 A3", "C": "C2 G2 E3 G3 C4", "Am": "A1 E2 C3 E3 A3", "A": "A1 E2 C#3 E3 A3"}.items()}
A_CH = "Dm G Dm Am Dm G C Dm".split()
B_CH = "F C Dm A F G Am Dm".split()
CHORDS = ["Dm", "Dm", "G", "Dm"] * 2 + A_CH + B_CH + A_CH
A_TUNE = ["D4:4 A3:4", "B3:6 -:2", "D4:2 E4:2 F4:2 D4:2", "E4:4 A3:4", "D4:4 A4:4", "B4:6 A4:2", "G4:2 F4:1 E4:1 C4:4", "D4:6 -:2"]
B_TUNE = ["F4:4 A4:4", "G4:4 E4:4", "F4:2 E4:2 D4:4", "C#4:8", "F4:4 C5:4", "B4:4 G4:4", "A4:2 G4:2 E4:2 C4:2", "D4:6 -:2"]


class Mix(music.Mix):
    length = LENGTH


def bed(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        for i in range(3):                               # blow, blow, blow, and the place where the bell should be
            m.add(drum(rng, 44, 1.0, .26, .6, 2.8), at + 2 * i * EIGHTH, .5 - .06 * i, 0, .35, .003)
            m.add(iron(rng, 760 + 60 * i), at + 2 * i * EIGHTH, .16, .4 - .3 * i, .6, .003)
        for q in notes[1:4]:
            m.add(strings(hz(q), BAR * .99, rng, 900, .15, .35), at, .085, 0, .4)
        m.add(strings(hz(notes[0] + 12), BAR * .99, rng, 600, .1, .3, 3), at, .1, 0, .3)
        if b % 2 == 0:                                   # the shard hums
            m.add(flute(hz(69), BAR * 1.7, rng, None, .04), at, .035, .1, .9)
    return m.done(1.1, 4200)


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, up=0):
        for at, d, note, prev in lines(bars, first, EIGHTH):
            m.add(inst(hz(note + up), d), at, gain, where, .4, .004)

    def horn(f, d): return brass(f, d * .94, rng, .9)
    def fiddle(f, d): return strings(f, d * .94, rng, 2200, .05, .14, 3)
    def ring(f, d): return bell(f, d + 1.0, rng, .9, .8, .3)
    play(A_TUNE, 8, horn, .17, -.2, -12)
    play(A_TUNE[:2], 8, ring, .12, .2)
    play(A_TUNE[4:6], 12, ring, .12, .2)
    play(B_TUNE, 16, fiddle, .2, .15)
    play(B_TUNE, 16, horn, .10, -.3, -12)
    play(A_TUNE, 24, horn, .16, -.2)
    play(A_TUNE, 24, fiddle, .16, .25, 12)
    play(A_TUNE[:2], 24, ring, .12, 0, 12)
    return m.done(.9)


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        at = b * BAR
        for i, v in enumerate((1, .35, .8, .35, .9, .4, .5, .6) if b % 4 != 3 else (1, .5, .8, .6, .9, .7, .8, .9)):
            m.add(drum(rng, 90 if i % 2 == 0 else 168, .4, .11 if i % 2 == 0 else .045, .45, 1.7), at + i * EIGHTH, .4 * v, -.1, .16, .003)
        for i in range(16):
            m.add(shaker(rng), at + i * EIGHTH / 2, .07 if i % 4 else .17, .45, .1, .003)
        for i in (1, 3, 6, 7):
            m.add(pluck(hz(CH[c][0] + 24), .3, rng, .6, .2, .2), at + i * EIGHTH, .16, .3, .15, .002)
    return m.done(.5)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, v in enumerate((1, 0, 1, 0, 1, .5, .4, .6) if b % 4 != 3 else (1, .5, 1, .6, 1, .7, .8, 1)):
            if v:
                m.add(drum(rng, 48 if i in (0, 2, 4) else 74, .9, .23, .55, 2.5), at + i * EIGHTH, .62 * v, -.25 if i % 2 else .2, .35, .003)
        for i in range(16):
            q = root + (0 if i % 4 == 0 else 12) + (3 if i in (6, 7) and c in ("Dm", "Am") else 0)
            m.add(strings(hz(q), EIGHTH / 2 * .75, rng, 2900, .01, .05, 3), at + i * EIGHTH / 2, .26 if i % 4 == 0 else .16, 0, .2, .003)
        for i in (0, 2, 4):
            m.add(brass(hz(root), EIGHTH * 1.3, rng, 1.2), at + i * EIGHTH, .11, -.3, .35)
            m.add(brass(hz(root + 7), EIGHTH * 1.3, rng, 1.2), at + i * EIGHTH, .09, .3, .35)
            m.add(iron(rng, 700, 1), at + i * EIGHTH, .34, .1, .35, .002)
    return m.done(.7, 4200)


def render(part, rng):
    name = part.split(".")[1]
    return level({"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng), music.LOUDNESS[name])
