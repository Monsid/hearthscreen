--[[ /hs toggles the video window. The program itself is started from Windows. ]]

local HS = Hearthscreen

function Hearthscreen_OnCompartmentClick()
  HS.Player.Toggle()
end

local function GameFolder()
  local id = WOW_PROJECT_ID
  local _, _, _, interfaceVersion = GetBuildInfo()
  if id == (WOW_PROJECT_CAMELOT or 18) or interfaceVersion == 16001 then
    return "_forever_"
  end
  if WOW_PROJECT_MAINLINE and id == WOW_PROJECT_MAINLINE then
    return "_retail_"
  end
  if WOW_PROJECT_CLASSIC and id == WOW_PROJECT_CLASSIC then
    return "_classic_era_"
  end
  return "_classic_"
end

local function ExePath()
  local blob = ""
  if type(debug) == "table" and type(debug.getinfo) == "function" then
    local ok, info = pcall(debug.getinfo, 1, "S")
    if ok and type(info) == "table" then
      blob = tostring(info.source or "") .. "\n" .. tostring(info.short_src or "") .. "\n"
    end
  end
  if type(debugstack) == "function" then
    blob = blob .. (debugstack(1, 25, 20) or "")
  end
  blob = blob:gsub("/", "\\")
  local leaked = blob:match("(%a:\\.-\\Interface\\AddOns\\Hearthscreen)\\")
  if leaked then
    return leaked .. "\\Hearthscreen.exe"
  end
  return "C:\\Program Files (x86)\\World of Warcraft\\" .. GameFolder() .. "\\Interface\\AddOns\\Hearthscreen\\Hearthscreen.exe"
end

local function Help()
  HS.Say("This addon uses an overlay. Blizzard will not open it without you. Run " .. ExePath() .. " once. It starts on its own next time.")
  HS.Say("/hs shows or hides the window. YT, Twitch and Browser open those sites. Paste a link and press Enter.")
  HS.Say("< and > go back and forward. Opacity fades the window.")
  HS.Say("Click lets the video take clicks. Thru passes them into WoW.")
  HS.Say("Lock keeps the window still. Open lets you move it. Drag the gold bar, or the edges to resize. X closes it.")
end

local prompt
local pathBox

local function ShowPath()
  if not pathBox then
    return
  end
  pathBox:SetText(ExePath())
  pathBox:SetTextColor(1, 0.92, 0.7)
  pathBox:SetCursorPosition(0)
end

local function EnsurePrompt()
  if prompt then
    return prompt
  end

  prompt = CreateFrame("Frame", "HearthscreenStart", UIParent)
  prompt:SetSize(760, 248)
  prompt:SetPoint("CENTER")
  prompt:SetFrameStrata("FULLSCREEN_DIALOG")
  prompt:SetFrameLevel(100)
  prompt:EnableMouse(true)
  prompt:SetMovable(true)
  prompt:RegisterForDrag("LeftButton")
  prompt:SetScript("OnDragStart", prompt.StartMoving)
  prompt:SetScript("OnDragStop", prompt.StopMovingOrSizing)
  prompt:SetScript("OnShow", ShowPath)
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
  title:SetText("Hearthscreen")
  title:SetTextColor(0.94, 0.76, 0.38)

  local rule = prompt:CreateTexture(nil, "ARTWORK")
  rule:SetPoint("TOP", title, "BOTTOM", 0, -8)
  rule:SetSize(180, 1)
  rule:SetColorTexture(0.78, 0.62, 0.29, 0.95)

  local body = prompt:CreateFontString(nil, "ARTWORK", "GameFontHighlight")
  body:SetPoint("TOP", rule, "BOTTOM", 0, -12)
  body:SetWidth(700)
  body:SetJustifyH("CENTER")
  body:SetText("Blizzard will not start the overlay for you. Run Hearthscreen.exe from this folder once. It starts on its own next time. When it is running, the video window opens for you. Type /hs if you do not see it.")

  pathBox = CreateFrame("EditBox", nil, prompt)
  pathBox:SetSize(720, 28)
  pathBox:SetPoint("BOTTOM", 0, 48)
  pathBox:SetAutoFocus(false)
  pathBox:SetFontObject(GameFontHighlight)
  pathBox:SetTextColor(1, 0.92, 0.7)
  pathBox:SetTextInsets(8, 8, 6, 6)
  pathBox:SetScript("OnEscapePressed", function(self)
    self:ClearFocus()
  end)
  pathBox:SetScript("OnEditFocusGained", function(self)
    self:HighlightText()
  end)
  pathBox:SetScript("OnMouseUp", function(self)
    self:HighlightText()
  end)
  local boxBg = pathBox:CreateTexture(nil, "BACKGROUND")
  boxBg:SetAllPoints()
  boxBg:SetColorTexture(0, 0, 0, 1)

  local close = CreateFrame("Button", nil, prompt, "UIPanelButtonTemplate")
  close:SetSize(110, 24)
  close:SetPoint("BOTTOM", -64, 14)
  close:SetText("Close")
  close:SetScript("OnClick", function()
    HS.DB().prompted = true
    prompt:Hide()
  end)

  local quiet = CreateFrame("Button", nil, prompt, "UIPanelButtonTemplate")
  quiet:SetSize(120, 24)
  quiet:SetPoint("BOTTOM", 70, 14)
  quiet:SetText("Don't ask")
  quiet:SetScript("OnClick", function()
    HS.DB().quiet = true
    HS.DB().prompted = true
    prompt:Hide()
  end)

  return prompt
end

function HS.AskToStart()
  HS.Player.Show()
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
  if greeted or HS.DB().prompted then
    greeted = true
    return
  end
  greeted = true
  if C_Timer and C_Timer.After then
    C_Timer.After(1.5, function()
      if not HS.DB().prompted then
        HS.AskToStart()
      end
    end)
  else
    HS.AskToStart()
  end
end)
