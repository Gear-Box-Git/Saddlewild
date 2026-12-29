"""Things to read or look at in the Rustlands: what Odile left behind her, and the ledger of a shift that never ended."""
from boxkit import Model

RED = dict(red="#b8322c", red_dark="#86211f", red_light="#d8564a")


def red_note():
    """A folded page tied with red rope, propped on a stone, with a red glove beside it."""
    m = Model("prop.red_note", palette=dict(RED, page="#f3e8cb", page_dark="#d8c69c", stone="#8c8f94", ink="#6b5a48"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-5, 0, 0, 10, 4, 6, "stone")
    b(-6, 0, -3.4, 12, 10, 2.2, "page")
    b(-6.4, 9, -3.9, 12.8, 1.4, 3.2, "page_dark")
    for i, w in enumerate((8, 6.6, 7.6)):
        b(-4, 7.4 - i * 1.5, -3.7, w, .6, .5, "ink")
    b(-6.7, 3, -4.2, 13.4, 1.3, 3.8, "red")
    b(-.7, -.3, -4.1, 1.4, 10.9, 3.6, "red_dark")
    b(-1.9, 2.3, -5.2, 3.8, 2.6, 1.6, "red_light")
    b(1.4, .1, -6.6, 1.2, 2.6, 1.6, "red")
    # the glove, for the left hand
    b(9, 0, -4, 5, 1.6, 6, "red")
    b(8.6, .05, 1.6, 5.8, 2, 2.6, "red_light")
    for i in range(4):
        b(9 + i * 1.3, .1, -7.4 + (i in (0, 3)) * .9, 1.05, 1.3, 3.6, "red")
    b(13.8, .1, -2.8, 2.6, 1.3, 1.5, "red_dark")
    return m


def tied_rope():
    """The clapper's rope brought down to a post and made fast in a ringer's hitch, with the end left hanging."""
    m = Model("prop.tied_rope", palette=dict(RED, wood="#7d5530", wood_dark="#5b3b22", copper="#4fa58c"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-2.5, .1, -2.5, 5, 26, 5, "wood")
    b(-3.4, 0, -3.4, 6.8, 3, 6.8, "wood_dark")
    b(-3.1, 25, -3.1, 6.2, 2.4, 6.2, "copper")
    for y in (13, 15.3, 17.6):
        b(-3.3, y, -3.3, 6.6, 1.8, 6.6, "red")
    b(-1.1, 11.8, -4.4, 2.2, 9, 1.4, "red_dark")
    b(-2.8, 14.6, -5.4, 5.6, 3.4, 1.4, "red_light")
    b(1.8, 4, -4.5, 1.5, 11, 1.5, "red")
    b(1.4, 2.2, -4.8, 2.3, 2.2, 2.1, "red_light")
    for i in range(3):                       # the coil at the foot of it
        b(-6.2 + i * .5, i * 1.3, -10.6 + i * .5, 8 - i, 1.25, 1.65, "red" if i % 2 else "red_dark")
        b(-6.2 + i * .5, i * 1.3, -5.6 - i * .5, 8 - i, 1.25, 1.65, "red" if i % 2 else "red_dark")
        b(-6.25 + i * .5, i * 1.3 + .05, -9.42, 1.6, 1.15, 4.33, "red")
        b(.3 - i * .5, i * 1.3 + .05, -9.42, 1.6, 1.15, 4.33, "red")
    return m


def shift_ledger():
    """A book as big as a door, open on its stand."""
    m = Model("prop.shift_ledger", palette=dict(page="#efe3c4", page_dark="#cdb98c", cover="#86422a", ink="#5f4a3a", brass="#d9a441"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-13, 0, -9, 26, 1.2, 18, "cover")
    b(-1.2, .4, -9.3, 2.4, 1.6, 18.6, "brass")
    for s in (0, 1):
        x = .5 if s else -12.5
        b(x, 1.2, -8.4, 12, 1.4, 16.8, "page_dark")
        b(x + .3, 2.6, -8.1, 11.4, .5, 16.2, "page")
        for i in range(7):
            b(x + 1.4, 3, -6.4 + i * 2, 5.4, .3, .7, "ink")
            for j in range(3):
                b(x + 7.6 + j * 1.2, 3, -6.5 + i * 2, .6, .3, .9, "ink")
    b(-12.8, 1.1, 7.6, 2.6, 2.1, 1.6, "brass")
    b(10.2, 1.1, 7.6, 2.6, 2.1, 1.6, "brass")
    return m


ALL = [red_note, tied_rope, shift_ledger]
