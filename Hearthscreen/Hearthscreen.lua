--[[
  Hearthscreen
  A YouTube queue you can keep open inside World of Warcraft.
  The client cannot embed a browser, so playback happens in the
  Hearthscreen window beside the game. Export copies a list that
  window can import.

  Slash: /hs  /hearthscreen  /yt
]]

local ADDON = "Hearthscreen"
local ROW_H = 36
local MAX_QUEUE = 40

HearthscreenDB = HearthscreenDB or {}

local frame
local scroll
local content
local input
local exportBox
local countText
local rows = {}
local built = false

local function Trim(text)
  if type(text) ~= "string" then
    return ""
  end
  return (text:gsub("^%s+", ""):gsub("%s+$", ""))
end

local function IsVideoId(text)
  return type(text) == "string" and #text == 11 and text:match("^[%w_-]+$") ~= nil
end

local function ParseLink(text)
  text = Trim(text)
  if text == "" then
    return nil
  end
  if IsVideoId(text) then
    return "v", text
  end

  local list = text:match("[?&]list=([%w_-]+)")
  local id = text:match("youtu%.be/([%w_-]+)")
    or text:match("[?&]v=([%w_-]+)")
    or text:match("/embed/([%w_-]+)")
    or text:match("/shorts/([%w_-]+)")
    or text:match("/live/([%w_-]+)")
    or text:match("/v/([%w_-]+)")

  if id then
    id = id:sub(1, 11)
    if IsVideoId(id) then
      return "v", id
    end
  end
  if list and #list > 8 then
    return "p", list
  end
  return nil
end

local function Say(msg)
  print("|cffE0B15AHearthscreen|r: " .. msg)
end

local function Queue()
  if type(HearthscreenDB.queue) ~= "table" then
    HearthscreenDB.queue = {}
  end
  return HearthscreenDB.queue
end

local function WatchUrl(entry)
  if entry.kind == "p" then
    return "https://www.youtube.com/playlist?list=" .. entry.id
  end
  return "https://youtu.be/" .. entry.id
end

local function ExportString()
  local lines = { "HS1" }
  for _, entry in ipairs(Queue()) do
    local flag = entry.kind == "p" and "p" or "v"
    local title = tostring(entry.title or entry.id)
    title = title:gsub("|", "/"):gsub("[\r\n]", " ")
    lines[#lines + 1] = flag .. "|" .. entry.id .. "|" .. title
  end
  return table.concat(lines, "\n")
end

local Refresh

local function RemoveAt(index)
  local queue = Queue()
  if queue[index] then
    table.remove(queue, index)
    Refresh()
  end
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
    RemoveAt(row.index)
  end)

  row:SetScript("OnEnter", function()
    bg:SetColorTexture(0.28, 0.18, 0.08, 1)
  end)
  row:SetScript("OnLeave", function()
    bg:SetColorTexture(0.12, 0.08, 0.05, 0.9)
  end)
  row:SetScript("OnClick", function()
    local entry = Queue()[row.index]
    if not entry then
      return
    end
    exportBox:SetText(WatchUrl(entry))
    exportBox:SetFocus()
    exportBox:HighlightText()
    Say("link selected. Press Ctrl+C, then paste it into Hearthscreen.")
  end)

  rows[index] = row
  return row
end

Refresh = function()
  if not built then
    return
  end
  local queue = Queue()
  local width = scroll:GetWidth()
  if not width or width < 20 then
    width = 300
  end
  for i, entry in ipairs(queue) do
    local row = EnsureRow(i)
    row.index = i
    row.label:SetText(entry.title or entry.id)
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

local function AddFromText(text)
  local kind, id = ParseLink(text)
  if not id then
    Say("paste a YouTube link. Example: /hs https://youtu.be/abcdefghijk")
    return
  end
  local queue = Queue()
  for _, entry in ipairs(queue) do
    if entry.id == id then
      Say("already in the queue.")
      if frame then
        frame:Show()
      end
      return
    end
  end
  if #queue >= MAX_QUEUE then
    Say("the queue is full (" .. MAX_QUEUE .. "). Remove one first.")
    return
  end
  queue[#queue + 1] = { kind = kind, id = id, title = id }
  Refresh()
  if exportBox then
    exportBox:SetText(WatchUrl(queue[#queue]))
  end
  if frame then
    frame:Show()
  end
  Say("queued. Copy the link into the Hearthscreen window to play it.")
end

local function ShowExport()
  if not exportBox then
    return
  end
  exportBox:SetText(ExportString())
  exportBox:SetFocus()
  exportBox:HighlightText()
  Say("export highlighted. Ctrl+C, then Import in the Hearthscreen window.")
end

local function ClearQueue()
  HearthscreenDB.queue = {}
  Refresh()
  if exportBox then
    exportBox:SetText("")
  end
  Say("queue cleared.")
end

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

local function Build()
  if built then
    return
  end
  built = true

  frame = CreateFrame("Frame", "HearthscreenFrame", UIParent)
  frame:SetSize(360, 460)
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
    HearthscreenDB.point = { point, rel, x, y }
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

  local hint = frame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
  hint:SetPoint("TOPLEFT", 12, -36)
  hint:SetPoint("TOPRIGHT", -12, -36)
  hint:SetJustifyH("LEFT")
  hint:SetJustifyV("TOP")
  hint:SetHeight(32)
  hint:SetText("Video cannot play inside the client. Queue links, then paste them into Hearthscreen beside the game.")

  input = CreateFrame("EditBox", nil, frame)
  input:SetPoint("TOPLEFT", 12, -74)
  input:SetSize(250, 22)
  input:SetAutoFocus(false)
  input:SetFontObject(ChatFontNormal)
  input:SetTextInsets(6, 6, 0, 0)
  input:SetMaxLetters(256)
  local inputBg = input:CreateTexture(nil, "BACKGROUND")
  inputBg:SetAllPoints()
  inputBg:SetColorTexture(0, 0, 0, 0.45)
  input:SetScript("OnEnterPressed", function(self)
    AddFromText(self:GetText())
    self:SetText("")
    self:ClearFocus()
  end)
  input:SetScript("OnEscapePressed", function(self)
    self:ClearFocus()
  end)

  local add = MakeButton(frame, "Add", 72)
  add:SetPoint("LEFT", input, "RIGHT", 8, 0)
  add:SetScript("OnClick", function()
    AddFromText(input:GetText())
    input:SetText("")
    input:ClearFocus()
  end)

  scroll = CreateFrame("ScrollFrame", nil, frame)
  scroll:SetPoint("TOPLEFT", 12, -104)
  scroll:SetPoint("BOTTOMRIGHT", -12, 78)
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

  local exportBtn = MakeButton(frame, "Export", 80)
  exportBtn:SetPoint("BOTTOMLEFT", 12, 46)
  exportBtn:SetScript("OnClick", ShowExport)

  local clearBtn = MakeButton(frame, "Clear", 64)
  clearBtn:SetPoint("LEFT", exportBtn, "RIGHT", 8, 0)
  clearBtn:SetScript("OnClick", ClearQueue)

  exportBox = CreateFrame("EditBox", nil, frame)
  exportBox:SetPoint("BOTTOMLEFT", 12, 12)
  exportBox:SetPoint("BOTTOMRIGHT", -12, 12)
  exportBox:SetHeight(28)
  exportBox:SetAutoFocus(false)
  exportBox:SetFontObject(ChatFontNormal)
  exportBox:SetTextInsets(6, 6, 0, 0)
  exportBox:SetMultiLine(false)
  local exportBg = exportBox:CreateTexture(nil, "BACKGROUND")
  exportBg:SetAllPoints()
  exportBg:SetColorTexture(0, 0, 0, 0.45)
  exportBox:SetScript("OnEscapePressed", function(self)
    self:ClearFocus()
  end)
  exportBox:SetScript("OnEditFocusGained", function(self)
    self:HighlightText()
  end)

  frame:SetScript("OnShow", Refresh)

  local point = HearthscreenDB.point
  if type(point) == "table" and type(point[1]) == "string" and type(point[2]) == "string" then
    frame:ClearAllPoints()
    frame:SetPoint(point[1], UIParent, point[2], point[3] or 0, point[4] or 0)
  else
    frame:SetPoint("CENTER", UIParent, "CENTER", 280, 0)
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

function Hearthscreen_Toggle()
  Build()
  if frame:IsShown() then
    frame:Hide()
  else
    frame:Show()
  end
end

function Hearthscreen_OnCompartmentClick()
  Hearthscreen_Toggle()
end

local function HandleSlash(msg)
  msg = Trim(msg or "")
  local command = msg:lower()
  if command == "" or command == "show" or command == "toggle" then
    Hearthscreen_Toggle()
    return
  end
  if command == "clear" then
    ClearQueue()
    return
  end
  if command == "export" then
    Build()
    frame:Show()
    ShowExport()
    return
  end
  if command == "help" then
    Say("/hs <youtube link> to queue. /hs export to copy the list. /hs clear to empty it.")
    return
  end
  AddFromText(msg)
end

SLASH_HEARTHSCREEN1 = "/hs"
SLASH_HEARTHSCREEN2 = "/hearthscreen"
SLASH_HEARTHSCREEN3 = "/yt"
SlashCmdList.HEARTHSCREEN = HandleSlash

local events = CreateFrame("Frame")
events:RegisterEvent("ADDON_LOADED")
events:SetScript("OnEvent", function(_, _, name)
  if name ~= ADDON then
    return
  end
  HearthscreenDB = HearthscreenDB or {}
  if type(HearthscreenDB.queue) ~= "table" then
    HearthscreenDB.queue = {}
  end
  Build()
  if not HearthscreenDB.welcomed then
    HearthscreenDB.welcomed = true
    Say("type /hs to open the queue. YouTube plays in the window beside the game, not inside it.")
  end
end)
