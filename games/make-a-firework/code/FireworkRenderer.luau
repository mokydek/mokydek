--!strict
local TweenService = game:GetService("TweenService")
local Debris = game:GetService("Debris")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local UserInputService = game:GetService("UserInputService")
local Players = game:GetService("Players")

local GameConfig = require(ReplicatedStorage.Shared.GameConfig)
local RocketFactory = require(ReplicatedStorage.Shared.RocketModelFactory)
local CameraController = require(script.Parent.CameraController)

local Renderer = {}

local function qualityScale(): number
	local forced = game.Players.LocalPlayer:GetAttribute("VFXQuality")
	if forced == "Low" then return 0.45 elseif forced == "Medium" then return 0.7 elseif forced == "High" then return 1 end
	return if UserInputService.TouchEnabled then 0.55 else 1
end

local function ring(count: number, radius: number): { Vector3 }
	local points = {}
	for i = 1, count do
		local a = ((i - 1) / count) * math.pi * 2
		table.insert(points, Vector3.new(math.cos(a) * radius, math.sin(a) * radius, 0))
	end
	return points
end

local function heart(count: number, scale: number): { Vector3 }
	local points = {}
	for i = 1, count do
		local t = ((i - 1) / count) * math.pi * 2
		local x = 16 * math.sin(t) ^ 3
		local y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
		table.insert(points, Vector3.new(x, y, 0) * scale)
	end
	return points
end

local function flower(count: number, radius: number): { Vector3 }
	local points = {}
	for i = 1, count do
		local a = ((i - 1) / count) * math.pi * 2
		local r = radius * (0.62 + 0.38 * math.cos(6 * a))
		table.insert(points, Vector3.new(math.cos(a) * r, math.sin(a) * r, 0))
	end
	return points
end

local function spiral(count: number, radius: number): { Vector3 }
	local points = {}
	for arm = 0, 2 do
		for i = 1, math.floor(count / 3) do
			local t = i / math.floor(count / 3)
			local a = arm * (math.pi * 2 / 3) + t * math.pi * 3
			table.insert(points, Vector3.new(math.cos(a) * radius * t, math.sin(a) * radius * t, (t - 0.5) * 3))
		end
	end
	return points
end

local function line(points: { Vector3 }, a: Vector2, b: Vector2, count: number, scale: number)
	for i = 0, count do
		local t = i / count
		local p = a:Lerp(b, t)
		table.insert(points, Vector3.new(p.X * scale, p.Y * scale, 0))
	end
end

local function smiley(scale: number): { Vector3 }
	local points = ring(30, 9 * scale)
	for _, x in { -3, 3 } do
		for i = 1, 4 do
			local a = (i / 4) * math.pi * 2
			table.insert(points, Vector3.new(x * scale + math.cos(a) * scale, 3 * scale + math.sin(a) * scale, 0))
		end
	end
	for i = 0, 14 do
		local a = math.rad(205 + (130 * i / 14))
		table.insert(points, Vector3.new(math.cos(a) * 5.5 * scale, math.sin(a) * 5.5 * scale, 0))
	end
	return points
end

local function dragon(scale: number): { Vector3 }
	local p = {}
	line(p, Vector2.new(-10, -3), Vector2.new(-5, 3), 6, scale)
	line(p, Vector2.new(-5, 3), Vector2.new(0, 0), 5, scale)
	line(p, Vector2.new(0, 0), Vector2.new(4, 5), 5, scale)
	line(p, Vector2.new(4, 5), Vector2.new(9, 3), 4, scale)
	line(p, Vector2.new(9, 3), Vector2.new(6, 1), 3, scale)
	line(p, Vector2.new(2, 1), Vector2.new(-2, 8), 5, scale)
	line(p, Vector2.new(1, 0), Vector2.new(-4, -7), 5, scale)
	return p
end

local function phoenix(scale: number): { Vector3 }
	local p = {}
	line(p, Vector2.new(0, -8), Vector2.new(0, 7), 9, scale)
	line(p, Vector2.new(0, 3), Vector2.new(-11, 8), 8, scale)
	line(p, Vector2.new(-11, 8), Vector2.new(-5, 0), 6, scale)
	line(p, Vector2.new(0, 3), Vector2.new(11, 8), 8, scale)
	line(p, Vector2.new(11, 8), Vector2.new(5, 0), 6, scale)
	line(p, Vector2.new(0, -3), Vector2.new(-5, -10), 5, scale)
	line(p, Vector2.new(0, -3), Vector2.new(5, -10), 5, scale)
	return p
end

local function constellation(scale: number): { Vector3 }
	local p = {}
	local verts = { Vector2.new(-9, -4), Vector2.new(-5, 5), Vector2.new(0, 8), Vector2.new(5, 2), Vector2.new(10, 6), Vector2.new(7, -5), Vector2.new(0, -8), Vector2.new(-9, -4) }
	for i = 1, #verts - 1 do line(p, verts[i], verts[i + 1], 4, scale) end
	return p
end

local function starShape(scale: number): {Vector3}
	local p={}
	local verts={}
	for i=0,9 do local a=-math.pi/2+i*math.pi/5; local r=if i%2==0 then 10 else 4.4; table.insert(verts,Vector2.new(math.cos(a)*r,math.sin(a)*r)) end
	for i=1,#verts do line(p,verts[i],verts[(i%#verts)+1],3,scale) end
	return p
end

local function butterfly(scale: number): {Vector3}
	local p={}
	for side=-1,1,2 do
		local base=Vector2.new(side*0.8,-2)
		line(p,base,Vector2.new(side*7,7),7,scale); line(p,Vector2.new(side*7,7),Vector2.new(side*10,1),5,scale); line(p,Vector2.new(side*10,1),base,7,scale)
		line(p,base,Vector2.new(side*6,-8),6,scale); line(p,Vector2.new(side*6,-8),Vector2.new(side*7,0),5,scale)
	end
	line(p,Vector2.new(0,-7),Vector2.new(0,7),8,scale)
	return p
end

local function jellyfish(scale: number): {Vector3}
	local p={}
	for i=0,22 do local a=math.pi+(i/22)*math.pi; table.insert(p,Vector3.new(math.cos(a)*9*scale,math.sin(a)*7*scale+2*scale,0)) end
	for x=-6,6,3 do for i=0,8 do local y=-i*1.25; table.insert(p,Vector3.new((x+math.sin(i*0.8+x)*1.1)*scale,y*scale,0)) end end
	return p
end

local function crown(scale: number): {Vector3}
	local p={}; local v={Vector2.new(-10,-5),Vector2.new(-9,5),Vector2.new(-4,0),Vector2.new(0,8),Vector2.new(4,0),Vector2.new(9,5),Vector2.new(10,-5),Vector2.new(-10,-5)}
	for i=1,#v-1 do line(p,v[i],v[i+1],4,scale) end; return p
end

local function castle(scale: number): {Vector3}
	local p={}
	line(p,Vector2.new(-11,-8),Vector2.new(11,-8),10,scale); line(p,Vector2.new(-9,-8),Vector2.new(-9,7),8,scale); line(p,Vector2.new(9,-8),Vector2.new(9,7),8,scale)
	for x=-9,9,9 do line(p,Vector2.new(x-2,7),Vector2.new(x,10),3,scale); line(p,Vector2.new(x,10),Vector2.new(x+2,7),3,scale) end
	line(p,Vector2.new(-9,5),Vector2.new(9,5),8,scale); line(p,Vector2.new(-2,-8),Vector2.new(-2,1),5,scale); line(p,Vector2.new(2,-8),Vector2.new(2,1),5,scale)
	return p
end

local function rabbit(scale: number): {Vector3}
	local p=ring(24,6*scale)
	for side=-1,1,2 do for i=0,9 do local a=(i/9)*math.pi*2; table.insert(p,Vector3.new(side*3.2*scale+math.cos(a)*1.6*scale,7.2*scale+math.sin(a)*4.2*scale,0)) end end
	return p
end

local function aurora(scale: number): {Vector3}
	local p={}
	for curtain=-2,2 do for i=0,18 do local x=(i-9)*1.25; local y=curtain*2.1+math.sin(i*0.6+curtain)*2.5; table.insert(p,Vector3.new(x*scale,y*scale,curtain*1.2)) end end
	return p
end

local function patternPoints(id: string, scale: number): { Vector3 }
	if id == "CandyPop" then return flower(45,9*scale)
	elseif id == "StarSprinkle" then return starShape(scale)
	elseif id == "BloomRing" then return flower(54,10*scale)
	elseif id == "CometTrail" then return spiral(54,12*scale)
	elseif id == "ConfettiCrackle" then return constellation(scale)
	elseif id == "Heartbeat" then return heart(44,0.58*scale)
	elseif id == "ButterflyTrail" then return butterfly(scale)
	elseif id == "SpiralLollipop" then return spiral(66,13*scale)
	elseif id == "OceanJellyfish" then return jellyfish(scale)
	elseif id == "PhoenixRise" then return phoenix(scale)
	elseif id == "DragonDance" then return dragon(scale)
	elseif id == "SaturnParade" then
		local p=ring(30,6*scale); for i=1,28 do local a=(i-1)/28*math.pi*2; table.insert(p,Vector3.new(math.cos(a)*12*scale,math.sin(a)*3.1*scale,0)) end; return p
	elseif id == "MoonRabbit" then return rabbit(scale)
	elseif id == "NeonCrown" then return crown(scale)
	elseif id == "AuroraCurtains" then return aurora(scale)
	elseif id == "FestivalCastle" then return castle(scale)
	elseif id == "BlackHole" then return spiral(78,14*scale)
	elseif id == "TimeFreeze" then return constellation(scale*1.2)
	elseif id == "RainbowStorm" then local p=spiral(72,14*scale); for _,v in ring(32,9*scale) do table.insert(p,v) end; return p
	elseif id == "GrandFinale" then local p=flower(60,13*scale); for _,v in ring(38,9*scale) do table.insert(p,v) end; for _,v in starShape(scale*0.9) do table.insert(p,v) end; return p
	elseif id == "DoubleRing" then
		local p = ring(28, 8 * scale)
		for _, v in ring(18, 4.5 * scale) do table.insert(p, v) end
		return p
	elseif id == "Heart" then return heart(42, 0.58 * scale)
	elseif id == "Smiley" then return smiley(scale)
	elseif id == "Flower" then return flower(52, 10 * scale)
	elseif id == "Planet" then
		local p = ring(30, 6 * scale)
		for i = 1, 24 do
			local a = ((i - 1) / 24) * math.pi * 2
			table.insert(p, Vector3.new(math.cos(a) * 11 * scale, math.sin(a) * 3 * scale, 0))
		end
		return p
	elseif id == "Phoenix" then return phoenix(scale)
	elseif id == "Dragon" then return dragon(scale)
	elseif id == "Galaxy" then return spiral(60, 12 * scale)
	elseif id == "Constellation" then return constellation(scale)
	end
	local p = {}
	for i = 1, 48 do
		local theta = math.acos(1 - 2 * (i / 49))
		local phi = math.pi * (1 + math.sqrt(5)) * i
		table.insert(p, Vector3.new(math.sin(theta) * math.cos(phi), math.cos(theta), math.sin(theta) * math.sin(phi)) * 10 * scale)
	end
	return p
end

local function dot(parent: Instance, origin: Vector3, target: Vector3, color: Color3, delayTime: number, size: number)
	local p = Instance.new("Part")
	p.Shape = Enum.PartType.Ball
	p.Size = Vector3.one * size
	p.Material = Enum.Material.Neon
	p.Color = color
	p.CanCollide = false
	p.CanQuery = false
	p.CanTouch = false
	p.Anchored = true
	p.Transparency = 1
	p.Position = origin
	p.Parent = parent
	task.delay(delayTime, function()
		if not p.Parent then return end
		p.Transparency = 0
		TweenService:Create(p, TweenInfo.new(0.75, Enum.EasingStyle.Quart, Enum.EasingDirection.Out), { Position = target }):Play()
		task.delay(0.65, function()
			if p.Parent then TweenService:Create(p, TweenInfo.new(0.55), { Transparency = 1, Size = p.Size * 0.35 }):Play() end
		end)
	end)
	Debris:AddItem(p, 1.8 + delayTime)
end

local function explosionFlash(parent: Instance, position: Vector3, color: Color3, scale: number)
	local flash = Instance.new("Part")
	flash.Name = "ExplosionFlash"
	flash.Shape = Enum.PartType.Ball
	flash.Size = Vector3.one
	flash.Position = position
	flash.Color = color
	flash.Material = Enum.Material.Neon
	flash.Anchored = true
	flash.CanCollide = false
	flash.CanQuery = false
	flash.Parent = parent
	local light = Instance.new("PointLight")
	light.Color = color
	light.Brightness = 7 * qualityScale()
	light.Range = 38 * scale
	light.Shadows = qualityScale() > 0.8
	light.Parent = flash
	TweenService:Create(flash, TweenInfo.new(0.24, Enum.EasingStyle.Quart, Enum.EasingDirection.Out), { Size = Vector3.one * 9 * scale, Transparency = 1 }):Play()
	TweenService:Create(light, TweenInfo.new(0.45), { Brightness = 0, Range = 52 * scale }):Play()
	Debris:AddItem(flash, 0.55)
end

local function fallingEmber(parent: Instance, origin: Vector3, color: Color3, rng: Random, scale: number)
	local ember = Instance.new("Part")
	ember.Shape = Enum.PartType.Ball
	ember.Size = Vector3.one * rng:NextNumber(0.16, 0.3) * scale
	ember.Material = Enum.Material.Neon
	ember.Color = color
	ember.Anchored = true
	ember.CanCollide = false
	ember.CanQuery = false
	ember.Position = origin + Vector3.new(rng:NextNumber(-8, 8), rng:NextNumber(-1, 5), rng:NextNumber(-4, 4)) * scale
	ember.Parent = parent
	TweenService:Create(ember, TweenInfo.new(rng:NextNumber(1.2, 2), Enum.EasingStyle.Quad, Enum.EasingDirection.In), { Position = ember.Position + Vector3.new(rng:NextNumber(-4, 4), rng:NextNumber(-18, -10), rng:NextNumber(-3, 3)), Transparency = 1 }):Play()
	Debris:AddItem(ember, 2.1)
end

function Renderer.render(result: any)
	local folder = Instance.new("Folder")
	folder.Name = `Firework_{result.userId}_{result.launchIndex}`
	folder.Parent = workspace
	local color = GameConfig.COLORS[result.color] or Color3.new(1, 1, 1)
	if result.variant == "Golden" then color = Color3.fromRGB(255, 191, 46) end
	-- Fireworks are the visual payoff of the whole loop. Keep their silhouette
	-- readable from the spectator steps without increasing particle count.
	local variantScale = if result.variant == "Giant" then 2.05 elseif result.variant == "Big" then 1.62 else 1.24
	local rarityScale = ({ Common = 0.92, Uncommon = 1, Rare = 1.08, Epic = 1.18, Legendary = 1.28, Secret = 1.42 })[result.rarity] or 1
	variantScale *= rarityScale
	local rng = Random.new(result.seed)
	local origin = if typeof(result.origin)=="Vector3" then result.origin else Vector3.new(rng:NextNumber(-20, 20), 5, rng:NextNumber(-12, 12))
	local drift=if result.pattern=="CometTrail" then Vector3.new(18,0,-7) elseif result.pattern=="DragonDance" then Vector3.new(-12,0,9) else Vector3.zero
	local apex = Vector3.new(origin.X, rng:NextNumber(66, 80), origin.Z)+drift
	if result.userId==Players.LocalPlayer.UserId then CameraController.play(origin,apex) end
	local rocketModel = RocketFactory.createModel({ shell = result.shell or "Paper", color = result.color, spark = result.spark or "Bright", effect=result.pattern }, true)
	rocketModel.Name = "FlyingFirework"
	rocketModel:PivotTo(CFrame.new(origin))
	rocketModel.Parent = folder
	local rocket = rocketModel.PrimaryPart :: BasePart
	local light = Instance.new("PointLight")
	light.Color = color
	light.Range = 14
	light.Brightness = 3
	light.Parent = rocket
	local back = Instance.new("Attachment")
	back.Position = Vector3.new(0, -1.2, 0)
	back.Parent = rocket
	local front = Instance.new("Attachment")
	front.Position = Vector3.new(0, 0.6, 0)
	front.Parent = rocket
	local trail = Instance.new("Trail")
	trail.Attachment0 = back
	trail.Attachment1 = front
	trail.Color = ColorSequence.new(Color3.new(1, 1, 1), color)
	trail.LightEmission = 1
	trail.Lifetime = 0.48 * qualityScale()
	trail.MinLength = 0.05
	trail.WidthScale = NumberSequence.new({ NumberSequenceKeypoint.new(0, 0), NumberSequenceKeypoint.new(0.2, 1), NumberSequenceKeypoint.new(1, 0) })
	trail.Parent = rocket
	local exhaust = Instance.new("ParticleEmitter")
	exhaust.Texture = "rbxasset://textures/particles/sparkles_main.dds"
	exhaust.Color = ColorSequence.new(Color3.new(1, 1, 1), color)
	exhaust.LightEmission = 1
	exhaust.Rate = math.floor(55 * qualityScale())
	exhaust.Lifetime = NumberRange.new(0.3, 0.65)
	exhaust.Speed = NumberRange.new(1, 4)
	exhaust.Acceleration = Vector3.new(0, -13, 0)
	exhaust.SpreadAngle = Vector2.new(24, 24)
	exhaust.Size = NumberSequence.new({ NumberSequenceKeypoint.new(0, 0.34), NumberSequenceKeypoint.new(1, 0) })
	exhaust.Transparency = NumberSequence.new({ NumberSequenceKeypoint.new(0, 0), NumberSequenceKeypoint.new(1, 1) })
	exhaust.Parent = back
	local delta = apex - origin
	for _, object in rocketModel:GetDescendants() do
		if object:IsA("BasePart") then TweenService:Create(object, TweenInfo.new(1.05, Enum.EasingStyle.Quad, Enum.EasingDirection.Out), { CFrame = object.CFrame + delta }):Play() end
	end
	task.delay(1.05, function()
		if rocketModel.Parent then rocketModel:Destroy() end
		explosionFlash(folder, apex, color, variantScale)
		local points = patternPoints(result.pattern, variantScale)
		local step = if qualityScale() < 0.6 then 2 else 1
		for i, offset in points do
			if i % step ~= 0 then continue end
			local c = color
			if result.variant == "Rainbow" or result.pattern=="RainbowStorm" or result.pattern=="AuroraCurtains" then c = Color3.fromHSV((i / #points+0.42) % 1, 0.78, 1) end
			local revealDelay = (i % 6) * 0.012
			if result.pattern == "DoubleRing" and i > 28 then revealDelay += 0.24
			elseif result.pattern == "Smiley" and i > 30 then revealDelay += 0.2
			elseif result.pattern == "Dragon" then revealDelay += (i / #points) * 0.32
			elseif result.pattern == "Constellation" or result.pattern=="FestivalCastle" then revealDelay += (i / #points) * 0.42
			elseif result.pattern=="DragonDance" or result.pattern=="PhoenixRise" or result.pattern=="ButterflyTrail" then revealDelay+=(i/#points)*0.34
			elseif result.pattern=="TimeFreeze" then revealDelay+=if i>#points/2 then 0.62 else 0
			elseif result.pattern=="BlackHole" then revealDelay+=(1-i/#points)*0.38
			elseif result.pattern=="GrandFinale" then revealDelay+=math.floor((i-1)/60)*0.24 end
			dot(folder, apex, apex + offset, c, revealDelay, if result.variant == "Giant" then 1.02 else 0.7)
		end
		local emberCount = math.floor((if result.rarity == "Secret" then 30 elseif result.rarity == "Legendary" then 22 else 12) * qualityScale())
		for _ = 1, emberCount do fallingEmber(folder, apex, color, rng, variantScale) end
		if result.variant == "Double" then
			task.delay(0.32, function()
				for i, offset in points do dot(folder, apex, apex + offset * 0.63, Color3.new(1, 1, 1), (i % 5) * 0.01, 0.54) end
			end)
		end
	end)
	Debris:AddItem(folder, 5)
end

return Renderer
