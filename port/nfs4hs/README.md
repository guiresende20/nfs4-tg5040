# Need for Speed: High Stakes (recompiled) on the TrimUI Smart Pro

(Português: LEIAME.md)

Experimental. Tested on a Smart Pro with SpruceOS 4.7.0. This is a port of the **Windows** game: files from the PlayStation
version do not work.

The easiest way is the Windows installer, which builds everything from your ISO. By hand:

1. Extract the zip into `Roms/ports` on the card (or install it with PortMaster, autoinstall). In Spruce the game shows up in the
   **PORTS** system; the covers join the list after the first time you open one of the two items.
2. Run **NFS4 Diagnostico** first (the diagnostic). It does not need the game: it shows test screens, plays a tone and records
   the buttons for up to 30 seconds (the screen shows which ones are left), then measures the speed in 2 steps of up to 10
   seconds. The result goes to `nfs4hs/diagnostico/`.
3. Copy the `DATA` and `SAVEDATA` folders of the PC game CD to `nfs4hs/gamedata/` and, on top of them, the `data` folder and
   `nfs4.ini` of the Modern Patch (https://veg.by/en/projects/nfs4/). Its `.exe` and `.dll` files are not used.
4. Open **NFS4 High Stakes**. The logs are `nfs4hs/log.txt` and `gamedata/nfs4_sdl.log`.

## Picture

The race fills the whole screen, with more view to the sides. Pick the resolution in the game, in **Options > Graphics**; it is
used from the next race on:

- **1280 x 720** (default): the resolution of the screen, close to 60 frames per second on the Smart Pro.
- **853 x 480**: less sharp and lighter.

Hold **L** and press **Select** to show or hide the frames per second. Start with L: Select alone puts the car back on the road.

The menus (640x480) and split screen stay in 4:3, with black bars at the sides.

### TrimUI graphics options (in the game)

In **Options > Graphics** (main menu or pause), press **X** to open the **TRIMUI** panel. It saves by itself. The filter, MSAA and
the 16:9 HUD start turned off: turn on one at a time and check the speed with the FPS counter.

- **Aniso filter** (`OFF` / `2x` / `4x`): less shimmer on the road far away. Works at once.
- **MSAA** (`OFF` / `2x` / `4x`): smoother edges on cars and poles, from the next race on. It costs a lot of speed.
- **Race HUD** (`4:3` / `16:9`): moves the gauges and the map to the corners of the screen.
- **Vibration** (`OFF` to `100%`): once changed here, it replaces the `vibration` line of `controles.txt`.
- **Analog throttle** (`SOFT` / `NORMAL` / `QUICK`): how far to push the right stick for full throttle: 80%, 60% or 40%. With
  automatic gears, the game only shifts up above 90% throttle.
- **FPS counter**: same as **L + Select**.

## Controls

| Button | Race | Menus |
| --- | --- | --- |
| Left stick | steering | arrows |
| R2 / L2 | throttle / brake and reverse | |
| A | look back | confirm |
| B | handbrake | back |
| X / Y | camera / horn and siren | |
| R / L | gear up / down | |
| D-pad | headlights (up), look to the sides, spike strip (down) | arrows |
| Right stick | **up is throttle, down is brake and reverse**, as far as you push it | |
| L, then right stick | police commands | |
| Select | puts the car back on the road | |
| Start | pause | back |

Change the race actions in the game: **Options > Controllers**. `controles.txt` changes the confirm, back and pause buttons,
the triggers, the dead zone and the vibration; `controls.en.txt` is the same file with English names, and both kinds of name
work. In the police commands, press L with the stick at rest and only then move it.

Putting the device to sleep pauses the race. Force quit: Start + Select.

Language of the panel, messages and diagnostic: `idioma.txt` with `en` or `pt` (Portuguese without the file).
