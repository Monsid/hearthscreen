--[[ /hs toggles the video window. ]]

local HS = Hearthscreen

function Hearthscreen_OnCompartmentClick()
  HS.Player.Toggle()
end

local function HandleSlash()
  HS.Player.Toggle()
end

SLASH_HEARTHSCREEN1 = "/hs"
SLASH_HEARTHSCREEN2 = "/hearthscreen"
SLASH_HEARTHSCREEN3 = "/halfscreen"
SlashCmdList.HEARTHSCREEN = HandleSlash
