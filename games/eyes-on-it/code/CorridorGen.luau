-- CorridorGen: builds an endless corridor out of the room templates in ServerStorage.RoomModules.
-- Deterministic for a given seed (daily runs share one seed).
local ServerStorage = game:GetService("ServerStorage")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local Polyline = require(script.Parent.Polyline)
local Config = require(ReplicatedStorage.Shared.Config)

local CorridorGen = {}
CorridorGen.__index = CorridorGen

local templatesFolder = ServerStorage:WaitForChild("RoomModules")

-- light shafts (Beams) and dust (ParticleEmitters) that belong to a lamp go on and off with its light
local function setFx(part, on)
	for _, d in ipairs(part:GetDescendants()) do
		if d:IsA("Beam") or d:IsA("ParticleEmitter") then
			d.Enabled = on
		end
	end
end

-- (Nov 2026) more rooms out of the same ones: a straight room may come mirrored (left and right swapped - everything is
-- turned over the centre line, so the lockers, desks and side rooms are on the other side; meshes are turned, not
-- flipped) and its lamps may have another tone (Config.RoomTones)
local function reflect(cf) -- cf turned over the x = 0 plane of its frame
	local x, y, z, r00, r01, r02, r10, r11, r12, r20, r21, r22 = cf:GetComponents()
	return CFrame.new(-x, y, z, r00, -r01, -r02, -r10, r11, r12, -r20, r21, r22)
end
local SWAP = { [Enum.NormalId.Left] = Enum.NormalId.Right, [Enum.NormalId.Right] = Enum.NormalId.Left }
local function mirror(model)
	local E = model.Entrance.CFrame
	for _, d in ipairs(model:GetDescendants()) do
		if d:IsA("BasePart") then
			d.CFrame = E * reflect(E:ToObjectSpace(d.CFrame))
		elseif d:IsA("Attachment") then
			d.CFrame = reflect(d.CFrame)
		elseif (d:IsA("Decal") or d:IsA("SurfaceGui") or d:IsA("SpotLight") or d:IsA("SurfaceLight")) and SWAP[d.Face] then
			d.Face = SWAP[d.Face]
		elseif d:IsA("ParticleEmitter") and SWAP[d.EmissionDirection] then
			d.EmissionDirection = SWAP[d.EmissionDirection]
		end
	end
	model:SetAttribute("Mirrored", true)
end
local function pickTone(rng)
	local total = 0
	for _, t in ipairs(Config.RoomTones) do
		total += t.Weight
	end
	local r = rng:NextNumber() * total
	for _, t in ipairs(Config.RoomTones) do
		r -= t.Weight
		if r <= 0 then
			return t
		end
	end
	return Config.RoomTones[1]
end

-- (Nov 2026 update) the FLOODED WING (Config.Flood): the room stands in water. One Water_Sheet (Blender dla_flood_fx)
-- stretched over its floors - from its entrance to its way out, never into the next room - with its rim WaterY above
-- the floor; under it, in every pit, a dark layer that makes the water look deep; the walls and floors take the
-- wing's grimy tint
local SHEET_RIM = 0.0013 -- the sheet's rim (its edge, the water line) under its centre
local function floodRoom(model)
	local F = Config.Flood
	local E = model.Entrance.CFrame
	local lo, hi
	local pits = {}
	for _, p in ipairs(model:GetDescendants()) do
		if p:IsA("BasePart") and (p.Name == "Floor" or p.Name == "PitFloor") then
			local cf, s = E:ToObjectSpace(p.CFrame), p.Size / 2
			local plo, phi
			for _, sx in ipairs({ -1, 1 }) do
				for _, sz in ipairs({ -1, 1 }) do
					local q = cf * Vector3.new(s.X * sx, s.Y, s.Z * sz)
					plo = plo and plo:Min(q) or q
					phi = phi and phi:Max(q) or q
				end
			end
			lo = lo and lo:Min(plo) or plo
			hi = hi and hi:Max(phi) or phi
			if p.Name == "PitFloor" then
				table.insert(pits, { plo, phi })
			end
		end
	end
	for _, p in ipairs(model:GetChildren()) do
		if p:IsA("BasePart") then
			local c = F.Look[p.Name] or ((p.Name == "Wall" or p.Name == "Upper" or p.Name == "WallL" or p.Name == "WallR") and F.Look.Wall)
			if c then
				p.Color = c
			end
		end
	end
	local sheet = ServerStorage:FindFirstChild("Assets3D") and ServerStorage.Assets3D:FindFirstChild("Water_Sheet")
	if not lo or not sheet then
		return
	end
	-- not behind the entrance, not past the way out (a turn's floor runs a stud past its side exit)
	hi = Vector3.new(hi.X, hi.Y, math.min(hi.Z, 0))
	local ex = E:ToObjectSpace(model.Exit.CFrame)
	local lv = ex.LookVector
	if math.abs(lv.Z) > 0.7 then
		if lv.Z < 0 then
			lo = Vector3.new(lo.X, lo.Y, math.max(lo.Z, ex.Position.Z))
		else
			hi = Vector3.new(hi.X, hi.Y, math.min(hi.Z, ex.Position.Z))
		end
	elseif lv.X < 0 then
		lo = Vector3.new(math.max(lo.X, ex.Position.X), lo.Y, lo.Z)
	else
		hi = Vector3.new(math.min(hi.X, ex.Position.X), hi.Y, hi.Z)
	end
	local w = sheet:Clone()
	w.Name = "Water"
	w.Size = Vector3.new(hi.X - lo.X, sheet.Size.Y, hi.Z - lo.Z)
	w.CFrame = E * CFrame.new((lo.X + hi.X) / 2, F.WaterY + SHEET_RIM, (lo.Z + hi.Z) / 2)
	w.Color = F.Water.Color
	w.Transparency = F.Water.Transparency
	w.Parent = model
	for _, pt in ipairs(pits) do
		local a, b = pt[1], pt[2]
		local m = Instance.new("Part")
		m.Name = "WaterMurk"
		m.Anchored = true
		m.CanCollide, m.CanQuery, m.CanTouch = false, false, false
		m.CastShadow = false
		m.Material = Enum.Material.SmoothPlastic
		m.Color = F.Water.Murk
		m.Transparency = 0.1
		m.Size = Vector3.new(b.X - a.X, 0.2, b.Z - a.Z)
		m.CFrame = E * CFrame.new((a.X + b.X) / 2, F.WaterY - F.MurkDepth, (a.Z + b.Z) / 2)
		m.Parent = model
	end
end

local function sortedWaypoints(folder)
	local list = folder:GetChildren()
	table.sort(list, function(a, b)
		return (tonumber(a.Name:match("%d+")) or 0) < (tonumber(b.Name:match("%d+")) or 0)
	end)
	return list
end

function CorridorGen.new(originCF, parentFolder, seed)
	local self = setmetatable({}, CorridorGen)
	self.origin = originCF
	self.folder = parentFolder
	self.rng = Random.new(seed)
	self.modules = {}
	self.polyline = Polyline.new()
	self.heading = 0 -- 0 forward, -1 left, 1 right
	self.lateral = 0
	self.sinceTurn = 99
	self.lateralRun = 0
	self.firstAlive = 1
	self.templates = { straight = {}, rare = {} }
	self.rareCount = {}
	self.forced = {} -- index -> name of the room that has to be there (RunManager: the containment cell's room)
	for _, t in ipairs(templatesFolder:GetChildren()) do
		local kind = t:GetAttribute("Kind")
		if kind == "Rare" then
			self.templates.rare[t:GetAttribute("Rare")] = t -- the rat's shop, the altar (Config.Rare)
		elseif kind == "Straight" then
			table.insert(self.templates.straight, t)
		elseif kind == "TurnL" then
			self.templates.turnL = t
		elseif kind == "TurnR" then
			self.templates.turnR = t
		elseif kind == "Start" then
			self.templates.start = t
		end
	end
	table.sort(self.templates.straight, function(a, b)
		return a.Name < b.Name
	end)
	return self
end

-- (Nov 2026 update) is the room with this index in the Flooded Wing (Config.Flood)? (Its gate shows idx - 1.) A mode
-- with a tone of its own - FROSTBITE's frozen rooms - stays dry
function CorridorGen:Flooded(idx)
	local F = Config.Flood
	if not F or idx - 1 < F.FromRoom then
		return false
	end
	return not (self.party and self.party.Tone)
end

function CorridorGen:pickTemplate(idx)
	if idx == 1 then
		return self.templates.start
	end
	-- (Nov 2026) a room fixed in advance: a straight one, never mirrored or toned (BuildNext), so whatever is put in it
	-- stands where it was meant to
	local forced = self.forced[idx] and templatesFolder:FindFirstChild(self.forced[idx])
	if forced then
		self.sinceTurn += 1
		if self.heading ~= 0 then
			self.lateralRun += 1
			self.lateral += self.heading
		end
		self.recent = self.recent or {}
		table.insert(self.recent, forced)
		if #self.recent > math.min(8, #self.templates.straight - 2) then
			table.remove(self.recent, 1)
		end
		return forced
	end
	local lastInfo = self.modules[#self.modules]
	local lastTemplate = lastInfo and lastInfo.template
	local lastWide = lastTemplate ~= nil and lastTemplate:GetAttribute("Wide") == true
	-- (no turn right before a wide room that has to come next either)
	local nextForced = self.forced[idx + 1] and templatesFolder:FindFirstChild(self.forced[idx + 1])
	local nextWide = nextForced ~= nil and nextForced:GetAttribute("Wide") == true
	-- (Nov 2026 update) nor right before the Flooded Wing, nor as its first room: it opens with one of its own (wide) rooms
	local zone = self:Flooded(idx)
	local first = zone and not self:Flooded(idx - 1)
	local zoneNext = self:Flooded(idx + 1) and not zone
	local canTurn = self.sinceTurn >= 1 and not lastWide and not nextWide and not zoneNext and not first
		and self.templates.turnL and self.templates.turnR
	local mustTurn = self.heading ~= 0 and self.lateralRun >= 3
	local wantTurn = canTurn and (mustTurn or self.rng:NextNumber() < 0.3)
	if wantTurn then
		self.sinceTurn = 0
		if self.heading == 0 then
			local dir
			if self.lateral > 0 then
				dir = -1
			elseif self.lateral < 0 then
				dir = 1
			else
				dir = (self.rng:NextNumber() < 0.5) and -1 or 1
			end
			self.heading = dir
			self.lateralRun = 0
			return dir == -1 and self.templates.turnL or self.templates.turnR
		else
			local t = (self.heading == -1) and self.templates.turnR or self.templates.turnL
			self.heading = 0
			return t
		end
	end
	self.sinceTurn += 1
	if self.heading ~= 0 then
		self.lateralRun += 1
		self.lateral += self.heading
	end
	-- (Nov 2026) now and then a rare room instead (Config.Rare): the rat's shop or the altar, never two in a row
	local R = Config.Rare
	if idx - 1 >= R.MinRoom and not first and not (lastTemplate and lastTemplate:GetAttribute("Kind") == "Rare") then
		local want = self.forceRare -- (Studio tests)
		self.forceRare = nil
		if not want then
			local r = self.rng:NextNumber()
			if r < R.ShrineChance then
				want = "Shrine"
			elseif r < R.ShrineChance + R.ShopChance then
				want = "Shop"
			end
		end
		local t = want and self.templates.rare[want]
		if t and (self.rareCount[want] or 0) < (R.Max[want] or 1) then
			self.rareCount[want] = (self.rareCount[want] or 0) + 1
			return t
		end
	end
	-- wide rooms never touch a turn (their corners would poke into the neighbouring rooms)
	local afterTurn = lastTemplate ~= nil and (lastTemplate == self.templates.turnL or lastTemplate == self.templates.turnR)
	-- (Nov 2026 update) the Flooded Wing's own rooms only in it (its first room always, then Share of the time;
	-- Config.Flood)
	local list, wing = {}, {}
	for _, t in ipairs(self.templates.straight) do
		if not (afterTurn and t:GetAttribute("Wide")) then
			if t:GetAttribute("Zone") == "Flooded" then
				if zone then
					table.insert(wing, t)
				end
			else
				table.insert(list, t)
			end
		end
	end
	if zone and #wing > 0 and (#list == 0 or first or self.rng:NextNumber() < Config.Flood.Share) then
		list = wing
	end
	-- none of the last few rooms again: with this many rooms a repeat reads as "the same corridor"
	self.recent = self.recent or {}
	local choice = list[1]
	for _ = 1, 12 do
		choice = list[self.rng:NextInteger(1, #list)]
		if choice ~= lastTemplate and not table.find(self.recent, choice) then
			break
		end
	end
	table.insert(self.recent, choice)
	if #self.recent > math.min(8, #list - 2) then
		table.remove(self.recent, 1)
	end
	return choice
end

function CorridorGen:rollDark(idx, template)
	if idx <= 2 then
		return false
	end
	if template:GetAttribute("AlwaysDark") then
		return true
	end
	if template:GetAttribute("NeverDark") then
		return false
	end
	-- (Nov 2026) the BLACKOUT mode: every room (Config.Modes)
	if self.party and self.party.AllDark then
		return true
	end
	if self.forced[idx] then -- (the cell's room: its cutscene wants the light on)
		return false
	end
	local prev = self.modules[idx - 1]
	if prev and prev.dark then
		return false
	end
	local party = self.party -- the run's team (RunManager sets it): a bigger one is "deeper" sooner (Config.Party)
	local _, depth = Config.DepthTier(idx - 1, party) -- deeper down more of them are dark
	local p = (math.min(0.45, 0.04 + idx * 0.012) + depth.Dark + (self:Flooded(idx) and Config.Flood.Dark or 0))
		* (party and party.Dark or 1)
	return self.rng:NextNumber() < p
end

function CorridorGen:BuildNext()
	local idx = #self.modules + 1
	local template = self:pickTemplate(idx)
	local model = template:Clone()
	model.Name = "M" .. idx
	-- the gate at the entrance shows the room number the counter switches to when walking through it
	local gate = model:FindFirstChild("Gate")
	if gate then
		if idx == 1 then
			gate:Destroy()
		else
			local label = string.format("%02d", idx - 1)
			for _, d in ipairs(gate:GetDescendants()) do
				if d:IsA("TextLabel") and d.Name == "Number" then
					d.Text = label
				end
			end
		end
	end
	-- the same room, another way (not the start, not the turns: their exit is off the centre line)
	local kind = template:GetAttribute("Kind")
	local fixed = self.forced[idx] ~= nil
	if idx > 1 and not fixed and (kind == "Straight" or kind == "Rare") and not template:GetAttribute("NoMirror")
		and self.rng:NextNumber() < 0.5 then
		mirror(model)
	end
	-- (a mode's own tone - FROSTBITE's frozen lamps, Config.Modes - is in every room; in the Flooded Wing most rooms
	-- take its green-white, Config.Flood)
	local flooded = self:Flooded(idx)
	local tone = self.party and self.party.Tone or nil
	if not tone and idx > 2 and not fixed then
		if flooded and kind ~= "Rare" then
			tone = self.rng:NextNumber() < Config.Flood.ToneShare and Config.Flood.Tone or pickTone(self.rng)
		elseif kind == "Straight" then
			tone = pickTone(self.rng)
		end
	end
	if tone and tone.Color then
		model:SetAttribute("Tone", tone.Name)
		local lf0 = model:FindFirstChild("Lights")
		for _, lamp in ipairs(lf0 and lf0:GetChildren() or {}) do
			local light = lamp:FindFirstChildWhichIsA("Light")
			if light then
				light.Color = tone.Color
				if lamp:IsA("BasePart") and lamp.Material == Enum.Material.Neon then
					lamp.Color = tone.Color
				end
				if tone.Brightness then
					light.Brightness *= tone.Brightness
				end
			end
		end
	end
	if flooded then
		floodRoom(model)
		model:SetAttribute("Flooded", true)
	elseif self:Flooded(idx + 1) then
		-- the last dry room: across its way out (half in the wing's first room) the wing's threshold holds the water
		-- back (Flood_Sill: a concrete hump with ramps; the water's edge is inside it)
		local proto = ServerStorage:FindFirstChild("Assets3D") and ServerStorage.Assets3D:FindFirstChild("Flood_Sill")
		if proto then
			local sill = proto:Clone()
			sill.Name = "FloodSill"
			sill.CFrame = model.Exit.CFrame * CFrame.new(0, proto.Size.Y / 2, 0)
			sill.Parent = model
		end
	end
	local entrance = model:FindFirstChild("Entrance")
	model.WorldPivot = entrance.CFrame
	local targetCF = (idx == 1) and self.origin or self.modules[idx - 1].exitCF
	model:PivotTo(targetCF)

	local dark = self:rollDark(idx, template)
	local lights = {}
	local lf = model:FindFirstChild("Lights")
	if lf then
		for _, lamp in ipairs(lf:GetChildren()) do
			local light = lamp:FindFirstChildWhichIsA("Light")
			if light then
				table.insert(lights, { part = lamp, light = light, onColor = lamp.Color })
				if dark then
					light.Enabled = false
					lamp.Material = Enum.Material.SmoothPlastic
					lamp.Color = Color3.fromRGB(35, 35, 38)
					setFx(lamp, false)
				end
			end
		end
	end
	model:SetAttribute("Index", idx)
	model:SetAttribute("Room", template.Name) -- which room it is (item chances, debugging)
	model:SetAttribute("Dark", dark)
	model:SetAttribute("Lit", not dark)
	model.Parent = self.folder

	local startS = self.polyline.total
	for _, wp in ipairs(sortedWaypoints(model.Waypoints)) do
		self.polyline:AddPoint(wp.Position)
	end
	local info = {
		model = model,
		index = idx,
		template = template,
		dark = dark,
		lit = not dark,
		startS = startS,
		endS = self.polyline.total,
		entranceCF = model.Entrance.CFrame,
		exitCF = model.Exit.CFrame,
		lights = lights,
		flickering = false,
		flooded = flooded, -- (Config.Flood: wading here - RunManager)
	}
	-- side rooms off the path (cells, dead ends, alcoves of ServerStorage.RoomShapes): the box each takes up, its
	-- door, and where it leaves the path (RunManager sends the monster in by the door, not through the wall)
	local sideFolder = model:FindFirstChild("Sides")
	if sideFolder then
		info.sides = {}
		for _, p in ipairs(sideFolder:GetChildren()) do
			local door, anchor = p:FindFirstChild("Door"), p:FindFirstChild("Anchor")
			if door and anchor then
				table.insert(info.sides, {
					part = p,
					cf = p.CFrame,
					half = p.Size / 2,
					door = door.WorldPosition,
					anchor = anchor.WorldPosition,
					s = self.polyline:Project(anchor.WorldPosition, startS, self.polyline.total),
				})
			end
		end
	end
	table.insert(self.modules, info)
	return info
end

function CorridorGen:IndexAt(s)
	local mods = self.modules
	local lo, hi = 1, #mods
	if hi == 0 then
		return 1
	end
	if s >= mods[hi].startS then
		return hi
	end
	while hi - lo > 1 do
		local mid = (lo + hi) // 2
		if mods[mid].startS <= s then
			lo = mid
		else
			hi = mid
		end
	end
	return lo
end

function CorridorGen:ModuleAt(s)
	return self.modules[self:IndexAt(s)]
end

-- Destroys every module before idx and seals the corridor behind the first remaining one.
function CorridorGen:RemoveBefore(idx)
	idx = math.min(idx, #self.modules)
	if idx <= self.firstAlive then
		return
	end
	for i = self.firstAlive, idx - 1 do
		local info = self.modules[i]
		if info.model then
			info.model:Destroy()
			info.model = nil
			info.lights = {}
		end
	end
	self.firstAlive = idx
	local blocker = self.folder:FindFirstChild("BackBlocker")
	if not blocker then
		blocker = Instance.new("Part")
		blocker.Name = "BackBlocker"
		blocker.Size = Vector3.new(16, 12, 1)
		blocker.Anchored = true
		blocker.CanCollide = true
		blocker.Material = Enum.Material.Concrete
		blocker.Color = Color3.fromRGB(84, 86, 90)
		blocker.Parent = self.folder
	end
	blocker.CFrame = self.modules[idx].entranceCF * CFrame.new(0, 6, 0.5)
end

-- a room whose power is out (Modules.RoomTasks) is dark like a dark room, flickers left alone, until it comes back
function CorridorGen:SetPower(info, on)
	if not info.model then
		return
	end
	info.dark = not on
	info.lit = on
	info.model:SetAttribute("Dark", not on)
	info.model:SetAttribute("Lit", on)
	for _, l in ipairs(info.lights) do
		l.light.Enabled = on
		l.part.Material = on and Enum.Material.Neon or Enum.Material.SmoothPlastic
		l.part.Color = on and l.onColor or Color3.fromRGB(35, 35, 38)
		setFx(l.part, on)
	end
end

function CorridorGen:SetLit(info, lit)
	if info.dark or not info.model then
		return
	end
	info.lit = lit
	info.model:SetAttribute("Lit", lit)
	for _, l in ipairs(info.lights) do
		l.light.Enabled = lit
		l.part.Material = lit and Enum.Material.Neon or Enum.Material.SmoothPlastic
		l.part.Color = lit and l.onColor or Color3.fromRGB(35, 35, 38)
		setFx(l.part, lit)
	end
end

return CorridorGen
