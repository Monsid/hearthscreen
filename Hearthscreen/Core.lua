--[[ Hearthscreen shared helpers. Other files call these. ]]

Hearthscreen = Hearthscreen or {}
local HS = Hearthscreen

HS.ADDON = "Hearthscreen"
HS.MAX_QUEUE = 40

function HS.Trim(text)
  if type(text) ~= "string" then
    return ""
  end
  return (text:gsub("^%s+", ""):gsub("%s+$", ""))
end

function HS.Say(msg)
  print("|cffE0B15AHearthscreen|r: " .. msg)
end

function HS.DB()
  HearthscreenDB = HearthscreenDB or {}
  if type(HearthscreenDB.queue) ~= "table" then
    HearthscreenDB.queue = {}
  end
  return HearthscreenDB
end

function HS.QueueList()
  return HS.DB().queue
end

local function IsVideoId(text)
  return type(text) == "string" and #text == 11 and text:match("^[%w_-]+$") ~= nil
end

function HS.ParseLink(text)
  text = HS.Trim(text)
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

function HS.WatchUrl(entry)
  if not entry then
    return ""
  end
  if entry.kind == "p" then
    return "https://www.youtube.com/playlist?list=" .. entry.id
  end
  return "https://youtu.be/" .. entry.id
end

function HS.ExportString()
  local lines = { "HS1" }
  for _, entry in ipairs(HS.QueueList()) do
    local flag = entry.kind == "p" and "p" or "v"
    local title = tostring(entry.title or entry.id)
    title = title:gsub("|", "/"):gsub("[\r\n]", " ")
    lines[#lines + 1] = flag .. "|" .. entry.id .. "|" .. title
  end
  return table.concat(lines, "\n")
end
