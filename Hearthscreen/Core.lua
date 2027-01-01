--[[ Hearthscreen shared helpers. Other files call these. ]]

Hearthscreen = Hearthscreen or {}
local HS = Hearthscreen

HS.ADDON = "Hearthscreen"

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
  return HearthscreenDB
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
