-- Валидация, спавн и поведение всех ловушек.
-- Скрытые ловушки невидимы на сервере; свои ловушки игрок видит
-- через клиентские "призраки" (PlacementController).

local TrapService = {}

local ReplicatedStorage = game:GetService("ReplicatedStorage")
local RunService = game:GetService("RunService")
local Players = game:GetService("Players")

local Shared = ReplicatedStorage:WaitForChild("Shared")
local Config = require(Shared:WaitForChild("Config"))
local TrapDefs = require(Shared:WaitForChild("TrapDefs"))

local arena = nil
local occupied = {} -- occupied[lane]["row_col"] = true
local runners = {} -- runners[lane] = Player
local connections = {} -- отключаются при reset
local updaters = {} -- Heartbeat-функции (пилы)
local modifiedTiles = {} -- плитки пола, которые нужно восстановить

-- Назначает MatchService: function(player, reason)
TrapService.onCaught = nil

local function cellKey(row, col)
	return row .. "_" .. col
end

-- Достаёт игрока из части, которую задело, и проверяет, что это бегущий этой полосы
local function getRunnerFromHit(laneIndex, hit)
	local character = hit and hit.Parent
	if not character then
		return nil
	end
	local player = Players:GetPlayerFromCharacter(character)
	if not player and character.Parent then
		player = Players:GetPlayerFromCharacter(character.Parent)
	end
	if player and player == runners[laneIndex] then
		return player
	end
	return nil
end

local function caught(player, reason)
	if TrapService.onCaught then
		TrapService.onCaught(player, reason)
	end
end

-- СПАВНЕРЫ ЛОВУШЕК ------------------------------------------------------

local spawners = {}

-- Пила: видимый красный диск, ездит поперёк полосы и крутится
function spawners.saw(laneIndex, row, col)
	local position = arena.cellPosition(laneIndex, row, col)

	local blade = Instance.new("Part")
	blade.Name = "Saw"
	blade.Shape = Enum.PartType.Cylinder
	blade.Size = Vector3.new(0.6, 7, 7)
	blade.BrickColor = BrickColor.new("Really red")
	blade.Material = Enum.Material.Plastic
	blade.Anchored = true
	blade.CanCollide = false
	blade.Parent = arena.trapFolders[laneIndex]

	local centerX = Config.LANE_X[laneIndex]
	local amplitude = Config.LANE_WIDTH / 2 - 2
	local time = 0
	local angle = 0

	table.insert(updaters, function(deltaTime)
		if not blade.Parent then
			return
		end
		time += deltaTime
		angle += deltaTime * 8
		local x = centerX + math.sin(time * 1.5) * amplitude
		blade.CFrame = CFrame.new(x, position.Y + 3, position.Z) * CFrame.Angles(angle, 0, 0)

		local runner = runners[laneIndex]
		local character = runner and runner.Character
		local rootPart = character and character:FindFirstChild("HumanoidRootPart")
		if rootPart and (rootPart.Position - blade.Position).Magnitude < 4.2 then
			caught(runner, "Пила")
		end
	end)
end

-- Люк: существующая плитка пола проваливается под бегущим
function spawners.trapdoor(laneIndex, row, col)
	local tile = arena.tiles[laneIndex][row][col]
	table.insert(modifiedTiles, {
		tile = tile,
		color = tile.BrickColor,
		cframe = tile.CFrame,
	})

	local triggered = false
	local connection = tile.Touched:Connect(function(hit)
		if triggered then
			return
		end
		local runner = getRunnerFromHit(laneIndex, hit)
		if not runner then
			return
		end
		triggered = true
		tile.CanCollide = false
		tile.Transparency = 0.7
		tile.BrickColor = BrickColor.new("Really black")
		-- дальше бегущий падает на KillPlane, и MatchService возвращает его на старт
	end)
	table.insert(connections, connection)
end

-- Батут: невидимая площадка, швыряет бегущего назад и вверх
function spawners.bounce(laneIndex, row, col)
	local position = arena.cellPosition(laneIndex, row, col)

	local pad = Instance.new("Part")
	pad.Name = "BouncePad"
	pad.Size = Vector3.new(Config.CELL_SIZE, 0.4, Config.CELL_SIZE)
	pad.CFrame = CFrame.new(position + Vector3.new(0, 0.2, 0))
	pad.BrickColor = BrickColor.new("Lime green")
	pad.Material = Enum.Material.Plastic
	pad.Transparency = 1
	pad.CanCollide = false
	pad.Anchored = true
	pad.Parent = arena.trapFolders[laneIndex]

	local readyAt = 0
	local connection = pad.Touched:Connect(function(hit)
		if os.clock() < readyAt then
			return
		end
		local runner = getRunnerFromHit(laneIndex, hit)
		if not runner then
			return
		end
		local rootPart = runner.Character and runner.Character:FindFirstChild("HumanoidRootPart")
		if not rootPart then
			return
		end
		readyAt = os.clock() + 1.5
		pad.Transparency = 0.2
		rootPart.AssemblyLinearVelocity = Vector3.new(0, 70, -70)
		task.delay(1.5, function()
			if pad.Parent then
				pad.Transparency = 1
			end
		end)
	end)
	table.insert(connections, connection)
end

-- Шипы: выскакивают из пола, урон + замедление
function spawners.spikes(laneIndex, row, col)
	local position = arena.cellPosition(laneIndex, row, col)

	local trigger = Instance.new("Part")
	trigger.Name = "SpikeTrigger"
	trigger.Size = Vector3.new(Config.CELL_SIZE, 0.4, Config.CELL_SIZE)
	trigger.CFrame = CFrame.new(position + Vector3.new(0, 0.2, 0))
	trigger.Transparency = 1
	trigger.CanCollide = false
	trigger.Anchored = true
	trigger.Parent = arena.trapFolders[laneIndex]

	local readyAt = 0
	local connection = trigger.Touched:Connect(function(hit)
		if os.clock() < readyAt then
			return
		end
		local runner = getRunnerFromHit(laneIndex, hit)
		if not runner then
			return
		end
		readyAt = os.clock() + 3

		-- Визуал: три серых шипа на секунду
		for i = -1, 1 do
			local spike = Instance.new("Part")
			spike.Name = "Spike"
			spike.Size = Vector3.new(0.8, 2.4, 0.8)
			spike.BrickColor = BrickColor.new("Dark stone grey")
			spike.Material = Enum.Material.Plastic
			spike.Anchored = true
			spike.CanCollide = false
			spike.CFrame = CFrame.new(position + Vector3.new(i * 1.2, 1.2, 0))
			spike.Parent = arena.trapFolders[laneIndex]
			task.delay(1, function()
				spike:Destroy()
			end)
		end

		local humanoid = runner.Character and runner.Character:FindFirstChildOfClass("Humanoid")
		if humanoid then
			humanoid:TakeDamage(35)
			humanoid.WalkSpeed = 6
			task.delay(2.5, function()
				if humanoid.Parent and humanoid.Health > 0 and humanoid.WalkSpeed == 6 then
					humanoid.WalkSpeed = Config.RUN_SPEED
				end
			end)
		end
	end)
	table.insert(connections, connection)
end

-- Лёд: видимая скользкая плитка (виден и как обманка-фейк)
function spawners.ice(laneIndex, row, col)
	local tile = arena.tiles[laneIndex][row][col]
	table.insert(modifiedTiles, {
		tile = tile,
		color = tile.BrickColor,
		cframe = tile.CFrame,
	})
	tile.BrickColor = BrickColor.new("Pastel Blue")
	tile.CustomPhysicalProperties = PhysicalProperties.new(0.7, 0.01, 0, 100, 1)
end

-- ПУБЛИЧНОЕ API ---------------------------------------------------------

function TrapService.init(arenaRef)
	arena = arenaRef
	RunService.Heartbeat:Connect(function(deltaTime)
		for _, update in updaters do
			update(deltaTime)
		end
	end)
	TrapService.reset()
end

function TrapService.setRunner(laneIndex, player)
	runners[laneIndex] = player
end

function TrapService.canPlace(laneIndex, row, col)
	if row ~= math.floor(row) or col ~= math.floor(col) then
		return false
	end
	if row <= Config.SAFE_ROWS or row > Config.ROWS - Config.SAFE_ROWS then
		return false
	end
	if col < 1 or col > Config.COLS then
		return false
	end
	if occupied[laneIndex][cellKey(row, col)] then
		return false
	end
	return true
end

function TrapService.place(laneIndex, row, col, trapId)
	local def = TrapDefs.Defs[trapId]
	if not def then
		return false
	end
	if not TrapService.canPlace(laneIndex, row, col) then
		return false
	end
	occupied[laneIndex][cellKey(row, col)] = true
	spawners[trapId](laneIndex, row, col)
	return true
end

function TrapService.reset()
	for _, connection in connections do
		connection:Disconnect()
	end
	table.clear(connections)
	table.clear(updaters)

	for _, tileInfo in modifiedTiles do
		local tile = tileInfo.tile
		tile.Anchored = true
		tile.CanCollide = true
		tile.Transparency = 0
		tile.BrickColor = tileInfo.color
		tile.CustomPhysicalProperties = nil
		tile.CFrame = tileInfo.cframe
	end
	table.clear(modifiedTiles)

	for laneIndex = 1, 2 do
		occupied[laneIndex] = {}
		runners[laneIndex] = nil
		if arena then
			arena.trapFolders[laneIndex]:ClearAllChildren()
		end
	end
end

return TrapService
