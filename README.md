# BOXROOM Room Size

Set the buildable plot size directly on **Name Your Room**, above **Create**. Enter a positive whole number for the tiles per side. The default is 32 × 32. The starter room is centered on the plot when it fits. If it cannot fit, the room opens with an empty floor and a centered spawn. Small plots warn about limited space. Large plots warn about memory and performance because BOXROOM tracks every tile, including empty ones. A requested size fails if the engine cannot represent it or the grid cannot be allocated safely.

The new-room dialog shows size warnings when you pause typing. If you click **Create** before the warning has appeared, the dialog shows it briefly before continuing.

For an existing local room, open **Mods → Mod Settings → Room Size → Resize** and pick a preset or **Custom size**. BOXROOM saves and reloads the room when the resize succeeds. The room layout and furniture keep their coordinates, so expansion adds space at the north and east edges. Shrinking checks the full bounds of placed furniture and objects, including cases where an object’s center fits but its model crosses the edge. It also checks built or painted tiles, doors, windows, and the player’s position. A backup named `RoomState.json.before-room-resize-*.bak` sits next to the room's save after a successful resize.

Keep Room Size installed when loading a custom-size save. Unmodded BOXROOM expects a 32 × 32 plot and can fall back to a default layout when it encounters a different size. You can switch back to 32 × 32 in the mod when all existing content fits.

## Install

In BoxMate, install **BOXROOM Room Size** from the official catalogue. BoxMate installs the required ModsPanel dependency automatically.

For manual installation, close BOXROOM and extract the GitHub release ZIP into the BOXROOM folder. It places `Boxroom_RoomSize.dll` in `Mods`. Manual installs require MelonLoader 0.7.0 or later and ModsPanel 2.7.8 or later.

## Build

Build against your BOXROOM installation with ModsPanel already installed:

```powershell
dotnet build -c Release "-p:GamePath=C:/Games/BOXROOM"
```

The DLL is written to `bin/Release/netstandard2.1/Boxroom_RoomSize.dll`.
