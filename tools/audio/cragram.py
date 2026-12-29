"""The Cragram: a deep-chested ram. Its bleats sit an octave under the Emberjack's calls, on the same notes (D, F#, A), and shake as sheep do."""
from catalog import sound
from dsp import *
from instruments import *
from sfx import make_step, noise, surface

CR = dict(jitter=.03, range=60)


def bleat(rng, sec, a, top, b, shake=.55, rate=11.0, open_=1.0, breath=.1):
    """The mouth opens at once and stays open while the note trembles."""
    f = curve(sec, (0, a), (sec * .18, top), (sec * .7, top * .985), (sec, b))
    m = curve(sec, (0, .55), (sec * .15, open_), (sec * .8, open_), (sec, .7))
    e = curve(sec, (0, 0), (min(.03, sec * .2), 1), (sec * .7, .8), (sec, 0))
    return fade(throat(sec, f, [(820 * m, 200, 1), (1750 * m, 300, .8), (2900, 500, .3)], rng, e, breath, shake, rate, .8, .012), .002, .03)


def snort(rng, sec=.2, fc=1000, g=1.0):
    flap = .55 + .45 * np.sin(np.linspace(0, TAU * 32 * sec, n(sec)))
    return g * fade(filt(rng.standard_normal(n(sec)), "bp", fc, .8) * flap * curve(sec, (0, 0), (sec * .12, 1), (sec, 0)))


@sound("cragram.idle", 4, lufs=-26, caption="[Cragram grumbles]", **CR)
def _(rng):
    """Mouth shut: a low hum with a shake in it, then a breath through the nose."""
    sec = rng.uniform(.45, .6)
    x = np.zeros(n(sec + .32))
    f = curve(sec, (0, hz(54)), (sec * .4, hz(57) * rng.uniform(.97, 1.03)), (sec, hz(52)))
    place(x, throat(sec, f, [(520, 160, 1), (1250, 260, .3)], rng, np.hanning(n(sec)) ** .7, .1, .6, rng.uniform(10, 13), 1.2), 0)
    place(x, snort(rng, .2, 900, .3), sec + .03)
    return fade(x)


@sound("cragram.happy", 3, lufs=-20, caption="[Cragram bleats happily]", **CR)
def _(rng):
    x = np.zeros(n(.95))
    place(x, bleat(rng, .2, hz(66), hz(69), hz(68), .4, 13), 0, .75)
    place(x, bleat(rng, .55, hz(69), hz(74) * rng.uniform(.99, 1.01), hz(71), .6, 12, 1.1), .27)
    return fade(x)


@sound("cragram.answer", 2, lufs=-17, caption="[Cragram answers]", jitter=.01, range=120)
def _(rng):
    """Reply to player.whistle: A, then a long D that carries over a valley."""
    x = np.zeros(n(1.25))
    place(x, bleat(rng, .24, hz(66), hz(69), hz(69), .3, 12), 0, .8)
    place(x, bleat(rng, .85, hz(69), hz(74), hz(72), .6, 10.5, 1.15), .3)
    return fade(x)


@sound("cragram.charge", 2, lufs=-15, caption="[Cragram snorts]", **CR)
def _(rng):
    """Two scrapes of a hoof and a hard breath: what a ram does before it goes."""
    x = np.zeros(n(.62))
    for at in 0, .15:
        place(x, filt(noise(rng, .1), "bp", rng.uniform(1300, 1900), .8) * np.hanning(n(.1)), at, .5)
    place(x, snort(rng, .3, 1200, 1.3), .08)
    f = curve(.42, (0, 120), (.14, 175), (.42, 105))
    place(x, throat(.42, f, [(560, 180, 1), (1250, 280, .6)], rng, curve(.42, (0, 0), (.05, 1), (.42, 0)), .2, .5, 42), .1, .8)
    return fade(x)


@sound("cragram.tired", 2, lufs=-22, caption="[Cragram strains]", **CR)
def _(rng):
    x = np.zeros(n(1.2))
    for i in range(3):
        place(x, snort(rng, .16, 1300 - 150 * i, .8), .26 * i)
    place(x, bleat(rng, .42, hz(69), hz(68), hz(62), .7, 14, .8), .76, .7)
    return fade(x)


@sound("cragram.hurt", 3, lufs=-18, caption="[Cragram hurt]", **CR)
def _(rng):
    return bleat(rng, rng.uniform(.26, .34), hz(76) * rng.uniform(.97, 1.03), hz(74), hz(64), .5, 17, 1.1, .2)


@sound("cragram.retreat", 1, lufs=-18, caption="[Cragram retreats]", **CR)
def _(rng):
    x = np.zeros(n(1.8))
    for i, (a, b) in enumerate(((74, 69), (71, 66), (69, 62))):
        d = .34 + .1 * i
        place(x, bleat(rng, d, hz(a), hz(a), hz(b), .6, 11, .9, .14), .42 * i + .03 * i * i, 1 - .15 * i)
    return fade(x)


for _k, _q in (("grass", 0), ("stone", 1), ("wood", 1), ("water", 2)):
    make_step("cragram", _k, -30 + _q, .9, False)


@sound("cragram.cling", 3, lufs=-24, range=40)
def _(rng):
    """Hooves bite into rock and a few chips fall."""
    x = np.zeros(n(.5))
    for i in range(2):
        place(x, surface(rng, "stone", .8), .055 * i, 1)
    for i in range(5):
        place(x, cube(rng, rng.uniform(900, 2400), .05, .009), .08 + rng.uniform(0, .3), rng.uniform(.1, .25))
    return fade(x, .0005, .05)


@sound("cragram.slide", 1, bus="Sfx", lufs=-26, range=40, loop=True, caption="[Hooves slipping]")
def _(rng):
    """Four hooves scraping down a cliff. Built in a ring, so it has no seam."""
    sec = 2.0
    size = n(sec)
    spec = np.fft.rfft(rng.standard_normal(size))
    fr = np.fft.rfftfreq(size, 1 / SR)
    x = np.fft.irfft(spec * (np.exp(-((fr - 1500) / 700) ** 2) + .5 * np.exp(-((fr - 420) / 200) ** 2)), size)
    t = np.arange(size) / size
    x *= .6 + .25 * np.sin(TAU * 17 * t) + .15 * np.sin(TAU * 26 * t + 1)
    return x / np.abs(x).max()


@sound("skill.headbutt", 1, lufs=-16, range=70, caption="[Cragram charges]")
def _(rng):
    """The rush: a short heavy gust with hooves drumming under it."""
    x = np.zeros(n(.7))
    place(x, whoosh(rng, .6, 160, 900, .8, .35), 0, 1)
    for i in range(5):
        place(x, drum(rng, 75, .2, .05, .4), .02 + .085 * i, .6 - .06 * i)
    return fade(x, .004, .12)


@sound("skill.headbutt.hit", 2, lufs=-12, range=80, caption="[Headbutt]")
def _(rng):
    """Horn on whatever was in the way: one dry crack, then the weight behind it."""
    x = np.zeros(n(1.0))
    place(x, cube(rng, 330 * rng.uniform(.96, 1.04), .22, .05), 0, 1.5)
    place(x, cube(rng, 760, .1, .018), 0, .9)
    place(x, drum(rng, 46, .8, .2, 1.0, 4), 0, 1.5)
    for i in range(7):
        place(x, cube(rng, rng.uniform(300, 1300), .1, .02), .05 + rng.uniform(0, .45), rng.uniform(.1, .3))
    return fade(x, .0003, .15)
