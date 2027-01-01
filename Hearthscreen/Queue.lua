--[[ Queue. Adding or picking an entry calls the player window. ]]

local HS = Hearthscreen
HS.Queue = HS.Queue or {}

local function IndexOf(id)
  for i, entry in ipairs(HS.QueueList()) do
    if entry.id == id then
      return i
    end
  end
  return nil
end

function HS.Queue.Select(index)
  local entry = HS.QueueList()[index]
  if not entry then
    return
  end
  HS.DB().current = index
  HS.Player.Open(entry)
  if HS.List.Refresh then
    HS.List.Refresh()
  end
end

function HS.Queue.Step(delta)
  local queue = HS.QueueList()
  if #queue == 0 then
    HS.Say("queue is empty. /hs and paste a link.")
    return
  end
  local index = (HS.DB().current or 1) + delta
  if index < 1 then
    index = #queue
  elseif index > #queue then
    index = 1
  end
  HS.Queue.Select(index)
end

function HS.Queue.Add(text)
  local kind, id = HS.ParseLink(text)
  if not id then
    HS.Say("paste a YouTube link. Example: /hs https://youtu.be/abcdefghijk")
    return
  end
  local existing = IndexOf(id)
  if existing then
    HS.Queue.Select(existing)
    return
  end
  local queue = HS.QueueList()
  if #queue >= HS.MAX_QUEUE then
    HS.Say("the queue is full (" .. HS.MAX_QUEUE .. "). Remove one first.")
    return
  end
  queue[#queue + 1] = { kind = kind, id = id, title = id }
  HS.Queue.Select(#queue)
end

function HS.Queue.Remove(index)
  local queue = HS.QueueList()
  if not queue[index] then
    return
  end
  table.remove(queue, index)
  local current = HS.DB().current
  if current == index then
    HS.DB().current = nil
    HS.Player.Close()
  elseif current and current > index then
    HS.DB().current = current - 1
  end
  if HS.List.Refresh then
    HS.List.Refresh()
  end
end

function HS.Queue.Clear()
  HS.DB().queue = {}
  HS.DB().current = nil
  HS.Player.Close()
  if HS.List.Refresh then
    HS.List.Refresh()
  end
  HS.Say("queue cleared.")
end
