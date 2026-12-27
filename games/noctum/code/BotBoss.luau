-- ServerScriptService.Match.BotBoss (task #431): the monster with nobody to play it - a lone player's round. A server
-- with one player on it (and nobody to send him to: ServerFill) doesn't keep him waiting in an empty lobby: after a
-- short wait his round starts with him as the survivor, and the monster is played here, on the server (MatchServer:
-- Match.BotBoss is its body - the same Blender body, clips, blows, finishing moves and drags a player's monster has).
-- It plays fair and a little slower than a player would (SpeedMul):
--   * it sees him - in front of it (FOV), not through the location's walls or a shut door (Colliders, the terrain, the
--     doors' blockers), farther when his torch is on - and hears him running (HearRun; squatting: never);
--   * seen, it chases him (straight at him when the way is clear, else along a path - PathfindingService) and strikes
--     once he is in reach for ReactTime (the round's own blow: Match's attack - Wounds, Kill, the sounds);
--   * lost, it goes where it saw or heard him last; nothing new for a while, it gets a hunch of where he is now
--     (SenseEvery: near him, not on him) or walks from one hiding place to the next; the first NoHunch s of the round
--     no hunches - only its eyes and ears (a newcomer gets to look round first);
--   * somebody's first wound (its blow, or a hiding place it dragged him out of) gives him a head start once he is
--     free: it stands FirstWoundHold s, and his hit's adrenaline (Wounds: free running a little faster than the
--     sprint) lasts FirstWoundRun s;
--   * a hiding place it saw him get into (SeenHide s before he was hidden) it searches (Hiding.Search: dragged out);
--     on a hunch it tries the places near it now and then (the right one only sometimes);
--   * a shut door in its way it pulls open, a bolted one it beats in (Doors.BotUse): where it goes is in a shut room,
--     it goes in by that room's door; a shut door it sees (they all stand open when the round starts: somebody shut
--     it) it goes to, opens or breaks, and looks in the hiding place behind it; stunned, breaking a door, in a
--     finishing move or a drag it stands still;
--   * its body never falls over (it is stood up again), and a ledge its path goes over that a body this size doesn't
--     step up (a ship's side onto the gangway) it hops (HopPower) when it gets stuck at it.
--   * (Nov 8, 2026: a streamer played a whole round and never saw the monster - it wandered for ~2 minutes) till it has
--     seen somebody once, it goes for the nearest survivor where he is now (TrackEvery: his place again) and a little
--     faster (ApproachMul): the first meeting comes within the round's first half minute.
-- BotBoss.Start(match, body, attack) once the intro is over (it waits Grace s more), Stop() when the round ends.
local PathfindingService = game:GetService("PathfindingService")
local Players = game:GetService("Players")

local Hiding = require(script.Parent.Hiding)
local Doors = require(script.Parent.Doors)
local Wounds = require(script.Parent.Wounds)

local BotBoss = {}
BotBoss.SpeedMul = 0.9        -- of a player monster's speed (MatchServer applies it: Boss.CurrentSpeed)
BotBoss.Grace = 2             -- s after the intro before it moves (Nov 8, 2026: 6 before)
BotBoss.ApproachMul = 1.3     -- (Nov 8, 2026) its speed (of a player monster's) till it has seen somebody once
BotBoss.TrackEvery = 3        -- (Nov 8, 2026) s between looks at where the nearest survivor is now, till then
BotBoss.Tick = 0.1            -- s between its thoughts
BotBoss.SightFar = 50         -- studs it sees him in the dark
BotBoss.SightLit = 75         -- ... his torch on
BotBoss.SightNear = 12        -- studs it notices him whichever way it faces
BotBoss.FOV = math.cos(math.rad(65))
BotBoss.HearRun = 30          -- studs it hears him run (through walls)
BotBoss.RunSpeed = 17         -- studs/s: that fast is running
BotBoss.ReactTime = 0.25      -- s he has to be in reach before the blow
BotBoss.Forget = 14           -- s after the last sight / sound it stops going there
BotBoss.SeenHide = 5          -- s: hidden this soon after it saw him - it saw where
BotBoss.SenseEvery = { 14, 24 }   -- s of nothing before a hunch (Nov 8, 2026: 22-38 before)
BotBoss.SenseSpread = 18      -- studs: how far off the hunch is
BotBoss.HunchRightSpot = 0.4  -- a hunch while he hides: the right hiding place this often
BotBoss.SearchReach = 8       -- studs from a hiding place it searches from
BotBoss.Repath = 0.8          -- s between paths while it chases
BotBoss.StuckTime = 1.6       -- s without getting anywhere: another way
BotBoss.RetryPath = 1         -- s after no path was found before it looks for one again (straight at it meanwhile)
BotBoss.DoorSight = 45        -- studs it notices a shut door
BotBoss.DoorAgain = 40        -- s before it goes to the same shut door again
BotBoss.HopPower = 42         -- its hop when stuck at a ledge (~4.5 studs up)
BotBoss.NoHunch = 15          -- s from the round's start (the intro over) before its first hunch (Nov 8, 2026: 90 before;
                              -- till its first sighting it tracks him anyway: TrackEvery)
BotBoss.FirstWoundHold = 2.5  -- s it stands after its first blow on somebody
BotBoss.FirstWoundRun = 4.5   -- s of his adrenaline then (a hit's is Config.Survivor.Adrenaline: 2.5)

local match: any = nil
local body: Model? = nil
local attack: ((Model) -> any)? = nil
local running = false
local token = 0

-- what it knows
local mem = {
	SeenAt = -1e9, SeenPos = nil :: Vector3?, SeenChar = nil :: Model?,
	HeardAt = -1e9, HeardPos = nil :: Vector3?,
	HunchAt = 0, NextHunch = 0, HunchNear = 10,
	Goal = nil :: Vector3?, GoalKind = "", GoalSpot = nil :: BasePart?, GoalSince = 0, GoalDoor = nil :: Instance?,
	DoorTried = {} :: { [Instance]: number },
	InReachSince = nil :: number?,
	Searched = {} :: { [BasePart]: number },
	Wounded = {} :: { [Model]: boolean },   -- the ones it has wounded (the first wound gives a head start)
	Left = {} :: { [Model]: number },       -- their hits left as last seen (Wounds)
	Pending = {} :: { [Model]: boolean },   -- a head start owed (given once he is free: not Caught)
	HoldUntil = 0,
	EverSeen = false,   -- (Nov 8, 2026) it has seen somebody this round
	TrackAt = 0,        -- when it looks again where the nearest survivor is (till EverSeen)
}
-- its way
local way = { Points = nil :: { Vector3 }?, I = 1, For = nil :: Vector3?, At = 0, Fails = 0, Failed = false }
local stuck = { Pos = nil :: Vector3?, At = 0, Hop = 0 }
BotBoss.Log = {}

local function note(s: string)
	table.insert(BotBoss.Log, string.format("%.1f %s", os.clock(), s))
	if #BotBoss.Log > 60 then
		table.remove(BotBoss.Log, 1)
	end
end

local function flat(v: Vector3): Vector3
	return Vector3.new(v.X, 0, v.Z)
end

-- the survivors it could go after: alive, in the round, not caught
local function targets(): { Model }
	local out = {}
	for _, r in ipairs(match:AliveSurvivorRoots()) do
		table.insert(out, r.Parent :: Model)
	end
	return out
end

-- what stops its eyes: the location's walls and ground, the shut doors
local sight = RaycastParams.new()
sight.FilterType = Enum.RaycastFilterType.Include
sight.IgnoreWater = true
local function refreshSight()
	local list: { Instance } = { workspace.Terrain }
	local map = match and match.Map
	if map then
		for _, n in ipairs({ "Colliders", "Doors" }) do
			local f = map:FindFirstChild(n)
			if f then
				table.insert(list, f)
			end
		end
	end
	sight.FilterDescendantsInstances = list
end

local function eye(root: BasePart): Vector3
	return root.Position + Vector3.new(0, 2.5, 0)
end

local function clear(a: Vector3, b: Vector3): boolean
	return workspace:Raycast(a, b - a, sight) == nil
end

-- does it see him now
local function sees(root: BasePart, char: Model): boolean
	local tr = char:FindFirstChild("HumanoidRootPart") :: BasePart?
	if not tr or char:GetAttribute("Hidden") then
		return false
	end
	local d = tr.Position - root.Position
	local dist = d.Magnitude
	local head = char:FindFirstChild("Head")
	local light = head and head:FindFirstChild("Flashlight")
	local far = if light and light:IsA("Light") and light.Enabled then BotBoss.SightLit else BotBoss.SightFar
	if dist > far then
		return false
	end
	if dist > BotBoss.SightNear then
		local f = flat(d)
		if f.Magnitude > 0.1 and root.CFrame.LookVector:Dot(f.Unit) < BotBoss.FOV then
			return false
		end
	end
	return clear(eye(root), tr.Position + Vector3.new(0, 1, 0))
end

-- does it hear him run
local function hears(root: BasePart, char: Model): boolean
	local tr = char:FindFirstChild("HumanoidRootPart") :: BasePart?
	if not tr or char:GetAttribute("Hidden") or char:GetAttribute("Crouching") then
		return false
	end
	local v = tr.AssemblyLinearVelocity
	return flat(v).Magnitude >= BotBoss.RunSpeed and (tr.Position - root.Position).Magnitude <= BotBoss.HearRun
end

local function hideSpot(name: any): BasePart?
	local f = match.Points and match.Points:FindFirstChild("HideSpots")
	local s = f and type(name) == "string" and f:FindFirstChild(name)
	return if s and s:IsA("BasePart") then s else nil
end

-- where it stands to search a hiding place: the spot's way out (Hiding: Exit), else the spot itself
local function spotStand(spot: BasePart): Vector3
	local ex = spot:GetAttribute("Exit")
	if typeof(ex) == "CFrame" then
		return ex.Position
	elseif typeof(ex) == "Vector3" then
		return ex
	end
	return spot.Position
end

-- ---------------------------------------------------------------- moving
local agent = { AgentRadius = 2.2, AgentHeight = 5.5, AgentCanJump = false, AgentCanClimb = false, WaypointSpacing = 4 }

local function stop(hum: Humanoid, root: BasePart)
	hum:Move(Vector3.zero)
	hum:MoveTo(root.Position)
	way.Points = nil
end

-- a hop over a ledge it is stuck at (a monster can't jump otherwise: JumpPower 0)
local function hop(hum: Humanoid, root: BasePart)
	local now = os.clock()
	if now - stuck.Hop < 1.5 or hum.FloorMaterial == Enum.Material.Air then
		return
	end
	stuck.Hop = now
	local me = body :: Model
	me:SetAttribute("ServerMoveAt", now)   -- MovementGuard: the server moves it
	hum.UseJumpPower = true
	hum.JumpPower = BotBoss.HopPower
	hum.Jump = true
	task.delay(0.5, function()
		if hum.Parent then
			hum.JumpPower = 0
		end
	end)
end

-- fallen over (a knock on spawning, a tumble off a ledge): stood up again where it is
local function upright(hum: Humanoid, root: BasePart)
	if root.CFrame.UpVector.Y >= 0.7 then
		return
	end
	local look = flat(root.CFrame.LookVector)
	if look.Magnitude < 0.1 then
		look = flat(-root.CFrame.UpVector)
	end
	if look.Magnitude < 0.1 then
		look = Vector3.xAxis
	end
	local at = root.Position + Vector3.new(0, 1, 0)
	local me = body :: Model
	me:SetAttribute("ServerMoveAt", os.clock())
	root.AssemblyAngularVelocity = Vector3.zero
	root.CFrame = CFrame.lookAt(at, at + look.Unit)
	hum:ChangeState(Enum.HumanoidStateType.Running)
	note("upright")
end

-- a path to `goal` (nil: none found)
local function pathTo(root: BasePart, goal: Vector3): { Vector3 }?
	local path = PathfindingService:CreatePath(agent)
	local ok = pcall(function()
		path:ComputeAsync(root.Position, goal)
	end)
	if not ok or path.Status ~= Enum.PathStatus.Success then
		return nil
	end
	local pts = {}
	for _, w in ipairs(path:GetWaypoints()) do
		table.insert(pts, w.Position)
	end
	return pts
end

-- straight there: near, nothing in the way at the knees and at the chest, and ground all along
local function straight(root: BasePart, goal: Vector3): boolean
	local d = goal - root.Position
	if flat(d).Magnitude > 30 or math.abs(d.Y) > 4 then
		return false
	end
	local low = root.Position + Vector3.new(0, -1, 0)
	return clear(low, goal + Vector3.new(0, -1, 0)) and clear(root.Position + Vector3.new(0, 1.5, 0), goal + Vector3.new(0, 1.5, 0))
end

-- a shut door near it that stands between it and where it goes: pulled open / beaten in
local function doorInWay(root: BasePart, goal: Vector3): boolean
	for _, door in ipairs(Doors.List()) do
		if door:GetAttribute("State") == "Closed" and not door:GetAttribute("Sealed") then
			local b = Doors.Blocker(door)
			if b and (b.Position - root.Position).Magnitude <= 11 then
				local p = RaycastParams.new()
				p.FilterType = Enum.RaycastFilterType.Include
				p.FilterDescendantsInstances = { b }
				if workspace:Raycast(root.Position, goal - root.Position, p) or (b.Position - goal).Magnitude < 6 then
					if Doors.BotUse(door, body :: Model) then
						note("door " .. door.Name .. (if door:GetAttribute("Locked") then " (breaks)" else " (opens)"))
						return true
					end
				end
			end
		end
	end
	return false
end

-- `goal` is in a room whose doors are all shut (and it is not in there itself): the door to go in by, the nearest
local function shutRoomDoor(goal: Vector3, root: BasePart): Instance?
	local doors = Doors.DoorsInto(goal)
	if #doors == 0 then
		return nil
	end
	local best, bestD = nil, math.huge
	for _, door in ipairs(doors) do
		if door:GetAttribute("State") ~= "Closed" then
			return nil   -- a way in stands open
		end
		local b = if door:GetAttribute("Sealed") then nil else Doors.Blocker(door)
		local d = if b then (b.Position - root.Position).Magnitude else math.huge
		if d < bestD then
			best, bestD = door, d
		end
	end
	if best and table.find(Doors.DoorsInto(root.Position), best) then
		return nil
	end
	return best
end

-- at a shut door (in reach of it): pulls it open / starts beating it in; true: it is at it
local function atDoor(hum: Humanoid, root: BasePart, door: Instance): boolean
	local b = Doors.Blocker(door)
	if not b or (b.Position - root.Position).Magnitude > Doors.Reach - 2 then
		return false
	end
	stop(hum, root)
	local f = flat(b.Position - root.Position)
	if f.Magnitude > 0.1 then
		root.CFrame = CFrame.lookAt(root.Position, root.Position + f)
	end
	if Doors.BotUse(door, body :: Model) then
		note("door " .. door.Name .. (if door:GetAttribute("Locked") then " (breaks)" else " (opens)"))
	end
	return true
end

-- a shut door it sees (not one it went to lately)
local function noticeDoor(root: BasePart): Instance?
	local now = os.clock()
	local best, bestD = nil, BotBoss.DoorSight
	for _, door in ipairs(Doors.List()) do
		if door:GetAttribute("State") == "Closed" and not door:GetAttribute("Sealed")
			and now - (mem.DoorTried[door] or -1e9) > BotBoss.DoorAgain then
			local b = Doors.Blocker(door)
			if b then
				local d = b.Position - root.Position
				local dist = d.Magnitude
				local f = flat(d)
				if dist < bestD and (dist <= BotBoss.SightNear or f.Magnitude < 0.1 or root.CFrame.LookVector:Dot(f.Unit) >= BotBoss.FOV) then
					local e = eye(root)
					local hit = workspace:Raycast(e, b.Position - e, sight)
					if not hit or hit.Instance:IsDescendantOf(door) then
						best, bestD = door, dist
					end
				end
			end
		end
	end
	return best
end

-- one step towards `goal`; true: it is there (within `near`)
local function goTowards(hum: Humanoid, root: BasePart, goal: Vector3, near: number, chasing: boolean): boolean
	local now = os.clock()
	if flat(goal - root.Position).Magnitude <= near and math.abs(goal.Y - root.Position.Y) < 6 then
		return true
	end
	-- in a shut room: in by its door - to the door, then open it / beat it in
	local door = shutRoomDoor(goal, root)
	if door then
		if atDoor(hum, root, door) then
			return false
		end
		goal = Doors.Outside(door, root.Position)
		chasing = false
	elseif doorInWay(root, goal) then
		stop(hum, root)
		return false
	end
	if straight(root, goal) then
		way.Points = nil
		hum:MoveTo(goal)
	else
		local same = way.For ~= nil and (way.For - goal).Magnitude <= 6
		local stale = way.Points == nil or not same or (chasing and now - way.At > BotBoss.Repath)
		if stale and way.Failed and same and now - way.At < BotBoss.RetryPath then
			hum:MoveTo(goal)   -- no way found a moment ago: straight at it meanwhile
		else
			if stale then
				way.At, way.For, way.I = now, goal, 2
				way.Points = pathTo(root, goal)
				way.Failed = way.Points == nil
				if way.Failed then
					way.Fails += 1
				else
					way.Fails = 0
				end
			end
			local pts = way.Points
			if pts then
				while way.I <= #pts and flat(pts[way.I] - root.Position).Magnitude < 3 do
					way.I += 1
				end
				local wp = pts[math.min(way.I, #pts)]
				if wp then
					hum:MoveTo(wp)
				end
				if way.I > #pts then
					way.Points = nil
				end
			else
				hum:MoveTo(goal)
			end
		end
	end
	-- not getting anywhere: another way next time
	if not stuck.Pos or (root.Position - stuck.Pos).Magnitude > 1.5 then
		stuck.Pos, stuck.At = root.Position, now
	elseif now - stuck.At > BotBoss.StuckTime then
		stuck.Pos, stuck.At = root.Position, now
		way.Points = nil
		way.Fails += 1
		note("stuck")
		hop(hum, root)
	end
	return false
end

-- ---------------------------------------------------------------- deciding
-- the round's survivors, caught ones too
local function survivors(): { Model }
	local out = {}
	for p, role in pairs(match.Roles or {}) do
		if role == "Survivor" and typeof(p) == "Instance" and p:IsA("Player") and p.Character then
			table.insert(out, p.Character)
		end
	end
	return out
end

-- somebody's first wound (a monster's hit: Wounds sets HitGraceUntil - a window's cut doesn't): a head start once
-- he is free (a drag out of a hiding place over) - it stands a moment, his adrenaline lasts longer
local function headStarts()
	local now = workspace:GetServerTimeNow()
	for _, c in ipairs(survivors()) do
		local h = c:FindFirstChildOfClass("Humanoid")
		if h then
			local left = Wounds.HitsLeft(h)
			local was = mem.Left[c]
			mem.Left[c] = left
			if was and left < was and left > 0 and not mem.Wounded[c] and (c:GetAttribute("HitGraceUntil") or 0) > now then
				mem.Wounded[c] = true
				mem.Pending[c] = true
			end
			if mem.Pending[c] and not c:GetAttribute("Caught") then
				mem.Pending[c] = nil
				if left > 0 then
					mem.HoldUntil = os.clock() + BotBoss.FirstWoundHold
					local till = now + BotBoss.FirstWoundRun
					if (c:GetAttribute("AdrenalineUntil") or 0) < till then
						c:SetAttribute("AdrenalineUntil", till)
					end
					note("head start " .. c.Name)
				end
			end
		end
	end
end

local function setGoal(kind: string, pos: Vector3?, spot: BasePart?)
	if mem.GoalKind ~= kind or (pos and mem.Goal and (pos - mem.Goal).Magnitude > 6) or mem.GoalSpot ~= spot then
		mem.GoalSince = os.clock()
		if mem.GoalKind ~= kind then
			note(kind .. (if spot then " " .. spot.Name else ""))
		end
	end
	mem.GoalKind, mem.Goal, mem.GoalSpot = kind, pos, spot
end

-- a hiding place to try: near `pos`, not tried lately
local function spotNear(pos: Vector3, avoid: BasePart?): BasePart?
	local f = match.Points and match.Points:FindFirstChild("HideSpots")
	if not f then
		return nil
	end
	local best, bestD = nil, math.huge
	local now = os.clock()
	for _, s in ipairs(f:GetChildren()) do
		if s:IsA("BasePart") and s ~= avoid and now - (mem.Searched[s] or -1e9) > 45 then
			local d = (s.Position - pos).Magnitude + math.random() * 10
			if d < bestD then
				best, bestD = s, d
			end
		end
	end
	return best
end

-- the hiding place behind a door it just opened (in that room, not tried lately): the nearest to the door
local function spotBehind(door: Instance): BasePart?
	local f = match.Points and match.Points:FindFirstChild("HideSpots")
	local b = Doors.Blocker(door)
	if not (f and b) then
		return nil
	end
	local best, bestD = nil, math.huge
	local now = os.clock()
	for _, s in ipairs(f:GetChildren()) do
		if s:IsA("BasePart") and now - (mem.Searched[s] or -1e9) > 45 and (s.Position - b.Position).Magnitude < 40
			and table.find(Doors.DoorsInto(s.Position), door) then
			local d = (s.Position - b.Position).Magnitude
			if d < bestD then
				best, bestD = s, d
			end
		end
	end
	return best
end

local function wander(root: BasePart)
	-- a hiding place somewhere (the survivors' places, so it walks the location), else round about where it is
	local f = match.Points and match.Points:FindFirstChild("HideSpots")
	local list = f and f:GetChildren() or {}
	if #list > 0 then
		local s = list[math.random(1, #list)]
		if s:IsA("BasePart") then
			setGoal("Wander", spotStand(s), nil)
			return
		end
	end
	local a = math.random() * math.pi * 2
	setGoal("Wander", root.Position + Vector3.new(math.cos(a), 0, math.sin(a)) * 30, nil)
end

local function think(hum: Humanoid, root: BasePart)
	local now = os.clock()
	local list = targets()
	if #list == 0 then
		stop(hum, root)
		return
	end
	-- what it sees and hears now
	local seen: Model? = nil
	local seenD = math.huge
	for _, c in ipairs(list) do
		local tr = c:FindFirstChild("HumanoidRootPart") :: BasePart
		if sees(root, c) then
			local d = (tr.Position - root.Position).Magnitude
			if d < seenD then
				seen, seenD = c, d
			end
		elseif hears(root, c) then
			mem.HeardAt, mem.HeardPos = now, tr.Position
		end
	end
	if seen then
		if now - mem.SeenAt > 3 then
			note("sees " .. seen.Name)
		end
		mem.SeenAt, mem.SeenChar = now, seen
		mem.EverSeen = true
		mem.SeenPos = (seen:FindFirstChild("HumanoidRootPart") :: BasePart).Position
	end
	-- the one it is after got into a hiding place right under its eyes: that one it searches
	local prey = mem.SeenChar
	if prey and prey.Parent and prey:GetAttribute("Hidden") and now - mem.SeenAt <= BotBoss.SeenHide then
		local spot = hideSpot(prey:GetAttribute("Hidden"))
		if spot then
			setGoal("Search", spotStand(spot), spot)
			mem.SeenAt = -1e9   -- (it goes there once)
		end
	end
	-- the blow: somebody in reach (and in front of it) a moment
	local seenRoot = seen and seen:FindFirstChild("HumanoidRootPart") :: BasePart?
	if seenRoot and seenD <= (match.Boss and match.Boss.Attack and match.Boss.Attack.Range or 9) * 0.85
		and not Doors.ShutIn(seenRoot.Position) then
		local tr = seenRoot
		local f = flat(tr.Position - root.Position)
		if f.Magnitude > 0.1 then
			root.CFrame = CFrame.lookAt(root.Position, root.Position + f)
		end
		mem.InReachSince = mem.InReachSince or now
		if now - mem.InReachSince >= BotBoss.ReactTime and attack then
			local vh = seen:FindFirstChildOfClass("Humanoid")
			local before = if vh then Wounds.HitsLeft(vh) else 0
			attack(body :: Model)
			local after = if vh then Wounds.HitsLeft(vh) else 0
			if vh and after < before then
				note("hit " .. seen.Name .. " (" .. after .. " left)")
			end
		end
	else
		mem.InReachSince = nil
	end
	-- where to go
	if seen then
		setGoal("Chase", mem.SeenPos, nil)
	elseif mem.GoalKind == "Search" and mem.GoalSpot then
		-- (searching: below)
	elseif mem.SeenPos and now - mem.SeenAt <= BotBoss.Forget then
		setGoal("LastSeen", mem.SeenPos, nil)
	elseif mem.HeardPos and now - mem.HeardAt <= BotBoss.Forget then
		setGoal("Heard", mem.HeardPos, nil)
	elseif mem.GoalKind == "Door" and mem.GoalDoor then
		-- (a shut door: below)
	elseif not mem.EverSeen then
		-- (Nov 8, 2026) not seen anybody yet: it goes for the nearest survivor, where he is now
		if now >= mem.TrackAt or mem.Goal == nil then
			mem.TrackAt = now + BotBoss.TrackEvery
			local best, bestD = nil, math.huge
			for _, c in ipairs(list) do
				local tr = c:FindFirstChild("HumanoidRootPart") :: BasePart
				local d = (tr.Position - root.Position).Magnitude
				if d < bestD then
					best, bestD = c, d
				end
			end
			if best then
				local hidden = hideSpot(best:GetAttribute("Hidden"))
				if hidden then
					-- hidden: a hiding place near his (his own only sometimes), as a hunch has it
					local spot = if math.random() < BotBoss.HunchRightSpot then hidden else (spotNear(hidden.Position, hidden) or hidden)
					setGoal("Search", spotStand(spot), spot)
				else
					setGoal("Track", (best:FindFirstChild("HumanoidRootPart") :: BasePart).Position, nil)
				end
			end
		end
	else
		local door = noticeDoor(root)
		if door then
			mem.GoalDoor = door
			setGoal("Door", Doors.Outside(door, root.Position), nil)
		elseif now >= mem.NextHunch then
			-- a hunch: about where he is (it goes till it is HunchNear him; in a hiding place: a place near his - his
			-- own only sometimes)
			mem.NextHunch = now + math.random(BotBoss.SenseEvery[1], BotBoss.SenseEvery[2])
			local c = list[math.random(1, #list)]
			local tr = c:FindFirstChild("HumanoidRootPart") :: BasePart
			local hidden = hideSpot(c:GetAttribute("Hidden"))
			if hidden then
				local spot = if math.random() < BotBoss.HunchRightSpot then hidden else (spotNear(hidden.Position, hidden) or hidden)
				setGoal("Search", spotStand(spot), spot)
			else
				mem.HunchNear = BotBoss.SenseSpread * (0.4 + 0.6 * math.random())
				setGoal("Hunch", tr.Position, nil)
			end
		elseif mem.Goal == nil or mem.GoalKind == "Chase" or mem.GoalKind == "LastSeen" or mem.GoalKind == "Heard"
			or mem.GoalKind == "Door" then
			wander(root)
		end
	end
	-- go
	local goal = mem.Goal
	if not goal then
		stop(hum, root)
		return
	end
	if mem.GoalKind == "Door" and mem.GoalDoor then
		local door = mem.GoalDoor
		if door:GetAttribute("State") ~= "Closed" then
			-- open now: a look inside - the hiding place behind it
			mem.DoorTried[door] = now
			mem.GoalDoor = nil
			local spot = spotBehind(door)
			if spot then
				setGoal("Search", spotStand(spot), spot)
			else
				mem.Goal = nil
				wander(root)
			end
		elseif now - mem.GoalSince > 25 then
			mem.DoorTried[door] = now   -- (can't get to it)
			mem.GoalDoor = nil
			mem.Goal = nil
			wander(root)
		elseif not atDoor(hum, root, door) then
			goTowards(hum, root, goal, 1.5, false)
		end
		return
	end
	if mem.GoalKind == "Search" and mem.GoalSpot then
		local spot = mem.GoalSpot
		local there = goTowards(hum, root, goal, BotBoss.SearchReach - 2, false)
		if (there or (spot.Position - root.Position).Magnitude <= BotBoss.SearchReach) and not Doors.ShutIn(spot.Position) then
			-- there: a moment's hold (as a player's search prompt), then the search
			stop(hum, root)
			local f = flat(spot.Position - root.Position)
			if f.Magnitude > 0.1 then
				root.CFrame = CFrame.lookAt(root.Position, root.Position + f)
			end
			task.wait(Hiding.SearchHold or 1)
			if running and body and body.Parent and not body:GetAttribute("Stunned") then
				local found = Hiding.Search(match, spot, body)
				note("search " .. spot.Name .. " -> " .. tostring(found and found.Name))
			end
			mem.Searched[spot] = os.clock()
			mem.GoalSpot = nil
			wander(root)
		elseif os.clock() - mem.GoalSince > 25 then
			mem.Searched[spot] = os.clock()   -- (can't get there)
			mem.GoalSpot = nil
			wander(root)
		end
		return
	end
	local near = if mem.GoalKind == "Chase" then 2 elseif mem.GoalKind == "Hunch" then mem.HunchNear else 4
	if goTowards(hum, root, goal, near, mem.GoalKind == "Chase") then
		if mem.GoalKind ~= "Chase" then
			-- got there and nothing: it forgets it and looks elsewhere
			if mem.GoalKind == "LastSeen" then
				mem.SeenPos = nil
			elseif mem.GoalKind == "Heard" then
				mem.HeardPos = nil
			end
			mem.Goal = nil
			wander(root)
		end
	elseif mem.GoalKind ~= "Chase" and (os.clock() - mem.GoalSince > 30 or way.Fails >= 4) then
		way.Fails = 0
		mem.Goal = nil
		mem.SeenPos, mem.HeardPos = nil, nil
		wander(root)
	end
end

-- ---------------------------------------------------------------- the round
function BotBoss.Start(m: any, model: Model, attackFn: (Model) -> any)
	BotBoss.Stop()
	match, body, attack = m, model, attackFn
	running = true
	token += 1
	local my = token
	table.clear(BotBoss.Log)
	mem.SeenAt, mem.SeenPos, mem.SeenChar = -1e9, nil, nil
	mem.HeardAt, mem.HeardPos = -1e9, nil
	mem.Goal, mem.GoalKind, mem.GoalSpot, mem.GoalDoor = nil, "", nil, nil
	mem.InReachSince = nil
	mem.Searched = {}
	mem.DoorTried = {}
	mem.Wounded = {}
	mem.Left = {}
	mem.Pending = {}
	mem.HoldUntil = 0
	mem.EverSeen, mem.TrackAt = false, 0
	way.Points, way.Fails, way.Failed, way.For = nil, 0, false, nil
	stuck.Pos, stuck.Hop = nil, 0
	mem.NextHunch = os.clock() + BotBoss.NoHunch   -- (the first NoHunch s: its eyes and ears only)
	refreshSight()
	note("start " .. model.Name)
	-- it doesn't trip and lie there (a server-run body has nobody to get it up)
	local h0 = model:FindFirstChildOfClass("Humanoid")
	if h0 then
		h0:SetStateEnabled(Enum.HumanoidStateType.FallingDown, false)
		h0:SetStateEnabled(Enum.HumanoidStateType.Ragdoll, false)
	end
	task.spawn(function()
		task.wait(BotBoss.Grace)
		local owned = false
		while running and token == my and body and body.Parent and match.Active do
			local hum = body:FindFirstChildOfClass("Humanoid")
			local root = body:FindFirstChild("HumanoidRootPart") :: BasePart?
			if not (hum and root) then
				break
			end
			-- its body is moved by the server, not by a nearby player's screen
			if not owned and not root.Anchored then
				owned = pcall(function()
					root:SetNetworkOwner(nil)
				end)
			end
			pcall(headStarts)
			-- held: the intro, a stun, a door it beats in, a finishing move, a drag, a head start it gives
			if root.Anchored or body:GetAttribute("Stunned") or body:GetAttribute("BreakingDoor") or body:GetAttribute("Killing")
				or os.clock() < mem.HoldUntil then
				if not root.Anchored then
					hum:MoveTo(root.Position)
				end
				way.Points = nil
				mem.InReachSince = nil
			else
				upright(hum, root)
				local ok, err = pcall(think, hum, root)
				if not ok then
					note("error " .. tostring(err))
					warn("[BotBoss] " .. tostring(err))
				end
			end
			task.wait(BotBoss.Tick)
		end
	end)
end

-- (Nov 8, 2026) its share of a player monster's speed now (MatchServer: Boss.CurrentSpeed): faster till its first sighting
function BotBoss.Mul(): number
	if running and body and not mem.EverSeen then
		return BotBoss.ApproachMul
	end
	return BotBoss.SpeedMul
end

function BotBoss.Stop()
	running = false
	token += 1
	match, body, attack = match, nil, nil
end

-- (Studio tests) what it is doing
function BotBoss.Info(): any
	local root = body and body:FindFirstChild("HumanoidRootPart") :: BasePart?
	return {
		Running = running, Goal = mem.GoalKind, EverSeen = mem.EverSeen, Mul = BotBoss.Mul(), GoalPos = mem.Goal, Spot = mem.GoalSpot and mem.GoalSpot.Name,
		SeenAgo = os.clock() - mem.SeenAt, Pos = root and root.Position, Speed = root and flat(root.AssemblyLinearVelocity).Magnitude,
		WalkSpeed = body and body:FindFirstChildOfClass("Humanoid") and (body:FindFirstChildOfClass("Humanoid") :: Humanoid).WalkSpeed,
		Log = table.clone(BotBoss.Log),
	}
end

return BotBoss
