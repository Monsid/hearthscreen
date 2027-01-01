# Hearthscreen

A YouTube queue for **World of Warcraft** (Midnight retail and Forever) that lives on the **same screen** as the game.

Blizzard does not let addons embed a browser, a webview, or a video stream. That is a client limit, not a missing setting, and it is the same on Midnight and on Forever. Hearthscreen does the two things that *are* possible:

1. **This addon** keeps a queue inside the game (`/hs`, or the addon compartment button).
2. **The Hearthscreen player** is the YouTube window. The list stays on the page. Click a video and a small window pops up. Drag the bar at the top of that window to move it over the game. Close it with the X.

## Install

1. Download this repo and copy the `Hearthscreen` folder into your client's AddOns directory:
   - Midnight (retail): `World of Warcraft/_retail_/Interface/AddOns/Hearthscreen`
   - Forever: the `Interface/AddOns` folder of the Forever client
2. Restart the game, or `/reload`.
3. Enable **Hearthscreen** on the AddOns list if it is not already on.

The folder name must stay `Hearthscreen`. It has to match the `.toc` file.

### If the game says the addon is out of date

In game, run:

```
/dump select(4, GetBuildInfo())
```

Put that number on the `## Interface:` line of the `.toc` that matches your client (`Hearthscreen_Standard.toc` for Midnight, `Hearthscreen_Forever.toc` or `Hearthscreen_Camelot.toc` for Forever), then `/reload`.

## Use it

| Command | What it does |
| --- | --- |
| `/hs` | Show or hide the queue window |
| `/hs https://youtu.be/…` | Add a video or playlist link |
| `/yt <link>` | Same thing |
| `/hs export` | Highlight the queue so you can Ctrl+C it |
| `/hs clear` | Empty the queue |
| `/hs help` | Short reminder |

Click a row to put that one link in the box, ready to copy.

The export looks like this:

```
HS1
v|dQw4w9WgXcQ|Title
p|PLxxxxxxxx|Playlist title
```

Paste that into **Import** in the Hearthscreen player.

## One screen

1. In game: System menu → Windowed, or Windowed Fullscreen.
2. Open the Hearthscreen player in a browser.
3. Snap Warcraft to one half of the monitor and the player to the other. Windows: Win+Left and Win+Right.
4. Or use **Float over the game** in the player, when the browser allows a picture window.

The addon never opens a website by itself. The game will not let it.

## Layout

```
Hearthscreen/
  Hearthscreen.toc            fallback, Midnight + Forever interface numbers
  Hearthscreen_Standard.toc   Midnight / retail
  Hearthscreen_Forever.toc    Forever
  Hearthscreen_Camelot.toc    Forever (Camelot is the internal name)
  Hearthscreen.lua
```

Saved variables: `HearthscreenDB` (the queue and the window position).
