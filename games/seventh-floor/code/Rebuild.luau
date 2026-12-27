-- Мир перестраивается за спиной: меняет только то, что сейчас не в кадре.
local Rebuild = {}
local Game = workspace:WaitForChild("SEVENTH_FLOOR")
local Props = Game:WaitForChild("Props")
local origins, phantom = {}, nil
local function remember(p) if p and origins[p] == nil then origins[p] = p.CFrame end end
local function visible(view, pos)
	local to = pos - view.pos
	if to.Magnitude < 1 then return true end
	if view.look:Dot(to.Unit) < 0.45 then return false end
	local par = RaycastParams.new()
	par.FilterType = Enum.RaycastFilterType.Exclude
	par.FilterDescendantsInstances = {Game.Entities, Game.Fire, Props.Notes}
	return workspace:Raycast(view.pos, to, par) == nil
end
Rebuild.visible = visible
-- только глухие участки стен: ни один слот не попадает на дверной проём
local YAW = CFrame.Angles(0, math.pi, 0)
local SLOTS = {
	CFrame.new(5,8.4,-11.3), CFrame.new(21.5,8.4,-11.3), CFrame.new(31,8.4,-11.3), CFrame.new(35,8.4,-11.3),
	CFrame.new(4,8.4,11.3) * YAW, CFrame.new(22,8.4,11.3) * YAW,
	CFrame.new(31,8.4,11.3) * YAW, CFrame.new(35,8.4,11.3) * YAW,
	CFrame.new(50,8.4,11.3) * YAW,
}
-- страховка: отказаться от слота, если рядом створка, наличник или перемычка
local DOOR_NAMES = {Leaf=true, Panel=true, Handle=true, Jamb=true, Lintel=true}
local function slotFree(cf)
	local op = OverlapParams.new()
	op.FilterType = Enum.RaycastFilterType.Include
	op.FilterDescendantsInstances = {Game.Apartment.Doors, Game.Apartment.Trim}
	for _, h in ipairs(workspace:GetPartBoundsInBox(cf, Vector3.new(5.6, 6.6, 5.6), op)) do
		if DOOR_NAMES[h.Name] then return false end
	end
	return true
end
local function pickSlot()
	for _ = 1, 12 do
		local cf = SLOTS[math.random(1, #SLOTS)]
		if slotFree(cf) then return cf end
	end
	return nil
end
Rebuild.slotFree = slotFree
local function photos()
	local out = {}
	local f = Props:FindFirstChild("Photos")
	if f then for _, m in ipairs(f:GetChildren()) do
		if m:IsA("Model") and m.PrimaryPart then out[#out+1] = m.PrimaryPart end
	end end
	return out
end
local M = {}
M[#M+1] = {name="photo_move", pick=function()
	local l = photos(); if #l == 0 then return nil end
	return l[math.random(1, #l)]
end, apply=function(p)
	local cf = pickSlot()
	if not cf then error("нет свободного места на стене") end
	local m = p.Parent
	for _, c in ipairs(m:GetChildren()) do if c:IsA("BasePart") then remember(c) end end
	m:PivotTo(cf * CFrame.Angles(0, 0, math.rad(math.random(-6, 6))))
end}
M[#M+1] = {name="photo_smear", pick=function()
	local l = photos(); if #l == 0 then return nil end
	for _ = 1, 4 do
		local p = l[math.random(1, #l)]
		local pic = p and p:FindFirstChild("Pic")
		local pa = pic and pic:FindFirstChild("Paper")
		local sm = pa and pa:FindFirstChild("Smear")
		if sm and sm.BackgroundTransparency > 0.5 then return p end
	end
	return nil
end, apply=function(p)
	local pic = p:FindFirstChild("Pic")
	local pa = pic and pic:FindFirstChild("Paper")
	local sm = pa and pa:FindFirstChild("Smear")
	if sm then sm.BackgroundTransparency = 0.12 end
end}
M[#M+1] = {name="photo_flip", pick=function()
	local l = photos(); if #l == 0 then return nil end
	return l[math.random(1, #l)]
end, apply=function(p)
	local m = p.Parent
	for _, c in ipairs(m:GetChildren()) do if c:IsA("BasePart") then remember(c) end end
	m:PivotTo(m:GetPivot() * CFrame.Angles(0, 0, math.pi))
end}
M[#M+1] = {name="lamp_death", pick=function()
	local lm = Game.Apartment:FindFirstChild("Lamps")
	if not lm then return nil end
	local alive = {}
	for _, f in ipairs(lm:GetChildren()) do
		local host = f.PrimaryPart
		local l = host and host:FindFirstChildWhichIsA("Light")
		if l and l.Enabled and l.Brightness > 0.05 then alive[#alive+1] = host end
	end
	if #alive <= 1 then return nil end
	return alive[math.random(1, #alive)]
end, apply=function(host)
	local l = host:FindFirstChildWhichIsA("Light")
	if l then l.Enabled = false; l.Brightness = 0 end
	host.Color = Color3.fromRGB(78,74,70)
end}
M[#M+1] = {name="chair_in_corridor", pick=function()
	local k = Props:FindFirstChild("Kitchen")
	if not k then return nil end
	for _, c in ipairs(k:GetChildren()) do
		if c.Name == "SpareChair" and c:IsA("BasePart") and not c:GetAttribute("Moved") then return c end
	end
	return nil
end, apply=function(c)
	remember(c); c:SetAttribute("Moved", true)
	c.CFrame = CFrame.new(math.random(20, 50), 3.2, math.random(-30, 30) / 10)
		* CFrame.Angles(0, math.rad(math.random(0, 359)), 0)
end}
M[#M+1] = {name="mirror_black", pick=function()
	local co = Props:FindFirstChild("Furniture")
	local m = co and co:FindFirstChild("Mirror")
	if m and m:IsA("BasePart") and m.Reflectance > 0.1 then return m end
	return nil
end, apply=function(m)
	m.Reflectance = 0; m.Transparency = 0
	m.Material = Enum.Material.SmoothPlastic
	m.Color = Color3.fromRGB(8,8,9)
end}
M[#M+1] = {name="door_closes", pick=function()
	local d = Game.Apartment:FindFirstChild("Doors")
	local md = d and d:FindFirstChild("MarkDoor")
	if md and md:GetAttribute("IsOpen") == true then return md.PrimaryPart end
	return nil
end, apply=function(leaf)
	local m = leaf.Parent
	local h, o = m:GetAttribute("Hinge"), m:GetAttribute("Offset")
	if h and o then m:PivotTo(CFrame.new(h) * CFrame.new(o)) end
	m:SetAttribute("IsOpen", false); m:SetAttribute("Alpha", 0)
end}
M[#M+1] = {name="phantom_door", pick=function()
	if phantom and phantom.Parent then return nil end
	local a = Instance.new("Part")
	a.Name = "__probe"; a.Anchored = true; a.CanCollide = false; a.CanQuery = false
	a.Transparency = 1; a.Size = Vector3.one; a.CFrame = CFrame.new(24, 5, 11.4)
	a.Parent = Game.Entities
	return a
end, apply=function(a)
	a:Destroy()
	local d = Instance.new("Part")
	d.Name = "PhantomDoor"; d.Size = Vector3.new(7, 10, 0.5)
	d.CFrame = CFrame.new(24, 5, 11.4)
	d.Anchored = true; d.CanCollide = true
	d.Material = Enum.Material.Wood; d.Color = Color3.fromRGB(58,42,30)
	d:SetAttribute("SF", "Door")
	d.Parent = Game.Apartment:FindFirstChild("Doors")
	phantom = d
end}
local used = {}
function Rebuild.reset()
	for p, cf in pairs(origins) do
		if p and p.Parent then p.CFrame = cf; p:SetAttribute("Moved", nil) end
	end
	if phantom then phantom:Destroy(); phantom = nil end
	table.clear(used)
	local f = Props:FindFirstChild("Photos")
	if f then for _, p in ipairs(f:GetChildren()) do
		-- SurfaceGui "Pic" висит на детали Face (= PrimaryPart), а не на самой модели
		local face = p:IsA("Model") and p.PrimaryPart or p
		local pic = face and face:FindFirstChild("Pic")
		local pa = pic and pic:FindFirstChild("Paper")
		if pa then
			local sm = pa:FindFirstChild("Smear")
			if sm then sm.BackgroundTransparency = 1 end
			for _, c in ipairs(pa:GetChildren()) do
				if c.Name == "Head" or c.Name == "Body" then c.BackgroundTransparency = 0 end
			end
		end
	end end
	local co = Props:FindFirstChild("Furniture")
	local m = co and co:FindFirstChild("Mirror")
	if m then
		m.Reflectance = 0.42; m.Transparency = 0
		m.Material = Enum.Material.Glass; m.Color = Color3.fromRGB(120,130,140)
	end
end
function Rebuild.step(view, intensity)
	local order = {}
	for i = 1, #M do order[i] = i end
	for i = #order, 2, -1 do
		local j = math.random(1, i)
		order[i], order[j] = order[j], order[i]
	end
	for _, idx in ipairs(order) do
		local m = M[idx]
		local cnt = used[m.name] or 0
		local cap = (m.name == "photo_move" or m.name == "photo_smear") and 4 or 1
		if cnt < cap then
			local ok, target = pcall(m.pick)
			if ok and target then
				if not visible(view, target.Position) then
					if pcall(m.apply, target) then used[m.name] = cnt + 1; return m.name end
				elseif target.Name == "__probe" then target:Destroy() end
			end
		end
	end
	return nil
end
return Rebuild
