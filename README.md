# NFS4 High Stakes on the TrimUI Smart Pro

*[Português](README.pt-BR.md)*

![Cover](port/nfs4hs/cover.png)

An unofficial port of the **Windows** game Need for Speed: High Stakes (Road Challenge in Europe) to the TrimUI Smart Pro
(TG5040) with SpruceOS and PortMaster. It builds [ehasis/nfs4](https://github.com/ehasis/nfs4), the game recompiled in C, for
the device. It runs in 1280x720 widescreen, close to 60 frames per second, with vibration and analog throttle.

**Beta.** The port was tested on one Smart Pro with SpruceOS 4.7.0. The installer was tested on a PC with simulated cards only,
not yet on other people's cards.

## What you need

- A TrimUI Smart Pro (TG5040) and its card with SpruceOS (tested: 4.7.0). PortMaster comes with Spruce.
- **Your own PC copy of the game**: the CD-ROM or its `.iso`. No game file is included here.
- Windows 10 or 11, about 600 MB free on the card, and internet access.

| Game copy | Works? |
| --- | --- |
| PC, Sold Out re-release | Yes, tested |
| Other PC editions (High Stakes or Road Challenge) | Probably; the installer warns you and lets you choose |
| **PlayStation (PSX)** | **No.** Same name, different program |
| `.bin/.cue`, `.mdf`, `.nrg` | Convert to `.iso` first |

## Install

1. Turn the device off and put its card in the PC.
2. Download the installer (`Instalar.NFS4.no.TrimUI.exe`) from [Releases](../../releases) and run it. It is in English or Portuguese, following Windows.
3. Choose the card and then the ISO, the CD or a folder. The installer checks everything before it copies.
4. Eject the card. On the device, open **PORTS** and then **NFS4 High Stakes**.

The installer never formats the card. Before any change it saves a copy of your saved games on the PC. Run it again to update,
repair or remove the game; if a copy is interrupted, it goes on from where it stopped.

**Windows will show a warning**, because the program has no paid digital signature. Compare its SHA-256 with the one on the
download page, then choose *More info > Run anyway*. You can also build it yourself, below.

The menus of the [Modern Patch](https://veg.by/en/projects/nfs4/), by VEG, are downloaded from its author's site.

Controls, graphics options and manual installation: [port/nfs4hs/README.md](port/nfs4hs/README.md).

## Reporting a problem

Open an issue with your edition of the game, the Spruce version and, if the game opened, `Roms/ports/nfs4hs/log.txt` and
`Roms/ports/nfs4hs/gamedata/nfs4_sdl.log`. Please do not attach game files.

## Build

On Windows with WSL2 (Ubuntu 26.04) and Git Bash. The project notes are in Portuguese: `AGENTS.md` (commands), `STATUS.md`
(what was tested, and where) and `TESTES.md` (fidelity protocol).

```bash
bash tools/setup.sh                  # toolchains and the game source, with our patch
# in WSL, as root: tools/device/env.sh, sdl3.sh, build.sh and pack.sh -> build/port/nfs4hs.zip
bash tools/installer/build.sh        # the installer, with the C# compiler that comes with Windows
```

## License

Our original work is under the [MIT License](LICENSE). It does not cover the recompiled game code, whose rights remain with
their holders: read [NOTICE](NOTICE). Not affiliated with Electronic Arts.
