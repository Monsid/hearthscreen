@echo off
set "EXE=%~dp0Hearthscreen.exe"
reg add "HKCU\Software\Classes\hearthscreen" /ve /d "URL:Hearthscreen" /f >nul
reg add "HKCU\Software\Classes\hearthscreen" /v "URL Protocol" /d "" /f >nul
reg add "HKCU\Software\Classes\hearthscreen\shell\open\command" /ve /d "\"%EXE%\" \"%%1\"" /f >nul
start "" "%EXE%"
