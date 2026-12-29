# SkylanderTools

A toolset for working with Skylanders figures: edit their save data, read and write real Portals of Power over USB, and place figures on a virtual portal for emulators.

> [!IMPORTANT]
> - There is no release yet, so the download links and the web version below don't work. Until then you can [build the apps yourself](#building-from-source)
> - The Virtual Skylander Portal needs an RPCS3 build from October 10, 2026 or later, which is when its portal server was [added](https://github.com/RPCS3/rpcs3/pull/18960)

The repository ships **two applications**:

| App                          | What it does                                                                                                                                                                                |
| ---------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **SkylanderTools Editor**    | Read, edit and re-write Skylanders figure save data (`.sky` dumps and live figures on a USB Portal of Power) — gold, XP, hats, upgrades, quests, heroic challenges, nickname and more.      |
| **Virtual Skylander Portal** | Put Skylanders on the virtual Portal of Power of emulators (e.g. RPCS3) with a click, drag-and-drop or a controller — no physical portal required.                                          |

### [Open the Editor in the browser](https://der-floh.github.io/SkylanderTools) · [Download for Windows and Linux](#download)

## Features

- Edit Skylanders: experience, gold, hero points, hats, upgrades, quests, heroic challenges, nickname, timestamps
- Edit both halves of a SWAP Force figure on one page, also of mixed ones such as Hoot Ranger
- Edit trapped villains, vehicles with their mods, and Creation Crystals with their experience and whole appearance
- Upgrades to click in a tree like in the games, with their names, pictures and descriptions
- Names and pictures of mods and of the parts of Imaginators
- Read and write **physical Portals of Power** over USB (HID and WinUSB/libusb drivers), with several figures at once
- Place figures on the **virtual portal** of emulators with a click, drag-and-drop or a controller, with search and filters for every game
- Combine the tops and bottoms of SWAP Force figures on the virtual portal
- Windows and Linux on x64 and ARM64, and the Editor in the browser
- Light and dark mode, a compact or roomy layout and an adjustable interface size
- Hats in their newest design or as in the game they come from
- Both apps tell you about new versions, and an installed copy on Windows updates itself

## Preview

#### Skylander Editor

![SkylanderEditor-Preview](.github/_assets/Screenshot-SkylanderEditor.jpg)

#### Virtual Portal

![VirtualPortal-Preview](.github/_assets/Screenshot-VirtualPortal.jpg)

## Download

|                   | SkylanderTools Editor | Virtual Skylander Portal |
| ----------------- | --------------------- | ------------------------ |
| **Windows** x64   | [Setup.exe](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-win-x64-Setup.exe) · [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-win-x64-Portable.zip) | [Setup.exe](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-win-x64-Setup.exe) · [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-win-x64-Portable.zip) |
| **Windows** ARM64 | [Setup.exe](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-win-arm64-Setup.exe) · [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-win-arm64-Portable.zip) | [Setup.exe](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-win-arm64-Setup.exe) · [zip](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-win-arm64-Portable.zip) |
| **Linux** x64     | [AppImage](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-linux-x64.AppImage) | [AppImage](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-linux-x64.AppImage) |
| **Linux** ARM64   | [AppImage](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/SkylanderTools.Editor-linux-arm64.AppImage) | [AppImage](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/VirtualSkylanderPortal-linux-arm64.AppImage) |

<!-- On Windows, the setups are also on winget: `winget install Der_Floh.SkylanderTools.Editor` and `winget install Der_Floh.VirtualSkylanderPortal`. -->

Nothing to install: [open the Editor in the browser](https://der-floh.github.io/SkylanderTools). It can do everything except use a physical portal, which browsers have no access to.

- **Updates:** at start the apps look for a newer release on GitHub. On Windows, a copy installed with Setup.exe downloads it in the background and installs it when you close the app, or at once with Restart now. Any other copy shows a notice that opens the release's page. Settings → Updates turns both off. Your settings and figures stay.
- **Windows:** the files are not signed, so SmartScreen may stop the first start. More info → Run anyway continues.
- **Linux:** make the AppImage executable before the first start (`chmod +x SkylanderTools.Editor-linux-x64.AppImage`). The apps run on glibc 2.28 and newer, controllers need 2.34 (e.g. Ubuntu 22.04 or Debian 12).

**Command line** (reads figures without the Editor): [Windows x64](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/skylandertools-cli-win-x64.zip) · [Windows ARM64](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/skylandertools-cli-win-arm64.zip) · [Linux x64](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/skylandertools-cli-linux-x64.tar.gz) · [Linux ARM64](https://github.com/Der-Floh/SkylanderTools/releases/latest/download/skylandertools-cli-linux-arm64.tar.gz)

## Using a physical Portal of Power

The Editor talks to a real portal over USB. Depending on your OS and how the portal enumerates, you may need to bind it to a generic USB driver:

- **Windows:** if the portal isn't picked up through the built-in HID path, install the **WinUSB** driver for it with [Zadig](https://zadig.akeo.ie/) (the app also talks to the portal via libusb).
- **Linux:** libusb is present on desktop distributions by default; you may need a udev rule granting your user access to the device.

Place a figure on the portal, turn on **Portal mode** in the Editor, and the figure's data loads automatically. Saving writes the edited data back to the figure. If there are several figures on the portal, a row at the top lets you switch between them.

Both halves of a SWAP Force figure open as one figure. Its level, gold, hat and quests are stored in the top half, so without it the Editor only shows what the bottom half has: its nickname, upgrades and play history. For figure files, open or drop those of both halves together.

## Using the Virtual Portal with RPCS3

### Enable Virtual Skylander Portal IPC

In RPCS3 in the menubar open `Manage -> Network Services -> Skylanders Portal IPC`. Then check the `Enable Skylanders Portal Server` checkbox. Now restart RPCS3.

### Use the Virtual Portal

Have RPCS3 running and start **Virtual Skylander Portal**. It should connect to RPCS3 and show the figures that are already on the emulated portal. Then click a figure to put it on the portal and click it again to take it off, or drag it onto one of the places.

To combine SWAP Force figures, click the top or the bottom of one on the portal and pick another half. You can also drag a second SWAP Force figure onto the half.

With a controller, press Start or push in a stick to begin. The bar at the bottom then shows what the buttons do.

> [!NOTE]
> On Linux, use the AppImage of RPCS3. The Flatpak runs in a sandbox that hides the portal server from other programs.

## Using the command line

`skylandertools-cli` prints what a `.sky` file holds, for example for scripts and launchers:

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

## Privacy Policy

SkylanderTools does not collect or store any personal data.

- **Update check:** at start the desktop apps ask the public GitHub Releases API for the newest release. The request holds only the name and the version of the app. On Windows, an installed copy also downloads the new version from GitHub. Settings → Updates turns both off. [GitHub's privacy statement](https://docs.github.com/site-policy/privacy-policies/github-general-privacy-statement) applies to these requests.
- **Web version:** it is hosted on GitHub Pages. Your figures are read and written on your device and never uploaded, and the settings stay in your browser.
- **No accounts or tracking:** the apps have no user accounts, ads, telemetry or third-party analytics.
- **Offline use:** the desktop apps are fully functional offline; the update check is their only outbound request.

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

The releases are native executables compiled ahead of time (Native AOT) with the `release` publish profile, which needs the platform's own linker: the Visual Studio C++ build tools on Windows and clang on Linux. Linux releases are published inside the `manylinux_2_28` container by [`publish-manylinux.sh`](.github/scripts/publish-manylinux.sh), so that they run on older distributions as well:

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
