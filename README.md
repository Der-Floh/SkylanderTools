# SkylanderTools

Tools for the figures of all six Skylanders games. There are two so far:

| [<img src="SkylanderTools.Editor/SkylanderTools.Editor/Assets/icon-x256.png" width="96" alt=""><br>SkylanderTools Editor](#skylandertools-editor) | [<img src="VirtualSkylanderPortal/VirtualSkylanderPortal/Assets/icon-x256.png" width="96" alt=""><br>Virtual Skylander Portal](#virtual-skylander-portal) |
| :---: | :---: |
| Edits the save data of figures, in files or on a real Portal of Power | Puts figures into the RPCS3 emulator, without a real portal |
| [Windows, Linux](#download), [browser](https://der-floh.github.io/SkylanderTools) | [Windows, Linux](#download) |

They have a light and a dark theme, a compact or roomy layout and an adjustable interface size, and installed copies keep themselves up to date. The [database](#the-database) behind them is there for everyone who needs information about figures, upgrades, hats and more, and a small [command line program](#command-line) reads figures for scripts.

## SkylanderTools Editor

Shows what a figure has stored and lets you change it. [Download it](#download) or [open it in the browser](https://der-floh.github.io/SkylanderTools).

![The SkylanderTools Editor showing the level, gold, hat and upgrade tree of a Spyro called Sparky](.github/_assets/Screenshot-SkylanderEditor.jpg)

- **Skylanders**: experience, gold, hat, nickname, upgrades, quests, Heroic Challenges and play history. The upgrades are a tree as in the games, with their pictures and what each of them does.
- **Limits that fit the figure**: it can reach the highest level of the game it came out with, and wear the hats up to that game. Advanced mode lifts these limits and also edits what a game counts by itself, such as quests and play times.
- **SWAP Force figures**: both halves on one page, also of mixed ones such as Hoot Ranger.
- **Traps** with their villains, **vehicles** with their mods, and **Creation Crystals** with the whole look, the voice and the powers of an Imaginator.
- **Files and figures**: open `.sky` files, or read figures from a [real Portal of Power](#using-a-real-portal-of-power) over USB, several at once, and write your changes back to them. **Export** saves a copy of the figure as a file wherever you like, for example as a backup before you change a real one.
- **In your file manager**: a double-click on a `.sky` file opens it in the Editor, and each file shows its figure, also in the small views of Windows Explorer. An [installed copy](#download) sets that up by itself. In GNOME and newer versions of Cinnamon, a folder gets its pictures once you open one of its files.
- **Keys**: Ctrl+O opens a file, Ctrl+S saves, Ctrl+Shift+S exports, and Ctrl+P turns Portal mode on and off.
- **In the browser** too, without installing anything. Your files stay on your device. Only a real portal needs the desktop app, because browsers have no access to it.

### Using a real Portal of Power

Put a figure on the portal and turn on **Portal mode** in the Editor. Save writes your changes to the figure. With several figures on the portal, a row at the top switches between them.

A SWAP Force figure stores its level, gold, hat and quests in the top half, so put both halves on the portal. For files, open or drop those of both halves together.

If the Editor doesn't find the portal:

- **Windows**: install the **WinUSB** driver for the portal with [Zadig](https://zadig.akeo.ie/).
- **Linux**: allow yourself to use the portal with a udev rule, for example in `/etc/udev/rules.d/70-skylanders.rules`, then plug the portal in again:

```text
SUBSYSTEM=="usb", ATTRS{idVendor}=="1430", TAG+="uaccess"
SUBSYSTEM=="hidraw", ATTRS{idVendor}=="1430", TAG+="uaccess"
```

## Virtual Skylander Portal

Takes the place of a Portal of Power in the [RPCS3](https://rpcs3.net) emulator. [Download it](#download) and [connect it to RPCS3](#using-it-with-rpcs3).

![The Virtual Skylander Portal with the figures of Giants and older ones, three of which are on the portal](.github/_assets/Screenshot-VirtualPortal.jpg)

- **Put figures on the portal** of RPCS3 with a click, by dragging them or with a controller. You don't need a real portal.
- **Find figures** by name, element and kind for each game, and choose their variants.
- **Mix games**: older figures work in every later game. **Older figures** lists them there as well, and they stay on the portal when you move on to a later game.
- **See your progress**: figures that you have used show their level, and every game counts them.
- **See who is inside**: traps show their villain, and Creation Crystals the name, the head and the level of their Imaginator. The search finds them as well.
- **Combine SWAP Force figures** by picking another top or bottom.
- **Edit figures** right there: every page of the [Editor](#skylandertools-editor) is built in.
- **Resize the portal** by dragging its edge. If it gets too small, only its places are left, in a row below the figures, and if these get too small, the whole portal comes back. A double-click on the edge brings back the usual size.
- **Keep the progress**: every figure has a [file of its own](#your-figure-files), which the game saves to and the Editor can open.
- **Use your own files**: the app finds every `.sky` file in its folder, whatever its name is, and there can be several of the same figure, for example one for each player. Import and export take all figures along at once.

### Using it with RPCS3

You need an RPCS3 build from October 10, 2026 or later, which is when its [portal server](https://github.com/RPCS3/rpcs3/pull/18960) was added.

1. In RPCS3, open **Manage → Network Services → Skylanders Portal IPC**, check **Enable Skylanders Portal Server** and restart RPCS3.
2. If you play with a controller, open **Configuration → Input/Output** in RPCS3 and uncheck **Enable Background Input**. Otherwise the game moves along while you choose a figure. If the game has a custom configuration, change it there: right-click the game, choose **Change Custom Configuration** and open the tab **I/O**.
3. Start the Virtual Skylander Portal. It connects to RPCS3 and shows the figures that are already on the emulated portal.
4. Click a figure to put it on the portal and click it again to take it off, or drag it onto one of the places.

To combine SWAP Force figures, click the top or the bottom of one on the portal and pick another half. You can also drag a second SWAP Force figure onto the half. Ctrl+F leads to the search.

To edit a figure, right-click it and choose **Edit**, or press Ctrl+E while the pointer is on it. The figure is off the portal while you edit it, so that the game can't overwrite your changes, and comes back when you are done.

With a controller, press **Start** to come from the game to the figures, and press it again to go back to the game. B goes back as well, which is ○ on PlayStation and A on Nintendo controllers. The bar at the bottom shows what the other buttons do, also while you edit a figure. Only typing, for example a nickname, needs a keyboard. In the settings, you can choose another button than Start.

> [!NOTE]
> On Linux, use the AppImage of RPCS3. The Flatpak runs in a sandbox that hides the portal server from other programs.

### Your figure files

Every figure is a `.sky` file, which the game saves its progress to and which the Editor can open. The files are in `%AppData%\VirtualSkylanderPortal\Figures` on Windows and in `~/.local/share/VirtualSkylanderPortal/Figures` on Linux. **Settings → Figures** opens this folder, or lets you choose another one.

The app recognizes a file by its content, so its name and its subfolder are up to you. There can be several files of the same figure, for example `Trigger Happy (Anna).sky` and `Trigger Happy (Ben).sky`. You find them behind the shirt button of the figure, together with its variants. To get another one that starts from scratch, right-click the figure and choose **Add another**. Only one of them can be on the portal at a time, because RPCS3 only tells which figure is there, but not which file.

- **Import** copies all `.sky` files from a folder and its subfolders to where they belong, also those inside zip files. It never replaces anything: if a figure is already there with other progress, you have both afterwards.
- **Export** packs all your figures into a zip file, for example as a backup or for another computer.

## Download

| | Windows x64 | Windows ARM64 | Linux x64 | Linux ARM64 |
| --- | --- | --- | --- | --- |
| **SkylanderTools Editor** | [Setup.exe](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-win-x64-Setup.exe) · [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-win-x64-Portable.zip) | [Setup.exe](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-win-arm64-Setup.exe) · [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-win-arm64-Portable.zip) | [AppImage](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-linux-x64.AppImage) | [AppImage](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-linux-arm64.AppImage) |
| **Virtual Skylander Portal** | [Setup.exe](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-win-x64-Setup.exe) · [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-win-x64-Portable.zip) | [Setup.exe](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-win-arm64-Setup.exe) · [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-win-arm64-Portable.zip) | [AppImage](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-linux-x64.AppImage) | [AppImage](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-linux-arm64.AppImage) |
| **Command line** | [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/skylandertools-cli-win-x64.zip) | [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/skylandertools-cli-win-arm64.zip) | [tar.gz](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/skylandertools-cli-linux-x64.tar.gz) | [tar.gz](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/skylandertools-cli-linux-arm64.tar.gz) |

<!-- On Windows, the setups are also on winget: `winget install Der_Floh.SkylanderTools.Editor` and `winget install Der_Floh.VirtualSkylanderPortal`. -->

The Editor also runs [in the browser](https://der-floh.github.io/SkylanderTools), without installing anything.

- **Windows**: the files are not signed, so SmartScreen may stop the first start. More info → Run anyway continues. A portable copy of the Editor only opens `.sky` files with a double-click after you turn that on in Settings → Figure files.
- **Linux**: make the AppImage executable before the first start (`chmod +x SkylanderTools.Editor-linux-x64.AppImage`). It then offers to install itself, without admin rights: it moves to `~/.local/bin` and gets a place in your app menu, and the Editor opens your `.sky` files from then on. Settings → Installation can do that later as well, and uninstalls the app again. The apps run on glibc 2.28 and newer, controllers need 2.34 (e.g. Ubuntu 22.04 or Debian 12).
- **Updates**: at start the apps look for a newer release on GitHub. An AppImage, and on Windows a copy installed with Setup.exe, downloads it in the background and installs it when you close the app, or at once with Restart now. A portable copy on Windows shows a notice that opens the release's page instead. Settings → Updates turns both off.

## Command line

`skylandertools-cli` prints what a `.sky` file holds without opening the Editor, for example for scripts and launchers:

```bash
skylandertools-cli Spyro.sky --displayname --nickname --series --json
```

```json
{
  "DisplayName": "Spyro",
  "Nickname": "Sparky",
  "Series": "SpyrosAdventure"
}
```

`--geticon --output Spyro.webp` saves the picture of the figure, `--getinfo` prints any other value, such as `--getinfo Experience`, and `--help` lists everything.

## The database

[`database.jsonc`](SkylanderTools.Common/SkylanderTools.Common.Core/Resources/database.jsonc) holds everything the apps know about Skylanders. It is a single JSON file, so you can use it for your own app, website, wiki or collection as well. Its numbers, names and texts were compared with the files of the games. For each of the six games it lists what came with that game:

| Key | What it lists | Entries |
| --- | --- | --- |
| `skylanders`, `items`, `traps`, `vehicles`, `creationCrystals` | All figures with their ids, names, element, kind and variants, also unreleased and digital ones. Vehicles have their mods | 723 |
| `upgrades`, `wowPows` | All upgrades with their name and what they do: basic ones, both paths, Soul Gem, Sky-Chi and Wow Pow | 2,171 |
| `quests`, `heroicChallenges` | Quests with their goal, and the Heroic Challenges | 222 |
| `hats`, `trinkets`, `vehicleCosmetics` | Everything to put on a Skylander or a vehicle | 490 |
| `villains` | The villains that a trap can hold | 46 |
| `battleClasses`, `imaginatorParts` | What a self-made Imaginator consists of: weapons, powers, body parts, gear, voices, catchphrases and colours | 1,515 |

A figure looks like this:

```json
{
    "id": 1001,
    "variantId": "0x2403",
    "displayName": "Legendary Free Ranger (Bottom)",
    "baseName": "Free Ranger (Bottom)",
    "element": "Air",
    "variants": [
        "Legendary"
    ],
    "subType": "Swappable",
    "swapSkill": "Spin"
}
```

- `id` and `variantId` are the numbers that the figure itself stores, for the character and for the version of it. In a `.sky` file they are the 16-bit numbers at `0x10` and `0x1C`, with the low byte first.
- `baseName` is the character, and `displayName` its name together with the `variants`.
- `subType` is the kind of figure, such as `Giant`, `Swappable`, `TrapMaster`, `Mini` or `Sensei`, and `null` for an ordinary one.
- `existence` is only there for special cases: `Prototype` never came out, `Digital` only exists in a game, `Physical` is a toy with a look of its own that the games show like another version, and `Placeholder` is a leftover of the developers.

An upgrade tree belongs to every Skylander whose `id` is in its `ids`. This one is shortened; `pathB`, `soulGem` and, for Senseis, `skyChi` look the same way:

```json
{
    "ids": [16, 28, 416],
    "base": [
        { "name": "Long Range Raze", "description": "Flameball attacks travel farther." }
    ],
    "pathA": {
        "name": "Sheep Burner Spyro",
        "description": "Further develop Spyro's Flameball attack.",
        "upgrades": [
            { "name": "Fire Shield", "description": "A fire shield appears when using the Flameball attack." }
        ]
    }
}
```

The file has comments, which not every JSON parser accepts. They are always on lines of their own, so they are easy to remove. In Python, for example, this lists all Skylanders:

```python
import json, re, urllib.request

url = "https://raw.githubusercontent.com/Der-Floh/SkylanderTools/main/SkylanderTools.Common/SkylanderTools.Common.Core/Resources/database.jsonc"
text = urllib.request.urlopen(url).read().decode()
database = json.loads(re.sub(r"^\s*//.*$", "", text, flags=re.MULTILINE))

for game in database["games"]:
    for figure in game["skylanders"]:
        print(game["name"], figure["id"], figure["variantId"], figure["displayName"])
```

Still missing are the parts that came with updates of Imaginators. If you know them or find a mistake, please [open an issue](https://github.com/Der-Floh/SkylanderTools/issues/new).

## Building from source

Requires the .NET 11 SDK. Run one of the desktop apps:

```bash
dotnet run --project SkylanderTools.Editor/SkylanderTools.Editor.Desktop
```

```bash
dotnet run --project VirtualSkylanderPortal/VirtualSkylanderPortal.Desktop
```

The web version, and with it the whole solution, also needs the `wasm-tools` workload:

```bash
dotnet workload install wasm-tools
```

```bash
dotnet run --project SkylanderTools.Editor/SkylanderTools.Editor.Browser
```

```bash
dotnet test SkylanderTools.slnx
```

The releases are native executables compiled ahead of time (Native AOT) with the `release` publish profile, which needs the platform's own linker: the Visual Studio C++ build tools on Windows and clang on Linux. The C++ build tools also compile the small [library](SkylanderTools.Editor/SkylanderTools.Editor.Explorer) that shows the figures in Windows Explorer, which other builds do without if the tools are missing. Linux releases are published inside the `manylinux_2_28` container by [`publish-manylinux.sh`](.github/scripts/publish-manylinux.sh), so that they run on older distributions as well:

```bash
dotnet publish SkylanderTools.Editor/SkylanderTools.Editor.Desktop -p:PublishProfile=release -r win-x64
```

## Disclaimer

This is an unofficial, fan-made project. It is **not** affiliated with, endorsed by, or sponsored by Activision. "Skylanders" and all related names are trademarks of Activision Publishing, Inc. Use it only with figures you own; you are responsible for how you use it.

## Credits

The USB portal wire protocol was validated against [RPCS3](https://github.com/RPCS3/rpcs3)'s `sky_portal` emulation and the Skylanders reverse-engineering community.

## License

[MIT](LICENSE). Third-party licenses are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

### Found a bug or have an idea? Open an [Issue](https://github.com/Der-Floh/SkylanderTools/issues/new) or browse [all Issues](https://github.com/Der-Floh/SkylanderTools/issues)

---

[!["Buy me a coffee"](https://raw.githubusercontent.com/Der-Floh/Der-Floh/refs/heads/main/_meta/BuyMeACoffee/Buttons%20%26%20Icons/orange-button-x180.png)](https://www.buymeacoffee.com/der_floh)
