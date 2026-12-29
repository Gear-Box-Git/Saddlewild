"""Render every sound and the score to OGG and write the manifest the game reads.

  python3 tools/audio/build.py                 everything
  python3 tools/audio/build.py step. music.    only ids that start with these words

Needs Python 3.11+, numpy, and ffmpeg with libvorbis. See README.md."""
import importlib, json, os, subprocess, sys, time, zlib
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
for _v in ("OPENBLAS_NUM_THREADS", "OMP_NUM_THREADS"):
    os.environ.setdefault(_v, "1")
sys.path.insert(0, str(Path(__file__).parent))
import numpy as np
from catalog import SOUNDS
from dsp import SR, level

# Every script beside this one is picked up: @sound adds sounds, and one with PARTS of its own is a theme. One that holds several lists them in THEMES.
TOOLS = ("build", "check", "demo", "catalog", "dsp", "instruments")
PARTS = [importlib.import_module(p.stem) for p in sorted(Path(__file__).parent.glob("*.py")) if p.stem not in TOOLS]
THEMES = sorted((t for m in PARTS for t in getattr(m, "THEMES", [m]) if hasattr(t, "MANIFEST")), key=lambda t: t.PARTS[0])
OUT = Path(__file__).resolve().parents[2] / "game" / "audio"


def seed(name): return np.random.default_rng(zlib.crc32(name.encode()))


def encode(x, path, quality):
    path.parent.mkdir(parents=True, exist_ok=True)
    x = np.atleast_2d(x)
    pcm = (np.clip(x.T, -1, 1) * 32767).round().astype("<i2").tobytes()
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "s16le", "-ar", str(SR), "-ac", str(len(x)), "-i", "-", "-map_metadata", "-1",
                    "-c:a", "libvorbis", "-q:a", str(quality), "-fflags", "+bitexact", "-flags:a", "+bitexact", str(path)], input=pcm, check=True)


def file_of(id, i): return f"sfx/{id}.{i + 1}.ogg"


def render(job):
    id, i = job
    start = time.time()
    if id.startswith("music."):
        encode(next(t for t in THEMES if id[6:] in t.PARTS).render(id[6:], seed(id)), OUT / f"music/{id[6:]}.ogg", 5)
    else:
        s = SOUNDS[id]
        encode(level(s.make(seed(f"{id}/{i}")), s.lufs), OUT / file_of(id, i), 5)
    return id, time.time() - start


def manifest():
    return {
        "version": 1,
        "sounds": {s.id: {"files": [file_of(s.id, i) for i in range(s.variants)], "bus": s.bus, "jitter": s.jitter, "range": s.range,
                          "loop": s.loop, "tell": s.tell, "caption": s.caption} for s in sorted(SOUNDS.values(), key=lambda s: s.id)},
        "music": {k: v for t in THEMES for k, v in t.MANIFEST.items()},
    }


if __name__ == "__main__":
    want = sys.argv[1:]
    # Longest jobs first keeps all cores busy to the end.
    jobs = [(f"music.{p}", 0) for t in THEMES for p in t.PARTS] + [(s.id, i) for s in SOUNDS.values() for i in range(s.variants)]
    jobs = [j for j in jobs if not want or j[0].startswith(tuple(want))]
    with ProcessPoolExecutor() as pool:
        slow = sorted(pool.map(render, jobs), key=lambda r: -r[1])[:5]
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / "manifest.json").write_text(json.dumps(manifest(), indent=1) + "\n")
    print(f"{len(jobs)} files; slowest: " + ", ".join(f"{i} {t:.1f}s" for i, t in slow))
