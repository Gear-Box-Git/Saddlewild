# Sound

Every sound and the score are made by the scripts here from sines and seeded noise. No recordings, samples, sound libraries or
generated-audio services are used, so there is nothing to license from anyone else. The tune is original to this game.

    pip install numpy                          # and ffmpeg with libvorbis on the path
    python3 tools/audio/build.py               # everything, under a minute on 4 cores
    python3 tools/audio/build.py emberjack.    # only ids starting with these words
    python3 tools/audio/check.py -v            # measure the finished files; exit code 1 on a problem
    python3 tools/audio/demo.py <folder>       # listening copies as MP3

The OGG files are committed, so the game and CI need none of this. Run `build.py` and then `check.py` after any change.

| File | Holds |
|---|---|
| `dsp.py` | noise, filters, envelopes, reverb, loudness |
| `instruments.py` | bell, pluck, flute, strings, horn, drum, wooden cube, splash, animal throat |
| `sfx.py`, `voices.py`, `pondback.py` | one function per sound, with its bus, loudness, pitch spread, range and caption |
| `hushwing.py` | the owl's voice, wings and Talon Drop |
| `whitehorn.py`, `antler.py` | the wolf, ice shard, archer and ogre of the snow cliffs; The Pale Antler |
| `calm.py` | humming to a fraught beast, and moves any creature may borrow |
| `tide.py` | the creatures of the Belltide Sea, and Tidemaw |
| `music.py`, `boss.py` | the score, as chords and notes: the town, and Mother Snapper |
| `rustlands.py` | the voices of the Rustlands' creatures and Old Quarry, and stone on stone |
| `rustlands_theme.py`, `quarry_theme.py` | the score of the Rustlands, and of Old Quarry |
| `whitehorn_theme.py`, `antler_theme.py` | the snow cliffs, and the hunt on the Pale Crown. Choose a tempo that makes the loop a round number of samples, or it renders and checks many times slower |
| `belltide.py`, `tidemaw.py` | the score of the Belltide Sea and its boss |
| `check.py` | clipping, clicks, late hits, loop seams, levels, small speakers, friend against foe |

A new script is picked up by itself: `@sound` adds a sound, and a script with `PARTS`, `MANIFEST`, `LENGTH` and `render` is a theme. The check finds friend and foe voices from the game's own data.

## In the game
Add `game/audio/SoundBank.cs` as an autoload. It makes the Music, Sfx, Ui and Ambience buses if the project has none.

    bank.PlayTheme("marrow_ford");
    bank.SetMusic(ride: speed / 13f, fight: enemiesNear ? 1f : 0f);      // safe to call every frame
    bank.PlayAt("hit.flesh", hit.At);
    bank.PlayAt("snapper.windup", feet, windup: attack.Windup);          // stretched so it peaks as the blow lands
    var wind = bank.StartLoop("wind.ride");  wind.Volume = speed / 13f;  bank.StopLoop(wind);
    bank.Caption += (text, where) => ...;                                // for the captions option

| When | Id |
|---|---|
| swing starts / lands | `swing.mace`, then `hit.flesh`, `hit.heavy` (skills, staggers), `hit.block`, `hit.defeat` |
| Warden skills | `skill.brace`, `skill.whirl`, `skill.quake`, `skill.rally` |
| the other classes | `swing.bow`, `.staff`, `.blades` as an attack starts; `shot.arrow`, `.heavy`, `.bolt`, `.knife` as it leaves; `hit.arrow` in the ground, `hit.bolt`; and a `skill.*` each |
| Charge | `emberjack.charge` as it crouches, `skill.charge` at the launch 0.15 s later, `skill.charge.hit` per pack struck, loop `fire.trail` on the fire |
| hero | `player.jump`, `.land`, `.dodge`, `.hurt`, `.defeat`, `.whistle`, `.potion` |
| each foot contact | `step.hero.*`, `step.emberjack.*` with `grass`, `stone`, `wood` or `water` |
| mount | `mount.up`, `mount.leap_off`, `mount.leap_hit`; after a whistle, `emberjack.answer` about 0.9 s later |
| Cragram | the same as the Emberjack, and `.cling` as it takes hold of a cliff, loop `cragram.slide` out of grip, `skill.headbutt` and `skill.headbutt.hit` |
| Emberjack | `.idle` now and then, `.happy`, `.tired` with a low meter, `.hurt`, `.retreat` |
| Pondback | the same names under `pondback.`, and `step.pondback.*`; `skill.shell_wall` as the wall goes up, `shell.block` per blow it stops, `shell.down` |
| water | `water.splash` on falling in, `.dive`, `.surface`, `.stroke` on each paddle; loop `amb.underwater` while the camera is under |
| Hushwing | the same names, and `.beat` for each wingbeat; `.charge` as it lifts to dive, `skill.talon_drop` on the way down, `skill.talon_drop.hit` on landing; `step.hushwing.*` |
| snappers | `snapper.idle`, `.alert`, `.windup`, `.bite`, `.hurt`, `.defeat`; `spitter.windup`, `.spit`, `.splat`; `bruiser.windup`, `.slam` |
| hare, boar, bandit | `.idle`, `.alert`, `.windup`, `.hurt`, `.defeat`; before the big attack `hare.drum`, `boar.scrape`, `bandit.vault` |
| Mother Snapper | `mother.idle`, `.alert`, `.roar` on a new phase, `.windup`, `.rear`, `.gurgle`, `.call`, `.bite`, `.ring`, `.splat`, `.hurt`, `.topple`, `.defeat`; theme `mother_snapper`, its fight layer up with each phase |
| wolf, ice shard, archer, ogre | `.idle`, `.alert`, `.windup`, `.hurt`, `.defeat`; before the big attack `wolf.howl`, `archer.draw` (then `.shoot`), `ogre.heave` |
| The Pale Antler | as Mother Snapper, with `.snort`, `.scrape` and `.bell` for `.gurgle` and `.call`; theme `pale_antler` |
| calming | `calm.hum` every 2.4 s while it lasts, `calm.done` |
| any creature | `foe.dig` as it goes under, `foe.erupt` as marked ground is struck, `foe.guard_break` |
| interface | `ui.move`, `.accept`, `.back`, `.xp`, `.level_up`, `.meter_low`, `.skill_ready`, `.loot`, `.quest` |
| loops | `wind.ride`, `amb.meadow`, `amb.river`, `amb.night`, `amb.rain`, `amb.wind` |
| storm | `weather.thunder`, 0.6 to 2.8 s after the flash |

## Rules that hold the sound together
- **Everything tuned is in D**, so chimes, the whistle and the Emberjack's calls sit inside the score.
- **The bell call is D, A, B and a silence.** The fourth bell is missing from the music and from the defeat sound. It rings only on
  levelling up. Keep it back for the end of the story.
- **Wooden cubes** are the colour of every hit and defeat.
- **Friends are high and tonal, foes low and pulsed.** `check.py` enforces the gap.
- **A wind-up ends exactly when the blow lands.** `tell` in the manifest is its natural length.
