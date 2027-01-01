--[[ Half-screen embed. The Windows app covers the black area and reads the link from the bottom strip. ]]

local HS = Hearthscreen
HS.Player = HS.Player or {}

local TITLE = 0.08
local CODE = 0.07
local BITS = 66
local ALPH = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-"

local frame
local titleBar
local titleText
local input
local stage
local stageText
local cells = {}
local built = false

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
  if not ok or #bits ~= BITS then
    bits = {}
    for i = 1, BITS do
      bits[i] = 0
    end
  end
  for i = 1, BITS do
    local v = bits[i] == 1 and 1 or 0
    cells[i]:SetColorTexture(v, v, v, 1)
  end
end

local function Layout()
  local w, h = frame:GetSize()
  if not w or w < 50 then
    return
  end
  titleBar:SetHeight(h * TITLE)
  stage:ClearAllPoints()
  stage:SetPoint("TOPLEFT", frame, "TOPLEFT", w * 0.012, -(h * TITLE))
  stage:SetPoint("BOTTOMRIGHT", frame, "BOTTOMRIGHT", -(w * 0.012), h * CODE)
  stageText:ClearAllPoints()
  stageText:SetPoint("TOPLEFT", stage, "TOPLEFT", 16, -16)
  stageText:SetPoint("BOTTOMRIGHT", stage, "BOTTOMRIGHT", -16, 16)

  local x0 = w * 0.05
  local cell = (w * 0.90) / BITS
  local band = h * CODE
  for i = 1, BITS do
    cells[i]:ClearAllPoints()
    cells[i]:SetSize(math.max(2, cell - 1), math.max(4, band - 2))
    cells[i]:SetPoint("BOTTOMLEFT", frame, "BOTTOMLEFT", x0 + ((i - 1) * cell), 1)
  end
end

local function ApplySize()
  local w = math.floor(UIParent:GetWidth() * 0.5)
  if w < 640 then
    w = 640
  end
  local h = math.floor(w * 9 / 16)
  frame:SetSize(w, h)
  Layout()
end

local function Corner(point, r, g, b)
  local marker = frame:CreateTexture(nil, "OVERLAY", nil, 7)
  marker:SetSize(10, 10)
  marker:SetColorTexture(r, g, b, 1)
  marker:SetPoint("CENTER", frame, point, 0, 0)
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
  frame:Hide()

  local bg = frame:CreateTexture(nil, "BACKGROUND")
  bg:SetAllPoints()
  bg:SetColorTexture(0.05, 0.04, 0.03, 0.96)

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

  Corner("TOPLEFT", 1, 0, 1)
  Corner("BOTTOMRIGHT", 1, 0, 1)
  Corner("TOPRIGHT", 0, 1, 1)
  Corner("BOTTOMLEFT", 0, 1, 1)

  titleBar = CreateFrame("Button", nil, frame)
  titleBar:SetPoint("TOPLEFT", 8, -2)
  titleBar:SetPoint("TOPRIGHT", -28, -2)
  titleBar:RegisterForDrag("LeftButton")
  titleBar:SetScript("OnDragStart", function()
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
  input:SetPoint("RIGHT", -8, 0)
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
  local closeText = close:CreateFontString(nil, "OVERLAY", "GameFontNormal")
  closeText:SetPoint("CENTER")
  closeText:SetText("x")
  close:SetScript("OnClick", function()
    frame:Hide()
  end)

  stage = frame:CreateTexture(nil, "ARTWORK")
  stage:SetColorTexture(0.02, 0.02, 0.02, 1)
  stageText = frame:CreateFontString(nil, "OVERLAY", "GameFontNormalLarge")
  stageText:SetJustifyH("CENTER")
  stageText:SetJustifyV("MIDDLE")
  stageText:SetText("Paste a link above, or /hs and a link.")

  for i = 1, BITS do
    local cell = frame:CreateTexture(nil, "OVERLAY", nil, 3)
    cell:SetColorTexture(0, 0, 0, 1)
    cells[i] = cell
  end

  ApplySize()
  Paint(HS.DB().video)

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
