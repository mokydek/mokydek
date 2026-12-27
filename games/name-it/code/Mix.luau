--!strict
-- Name It · mixing: two index things with a plus between them ("зомби + дракон") make one thing out of
-- both (Config.Mix). Which one is the body:
--   two creatures      the bigger one, the smaller one rides on it; both stronger (MixPower)
--   creature + thing   the creature, it carries the thing as its weapon; stronger
--   wall / turret / trampoline… + anything   the structure, the other stands on top and lends it its
--                      way (a turret fires rockets or lasers, a wall stings who touches it, more health)
--   two held things    the first one, stronger, with the second's trick (fire, ice, a blast, a laser,
--                      breaking walls, coming back…), the second fixed to it
-- The mix becomes an entry of its own at run time (Items.indexById["Zombie+Dragon"]), so everything
-- that asks "what is this?" gets the mixed answer.

local ReplicatedStorage = game:GetService("ReplicatedStorage")

local NameIt = ReplicatedStorage:WaitForChild("NameIt")
local Config = require(NameIt:WaitForChild("Config"))
local Shared = require(NameIt:WaitForChild("Shared"))
local Items = require(script.Parent:WaitForChild("Items"))
local Factory = require(script.Parent:WaitForChild("ObjectFactory"))

local Mix = {}
local M = Config.Mix or { Power = 1.3, Recipes = {} }

local PLACED = { wall = true, turret = true, dome = true, world = true }

local function kindOf(e: any): string
	local t = Config.ItemTypes[e.type]
	return t and t.kind or "item"
end

local function recipeFor(a: string, b: string): any?
	for _, r in ipairs(M.Recipes or {}) do
		if (r[1] == a and r[2] == b) or (r[1] == b and r[2] == a) then
			return r
		end
	end
	return nil
end

-- the body and the other one, and how they go together
local function roles(a: any, b: any): (any, any, string)
	local ka, kb = kindOf(a), kindOf(b)
	if ka == "minion" and kb == "minion" then
		if b.size > a.size then
			return b, a, "rider"
		end
		return a, b, "rider"
	elseif ka == "minion" or kb == "minion" then
		if ka == "minion" then
			return a, b, "armed"
		end
		return b, a, "armed"
	elseif ka == "vehicle" or kb == "vehicle" then
		-- a vehicle carries the other one on top (and takes its gun, its wings…)
		if ka == "vehicle" then
			return a, b, "mounted"
		end
		return b, a, "mounted"
	elseif PLACED[ka] or PLACED[kb] then
		if PLACED[ka] then
			return a, b, "mounted"
		end
		return b, a, "mounted"
	end
	return a, b, "fitted"
end

-- what the body does, with the other's strengths on top
local function mergedSpec(body: any, other: any, how: string, recipe: any?): any
	local bs = Items.specFor(body.type, body.id)
	local os = Items.specFor(other.type, other.id)
	local s = table.clone(bs)
	local boost = (recipe and recipe.damage) or 1.2
	if type(s.damage) == "number" and s.damage > 0 then
		s.damage = math.floor(s.damage * boost + (tonumber(os.damage) or 0) * 0.3 + 0.5)
	end
	-- the other's trick
	if os.burn then
		s.burn = true
	end
	local freeze = (recipe and recipe.freeze) or os.freeze or (if other.id == "Snowball" or other.id == "Snowman" then 0.6 else nil)
	if freeze then
		s.freeze = freeze
	end
	if os.kind == "bomb" or os.kind == "rocket" or os.explode then
		s.blast = { radius = math.max(5, (tonumber(os.radius) or 9) * 0.6), damage = math.floor((tonumber(os.damage) or 40) * 0.5) }
	end
	if os.laser and s.kind == "gun" then
		s.laser = true
	end
	if os.light then
		s.light = os.light
	end
	if os.breaker then
		s.breaker = math.max(tonumber(s.breaker) or 1, os.breaker)
	end
	if os.knock then
		s.knock = math.max(tonumber(s.knock) or 0, os.knock)
	end
	if os.returns then
		s.returns = true
	end
	if s.kind == "food" and os.heal then
		s.heal = (tonumber(s.heal) or 0) + os.heal
	end
	if s.kind == "coil" and os.gravity then
		s.gravity = math.min(tonumber(s.gravity) or 1, os.gravity)
	end
	if (s.kind == "coil" or s.kind == "ride") and os.boost then
		s.boost = math.max(tonumber(s.boost) or 1, os.boost)
	end
	if s.kind == "gun" and (os.pellets or 1) > 1 then
		s.pellets = math.max(s.pellets or 1, os.pellets)
		s.spread = math.max(s.spread or 0, os.spread or 0.08)
	end
	-- a turret fires the way the other one does
	if s.kind == "turret" then
		if os.kind == "rocket" or os.kind == "bomb" then
			s.style = "rocket"
			s.radius = tonumber(os.radius) or 9
			s.damage = math.max(tonumber(s.damage) or 0, tonumber(os.damage) or 40)
			s.cooldown = math.max(tonumber(s.cooldown) or 1, 1.6)
			s.speed = tonumber(os.speed) or 90
		elseif os.laser then
			s.style = "laser"
		elseif os.kind == "bow" then
			s.style = "bow"
			s.speed = tonumber(os.speed) or 150
		elseif os.kind == "gun" then
			s.damage = math.max(tonumber(s.damage) or 0, tonumber(os.damage) or 0)
			s.cooldown = math.min(tonumber(s.cooldown) or 1, tonumber(os.cooldown) or 1)
		end
		s.range = math.max(tonumber(s.range) or 70, tonumber(os.range) or 0, 70)
	end
	-- a vehicle gets the other's gun, or flies when the other one does
	if s.kind == "vehicle" then
		if os.kind == "rocket" or os.kind == "bomb" then
			s.gun = { style = "rocket", damage = math.max(40, tonumber(os.damage) or 40), radius = tonumber(os.radius) or 9,
				cooldown = 2, speed = tonumber(os.speed) or 120, at = { 0, 0.5, -0.5 }, aim = 180 }
		elseif os.laser or os.kind == "magic" then
			s.gun = { style = "laser", damage = math.max(10, tonumber(os.damage) or 12), cooldown = 0.4, at = { 0, 0.5, -0.5 }, aim = 180 }
		elseif os.kind == "gun" or os.kind == "bow" or os.kind == "turret" then
			s.gun = { style = "bullet", damage = math.max(6, tonumber(os.damage) or 8), cooldown = 0.2, at = { 0, 0.5, -0.5 }, aim = 180 }
		elseif type(os.gun) == "table" and not s.gun then
			s.gun = os.gun
		end
		if os.kind == "vehicle" and (os.mode == "fly" or os.mode == "plane") and s.mode ~= "plane" then
			s.mode = "fly"
			s.climb = os.climb or 20
		elseif os.kind == "fly" or os.kind == "glide" then
			s.mode = "fly"
			s.climb = 18
		end
		s.hp = math.floor((tonumber(s.hp) or 500) * 1.2)
	end
	-- a wall stings whoever touches it
	if s.kind == "wall" and (os.kind == "trap" or (tonumber(os.damage) or 0) > 0) then
		s.touch = math.max(tonumber(s.touch) or 0, math.floor((tonumber(os.damage) or 10) * 0.5 * ((recipe and recipe.damage) or 1)))
	end
	s.power = (recipe and recipe.power) or M.Power or 1.3
	return s
end

-- The entry of a mix (made once, then remembered).
function Mix.entry(a: any, b: any): (any, any, any, string)
	local body, other, how = roles(a, b)
	local id = body.id .. "+" .. other.id
	local known = Items.indexById[id]
	if known then
		return known, body, other, how
	end
	local recipe = recipeFor(a.id, b.id)
	local e = table.clone(body)
	e.id = id
	e.words = {}
	e.mix = { body.id, other.id }
	e.spec = mergedSpec(body, other, how, recipe)
	if body.hp then
		e.hp = math.floor(body.hp + (tonumber(other.hp) or 0) * 0.6 + (if how == "mounted" then 100 else 0))
	end
	if how == "rider" then
		e.size = math.max(body.size, other.size) * 1.1
	end
	Items.indexById[id] = e
	return e, body, other, how
end

-- The two index things a mixed name means (nil when either part means nothing).
function Mix.entries(title: string): (any?, any?)
	local a, b = Shared.splitMix(title)
	if not a or not b then
		return nil, nil
	end
	local ea = Factory.indexEntry(a)
	local eb = Factory.indexEntry(b)
	if not ea or not eb then
		return nil, nil
	end
	return ea, eb
end

-- The mixed thing, prepared like any made thing (nil + reason when it can't be made).
function Mix.create(title: string): (Model?, string)
	local ea, eb = Mix.entries(title)
	if not ea or not eb then
		return nil, "nothing"
	end
	-- an event does not mix: it happens ("зомби + нюк" is the nuke)
	for _, ev in ipairs({ ea, eb }) do
		if kindOf(ev) == "event" then
			local src = Factory.indexModel(ev)
			local model = src and Factory.prepare(src, title, ev.size, ev.size)
			return model, if model then "index" else "nothing"
		end
	end
	local e, body, other, how = Mix.entry(ea, eb)
	local mainSrc = Factory.indexModel(body)
	local extraSrc = Factory.indexModel(other)
	if not mainSrc or not extraSrc then
		return nil, "nothing"
	end
	local main = Factory.prepare(mainSrc, title, e.size, e.size)
	if not main then
		extraSrc:Destroy()
		return nil, "nothing"
	end
	-- the other one, smaller, where it belongs on the body
	local share = if how == "rider" then 0.5 elseif how == "armed" then 0.6 elseif how == "mounted" then 0.6 else 0.5
	local otherSize = math.min(other.size, e.size * share)
	local extra = Factory.prepare(extraSrc, other.id, otherSize, otherSize)
	if not extra then
		return main, "mix"
	end
	local mcf, msize = main:GetBoundingBox()
	local _, esize = extra:GetBoundingBox()
	local at: CFrame
	if how == "armed" then
		-- in its right hand, upright, at the side
		at = mcf * CFrame.new(msize.X / 2 + esize.X * 0.3, -msize.Y * 0.05, -msize.Z * 0.15)
	elseif how == "fitted" then
		-- fixed along the top of the first one
		at = mcf * CFrame.new(0, msize.Y / 2 + esize.Y * 0.35, 0)
	elseif how == "rider" then
		-- sits on its back (about three quarters of its height up), legs down into it
		at = mcf * CFrame.new(0, -msize.Y / 2 + msize.Y * 0.72 + esize.Y * 0.28, msize.Z * 0.05)
	else
		-- stands on top
		at = mcf * CFrame.new(0, msize.Y / 2 + esize.Y / 2, 0)
	end
	extra:PivotTo(at)
	extra.Name = "Mixed"
	for _, name in ipairs({ "IndexId", "DraftId", "Title", "NameItObject", "BoxSize" }) do
		extra:SetAttribute(name, nil)
	end
	for _, d in ipairs(extra:GetDescendants()) do
		if d:IsA("BasePart") then
			d.CanCollide = how == "mounted"
		end
	end
	extra.Parent = main
	-- one thing now: its box and pivot round both
	local cf, size = main:GetBoundingBox()
	main.WorldPivot = cf
	main:SetAttribute("BoxSize", size)
	main:SetAttribute("IndexId", e.id)
	main:SetAttribute("DraftId", "mix:" .. e.id)
	main:SetAttribute("MixBody", body.id)
	main:SetAttribute("MixWith", other.id)
	if kindOf(body) == "minion" then
		main:SetAttribute("MixPower", e.spec.power or 1.3)
	end
	return main, "mix"
end

return Mix
