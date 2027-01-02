--[[ /hs toggles the video window. The program itself is started from Windows. ]]

local HS = Hearthscreen
local START_PAGE = "https://cdn.jsdelivr.net/gh/Monsid/hearthscreen@main/web/start.html"

function Hearthscreen_OnCompartmentClick()
  HS.Player.Toggle()
end

local function Help()
  HS.Say("WoW cannot start programs. Double-click Start Hearthscreen in this addon folder once. After that it opens with WoW and quits when WoW quits.")
  HS.Say("/hs shows or hides the window. YT, Twitch and Browser open those sites. Paste a link and press Enter.")
  HS.Say("< and > go back and forward. Opacity fades the window.")
  HS.Say("Click lets the video take clicks. Thru passes them into WoW.")
  HS.Say("Lock keeps the window still. Open lets you move it. Drag the gold bar, or the edges to resize. X closes it.")
end

local prompt
local linkBox

local function SelectLink()
  if not linkBox then
    return
  end
  linkBox:SetText(START_PAGE)
  linkBox:Show()
  linkBox:SetFocus()
  linkBox:HighlightText()
end

local function EnsurePrompt()
  if prompt then
    return prompt
  end

  prompt = CreateFrame("Frame", "HearthscreenStart", UIParent)
  prompt:SetSize(440, 248)
  prompt:SetPoint("CENTER")
  prompt:SetFrameStrata("DIALOG")
  prompt:EnableMouse(true)
  prompt:SetMovable(true)
  prompt:RegisterForDrag("LeftButton")
  prompt:SetScript("OnDragStart", prompt.StartMoving)
  prompt:SetScript("OnDragStop", prompt.StopMovingOrSizing)
  prompt:SetScript("OnShow", SelectLink)
  prompt:Hide()

  local edge = prompt:CreateTexture(nil, "BACKGROUND")
  edge:SetAllPoints()
  edge:SetColorTexture(0.78, 0.62, 0.29, 1)
  edge:SetDrawLayer("BACKGROUND", 0)

  local bg = prompt:CreateTexture(nil, "BACKGROUND")
  bg:SetPoint("TOPLEFT", 2, -2)
  bg:SetPoint("BOTTOMRIGHT", -2, 2)
  bg:SetColorTexture(0.09, 0.07, 0.04, 0.96)
  bg:SetDrawLayer("BACKGROUND", 1)

  local title = prompt:CreateFontString(nil, "ARTWORK", "GameFontNormalLarge")
  title:SetPoint("TOP", 0, -16)
  title:SetText("WoW cannot start it")

  local body = prompt:CreateFontString(nil, "ARTWORK", "GameFontHighlight")
  body:SetPoint("TOP", 0, -44)
  body:SetWidth(400)
  body:SetJustifyH("CENTER")
  body:SetText("The game blocks that, which is why the chat line did nothing. Double-click Start Hearthscreen in Interface\\AddOns\\Hearthscreen once. After that it opens with WoW.\n\nOr press Ctrl+C and paste this into your browser, then click Open.")

  linkBox = CreateFrame("EditBox", nil, prompt)
  linkBox:SetSize(400, 24)
  linkBox:SetPoint("BOTTOM", 0, 52)
  linkBox:SetAutoFocus(false)
  linkBox:SetFontObject("ChatFontNormal")
  linkBox:SetTextInsets(8, 8, 0, 0)
  linkBox:SetScript("OnEscapePressed", function(self)
    self:ClearFocus()
  end)
  linkBox:SetScript("OnEditFocusGained", function(self)
    self:HighlightText()
  end)
  linkBox:SetScript("OnMouseUp", function(self)
    self:HighlightText()
  end)
  local boxBg = linkBox:CreateTexture(nil, "BACKGROUND")
  boxBg:SetAllPoints()
  boxBg:SetColorTexture(0, 0, 0, 1)

  local again = CreateFrame("Button", nil, prompt, "UIPanelButtonTemplate")
  again:SetSize(120, 24)
  again:SetPoint("BOTTOM", -128, 16)
  again:SetText("Select link")
  again:SetScript("OnClick", SelectLink)

  local later = CreateFrame("Button", nil, prompt, "UIPanelButtonTemplate")
  later:SetSize(110, 24)
  later:SetPoint("BOTTOM", 0, 16)
  later:SetText("Not now")
  later:SetScript("OnClick", function()
    prompt:Hide()
  end)

  local quiet = CreateFrame("Button", nil, prompt, "UIPanelButtonTemplate")
  quiet:SetSize(120, 24)
  quiet:SetPoint("BOTTOM", 128, 16)
  quiet:SetText("Don't ask")
  quiet:SetScript("OnClick", function()
    HS.DB().quiet = true
    prompt:Hide()
  end)

  return prompt
end

function HS.AskToStart()
  EnsurePrompt():Show()
end

local function HandleSlash(text)
  text = HS.Trim(text or ""):lower()
  if text == "help" or text == "?" then
    Help()
    return
  end
  if text == "start" or text == "open" then
    HS.AskToStart()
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
  HS.Say("Ready. /hs shows the window. Double-click Start Hearthscreen in the addon folder once.")
  if not HS.DB().quiet then
    HS.AskToStart()
  end
end)