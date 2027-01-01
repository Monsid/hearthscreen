--[[ /hs, /hearthscreen, and /halfscreen open the half-screen embed. ]]

local HS = Hearthscreen

function Hearthscreen_OnCompartmentClick()
  HS.Player.Toggle()
end

local function HandleSlash(msg)
  msg = HS.Trim(msg or "")
  local command = msg:lower()
  if command == "" or command == "show" or command == "toggle" then
    HS.Player.Toggle()
    return
  end
  if command == "hide" then
    HS.Player.Hide()
    return
  end
  if command == "lock" then
    HS.Player.Show()
    HS.Player.SetLocked(true)
    HS.Say("Locked. The window will not resize.")
    return
  end
  if command == "unlock" then
    HS.Player.Show()
    HS.Player.SetLocked(false)
    HS.Say("Unlocked. Drag the edges, or click outside the window to lock it again.")
    return
  end
  HS.Player.Show()
  HS.Player.SetLink(msg)
end

SLASH_HEARTHSCREEN1 = "/hs"
SLASH_HEARTHSCREEN2 = "/hearthscreen"
SLASH_HEARTHSCREEN3 = "/halfscreen"
SlashCmdList.HEARTHSCREEN = HandleSlash

local events = CreateFrame("Frame")
events:RegisterEvent("ADDON_LOADED")
events:SetScript("OnEvent", function(_, _, name)
  if name ~= HS.ADDON then
    return
  end
  HS.DB()
  if not HearthscreenDB.welcomed then
    HearthscreenDB.welcomed = true
    HS.Say("/hs opens the screen. /hs and a YouTube link plays it there.")
  end
end)
