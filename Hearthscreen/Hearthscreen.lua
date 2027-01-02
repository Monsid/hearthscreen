--[[ /hs toggles the video window. /hs start asks Windows to open the file. ]]

local HS = Hearthscreen
local START_PAGE = "https://cdn.jsdelivr.net/gh/Monsid/hearthscreen@main/web/start.html"

function Hearthscreen_OnCompartmentClick()
  HS.Player.Toggle()
end

local function Help()
  HS.Say("Hearthscreen opens with WoW and quits when WoW quits. /hs shows or hides the window. /hs start asks Windows to open it.")
  HS.Say("YT, Twitch and Browser open those sites. Paste a link and press Enter.")
  HS.Say("< and > go back and forward. Opacity fades the window.")
  HS.Say("Click lets the video take clicks. Thru passes them into WoW.")
  HS.Say("Lock keeps the window still. Open lets you move it. Drag the gold bar, or the edges to resize. X closes it.")
end

local prompt

local function Launch()
  if os and os.execute then
    pcall(os.execute, 'start "" "hearthscreen://start"')
  end
  if type(LaunchURL) == "function" then
    pcall(LaunchURL, "hearthscreen://start")
  end
  if C_ExternalEventURL and type(C_ExternalEventURL.LaunchURL) == "function" then
    pcall(C_ExternalEventURL.LaunchURL, "hearthscreen://start")
  end
  if StaticPopup_Show then
    StaticPopup_Show("BROWSER_URL", nil, nil, START_PAGE)
  else
    HS.Say("|cffE0B15A|Hurl:" .. START_PAGE .. "|h[Click to start Hearthscreen]|h|r")
  end
end

local function EnsurePrompt()
  if prompt then
    return prompt
  end

  prompt = CreateFrame("Frame", "HearthscreenStart", UIParent)
  prompt:SetSize(380, 168)
  prompt:SetPoint("CENTER")
  prompt:SetFrameStrata("DIALOG")
  prompt:EnableMouse(true)
  prompt:SetMovable(true)
  prompt:RegisterForDrag("LeftButton")
  prompt:SetScript("OnDragStart", prompt.StartMoving)
  prompt:SetScript("OnDragStop", prompt.StopMovingOrSizing)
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
  title:SetPoint("TOP", 0, -18)
  title:SetText("Start Hearthscreen?")

  local body = prompt:CreateFontString(nil, "ARTWORK", "GameFontHighlight")
  body:SetPoint("TOP", 0, -48)
  body:SetWidth(340)
  body:SetJustifyH("CENTER")
  body:SetText("Windows will ask to open the Hearthscreen file in this addon folder. Choose Open.")

  local start = CreateFrame("Button", nil, prompt, "UIPanelButtonTemplate")
  start:SetSize(110, 24)
  start:SetPoint("BOTTOM", -78, 18)
  start:SetText("Start")
  start:SetScript("OnClick", function()
    prompt:Hide()
    Launch()
  end)

  local later = CreateFrame("Button", nil, prompt, "UIPanelButtonTemplate")
  later:SetSize(110, 24)
  later:SetPoint("BOTTOM", 42, 18)
  later:SetText("Not now")
  later:SetScript("OnClick", function()
    prompt:Hide()
  end)

  local quiet = CreateFrame("Button", nil, prompt, "UIPanelButtonTemplate")
  quiet:SetSize(120, 22)
  quiet:SetPoint("BOTTOM", 42, 46)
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
  HS.Say("Ready. /hs shows the window. /hs start asks Windows to open Hearthscreen.")
  if not HS.DB().quiet then
    HS.AskToStart()
  end
end)