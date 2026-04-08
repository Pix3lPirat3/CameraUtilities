# Travellers Rest: CameraUtilities

**CameraUtilities** is a BepInEx mod for *Travellers Rest* that allows you to fully customize your camera zoom and hide the game's UI with a simple key press.

## Features

- **Toggle HUD/UI**
  - Instantly hide or show the game's user interface (HUD), perfect for taking clean screenshots or playing immersively. This method disables the UI directly, meaning it won't break if the game updates its menus.
- **Custom Zoom Levels**
  - Zoom in or out as much as you want. The mod synchronizes directly with the game's camera, allowing for smooth, limitless zooming without breaking the graphics.
- **Fully Configurable**
  - Keybinds and zoom levels can be easily changed in the configuration file. No need to recompile the mod to change settings.
- **Clean Screenshots**
  - Take high-quality, uncompressed screenshots without the Steam overlay. Screenshots are saved directly to the game's installation folder and include your current in-game location in the file name. (e.g., "C:\Program Files (x86)\Steam\steamapps\common\Travellers Rest\Windows\Tavern_2026-04-08_20-32-16.png")

## Installation

1. Install [BepInEx (Version 5 or greater)](https://github.com/BepInEx/BepInEx) in your *Travellers Rest* folder.
2. Drop `TravellersRest.CameraUtilities.dll` into the `BepInEx/plugins/` folder.
3. Run the game once to automatically generate the configuration file located at `BepInEx/config/com.pix3lpirat3.camerautilities.cfg`.

## Default Controls

| Action | Default Key | Description |
| :--- | :--- | :--- |
| **Toggle HUD** | `F1` | Hides or shows the user interface. |
| **Zoom In** | `PageUp` | Zooms the camera in. |
| **Zoom Out** | `PageDown` | Zooms the camera out. |
| **Screenshot** | `PrintScreen` | Takes a clean, UI-free screenshot. |

*You can change these controls at any time by editing `com.pix3lpirat3.camerautilities.cfg` in the `BepInEx/config` folder.*
