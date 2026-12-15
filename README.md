# MDRG (My Dystopian Robot Girlfriend) Analyzer and Editor

**Read this first:** You must **export** your save from the game before this program can open it. See "Usage" below.

## Requirements

- OS: 64-bit Windows 10 or newer (Linux and Mac: see below)
- CPU: 1 gigahertz (GHz) or faster processor or SoC
- RAM: 512 MB or more free
- GPU: Any
- Space: About 32.5 MB (WIN-64), 27.7 MB (LINUX-64), 33.3 MB (OSX-ARM64), not counting the .NET Runtime or the instruction video
- Screen: 1072 x 620 or larger recommended

**You need to install:** [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)

---

## Usage

1. **In the game**, go to the Main Menu, press "Load", and **export** your save. Remember where you put it. Your saves are no longer fully stored anywhere by itself!
2. Extract the program from the archive ([how to unzip](https://support.microsoft.com/en-us/windows/experience/storage-filemanagement/zip-and-unzip-files)).
3. Open the program.
4. Click "File..." -> "Load File..." and pick your exported save.
5. In the "Info" tab, select your Save Slot. **This is important!** It worked if the Game Version appears at the bottom of the window.
6. Done. You may now check the other tabs to find your game info.

If you edited the save, import it back into the game through the same "Load" menu.

The Websites and Achievements lists are hidden at first to avoid spoilers. Press the button on the tab to show them.

---

## How do I edit my save?

There is also a [video guide](Instruction-Video.mp4). If it looks a little different from your program, it shows an older version.

Follow every step.

### Step 1 - Export your save from the game

From the game's Main Menu, press "Load" and export the save you want to edit.

### Step 2 - Load it into MDRG Analyzer

1. Open MDRG Analyzer.
2. Click "File..." at the top left.
3. Click "Load File...".
4. Go to the folder where you exported your save. This is usually your `Documents` folder (`C:\Users\YourUsername\Documents`). Replace `YourUsername` with your own username.
5. Select your save and press "Open". It is usually named something like `saved-on-2026-04-20-at-12-34-56.mdrg`.

**WARNING: Do not use the files inside `C:\Users\YourUsername\AppData\LocalLow\IncontinentCell\My Dystopian Robot Girlfriend\Saves`!** Since game version 0.90, those are **not** usable by MDRG Analyzer. Files ending in `.mdrgslot` have not been exported and **do not work!**

6. In the "Info" tab, you will see several round buttons. These are your save slots. Select the one you want to edit.
7. Check that the "Save Slot" box at the bottom shows the slot you wanted.

### Step 3 - Unlock editing and make a backup

1. Open the "Save Editing" tab.
2. Read the warning, then tick "I acknowledge and understand [...]".
3. Press **"Create Backup"**. This puts a copy named like `save_backup_1.mdrg` in the same folder as your save.

### Step 4 - Change values

1. Go to the other tabs ("Player Info", "Bot Info", "Misc Info", "Websites", "Achievements").
2. Change what you want. Only change things you understand. Wrong values can break your save.
3. Numbers must stay numbers.

The Save Slot, Game Time, formatted times, rent text and weekday are only for reading. Changing them does nothing.

**Do not switch to another save slot before saving, or your changes will be lost.**

### Step 5 - Save

1. Go back to the "Save Editing" tab.
2. Press **"Save (Overwrites current save!)"**. This cannot be undone without your backup.

### Step 6 - Load it in the game

1. Start the game.
2. Press "Load Game" in the Main Menu.
3. Press "From File" at the bottom of the popup.
4. Select the save file you edited and press "Open".
5. Press "Load" on the save slot you edited.
6. Check that your changes are there.

That's it! If something is wrong, import your backup file the same way.

---

## Linux

Linux support is in active development.

You may need to mark the file as executable first. Open a terminal in the program's folder and run these **two** commands, one at a time:

```
chmod +x "MDRG Analyzer Multi-Platform"
./"MDRG Analyzer Multi-Platform"
```

---

## Mac

Mac is being developed for, but **cannot be tested**. Please use the Quick Links below to report bugs and help out Mac development.

---

## Quick Links

- [GitHub repository](https://github.com/Wehrmachtserdbeere/MDRG-Analyzer)
- [Latest version](https://github.com/Wehrmachtserdbeere/MDRG-Analyzer/releases/latest)
- [Report bugs](https://github.com/Wehrmachtserdbeere/MDRG-Analyzer/issues)
- [Suggest things](https://github.com/Wehrmachtserdbeere/MDRG-Analyzer/discussions/categories/ideas)

---

## Frequently Asked Questions

### How do I open an Autosave?

It is not supported directly, but you can do it like this:

1. **Back up** your exported save file.
2. Open the save file in a text editor.
3. The file is in JSON format. If everything is on one line, use a "JSON Beautifier" to make it readable.
4. Your saves are inside `"saves": []`. Your autosaves are inside `"autoSaves": []`.
5. Every save is surrounded by two curly brackets: `{ }`. Remember this!
6. Copy one save from `"autoSaves": []`, **including** its curly brackets. A save has things like `"slot": 0,` and `"_time": 12345678900,`.
7. Paste it inside `"saves": []`, after the other saves. Put a comma between it and the save before it. It should look like the other saves, except that it has `"notes": "AutoSave"` in it.
8. Change its `"slot":` to a free slot. Example: if you already have `"slot": 0,` and `"slot": 1,`, use `"slot": 2,`.
9. Start the game and load the slot to make sure it works.
10. Close the game, open MDRG Analyzer, and choose your slot.
11. You can now view and edit your autosave.

### "Rent in" is empty or Weekday is "Unknown"

You saved too early in your game, or at a point where the rent date is empty. Save at a later point. If it is still empty, contact me on the MDRG Discord or open a GitHub Issue with your save file attached.

### Bot name or Player name is empty

You saved too early. Wait until you have named your bot and yourself.

**Save editing in this state will create bugs that neither I nor Sheep will help you with!** If you still do it, you take all the risk and agree not to ask for help with that save.

### I get an error when loading my save!

Your save file may be damaged. Open it with a JSON Beautifier and check the `"savedata"` part. If it is a massive wall of text and symbols, it is probably fine. If there is nothing there, the save may be corrupted. Export it again.

If it still fails, ask on the [Discord Server](https://discord.com/invite/SwpQUFWreW).

For any other error, use the [Discord Server](https://discord.com/invite/SwpQUFWreW) or open an [Issue](https://github.com/Wehrmachtserdbeere/MDRG-Analyzer/issues).

---

## How do I make my own theme?

Themes are JSON files. After running the program once, check `.\themes\Default.mdrg_theme` as your basis. Include:

- English, German, Chinese, Japanese, Spanish and Portuguese names
- Background Alpha, Red, Green and Blue `(0 to 255)`
- Foreground Alpha, Red, Green and Blue `(0 to 255)`

Please add translations. If a non-English name is empty or missing, the English one is used. If `NameEN` is empty, English shows "Unknown".

Put your file, ending in `.mdrg_theme`, into the `themes` folder next to the program, then restart it.

---

## I built this myself and get errors (Visual Studio)

Build instructions are in [Build-Instructions.txt](Build-Instructions.txt).

Have you changed any code? If yes, check your changes first.

If not:

1. Click **Build** -> **Rebuild Solution** and run again.
2. Still failing while running in Debug? Click **Debug** -> **Options...**, tick **Enable Just My Code**, then rebuild and run.

---

## What resources does this use?

Tested with MDRG Analyzer 2.0.0 (Windows x64) on an AMD Ryzen 9 9950X3D (32 threads), NVIDIA GeForce RTX 5070 Ti and AMD Radeon integrated graphics.

|         | Idle   | In use (average) | In use (highest) |
|---------|--------|------------------|------------------|
| RAM     | 76 MB  | 229 MB           | 270 MB           |
| CPU     | 0.0%   | 0.5%             | 3.1%             |
| GPU     | 0.0%   | 0.1%             | 1.0%             |

- GPU memory: up to 92 MB
- Threads: up to 86

Usage will vary between computers.

To run this test yourself (Windows), start the program, then run this in the folder containing `Measure-Usage.ps1`:

```
powershell -ExecutionPolicy Bypass -File .\Measure-Usage.ps1
```