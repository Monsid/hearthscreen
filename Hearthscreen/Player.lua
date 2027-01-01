--[[
  Player window. Opened by the queue.
  Sits above the game, takes keyboard focus, and drags by the title bar.
]]

local HS = Hearthscreen
HS.Player = HS.Player or {}

local frame
local titleText
local stageText
local urlBox
local built = false

local function RememberPoint()
  local point, _, rel, x, y = frame:GetPoint(1)
  if type(point) == "string" and type(rel) == "string" then
    HS.DB().playerPoint = { point, rel, x, y }
  end
end

local function Apply(entry)
  if not built then
    return
  end
  if not entry then
    titleText:SetText("Hearthscreen")
    stageText:SetText("Pick a title from the list.")
    urlBox:SetText("")
    return
  end
  local title = entry.title or entry.id
  titleText:SetText(title)
  stageText:SetText(title)
  urlBox:SetText(HS.WatchUrl(entry))
end

local function FocusUrl()
  if not frame or not frame:IsShown() or not urlBox then
    return
  end
  frame:Raise()
  urlBox:SetFocus()
  urlBox:HighlightText()
end

local function Build()
  if built then
    return
  end
  built = true

  frame = CreateFrame("Frame", "HearthscreenPlayer", UIParent)
  frame:SetSize(480, 320)
  frame:SetFrameStrata("DIALOG")
  frame:SetToplevel(true)
  frame:SetClampedToScreen(true)
  frame:SetMovable(true)
  frame:EnableMouse(true)
  frame:Hide()

  local bg = frame:CreateTexture(nil, "BACKGROUND")
  bg:SetAllPoints()
  bg:SetColorTexture(0.08, 0.05, 0.03, 0.96)

  local function Edge(point1, point2, horizontal)
    local tex = frame:CreateTexture(nil, "BORDER")
    tex:SetColorTexture(0.78, 0.58, 0.28, 1)
    tex:SetPoint(point1)
    tex:SetPoint(point2)
    if horizontal then
      tex:SetHeight(2)
    else
      tex:SetWidth(2)
    end
  end
  Edge("TOPLEFT", "TOPRIGHT", true)
  Edge("BOTTOMLEFT", "BOTTOMRIGHT", true)
  Edge("TOPLEFT", "BOTTOMLEFT", false)
  Edge("TOPRIGHT", "BOTTOMRIGHT", false)

  -- Corner marks the Windows app uses to find this frame. The video covers the black
  -- area only, so these stay visible while you drag.
  local function Corner(point, r, g, b)
    local marker = frame:CreateTexture(nil, "OVERLAY", nil, 7)
    marker:SetSize(8, 8)
    marker:SetColorTexture(r, g, b, 1)
    marker:SetPoint("CENTER", frame, point, 0, 0)
  end
  Corner("TOPLEFT", 1, 0, 1)
  Corner("BOTTOMRIGHT", 1, 0, 1)
  Corner("TOPRIGHT", 0, 1, 1)
  Corner("BOTTOMLEFT", 0, 1, 1)

  local drag = CreateFrame("Button", nil, frame)
  drag:SetPoint("TOPLEFT", 2, -2)
  drag:SetPoint("TOPRIGHT", -28, -2)
  drag:SetHeight(28)
  drag:RegisterForDrag("LeftButton")
  drag:SetScript("OnDragStart", function()
    frame:StartMoving()
  end)
  drag:SetScript("OnDragStop", function()
    frame:StopMovingOrSizing()
    RememberPoint()
  end)
  drag:SetScript("OnClick", FocusUrl)

  titleText = drag:CreateFontString(nil, "OVERLAY", "GameFontNormal")
  titleText:SetPoint("LEFT", 10, 0)
  titleText:SetPoint("RIGHT", -4, 0)
  titleText:SetJustifyH("LEFT")
  titleText:SetWordWrap(false)
  titleText:SetText("Hearthscreen")

  local close = CreateFrame("Button", nil, frame)
  close:SetSize(22, 22)
  close:SetPoint("TOPRIGHT", -4, -5)
  local closeText = close:CreateFontString(nil, "OVERLAY", "GameFontNormal")
  closeText:SetPoint("CENTER")
  closeText:SetText("x")
  close:SetScript("OnClick", function()
    frame:Hide()
  end)

  local stage = frame:CreateTexture(nil, "ARTWORK")
  stage:SetPoint("TOPLEFT", 10, -38)
  stage:SetPoint("BOTTOMRIGHT", -10, 64)
  stage:SetColorTexture(0.02, 0.02, 0.02, 1)

  stageText = frame:CreateFontString(nil, "OVERLAY", "GameFontNormalLarge")
  stageText:SetPoint("TOPLEFT", stage, "TOPLEFT", 16, -16)
  stageText:SetPoint("BOTTOMRIGHT", stage, "BOTTOMRIGHT", -16, 16)
  stageText:SetJustifyH("CENTER")
  stageText:SetJustifyV("MIDDLE")
  stageText:SetText("Pick a title from the list.")

  local function MakeButton(text, width)
    local button = CreateFrame("Button", nil, frame)
    button:SetSize(width, 22)
    local buttonBg = button:CreateTexture(nil, "BACKGROUND")
    buttonBg:SetAllPoints()
    buttonBg:SetColorTexture(0.22, 0.14, 0.06, 1)
    local label = button:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    label:SetPoint("CENTER")
    label:SetText(text)
    button:SetScript("OnEnter", function()
      buttonBg:SetColorTexture(0.45, 0.3, 0.1, 1)
    end)
    button:SetScript("OnLeave", function()
      buttonBg:SetColorTexture(0.22, 0.14, 0.06, 1)
    end)
    return button
  end

  local prev = MakeButton("Prev", 64)
  prev:SetPoint("BOTTOMLEFT", 10, 34)
  prev:SetScript("OnClick", function()
    HS.Queue.Step(-1)
  end)

  local nextBtn = MakeButton("Next", 64)
  nextBtn:SetPoint("LEFT", prev, "RIGHT", 6, 0)
  nextBtn:SetScript("OnClick", function()
    HS.Queue.Step(1)
  end)

  urlBox = CreateFrame("EditBox", nil, frame)
  urlBox:SetPoint("BOTTOMLEFT", 10, 8)
  urlBox:SetPoint("BOTTOMRIGHT", -10, 8)
  urlBox:SetHeight(22)
  urlBox:SetAutoFocus(false)
  urlBox:SetFontObject(ChatFontNormal)
  urlBox:SetTextInsets(6, 6, 0, 0)
  local urlBg = urlBox:CreateTexture(nil, "BACKGROUND")
  urlBg:SetAllPoints()
  urlBg:SetColorTexture(0, 0, 0, 0.55)
  urlBox:SetScript("OnEscapePressed", function(self)
    self:ClearFocus()
    frame:Hide()
  end)
  urlBox:SetScript("OnEditFocusGained", function(self)
    self:HighlightText()
  end)
  urlBox:SetScript("OnEnterPressed", function(self)
    self:HighlightText()
  end)

  frame:SetScript("OnShow", function(self)
    self:Raise()
  end)
  frame:SetScript("OnMouseDown", FocusUrl)

  local point = HS.DB().playerPoint
  if type(point) == "table" and type(point[1]) == "string" and type(point[2]) == "string" then
    frame:ClearAllPoints()
    frame:SetPoint(point[1], UIParent, point[2], point[3] or 0, point[4] or 0)
  else
    frame:SetPoint("CENTER", UIParent, "CENTER", 0, 40)
  end

  local listed = false
  for _, specialName in ipairs(UISpecialFrames) do
    if specialName == "HearthscreenPlayer" then
      listed = true
      break
    end
  end
  if not listed then
    table.insert(UISpecialFrames, "HearthscreenPlayer")
  end
end

function HS.Player.Open(entry)
  Build()
  Apply(entry)
  frame:Show()
  frame:Raise()
  C_Timer.After(0, FocusUrl)
end

function HS.Player.Close()
  if frame then
    frame:Hide()
  end
end

function HS.Player.Toggle(entry)
  Build()
  if frame:IsShown() then
    frame:Hide()
    return
  end
  HS.Player.Open(entry)
end
