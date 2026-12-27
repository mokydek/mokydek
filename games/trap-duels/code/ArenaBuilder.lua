-- Строит лобби и арену целиком из примитивных Part'ов.
-- ЛЕГО-стиль: Plastic, яркие BrickColor, поверхность Studs. Никаких мешей и текстур.

local ArenaBuilder = {}

local ReplicatedStorage = game:GetService("ReplicatedStorage")
local Config = require(ReplicatedStorage:WaitForChild("Shared"):WaitForChild("Config"))

local function makePart(props)
	local part = Instance.new("Part")
	part.Anchored = true
	part.Material = Enum.Material.Plastic
	part.TopSurface = Enum.SurfaceType.Studs
	part.BottomSurface = Enum.SurfaceType.Inlet
	for key, value in props do
		if key == "Color" then
			part.BrickColor = BrickColor.new(value)
		else
			part[key] = value
		end
	end
	return part
end

function ArenaBuilder.build()
	local arena = {}

	local root = Instance.new("Folder")
	root.Name = "Arena"
	root.Parent = workspace
	arena.model = root

	-- ЛОББИ ------------------------------------------------------------
	local lobby = makePart({
		Name = "LobbyFloor",
		Size = Vector3.new(80, 2, 36),
		CFrame = CFrame.new(0, -1, -56),
		Color = "Bright green",
	})
	lobby.Parent = root

	local spawnLocation = Instance.new("SpawnLocation")
	spawnLocation.Name = "LobbySpawn"
	spawnLocation.Size = Vector3.new(12, 1, 12)
	spawnLocation.CFrame = CFrame.new(0, 0.5, -56)
	spawnLocation.Anchored = true
	spawnLocation.Neutral = true
	spawnLocation.Duration = 0
	spawnLocation.BrickColor = BrickColor.new("Institutional white")
	spawnLocation.Material = Enum.Material.Plastic
	spawnLocation.TopSurface = Enum.SurfaceType.Studs
	spawnLocation.Parent = root

	-- ПОЛОСЫ -----------------------------------------------------------
	arena.tiles = {}
	arena.trapFolders = {}
	arena.finishParts = {}
	arena.pedestals = {}

	-- Полоса 1 — сине-голубая, полоса 2 — красно-оранжевая (как команды в Duels-играх)
	local laneColors = {
		{ "Bright blue", "Cyan" },
		{ "Bright red", "Bright orange" },
	}

	for laneIndex = 1, 2 do
		local laneFolder = Instance.new("Folder")
		laneFolder.Name = "Lane" .. laneIndex
		laneFolder.Parent = root

		local centerX = Config.LANE_X[laneIndex]
		local leftX = centerX - Config.LANE_WIDTH / 2

		-- Пол из отдельных плиток (нужно для люков и льда)
		arena.tiles[laneIndex] = {}
		for row = 1, Config.ROWS do
			arena.tiles[laneIndex][row] = {}
			for col = 1, Config.COLS do
				local colors = laneColors[laneIndex]
				local tile = makePart({
					Name = string.format("Tile_%d_%d", row, col),
					Size = Vector3.new(Config.CELL_SIZE, 1, Config.CELL_SIZE),
					CFrame = CFrame.new(
						leftX + (col - 0.5) * Config.CELL_SIZE,
						0,
						(row - 0.5) * Config.CELL_SIZE
					),
					Color = colors[(row + col) % 2 + 1],
				})
				tile.Parent = laneFolder
				arena.tiles[laneIndex][row][col] = tile
			end
		end

		-- Стартовая платформа
		local start = makePart({
			Name = "Start",
			Size = Vector3.new(Config.LANE_WIDTH + 2, 1, 10),
			CFrame = CFrame.new(centerX, 0, -5),
			Color = "Bright green",
		})
		start.Parent = laneFolder

		-- Финишная платформа
		local finish = makePart({
			Name = "Finish",
			Size = Vector3.new(Config.LANE_WIDTH + 2, 1, 10),
			CFrame = CFrame.new(centerX, 0, Config.LANE_LENGTH + 5),
			Color = "Lime green",
		})
		finish.Parent = laneFolder

		-- Невидимый датчик финиша
		local finishSensor = makePart({
			Name = "FinishSensor",
			Size = Vector3.new(Config.LANE_WIDTH + 2, 14, 1),
			CFrame = CFrame.new(centerX, 7, Config.LANE_LENGTH + 1),
			Transparency = 1,
			CanCollide = false,
		})
		finishSensor.Parent = laneFolder
		arena.finishParts[laneIndex] = finishSensor

		-- Жёлтые бортики, чтобы нельзя было сбежать с полосы
		for side = -1, 1, 2 do
			local wall = makePart({
				Name = "Wall",
				Size = Vector3.new(1, 5, Config.LANE_LENGTH + 22),
				CFrame = CFrame.new(
					centerX + side * (Config.LANE_WIDTH / 2 + 0.5),
					2.5,
					Config.LANE_LENGTH / 2
				),
				Color = "Bright yellow",
			})
			wall.Parent = laneFolder
		end

		-- Пьедестал: отсюда игрок смотрит на полосу, пока расставляет ловушки
		local pedestal = makePart({
			Name = "Pedestal",
			Size = Vector3.new(8, 1, 8),
			CFrame = CFrame.new(
				centerX + (laneIndex == 1 and -16 or 16),
				16,
				Config.LANE_LENGTH / 2
			),
			Color = "New Yeller",
		})
		pedestal.Parent = laneFolder

		-- Заборчик на пьедестале, чтобы не упасть
		for side = -1, 1, 2 do
			local rail = makePart({
				Name = "Rail",
				Size = Vector3.new(8, 2, 1),
				CFrame = pedestal.CFrame * CFrame.new(0, 1.5, side * 3.5),
				Color = "Really black",
			})
			rail.Parent = laneFolder
			local rail2 = makePart({
				Name = "Rail",
				Size = Vector3.new(1, 2, 8),
				CFrame = pedestal.CFrame * CFrame.new(side * 3.5, 1.5, 0),
				Color = "Really black",
			})
			rail2.Parent = laneFolder
		end
		arena.pedestals[laneIndex] = pedestal

		-- Сюда TrapService складывает заспавненные ловушки
		local trapFolder = Instance.new("Folder")
		trapFolder.Name = "Traps"
		trapFolder.Parent = laneFolder
		arena.trapFolders[laneIndex] = trapFolder
	end

	-- Плоскость смерти под ареной
	local killPlane = makePart({
		Name = "KillPlane",
		Size = Vector3.new(500, 2, 500),
		CFrame = CFrame.new(0, -30, 20),
		Transparency = 1,
		CanCollide = false,
	})
	killPlane.Parent = root
	arena.killPlane = killPlane

	-- ХЕЛПЕРЫ ----------------------------------------------------------

	-- Центр клетки (верх плитки)
	function arena.cellPosition(laneIndex, row, col)
		local centerX = Config.LANE_X[laneIndex]
		local leftX = centerX - Config.LANE_WIDTH / 2
		return Vector3.new(
			leftX + (col - 0.5) * Config.CELL_SIZE,
			0.5,
			(row - 0.5) * Config.CELL_SIZE
		)
	end

	-- Точка старта бегущего, лицом к финишу (+Z)
	function arena.startCFrame(laneIndex)
		local position = Vector3.new(Config.LANE_X[laneIndex], 4, -5)
		return CFrame.lookAt(position, position + Vector3.zAxis)
	end

	-- Точка на пьедестале расстановщика
	function arena.pedestalCFrame(laneIndex)
		return arena.pedestals[laneIndex].CFrame + Vector3.new(0, 4, 0)
	end

	return arena
end

return ArenaBuilder
