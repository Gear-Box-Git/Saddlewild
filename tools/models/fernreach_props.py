"""Things people have left about in Fernreach."""
from boxkit import Model


def red_book():
    """Odile's ringing book, shut and tied with red rope, on a reading stand."""
    m = Model("prop.red_book", palette=dict(wood="#6b4a2e", wood_dark="#47301e", cover="#3d5a6c", cover_dark="#2a3f4d", page="#f3e8cc", rope="#d23f2e", rope_dark="#a52c20", brass="#d9a944"))
    m.bone("root", None, 0, 0, 0)
    b = lambda *a: m.box("root", *a)
    b(-1.5, 1, -1.5, 3, 15, 3, "wood")
    b(-6, 0, -1.5, 12, 1.6, 3, "wood_dark")
    b(-1.5, 0, -6, 3, 1.6, 12, "wood_dark")
    b(-9, 16, -6.5, 18, 1.6, 13, "wood")
    b(-9, 17.6, 5, 18, 2, 1.5, "wood_dark")
    b(-7, 17.6, -5, 14, 1, 9.6, "cover")
    b(-6.4, 18.6, -4.6, 12.6, 2, 8.8, "page")
    b(-7, 20.6, -5, 14, 1, 9.6, "cover")
    b(-7.6, 17.5, -5.1, 1.2, 4.2, 9.8, "cover_dark")
    for x, z in (5.4, -5.2), (5.4, 3), (-7, -5.2), (-7, 3):
        b(x, 21.2, z, 1.8, .7, 1.8, "brass")
    b(-7.9, 21.5, -1, 15.4, .9, 1.4, "rope")         # once round each way, and a ringer's hitch
    b(6.7, 17.3, -.9, .95, 4.6, 1.2, "rope_dark")
    b(-.8, 21.5, -5.6, 1.5, 1, 10.8, "rope")
    b(-.7, 17.3, -5.9, 1.3, 4.6, .95, "rope_dark")
    b(-2.2, 21.8, -2.1, 4.4, 1.7, 3.6, "rope")
    b(1.3, 21.7, -4.3, 1, .9, 2.2, "rope_dark")
    b(.6, 10, -6.4, 1.1, 11.4, .9, "rope")
    return m


MODELS = [(red_book, None)]
