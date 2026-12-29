"""The Belltide Sea's theme, original, written for this game.

The bells here used to ring the tides in and out, so the call D A B is heard from under water: slow, soft and a long way off, and still
missing its fourth stroke. A rowing song in G over it, on a squeezebox. 6/8 at an easy pull of the oars.
48 bars at 66 dotted crotchets a minute = 87 s, form: call, A, B, A with company.

  bed    swell, harp, low strings, drowned bells   always
  lead   squeezebox, whistle, a second voice       down a little in a fight
  ride   frame drum, shaker, plucked bass          up with speed
  fight  big drums, horns, driven strings"""
import music
from music import *

EIGHTH = 60 / 66 / 3
BAR = 6 * EIGHTH
BARS = 48
LENGTH = BARS * BAR
PARTS = ("belltide.bed", "belltide.lead", "belltide.ride", "belltide.fight")
MANIFEST = {"belltide": {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in PARTS}, "seconds": LENGTH, "beatsPerMinute": 66, "beatsPerBar": 2}}

CH = {k: [midi(x) for x in v.split()] for k, v in {
    "G": "G1 G2 D3 B3 D4", "C": "C2 G2 E3 G3 C4", "D": "D2 A2 D3 F#3 A3", "Em": "E2 B2 E3 G3 B3", "Am": "A1 E2 A2 C3 E3", "F": "F2 C3 F3 A3 C4",
    "Bm": "B1 F#2 B2 D3 F#3", "G/B": "B1 G2 D3 G3 B3"}.items()}
CALL = "G G C G Em C D D".split()
A_CH = "G G C G Em C D D G G/B C Am F C D G".split()
B_CH = "Em Bm C G Am Em F D".split()
CHORDS = CALL + A_CH + B_CH + A_CH
A_TUNE = ["D4:2 G4:1 B4:3", "A4:2 G4:1 D4:3", "E4:2 G4:1 C5:2 B4:1", "B4:3 G4:3", "G4:2 A4:1 B4:2 E5:1", "D5:3 C5:2 B4:1", "A4:6", "-:3 D4:1 E4:1 F#4:1",
          "G4:2 B4:1 D5:3", "D5:2 E5:1 D5:2 B4:1", "C5:3 G4:3", "A4:2 B4:1 C5:2 E5:1", "F5:4 E5:1 C5:1", "E5:3 G4:3", "A4:2 B4:1 A4:2 F#4:1", "G4:5 -:1"]
B_TUNE = ["B4:4 G4:2", "F#4:3 D5:3", "E5:4 D5:1 C5:1", "D5:3 B4:3", "C5:2 B4:1 A4:3", "B4:2 G4:1 E4:3", "F4:3 A4:2 C5:1", "D5:6"]


def lines(bars, first):
    """music.tune at this theme's tempo."""
    for b, bar in enumerate(bars):
        pos = 0
        for tok in bar.split():
            name, k = tok.split(":")
            if name != "-":
                yield (first + b) * BAR + pos * EIGHTH, int(k) * EIGHTH, midi(name)
            pos += int(k)
        assert pos == 6, bar


def reed(f, d, rng, push=1.0):
    """A squeezebox: two reeds a hair apart, with the bellows leaning into each note."""
    total = d + .1
    e = curve(total, (0, 0), (.05, .8), (d * .5, 1), (max(.06, d - .02), .75), (total, 0))
    x = np.zeros(n(total))
    for off in (-1.6, 1.6):
        p = phase(np.full(n(total), f) + off) + rng.uniform(0, TAU)
        x += harmonics(p, [np.exp(-k * f / (900 + 900 * push)) / k ** .8 * (1 if k % 2 else .55) for k in range(1, int(min(18, 9000 / f)) + 1)])
    return x * e * .6


def deep_bell(f, rng):
    """A bell under water: the strike is gone and the top rolled off."""
    return filt(bell(f, 6.0, rng, 2.6, .5, 0), "lp", 900)


class Mix(music.Mix):
    length = LENGTH


def bed(rng):
    m = Mix(rng)
    swell = loop_noise(LENGTH, rng, -3, 2)              # two bars in, two bars out
    t = tt(LENGTH)[:swell.shape[1]]
    swell = filt(filt(swell, "lp", 900, circular=True), "hp", 120, circular=True) * (.35 + .65 * (.5 - .5 * np.cos(TAU * t / (4 * BAR))) ** 1.5)
    m.dry += .035 * swell
    for sec in (0, 8, 24, 32):
        for i, note in enumerate(("D3", "A2", "B2")):
            m.add(deep_bell(hz(midi(note) + 12), rng), sec * BAR + i * BAR, .36, (i - 1) * .4, .8, .002)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        for i, k in enumerate((0, 2, 3, 4, 3, 2)):
            if b >= 8 or i % 2 == 0:
                m.add(pluck(hz(notes[k] + (12 if k else 12)), 1.7, rng, .3, .85), at + i * EIGHTH, .19 + .06 * (i == 0), -.35 + .16 * k, .45)
        for q in notes[1:4]:
            m.add(strings(hz(q), BAR - .05, rng, 1100, .4, .7), at, .07 if b < 24 or b >= 32 else .095, 0, .5)
        m.add(strings(hz(notes[0] + 12), BAR - .05, rng, 700, .35, .7, 3), at, .10, 0, .3)
    return m.done(1.2, 4200)


def lead(rng):
    m = Mix(rng)

    def play(bars, first, inst, gain, where, up=0, send=.4):
        for at, d, note in lines(bars, first):
            m.add(inst(hz(note + up), d), at, gain, where, send, .005)

    def box(f, d): return reed(f, d * .95, rng)
    def pipe(f, d): return flute(f, d * .95, rng)
    def fiddle(f, d): return strings(f, d * .93, rng, 2000, .08, .15, 2)
    play(A_TUNE, 8, box, .21, .1)
    play(B_TUNE, 24, pipe, .17, -.15, 12, .55)
    play(B_TUNE, 24, fiddle, .14, .3, -12)
    play(A_TUNE, 32, box, .19, .1)
    play(A_TUNE, 32, pipe, .10, -.3, 12, .55)
    for b in range(32, 48):                             # the crew joins in underneath
        for q in CH[CHORDS[b]][2:4]:
            m.add(reed(hz(q), BAR * .92, rng, .4), b * BAR, .055, -.35, .4)
    return m.done(1.0)


def ride(rng):
    m = Mix(rng)
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        for i, v in enumerate((1, 0, .4, .7, .3, .5) if b % 8 != 7 else (1, .4, .6, .8, .6, .9)):
            if v:
                low = i in (0, 3)
                m.add(drum(rng, 80 if low else 140, .45, .13 if low else .05, .3, 1.7), at + i * EIGHTH, .42 * v, -.1, .2, .004)
        for i in range(12):
            m.add(shaker(rng), at + i * EIGHTH / 2, (.18, .05, .09, .06)[i % 4] if i % 6 else .2, .45, .1, .005)
        for i, k in ((0, 0), (2, 1), (3, 0), (5, 1)):
            m.add(pluck(hz(notes[k] + 12), .5, rng, .3, .45, .4), at + i * EIGHTH, .30 if i in (0, 3) else .17, 0, .1, .003)
        for i in (1, 2, 4, 5):
            for j, q in enumerate(notes[2:]):
                m.add(pluck(hz(q + 12), .35, rng, .7, .2, .15), at + i * EIGHTH + j * .01, .055, .35, .2, .003)
    return m.done(.6)


def fight(rng):
    m = Mix(rng)
    half = EIGHTH / 2                                   # twice as busy as the song, so the same tempo turns urgent
    for b, c in enumerate(CHORDS):
        notes, at = CH[c], b * BAR
        root = notes[0] + 12
        for i, v in enumerate((1, 0, .4, .7, 0, .5, 1, 0, .5, .7, .4, .6) if b % 4 != 3 else (1, 0, .6, .8, .5, .6, 1, .6, .7, 1, .8, 1)):
            if v:
                m.add(drum(rng, 52 if i % 6 == 0 else 76, .8, .2, .45, 2.4), at + i * half, .56 * v, -.25 if i % 2 else .2, .35, .003)
        for i in range(24):
            q = root + (12 if i % 3 else 0) + (7 if i % 6 == 4 else 0)
            m.add(strings(hz(q), half / 2 * .8, rng, 2700, .01, .05, 3), at + i * half / 2, .22 if i % 3 == 0 else .12, 0, .2, .003)
        for i, q in ((0, root), (0, root + 7), (6, root)) if b % 2 == 0 else ((0, root), (4, root), (6, root + 7), (10, root)):
            m.add(brass(hz(q), half * 2.4, rng, 1.0), at + i * half, .10, -.3 if q == root else .3, .4)
    return m.done(.8, 4200)


def render(part, rng):
    name = part.split(".")[1]
    return level({"bed": bed, "lead": lead, "ride": ride, "fight": fight}[name](rng), music.LOUDNESS[name])
