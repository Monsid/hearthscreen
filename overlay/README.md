# Hearthscreen overlay

A Windows window that plays a YouTube link **only while Warcraft is the window in front**. Alt-tab away and it hides. It does not stay on top of other programs.

WoW in windowed mode, or borderless windowed. Exclusive fullscreen will cover it.

## Run

You do not need the .NET SDK. From this folder:

```
.\Hearthscreen.exe
```

The app finds the in-game player by the colored dots on its four corners and sits the video on the black area. Drag that in-game window and the video follows. Update the addon (`Player.lua`) and `/reload`, or the dots are not there and the video will not lock on.
