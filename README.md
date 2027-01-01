# Hearthscreen

The video plays in a Windows app, not in the addon. `overlay/` is that app. It attaches to **Wow.exe** only: while Warcraft is the window in front, the video sits on top of it. Alt-tab to anything else and the video hides. It does not stay on top of other programs.

Build and run it from [overlay/README.md](overlay/README.md). Paste the YouTube link into its bar and press Enter.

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
