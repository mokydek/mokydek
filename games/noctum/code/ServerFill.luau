-- ServerScriptService.Match.ServerFill (task #414): the servers fill up one after another instead of everyone waiting
-- alone. Roblox's own matchmaking already sends a new player to a server that has players (and room); this covers the
-- rest: a server that is left with too few for a round (Config.MinPlayers) and has no round on moves its players to a
-- server with more players and room for them all - one where the next round comes soonest (waiting in its lobby),
-- else the fullest; a full one is never picked, so they go to the next one.
-- How: every public server keeps an entry in a MemoryStore sorted map (ServerFill_v1, key = its JobId): its players,
-- its max, its state, its place version, when it wrote it (an entry lives Life s: a server that is gone drops out).
-- A server with too few looks every Look s (the first time FirstLook s after a player comes in); it moves only to a
-- server with more players, or as many and a smaller JobId (two lone servers never swap their players), of the same
-- place version; it books the places it takes (a key "R|<target>|<itself>" for Hold s) so two servers don't fill the
-- same gap, and marks itself Moving so nobody moves to it meanwhile. A player moved once isn't moved again for
-- PlayerCooldown s (TeleportData ServerFillAt); a server that refused (full meanwhile) is left alone for BadTarget s.
-- Private and reserved servers are never touched. In Studio nothing is teleported: the choice is only written down
-- (ServerFill.Last) for the tests.
local Players = game:GetService("Players")
local RunService = game:GetService("RunService")
local MemoryStoreService = game:GetService("MemoryStoreService")
local TeleportService = game:GetService("TeleportService")

local ServerFill = {}
ServerFill.MapName = "ServerFill_v1"
ServerFill.Life = 45            -- s an entry lives without a refresh
ServerFill.Refresh = 10         -- s between refreshes (sooner when its players or state change)
ServerFill.Fresh = 30           -- s: an older entry isn't trusted
ServerFill.Look = 4             -- s between looks for a fuller server while too few are here
ServerFill.FirstLook = 3        -- s after a player comes in before the first look
ServerFill.Hold = 40            -- s the booked places stay booked
ServerFill.PlayerCooldown = 120 -- s a moved player stays where he was moved to
ServerFill.BadTarget = 60       -- s a server that refused is left alone

local IS_STUDIO = RunService:IsStudio()
local MY_ID = if game.JobId ~= "" then game.JobId else "studio-" .. tostring(game.PlaceId)
local PRIVATE = game.PrivateServerId ~= ""   -- a private or reserved server: not part of this

ServerFill.Id = MY_ID
ServerFill.Last = nil           -- the last choice made: {At, Target, Players, Teleported, Error}
ServerFill.Log = {}

local map: MemoryStoreSortedMap? = nil
local function getMap(): MemoryStoreSortedMap?
	if not map then
		local ok, m = pcall(MemoryStoreService.GetSortedMap, MemoryStoreService, ServerFill.MapName)
		map = if ok then m else nil
	end
	return map
end

local moving = false
local movingSince = 0
local bad: {[string]: number} = {}
local arrivedAt: {[Player]: number} = {}

local function note(s: string)
	table.insert(ServerFill.Log, string.format("%d %s", os.time(), s))
	if #ServerFill.Log > 40 then
		table.remove(ServerFill.Log, 1)
	end
end

-- this server as the others see it
local function entryOf(match): {[string]: any}
	return {
		P = #Players:GetPlayers(), M = Players.MaxPlayers, S = match.State, A = match.Active == true,
		V = game.PlaceVersion, T = os.time(), Moving = if moving then true else nil,
	}
end

local lastKey, lastAt = nil, 0
local function publish(match, force: boolean?)
	if PRIVATE then
		return
	end
	local m = getMap()
	if not m then
		return
	end
	local e = entryOf(match)
	local key = string.format("%d|%s|%s|%s", e.P, tostring(e.S), tostring(e.A), tostring(e.Moving))
	if not force and key == lastKey and os.clock() - lastAt < ServerFill.Refresh then
		return
	end
	lastKey, lastAt = key, os.clock()
	if e.P == 0 then
		pcall(m.RemoveAsync, m, MY_ID)
	else
		pcall(m.SetAsync, m, MY_ID, e, ServerFill.Life)
	end
end

-- the servers' entries and the booked places: {Id, E}, {[target] = places}
function ServerFill.Read(): ({any}, {[string]: number})
	local m = getMap()
	local list, booked = {}, {}
	if not m then
		return list, booked
	end
	local ok, items = pcall(m.GetRangeAsync, m, Enum.SortDirection.Ascending, 200)
	if not ok or type(items) ~= "table" then
		return list, booked
	end
	for _, it in items do
		local k, v = it.key, it.value
		if type(k) == "string" and string.sub(k, 1, 2) == "R|" then
			local target = string.match(k, "^R|(.-)|")
			if target and type(v) == "number" then
				booked[target] = (booked[target] or 0) + v
			end
		elseif type(v) == "table" then
			table.insert(list, { Id = k, E = v })
		end
	end
	return list, booked
end

-- the server to move `count` players to from here (me = {Id, P, V}), or nil: the same place version, fresh, not moving,
-- not refused lately, room for them all (its booked places counted), more players than here (as many: a smaller Id);
-- the next round soonest (no round on there), then the fullest
function ServerFill.Pick(list: {any}, booked: {[string]: number}, me: {[string]: any}, count: number, now: number,
	refused: {[string]: number}?): any
	local best, bestScore = nil, -math.huge
	for _, s in list do
		local e = s.E
		local p = tonumber(e.P) or 0
		if s.Id == me.Id or e.Moving or p <= 0 or e.V ~= me.V or now - (tonumber(e.T) or 0) > ServerFill.Fresh then
			continue
		end
		if refused and (refused[s.Id] or 0) > now then
			continue
		end
		-- (task #461) never into a round that is on: the moved player waited there for its whole round (8-13 minutes)
		-- instead of playing here against the bot at once
		if e.A then
			continue
		end
		local free = (tonumber(e.M) or 8) - p - (booked[s.Id] or 0)
		local more = p > me.P or (p == me.P and s.Id < me.Id)
		if free >= count and more then
			local score = (if e.A then 0 else 100) + p
			if score > bestScore then
				best, bestScore = s, score
			end
		end
	end
	return best
end

-- the players who may be moved now (not moved here a moment ago)
local function movable(now: number): {Player}
	local out = {}
	for _, p in Players:GetPlayers() do
		if now - (arrivedAt[p] or 0) >= ServerFill.PlayerCooldown then
			table.insert(out, p)
		end
	end
	return out
end

local function look(match, minPlayers: () -> number)
	if PRIVATE or moving or match.Active or match.State == "Intermission" then
		return
	end
	local all = Players:GetPlayers()
	if #all == 0 or #all >= minPlayers() then
		return
	end
	local now = os.time()
	local who = movable(now)
	if #who == 0 or #who < #all then
		return   -- somebody was just moved here: they stay together a while
	end
	local list, booked = ServerFill.Read()
	local target = ServerFill.Pick(list, booked, { Id = MY_ID, P = #all, V = game.PlaceVersion }, #who, now, bad)
	if not target then
		return
	end
	ServerFill.Last = { At = now, Target = target.Id, Players = #who, Teleported = false }
	note("move " .. #who .. " -> " .. target.Id)
	if IS_STUDIO then
		return   -- (Studio: no teleports - the choice is only written down)
	end
	local m = getMap()
	moving, movingSince = true, os.clock()
	publish(match, true)
	if m then
		pcall(m.SetAsync, m, "R|" .. target.Id .. "|" .. MY_ID, #who, ServerFill.Hold)
	end
	local opts = Instance.new("TeleportOptions")
	opts.ServerInstanceId = target.Id
	opts:SetTeleportData({ ServerFillAt = now, From = MY_ID })
	local ok, err = pcall(TeleportService.TeleportAsync, TeleportService, game.PlaceId, who, opts)
	ServerFill.Last.Teleported = ok
	if not ok then
		ServerFill.Last.Error = tostring(err)
		note("failed: " .. tostring(err))
		bad[target.Id] = now + ServerFill.BadTarget
		moving = false
		publish(match, true)
	end
end

function ServerFill.Start(match, minPlayers: () -> number)
	if PRIVATE then
		return false
	end
	local function joined(p: Player)
		-- moved here by this a moment ago: not moved again for a while
		local ok, data = pcall(function()
			return p:GetJoinData().TeleportData
		end)
		if ok and type(data) == "table" and type(data.ServerFillAt) == "number" then
			arrivedAt[p] = data.ServerFillAt
		end
		publish(match, true)
		task.delay(ServerFill.FirstLook, function()
			if p.Parent then
				look(match, minPlayers)
			end
		end)
	end
	Players.PlayerAdded:Connect(joined)
	for _, p in Players:GetPlayers() do
		task.spawn(joined, p)
	end
	Players.PlayerRemoving:Connect(function(p)
		arrivedAt[p] = nil
		task.defer(publish, match, true)
	end)
	-- a move that didn't happen (the server filled up meanwhile): that one is left alone, the next one is looked for
	TeleportService.TeleportInitFailed:Connect(function(p, result, msg, _, options)
		local target = options and options.ServerInstanceId
		if target and target ~= "" then
			bad[target] = os.time() + ServerFill.BadTarget
		end
		note("refused " .. p.Name .. ": " .. tostring(result) .. " " .. tostring(msg))
		if moving then
			moving = false
			publish(match, true)
		end
	end)
	task.spawn(function()
		while true do
			task.wait(ServerFill.Look)
			-- (a move that hangs: free again after a while)
			if moving and os.clock() - movingSince > 30 then
				moving = false
			end
			publish(match)
			look(match, minPlayers)
		end
	end)
	game:BindToClose(function()
		local m = getMap()
		if m then
			pcall(m.RemoveAsync, m, MY_ID)
		end
	end)
	return true
end

return ServerFill
