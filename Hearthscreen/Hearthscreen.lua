--[[ The video window has the link, fade, and lock. This file only keeps the slash names from erroring. ]]

local HS = Hearthscreen

function Hearthscreen_OnCompartmentClick()
  HS.Say("The link, fade, and lock are on the bar above the video.")
end

local function HandleSlash()
  HS.Say("The link, fade, and lock are on the bar above the video.")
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
end)