"""Register of every sound: how it is made, how loud it is, and how the game plays it."""
from dataclasses import dataclass
from typing import Callable


@dataclass
class Sound:
    id: str
    make: Callable
    variants: int
    bus: str
    lufs: float         # loudness of the finished file, loudest 400 ms
    jitter: float       # random pitch change on each play, as a fraction
    range: float        # metres to silence; 0 means not placed in the world
    caption: str        # shown when captions are on; empty for sounds that carry no information
    loop: bool
    tell: float         # seconds from start to the moment the blow lands; 0 when not a warning


SOUNDS: dict[str, Sound] = {}


def sound(id, variants=1, bus="Sfx", lufs=-20.0, jitter=0.04, range=40.0, caption="", loop=False, tell=0.0):
    def add(fn):
        assert id not in SOUNDS, id
        SOUNDS[id] = Sound(id, fn, variants, bus, lufs, jitter, range, caption, loop, tell)
        return fn
    return add
