--[[ /hs toggles the video window. /hs help prints the controls. ]]

local HS = Hearthscreen

function Hearthscreen_OnCompartmentClick()
  HS.Player.Toggle()
end

local function Help()
  HS.Say("Hearthscreen opens with WoW and quits when WoW quits. /hs, /hearthscreen or /halfscreen shows or hides the window. /hs help shows this.")
  HS.Say("YT, Twitch and Browser open those sites. Paste a link and press Enter.")
  HS.Say("< and > go back and forward. Opacity fades the window.")
  HS.Say("Click lets the video take clicks. Thru passes them into WoW.")
  HS.Say("Lock keeps the window still. Open lets you move it. Drag the gold bar, or the edges to resize. X closes it.")
end

local function HandleSlash(text)
  text = HS.Trim(text or ""):lower()
  if text == "help" or text == "?" then
    Help()
    return
  end
  HS.Player.Toggle()
end

SLASH_HEARTHSCREEN1 = "/hs"
SLASH_HEARTHSCREEN2 = "/hearthscreen"
SLASH_HEARTHSCREEN3 = "/halfscreen"
SlashCmdList.HEARTHSCREEN = HandleSlash

local greeted = false
local greet = CreateFrame("Frame")
greet:RegisterEvent("PLAYER_ENTERING_WORLD")
greet:SetScript("OnEvent", function()
  if greeted then
    return
  end
  greeted = true
  HS.Say("Ready. Hearthscreen opens with WoW. /hs shows the window. /hs help lists the controls.")
end)