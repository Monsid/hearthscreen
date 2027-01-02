--[[ Tiny corner mark so /hs can show and hide the video window. No panel. ]]

local HS = Hearthscreen
HS.Player = HS.Player or {}

local marker
local ticks = {}
local data
local ui
local open = true
local place = 0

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
  marker:SetSize(94, 10)
  marker:SetPoint("BOTTOMRIGHT", UIParent, "BOTTOMRIGHT", 0, 0)
  marker:EnableMouse(false)
  if marker.SetIgnoreParentAlpha then
    marker:SetIgnoreParentAlpha(true)
  end

  local bg = marker:CreateTexture(nil, "BACKGROUND")
  bg:SetAllPoints()
  bg:SetColorTexture(0, 0, 0, 1)

  ui = marker:CreateTexture(nil, "ARTWORK")
  ui:SetSize(10, 10)
  ui:SetPoint("BOTTOMLEFT", marker, "BOTTOMLEFT", 0, 0)
  ui:SetColorTexture(0, 0, 0, 1)

  local x = 12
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
  data:SetPoint("BOTTOMLEFT", marker, "BOTTOMLEFT", 84, 0)
end

local function Shown(name)
  local frame = _G[name]
  return frame and frame.IsShown and frame:IsShown()
end

local function UiPlace()
  if Shown("WorldMapFrame") or Shown("CinematicFrame") or Shown("MovieFrame") then
    return 2
  end
  local panels = {
    "CharacterFrame",
    "QuestFrame",
    "GossipFrame",
    "QuestLogFrame",
    "QuestLogPopupDetailFrame",
    "SpellBookFrame",
    "PlayerSpellsFrame",
    "FriendsFrame",
    "CommunitiesFrame",
    "CollectionsJournal",
    "EncounterJournal",
    "PVEFrame",
    "MerchantFrame",
    "BankFrame",
    "GuildBankFrame",
    "MailFrame",
    "AuctionHouseFrame",
    "ProfessionsFrame",
    "ClassTalentFrame",
    "AchievementFrame",
    "WardrobeFrame",
    "DressUpFrame",
    "InspectFrame",
    "TradeSkillFrame",
    "MacroFrame",
    "GameMenuFrame",
    "SettingsPanel",
    "TaxiFrame",
    "TradeFrame",
  }
  for i = 1, #panels do
    if Shown(panels[i]) then
      return 1
    end
  end
  return 0
end

local function Paint()
  HideOld()
  Ensure()
  data:SetColorTexture(open and 1 or 0, open and 1 or 0, open and 1 or 0, 1)
  if place == 2 then
    ui:SetColorTexture(0, 0, 1, 1)
  elseif place == 1 then
    ui:SetColorTexture(0, 1, 0, 1)
  else
    ui:SetColorTexture(0, 0, 0, 1)
  end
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
local wait = 0
events:RegisterEvent("ADDON_LOADED")
events:RegisterEvent("PLAYER_ENTERING_WORLD")
events:SetScript("OnUpdate", function(_, elapsed)
  wait = wait + elapsed
  if wait < 0.2 then
    return
  end
  wait = 0
  local nextPlace = UiPlace()
  if nextPlace ~= place then
    place = nextPlace
    Paint()
  end
end)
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
