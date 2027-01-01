# Hearthscreen

The video plays in `overlay\Hearthscreen.exe`. No SDK. In PowerShell, from the `overlay` folder: `.\Hearthscreen.exe`. It sits on Warcraft only while that window is in front, and hides when you alt-tab. Paste the YouTube link into its bar and press Enter.

The addon (`/hs`) is still the in-game list. The game itself cannot draw the stream.

## Install

1. Copy the `Hearthscreen` folder into AddOns:
   - Midnight: `World of Warcraft/_retail_/Interface/AddOns/Hearthscreen`
   - Forever: that client's `Interface/AddOns`
2. Restart, or `/reload`.
3. Enable **Hearthscreen** if it is off.

The folder name must stay `Hearthscreen`.

### If the game says the addon is out of date

```
/dump select(4, GetBuildInfo())
```

Put that number on `## Interface:` in the matching toc (`Hearthscreen_Standard.toc` for Midnight, `Hearthscreen_Forever.toc` or `Hearthscreen_Camelot.toc` for Forever), then `/reload`.

## Use it

| Command | What it does |
| --- | --- |
| `/hs` | Show or hide the list |
| `/hs https://youtu.be/…` | Add a link and open the player on top |
| `/hs next` | Next title, player stays on top |
| `/hs prev` | Previous title |
| `/hs clear` | Empty the queue and close the player |
| `/hs help` | Short reminder |

Click a row. The player opens over the game with that address focused.

## Layout

```
Hearthscreen/
  Hearthscreen.toc
  Hearthscreen_Standard.toc
  Hearthscreen_Forever.toc
  Hearthscreen_Camelot.toc
  Core.lua
  Queue.lua
  Player.lua
  List.lua
  Hearthscreen.lua
```

Saved variables: `HearthscreenDB` (queue, list position, player position).
