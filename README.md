# SkylanderTools

A toolset for working with Skylanders figures: edit their save data, read and write real Portals of Power over USB, and place figures on a virtual portal for emulators.

> [!IMPORTANT]
> - There is no Release yet the repo is currently WIP
> - Both apps are working though you need to build them yourself
> - The Virtual Skylander Portal needs an RPCS3 build from October 10, 2026 or later, which is when its portal server was [added](https://github.com/RPCS3/rpcs3/pull/18960)

The repository ships **two applications**:

| App                          | What it does                                                                                                                                                                                |
| ---------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **SkylanderTools Editor**    | Read, edit and re-write Skylanders figure save data (`.sky` dumps and live figures on a USB Portal of Power) — gold, XP, hats, upgrade paths, quests, heroic challenges, nickname and more. |
| **Virtual Skylander Portal** | Put Skylanders on the virtual Portal of Power of emulators (e.g. RPCS3) with drag-and-drop and controller support — no physical portal required.                                            |

### [Download Latest Release](https://github.com/Der-Floh/SkylanderTools/releases/latest)

## Features

- Edit figure stats: money, experience, hats, upgrade tree / skill path, quests, heroic challenges, nickname, timestamps
- Read and write **physical Portals of Power** over USB (HID and WinUSB/libusb drivers)
- Place figures on the **virtual portal** of emulators via drag-and-drop, with SDL3 controller support
- Cross-platform: Windows, Linux (AppImage / deb / rpm)
- Light and dark mode

## Preview

#### Skylander Editor

![SkylanderEditor-Preview](.github/_assets/Screenshot-SkylanderEditor.jpg)

#### Virtual Portal

![VirtualPortal-Preview](.github/_assets/Screenshot-VirtualPortal.jpg)

## Installing

### Windows

Download one of the following from the [latest release](https://github.com/Der-Floh/SkylanderTools/releases/latest):

- **`.msi`** installer
- portable **`.zip`**
- single-file **`…-standalone.exe`** — one bare exe

> [!NOTE]
> Controller support uses SDL3, which needs the Microsoft Visual C++ Redistributable.

> [!IMPORTANT]
> Controller support is not available in the single-file `standalone` exe

### Linux

Download the `.AppImage` (portable), or the `.deb` / `.rpm` for your distribution from the [latest release](https://github.com/Der-Floh/SkylanderTools/releases/latest).

## Using a physical Portal of Power

The Editor talks to a real portal over USB. Depending on your OS and how the portal enumerates, you may need to bind it to a generic USB driver:

- **Windows:** if the portal isn't picked up through the built-in HID path, install the **WinUSB** driver for it with [Zadig](https://zadig.akeo.ie/) (the app also talks to the portal via libusb).
- **Linux:** libusb is present on desktop distributions by default; you may need a udev rule granting your user access to the device.

Place a figure on the portal, enable **Portal Mode** in the Editor, and the figure's data loads automatically. Saving writes the edited data back to the figure.

## Using the Virtual Portal with RPCS3

### Enable Virtual Skylander Portal IPC

In RPCS3 in the menubar open `Manage -> Network Services -> Skylanders Portal IPC`. Then check the `Enable Skylanders Portal Server` checkbox. Now restart RPCS3.

### Use the Virtual Portal

Have RPCS3 running and start **Virtual Skylander Portal**. It should connect to RPCS3 and show the figures that are already on the emulated portal. Then drag figures onto the on-screen slots (or use a controller) to place them on it.

> [!NOTE]
> On Linux, use the AppImage of RPCS3. The Flatpak runs in a sandbox that hides the portal server from other programs.

## Security & Code Signing

Official Windows release binaries — the `.exe` inside the portable ZIP, the single-file standalone `.exe`, and the `.msi` installer — are digitally signed.

#### Code signing policy

- Only binaries built from this repository's source by the official GitHub Actions release workflow ([`.github/workflows/publish.yml`](.github/workflows/publish.yml)) are signed.
- Every release is signed through [SignPath.io](https://signpath.io) and requires **manual approval by a project Approver** before signing takes place.
- The code signing certificate is issued by the [SignPath Foundation](https://signpath.org).
- Unofficial builds, forks, and locally compiled binaries are **not** signed and will show an "unknown publisher" prompt.

#### System changes made by the apps

- Writing to a figure changes only the data stored on the figure you place on the portal. It makes **no** changes to your system.
- The Editor's optional update check contacts the public GitHub Releases API once at startup (see Privacy Policy). No installer or portal operation requires administrator rights.

#### Project team & roles

| Member   | GitHub                                   | Roles                      |
| -------- | ---------------------------------------- | -------------------------- |
| Der_Floh | [@Der-Floh](https://github.com/Der-Floh) | Author, Reviewer, Approver |

## Privacy Policy

SkylanderTools does not collect, store, or transmit any personal data.

- **Update check:** the desktop app may contact the public GitHub Releases API once at startup to compare your installed version against the latest release. The request sends only a generic `User-Agent` header — no personal data, telemetry, or analytics.
- **No accounts or tracking:** the apps have no user accounts, ads, or third-party analytics.
- **Offline use:** the apps are fully functional offline; the update check is the only optional outbound request.

## Building from source

Requires the .NET 10 SDK. The build is orchestrated with [NUKE](https://nuke.build):

```bash
./build.sh Compile      # or build.cmd / build.ps1 on Windows
```

`Test` runs the unit tests; `Publish` produces self-contained apps; `Package` builds the Windows installers (needs Advanced Installer) and Linux packages (needs [PupNet](https://github.com/kuiperzone/PupNet-Deploy)). See [`build/Build.cs`](build/Build.cs).

## Disclaimer

This is an unofficial, fan-made project. It is **not** affiliated with, endorsed by, or sponsored by Activision. "Skylanders" and all related names are trademarks of Activision Publishing, Inc. Use it only with figures you own; you are responsible for how you use it.

## Credits

Free code signing for this open-source project is generously provided by the [SignPath Foundation](https://signpath.org), with code signing infrastructure by [SignPath.io](https://signpath.io).

The USB portal wire protocol was validated against [RPCS3](https://github.com/RPCS3/rpcs3)'s `sky_portal` emulation and the Skylanders reverse-engineering community.

### Found a bug or have an idea? Open an [Issue](https://github.com/Der-Floh/SkylanderTools/issues/new) or browse [all Issues](https://github.com/Der-Floh/SkylanderTools/issues)

---

[!["Buy me a coffee"](https://raw.githubusercontent.com/Der-Floh/Der-Floh/refs/heads/main/_meta/BuyMeACoffee/Buttons%20%26%20Icons/orange-button-x180.png)](https://www.buymeacoffee.com/der_floh)
