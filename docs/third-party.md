# Third-party parts

Everything else in Saddlewild is original work made for it. Every download carries the full text of each licence in its `licences` folder, put there by `tools/licences/write.sh`. Add a row before adding anything from outside, and its text there if it ships.

## In the downloads
| Part | Version | Licence | Used for | Where | Text |
|---|---|---|---|---|---|
| Godot Engine, .NET edition, with GodotSharp | 4.8-stable | MIT. The parts inside it have their own, all listed in the same file | Engine | Game | `godot.txt` |
| .NET runtime | 10.0, the newest patch when built | MIT, and the notices of the parts inside it | Runs the code | Game, server | `dotnet.txt`, `dotnet-parts.txt` |
| `coreclr.dll` and `Microsoft.DiaSymReader.Native.amd64.dll`, which come with the .NET runtime for Windows | As above | [Microsoft .NET Library](https://dotnet.microsoft.com/dotnet_library_license.htm), see [Microsoft's list](https://github.com/dotnet/core/blob/main/license-information-windows.md) | Runs the code | Game, server | `Microsoft .NET Library.txt` |
| LiteNetLib | 2.1.6 | MIT | Network connections | Game, server | `LiteNetLib.txt` |
| Fredoka | Variable font, from Google Fonts | SIL OFL 1.1 | Lettering | Game | `Fredoka.txt` |

## Only for building and testing
| Part | Version | Licence |
|---|---|---|
| xunit, xunit.runner.visualstudio | 2.9.3, 3.1.4 | Apache-2.0 |
| Microsoft.NET.Test.Sdk | 17.14.1 | MIT |
| Godot.NET.Sdk and its source generators | 4.8.0 | MIT |
| NumPy and FFmpeg, only to make the sound files again | Any recent | BSD-3-Clause, LGPL-2.1 or later |
| GitHub's checkout, cache, setup-dotnet and artifact actions | See `.github/workflows` | MIT |

Pictures and sound are made by scripts in `tools/models` and `tools/audio`, without outside samples or models. The concept pictures are not in the repository or the downloads.
