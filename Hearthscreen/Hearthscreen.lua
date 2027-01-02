--[[ /hs toggles the video window. The program itself is started from Windows. ]]

local HS = Hearthscreen

function Hearthscreen_OnCompartmentClick()
  HS.Player.Toggle()
end

local function ScriptFile(blob)
  if type(blob) ~= "string" or blob == "" then
    return nil
  end
  blob = blob:gsub("/", "\\")
  return blob:match("(%a:\\.-\\Interface\\AddOns\\Hearthscreen\\Hearthscreen%.lua)")
    or blob:match("(Interface\\AddOns\\Hearthscreen\\Hearthscreen%.lua)")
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
  local script_path = ScriptFile(blob) or "Interface\\AddOns\\Hearthscreen\\Hearthscreen.lua"
  local script_dir = script_path:match("^(.*\\)") or "Interface\\AddOns\\Hearthscreen\\"
  return script_dir .. "Hearthscreen.exe"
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
  prompt:SetSize(760, 196)
  prompt:SetPoint("CENTER")
  prompt:SetFrameStrata("DIALOG")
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

  local body = prompt:CreateFontString(nil, "ARTWORK", "GameFontHighlight")
  body:SetPoint("TOP", 0, -18)
  body:SetWidth(720)
  body:SetJustifyH("CENTER")
  body:SetText("This addon uses an overlay, which Blizzard will not allow to open without your input. To continue, please go to this address and run Hearthscreen.exe. Hearthscreen.exe will start up on its own next time.")

  pathBox = CreateFrame("EditBox", nil, prompt)
  pathBox:SetSize(720, 28)
  pathBox:SetPoint("BOTTOM", 0, 46)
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
    prompt:Hide()
  end)

  local quiet = CreateFrame("Button", nil, prompt, "UIPanelButtonTemplate")
  quiet:SetSize(120, 24)
  quiet:SetPoint("BOTTOM", 70, 14)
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
  if not HS.DB().quiet then
    HS.AskToStart()
  end
end)
