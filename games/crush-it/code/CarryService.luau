--!strict
-- Crush It :: carrying junk as a stack above the player's head.
--
-- The stack is the whole visual hook of the game: a tiny character walking under
-- a 50-stud tower of scrap is what makes a clip worth posting, so capacity
-- upgrades are deliberately the most visible progression in the game.

local Workspace = game:GetService("Workspace")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local Shared = ReplicatedStorage:WaitForChild("CrushIt")
local Config = require(Shared:WaitForChild("Config"))
local ItemBuilder = require(Shared:WaitForChild("ItemBuilder"))
local Remotes = Shared:WaitForChild("Remotes")
local PickupFeedback = Remotes:WaitForChild("PickupFeedback") :: RemoteEvent
local PickupAnim = Remotes:WaitForChild("PickupAnim") :: RemoteEvent

local Economy = require(script.Parent:WaitForChild("Economy"))

local CarryService = {}

local BASE_OFFSET = 4.0   -- studs above HumanoidRootPart where the stack starts
local rng = Random.new(4242)

local function carriedFolder(): Folder
	return Workspace.CrushIt:WaitForChild("Carried") :: Folder
end

-- Where item #index sits in the tower.
local function stackCFrame(index: number): CFrame
	local y = BASE_OFFSET + (index - 0.5) * Config.STACK_HEIGHT
	-- a little wobble so the tower reads as junk, not a neat pillar
	local jitterX = rng:NextNumber(-0.35, 0.35)
	local jitterZ = rng:NextNumber(-0.35, 0.35)
	local yaw = rng:NextNumber(-0.5, 0.5)
	local tilt = rng:NextNumber(-0.09, 0.09)
	return CFrame.new(jitterX, y, jitterZ) * CFrame.Angles(tilt, yaw, tilt)
end

-- Attach a freshly built model to the character as stack entry #index.
local function attach(model: Model, hrp: BasePart, index: number)
	ItemBuilder.scaleToHeight(model, Config.STACK_HEIGHT * 0.92)

	local root = model.PrimaryPart
	if not root then return end

	-- rigidify: everything welded to the model root...
	for _, d in ipairs(model:GetDescendants()) do
		if d:IsA("BasePart") then
			d.CanCollide = false
			d.CanQuery = false
			d.CanTouch = false
			d.Massless = true
			if d ~= root then
				local wc = Instance.new("WeldConstraint")
				wc.Part0 = root
				wc.Part1 = d
				wc.Parent = root
			end
			d.Anchored = false
		end
	end

	-- ...and the model root welded to the character with a fixed offset
	local offset = stackCFrame(index)
	root.CFrame = hrp.CFrame * offset
	local weld = Instance.new("Weld")
	weld.Name = "StackWeld"
	weld.Part0 = hrp
	weld.Part1 = root
	weld.C0 = offset
	weld.Parent = root

	model.Parent = carriedFolder()
end

-- ---------------------------------------------------------------- public API

-- Returns: success, reason
function CarryService.tryPickup(player: Player, itemId: string, rarityId: string?): (boolean, string)
	local state = Economy.get(player)
	if not state then return false, "no state" end
	if state.busy then return false, "busy" end

	local def = Config.ItemsById[itemId]
	if not def then return false, "unknown item" end
	local rarity = Config.RaritiesById[rarityId or "Normal"] or Config.Rarities[1]

	-- gate heavy junk at pickup, not at the press: carrying ten things you then
	-- cannot crush is the most annoying possible way to learn about the gate
	local tier = Economy.pressTier(player)
	if def.tier > tier then
		local need = Config.Upgrades.Press.levels[def.tier]
		return false, "NEEDS " .. (need and need.name or ("TIER " .. def.tier))
	end

	local capacity = Economy.capacity(player)
	if #state.carry >= capacity then
		return false, "HANDS FULL"
	end

	local char = player.Character
	local hrp = char and char:FindFirstChild("HumanoidRootPart")
	if not hrp or not hrp:IsA("BasePart") then return false, "no character" end

	local model = ItemBuilder.build(itemId)
	if not model then return false, "build failed" end

	-- the rarity travels with the item: it has to look the same on your head,
	-- in the press, and on the ground if a dog knocks it out of your hands
	ItemBuilder.applyRarity(model, rarity)

	local index = #state.carry + 1
	attach(model, hrp, index)
	table.insert(state.carry, {id = itemId, rarity = rarity.id, model = model})

	Economy.push(player)
	PickupFeedback:FireClient(player, itemId, math.floor(def.value * rarity.mult), index, capacity, rarity.id)
	-- every client animates this character's arm; no uploaded animation assets
	PickupAnim:FireAllClients(player, "grab")
	return true, "ok"
end

-- Take the top `n` items off the stack and return them. Used by the guards:
-- what comes back gets scattered on the ground for everyone else to fight over.
function CarryService.removeSome(player: Player, n: number)
	local state = Economy.get(player)
	if not state then return {} end

	local taken = {}
	local count = math.min(n, #state.carry)
	for _ = 1, count do
		local entry = table.remove(state.carry)
		if entry then
			table.insert(taken, {id = entry.id, rarity = entry.rarity or "Normal"})
			if entry.model and entry.model.Parent then
				entry.model:Destroy()
			end
		end
	end

	if #taken > 0 then
		PickupAnim:FireAllClients(player, "stumble")
		Economy.push(player)
	end
	return taken
end

-- Remove every carried model and hand back {id, rarity} entries.
function CarryService.takeAll(player: Player)
	local state = Economy.get(player)
	if not state then return {} end

	local out = {}
	for _, entry in ipairs(state.carry) do
		table.insert(out, {id = entry.id, rarity = entry.rarity or "Normal"})
		if entry.model and entry.model.Parent then
			entry.model:Destroy()
		end
	end
	table.clear(state.carry)
	Economy.push(player)
	return out
end

-- Peek without consuming (used by the press to preview payout).
function CarryService.peek(player: Player)
	local state = Economy.get(player)
	if not state then return {} end
	local out = {}
	for _, entry in ipairs(state.carry) do
		table.insert(out, {id = entry.id, rarity = entry.rarity or "Normal"})
	end
	return out
end

function CarryService.count(player: Player): number
	local state = Economy.get(player)
	return state and #state.carry or 0
end

function CarryService.clear(player: Player)
	local state = Economy.get(player)
	if not state then return end
	for _, entry in ipairs(state.carry) do
		if entry.model and entry.model.Parent then
			entry.model:Destroy()
		end
	end
	table.clear(state.carry)
	Economy.push(player)
end

-- Re-weld the whole tower onto a new character (after a respawn the old welds
-- point at a destroyed HumanoidRootPart).
function CarryService.onCharacterAdded(player: Player)
	CarryService.clear(player)
end

return CarryService
