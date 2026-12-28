# Scar The Tattooist

[日本語](README.md) · **English**　|　[Card reference](docs/CARDS.en.md) · [Changelog](docs/CHANGELOG.en.md) · [Contribute](CONTRIBUTING.en.md) · [Verify a download](docs/VERIFY.md#english)

[GitHub](https://github.com/NeekyCat/tattooist-sts2) · [Releases](https://github.com/NeekyCat/tattooist-sts2/releases) · [Issues](https://github.com/NeekyCat/tattooist-sts2/issues) · [Pull requests](https://github.com/NeekyCat/tattooist-sts2/pulls)

<img align="right" width="85" src="docs/workshop/image.png" alt="Scar in-game icon">

**Scar The Tattooist** is a free, unofficial character mod for Slay the Spire 2. Climb the Spire as Scar, a mutant Inklet who carves runes into cards to enchant them and sometimes into their own body to gain power.

| Scar | Target | Required mod | In-game languages |
| --- | --- | --- | --- |
| [v0.1.0 · First public release](docs/CHANGELOG.en.md) | Windows, Steam v0.115.0 | [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) 3.4.10 or later | Japanese, English, Simplified Chinese, Korean |

Scar adds **82 cards, 13 enchantments, 4 relics and 1 potion**. Cards use the game's enchantment slots. As you play, the items you discover appear in your collection.

## Installation

**Choose either Steam Workshop or manual installation.** Finish your run or back up your save, then close the game. Compatibility with existing saves, multiplayer and other game versions is unverified.

### Steam Workshop

1. Open the matching version in [GitHub Releases](https://github.com/NeekyCat/tattooist-sts2/releases) and follow Scar’s Workshop link. If the link is missing, publication is still pending.
2. Subscribe to [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) and Scar.
3. Let Steam finish downloading, enable both mods in the game’s Mods screen and restart if prompted.

### Manual installation

1. Install [BaseLib v3.4.10](https://github.com/Alchyr/BaseLib-StS2/releases/tag/v3.4.10) or later.
2. Download the standard `Scar-0.1.0.zip` from [GitHub Releases](https://github.com/NeekyCat/tattooist-sts2/releases). GitHub’s automatic “Source code” archives are for development.
3. Extract the ZIP and copy its `mods/Scar` folder into the `mods` directory next to `SlayTheSpire2.exe`. Check that `Scar.json`, `Scar.dll` and `Scar.pck` are directly inside `mods/Scar/`, then enable both mods in the game.

To uninstall, finish your run, close the game, then unsubscribe or move the manual `mods/Scar` folder outside the game directory. Leave BaseLib installed if other mods need it.

## Artists especially welcome

**A sketch for one card is a great start.** Open a [GitHub Issue](https://github.com/NeekyCat/tattooist-sts2/issues/new/choose) with the card name and your composition idea. We also welcome translation fixes, playtest reports, balance suggestions, code and documentation. The maintainer manually reviews and approves each change to catch malicious code or suspicious files. Replies and merges may take time.

I created the concept, game design and character. I used Codex to generate all of Scar’s original code and artwork for the initial release. Japanese is the source language. Codex translated all the English, Simplified Chinese and Korean text. If a line sounds odd or suggests the wrong effect, please share the language, card name, current wording and a suggested correction.

[How to contribute](CONTRIBUTING.en.md) · [Credits and permissions](CREDITS.md#english) · [Security reports](SECURITY.md#english)

## Comparing Steam and GitHub

For each release, we build once from a tag such as `v0.1.0` and distribute the same `Scar` folder through both channels. The GitHub Release lists the commit, Workshop item ID, standard ZIP and SHA-256 checksums. Review and download delays can leave Steam a version behind. Use the Release matching your installed `Scar.json`. [Verify the files and understand the limits of the check](docs/VERIFY.md#english).

## Development and licensing

Run `./build.ps1 -CodeOnly` with PowerShell 7, the .NET 9 SDK and the target game installed to test code and translations. The maintainer builds release packages using original artwork kept outside the public repository. See [development and testing](CONTRIBUTING.en.md#development-environment).

Scar’s own code, documentation and translations use the [MIT License](LICENSE). Original artwork uses [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), to the extent we can grant those rights. The game and third-party works belong to their respective owners. Scar is unaffiliated with Mega Crit. [Mega Crit’s policy](https://megacrit.com/content-policy/) prohibits monetizing mods beyond donations. See [scope and attribution](CREDITS.md#english).
