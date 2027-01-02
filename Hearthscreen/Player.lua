--[[ Tiny corner mark so /hs can show and hide the video window. No panel. ]]

local HS = Hearthscreen
HS.Player = HS.Player or {}

local marker
local ticks = {}
local data
local open = true

local function HideOld()
  local old = _G.HearthscreenFrame
  if not old then
    return
  end
  old:Hide()
  old:SetAlpha(0)
  old:EnableMouse(false)
end

local function Ensure()
  if marker then
    return
  end

  marker = CreateFrame("Frame", nil, UIParent)
  marker:SetFrameStrata("TOOLTIP")
  marker:SetSize(82, 10)
  marker:SetPoint("BOTTOMRIGHT", UIParent, "BOTTOMRIGHT", 0, 0)
  marker:EnableMouse(false)
  if marker.SetIgnoreParentAlpha then
    marker:SetIgnoreParentAlpha(true)
  end

  local bg = marker:CreateTexture(nil, "BACKGROUND")
  bg:SetAllPoints()
  bg:SetColorTexture(0, 0, 0, 1)

  local x = 0
  for i = 1, 6 do
    local tick = marker:CreateTexture(nil, "ARTWORK")
    tick:SetSize(6, 10)
    tick:SetPoint("BOTTOMLEFT", marker, "BOTTOMLEFT", x, 0)
    if i % 2 == 1 then
      tick:SetColorTexture(1, 0, 0, 1)
    else
      tick:SetColorTexture(0, 1, 1, 1)
    end
    ticks[i] = tick
    x = x + 12
  end

  data = marker:CreateTexture(nil, "OVERLAY")
  data:SetSize(10, 10)
  data:SetPoint("BOTTOMLEFT", marker, "BOTTOMLEFT", 72, 0)
end

local function Paint()
  HideOld()
  Ensure()
  data:SetColorTexture(open and 1 or 0, open and 1 or 0, open and 1 or 0, 1)
  marker:Show()
end

function HS.Player.SetOpen(value)
  open = value and true or false
  HS.DB().open = open
  Paint()
end

function HS.Player.Toggle()
  HS.Player.SetOpen(not open)
end

function HS.Player.Show()
  HS.Player.SetOpen(true)
end

function HS.Player.Hide()
  HS.Player.SetOpen(false)
end

function HS.Player.SetLocked()
end

function HS.Player.SetLink()
end

local events = CreateFrame("Frame")
events:RegisterEvent("ADDON_LOADED")
events:RegisterEvent("PLAYER_ENTERING_WORLD")
events:SetScript("OnEvent", function(_, event, name)
  if event == "ADDON_LOADED" and name ~= HS.ADDON then
    return
  end
  local saved = HS.DB().open
  if type(saved) == "boolean" then
    open = saved
  end
  Paint()
end)
