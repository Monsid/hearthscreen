--[[ Slash commands and load. The list, queue, and player call each other. ]]

local HS = Hearthscreen

function Hearthscreen_Toggle()
  HS.List.Toggle()
end

function Hearthscreen_OnCompartmentClick()
  HS.List.Toggle()
end

local function HandleSlash(msg)
  msg = HS.Trim(msg or "")
  local command = msg:lower()
  if command == "" or command == "show" or command == "toggle" then
    HS.List.Toggle()
    return
  end
  if command == "clear" then
    HS.Queue.Clear()
    return
  end
  if command == "next" then
    HS.Queue.Step(1)
    return
  end
  if command == "prev" then
    HS.Queue.Step(-1)
    return
  end
  if command == "help" then
    HS.Say("/hs opens the list. Click a title to open the player over the game. Drag its bar. /hs next, /hs prev, /hs clear.")
    return
  end
  HS.List.Show()
  HS.Queue.Add(msg)
end

SLASH_HEARTHSCREEN1 = "/hs"
SLASH_HEARTHSCREEN2 = "/hearthscreen"
SLASH_HEARTHSCREEN3 = "/yt"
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
    HS.Say("type /hs. Click a title and the player opens on top. Drag the bar to move it.")
  end
end)
