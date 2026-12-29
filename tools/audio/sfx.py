"""Hits, skills, steps, fire, wind, water and interface sounds. Each function gets a seeded generator and returns samples."""
from catalog import sound
from dsp import *
from instruments import *


def noise(rng, sec): return rng.standard_normal(n(sec))


# ---- weapons and hits -------------------------------------------------------------------------------------------

@sound("swing.mace", 3, lufs=-25, jitter=.06, range=25)
def _(rng):
    x = whoosh(rng, 0.34, 220, 1100, 1.3, 0.55) + 0.35 * whoosh(rng, 0.34, 700, 3200, 2, 0.6)
    return fade(x)


@sound("hit.flesh", 4, lufs=-18, jitter=.06)
def _(rng):
    x = np.zeros(n(0.38))
    place(x, drum(rng, rng.uniform(78, 92), 0.3, 0.075, 0.5, 2.6), 0, 1.0)
    place(x, filt(noise(rng, .09), "bp", 900, .8) * decay(.09, .02), 0, 0.5)
    place(x, cube(rng, rng.uniform(480, 640)), 0.001, 0.7)
    place(x, scatter(rng, 0.34, 4, 0.03), 0, 0.28)
    return fade(x, .0003)


@sound("hit.heavy", 3, lufs=-14, jitter=.05, range=60)
def _(rng):
    x = np.zeros(n(0.75))
    place(x, drum(rng, rng.uniform(48, 56), 0.7, 0.17, 0.7, 3.4), 0, 1.2)
    place(x, filt(noise(rng, .25), "lp", 1400) * decay(.25, .045), 0, 0.5)
    for i in range(3):
        place(x, cube(rng, rng.uniform(300, 520), .12, .03), 0.002 + 0.006 * i, 0.7)
    place(x, scatter(rng, 0.7, 9, 0.05), 0, 0.32)
    return fade(x, .0003)


@sound("hit.block", 3, lufs=-17, jitter=.05)
def _(rng):
    """Shield: a struck plate, stiff and short, with wood behind it."""
    sec = 0.55
    t = tt(sec)
    f = rng.uniform(395, 425)
    x = sum(a * np.sin(TAU * f * r * t + rng.uniform(0, 6)) * np.exp(-t / d) for r, a, d in
            ((1, .8, .09), (1.71, .7, .12), (2.63, .6, .08), (3.94, .45, .06), (5.32, .35, .045), (7.7, .2, .03)))
    x += 0.8 * filt(noise(rng, sec), "hp", 2500) * np.exp(-t / .004)
    place(x, drum(rng, 110, .2, .05, .2), 0, 0.9)
    return fade(x, .0003, .1)


@sound("hit.defeat", 4, lufs=-17, jitter=.05, range=50)
def _(rng):
    """The creature bursts into cubes, which patter down."""
    x = np.zeros(n(1.05))
    place(x, whoosh(rng, .22, 300, 2400, .8, .15), 0, 0.7)
    place(x, drum(rng, 95, .35, .08, .3, 3), 0, 0.8)
    place(x, tone(.2, 330, 780, .09) * decay(.2, .06, .004), 0.01, 0.30)
    place(x, scatter(rng, 1.0, 20, .05, (500, 2100), 1.3), 0, 0.5)
    return fade(x)


# ---- Warden and charge ------------------------------------------------------------------------------------------

@sound("skill.brace", 1, lufs=-19)
def _(rng):
    x = np.zeros(n(.6))
    place(x, whoosh(rng, .16, 200, 900, 1.2, .7), 0, .5)
    place(x, drum(rng, 85, .3, .08, .5), .12, 1)
    place(x, bell(hz(62), .48, rng, .22, .7, .6), .12, .45)
    return fade(x)


@sound("skill.whirl", 1, lufs=-19)
def _(rng):
    x = np.zeros(n(.95))
    for i in range(3):
        place(x, whoosh(rng, .34, 200 + 60 * i, 1300 + 350 * i, 1.4, .5), .24 * i, .7 + .15 * i)
    return fade(x)


@sound("skill.quake", 1, lufs=-13, range=80, caption="[ground cracks]")
def _(rng):
    x = np.zeros(n(1.5))
    place(x, drum(rng, 38, 1.3, .33, .9, 4), 0, 1.5)
    rumble = filt(noise(rng, 1.4), "lp", 190) * decay(1.4, .33, .01)
    place(x, rumble, 0.01, 1.6)
    for i in range(5):                      # the crack runs outward
        place(x, filt(noise(rng, .12), "bp", 1500 - 200 * i, .9) * decay(.12, .018), .05 + .055 * i, .8 - .12 * i)
    place(x, scatter(rng, 1.3, 22, .1, (220, 900), 1.4, .022), 0, .5)
    return fade(x, .0003, .2)


@sound("skill.rally", 1, lufs=-17, range=60, caption="[rallying call]")
def _(rng):
    x = np.zeros(n(1.9))
    for at, m, g in ((0, 50, .8), (.13, 57, .8), (.26, 62, 1)):
        place(x, brass(hz(m), .9 - at, rng, 1.1), at, g * .35)
    for at, m in ((.26, 74), (.40, 78), (.54, 81)):
        place(x, bell(hz(m), 1.3, rng, .6), at, .4)
    return fade(x, .002, .3)


@sound("skill.charge", 1, lufs=-16, range=70, caption="[Emberjack charges]")
def _(rng):
    """Flame catches, then roars away. The animal's own bark is emberjack.charge."""
    sec = 1.1
    x = whoosh(rng, sec, 180, 1500, .7, .28) * 1.1
    crackle = (rng.random(n(sec)) < .0012) * rng.uniform(.3, 1, n(sec))
    x += 2.8 * filt(crackle, "bp", 2600, 1.5) * curve(sec, (0, .3), (.3, 1), (sec, .1))
    place(x, tone(.5, 70, 150, .2) * np.hanning(n(.5)), .05, .7)
    return fade(x, .004, .2)


@sound("skill.charge.hit", 2, lufs=-12, range=80)
def _(rng):
    x = np.zeros(n(1.1))
    place(x, drum(rng, 50, .9, .22, .9, 4), 0, 1.4)
    place(x, whoosh(rng, .5, 250, 2200, .7, .12), 0, .8)
    for i in range(4):
        place(x, cube(rng, rng.uniform(260, 600), .14, .035), .004 * i, .8)
    place(x, scatter(rng, 1.0, 18, .06, (380, 1700), 1.5), 0, .5)
    return fade(x, .0003, .15)


# ---- the hero ---------------------------------------------------------------------------------------------------

def grunt(rng, sec, a, b, amp=None):
    f = curve(sec, (0, a), (sec * .25, a * 1.08), (sec, b))
    return fade(throat(sec, f, [(650, 160, 1), (1250, 220, .6), (2600, 350, .25)], rng, curve(sec, (0, 0), (.03, 1), (sec, 0)), .22, .15), .003, .03)


@sound("player.jump", 2, lufs=-27, jitter=.06, range=20)
def _(rng):
    x = whoosh(rng, .2, 300, 900, 1, .3) * .7
    place(x, filt(noise(rng, .06), "bp", 700, .8) * decay(.06, .015), 0, .6)
    return fade(x)


@sound("player.land", 2, lufs=-22, jitter=.06, range=25)
def _(rng):
    x = drum(rng, rng.uniform(80, 96), .26, .05, .25, 1.9)
    place(x, filt(noise(rng, .14), "bp", 1100, .7) * decay(.14, .03), 0, .35)
    return fade(x)


@sound("player.dodge", 2, lufs=-23, jitter=.05, range=25)
def _(rng):
    return fade(whoosh(rng, .28, 350, 2400, 1.1, .3))


@sound("player.hurt", 3, lufs=-18, range=30, caption="[hero hurt]")
def _(rng):
    x = np.zeros(n(.34))
    place(x, grunt(rng, .24, rng.uniform(205, 240), 150), .01, .8)
    place(x, drum(rng, 100, .25, .05, .5), 0, .8)
    return fade(x)


@sound("player.defeat", 1, "Ui", lufs=-18, jitter=0, range=0, caption="[hero falls]")
def _(rng):
    """Three bell strokes going down; the fourth never comes."""
    x = np.zeros((2, n(3.4)))
    for i, m in enumerate((62, 57, 53)):
        place(x, pan(bell(hz(m), 2.4, rng, 1.0, .7), (i - 1) * .3), .34 * i, .7)
    return fade(x, .002, .6)


@sound("player.whistle", 2, lufs=-19, jitter=.01, range=90, caption="[whistle]")
def _(rng):
    """Rises from D to A, in the key of the score, dips and rises again. The Emberjack answers A to D."""
    sec = .72
    late = rng.uniform(-.03, .03)
    f = curve(sec, (0, hz(86)), (.10 + late, hz(88)), (.22 + late, hz(93)), (.36, hz(93)), (.46 + late, hz(90)), (sec, hz(93) * 1.02))
    f *= 1 + .006 * np.sin(TAU * 6 * tt(sec))
    e = curve(sec, (0, 0), (.03, 1), (.30, .9), (.38, .35), (.46, 1), (.62, .8), (sec, 0))
    x = np.sin(phase(f)) + .08 * np.sin(2 * phase(f))
    return fade((x + .5 * sweep(noise(rng, sec), "bp", f, 9)) * e)


@sound("player.potion", 1, lufs=-22, range=15, caption="[drinks]")
def _(rng):
    x = np.zeros(n(1.0))
    place(x, cube(rng, 950, .1, .02), 0, .7)
    for i in range(3):
        f = 260 + 35 * i
        place(x, tone(.11, f, f * 1.9, .07) * np.hanning(n(.11)), .13 + .15 * i, .8)
    for i, m in enumerate((74, 78, 81)):
        place(x, bell(hz(m + 12), .45, rng, .2, .6, .1), .56 + .05 * i, .28)
    return fade(x, .001, .1)


# ---- footsteps: one file per foot contact -----------------------------------------------------------------------

def surface(rng, kind, weight):
    """What the ground adds. weight 0..1 sets how much body the step has."""
    if kind == "grass":
        x = np.zeros(n(.17))
        place(x, filt(noise(rng, .15), "bp", rng.uniform(2300, 3400), .7) * curve(.15, (0, 0), (.02, 1), (.05, .4), (.075, .6), (.15, 0)), 0, .34)
        place(x, tone(.12, 150 - 45 * weight, 75 - 20 * weight, .02) * decay(.12, .028), 0, .5 + .6 * weight)
    elif kind == "stone":
        x = np.zeros(n(.15))
        place(x, filt(noise(rng, .05), "bp", rng.uniform(1700, 2300), 1) * decay(.05, .007), 0, .9)
        place(x, tone(.1, 230 - 60 * weight, 120, .012) * decay(.1, .018), 0, .5 + .4 * weight)
        place(x, filt(noise(rng, .08), "hp", 4000) * decay(.08, .02), .012, .07)
    elif kind == "wood":
        x = np.zeros(n(.22))
        f = rng.uniform(170, 200) - 45 * weight
        for r, a, d in ((1, 1, .045), (2.3, .5, .025), (3.9, .25, .014)):
            place(x, tone(.2, f * r) * decay(.2, d), 0, a * (.6 + .3 * weight))
        place(x, filt(noise(rng, .04), "bp", 1500, .8) * decay(.04, .006), 0, .5)
    else:
        x = splash(rng, .34, .6 + .5 * weight)
    return x


def make_step(who, kind, lufs, weight, claws):
    @sound(f"step.{who}.{kind}", 5, lufs=lufs, jitter=.07, range=22 if who == "hero" else 40)
    def _(rng):
        x = surface(rng, kind, weight)
        if claws and kind in ("stone", "wood"):         # fox claws tick just after the pad lands
            for i in range(3):
                place(x, cube(rng, rng.uniform(2300, 3300), .03, .004), .006 + .007 * i, .28)
        return fade(x, .0005, .02)


for _k, _q in (("grass", 0), ("stone", 1), ("wood", 1), ("water", 2)):
    make_step("hero", _k, -33 + _q, .25, False)
    make_step("emberjack", _k, -30 + _q, .75, True)


@sound("mount.up", 1, lufs=-22, range=25)
def _(rng):
    x = np.zeros(n(.5))
    place(x, whoosh(rng, .2, 250, 900, 1, .5), 0, .4)
    place(x, surface(rng, "grass", .9), .16, .9)
    creak = throat(.2, curve(.2, (0, 95), (.2, 140)), [(700, 200, 1), (1500, 250, .6)], rng, np.hanning(n(.2)), .1, .5, 45)
    place(x, creak, .2, .22)                 # saddle leather
    for i in range(2):
        place(x, cube(rng, 2900 + 500 * i, .08, .02), .2 + .06 * i, .16)     # buckle
    return fade(x)


@sound("mount.leap_off", 1, lufs=-20, range=30)
def _(rng):
    x = np.zeros(n(.6))
    place(x, surface(rng, "grass", .8), 0, .7)
    place(x, whoosh(rng, .55, 260, 1900, 1.1, .45), .02, .9)
    return fade(x)


@sound("mount.leap_hit", 2, lufs=-13, range=70)
def _(rng):
    x = np.zeros(n(.95))
    place(x, drum(rng, 45, .85, .2, .8, 4), 0, 1.4)
    place(x, filt(noise(rng, .3), "bp", 700, .6) * decay(.3, .05), 0, .8)
    place(x, bell(hz(50), .8, rng, .25, .8, .5), 0, .35)
    place(x, scatter(rng, .9, 13, .06, (300, 1300), 1.5), 0, .45)
    return fade(x, .0003, .15)


# ---- interface: small bells and cubes, all in D so they sit inside the score -------------------------------------

def chime(rng, notes, gap, sec, tau=.35, g=1.0):
    x = np.zeros((2, n(sec)))
    for i, m in enumerate(notes):
        at = i * gap
        place(x, pan(bell(hz(m), sec - at, rng, tau, .7, .15), .35 * np.sin(i * 2.1)), at, g)
    return fade(x, .001, min(.3, sec / 4))


UI = dict(bus="Ui", jitter=0, range=0)


@sound("ui.move", 2, lufs=-33, **UI)
def _(rng): return pan(cube(rng, 1180, .06, .008), 0)


@sound("ui.accept", 1, lufs=-26, **UI)
def _(rng): return chime(rng, (81, 86), .055, .4, .14) + pan(np.pad(cube(rng, 780, .06), (0, n(.4) - n(.06))), 0)


@sound("ui.back", 1, lufs=-28, **UI)
def _(rng): return chime(rng, (81, 74), .055, .36, .11)


@sound("ui.xp", 2, lufs=-31, **{**UI, "jitter": .02})
def _(rng): return chime(rng, (93,), 0, .28, .10)


@sound("ui.level_up", 1, lufs=-15, caption="[level up]", **UI)
def _(rng):
    """The four-bell call, whole: gaining a level is the one time all four ring."""
    x = chime(rng, (74, 69, 71), .19, 3.2, .8)
    x += np.pad(chime(rng, (81, 86, 90), .03, 2.6, 1.1), ((0, 0), (n(3.2) - n(2.6), 0)))
    for i, m in enumerate((50, 57, 62, 66)):
        place(x, strings(hz(m), 1.5, rng, 2400, .2, .9), .6, .16)
    return fade(x, .001, .4)


@sound("ui.meter_low", 1, lufs=-22, caption="[mount tiring]", **UI)
def _(rng):
    x = np.zeros((2, n(.7)))
    for i in range(2):
        for m in (69, 70):                  # a rub of a semitone: urgent without being loud
            place(x, pan(pluck(hz(m), .3, rng, .6, .12), 0), .22 * i, .5)
    return fade(x, .001, .1)


@sound("ui.skill_ready", 1, lufs=-31, **UI)
def _(rng): return chime(rng, (86, 93), .04, .35, .12)


@sound("ui.loot", 2, lufs=-23, **UI)
def _(rng):
    x = chime(rng, (78, 81, 88), .05, .7, .2, .6)
    place(x, pan(scatter(rng, .3, 6, 0, (700, 1800)), 0), 0, .4)
    return x


@sound("ui.quest", 1, lufs=-18, caption="[quest updated]", **UI)
def _(rng):
    x = chime(rng, (62, 69, 74), .16, 2.2, .8)
    for m in (62, 69):
        place(x, strings(hz(m), 1.0, rng, 1800, .3, .8), .1, .16)
    return fade(x, .001, .3)


# ---- loops ------------------------------------------------------------------------------------------------------

def ticks(sec, rng, rate, fc, q):
    """Sparse clicks through a resonance, wrapped so the loop has no seam."""
    x = (rng.random(n(sec)) < rate / SR) * rng.uniform(.15, 1, n(sec)) ** 2
    return filt(x, "bp", fc, q, circular=True)


@sound("fire.trail", 1, lufs=-25, jitter=.05, range=30, loop=True, caption="[fire crackles]")
def _(rng):
    sec = 5.0
    body = filt(filt(loop_noise(sec, rng, -4)[0], "bp", 260, .6, True), "hp", 70, circular=True)
    x = body * loop_wander(sec, rng, 40, .5, 1)
    x /= x.std()
    for rate, fc in ((38, 1900), (22, 3600), (9, 950)):
        c = ticks(sec, rng, rate, fc, 2.2)
        x += 3 * np.tanh(c / (c.std() * 5))      # rounded, so no single spark pokes out of the mix
    return x


@sound("wind.ride", 1, "Ambience", lufs=-24, jitter=0, range=0, loop=True)
def _(rng):
    """Air past the ears. The game raises volume and pitch with speed."""
    sec = 6.0
    a = filt(filt(loop_noise(sec, rng, -3, 2), "bp", 480, .7, True), "hp", 120, circular=True)
    b = filt(loop_noise(sec, rng, -2, 2), "bp", 1500, 1.1, True)
    return a / a.std() * loop_wander(sec, rng, 14, .55, 1) + .3 * b / b.std() * loop_wander(sec, rng, 22, .1, 1)


def bird(rng, kind):
    """Invented birds: a falling trill, a two-note call, a chatter."""
    if kind == 0:
        k, d = rng.integers(5, 9), .07
        x = np.zeros(n(k * d + .1))
        for i in range(k):
            f = 4300 - 210 * i
            place(x, tone(.05, f * 1.12, f * .9, .02) * np.hanning(n(.05)), i * d, 1 - .07 * i)
        return x
    if kind == 1:
        x = np.zeros(n(.62))
        for at, f, d in ((0, 3100, .2), (.27, 2480, .32)):
            place(x, np.sin(phase(f * (1 + .012 * np.sin(TAU * 22 * tt(d))))) * np.hanning(n(d)), at)
        return x
    x = np.zeros(n(.6))
    for i in range(rng.integers(3, 6)):
        f = rng.uniform(3400, 5200)
        place(x, tone(.06, f, f * rng.uniform(.8, 1.3), .03) * np.hanning(n(.06)), .1 * i, rng.uniform(.5, 1))
    return x


@sound("amb.meadow", 1, "Ambience", lufs=-31, jitter=0, range=0, loop=True)
def _(rng):
    sec = 32.0
    wind = filt(loop_noise(sec, rng, -3.5, 2), "bp", 380, .5, True)
    grass = filt(loop_noise(sec, rng, 0, 2), "bp", 3800, .8, True)
    gust = loop_wander(sec, rng, 9)
    x = wind / wind.std() * (.35 + .5 * gust) + grass / grass.std() * (.05 + .13 * gust ** 2)
    t = tt(sec)
    for p, f, rate in ((-.6, 4700, 17), (.5, 5150, 21)):                    # crickets, in whole cycles of the loop
        chirp = np.clip(np.sin(TAU * rate * t), 0, 1) ** 2 * np.clip(np.sin(TAU * t * (round(sec * .7) / sec)), 0, 1) ** .5
        x += pan(np.sin(TAU * f * t) * chirp, p) * .10
    far = room(1.2, rng, .3, 4000)
    birds = np.zeros((2, n(sec)))
    for i in range(13):
        at = (i + rng.uniform(.1, .8)) * sec / 13
        place(birds, pan(bird(rng, rng.integers(0, 3)), rng.uniform(-.9, .9)), at, rng.uniform(.2, .8), wrap=True)
    return x + .35 * birds + .5 * convolve(birds, far, True)


@sound("amb.river", 1, "Ambience", lufs=-25, jitter=0, range=45, loop=True, caption="[river]")
def _(rng):
    sec = 10.0
    x = filt(filt(loop_noise(sec, rng, -3)[0], "bp", 700, .5, True), "hp", 150, circular=True)
    x = x / x.std() * loop_wander(sec, rng, 30, .6, 1)
    for _i in range(330):                   # the babble is bubbles, each a short rising sine
        f, d = np.exp(rng.uniform(np.log(350), np.log(1900))), rng.uniform(.02, .08)
        place(x, tone(d, f, f * rng.uniform(1.2, 1.8), d) * np.hanning(n(d)), rng.uniform(0, sec), rng.uniform(.2, 1.3), wrap=True)
    return x
