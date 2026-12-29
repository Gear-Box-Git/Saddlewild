"""Copperhold Keep. The keepguard have the voices of ordinary people saying things that are not theirs, so every call is dead level and dead on the
beat, with a small bright bell on it. Castellan Vane never raises his voice: his staff does it for him. The Hollow Toll is all four bells struck at once,
which is the one thing the four bells were never meant to do.

The music is in four, not in six like everything that gallops. The town's call is D A B and a rest; here the rest has been filled in."""
from types import SimpleNamespace
import music
from boss import midi
import cragram, hushwing, voices  # noqa: F401  their voices answer the bell at the end
from catalog import SOUNDS, sound
from dsp import *
from instruments import *
from music import Mix as TownMix
from voices import shout

KG = dict(jitter=.03, range=45)
CAP = dict(jitter=.02, range=60)
VN = dict(jitter=.015, range=90)
HT = dict(jitter=.015, range=140)


def ting(rng, g=1.0, note=86, sec=.5):
    """The bell on the belt."""
    return g * bell(hz(note), sec, rng, .16, 1.1, .5)


def clank(rng, g=1.0, f=520):
    """Copper on copper: two cubes and a short ring that is not a note."""
    x = np.zeros(n(.4))
    place(x, cube(rng, f, .1, .02), 0, 1)
    place(x, cube(rng, f * 1.47, .1, .014), .012, .7)
    place(x, bell(f * 1.9, .35, rng, .07, 1.3, .3), .002, .35)
    return g * x


def level_call(rng, sec, note, amp=None, open_=1.0):
    """A person's voice with everything that makes it theirs taken out."""
    f = hz(note)
    return shout(rng, sec, f, f * 1.01, f * .995, amp, open_)


@sound("keepguard.idle", 3, lufs=-30, **KG)
def _(rng):
    x = np.zeros(n(.9))
    for i in range(2):
        place(x, drum(rng, 92, .12, .03, .5, 1.8), .36 * i, .5)
    place(x, ting(rng, .35), .36)
    return fade(x)


@sound("keepguard.alert", 2, lufs=-19, caption="[keepguard: halt]", **KG)
def _(rng):
    x = np.zeros(n(.8))
    place(x, ting(rng, .6), 0)
    place(x, level_call(rng, .2, 50), .08, .8)
    place(x, level_call(rng, .3, 50, None, 1.15), .33)
    return fade(x)


@sound("keepguard.windup", 2, lufs=-20, tell=.61, caption="[keepguard draws back]", jitter=.02, range=40)
def _(rng):
    sec = .61
    x = .55 * whoosh(rng, sec, 200, 760, 1.2, .92) + .8 * level_call(rng, sec, 48, curve(sec, (0, 0), (sec * .9, 1), (sec, 0)), .8)
    place(x, clank(rng, .25), .06)
    return fade(x, .003, .02)


@sound("keepguard.clank", 2, lufs=-18, tell=.7, caption="[shield comes up]", jitter=.02, range=45)
def _(rng):
    """Two knocks on the shield, then the breath before the shove."""
    sec = .7
    x = .7 * whoosh(rng, sec, 160, 700, 1.1, .93)
    place(x, clank(rng, .3, 380), .04)
    place(x, clank(rng, .45, 400), .26)
    return fade(x + .8 * level_call(rng, sec, 46, curve(sec, (0, 0), (sec * .5, .2), (sec * .92, 1), (sec, 0)), .8), .003, .02)


@sound("keepguard.crank", 2, lufs=-20, tell=.85, caption="[crossbow is wound]", jitter=.02, range=55)
def _(rng):
    """Ratchet clicks that climb, and a string humming tighter."""
    sec = .85
    x = .5 * tone(sec, 110, 330, .4) * curve(sec, (0, 0), (sec * .92, 1), (sec, 0))
    for i in range(9):
        place(x, cube(rng, 640 + 50 * i, .05, .008), .05 + .086 * i, .2 + .09 * i)
    return fade(x, .003, .02)


@sound("keepguard.bell", 2, lufs=-17, tell=1.1, caption="[order bell]", jitter=.01, range=70)
def _(rng):
    """Three even strokes, each louder. Whoever is in earshot falls in."""
    x = np.zeros(n(1.1))
    for i, at in enumerate((.12, .43, .74)):
        place(x, bell(hz(79), .36, rng, .3, 1.1, .5), at, .45 + .28 * i)
    return fade(x, .003, .03)


@sound("keepguard.shoot", 2, lufs=-18, **KG)
def _(rng):
    x = whoosh(rng, .3, 700, 3000, 1, .1)
    place(x, tone(.14, 420, 150, .03) * decay(.14, .035), 0, 1)
    place(x, cube(rng, 520, .09, .015), 0, .8)
    return fade(x, .001)


@sound("keepguard.hurt", 3, lufs=-21, **KG)
def _(rng):
    """The one sound they make that is their own."""
    x = np.zeros(n(.4))
    place(x, shout(rng, .2, rng.uniform(180, 230), 215, 140), 0)
    place(x, ting(rng, .2, 85, .3), .03)
    return fade(x)


@sound("keepguard.defeat", 2, lufs=-19, caption="[a belt bell breaks]", **KG)
def _(rng):
    """The bell cracks, somebody sits down, and lets out a breath as if they had been holding it for a year."""
    x = np.zeros(n(1.5))
    place(x, bell(hz(86), .5, rng, .12, 1.4, .9), 0, .7)
    place(x, bell(hz(85.4), .5, rng, .1, 1.4, .5), .01, .6)
    place(x, scatter(rng, .5, 6, 0, (900, 2200), 1.3, .01), .05, .4)
    place(x, drum(rng, 70, .3, .07, .5), .38, .8)
    place(x, shout(rng, .6, 165, 150, 105, np.hanning(n(.6)), .9), .6, .6)
    return fade(x, .001, .06)


@sound("captain.windup", 2, lufs=-18, tell=.7, caption="[captain draws back]", jitter=.02, range=60)
def _(rng):
    sec = .7
    e = curve(sec, (0, 0), (.1, .35), (sec * .92, 1), (sec, 0))
    x = .6 * whoosh(rng, sec, 130, 620, 1.1, .93) + level_call(rng, sec, 41, e, .75)
    place(x, clank(rng, .35, 300), .05)
    return fade(x, .003, .02)


# ---- Castellan Vane ---------------------------------------------------------------------------------------------
def staff(rng, sec=1.0, note=62, g=1.0):
    return g * (bell(hz(note), sec, rng, .7, .9, .4) + .5 * bell(hz(note + 7), sec, rng, .4, .8, .2))


@sound("vane.idle", 2, lufs=-28, **VN)
def _(rng):
    """He clears his throat, and taps the staff once."""
    x = np.zeros(n(1.0))
    place(x, shout(rng, .14, 112, 118, 108, None, .7), 0, .6)
    place(x, drum(rng, 88, .2, .04, .6), .5)
    return fade(x)


@sound("vane.alert", 1, lufs=-16, caption="[Castellan Vane: good evening]", **VN)
def _(rng):
    x = np.zeros(n(1.6))
    for i, (d, nt) in enumerate(((.16, 45), (.2, 45), (.34, 43))):
        place(x, shout(rng, d, hz(nt), hz(nt) * 1.06, hz(nt) * .97), (0, .2, .44)[i], .7)
    place(x, staff(rng, .9), .7, .8)
    return fade(x, .002, .08)


@sound("vane.roar", 2, lufs=-13, caption="[Castellan Vane strikes the floor]", **VN)
def _(rng):
    """Not a roar. The butt of the staff on stone, three times, and every bell in the court with it."""
    x = np.zeros(n(2.0))
    for i in range(3):
        place(x, drum(rng, 58, .6, .13, .9, 2.6), .34 * i, .8 + .2 * i)
        place(x, staff(rng, 1.1, 62, .5 + .2 * i), .34 * i)
    return fade(x, .001, .15)


@sound("vane.windup", 2, lufs=-18, tell=.65, caption="[Vane draws back]", jitter=.015, range=70)
def _(rng):
    sec = .65
    x = .8 * whoosh(rng, sec, 170, 900, 1.2, .93) + .6 * shout(rng, sec, 98, 104, 130, curve(sec, (0, 0), (sec * .9, 1), (sec, 0)), .8)
    return fade(x, .003, .02)


@sound("vane.decree", 2, lufs=-17, tell=.95, caption="[Vane raises the staff]", jitter=.01, range=90)
def _(rng):
    """One held note on the staff bell, swelling, damped by a hand."""
    sec = .95
    t = tt(sec)
    x = sum(a * np.sin(TAU * hz(62) * r * t) for r, a in ((.5, .5), (1, 1), (1.2, .5), (2, .5), (3.01, .2))) * curve(sec, (0, .05), (sec * .92, 1), (sec, 0))
    return fade(x + .8 * whoosh(rng, sec, 300, 1600, 1.2, .93), .003, .02)


@sound("vane.bell", 2, lufs=-16, tell=1.05, caption="[Vane rings for order]", jitter=.01, range=100)
def _(rng):
    x = np.zeros(n(1.05))
    for i, at in enumerate((.1, .4, .7)):
        place(x, staff(rng, .35, 62, .45 + .28 * i), at)
    return fade(x, .003, .03)


@sound("vane.ring", 2, lufs=-14, **VN)
def _(rng):
    x = np.zeros(n(1.4))
    place(x, drum(rng, 52, .8, .2, .9, 3.2), 0, 1.3)
    place(x, clank(rng, .6, 300), 0)
    place(x, staff(rng, 1.2, 50, .8), .002)
    place(x, sweep(rng.standard_normal(n(1.2)), "bp", curve(1.2, (0, 300), (1.2, 900)), .9) * curve(1.2, (0, 1), (1.2, 0)), .03, .5)
    return fade(x, .0003, .1)


@sound("vane.splat", 3, lufs=-19, range=60, jitter=.06)
def _(rng):
    x = np.zeros(n(.5))
    place(x, clank(rng, 1, rng.uniform(420, 560)), 0)
    place(x, drum(rng, 96, .3, .06, .6), 0, 1)
    place(x, scatter(rng, .45, 5, .02, (600, 1800), 1.4, .01), 0, .4)
    return fade(x, .0005)


@sound("vane.bite", 2, lufs=-16, **VN)
def _(rng):
    x = np.zeros(n(.6))
    place(x, whoosh(rng, .1, 300, 1700, 1, .7), 0, .4)
    place(x, clank(rng, 1, 330), .04)
    place(x, staff(rng, .5, 62, .4), .042)
    return fade(x, .001, .05)


@sound("vane.hurt", 3, lufs=-21, **VN)
def _(rng):
    return fade(shout(rng, .22, rng.uniform(128, 142), 150, 104))


@sound("vane.topple", 1, lufs=-15, caption="[Vane loses his footing]", **VN)
def _(rng):
    x = np.zeros(n(1.6))
    place(x, shout(rng, .4, 150, 190, 110, None, 1.2), 0, .8)
    place(x, clank(rng, 1, 260), .32)
    place(x, drum(rng, 60, .5, .12, .8), .34, 1.1)
    for i in range(4):                                       # the staff rolls away
        place(x, clank(rng, .5 - .1 * i, 500 + 40 * i), .6 + .2 * i)
    return fade(x, .001, .1)


@sound("vane.defeat", 1, lufs=-15, caption="[Castellan Vane puts down his staff]", **VN)
def _(rng):
    """The staff is put down, not dropped. Then a long breath out."""
    x = np.zeros(n(3.2))
    place(x, shout(rng, .5, 140, 150, 96), 0, .6)
    place(x, drum(rng, 64, .5, .1, .7), .8, .8)
    place(x, clank(rng, .5, 300), .82)
    place(x, staff(rng, 2.2, 62, .5), .84)
    place(x, shout(rng, 1.2, 118, 112, 84, np.hanning(n(1.2)), .8), 1.5, .5)
    return fade(x, .001, .3)


# ---- the Hollow Toll --------------------------------------------------------------------------------------------
FOUR = 38, 45, 47, 40                                        # D A B, and the E that belongs after them, two octaves down and all at once


def toll(rng, sec=2.0, g=1.0, bright=.9, strike=.4, up=0):
    x = np.zeros(n(sec))
    for q in FOUR:
        x += bell(hz(q + up), sec, rng, 1.5, bright, strike)
    return g * x / 2


def swell(rng, sec, up=0):
    """The four bells backwards: they come out of nothing and stop dead."""
    t = tt(sec)
    x = sum(a * np.sin(TAU * hz(q + up) * r * t + rng.uniform(0, 6)) for q in FOUR for r, a in ((1, 1), (1.2, .5), (2, .6), (3.01, .3)))
    return x / 4 * curve(sec, (0, .03), (sec * .5, .25), (sec * .93, 1), (sec, 0))


def groan(rng, sec, a, b, amp=None):
    e = curve(sec, (0, 0), (.1, 1), (sec * .8, .8), (sec, 0)) if amp is None else amp
    return throat(sec, curve(sec, (0, a), (sec, b)), [(260, 80, 1), (610, 140, .6), (1400, 260, .2)], rng, e, .25, .5, 19, 1.0, .004, .5)


@sound("toll.idle", 2, lufs=-25, **HT)
def _(rng):
    return fade(toll(rng, 2.0, .6, .35, .05) + .6 * groan(rng, 2.0, 40, 37), .1, .3)


@sound("toll.alert", 1, lufs=-12, caption="[the Hollow Toll rings]", **HT)
def _(rng):
    x = np.zeros(n(3.0))
    place(x, swell(rng, .7), 0, .6)
    place(x, toll(rng, 2.3, 1.2), .7)
    place(x, drum(rng, 36, 1.0, .3, .8, 3), .7, 1.2)
    place(x, groan(rng, 1.8, 62, 44), .8, .6)
    return fade(x, .01, .3)


@sound("toll.roar", 2, lufs=-11, caption="[the Hollow Toll rings louder]", **HT)
def _(rng):
    x = np.zeros(n(2.6))
    for i in range(3):
        place(x, toll(rng, 1.5, .7 + .2 * i, 1.1), .32 * i)
        place(x, drum(rng, 38, .8, .24, .8, 3), .32 * i, .9)
    place(x, groan(rng, 1.8, 84, 48), .3, .7)
    return fade(x, .002, .3)


@sound("toll.windup", 2, lufs=-16, tell=.9, caption="[chains drag]", jitter=.015, range=100)
def _(rng):
    sec = .9
    x = .6 * swell(rng, sec, 12) + .5 * groan(rng, sec, 40, 78, curve(sec, (0, 0), (sec * .92, 1), (sec, 0)))
    for i in range(10):
        place(x, clank(rng, .1 + .035 * i, rng.uniform(260, 420))[:n(.2)], sec * .85 * (i / 10) ** .8)
    return fade(x, .003, .02)


@sound("toll.rise", 2, lufs=-16, tell=1.0, caption="[the bell crouches]", jitter=.015, range=110)
def _(rng):
    sec = 1.0
    return fade(.7 * whoosh(rng, sec, 110, 900, .9, .93) + .8 * groan(rng, sec, 36, 92, curve(sec, (0, 0), (sec * .92, 1), (sec, 0))) + .3 * swell(rng, sec), .003, .02)


@sound("toll.order", 2, lufs=-15, tell=1.05, caption="[an order]", jitter=.01, range=140)
def _(rng):
    """The sound in a bell before it is struck. It ends where the word begins."""
    sec = 1.05
    e = curve(sec, (0, 0), (sec * .92, 1), (sec, 0))
    return fade(swell(rng, sec) + .45 * groan(rng, sec, 52, 55, e) + .25 * swell(rng, sec, 24), .003, .02)


@sound("toll.ring", 2, lufs=-12, **HT)
def _(rng):
    x = np.zeros(n(2.0))
    place(x, drum(rng, 40, 1.0, .28, .9, 3.6), 0, 1.4)
    place(x, toll(rng, 1.9, 1.0, 1.1, .8), 0)
    place(x, sweep(rng.standard_normal(n(1.4)), "bp", curve(1.4, (0, 240), (1.4, 800)), .9) * curve(1.4, (0, 1), (1.4, 0)), .03, .6)
    return fade(x, .0003, .2)


@sound("toll.splat", 3, lufs=-17, range=80, jitter=.05)
def _(rng):
    x = np.zeros(n(.9))
    place(x, drum(rng, 70, .4, .1, .8), 0, 1)
    place(x, bell(hz(rng.choice((62, 57, 59, 64))), .85, rng, .35, 1.1, .7), 0, .6)
    return fade(x, .0005)


@sound("toll.bite", 2, lufs=-14, **HT)
def _(rng):
    x = np.zeros(n(.9))
    place(x, whoosh(rng, .1, 200, 1200, 1, .7), 0, .4)
    place(x, clank(rng, 1, 210), .04)
    place(x, drum(rng, 48, .7, .16, .9, 2.8), .04, 1.2)
    place(x, toll(rng, .8, .35), .045)
    return fade(x, .001, .08)


@sound("toll.hurt", 3, lufs=-19, **HT)
def _(rng):
    """Struck on the outside: one clean note at a time, which is more than it ever manages by itself."""
    return fade(bell(hz(FOUR[int(rng.integers(0, 4))] + 12), .6, rng, .25, 1.2, .8), .001, .1)


@sound("toll.topple", 1, lufs=-13, caption="[the Hollow Toll tips]", **HT)
def _(rng):
    x = np.zeros(n(2.4))
    place(x, groan(rng, .8, 90, 38), 0, .7)
    place(x, drum(rng, 34, 1.1, .32, .9, 3), .5, 1.4)
    for i in range(4):
        place(x, toll(rng, .8, .6 - .12 * i, .8), .5 + .3 * i - .02 * i * i)
        place(x, clank(rng, .5 - .1 * i, 230), .5 + .3 * i)
    return fade(x, .001, .2)


@sound("toll.defeat", 1, lufs=-12, caption="[the Hollow Toll cracks, and is quiet]", **HT)
def _(rng):
    """All four at once, then three, two, one. And then, for the first time in a year, nothing."""
    x = np.zeros(n(5.5))
    place(x, drum(rng, 34, 1.2, .34, 1, 3.4), 0, 1.4)
    place(x, scatter(rng, 1.4, 20, .05, (240, 1200), 1.4, .02), .02, .6)
    for i in range(4):
        for q in FOUR[i:]:
            place(x, bell(hz(q + 12), 1.8, rng, .6 + .25 * i, .9, .4), .85 * i, .32 + .06 * i)
    return fade(x, .001, .5)


# ---- music ------------------------------------------------------------------------------------------------------
CH = {k: [midi(x) for x in v.split()] for k, v in {
    "Dm": "D2 A2 D3 F3 A3", "Gm": "G1 G2 D3 G3 Bb3", "Bb": "Bb1 F2 D3 F3 Bb3", "A": "A1 E2 C#3 E3 A3", "F": "F2 C3 F3 A3 C4", "C": "C2 G2 C3 E3 G3", "Em": "E2 B2 E3 G3 B3",
    "D": "D2 A2 D3 F#3 A3", "G": "G1 G2 D3 G3 B3", "All": "D2 A2 D3 E3 B3", "Eb": "Eb2 Bb2 Eb3 G3 Bb3"}.items()}


@sound("bell.new", 1, lufs=-15, jitter=0, range=0, caption="[the new bell, once]")
def _(rng):
    """The rest in the town's call, filled in at last: one E, with a wobble in it that Bettany left there on purpose."""
    t = tt(8.5)
    x = np.zeros(len(t))
    for r, a, d in ((.5, .5, 1.5), (1, 1, 1.2), (1.2, .4, .9), (1.5, .3, .7), (2, .55, .6), (2.67, .25, .4), (3, .2, .35), (4.1, .16, .2)):
        for off in (-.8, .8):
            x += .5 * a * np.exp(-t / (2.1 * d)) * np.sin(TAU * (hz(64) * r + off) * t + rng.uniform(0, TAU))
    x += .25 * filt(rng.standard_normal(len(t)), "bp", 1900, 1.2) * np.exp(-t / .014)
    return fade(pan(x * np.clip(t / .002, 0, 1), 0), .001, 1.5)


@sound("bell.answered", 1, lufs=-21, jitter=0, range=0, caption="[animals answer, near and far]")
def _(rng):
    """After a good long nothing: a fox, a ram, an owl, and the fox again from much nearer."""
    x = np.zeros((2, n(9)))
    for at, who, g, where, dull in ((.6, "emberjack", .3, -.7, 1500), (2.4, "cragram", .3, .7, 1300), (3.9, "hushwing", .45, .2, 2200), (5.6, "emberjack", .9, -.25, 5000)):
        v = SOUNDS[who + ".answer"].make(rng)
        v = v.mean(axis=0) if v.ndim == 2 else v
        place(x, pan(filt(v / (np.abs(v).max() + 1e-9), "lp", dull, .7), where), at, g)
    return fade(x, .001, .6)


def theme(name, bpm, chords, tunes, style):
    """Four beats to a bar, eighths written 1 to 8. tunes: [(first bar, bars, instrument, gain, where, up)]."""
    eighth = 60 / bpm / 2
    bar = 8 * eighth
    length = len(chords) * bar

    class Mix(TownMix):
        pass
    Mix.length = length

    def bed(rng):
        m = Mix(rng)
        for b, c in enumerate(chords):
            notes, at = CH[c], b * bar
            for i in range(8):                               # a clock that nobody has ever let run down
                m.add(pluck(hz(notes[(2, 4, 3, 4)[i % 4]] + (12 if style != "toll" else 0)), .5, rng, .3, .3, .3), at + i * eighth, .15 if i % 2 else .2, .3 if i % 2 else -.3, .2, .001)
            for q in notes[1:4]:
                m.add(strings(hz(q), bar * .98, rng, 1000 if style != "keep" else 1400, .1, .25), at, .085, 0, .4)
            m.add(pluck(hz(notes[0] + 12), .9, rng, .25, .6), at, .24, 0, .15)
            m.add(pluck(hz(notes[0] + 12), .9, rng, .25, .6), at + 4 * eighth, .2, 0, .15)
            if style == "toll":                              # the four bells, all on the beat, where there used to be a rest
                for q in (62, 57, 59, 64):
                    m.add(bell(hz(q - 12), 3.0, rng, 1.3, .7), at, .075, 0, .6, .001)
            elif b % 4 == 0:
                for i, q in enumerate(("D4", "A3", "B3" if style == "keep" else "Bb3", "E4")):
                    m.add(bell(hz(midi(q)), 2.2, rng, .9, .8), at + i * 2 * eighth, .13, (i - 1.5) * .3, .6, .001)
        return m.done(1.1 if style == "toll" else .8, 4400)

    def lead(rng):
        m = Mix(rng)
        players = dict(horn=lambda f, d: brass(f, d * .92, rng, .8), fiddle=lambda f, d: strings(f, d * .92, rng, 2300, .04, .12, 3), pipe=lambda f, d: flute(f, d * .9, rng),
                       bell=lambda f, d: bell(f, d + 1, rng, .9, .8, .2), spinet=lambda f, d: pluck(f, d + .3, rng, .9, .5, .12))
        for first, bars, inst, gain, where, up in tunes:
            for b, line in enumerate(bars):
                pos = 0
                for tok in line.split():
                    q, k = tok.split(":")
                    k = int(k)
                    if q != "-":
                        m.add(players[inst](hz(midi(q) + up), k * eighth), (first + b) * bar + pos * eighth, gain, where, .4, .002)
                    pos += k
                assert pos == 8, line
        return m.done(.9)

    def ride(rng):
        m = Mix(rng)
        for b, c in enumerate(chords):
            at = b * bar
            for i, v in enumerate((1, 0, .6, .35, .9, 0, .6, .5) if b % 4 != 3 else (1, .4, .6, .5, .9, .6, .8, .8)):
                if v:
                    m.add(drum(rng, 84 if i in (0, 4) else 170, .35, .1 if i in (0, 4) else .045, .6, 1.7), at + i * eighth, .42 * v, -.1, .16, .002)
            for i in range(8):
                m.add(shaker(rng), at + i * eighth, .18 if i % 2 else .09, .45, .1, .002)
            for i in (0, 3, 4, 6):
                m.add(pluck(hz(CH[c][0] + 24), .3, rng, .6, .2, .2), at + i * eighth, .17, .3, .15, .002)
        return m.done(.5)

    def fight(rng):
        m = Mix(rng)
        for b, c in enumerate(chords):
            notes, at = CH[c], b * bar
            root = notes[0] + (12 if notes[0] < 38 else 0)
            for i, v in enumerate((1, 0, .5, .5, .9, 0, .6, .6) if b % 4 != 3 else (1, .5, .7, .6, 1, .7, .8, 1)):
                if v:
                    m.add(drum(rng, 48 if i in (0, 4) else 76, .9, .22, .5, 2.4), at + i * eighth, .6 * v, -.25 if i % 2 else .2, .35, .002)
            for i in range(16):
                q = root + (12 if i % 4 else 0) + ((1 if style == "toll" else 7) if i in (7, 15) else 0)
                m.add(strings(hz(q), eighth / 2 * .7, rng, 3000, .01, .05, 3), at + i * eighth / 2, .25 if i % 4 == 0 else .15, 0, .2, .002)
            for i, up in ((0, 0), (0, 7), (4, 0)) if b % 2 == 0 else ((0, 0), (3, 0), (4, 7), (6, 0), (7, 0)):
                m.add(brass(hz(root + up), eighth * (1.8 if i in (0, 4) else .7), rng, 1.2), at + i * eighth, .11, -.3 if up else .3, .35)
            if b % 2 == 0:
                m.add(bell(hz(root + 24), 1.4, rng, .4, 1.3, .8), at + 4 * eighth, .13, .4, .5)
        return m.done(.7, 4200)

    layers = dict(bed=bed, lead=lead, ride=ride, fight=fight)
    parts = tuple(f"{name}.{k}" for k in layers)
    return SimpleNamespace(PARTS=parts, LENGTH=length, render=lambda part, rng: level(layers[part.split(".")[1]](rng), music.LOUDNESS[part.split(".")[1]]),
                           MANIFEST={name: {"layers": {p.split(".")[1]: f"music/{p}.ogg" for p in parts}, "seconds": length, "beatsPerMinute": bpm, "beatsPerBar": 4}})


# A march for people who are not marching anywhere.
MARCH = ["D4:2 D4:1 E4:1 F4:2 A4:2", "G4:2 F4:2 E4:4", "F4:2 F4:1 G4:1 A4:2 C5:2", "Bb4:2 A4:2 G4:4", "A4:3 G4:1 F4:2 E4:2", "D4:2 F4:2 E4:2 D4:2", "G4:2 F4:2 E4:2 C#4:2", "D4:6 -:2"]
ANSWER = ["A4:4 C5:2 A4:2", "G4:4 E4:4", "F4:4 A4:2 F4:2", "E4:8", "D4:4 F4:2 G4:2", "A4:4 Bb4:4", "A4:2 G4:2 F4:2 E4:2", "C#4:4 E4:4"]
M_CH, N_CH = "Dm C F Gm F Bb A Dm".split(), "F C Dm A Bb Gm A A".split()
KEEP = theme("copperhold", 104, M_CH + M_CH + N_CH + M_CH, [(8, MARCH, "horn", .13, -.2, -12), (8, MARCH, "pipe", .15, .2, 12), (16, ANSWER, "fiddle", .2, .1, 0), (16, ANSWER, "bell", .1, -.3, 12), (24, MARCH, "fiddle", .2, .15, 0), (24, MARCH, "horn", .12, -.25, -12)], "keep")

# The same march at the pace of a man who has a list. A spinet, because he would have one.
COURT = ["D5:1 A4:1 F4:1 A4:1 D5:2 C#5:2", "Bb4:1 A4:1 G4:1 A4:1 Bb4:2 G4:2", "A4:1 G4:1 F4:1 E4:1 F4:2 A4:2", "E4:2 A4:2 C#5:4", "D5:1 C5:1 Bb4:1 A4:1 Bb4:2 D5:2", "C5:1 Bb4:1 A4:1 G4:1 A4:2 C5:2", "Bb4:1 A4:1 G4:1 F4:1 E4:2 C#4:2", "D4:6 -:2"]
C_CH = "Dm Gm F A Bb F A Dm".split()
VANE = theme("castellan_vane", 126, C_CH + C_CH + N_CH + C_CH, [(0, COURT, "spinet", .2, .15, 0), (8, COURT, "fiddle", .19, .1, 0), (8, COURT, "spinet", .16, -.2, 12), (16, ANSWER, "horn", .14, -.2, 0), (16, ANSWER, "fiddle", .16, .2, 12), (24, COURT, "fiddle", .2, .1, 0), (24, COURT, "horn", .1, -.3, -12)], "vane")

# The town's own tune, held down and told to stay there.
HELD = ["A3:6 D4:2", "F4:6 E4:2", "Bb3:8", "A3:8", "D4:4 E4:4", "F4:6 D4:2", "Eb4:8", "D4:8"]
CRY = ["F4:4 E4:4", "D4:4 Bb3:4", "A4:4 G4:4", "E4:8", "Bb4:4 A4:4", "G4:4 F4:4", "E4:4 Eb4:4", "D4:4 C#4:4"]
T_CH, U_CH = "All Dm Eb Dm All Bb Eb Dm".split(), "Bb Gm F A Gm Bb Eb A".split()
TOLL = theme("hollow_toll", 112, T_CH + T_CH + U_CH + T_CH, [(8, HELD, "horn", .16, -.2, -12), (8, HELD, "fiddle", .16, .2, 0), (16, CRY, "fiddle", .2, .1, 0), (16, CRY, "pipe", .15, -.2, 12), (24, HELD, "horn", .16, -.2, -12), (24, HELD, "bell", .16, .2, 12), (24, HELD, "fiddle", .15, 0, 12)], "toll")
THEMES = KEEP, VANE, TOLL
