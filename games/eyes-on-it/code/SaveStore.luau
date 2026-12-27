-- SaveStore: a player's save in a DataStore, held by one server at a time (a session lock). A player who hops from one
-- server to another never gets an older save there, and a server that no longer holds the save never writes over it.
-- A record is { v = 2, data = <the save>, lock = { job, id, t } or nil, saved = os.time() }; a record from before
-- (only the save itself) is read as the save and becomes a record at the first write.
-- * Open(key, id): takes the save for this server (session id) and returns what is in it (nil for a new player). While
--   another session still holds it (its server is writing the player's last session), it waits for that, up to
--   WaitForOther seconds, then takes it anyway; a lock nobody has refreshed for Stale seconds is taken at once.
-- * Write(key, id, data, release): writes the save if this session still holds it ("lost" if not: nothing written),
--   and lets go of it when release is set.
-- Every call is tried again on errors (Retries times, the wait doubling from Backoff seconds). Studio without API
-- access fails at once with "noapi".
local DataStoreService = game:GetService("DataStoreService")

local SaveStore = {}
SaveStore.__index = SaveStore

local VERSION = 2

-- Studio without API access (reading and writing are refused with different words)
local function noApi(err)
	local s = tostring(err)
	return s:find("Studio access to APIs is not allowed", 1, true) ~= nil
		or s:find("API access is not enabled", 1, true) ~= nil
		or s:find("StudioAccessToApisNotAllowed", 1, true) ~= nil
end

-- a copy of v that a DataStore can hold: no NaN or endless numbers (they become 0), only numbers, strings, booleans and
-- tables of them
function SaveStore.Clean(v)
	local t = type(v)
	if t == "number" then
		return (v ~= v or v == math.huge or v == -math.huge) and 0 or v
	elseif t == "string" or t == "boolean" then
		return v
	elseif t == "table" then
		local out = {}
		for k, x in pairs(v) do
			if type(k) == "string" or type(k) == "number" then
				out[k] = SaveStore.Clean(x)
			end
		end
		return out
	end
	return nil
end

-- store: a DataStore (or anything with UpdateAsync); job: this server's id
function SaveStore.new(store, job, opts)
	opts = opts or {}
	return setmetatable({
		store = store,
		job = job,
		retries = opts.Retries or 5,
		backoff = opts.Backoff or 1,
		waitForOther = opts.WaitForOther or 30,
		stale = opts.Stale or 300,
		poll = opts.Poll or 3,
		now = opts.Now or os.time,
		real = typeof(store) == "Instance",
	}, SaveStore)
end

-- wait (a little) for request budget, so a busy server queues its writes instead of having them refused
local function budget()
	local t0 = os.clock()
	while os.clock() - t0 < 5 do
		local ok, left = pcall(function()
			return DataStoreService:GetRequestBudgetForRequestType(Enum.DataStoreRequestType.UpdateAsync)
		end)
		if not ok or left > 0 then
			return
		end
		task.wait(0.5)
	end
end

-- one UpdateAsync, tried again on errors; returns true, or false and why ("noapi" or the last error)
function SaveStore:_update(key, transform)
	local wait = self.backoff
	local lastErr = nil
	for attempt = 1, self.retries do
		if self.real then
			budget()
		end
		local ok, err = pcall(self.store.UpdateAsync, self.store, key, transform)
		if ok then
			return true
		end
		lastErr = err
		if noApi(err) then
			return false, "noapi"
		end
		warn(("[SaveStore] %s: try %d of %d failed: %s"):format(key, attempt, self.retries, tostring(err)))
		if attempt < self.retries then
			task.wait(wait)
			wait *= 2
		end
	end
	return false, tostring(lastErr)
end

-- takes the save for this session; returns data (nil: a new player) and "ok", or nil and "noapi" / "failed"
function SaveStore:Open(key, id)
	local started = os.clock()
	while true do
		local force = os.clock() - started >= self.waitForOther
		local data, held = nil, false
		local ok, why = self:_update(key, function(old)
			data, held = nil, false
			local saved = old
			if type(old) == "table" and old.v ~= nil then
				local lock = old.lock
				if lock and lock.id ~= id and not force and self.now() - (lock.t or 0) < self.stale then
					held = true
					return nil -- another session still has it: leave it be
				end
				saved = old.data
			end
			data = saved
			return { v = VERSION, data = saved, lock = { job = self.job, id = id, t = self.now() },
				saved = type(old) == "table" and old.saved or nil }
		end)
		if not ok then
			return nil, why == "noapi" and "noapi" or "failed"
		end
		if not held then
			return data, "ok"
		end
		task.wait(self.poll)
	end
end

-- writes data if this session still holds the save, and lets go of it on release; returns "ok", "lost" (another
-- session holds it now: nothing written), "noapi" or "failed"
function SaveStore:Write(key, id, data, release)
	local clean = SaveStore.Clean(data)
	local lost = false
	local ok, why = self:_update(key, function(old)
		lost = false
		if type(old) == "table" and old.v ~= nil and not (old.lock and old.lock.id == id) then
			lost = true
			return nil
		end
		return { v = VERSION, data = clean, lock = (not release) and { job = self.job, id = id, t = self.now() } or nil,
			saved = self.now() }
	end)
	if not ok then
		return why == "noapi" and "noapi" or "failed"
	end
	return lost and "lost" or "ok"
end

return SaveStore
