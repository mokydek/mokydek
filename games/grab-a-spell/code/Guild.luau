-- Guilds: who is in one, what it is called, and which ones are winning.
--
-- ============ why this one needs a DataStore and Party does not ============
-- A party is the people standing on your island right now, so Players:GetPlayers()
-- IS the party list. A guild is the opposite: almost everybody in it is offline,
-- the top ten has to be the same top ten on every server at once, and a name
-- claimed here must be refused there. None of that can live in memory.
--
-- Four stores, each doing one job:
--   RECORD  g_<id>        the guild itself
--   NAME    n_<key>       name -> id, so two servers cannot both take "Dragons"
--   INVITE  i_<userId>    what is waiting for a player who is not here
--   TOP     <id> -> score an OrderedDataStore, which is the only thing that can
--                         answer "the best ten" without reading every guild
--
-- ============ the one rule ============
-- THE CLIENT ASKS, THIS FILE DECIDES -- and it decides against the STORE, not
-- against its own cache. Every write goes through UpdateAsync, so two servers
-- adding a member at the same moment cannot both see nineteen and both write
-- twenty. The cache below is for DRAWING, never for deciding.
--
-- ============ and what a guild is not ============
-- It gives nobody an advantage. No shared Sparks, no buff, no guild-only spell.
-- It is a name, a crest, a list of people and a number that says how much they
-- fight -- and the number only ever decides the order of a list.

local Players = game:GetService("Players")
local RS = game:GetService("ReplicatedStorage")
local DataStoreService = game:GetService("DataStoreService")
local HttpService = game:GetService("HttpService")
local TextService = game:GetService("TextService")

local shared = RS:WaitForChild("GrabASpell")
local Guilds = require(shared.Guilds)
local Net = require(shared.Net)

local Profile = require(script.Parent.Profile)

local Guild = {}

local RECORD_NAME = "GAS_Guild_v1"
local NAME_NAME   = "GAS_GuildName_v1"
local INVITE_NAME = "GAS_GuildInvite_v1"
local TOP_NAME    = "GAS_GuildTop_v1"

-- How long a drawn copy of a guild may be trusted. Everything that DECIDES
-- re-reads; this only stops the top ten costing ten reads every time somebody
-- opens the drawer.
local CACHE_LIFE = 45
local TOP_LIFE = 60
-- Score is earned a few points at a time, many times a minute, across a whole
-- server. Writing that straight through would burn the store's budget on
-- arithmetic, so it is added up here and posted on a clock.
local FLUSH_EVERY = 60

local store, nameStore, inviteStore, topStore
local storeOk = false
do
	local ok = pcall(function()
		store = DataStoreService:GetDataStore(RECORD_NAME)
		nameStore = DataStoreService:GetDataStore(NAME_NAME)
		inviteStore = DataStoreService:GetDataStore(INVITE_NAME)
		topStore = DataStoreService:GetOrderedDataStore(TOP_NAME)
	end)
	storeOk = ok
end

local cache = {}          -- id -> { rec = , at = }
local topCache = nil      -- { list = , at = }
local pending = {}        -- id -> score not yet posted to the ordered store
local warned = false

local function offline()
	if not warned then
		warned = true
		warn("[GAS] guild store unreachable -- guilds are switched off for this server")
	end
	return nil
end

-- ============ reading ============
local function fetch(id, fresh)
	if not storeOk or type(id) ~= "string" or id == "" then return nil end
	local hit = cache[id]
	if hit and not fresh and (os.clock() - hit.at) < CACHE_LIFE then return hit.rec end
	local ok, rec = pcall(function() return store:GetAsync("g_" .. id) end)
	if not ok then return hit and hit.rec or offline() end
	cache[id] = { rec = rec, at = os.clock() }
	return rec
end

local function countOf(rec)
	if not rec or type(rec.members) ~= "table" then return 0 end
	local n = 0
	for _ in pairs(rec.members) do n += 1 end
	return n
end

-- ============ the words a player typed ============
-- Everything a player types and another player can read goes through Roblox's
-- filter before it is stored, never after. A filter that did not answer is a
-- REFUSAL, not a shrug: storing the raw string "just this once" is how a slur
-- ends up in a top-ten list on a game played by children.
local function filtered(player, text)
	if text == "" then return "" end
	local ok, result = pcall(function()
		return TextService:FilterStringAsync(text, player.UserId,
			Enum.TextFilterContext.PublicChat)
	end)
	if not ok or not result then return nil end
	local ok2, clean = pcall(function()
		return result:GetNonChatStringForBroadcastAsync()
	end)
	if not ok2 or type(clean) ~= "string" then return nil end
	return clean
end

-- ============ claiming a name ============
-- UpdateAsync, so the claim is a transaction: whoever gets there second reads
-- the id the first one wrote and is refused. Returns true only if THIS call is
-- the one that put the id there.
local function claimName(key, id)
	if not storeOk then return false end
	local got = false
	local ok = pcall(function()
		nameStore:UpdateAsync("n_" .. key, function(held)
			-- FREE means three things, not one. Never claimed is nil; claimed by
			-- us already is our own id; and RELEASED is the empty string -- an
			-- UpdateAsync transform that returns nil CANCELS the write, so
			-- releasing a name can only blank it, never delete it. Leaving ""
			-- out of this test is what made a renamed or disbanded guild's name
			-- unusable for ever: nameTaken() said the name was free and this said
			-- it was not, so the player was refused over a name nobody held.
			if held == nil or held == "" or held == id then
				got = true
				return id
			end
			got = false
			return nil          -- leave the other guild's claim alone
		end)
	end)
	return ok and got
end

local function releaseName(key, id)
	if not storeOk then return end
	pcall(function()
		nameStore:UpdateAsync("n_" .. key, function(held)
			-- only ever release OUR OWN claim; a rename that raced with a disband
			-- must not delete the name somebody else now holds
			if held == id then return "" end
			return nil
		end)
	end)
end

local function nameTaken(key)
	if not storeOk then return false end
	local ok, held = pcall(function() return nameStore:GetAsync("n_" .. key) end)
	return ok and type(held) == "string" and held ~= ""
end

-- ============ writing a guild ============
-- transform(rec) returns the new record, or nil to refuse. `why` is what the
-- player is told when it refuses.
local function edit(id, transform)
	if not storeOk then return nil, "guilds are offline on this server" end
	local why = nil
	local out = nil
	local ok, err = pcall(function()
		store:UpdateAsync("g_" .. id, function(rec)
			local nextRec, reason = transform(rec)
			if not nextRec then
				why = reason or "that cannot be done"
				return nil
			end
			out = nextRec
			return nextRec
		end)
	end)
	if not ok then
		warn("[GAS] guild write " .. tostring(id) .. ": " .. tostring(err))
		return nil, "could not reach the guild store -- try again"
	end
	if out then cache[id] = { rec = out, at = os.clock() } end
	return out, why
end

-- ============ invitations ============
local function invitesOf(userId)
	if not storeOk then return {} end
	local ok, list = pcall(function() return inviteStore:GetAsync("i_" .. userId) end)
	if not ok or type(list) ~= "table" then return {} end
	local now = os.time()
	local live = {}
	for _, inv in ipairs(list) do
		if type(inv) == "table" and type(inv.id) == "string"
			and (tonumber(inv.at) or 0) + Guilds.INVITE_LIFE > now then
			live[#live + 1] = inv
		end
	end
	return live
end

local function writeInvite(userId, inv)
	if not storeOk then return false, "guilds are offline on this server" end
	local why = nil
	local ok = pcall(function()
		inviteStore:UpdateAsync("i_" .. userId, function(list)
			list = (type(list) == "table") and list or {}
			local now = os.time()
			local keep = {}
			for _, old in ipairs(list) do
				if type(old) == "table" and old.id ~= inv.id
					and (tonumber(old.at) or 0) + Guilds.INVITE_LIFE > now then
					keep[#keep + 1] = old
				end
			end
			if #keep >= Guilds.MAX_INVITES then
				why = "that player has too many invitations waiting"
				return nil
			end
			keep[#keep + 1] = inv
			return keep
		end)
	end)
	if not ok then return false, "could not reach the guild store -- try again" end
	if why then return false, why end
	return true
end

local function dropInvite(userId, guildId)
	if not storeOk then return end
	pcall(function()
		inviteStore:UpdateAsync("i_" .. userId, function(list)
			if type(list) ~= "table" then return nil end
			local keep = {}
			for _, inv in ipairs(list) do
				if type(inv) == "table" and inv.id ~= guildId then keep[#keep + 1] = inv end
			end
			return keep
		end)
	end)
end

-- ============ the top ten ============
local function topList()
	if not storeOk then return {} end
	if topCache and (os.clock() - topCache.at) < TOP_LIFE then return topCache.list end
	local ok, pages = pcall(function()
		return topStore:GetSortedAsync(false, Guilds.TOP_N)
	end)
	if not ok then return topCache and topCache.list or {} end
	local out = {}
	local ok2 = pcall(function()
		for rank, entry in ipairs(pages:GetCurrentPage()) do
			local rec = fetch(entry.key)
			if rec and rec.name then
				out[#out + 1] = {
					rank = rank, id = entry.key, name = rec.name,
					emblem = rec.emblem, colour = rec.colour,
					score = entry.value, count = countOf(rec),
				}
			end
		end
	end)
	if not ok2 then return topCache and topCache.list or {} end
	topCache = { list = out, at = os.clock() }
	return out
end

-- ============ what a player is allowed to see ============
function Guild.view(player)
	local p = Profile.get(player)
	local id = p and p.guild or nil
	local mine = nil
	if id then
		local rec = fetch(id)
		-- kicked or disbanded while they were away: the record is the truth and
		-- the profile is a stale copy, so the profile gives way
		if not rec or not rec.members or not rec.members[tostring(player.UserId)] then
			if p then p.guild = nil ; Profile.touch(player) end
			id = nil
		else
			local members = {}
			for uid, m in pairs(rec.members) do
				local n = tonumber(uid)
				members[#members + 1] = {
					id = n, name = m.name, display = m.display or m.name,
					score = m.score or 0,
					owner = (n == rec.owner),
					online = (n ~= nil) and (Players:GetPlayerByUserId(n) ~= nil) or false,
				}
			end
			-- the owner first, then whoever has fought most, then alphabetical
			table.sort(members, function(a, b)
				if a.owner ~= b.owner then return a.owner end
				if a.score ~= b.score then return a.score > b.score end
				return tostring(a.display):lower() < tostring(b.display):lower()
			end)
			mine = {
				id = rec.id, name = rec.name, desc = rec.desc or "",
				emblem = rec.emblem, colour = rec.colour,
				score = (rec.score or 0) + (pending[rec.id] or 0),
				count = #members, max = Guilds.MAX_MEMBERS,
				owner = rec.owner, ownerName = rec.ownerName,
				amOwner = (rec.owner == player.UserId),
				members = members,
			}
		end
	end

	local invites = {}
	if not id then
		for _, inv in ipairs(invitesOf(player.UserId)) do
			invites[#invites + 1] = {
				id = inv.id, name = inv.name, emblem = inv.emblem,
				colour = inv.colour, from = inv.from,
			}
		end
	end

	local top = {}
	for _, t in ipairs(topList()) do
		top[#top + 1] = {
			rank = t.rank, name = t.name, emblem = t.emblem, colour = t.colour,
			score = t.score, count = t.count, mine = (t.id == id),
		}
	end

	return {
		guild = mine, invites = invites, top = top,
		max = Guilds.MAX_MEMBERS,
		online = storeOk,
	}
end

local function push(player)
	if player and player.Parent then
		Net.Guild():FireClient(player, "state", Guild.view(player))
	end
end
Guild.push = push

local function err(player, message)
	Net.Guild():FireClient(player, "err", message)
end

-- Good news uses its own channel. "invitation sent" arriving down the err wire
-- is a sentence the screen paints RED, which is exactly the wrong answer to a
-- button that just worked.
local function note(player, message)
	Net.Guild():FireClient(player, "note", message)
end

-- everybody in this server who is in this guild, so a kick or a rename redraws
-- for the people it happened to rather than only for the person who did it
local function pushGuild(id)
	if not id then return end
	for _, p in ipairs(Players:GetPlayers()) do
		local pr = Profile.get(p)
		if pr and pr.guild == id then push(p) end
	end
end

-- ============ score ============
function Guild.addScore(player, points)
	local p = Profile.get(player)
	local id = p and p.guild
	if not id or not points or points <= 0 then return end
	pending[id] = (pending[id] or 0) + points
	-- the member's own share, so the roster can say who is carrying the guild
	local rec = cache[id] and cache[id].rec
	if rec and rec.members then
		local m = rec.members[tostring(player.UserId)]
		if m then m.score = (m.score or 0) + points end
	end
end

local function flush()
	if not storeOk then return end
	local posted = false
	for id, points in pairs(pending) do
		pending[id] = nil
		if points > 0 then
			local rec = edit(id, function(r)
				if not r then return nil, "gone" end
				r.score = (r.score or 0) + points
				-- the per-member shares this server collected
				local live = cache[id] and cache[id].rec
				if live and live.members and r.members then
					for uid, m in pairs(live.members) do
						if r.members[uid] and (m.score or 0) > (r.members[uid].score or 0) then
							r.members[uid].score = m.score
						end
					end
				end
				return r
			end)
			if rec then
				pcall(function() topStore:SetAsync(id, math.floor(rec.score or 0)) end)
				posted = true
			else
				-- the guild is gone; drop what we were holding for it
				pending[id] = nil
			end
		end
	end
	-- The order just changed, so the copy of it held for drawing is wrong. Left
	-- alone it would go on showing a guild's old score for up to a minute after
	-- that guild's own members watched it earn the points.
	if posted then topCache = nil end
end
Guild.flush = flush

-- ============ the verbs ============
local function memberEntry(player)
	return {
		name = player.Name, display = player.DisplayName,
		joined = os.time(), score = 0,
	}
end

local function create(player, payload)
	local p = Profile.get(player)
	if not p then return err(player, "your profile is still loading") end
	if p.guild then return err(player, "you are already in a guild") end
	if not storeOk then return err(player, "guilds are offline on this server") end

	local name, why = Guilds.cleanName(payload and payload.name)
	if not name then return err(player, why) end
	local desc = Guilds.cleanDesc(payload and payload.desc)

	local cleanName = filtered(player, name)
	local cleanDesc = filtered(player, desc)
	if not cleanName or not cleanDesc then
		return err(player, "could not check that text just now -- try again")
	end
	-- The filter replaces what it does not like with hashes. A name that comes
	-- back full of them is not a name, and storing it would put ##### in the top
	-- ten -- so the player is told rather than quietly given a broken guild.
	if cleanName:find("#") then return err(player, "pick a different name") end

	local key = Guilds.key(name)
	if key == "" then return err(player, "pick a different name") end
	if nameTaken(key) then return err(player, "that name is taken") end

	local id = HttpService:GenerateGUID(false)
	if not claimName(key, id) then return err(player, "that name is taken") end

	local rec = {
		id = id, name = cleanName, key = key, desc = cleanDesc,
		emblem = Guilds.emblemOf(payload and payload.emblem),
		colour = Guilds.isColour(payload and payload.colour)
			and payload.colour or Guilds.DEFAULT_COLOUR,
		owner = player.UserId, ownerName = player.Name,
		members = { [tostring(player.UserId)] = memberEntry(player) },
		score = 0, created = os.time(),
	}
	local written, fail = edit(id, function(existing)
		if existing then return nil, "try again" end   -- a GUID collision, once in never
		return rec
	end)
	if not written then
		releaseName(key, id)
		return err(player, fail or "could not make that guild")
	end
	p.guild = id
	Profile.touch(player)
	pcall(function() topStore:SetAsync(id, 0) end)
	topCache = nil
	push(player)
end

local function editGuild(player, payload)
	local p = Profile.get(player)
	local id = p and p.guild
	if not id then return err(player, "you are not in a guild") end
	local rec = fetch(id, true)
	if not rec then return err(player, "that guild is gone") end
	if rec.owner ~= player.UserId then return err(player, "only the founder can change this") end

	local wantName = payload and payload.name
	local newKey, cleanName = nil, nil
	if type(wantName) == "string" then
		local name, why = Guilds.cleanName(wantName)
		if not name then return err(player, why) end
		newKey = Guilds.key(name)
		if newKey ~= rec.key then
			cleanName = filtered(player, name)
			if not cleanName then return err(player, "could not check that text just now -- try again") end
			if cleanName:find("#") then return err(player, "pick a different name") end
			if nameTaken(newKey) then return err(player, "that name is taken") end
			if not claimName(newKey, id) then return err(player, "that name is taken") end
		else
			newKey = nil          -- same name, nothing to claim
		end
	end

	local cleanDesc = nil
	if type(payload and payload.desc) == "string" then
		cleanDesc = filtered(player, Guilds.cleanDesc(payload.desc))
		if not cleanDesc then
			if newKey then releaseName(newKey, id) end
			return err(player, "could not check that text just now -- try again")
		end
	end

	local oldKey = rec.key
	local written, fail = edit(id, function(r)
		if not r then return nil, "that guild is gone" end
		if r.owner ~= player.UserId then return nil, "only the founder can change this" end
		if cleanName and newKey then r.name = cleanName ; r.key = newKey end
		if cleanDesc then r.desc = cleanDesc end
		if payload.emblem ~= nil then r.emblem = Guilds.emblemOf(payload.emblem) end
		if payload.colour ~= nil and Guilds.isColour(payload.colour) then
			r.colour = payload.colour
		end
		return r
	end)
	if not written then
		if newKey then releaseName(newKey, id) end
		return err(player, fail or "could not save that")
	end
	if newKey and oldKey and oldKey ~= newKey then releaseName(oldKey, id) end
	topCache = nil
	pushGuild(id)
end

local function invite(player, nickname)
	local p = Profile.get(player)
	local id = p and p.guild
	if not id then return err(player, "you are not in a guild") end
	local rec = fetch(id, true)
	if not rec then return err(player, "that guild is gone") end
	if rec.owner ~= player.UserId then return err(player, "only the founder can invite") end
	if countOf(rec) >= Guilds.MAX_MEMBERS then return err(player, "the guild is full") end

	if type(nickname) ~= "string" then return err(player, "type a name") end
	local want = nickname:gsub("%s", "")
	if #want < 3 or #want > 20 then return err(player, "that is not a Roblox name") end

	-- a name that is not a name is a web call that throws, not one that returns
	-- nil, and an unprotected one here would kill the whole handler
	local ok, userId = pcall(function() return Players:GetUserIdFromNameAsync(want) end)
	if not ok or type(userId) ~= "number" then
		return err(player, "there is nobody called " .. want)
	end
	if userId == player.UserId then return err(player, "you are already in it") end
	if rec.members and rec.members[tostring(userId)] then
		return err(player, want .. " is already in your guild")
	end

	local ok2, why = writeInvite(userId, {
		id = id, name = rec.name, emblem = rec.emblem, colour = rec.colour,
		from = player.Name, at = os.time(),
	})
	if not ok2 then return err(player, why or "could not send that invitation") end

	-- if they are standing in this server, they get it now rather than the next
	-- time they open the drawer
	local here = Players:GetPlayerByUserId(userId)
	if here then push(here) end
	note(player, "invitation sent to " .. want)
	push(player)
end

local function accept(player, guildId)
	local p = Profile.get(player)
	if not p then return err(player, "your profile is still loading") end
	if p.guild then return err(player, "leave your guild first") end
	if type(guildId) ~= "string" then return end

	local held = false
	for _, inv in ipairs(invitesOf(player.UserId)) do
		if inv.id == guildId then held = true break end
	end
	if not held then return err(player, "that invitation has expired") end

	-- The seat is taken inside UpdateAsync, which is the only place it can be
	-- taken safely: two people accepting the twentieth seat on two servers both
	-- read nineteen, and only one of them may write twenty.
	local uid = tostring(player.UserId)
	local written, fail = edit(guildId, function(r)
		if not r then return nil, "that guild is gone" end
		r.members = r.members or {}
		if r.members[uid] then return r end
		local n = 0
		for _ in pairs(r.members) do n += 1 end
		if n >= Guilds.MAX_MEMBERS then return nil, "that guild is full" end
		r.members[uid] = memberEntry(player)
		return r
	end)
	if not written then return err(player, fail or "could not join that guild") end

	p.guild = guildId
	Profile.touch(player)
	dropInvite(player.UserId, guildId)
	pushGuild(guildId)
	push(player)
end

local function decline(player, guildId)
	if type(guildId) ~= "string" then return end
	dropInvite(player.UserId, guildId)
	push(player)
end

-- One door out, used by leaving, by a kick and by disbanding a guild of one.
local function removeMember(id, userId)
	local uid = tostring(userId)
	return edit(id, function(r)
		if not r then return nil, "that guild is gone" end
		if r.members then r.members[uid] = nil end
		return r
	end)
end

local function leave(player)
	local p = Profile.get(player)
	local id = p and p.guild
	if not id then return end
	local rec = fetch(id, true)
	if rec and rec.owner == player.UserId then
		return err(player, "the founder cannot leave -- disband it instead")
	end
	removeMember(id, player.UserId)
	p.guild = nil
	Profile.touch(player)
	pushGuild(id)
	push(player)
end

local function kick(player, userId)
	local p = Profile.get(player)
	local id = p and p.guild
	if not id then return end
	userId = tonumber(userId)
	if not userId or userId == player.UserId then return end
	local rec = fetch(id, true)
	if not rec then return err(player, "that guild is gone") end
	if rec.owner ~= player.UserId then return err(player, "only the founder can remove people") end
	removeMember(id, userId)
	local them = Players:GetPlayerByUserId(userId)
	if them then
		local tp = Profile.get(them)
		if tp and tp.guild == id then tp.guild = nil ; Profile.touch(them) end
		push(them)
	end
	pushGuild(id)
	push(player)
end

local function disband(player)
	local p = Profile.get(player)
	local id = p and p.guild
	if not id then return end
	local rec = fetch(id, true)
	if not rec then
		p.guild = nil ; Profile.touch(player) ; return push(player)
	end
	if rec.owner ~= player.UserId then return err(player, "only the founder can disband it") end

	local members = rec.members or {}
	pcall(function() store:RemoveAsync("g_" .. id) end)
	pcall(function() topStore:RemoveAsync(id) end)
	if rec.key then releaseName(rec.key, id) end
	cache[id] = nil
	pending[id] = nil
	topCache = nil

	-- everybody who was in it, here and now; anybody offline finds out the next
	-- time they look, because Guild.view checks the record before it trusts the
	-- profile
	for uid in pairs(members) do
		local them = Players:GetPlayerByUserId(tonumber(uid) or 0)
		if them then
			local tp = Profile.get(them)
			if tp and tp.guild == id then tp.guild = nil ; Profile.touch(them) end
			push(them)
		end
	end
	p.guild = nil
	Profile.touch(player)
	push(player)
end

local function onEvent(player, what, arg)
	if type(what) ~= "string" then return end
	if what == "sync" then push(player)
	elseif what == "create" then create(player, arg)
	elseif what == "edit" then editGuild(player, arg)
	elseif what == "invite" then invite(player, arg)
	elseif what == "accept" then accept(player, arg)
	elseif what == "decline" then decline(player, arg)
	elseif what == "kick" then kick(player, arg)
	elseif what == "leave" then leave(player)
	elseif what == "disband" then disband(player)
	end
end

-- The profile has landed, so we know whether they are in a guild.
function Guild.ready(player)
	push(player)
end

function Guild.start()
	Net.Guild().OnServerEvent:Connect(function(player, what, arg)
		local ok, e = pcall(onEvent, player, what, arg)
		if not ok then
			warn("[GAS] guild " .. player.Name .. ": " .. tostring(e))
			err(player, "something went wrong -- try again")
		end
	end)

	task.spawn(function()
		while true do
			task.wait(FLUSH_EVERY)
			local ok, e = pcall(flush)
			if not ok then warn("[GAS] guild flush: " .. tostring(e)) end
		end
	end)

	-- a server going down still owes the guilds whatever its players earned
	game:BindToClose(function() pcall(flush) end)
end

return Guild
