--!nonstrict
-- EventDirector — plays one night's schedule from the Nights table.
-- It owns no content of its own: everything it does comes out of the config.

local ReplicatedStorage = game:GetService("ReplicatedStorage")

local Static      = ReplicatedStorage:WaitForChild("Static")
local Net         = require(Static:WaitForChild("Net"))
local Cfg         = Static:WaitForChild("Config")
local Nights      = require(Cfg:WaitForChild("Nights"))
local GameState   = require(script.Parent:WaitForChild("GameState"))
local WorldEvents = require(script.Parent:WaitForChild("WorldEvents"))
local RadioServer  = require(script.Parent:WaitForChild("RadioServer"))

local EventDirector = {}

local sequenceFired: string? = nil

-- The fake crash is the only beat whose length the client controls: both
-- dialog buttons skip the wait. Sleeping a fixed 45.5 s here either cuts the
-- set piece short or strands the player on the snap screen with night 5 not
-- yet started. So the client reports in, and the timer is only a ceiling.
local sequenceDone = false
Net.on("SequenceDone", function(plr)
	if plr == GameState.player then sequenceDone = true end
end)

local function toPlayer(remote: string, ...)
	local plr = GameState.player
	if plr then Net.fire(remote, plr, ...) end
end

function EventDirector.dispatch(e, night: number)
	if e.act == "Say" then
		toPlayer("Subtitle", e.text, e.dur or 4, e.speaker)

	elseif e.act == "Mix" then
		toPlayer("Ambience", e.mix, e.fade or 4)

	elseif e.act == "Flicker" then
		toPlayer("Glitch", "Flicker", { level = e.level or 0 })

	elseif e.act == "Client" then
		-- every illusion goes down this path; the server never simulates them
		toPlayer("Glitch", e.glitch, e.payload)
		if e.glitch == "FakeDisconnect" then
			sequenceFired = "FakeDisconnect"
		end

	elseif e.act == "World" then
		local fn = WorldEvents.Actions[e.action]
		if fn then
			local ok, err = pcall(fn, e)
			if not ok then
				warn(("[Помехи] world action %s failed: %s"):format(tostring(e.action), tostring(err)))
			end
		else
			warn("[Помехи] unknown world action: " .. tostring(e.action))
		end
	end
end

-- Runs until the night is over. `alive` lets a night jump or an ending cut it
-- short without leaving an orphaned loop behind.
-- Returns "time" | "sequence" | "aborted".
function EventDirector.runNight(night: number, alive: () -> boolean): string
	local cfg = Nights.get(night)
	if not cfg then return "time" end

	sequenceFired = nil
	sequenceDone = false

	toPlayer("Ambience", cfg.mix, 3)
	toPlayer("Glitch", "Flicker", { level = cfg.flicker or 0 })

	local events = table.clone(cfg.events)
	table.sort(events, function(a, b) return a.t < b.t end)

	local bstate = {}
	for i = 1, #cfg.broadcasts do bstate[i] = "pending" end

	local t0 = os.clock()
	local nextIdx = 1

	while alive() do
		local now = os.clock() - t0
		GameState.elapsed = now

		while events[nextIdx] and events[nextIdx].t <= now do
			EventDirector.dispatch(events[nextIdx], night)
			nextIdx += 1
		end

		for i, b in ipairs(cfg.broadcasts) do
			if bstate[i] == "pending" and now >= b.at then
				bstate[i] = "open"
				RadioServer.openWindow()
			elseif bstate[i] == "open" then
				if not RadioServer.isWindowOpen() then
					bstate[i] = "done"          -- the player made the call
				elseif now >= b.at + b.grace then
					bstate[i] = "done"
					RadioServer.closeWindow(true)
				end
			end
		end

		-- Night 4 does not end on the clock; the set piece ends it.
		if sequenceFired then
			local s = Nights.Sequences[sequenceFired]
			local ceiling = os.clock() + (s.screen + s.rollback + s.snap) * 1.6 + 5
			while alive() and not sequenceDone and os.clock() < ceiling do task.wait(0.1) end
			return alive() and "sequence" or "aborted"
		end

		if now >= cfg.duration then return "time" end
		task.wait(0.1)
	end

	return "aborted"
end

return EventDirector
