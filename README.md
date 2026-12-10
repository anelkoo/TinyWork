# Tiny Works

A small, relaxing factory game that can sit in a corner of your screen. Mine ore, build belts and machines, and deliver to the Hub to unlock more. Nothing attacks you and nothing can fail.

**Download:** pick the file for your system from the [latest release](https://github.com/anelkoo/TinyWork/releases/latest). The release page says which file is which.

## Keyboard shortcuts

### Window

| Key | What it does |
|---|---|
| **F7** | Switch between the normal window and the mini window |
| **F8** | Hide or show the game |

F7 and F8 can be changed in Settings. On Windows and on Linux with X11 they work even while another window has the focus. On macOS and on Linux with Wayland they work only while the game has the focus. Many Mac keyboards need **Fn** held down for F7 and F8.

### Building

| Key | What it does |
|---|---|
| **1** to **9**, **0** | Pick one of the first ten hotbar slots |
| **Tab** | Next tier of the building in your hand, or the next logic part |
| **Q** | Build menu with every building |
| **R** | Turn the building in your hand, the copy you are placing, or the building under the mouse |
| **X** | Remove the building under the mouse |
| **Esc** | Put the building away or stop pasting |

### Copy, paste and undo

| Key | What it does |
|---|---|
| Drag with the left mouse (nothing in hand) | Mark an area |
| **Ctrl+C** with an area marked | Copy everything in it |
| **Ctrl+V** | Paste the last copy again |
| **B** | Blueprints |
| **Ctrl+Z** | Undo |
| **Ctrl+Y** or **Ctrl+Shift+Z** | Redo |

On a Mac these use the **Control** key, not Command.

### View and windows

| Key | What it does |
|---|---|
| **W A S D** or arrow keys | Move the camera |
| **H** | Move the camera back to the Hub |
| **V** | Underground view: belts and pipes below the surface |
| **I** | Item book |
| **P** | Stats |
| **Space** | Pause or resume |
| **.** | Advance one step while paused |
| **Esc** | Close the open window, or open and close the menu |

While a window is open, **Esc** is the only game shortcut that works. **F7** and **F8** still work too.

## Mouse

| Action | What it does |
|---|---|
| Left click on ore | Mine it by hand |
| Left click on a building (empty hand) | Open it, or work a lever or button |
| Left click with a building in your hand | Place it |
| Left drag with a belt | Lay a belt line that follows your drag |
| Right click or right drag | Remove buildings. Building costs come back |
| Right click on an empty tile | Put the building in your hand away, or stop pasting |
| Middle drag | Move the camera |
| Mouse wheel | Zoom |

## Good to know

- The game saves by itself every 2 minutes and when you quit. Nothing is earned while the game is closed.
- Speed buttons at the top: 1x, 2x, 4x, pause and single step.
- Building a better tier onto an older one swaps it in place and refunds the old one.
- **Underground belts and pipes:** place the entrance, then a second piece facing the same way. It becomes the exit.

## Logic system

Optional, unlocked with milestone 3 (free in sandbox). All parts share one hotbar slot.

- **Signal Wire:** only wires that touch are connected. Signals go from 0 to 15 and drop by 1 with every wire, so 15 wires after a source the signal is gone.
- **Repeater** reads the wire behind and sends 15 forward if it carries any signal. Click it to set the delay from 1 to 4 (0.1 s each). A Repeater or Comparator pointing into its side locks it: it keeps sending what it sent.
- **Comparator** reads the wire behind it, or how full the building behind it is (empty 0, full 15). It sends that on unless a side signal is stronger. Click it to subtract the side signal instead.
- **Observer** sends a short pulse when the building behind it changes: placed, removed, turned, starting or stopping, items or fluid in or out.
- **Signal Block** always sends 15 into every wire around it.
- **Piston** pushes the buildings in front of it 1 tile on while it gets a signal from behind or a side, up to 12 in a row, with everything inside them. Big buildings and underground pairs don't move. A **Sticky Piston** also pulls the first one back when the signal ends.
- Parts pointing straight into another part pass their signal on without a wire between them.
- **Wire Crossing:** the left-right wire and the up-down wire pass through without touching. Drag a wire straight across another wire line and the crossing is placed for you, like with belts.
- **Sources** send into the wire in front of them (the red arrow): Lever, Button, Item Sensor, Fill Sensor, Hub Sensor and the gates.
- **Item Sensor** reads the belt behind it. **Fill Sensor** reads the building behind it. **Hub Sensor** watches the storage and can stand anywhere.
- **NOT**, **Repeater** and **Delay** read the wire behind. **AND**, **OR** and **XOR** read the wires on both sides. **Latch** is switched on from behind and off from a side.
- Belts, splitters, underground belts, inserters, miners, furnaces, assemblers, refineries and pumps next to a wire only work while it carries a signal. This includes a wire that just runs past.
- **Clock:** run a wire from a NOT gate through a Delay back to the back of the NOT gate.

## Installing on macOS

The Mac version works on Apple Silicon and Intel. It is not notarized by Apple, so macOS blocks it at first. It has not been tested on a real Mac yet.

1. Unzip the download. Keep the `FramesAndSound` folder next to `Tiny Works.app`.
2. Open Terminal, go to the unzipped folder and remove the download block:
   ```sh
   xattr -cr "Tiny Works.app"
   ```
3. Double-click `Tiny Works.app`.

If you hide the game with F8 and bring it back from the Dock, the picture stays frozen until you press F8 again.

## Building from source

You need Godot 4.7.2 (.NET) with export templates and the .NET SDK. `build.ps1` builds every release package on Windows; the comment at the top of the script lists what else it needs.

```powershell
.\build.ps1 -Version 0.1.7
```

Self-test:

```sh
godot --headless --path . -- --selftest
```
