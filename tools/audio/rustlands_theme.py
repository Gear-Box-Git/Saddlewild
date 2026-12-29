"""The Rustlands theme, original, written for this game: a work song with nobody left to call the end of it.

Hammers fall three, three, two through every bar and never on the last beat of a phrase, where the bell should be. One voice calls,
the crew answers low. The bell call, D A B and a silence, opens each section from a long way off. D with a flat seventh, 4/4.
36 bars at 104 = 83 s, form: call, A, A, B, A.

  bed    long-necked lute, low strings, far bells, one hammer     always
  lead   flute calls, horns and fiddle answer                      down a little in a fight
  ride   hand drums, shaker, strum                                 up with speed
  fight  big drums, driven strings, iron                           with enemies"""
import music
from music import *

EIGHTH = 60 / 104 / 2
BAR = 8 * EIGHTH
BARS = 36
LENGTH = BARS * BAR
PARTS = ("rustlands.bed", "rustlands.lead", "rustlands.ride", "rustlands.fight")
MANIFEST = {"rustlands": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 104, "beatsPerBar": 4}}

CH = {k: [midi(x) for x in v.split()] for k, v in {
    "D": "D2 A2 D3 F#3 A3", "C": "C2 G2 E3 G3 C4", "G": "G1 G2 D3 G3 B3", "Am": "A1 E2 C3 E3 A3", "Bm": "B1 F#2 D3 F#3 B3", "Em": "E2 B2 E3 G3 B3"}.items()}
A_CH = "D D C D D Am G D".split()
B_CH = "Bm D G Em C G Am D".split()
CHORDS = ["D"] * 4 + A_CH + A_CH + B_CH + A_CH
CALL = ["A4:3 C5:1 D5:2 C5:2", "A4:3 G4:1 A4:4", "-:8", "-:8", "D5:3 E5:1 F#5:2 E5:2", "D5:2 C5:2 A4:4", "-:8", "-:8"]
ANSWER = ["-:8", "-:8", "-:1 D4:1 E4:1 G4:1 A4:2 G4:2", "E4:2 D4:6", "-:8", "-:8", "C5:3 B4:1 G4:2 E4:2", "D4:6 -:2"]
B_TUNE = ["F#5:6 E5:2", "D5:4 A4:4", "G5:3 F#5:1 E5:2 D5:2", "E5:8", "C5:4 D5:2 E5:2", "D5:4 B4:4", "A4:3 B4:1 C5:2 E5:2", "D5:6 -:2"]
HAMMER = (0, 3, 6)


def lines(bars, first, eighth=EIGHTH):
    """(start s, length s, midi, previous) for bars of eight eighths."""
    prev = None
    for b, bar in enumerate(bars):
        pos = 0
        for tok in bar.split():
            name, k = tok.split(":")
            k = int(k)
            if name == "-":
                prev = None
            else:
                yield ((first + b) * 8 + pos) * eighth, k * eighth, midi(name), prev
                prev = midi(name)
            pos += k
        assert pos == 8, bar


class Mix(music.Mix):
    length = LENGTH


def iron(rng, f=1180, g=1.0):
    """A pick on stone, some way off."""
    return g * (cube(rng, f, .12, .02) + .35 * bell(f * .74, .4, rng, .07, 1.2, .5)[: n(.12)])


def bed(rng):
    m = Mix(rng)
    for b in range(0, BARS, 8):
        at = (b if b == 0 else b - 4) * BAR
        for i, q in enumerate(("D4", "A3", "B3")):
            m.add(bell(hz(midi(q)), 4.2, rng, 1.8, .7), at + i * BAR / 2, .2, (i - 1) * .4, .8, .002)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, up, v in ((0, 0, 1), (1, 12, .4), (3, 12, .75), (4, 7, .5), (6, 10 if c != "C" else 12, .7), (7, 12, .4)):
            m.add(pluck(hz(root + up), .9, rng, .45, .5, .14), at + i * EIGHTH, .27 * v, -.2, .3)
        for q in notes[1:4]:
            m.add(strings(hz(q), BAR * 1.02, rng, 900, .3, .5), at, .075, 0, .45)
        for i in HAMMER[: 2 if b % 4 == 3 else 3]:
            m.add(iron(rng, 1180 if i else 980), at + i * EIGHTH, .10 if i else .14, .55, .7, .004)
    return m.done(1.0, 4800)


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, send, up=0):
        for at, d, note, prev in lines(bars, first):
            m.add(inst(hz(note + up), d, None if prev is None else hz(prev + up)), at, gain, where, send, .005)

    def pipe(f, d, prev): return flute(f, d * .95, rng, prev, .16)
    def horn(f, d, prev): return brass(f, d * .92, rng, .75)
    def fiddle(f, d, prev): return strings(f, d * .92, rng, 2200, .06, .14, 3)
    for first in 4, 12, 28:
        play(CALL, first, pipe, .21, .15, .5)
        play(ANSWER, first, horn, .15, -.3, .4, -12)
        play(ANSWER, first, fiddle, .15, .3, .4, -12 if first == 4 else 0)
    play(CALL, 28, fiddle, .13, -.2, .45, -12)
    play(B_TUNE, 20, fiddle, .19, .1, .5, -12)
    play(B_TUNE, 20, pipe, .13, -.1, .5)
    return m.done()


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at, fill = CH[c], b * BAR, b % 4 == 3
        for i, v in enumerate((1, .3, .4, .85, .3, .4, .8, .45) if not fill else (1, .4, .6, .9, .6, .7, .9, .8)):
            low = i in HAMMER
            m.add(drum(rng, 86 if low else 172, .4, .11 if low else .045, .45, 1.7), at + i * EIGHTH, .4 * v, -.15, .18, .003)
        for i in range(16):
            m.add(shaker(rng), at + i * EIGHTH / 2, .07 if i % 4 else .16, .45, .1, .003)
        for i in (0, 3, 5, 6):
            for j, q in enumerate(notes[2:] if i in (0, 6) else notes[:1:-1]):
                m.add(pluck(hz(q + 12), .45, rng, .7, .22, .15), at + i * EIGHTH + j * .01, .085, .35, .2, .002)
        for i, up in ((0, 0), (3, 0), (4, 7), (6, 10 if c != "C" else 12)):
            m.add(pluck(hz(notes[0] + 12 + up), .4, rng, .3, .35, .4), at + i * EIGHTH, .24, 0, .08, .002)
    return m.done(.5)


def fight(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, v in enumerate((1, 0, .4, .95, 0, .5, .9, .5) if b % 4 != 3 else (1, .5, .6, 1, .6, .7, 1, 1)):
            if v:
                m.add(drum(rng, 50 if i in HAMMER else 74, .9, .23, .5, 2.4), at + i * EIGHTH, .6 * v, -.25 if i % 2 else .2, .35, .003)
        for i in range(16):
            q = root + (0 if i % 6 == 0 else 12) + (-2 if i in (14, 15) else 0)
            m.add(strings(hz(q), EIGHTH / 2 * .75, rng, 2800, .01, .05, 3), at + i * EIGHTH / 2, .25 if i % 6 == 0 else .15, 0, .2, .003)
        for i in HAMMER:
            m.add(iron(rng, 880, 1), at + i * EIGHTH, .3, .4, .35, .002)
            m.add(brass(hz(root + (7 if i == 3 else 0)), EIGHTH * 1.4, rng, 1.1), at + i * EIGHTH, .10, -.3, .35)
    return m.done(.7, 4200)


def render(part, rng):
    name = part.split(".")[1]
    return level({"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng), music.LOUDNESS[name])
