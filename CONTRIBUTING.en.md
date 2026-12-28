# Contributing to Scar The Tattooist

[README](README.en.md) · [日本語](CONTRIBUTING.md) · [Credits and licenses](CREDITS.md#english)

One card illustration, one awkward line or one surprising combat is enough to start. Choose artwork, translation or bug report under [Issues → New issue](https://github.com/NeekyCat/tattooist-sts2/issues/new/choose) on GitHub. A plain Issue works for questions or ideas. You can participate without using Git.

## Illustrations

1. Pick a subject in the [four-language glossary](docs/CARDS.md#4言語の名称対照表). Search for an existing proposal, then share the card name, your composition idea and a small sketch if available. You can ask for feedback before drawing.
2. Card art appears as a **408 × 303 px landscape PNG**. Larger originals at the same ratio are welcome. Keep the subject near the center and the action legible at a small size. Leave out text, cost and card frame. For icons and character art, discuss transparency and dimensions first.
3. Feel free to share a sketch or small preview in a public Issue. Agree on a delivery method with the maintainer before sending the full-resolution artwork. The maintainer keeps source images private and handles integration and packaging.
4. Include your preferred credit, sources, permissions, edits and any generative AI use. Before accepting final art we confirm [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) and permission to submit to the Workshop. This lets others adapt the image and use it commercially with attribution. Discussing a sketch alone does not authorize its inclusion or distribution.

## Translations

The Japanese source is in `Scar/localization/jpn/`. Translations live in `eng/`, `zhs/` and `kor/`. Please give the **language, screen, current wording, suggested wording and reason**. For example, Starlit Nib triggers for the first three plays each combat. If your translation implies once each turn, identify `SCAR-STARLIT_NIB.description` in `relics.json`.

Keep keys, variables such as `{Damage:diff()}`, formatting like `[gold]…[/gold]`, line breaks and conditionals intact. Check normal, upgraded and enchanted states, combat versus collection, and tooltips separately. Match Japanese phrasing to the target game version. For effect changes, check all four languages, both card references (`docs/CARDS.md`, `docs/CARDS.en.md`) and the tests together.

## Bugs and security

Include game, Scar and BaseLib versions, installation method, other mods, language, steps, expected result and actual result. Share only relevant log lines. Redact usernames, paths and credentials. [Report suspicious downloads or vulnerabilities privately](SECURITY.md#english).

## Development environment

Use Windows, PowerShell 7, the .NET 9 SDK and Slay the Spire 2 v0.115.0 on Steam. Run the following from the repository root.

```powershell
./build.ps1 -CodeOnly
# For non-default installation paths
./build.ps1 -CodeOnly -GameDir 'D:\SteamLibrary\steamapps\common\Slay the Spire 2'
```

The first run downloads BaseLib v3.4.10 to `.local/` and checks pinned SHA-256 values. It leaves the game directory untouched. `-CodeOnly` compiles the mod and tests models and translations without Godot or original artwork. The maintainer uses private source images and Godot 4.6.1 to build the release PCK and ZIP files.

| Task | Where to look |
| --- | --- |
| Character and effects | Start with registration in `src/Tattooist.cs`, then `src/Engraving.cs` and `src/Runes.cs`. Keep Harmony patches narrowly scoped. |
| Models and localization | `tests/Program.cs` and `tests/LocalizationChecks.cs` use installed game assemblies to test effects, duplicate names and display behavior. The tests simulate interactions such as card selection. |
| Art and scenes | `tools/art.gd` → Godot import → `tools/motion.gd` → `tools/pack.gd`. Battle, camp and shop scenes are generated. |
| Maintainer pack checks | `tools/verify.gd` mounts the PCK in an isolated project and checks 136 textures, 5 scenes, 32 localization files and animations. A real playthrough is a separate check. |
| Art review | The maintainer checks for cropping and text overlap in the game after integrating the artwork. |

## Pull requests and manual review

Fork [NeekyCat/tattooist-sts2](https://github.com/NeekyCat/tattooist-sts2), create a branch, and describe the purpose, related Issue, tests run and remaining gaps. Before-and-after previews help for visual changes. Leave game files, extracted localization tables, DLLs, PCKs, build outputs and secrets out of your PR.

Submit code, docs and translations under MIT and original art under CC BY 4.0. Confirm that you can grant these rights and authorize the maintainer to adapt, integrate and distribute your contribution through GitHub and submit and update Scar on your behalf under [section 6 of the Steam Subscriber Agreement](https://store.steampowered.com/subscriber_agreement/#6). You keep your rights. We record your preferred credit and files in `CREDITS.md`.

To prevent malicious changes, the maintainer checks code, assets, dependencies and build steps manually. We do not auto-merge. Reviews and replies may take time. Keep unreviewed scripts and binaries away from environments with publishing credentials.
