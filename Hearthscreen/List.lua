--[[ Queue list. A row click calls the player window. ]]

local HS = Hearthscreen
HS.List = HS.List or {}

local ROW_H = 36
local frame
local scroll
local content
local input
local countText
local rows = {}
local built = false

local function MakeButton(parent, text, width)
  local button = CreateFrame("Button", nil, parent)
  button:SetSize(width, 22)
  local bg = button:CreateTexture(nil, "BACKGROUND")
  bg:SetAllPoints()
  bg:SetColorTexture(0.22, 0.14, 0.06, 1)
  local label = button:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
  label:SetPoint("CENTER")
  label:SetText(text)
  button:SetScript("OnEnter", function()
    bg:SetColorTexture(0.45, 0.3, 0.1, 1)
  end)
  button:SetScript("OnLeave", function()
    bg:SetColorTexture(0.22, 0.14, 0.06, 1)
  end)
  return button
end

local function EnsureRow(index)
  local row = rows[index]
  if row then
    return row
  end
  row = CreateFrame("Button", nil, content)
  row:SetHeight(ROW_H - 4)
  local bg = row:CreateTexture(nil, "BACKGROUND")
  bg:SetAllPoints()
  bg:SetColorTexture(0.12, 0.08, 0.05, 0.9)
  row.bg = bg

  local label = row:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
  label:SetPoint("LEFT", 8, 0)
  label:SetPoint("RIGHT", -28, 0)
  label:SetJustifyH("LEFT")
  label:SetWordWrap(false)
  row.label = label

  local del = CreateFrame("Button", nil, row)
  del:SetSize(22, 22)
  del:SetPoint("RIGHT", -4, 0)
  local delText = del:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
  delText:SetPoint("CENTER")
  delText:SetText("x")
  del:SetScript("OnClick", function()
    HS.Queue.Remove(row.index)
  end)

  row:SetScript("OnEnter", function()
    bg:SetColorTexture(0.28, 0.18, 0.08, 1)
  end)
  row:SetScript("OnLeave", function()
    if HS.DB().current == row.index then
      bg:SetColorTexture(0.35, 0.22, 0.08, 1)
    else
      bg:SetColorTexture(0.12, 0.08, 0.05, 0.9)
    end
  end)
  row:SetScript("OnClick", function()
    HS.Queue.Select(row.index)
  end)

  rows[index] = row
  return row
end

function HS.List.Refresh()
  if not built then
    return
  end
  local queue = HS.QueueList()
  local width = scroll:GetWidth()
  if not width or width < 20 then
    width = 300
  end
  local current = HS.DB().current
  for i, entry in ipairs(queue) do
    local row = EnsureRow(i)
    row.index = i
    row.label:SetText(entry.title or entry.id)
    if i == current then
      row.bg:SetColorTexture(0.35, 0.22, 0.08, 1)
    else
      row.bg:SetColorTexture(0.12, 0.08, 0.05, 0.9)
    end
    row:ClearAllPoints()
    row:SetPoint("TOPLEFT", content, "TOPLEFT", 0, -((i - 1) * ROW_H))
    row:SetPoint("RIGHT", content, "RIGHT", 0, 0)
    row:Show()
  end
  for i = #queue + 1, #rows do
    rows[i]:Hide()
  end
  content:SetWidth(width)
  content:SetHeight(math.max(1, #queue * ROW_H))
  countText:SetText(string.format("Queue %d", #queue))
end

local function AddFromInput()
  HS.Queue.Add(input:GetText())
  input:SetText("")
  input:ClearFocus()
end

local function Build()
  if built then
    return
  end
  built = true

  frame = CreateFrame("Frame", "HearthscreenFrame", UIParent)
  frame:SetSize(360, 420)
  frame:SetClampedToScreen(true)
  frame:SetFrameStrata("MEDIUM")
  frame:SetMovable(true)
  frame:Hide()

  local bg = frame:CreateTexture(nil, "BACKGROUND")
  bg:SetAllPoints()
  bg:SetColorTexture(0.08, 0.05, 0.03, 0.94)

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

  local drag = CreateFrame("Frame", nil, frame)
  drag:SetPoint("TOPLEFT", 2, -2)
  drag:SetPoint("TOPRIGHT", -28, -2)
  drag:SetHeight(28)
  drag:EnableMouse(true)
  drag:RegisterForDrag("LeftButton")
  drag:SetScript("OnDragStart", function()
    frame:StartMoving()
  end)
  drag:SetScript("OnDragStop", function()
    frame:StopMovingOrSizing()
    local point, _, rel, x, y = frame:GetPoint(1)
    if type(point) == "string" and type(rel) == "string" then
      HS.DB().point = { point, rel, x, y }
    end
  end)

  local title = drag:CreateFontString(nil, "OVERLAY", "GameFontNormal")
  title:SetPoint("LEFT", 10, 0)
  title:SetText("Hearthscreen")

  countText = drag:CreateFontString(nil, "OVERLAY", "GameFontDisableSmall")
  countText:SetPoint("RIGHT", -4, 0)
  countText:SetText("Queue 0")

  local close = CreateFrame("Button", nil, frame)
  close:SetSize(22, 22)
  close:SetPoint("TOPRIGHT", -6, -6)
  local closeText = close:CreateFontString(nil, "OVERLAY", "GameFontNormal")
  closeText:SetPoint("CENTER")
  closeText:SetText("x")
  close:SetScript("OnClick", function()
    frame:Hide()
  end)

  input = CreateFrame("EditBox", nil, frame)
  input:SetPoint("TOPLEFT", 12, -40)
  input:SetSize(250, 22)
  input:SetAutoFocus(false)
  input:SetFontObject(ChatFontNormal)
  input:SetTextInsets(6, 6, 0, 0)
  input:SetMaxLetters(256)
  local inputBg = input:CreateTexture(nil, "BACKGROUND")
  inputBg:SetAllPoints()
  inputBg:SetColorTexture(0, 0, 0, 0.45)
  input:SetScript("OnEnterPressed", function(self)
    AddFromInput()
  end)
  input:SetScript("OnEscapePressed", function(self)
    self:ClearFocus()
  end)

  local add = MakeButton(frame, "Add", 72)
  add:SetPoint("LEFT", input, "RIGHT", 8, 0)
  add:SetScript("OnClick", AddFromInput)

  scroll = CreateFrame("ScrollFrame", nil, frame)
  scroll:SetPoint("TOPLEFT", 12, -70)
  scroll:SetPoint("BOTTOMRIGHT", -12, 40)
  scroll:EnableMouseWheel(true)
  scroll:SetScript("OnMouseWheel", function(self, delta)
    local height = content:GetHeight() - self:GetHeight()
    if height < 0 then
      height = 0
    end
    local nextPos = self:GetVerticalScroll() - (delta * ROW_H)
    if nextPos < 0 then
      nextPos = 0
    elseif nextPos > height then
      nextPos = height
    end
    self:SetVerticalScroll(nextPos)
  end)

  content = CreateFrame("Frame", nil, scroll)
  content:SetSize(300, 1)
  scroll:SetScrollChild(content)

  local clearBtn = MakeButton(frame, "Clear", 64)
  clearBtn:SetPoint("BOTTOMLEFT", 12, 10)
  clearBtn:SetScript("OnClick", function()
    HS.Queue.Clear()
  end)

  frame:SetScript("OnShow", function()
    HS.List.Refresh()
  end)

  local point = HS.DB().point
  if type(point) == "table" and type(point[1]) == "string" and type(point[2]) == "string" then
    frame:ClearAllPoints()
    frame:SetPoint(point[1], UIParent, point[2], point[3] or 0, point[4] or 0)
  else
    frame:SetPoint("CENTER", UIParent, "CENTER", -260, 0)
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

function HS.List.Toggle()
  Build()
  if frame:IsShown() then
    frame:Hide()
  else
    frame:Show()
    frame:Raise()
  end
end

function HS.List.Show()
  Build()
  frame:Show()
  frame:Raise()
end
