# Hearthscreen overlay

A Windows window that plays a YouTube link **only while `Wow.exe` is the game in front**. It does not stay on top of anything else. Alt-tab away and it hides. Come back to Warcraft and it is over the game again.

WoW in windowed mode, or borderless windowed. Exclusive fullscreen will cover it.

## Run

You need the [.NET 8 desktop runtime](https://dotnet.microsoft.com/download/dotnet/8.0) and the Edge WebView2 runtime (already on Windows 11).

```
cd overlay
dotnet publish -c Release -r win-x64 --self-contained false -o publish
publish\Hearthscreen.exe
```

Or pass a link: `Hearthscreen.exe https://youtu.be/liYQ9-yjzLk`

Paste a link in the bar and press Enter. Drag the gold bar. Drag the corner to resize. The window stays inside the Warcraft window.
