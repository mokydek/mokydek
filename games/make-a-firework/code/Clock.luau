--!strict
--[[
	Общий таймер фестиваля. Единственный источник правды о том, какая
	сейчас фаза.

	Живёт только на сервере. Клиент ничего не решает — он получает фазу
	и время до её конца, и досчитывает секунды у себя между посылками.
	Поэтому у всех игроков закат наступает одновременно, а не «примерно».

	Небо на ночь выбирается ЗАРАНЕЕ, ещё во время предыдущего дня. Прогноз
	показывает настоящее будущее, а не вероятность: игрок должен иметь
	возможность приберечь корпус под нужную ночь и не чувствовать обмана.
]]

local ReplicatedStorage = game:GetService("ReplicatedStorage")
local ServerScriptService = game:GetService("ServerScriptService")

local Festival = require(ReplicatedStorage.FireworkKit.Config.Festival)
local Net = require(ReplicatedStorage.FireworkKit.Net)
local Rng = require(ReplicatedStorage.FireworkKit.Build.Rng)
local Plaza = require(ServerScriptService.FireworkKitServer.Festival.Plaza)
local SkyPainter = require(ServerScriptService.FireworkKitServer.Festival.SkyPainter)

local Clock = {}

local phaseEvent = Net.event(Net.EVENT.Phase)

local phaseIndex = 1
local phaseEndsAt = 0
local cycleNumber = 0

local currentSky: Festival.Sky
local nextSky: Festival.Sky

local started = false

--=====================================================================
-- Состояние
--=====================================================================

function Clock.phase(): Festival.Phase
	return Festival.PHASES[phaseIndex]
end

function Clock.phaseId(): string
	return Clock.phase().id
end

function Clock.sky(): Festival.Sky
	return currentSky
end

function Clock.forecast(): Festival.Sky
	return nextSky
end

function Clock.remaining(): number
	return math.max(0, phaseEndsAt - os.clock())
end

-- Номер круга. По нему считается «уже стрелял этой ночью»: сравнить
-- номер проще и надёжнее, чем сбрасывать флаги по таймеру.
function Clock.cycle(): number
	return cycleNumber
end

-- Днём ракету менять можно, дальше — поздно. Это и делает выбор решением:
-- если бы корпус можно было переставить в последнюю секунду, прогноз
-- ничего бы не значил.
function Clock.canEditRocket(): boolean
	return Clock.phaseId() == "Day"
end

function Clock.canLaunch(): boolean
	return Clock.phaseId() == "Night"
end

--=====================================================================
-- Вещание
--=====================================================================

local function payload()
	local phase = Clock.phase()
	return {
		phaseId = phase.id,
		phaseTitle = phase.title,
		hint = phase.hint,
		duration = phase.seconds,
		remaining = Clock.remaining(),
		cycle = cycleNumber,

		skyId = currentSky.id,
		skyTitle = currentSky.title,
		skyMultiplier = currentSky.rareMultiplier,

		forecastId = nextSky.id,
		forecastTitle = nextSky.title,
		forecastShort = nextSky.forecast,
		forecastMultiplier = nextSky.rareMultiplier,

		-- Клиенту нужно, чтобы нарисовать световой столб и посчитать,
		-- далеко ли до площади.
		plazaCenter = Plaza.center(),
		plazaRadius = Festival.PLAZA.radius,
		plazaBonus = Festival.PLAZA.rareBonus,
	}
end

local function broadcast()
	phaseEvent:FireAllClients(payload())
end

-- Догоняющая посылка для того, кто только что зашёл.
function Clock.sendTo(player: Player)
	if not started then
		return
	end
	phaseEvent:FireClient(player, payload())
end

--=====================================================================
-- Ход времени
--=====================================================================

local function enterPhase(index: number)
	phaseIndex = index
	local phase = Clock.phase()
	phaseEndsAt = os.clock() + phase.seconds

	SkyPainter.applyPhase(phase.id, phase.clockTime, phase.seconds, currentSky.ambient, currentSky.horizon)

	print(("[Фестиваль] %s — %d сек. Небо: %s (x%.1f к редким). Прогноз: %s"):format(
		phase.title,
		phase.seconds,
		currentSky.title,
		currentSky.rareMultiplier,
		nextSky.title
	))

	broadcast()
end

local function advance()
	local nextIndex = phaseIndex + 1

	if nextIndex > #Festival.PHASES then
		-- Круг замкнулся: ночь отгорела, наступает новый день.
		-- Небо, которое было в прогнозе, становится небом этой ночи,
		-- и тут же выбирается новый прогноз.
		nextIndex = 1
		cycleNumber += 1
		currentSky = nextSky
		nextSky = Festival.rollSky(Rng.fromKey(("sky:%d"):format(cycleNumber + 1)))
	end

	enterPhase(nextIndex)
end

function Clock.start()
	if started then
		return
	end
	started = true

	Plaza.locate()
	SkyPainter.captureDaylight()

	cycleNumber = 1
	currentSky = Festival.rollSky(Rng.fromKey("sky:1"))
	nextSky = Festival.rollSky(Rng.fromKey("sky:2"))

	enterPhase(1)

	task.spawn(function()
		while true do
			task.wait(Festival.BROADCAST_INTERVAL)
			if Clock.remaining() <= 0 then
				advance()
			else
				broadcast()
			end
		end
	end)
end

return Clock
