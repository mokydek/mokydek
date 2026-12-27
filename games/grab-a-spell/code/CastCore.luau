-- Shared engines the 40 abilities are built on: projectiles, zones, walls,
-- tethers, telegraphs. Projectiles are pure server-side data; clients draw them.

local Players = game:GetService("Players")
local RunService = game:GetService("RunService")
local Debris = game:GetService("Debris")
local RS = game:GetService("ReplicatedStorage")

local shared = RS:WaitForChild("GrabASpell")
local Config = require(shared.Config)
local Passives = require(shared.Passives)
local Net = require(shared.Net)

local PS = require(script.Parent.PlayerState)
local Combat = require(script.Parent.Combat)

local Core = {}

local projectiles = {}
local zones = {}
local tethers = {}
local nextId = 0
local function newId() nextId += 1 return nextId end
local function now() return workspace:GetServerTimeNow() end
Core.now = now

local worldFolder
function Core.world()
	if not worldFolder then
		worldFolder = workspace:WaitForChild("GrabASpell"):WaitForChild("World")
	end
	return worldFolder
end

function Core.params(ignoreChar)
	local rp = RaycastParams.new()
	rp.FilterType = Enum.RaycastFilterType.Exclude
	rp.RespectCanCollide = true
	local skip = { workspace.GrabASpell.Crystals, workspace.GrabASpell.FX }
	if ignoreChar then table.insert(skip, ignoreChar) end
	rp.FilterDescendantsInstances = skip
	return rp
end

function Core.ground(pos, ignoreChar)
	local r = workspace:Raycast(pos + Vector3.new(0, 12, 0), Vector3.new(0, -220, 0), Core.params(ignoreChar))
	return r and r.Position or pos
end

function Core.clampAim(origin, aim, range)
	local flat = Vector3.new(aim.X - origin.X, 0, aim.Z - origin.Z)
	if flat.Magnitude > range then flat = flat.Unit * range end
	return origin + flat
end

-- ============ projectiles ============
-- p: dir, speed, range, dmg, radius, theme, owner, pierce, homing, gravity,
--    hit(victim,pos,proj), expire(pos,proj), opts (damage opts table)
function Core.fire(owner, origin, dirs, p)
	if #projectiles > Config.MAX_LIVE_PROJECTILES then return end
	local char = owner and owner.Character
	local items = {}
	for _, dir in ipairs(dirs) do
		local id = newId()
		projectiles[#projectiles + 1] = {
			id = id, pos = origin, dir = dir, vel = dir * p.speed,
			speed = p.speed, remaining = p.range,
			dmg = p.dmg, radius = math.max(0.4, (p.radius or 1.5) * 0.5),
			-- how far off a body the shot may pass and still count. Scaled off the
			-- drawn size so a wall of a spell is not held to the same slack as a
			-- dart, with a floor so the thinnest shot in the book is still catchable
			assistR = math.max(Config.ASSIST_R, (p.radius or 1.5) * 1.1),
			range = p.range,   -- kept whole: Ricochet needs to know what full range was
			owner = owner, theme = p.theme, fx = p.fx, opts = p.opts or {},
			pierce = p.pierce or 0, hits = {},
			homing = p.homing, gravity = p.gravity,
			hit = p.hit, expire = p.expire,
			rp = Core.params(char),
		}
		items[#items + 1] = { id = id, d = dir }
	end
	Net.FX():FireAllClients("proj", {
		o = origin, sp = p.speed, r = p.range, sz = p.radius or 1.5,
		th = p.theme, fx = p.fx, g = p.gravity and true or false, items = items,
	})
end

local function endProjectile(index, pos, didHit)
	local pr = projectiles[index]
	if not pr then return end
	table.remove(projectiles, index)
	Net.FX():FireAllClients("hit", { id = pr.id, p = pos, th = pr.theme, fx = pr.fx, big = didHit, sz = pr.radius * 2 })
	if pr.expire then
		local ok, err = pcall(pr.expire, pos, pr)
		if not ok then warn("[GAS] projectile expire: ", err) end
	end
end

-- ============ the forgiving half of a hit ============
-- Two tests decide whether a shot lands, and they are deliberately different
-- sizes. The spherecast is the honest one: it is about the size of the thing
-- you can see and it collides with the world, so a fireball that visibly
-- clears a doorway clears it. This is the other one -- a fat capsule around
-- each enemy, tested against the line the shot covered this frame and blind to
-- scenery. It only ever ADDS hits, never takes one away, which is why it can
-- be this generous without making cover useless: a wall still stops the shot,
-- it just no longer takes a near miss with it.
--
-- The enemy list is built once per step and shared by every projectile with
-- the same owner. Per projectile it meant forty list builds a frame in a busy
-- round, each one walking every player on the server.
local function bodiesFor(owner, cache)
	local key = owner or "world"
	local list = cache[key]
	if not list then
		list = {}
		for _, victim in ipairs(Combat.alivePlayers(owner)) do
			local _, _, hrp = Combat.charOf(victim)
			if hrp then list[#list + 1] = { v = victim, hrp = hrp } end
		end
		cache[key] = list
	end
	return list
end

-- The nearest enemy whose capsule the segment passes through, and how far
-- along the segment it sits. That distance is what answers the only question
-- worth asking once both tests have run: body first, or wall first.
local function nearestBody(pr, from, unit, len, cache)
	local bestT, bestV, bestP
	for _, b in ipairs(bodiesFor(pr.owner, cache)) do
		if not pr.hits[b.v] then
			local to = b.hrp.Position - from
			local t = math.clamp(to:Dot(unit), 0, len)
			local off = to - unit * t
			-- a body is a capsule, not a ball: it is five studs tall and one
			-- wide, so the two slacks are not the same number
			local flat = math.sqrt(off.X * off.X + off.Z * off.Z)
			if flat <= pr.assistR and math.abs(off.Y) <= Config.ASSIST_Y then
				if not bestT or t < bestT then
					bestT, bestV, bestP = t, b.v, from + unit * t
				end
			end
		end
	end
	return bestV, bestP, bestT
end

local function stepProjectiles(dt)
	-- one enemy list per owner per step, thrown away at the end of it
	local cache = {}
	for i = #projectiles, 1, -1 do
		local pr = projectiles[i]
		local ownerSt = pr.owner and PS.get(pr.owner)

		-- Mark: the owner's shots steer toward whoever they last hit, whether or
		-- not the spell was ever written to home
		if Passives.has(ownerSt, "Mark") then
			local _, mhrp = Combat.markOf(pr.owner)
			if mhrp then
				local want = mhrp.Position - pr.pos
				if want.Magnitude > 1 then
					pr.dir = (pr.dir:Lerp(want.Unit, Passives.get("Mark").homing)).Unit
					pr.vel = pr.dir * pr.speed
				end
			end
		end

		if pr.homing then
			local target = Combat.nearest(pr.pos, 60, pr.owner, pr.hits)
			if target then
				local _, _, thrp = Combat.charOf(target)
				if thrp then
					local want = (thrp.Position - pr.pos).Unit
					pr.dir = (pr.dir:Lerp(want, pr.homing)).Unit
					pr.vel = pr.dir * pr.speed
				end
			end
		end

		if pr.gravity then
			pr.vel = pr.vel + Vector3.new(0, -pr.gravity * dt, 0)
			pr.dir = pr.vel.Unit
		end

		local stepVec = pr.vel * dt
		local stepLen = stepVec.Magnitude
		if stepLen > pr.remaining then
			stepVec = stepVec.Unit * pr.remaining
			stepLen = pr.remaining
		end

		local result = workspace:Spherecast(pr.pos, pr.radius, stepVec, pr.rp)

		-- The assist runs only when the honest test did NOT already find a body,
		-- and only if the body is nearer than whatever the sphere did hit -- so a
		-- man standing behind a wall is still behind a wall. Everything after this
		-- sees a result that looks exactly like a real spherecast hit, which is
		-- what keeps reflect, pierce and ricochet from needing to know about it.
		if stepLen > 1e-4 then
			local sphereVictim = result and Combat.playerFromPart(result.Instance) or nil
			if not sphereVictim then
				local unit = stepVec / stepLen
				local v, at, t = nearestBody(pr, pr.pos, unit, stepLen, cache)
				if v then
					local wallT = result and (result.Position - pr.pos):Dot(unit) or math.huge
					if t <= wallT then
						local _, _, vhrp = Combat.charOf(v)
						result = {
							Instance = vhrp,
							Position = at,
							Normal = -unit,
							Material = Enum.Material.Plastic,
							Distance = t,
						}
					end
				end
			end
		end

		if result then
			local victim = Combat.playerFromPart(result.Instance)
			if victim and not pr.hits[victim] then
				local vst = PS.get(victim)
				if vst and Combat.dodging(vst) then
					-- dashed through it: the shot carries on as if nobody were
					-- there, and it will not turn round for a second try
					pr.hits[victim] = true
					Combat.dodged(victim, result.Position)
					pr.pos = pr.pos + stepVec
					pr.remaining -= stepLen
					if pr.remaining <= 0.01 then endProjectile(i, pr.pos, false) end
				elseif vst and now() < vst.reflectUntil then
					-- Reflect: the shot turns around and belongs to the defender now
					vst.reflectUntil = 0
					pr.dir = -pr.dir
					pr.vel = -pr.vel
					pr.owner = victim
					pr.hits = {}
					pr.rp = Core.params(victim.Character)
					pr.pos = result.Position + pr.dir * 2
					Net.FX():FireAllClients("blocked", { p = result.Position, u = Combat.uidOf(victim) })
				else
					pr.hits[victim] = true
					if pr.hit then
						local ok, err = pcall(pr.hit, victim, result.Position, pr)
						if not ok then warn("[GAS] projectile hit: ", err) end
					else
						Combat.damage(victim, pr.dmg, pr.owner, pr.opts)
					end
					if pr.pierce > 0 then
						pr.pierce -= 1
						pr.pos = result.Position + pr.dir * (pr.radius + 1.5)
						pr.remaining -= stepLen
					else
						endProjectile(i, result.Position, true)
					end
				end
			elseif not victim then
				-- Ricochet: a shot that hits scenery turns around instead of dying.
				-- The clients draw a projectile by extrapolating a straight line
				-- from where it started, so they have to be told the new line --
				-- otherwise the hitbox bounces and the picture carries on through
				-- the wall.
				local rico = Passives.has(ownerSt, "Ricochet") and Passives.get("Ricochet") or nil
				if rico and (pr.bounces or 0) < rico.bounces and result.Normal then
					pr.bounces = (pr.bounces or 0) + 1
					local n = result.Normal
					pr.dir = (pr.dir - 2 * pr.dir:Dot(n) * n).Unit
					pr.vel = pr.dir * pr.speed
					pr.gravity = nil
					pr.pos = result.Position + pr.dir * (pr.radius + 0.6)
					pr.remaining = math.max(pr.remaining, (pr.range or 60) * rico.keep)
					Net.FX():FireAllClients("bounce", {
						id = pr.id, p = pr.pos, d = pr.dir, th = pr.theme,
						r = pr.remaining,
					})
				else
					endProjectile(i, result.Position, false)
				end
			else
				pr.pos = pr.pos + stepVec
				pr.remaining -= stepLen
			end
		else
			pr.pos = pr.pos + stepVec
			pr.remaining -= stepLen
			if pr.remaining <= 0.01 then
				endProjectile(i, pr.pos, false)
			end
		end
	end
end

-- ============ zones ============
-- z: pos, radius, dur, tick, onTick(playersInside, zone), owner, theme,
--    follow(fn -> Vector3), grow, onEnd(zone),
--    travel { dir, speed, range } -- a zone that WALKS. The server still moves
--    its own copy through follow(); travel is the same line handed to the
--    clients so their drawing walks with it. Without it a moving zone's
--    hitbox leaves its picture standing at the cast point.
function Core.zone(z)
	z.id = newId()
	z.expires = now() + z.dur
	z.nextTick = now()
	z.tick = z.tick or 0.5
	z.baseRadius = z.radius
	zones[#zones + 1] = z
	Net.FX():FireAllClients("zone", {
		id = z.id, p = z.pos, r = z.radius, dur = z.dur, th = z.theme,
		follow = z.followUser, grow = z.grow, travel = z.travel,
		-- the ability id, so a field can carry its own hand-built rig instead
		-- of the generic one for its theme
		fx = z.fx,
	})
	return z
end

function Core.killZone(z)
	for i, other in ipairs(zones) do
		if other == z then
			table.remove(zones, i)
			Net.FX():FireAllClients("zoneEnd", { id = z.id })
			if z.onEnd then pcall(z.onEnd, z) end
			return
		end
	end
end

local function stepZones()
	local t = now()
	for i = #zones, 1, -1 do
		local z = zones[i]
		if t >= z.expires then
			table.remove(zones, i)
			Net.FX():FireAllClients("zoneEnd", { id = z.id })
			if z.onEnd then pcall(z.onEnd, z) end
		else
			if z.follow then
				local p = z.follow()
				if p then z.pos = p end
			elseif z.owner then
				-- Mark: a field the owner planted crawls after whoever they hit,
				-- which turns every Area spell from a trap into a hound
				if Passives.has(PS.get(z.owner), "Mark") then
					local _, mhrp = Combat.markOf(z.owner)
					if mhrp then
						local to = Vector3.new(mhrp.Position.X, z.pos.Y, mhrp.Position.Z) - z.pos
						local step = Passives.get("Mark").drift * 0.1
						if to.Magnitude > step then
							z.pos = z.pos + to.Unit * step
							Net.FX():FireAllClients("zoneMove", { id = z.id, p = z.pos })
						end
					end
				end
			end
			if z.grow then
				z.radius = z.baseRadius + z.grow * (z.dur - (z.expires - t))
			end
			if t >= z.nextTick then
				z.nextTick = t + z.tick
				local inside = Combat.playersInSphere(z.pos, z.radius, z.hitOwner and nil or z.owner)
				if z.onTick then
					local ok, err = pcall(z.onTick, inside, z)
					if not ok then warn("[GAS] zone tick: ", err) end
				end
			end
		end
	end
end

-- ============ tethers (Life Link) ============
-- fx names an ability with its own cord rig; drain reverses which end the rig
-- sits on, so a life-stealing tether visibly runs victim -> caster
function Core.tether(owner, target, dur, tick, onTick, theme, fx, drain)
	local tt = {
		owner = owner, target = target, expires = now() + dur,
		tick = tick or 0.5, nextTick = now(), onTick = onTick,
	}
	tethers[#tethers + 1] = tt
	Net.FX():FireAllClients("tether", {
		a = Combat.uidOf(owner), b = Combat.uidOf(target), dur = dur, th = theme,
		fx = fx, drain = drain,
	})
	return tt
end

local function stepTethers()
	local t = now()
	for i = #tethers, 1, -1 do
		local tt = tethers[i]
		local _, _, ahrp = Combat.charOf(tt.owner)
		local _, _, bhrp = Combat.charOf(tt.target)
		if t >= tt.expires or not ahrp or not bhrp then
			table.remove(tethers, i)
		elseif t >= tt.nextTick then
			tt.nextTick = t + tt.tick
			pcall(tt.onTick, tt)
		end
	end
end

-- ============ moving a player from the server ============
-- Roblox gives a player's own client ownership of their character, so a
-- velocity the SERVER writes on it is overwritten by that client on its very
-- next physics frame. Every dash, pull and lift in this game was writing into a
-- value that was thrown away milliseconds later, which is why several of them
-- looked like they did nothing. Taking ownership for the length of the move --
-- and handing it straight back -- is what makes a server-driven move real.
--
-- step(hrp, hum, elapsed) runs every frame; return false to end early.
function Core.grip(player, dur, step)
	local _, _, hrp = Combat.charOf(player)
	if not hrp then return end
	pcall(function() hrp:SetNetworkOwner(nil) end)
	task.spawn(function()
		local t0 = now()
		while now() - t0 < dur do
			local _, hum, p = Combat.charOf(player)
			if not p then break end
			local ok, res = pcall(step, p, hum, now() - t0)
			if not ok then warn("[GAS] grip: ", res) break end
			if res == false then break end
			RunService.Heartbeat:Wait()
		end
		local _, _, p = Combat.charOf(player)
		if p then pcall(function() p:SetNetworkOwner(player) end) end
	end)
end

-- The same thing for a zone that drags people about: it collects whoever it has
-- taken hold of and gives them all back when it ends.
function Core.holder()
	local held = {}
	local h = {}
	function h.take(victim)
		if held[victim] then return end
		local _, _, hrp = Combat.charOf(victim)
		if not hrp then return end
		held[victim] = true
		pcall(function() hrp:SetNetworkOwner(nil) end)
	end
	function h.releaseAll()
		for victim in pairs(held) do
			local _, _, hrp = Combat.charOf(victim)
			if hrp then pcall(function() hrp:SetNetworkOwner(victim) end) end
		end
		held = {}
	end
	return h
end

-- ============ solid props (walls, decoys) ============
function Core.prop(props, lifetime)
	local p = Instance.new("Part")
	p.Anchored = true
	p.Material = Enum.Material.Neon
	p.TopSurface = Enum.SurfaceType.Smooth
	p.BottomSurface = Enum.SurfaceType.Smooth
	for k, v in pairs(props) do p[k] = v end
	p.Parent = Core.world()
	if lifetime then Debris:AddItem(p, lifetime) end
	return p
end

-- ============ telegraph then boom ============
function Core.telegraph(pos, radius, delay, theme, onBoom)
	Net.FX():FireAllClients("tele", { p = pos, r = radius, d = delay, th = theme })
	task.delay(delay, function()
		-- somebody is fighting somewhere, or somebody is on the range: either way
		-- a telegraph has a reason to exist
		if not Combat.fightActive and Combat.trainingLive <= 0 then return end
		Net.FX():FireAllClients("burst", { p = pos, th = theme, s = radius / 6, power = 1.4 })
		local ok, err = pcall(onBoom, pos)
		if not ok then warn("[GAS] telegraph: ", err) end
	end)
end

function Core.boom(pos, radius, theme, power, fx)
	Net.FX():FireAllClients("burst", { p = pos, th = theme, fx = fx, s = radius / 6, power = power or 1 })
end

function Core.clearAll()
	for i = #projectiles, 1, -1 do projectiles[i] = nil end
	for i = #zones, 1, -1 do
		Net.FX():FireAllClients("zoneEnd", { id = zones[i].id })
		zones[i] = nil
	end
	for i = #tethers, 1, -1 do tethers[i] = nil end
	for _, c in ipairs(Core.world():GetChildren()) do c:Destroy() end
end

function Core.counts()
	return #projectiles, #zones, #tethers
end

function Core.start()
	RunService.Heartbeat:Connect(function(dt)
		stepProjectiles(math.min(dt, 0.1))
	end)
	task.spawn(function()
		while true do
			task.wait(0.1)
			stepZones()
			stepTethers()
		end
	end)
end

return Core
