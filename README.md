# EQ Gear Advisor

A Windows app that reads your EverQuest inventory export and logs, and suggests better gear and augments for all 16 classes. It never reads the game's memory or sends keys or clicks to it.

EQ Gear Advisor is an unofficial fan project. It is not made, endorsed or supported by Daybreak Game Company.

- [Manual](MANUAL.md)
- [Changelog](CHANGELOG.md)
- [How the scoring works, and how sure we are](docs/eq-math.md)

## What's here

| Folder | Contents |
|---|---|
| `src/` | The app (C#, WinForms, .NET Framework 4.8), its item and aug data, and its art |
| `docs/` | Scoring notes, gear tips and the prompts behind the class pictures |
| `class-art/` | Full-size originals of the class pictures |
| `release/` | Installer script and the script that builds a signed release |
| `website/` | The download page |

## Building

On Linux, install `mono-devel`, then run `bash src/build.sh`. It writes `src/EQGearAdvisor.exe`. Build with that script: it uses the 4.8 libraries, because the default ones can crash on Windows.

To make a release, set the version in `src/app.cs`, `MANUAL.md` and `CHANGELOG.md`, then run `release/make-release.sh`. The notes at the top of the script say what it needs. The signing key is never kept here. Losing it, or leaking it, breaks automatic updates for everyone.
