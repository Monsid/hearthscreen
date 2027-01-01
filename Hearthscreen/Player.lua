--[[ Half-screen embed. The Windows app covers the black area and reads the link from the bottom strip. ]]

local HS = Hearthscreen
HS.Player = HS.Player or {}

local TITLE = 0.08
local CODE = 0.07
local ID_BITS = 66
local ALPHA_BITS = 7
local TOTAL = ID_BITS + ALPHA_BITS
local ALPH = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-"

local frame
local titleBar
local titleText
local input
local stage
local stageText
local cells = {}
local seps = {}
local built = false
local locked = true
local lockText
local lockBg
local sensor

local function SetLocked(value)
  locked = value and true or false
  if HS.DB then
    HS.DB().locked = locked
  end
  if frame then
    frame:SetResizable(not locked)
  end
  if sensor then
    if locked then
      sensor:Hide()
    else
      sensor:Show()
    end
  end
  if lockBg then
    lockBg:SetColorTexture(locked and 0.28 or 0.55, locked and 0.18 or 0.38, locked and 0.06 or 0.1, 1)
  end
  if lockText then
    lockText:SetText(locked and "Lock" or "Open")
  end
end

local function RememberPoint()
  local point, _, rel, x, y = frame:GetPoint(1)
  if type(point) == "string" and type(rel) == "string" then
    HS.DB().playerPoint = { point, rel, x, y }
  end
end

local function Paint(id)
  local bits = {}
  local ok = type(id) == "string" and #id == 11
  if ok then
    for c = 1, 11 do
      local n = string.find(ALPH, id:sub(c, c), 1, true)
      if not n then
        ok = false
        break
      end
      n = n - 1
      for b = 5, 0, -1 do
        bits[#bits + 1] = math.floor(n / (2 ^ b)) % 2
      end
    end
  end
  if not ok or #bits ~= ID_BITS then
    bits = {}
    for i = 1, ID_BITS do
      bits[i] = 0
    end
  end
  for i = 1, ID_BITS do
    local v = bits[i] == 1 and 1 or 0
    cells[i]:SetColorTexture(v, v, v, 1)
  end
end

local function PaintAlpha(pct)
  pct = math.floor((pct or 100) + 0.5)
  if pct < 25 then
    pct = 25
  end
  if pct > 100 then
    pct = 100
  end
  for b = 6, 0, -1 do
    local bit = math.floor(pct / (2 ^ b)) % 2
    local v = bit == 1 and 1 or 0
    cells[ID_BITS + (6 - b) + 1]:SetColorTexture(v, v, v, 1)
  end
end

local function Layout()
  local w, h = frame:GetSize()
  if not w or w < 50 then
    return
  end
  local titleH = math.max(46, math.floor(h * 0.14))
  titleBar:SetHeight(titleH)
  local boxX = math.floor(w * 0.02)
  local boxY = titleH + 6
  local boxW = math.floor(w * 0.96)
  local boxBottom = h - math.max(36, math.floor(h * 0.10))
  local boxH = boxBottom - boxY
  if boxH < 60 then
    boxH = 60
  end
  local vidW = boxW
  local vidH = vidW * 9 / 16
  if vidH > boxH then
    vidH = boxH
    vidW = vidH * 16 / 9
  end
  local left = boxX + ((boxW - vidW) / 2)
  local top = boxY + ((boxH - vidH) / 2)
  stage:ClearAllPoints()
  stage:SetPoint("TOPLEFT", frame, "TOPLEFT", left, -top)
  stage:SetSize(vidW, vidH)
  stageText:ClearAllPoints()
  stageText:SetPoint("CENTER", stage, "CENTER", 0, 0)

  local x0 = w * 0.04
  local slot = (w * 0.92) / TOTAL
  local band = h * CODE
  local sepW = 2
  for i = 1, TOTAL do
    local x = x0 + ((i - 1) * slot)
    seps[i]:ClearAllPoints()
    seps[i]:SetSize(sepW, math.max(4, band - 2))
    seps[i]:SetPoint("BOTTOMLEFT", frame, "BOTTOMLEFT", x, 1)
    cells[i]:ClearAllPoints()
    cells[i]:SetSize(math.max(2, slot - sepW - 1), math.max(4, band - 2))
    cells[i]:SetPoint("BOTTOMLEFT", frame, "BOTTOMLEFT", x + sepW, 1)
  end
  seps[TOTAL + 1]:ClearAllPoints()
  seps[TOTAL + 1]:SetSize(sepW, math.max(4, band - 2))
  seps[TOTAL + 1]:SetPoint("BOTTOMLEFT", frame, "BOTTOMLEFT", x0 + (TOTAL * slot), 1)
end

local function ApplySize()
  local db = HS.DB()
  local w = db.width
  local h = db.height
  if type(w) ~= "number" or type(h) ~= "number" or w < 400 or h < 220 then
    w = math.floor(UIParent:GetWidth() * 0.5)
    if w < 640 then
      w = 640
    end
    h = math.floor(w * 9 / 16)
  end
  frame:SetSize(w, h)
  Layout()
end

local function Build()
  if built then
    return
  end
  built = true

  frame = CreateFrame("Frame", "HearthscreenFrame", UIParent)
  frame:SetFrameStrata("DIALOG")
  frame:SetToplevel(true)
  frame:SetClampedToScreen(true)
  frame:SetMovable(true)
  frame:EnableMouse(true)
  frame:SetResizable(true)
  if not pcall(function()
    frame:SetResizeBounds(400, 220, 2400, 1600)
  end) then
    pcall(function()
      frame:SetMinResize(400, 220)
      frame:SetMaxResize(2400, 1600)
    end)
  end
  frame:SetScript("OnSizeChanged", function(_, w, h)
    if not w or w < 50 then
      return
    end
    HS.DB().width = w
    HS.DB().height = h
    Layout()
  end)
  frame:Hide()

  local bg = frame:CreateTexture(nil, "BACKGROUND")
  bg:SetAllPoints()
  bg:SetColorTexture(0.05, 0.04, 0.03, 0.96)

  local function Span(point1, point2, horizontal, size, r, g, b)
    local tex = frame:CreateTexture(nil, "BORDER")
    tex:SetColorTexture(r, g, b, 1)
    tex:SetPoint(point1, frame, point1, 0, 0)
    tex:SetPoint(point2, frame, point2, 0, 0)
    if horizontal then
      tex:SetHeight(size)
    else
      tex:SetWidth(size)
    end
  end
  Span("TOPLEFT", "TOPRIGHT", true, 2, 0.95, 0.8, 0.4)
  Span("BOTTOMLEFT", "BOTTOMRIGHT", true, 2, 0.72, 0.5, 0.18)
  Span("TOPLEFT", "BOTTOMLEFT", false, 2, 0.9, 0.72, 0.32)
  Span("TOPRIGHT", "BOTTOMRIGHT", false, 2, 0.55, 0.36, 0.12)

  local function Inset(point1, point2, horizontal, x1, y1, x2, y2)
    local tex = frame:CreateTexture(nil, "BORDER", nil, 1)
    tex:SetColorTexture(0.45, 0.3, 0.1, 1)
    tex:SetPoint(point1, frame, point1, x1, y1)
    tex:SetPoint(point2, frame, point2, x2, y2)
    if horizontal then
      tex:SetHeight(1)
    else
      tex:SetWidth(1)
    end
  end
  Inset("TOPLEFT", "TOPRIGHT", true, 7, -7, -7, -7)
  Inset("BOTTOMLEFT", "BOTTOMRIGHT", true, 7, 7, -7, 7)
  Inset("TOPLEFT", "BOTTOMLEFT", false, 7, -7, 7, 7)
  Inset("TOPRIGHT", "BOTTOMRIGHT", false, -7, -7, -7, 7)

  local function Bracket(point, x, y)
    local across = frame:CreateTexture(nil, "ARTWORK", nil, 2)
    across:SetColorTexture(0.98, 0.86, 0.48, 1)
    across:SetSize(34, 3)
    across:SetPoint(point, frame, point, x, y)
    local down = frame:CreateTexture(nil, "ARTWORK", nil, 2)
    down:SetColorTexture(0.98, 0.86, 0.48, 1)
    down:SetSize(3, 34)
    down:SetPoint(point, frame, point, x, y)
  end
  Bracket("TOPLEFT", 2, -2)
  Bracket("TOPRIGHT", -2, -2)
  Bracket("BOTTOMLEFT", 2, 2)
  Bracket("BOTTOMRIGHT", -2, 2)

  local function Grip(point1, point2, horizontal, thickness, direction)
    local grip = CreateFrame("Button", nil, frame)
    grip:SetPoint(point1, frame, point1, 0, 0)
    grip:SetPoint(point2, frame, point2, 0, 0)
    if horizontal then
      grip:SetHeight(thickness)
    else
      grip:SetWidth(thickness)
    end
    grip:SetScript("OnMouseDown", function(_, button)
      if locked or button ~= "LeftButton" then
        return
      end
      frame:StartSizing(direction)
    end)
    grip:SetScript("OnMouseUp", function()
      frame:StopMovingOrSizing()
      RememberPoint()
    end)
    return grip
  end
  Grip("TOPLEFT", "TOPRIGHT", true, 8, "TOP")
  Grip("BOTTOMLEFT", "BOTTOMRIGHT", true, 8, "BOTTOM")
  Grip("TOPLEFT", "BOTTOMLEFT", false, 8, "LEFT")
  Grip("TOPRIGHT", "BOTTOMRIGHT", false, 8, "RIGHT")
  local function CornerGrip(point, direction)
    local grip = CreateFrame("Button", nil, frame)
    grip:SetSize(18, 18)
    grip:SetPoint(point, frame, point, 0, 0)
    grip:SetScript("OnMouseDown", function(_, button)
      if locked or button ~= "LeftButton" then
        return
      end
      frame:StartSizing(direction)
    end)
    grip:SetScript("OnMouseUp", function()
      frame:StopMovingOrSizing()
      RememberPoint()
    end)
  end
  CornerGrip("TOPLEFT", "TOPLEFT")
  CornerGrip("TOPRIGHT", "TOPRIGHT")
  CornerGrip("BOTTOMLEFT", "BOTTOMLEFT")
  CornerGrip("BOTTOMRIGHT", "BOTTOMRIGHT")

  titleBar = CreateFrame("Button", nil, frame)
  titleBar:SetPoint("TOPLEFT", 8, -2)
  titleBar:SetPoint("TOPRIGHT", -112, -2)
  titleBar:RegisterForDrag("LeftButton")
  titleBar:SetScript("OnDragStart", function()
    if locked then
      return
    end
    frame:StartMoving()
  end)
  titleBar:SetScript("OnDragStop", function()
    frame:StopMovingOrSizing()
    RememberPoint()
  end)

  titleText = titleBar:CreateFontString(nil, "OVERLAY", "GameFontNormal")
  titleText:SetPoint("LEFT", 8, 0)
  titleText:SetText("Hearthscreen")

  input = CreateFrame("EditBox", nil, titleBar)
  input:SetPoint("LEFT", titleText, "RIGHT", 12, 0)
  input:SetHeight(18)
  input:SetAutoFocus(false)
  input:SetFontObject(ChatFontNormal)
  input:SetTextInsets(6, 6, 0, 0)
  input:SetMaxLetters(200)
  local inputBg = input:CreateTexture(nil, "BACKGROUND")
  inputBg:SetAllPoints()
  inputBg:SetColorTexture(0, 0, 0, 0.45)
  input:SetScript("OnEnterPressed", function(self)
    HS.Player.SetLink(self:GetText())
    self:SetText("")
    self:ClearFocus()
  end)
  input:SetScript("OnEscapePressed", function(self)
    self:ClearFocus()
    frame:Hide()
  end)

  local close = CreateFrame("Button", nil, frame)
  close:SetSize(22, 22)
  close:SetPoint("TOPRIGHT", -6, -6)
  local closeBg = close:CreateTexture(nil, "BACKGROUND")
  closeBg:SetAllPoints()
  closeBg:SetColorTexture(0.28, 0.18, 0.06, 1)
  local closeText = close:CreateFontString(nil, "OVERLAY", "GameFontNormal")
  closeText:SetPoint("CENTER")
  closeText:SetText("x")
  close:SetScript("OnClick", function()
    frame:Hide()
  end)
  close:SetFrameLevel(frame:GetFrameLevel() + 30)

  local lock = CreateFrame("Button", nil, frame)
  lock:SetSize(48, 22)
  lock:SetPoint("TOPRIGHT", close, "TOPLEFT", -4, 0)
  lockBg = lock:CreateTexture(nil, "BACKGROUND")
  lockBg:SetAllPoints()
  lockBg:SetColorTexture(0.28, 0.18, 0.06, 1)
  if lockBg.SetIgnoreParentAlpha then
    lockBg:SetIgnoreParentAlpha(true)
  end
  lockText = lock:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
  lockText:SetPoint("CENTER")
  lockText:SetText("Lock")
  lock:SetScript("OnClick", function()
    SetLocked(not locked)
  end)
  lock:SetFrameLevel(frame:GetFrameLevel() + 30)
  sensor = frame:CreateTexture(nil, "OVERLAY", nil, 7)
  sensor:SetSize(16, 16)
  sensor:SetPoint("RIGHT", lock, "LEFT", -3, 0)
  sensor:SetColorTexture(1, 0, 1, 1)
  if sensor.SetIgnoreParentAlpha then
    sensor:SetIgnoreParentAlpha(true)
  end
  sensor:Hide()

  local watcher = CreateFrame("Frame")
  local wasDown = false
  watcher:SetScript("OnUpdate", function()
    if not frame:IsShown() then
      wasDown = false
      return
    end
    local down = IsMouseButtonDown("LeftButton") or IsMouseButtonDown("RightButton")
    if down and not wasDown and not locked and not frame:IsMouseOver() then
      SetLocked(true)
    end
    wasDown = down
  end)

  stage = frame:CreateTexture(nil, "ARTWORK")
  stage:SetColorTexture(0.02, 0.02, 0.02, 1)
  stageText = frame:CreateFontString(nil, "OVERLAY", "GameFontNormalLarge")
  stageText:SetJustifyH("CENTER")
  stageText:SetJustifyV("MIDDLE")
  stageText:SetText("Paste a link above, or /hs and a link.")

  for i = 1, TOTAL + 1 do
    local sep = frame:CreateTexture(nil, "OVERLAY", nil, 4)
    sep:SetColorTexture(1, 0, 0, 1)
    if sep.SetIgnoreParentAlpha then
      sep:SetIgnoreParentAlpha(true)
    end
    seps[i] = sep
  end

  for i = 1, TOTAL do
    local cell = frame:CreateTexture(nil, "OVERLAY", nil, 3)
    cell:SetColorTexture(0, 0, 0, 1)
    if cell.SetIgnoreParentAlpha then
      cell:SetIgnoreParentAlpha(true)
    end
    cells[i] = cell
  end

  local fadeValue = titleBar:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
  fadeValue:SetPoint("RIGHT", -4, 0)
  fadeValue:SetText("100%")
  local fade = CreateFrame("Slider", nil, titleBar)
  fade:SetPoint("RIGHT", fadeValue, "LEFT", -6, 0)
  fade:SetSize(88, 16)
  fade:SetOrientation("HORIZONTAL")
  fade:SetMinMaxValues(25, 100)
  fade:SetValueStep(5)
  local fadeTrack = fade:CreateTexture(nil, "BACKGROUND")
  fadeTrack:SetColorTexture(0.2, 0.13, 0.05, 1)
  fadeTrack:SetPoint("LEFT", 0, 0)
  fadeTrack:SetPoint("RIGHT", 0, 0)
  fadeTrack:SetHeight(4)
  fade:SetThumbTexture("Interface\\Buttons\\UI-SliderBar-Button-Horizontal")
  local thumb = fade:GetThumbTexture()
  if thumb then
    thumb:SetSize(14, 16)
  end
  input:SetPoint("RIGHT", fade, "LEFT", -10, 0)
  fade:SetScript("OnValueChanged", function(_, value)
    local pct = math.floor(value + 0.5)
    if pct < 25 then
      pct = 25
    end
    if pct > 100 then
      pct = 100
    end
    HS.DB().alpha = pct / 100
    frame:SetAlpha(pct / 100)
    fadeValue:SetText(pct .. "%")
    PaintAlpha(pct)
  end)

  ApplySize()
  Paint(HS.DB().video)
  local saved = math.floor(((HS.DB().alpha or 1) * 100) + 0.5)
  if saved < 25 or saved > 100 then
    saved = 100
  end
  fade:SetValue(saved)
  SetLocked(HS.DB().locked ~= false)

  local point = HS.DB().playerPoint
  if type(point) == "table" and type(point[1]) == "string" and type(point[2]) == "string" then
    frame:SetPoint(point[1], UIParent, point[2], point[3] or 0, point[4] or 0)
  else
    frame:SetPoint("RIGHT", UIParent, "RIGHT", -12, 0)
  end

  local listed = false
  for _, specialName in ipairs(UISpecialFrames) do
    if specialName == "HearthscreenFrame" then
      listed = true
      break
    end
  end
  if not listed then
    table.insert(UISpecialFrames, "HearthscreenFrame")
  end
end

function HS.Player.SetLocked(value)
  Build()
  SetLocked(value)
end

function HS.Player.SetLink(text)
  Build()
  local _, id = HS.ParseLink(text or "")
  if not id then
    HS.Say("paste a YouTube link.")
    return
  end
  HS.DB().video = id
  Paint(id)
  stageText:SetText("")
  frame:Show()
end

function HS.Player.Show()
  Build()
  ApplySize()
  Paint(HS.DB().video)
  if HS.DB().video then
    stageText:SetText("")
  end
  frame:Show()
  frame:Raise()
end

function HS.Player.Hide()
  if frame then
    frame:Hide()
  end
end

function HS.Player.Toggle()
  Build()
  if frame:IsShown() then
    frame:Hide()
  else
    HS.Player.Show()
  end
end
