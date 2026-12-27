--!strict
-- Crush It :: guards
--
-- Rats and dogs live in the pit rings; the gantry crane sweeps the whole thing.
-- Two rules define them, and both exist to keep the pit tense without ever
-- feeling unfair:
--
--   * aggro radius = base + (items you are carrying) * factor.
--     Three cans and they barely notice you. Twenty-five and you are a beacon.
--     So every extra pickup is a decision, and a new player is nearly invisible.
--
--   * getting caught never kills you. It scatters your tower on the ground,
--     where any of the other five can grab it. The monster does not take your
--     scrap - it hands it to your rivals, which is a far better story.
--
-- Guards are moved by CFrame on a single loop rather than by Humanoids: two
-- dozen Humanoids would cost more than the whole rest of the game.

local Workspace = game:GetService("Workspace")
local Players = game:GetService("Players")
local RunService = game:GetService("RunService")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local Shared = ReplicatedStorage:WaitForChild("CrushIt")
local Config = require(Shared:WaitForChild("Config"))
local SoundKit = require(Shared:WaitForChild("SoundKit"))
local Remotes = Shared:WaitForChild("Remotes")
local Announce = Remotes:WaitForChild("Announce") :: RemoteEvent
local CaughtFeedback = Remotes:WaitForChild("CaughtFeedback") :: RemoteEvent

local Economy = require(script.Parent:WaitForChild("Economy"))
local CarryService = require(script.Parent:WaitForChild("CarryService"))
local PlotService = require(script.Parent:WaitForChild("PlotService"))
local PitService = require(script.Parent:WaitForChild("PitService"))

local MonsterService = {}

local root = Workspace:WaitForChild("CrushIt")
local monstersFolder = root:WaitForChild("Monsters")
local rng = Random.new(os.time() + 17)

local GROUND_Y = 1.2
local CATCH_DIST = 4.5

local monsters = {}

-- ---------------------------------------------------------------- models

local function piece(parent: Instance, name: string, size: Vector3, color: Color3, material)
	local p = Instance.new("Part")
	p.Name = name
	p.Size = size
	p.Color = color
	p.Material = material or Enum.Material.SmoothPlastic
	p.CanCollide = false
	p.CanQuery = false
	p.CanTouch = false
	p.Massless = true
	p.TopSurface = Enum.SurfaceType.Smooth
	p.BottomSurface = Enum.SurfaceType.Smooth
	p.Parent = parent
	return p
end

-- A four-legged body, built facing -Z so it matches CFrame.lookAt.
-- `k` scales the whole animal, so the rat is the same builder at 0.55.
local function buildBeast(name: string, color: Color3, k: number, longTail: boolean): Model
	local model = Instance.new("Model")
	model.Name = name

	local body = piece(model, "Body", Vector3.new(2.3, 2.5, 4.6) * k, color, Enum.Material.SmoothPlastic)
	body.Anchored = true
	model.PrimaryPart = body

	local dark = Color3.fromRGB(
		math.floor(color.R * 255 * 0.7), math.floor(color.G * 255 * 0.7), math.floor(color.B * 255 * 0.7))

	local parts = {
		{"Head",   Vector3.new(2.0, 1.9, 2.0) * k, CFrame.new(0, 0.5, -3.0) * CFrame.new(0,0,0), color},
		{"Snout",  Vector3.new(1.1, 0.9, 1.3) * k, CFrame.new(0, 0.15, -4.2), dark},
		{"EarL",   Vector3.new(0.5, 1.0, 0.7) * k, CFrame.new(-0.7, 1.5, -2.9), dark},
		{"EarR",   Vector3.new(0.5, 1.0, 0.7) * k, CFrame.new(0.7, 1.5, -2.9), dark},
		{"LegsF",  Vector3.new(2.4, 2.0, 0.8) * k, CFrame.new(0, -2.0, -1.5), dark},
		{"LegsB",  Vector3.new(2.4, 2.0, 0.8) * k, CFrame.new(0, -2.0, 1.6), dark},
		{"Tail",   Vector3.new(0.4, 0.4, (longTail and 4.2 or 2.4)) * k,
		          CFrame.new(0, 0.9, (longTail and 4.6 or 3.2)), dark},
	}
	for _, spec in ipairs(parts) do
		local p = piece(model, spec[1], spec[2], spec[4])
		p.Anchored = false
		p.CFrame = body.CFrame * CFrame.new((spec[3] :: CFrame).Position * k)
		local w = Instance.new("WeldConstraint")
		w.Part0 = body; w.Part1 = p; w.Parent = body
	end

	-- eyes: the one bright thing on them, so you spot a guard before it spots you
	for _, x in ipairs({-0.45, 0.45}) do
		local eye = piece(model, "Eye", Vector3.new(0.34, 0.34, 0.24) * k, Color3.fromRGB(255, 96, 72), Enum.Material.Neon)
		eye.Anchored = false
		eye.CFrame = body.CFrame * CFrame.new(Vector3.new(x, 0.85, -3.9) * k)
		local w = Instance.new("WeldConstraint")
		w.Part0 = body; w.Part1 = eye; w.Parent = body
	end

	return model
end

-- ---------------------------------------------------------------- spawning

local RING_R = {
	[1] = {122, 150},
	[2] = {94, 116},
	[3] = {66, 88},
	[4] = {38, 60},
	[5] = {8, 31},
}

local function randomPostInRings(rings: {number}): Vector3
	local ring = rings[rng:NextInteger(1, #rings)]
	local bounds = RING_R[ring] or RING_R[1]
	local a = rng:NextNumber(0, math.pi * 2)
	local r = rng:NextNumber(bounds[1], bounds[2])
	return Vector3.new(math.cos(a) * r, GROUND_Y, math.sin(a) * r)
end

local function addMonster(kind: string, cfg, post: Vector3)
	local model = buildBeast(cfg.name, cfg.color, cfg.scale, kind == "Rat")
	model:PivotTo(CFrame.new(post))
	model.Parent = monstersFolder

	local bodyPart = model.PrimaryPart :: BasePart
	local nameTag = Instance.new("BillboardGui")
	nameTag.Size = UDim2.fromScale(5, 1.1)
	nameTag.StudsOffsetWorldSpace = Vector3.new(0, 3.4 * cfg.scale, 0)
	nameTag.MaxDistance = 70
	nameTag.LightInfluence = 0
	nameTag.Adornee = bodyPart
	nameTag.Parent = bodyPart
	local tl = Instance.new("TextLabel")
	tl.Size = UDim2.fromScale(1, 1); tl.BackgroundTransparency = 1
	tl.Font = Enum.Font.GothamBold; tl.Text = cfg.name
	tl.TextColor3 = Color3.fromRGB(238, 120, 108)
	tl.TextScaled = true; tl.TextStrokeTransparency = 0.5
	tl.Parent = nameTag

	table.insert(monsters, {
		kind = kind,
		cfg = cfg,
		model = model,
		body = bodyPart,
		post = post,
		pos = post,
		facing = rng:NextNumber(0, math.pi * 2),
		state = "idle",
		target = nil :: Player?,
		cooldownUntil = 0,
		bob = rng:NextNumber(0, 10),
	})
end

-- ---------------------------------------------------------------- targeting

local function carriedCount(player: Player): number
	return CarryService.count(player)
end

local function isSneaking(player: Player): boolean
	local char = player.Character
	return char ~= nil and char:GetAttribute("Sneaking") == true
end

local function aggroRadius(m, player: Player): number
	local n = carriedCount(player)
	if n == 0 then return 0 end                       -- empty-handed players are ignored entirely
	if isSneaking(player) then return m.cfg.sneakAggro end
	return m.cfg.baseAggro + n * m.cfg.aggroPerItem
end

local function findTarget(m)
	local best, bestDist = nil, math.huge
	for _, player in ipairs(Players:GetPlayers()) do
		local char = player.Character
		local hrp = char and char:FindFirstChild("HumanoidRootPart")
		local hum = char and char:FindFirstChildOfClass("Humanoid")
		if hrp and hrp:IsA("BasePart") and hum and hum.Health > 0 then
			local pos = hrp.Position
			if not PlotService.isSafe(pos) then
				local d = (Vector3.new(pos.X, 0, pos.Z) - Vector3.new(m.pos.X, 0, m.pos.Z)).Magnitude
				if d <= aggroRadius(m, player) and d < bestDist then
					best, bestDist = player, d
				end
			end
		end
	end
	return best
end

local function onCatch(m, player: Player)
	local char = player.Character
	local hrp = char and char:FindFirstChild("HumanoidRootPart")
	if not hrp or not hrp:IsA("BasePart") then return end

	local taken = CarryService.removeSome(player, m.cfg.stealCount)
	if #taken == 0 then
		m.state = "return"
		return
	end

	PitService.scatter(hrp.Position, taken, 14)
	SoundKit.play(m.kind == "Dog" and "DogBark" or "RatSqueak", m.body)
	Economy.notify(player, m.cfg.name:upper() .. " GOT YOU  -" .. #taken, "warn")
	CaughtFeedback:FireClient(player, {count = #taken, kind = m.kind, position = hrp.Position})

	-- everyone else gets told there is free scrap on the ground
	for _, other in ipairs(Players:GetPlayers()) do
		if other ~= player then
			Announce:FireClient(other, {
				kind = "scatter",
				text = string.upper(player.DisplayName) .. " DROPPED " .. #taken .. " PIECES",
				position = hrp.Position,
			})
		end
	end

	m.state = "cooldown"
	m.cooldownUntil = os.clock() + m.cfg.cooldown
	m.target = nil
end

-- ---------------------------------------------------------------- step

local function moveToward(m, goal: Vector3, speed: number, dt: number): number
	local flat = Vector3.new(goal.X - m.pos.X, 0, goal.Z - m.pos.Z)
	local dist = flat.Magnitude
	if dist < 0.05 then return 0 end
	local dir = flat.Unit
	local nextPos = m.pos + dir * math.min(speed * dt, dist)
	-- guards never set foot on a plot
	if PlotService.isSafe(nextPos) then return dist end
	m.pos = Vector3.new(nextPos.X, GROUND_Y, nextPos.Z)
	m.facing = math.atan2(-dir.X, -dir.Z)
	return dist
end

local function step(m, dt: number, now: number)
	local moving = false

	if m.state == "cooldown" then
		if now >= m.cooldownUntil then m.state = "return" end

	elseif m.state == "idle" then
		local t = findTarget(m)
		if t then
			m.target = t
			m.state = "chase"
			SoundKit.play(m.kind == "Dog" and "DogBark" or "RatSqueak", m.body, {Volume = 0.35})
		end

	elseif m.state == "chase" then
		local player = m.target
		local char = player and player.Character
		local hrp = char and char:FindFirstChild("HumanoidRootPart")
		if not hrp or not hrp:IsA("BasePart") or carriedCount(player :: Player) == 0
			or PlotService.isSafe(hrp.Position) then
			m.state = "return"
			m.target = nil
		else
			local dist = moveToward(m, hrp.Position, m.cfg.speed, dt)
			moving = true
			if dist <= CATCH_DIST then
				onCatch(m, player :: Player)
			elseif (Vector3.new(m.pos.X, 0, m.pos.Z) - Vector3.new(m.post.X, 0, m.post.Z)).Magnitude > m.cfg.leashRadius then
				m.state = "return"
				m.target = nil
			end
		end

	elseif m.state == "return" then
		local dist = moveToward(m, m.post, m.cfg.speed * 0.65, dt)
		moving = dist > 1
		if dist <= 1.5 then m.state = "idle" end
	end

	-- body bob: fast while running, a slow breathing sway at rest
	m.bob += dt * (moving and 13 or 1.6)
	local bobY = moving and math.abs(math.sin(m.bob)) * 0.5 or math.sin(m.bob) * 0.09
	local roll = moving and math.sin(m.bob * 0.5) * 0.12 or 0
	m.body.CFrame = CFrame.new(m.pos + Vector3.new(0, bobY + 1.6 * m.cfg.scale, 0))
		* CFrame.Angles(0, m.facing, roll)
end

-- ---------------------------------------------------------------- the crane

local function runCrane()
	local map = root:WaitForChild("Map")
	local crane = map:WaitForChild("Crane")
	local shadow = map:WaitForChild("CraneShadow") :: BasePart
	local cfg = Config.Crane

	while true do
		task.wait(cfg.interval)

		local fromX = (rng:NextInteger(0, 1) == 0) and -cfg.travel or cfg.travel
		local toX = -fromX

		-- park the crane at the start and show the lane it will sweep
		crane:PivotTo(CFrame.new(fromX, cfg.height - 42, 0))
		shadow.CFrame = CFrame.new(fromX, 1.15, 0)
		shadow.Transparency = 0.45
		Announce:FireAllClients({kind = "crane", text = "MAGNET SWEEP - CLEAR THE LANE", seconds = cfg.warnTime})
		SoundKit.play("CraneSiren", nil)

		task.wait(cfg.warnTime)

		local t0 = os.clock()
		while true do
			local a = math.clamp((os.clock() - t0) / cfg.sweepTime, 0, 1)
			local x = fromX + (toX - fromX) * a
			crane:PivotTo(CFrame.new(x, cfg.height - 42, 0))
			shadow.CFrame = CFrame.new(x, 1.15, 0)

			-- anyone carrying metal inside the lane loses the lot
			for _, player in ipairs(Players:GetPlayers()) do
				local char = player.Character
				local hrp = char and char:FindFirstChild("HumanoidRootPart")
				if hrp and hrp:IsA("BasePart") and CarryService.count(player) > 0
					and not PlotService.isSafe(hrp.Position) then
					local p = hrp.Position
					if math.abs(p.X - x) <= cfg.laneHalfWidth
						and (p.X * p.X + p.Z * p.Z) <= Config.Pit.radius * Config.Pit.radius then
						local taken = CarryService.removeSome(player, 999)
						if #taken > 0 then
							PitService.scatter(p + Vector3.new(0, 0, 0), taken, 22)
							Economy.notify(player, "THE MAGNET TOOK IT ALL", "warn")
							CaughtFeedback:FireClient(player, {count = #taken, kind = "Crane", position = p})
						end
					end
				end
			end

			if a >= 1 then break end
			RunService.Heartbeat:Wait()
		end

		shadow.Transparency = 1
	end
end

-- ---------------------------------------------------------------- start

function MonsterService.start()
	monstersFolder:ClearAllChildren()
	table.clear(monsters)

	local ratCfg = Config.Monsters.Rat
	for i = 1, ratCfg.count do
		addMonster("Rat", ratCfg, randomPostInRings(ratCfg.rings))
	end

	local dogCfg = Config.Monsters.Dog
	for pack = 1, dogCfg.count do
		local centre = randomPostInRings(dogCfg.rings)
		for d = 1, dogCfg.packSize do
			local a = (d / dogCfg.packSize) * math.pi * 2
			addMonster("Dog", dogCfg, centre + Vector3.new(math.cos(a) * 6, 0, math.sin(a) * 6))
		end
	end

	-- one loop drives every guard, throttled to 30Hz: smooth enough to read,
	-- half the cost of running it every frame
	local acc = 0
	local STEP = 1 / 30
	RunService.Heartbeat:Connect(function(dt)
		acc += dt
		if acc < STEP then return end
		local used = acc
		acc = 0
		local now = os.clock()
		for _, m in ipairs(monsters) do
			local ok, err = pcall(step, m, used, now)
			if not ok then warn("[CrushIt] guard step: " .. tostring(err)) end
		end
	end)

	task.spawn(function()
		local ok, err = pcall(runCrane)
		if not ok then warn("[CrushIt] crane: " .. tostring(err)) end
	end)

	return #monsters
end

return MonsterService
