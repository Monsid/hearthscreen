# Hearthscreen

World of Warcraft addon. `/hs` opens the list. Click a title and the player window opens on top of the game, takes focus, and drags.

The files call each other. `List.lua` asks `Queue.lua` to select a row. `Queue.lua` calls `Player.lua`, which shows `HearthscreenPlayer` at `DIALOG` strata (above the game). Drag the bar. Escape or X closes it.

The client will not paint a YouTube stream inside that frame. The window is the focused player over the game, and the address in it is selected so you can copy it.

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
