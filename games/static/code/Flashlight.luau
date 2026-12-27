--!nonstrict
-- Flashlight — the only light Roks actually controls.
--
-- The spot rides a part pinned to the camera, so it inherits the walk bob and
-- every shake CameraFx applies. A beam bolted to the character instead floats
-- independently of the head and immediately reads as fake.
--
-- It deliberately does NOT go out during a station blackout. When the lamps die
-- this is all you have, which is the whole reason it exists — and a horror game
-- that takes away the last light just makes the player stand still.

local Players = game:GetService("Players")
local RunService = game:GetService("RunService")
local ContextActionService = game:GetService("ContextActionService")

local CameraFx = require(script.Parent:WaitForChild("CameraFx"))

local player = Players.LocalPlayer

local F = {}

local T = {
	Angle       = 56,
	Range       = 64,
	Brightness  = 2.8,
	Color       = Color3.fromRGB(255, 246, 224),
	HaloAngle   = 104,
	HaloBright  = 0.55,
	SpillRange  = 12,
	SpillBright = 0.45,
	-- Pushed forward past the character. A spot sitting inside the head is
	-- occluded by the player's own torso and throws their shadow down the
	-- corridor ahead of them, which is exactly what you do not want.
	Offset      = Vector3.new(0.4, -0.35, -2.4),
}
F.Tune = T

local rig, spot, halo, spill
local on, enabled = true, true
local flicker, level, nextChange = 0, 1, 0
local bound = false

local BOUND = "StaticFlashlight"

-- Uses the camera as it was BEFORE CameraFx bobbed it, so the beam holds its
-- aim while the view walks. A torch in the hand does not swing with the head,
-- and a beam that does is the fastest way to make a corridor unreadable.
local function sync()
	local cam = workspace.CurrentCamera
	if not rig or not cam then return end
	local base = CameraFx.baseCFrame or cam.CFrame
	rig.CFrame = base * CFrame.new(T.Offset)
end

local function tick()
	if not spot then return end

	local now = os.clock()
	if now >= nextChange then
		-- yours is more reliable than the station's, but not immune
		if flicker > 0.02 and math.random() < flicker * 0.10 then
			level = math.random(18, 55) / 100
			nextChange = now + math.random(3, 12) / 100
		else
			level = 1 - math.random() * 0.05 * flicker
			nextChange = now + math.random(15, 70) / 100
		end
	end

	local k = (on and enabled) and level or 0
	spot.Brightness = T.Brightness * k
	halo.Brightness = T.HaloBright * k
	spill.Brightness = T.SpillBright * k
end

-- In first person the body is invisible to you but still opaque to light, so
-- without this the flashlight is blocked by a torso you cannot see.
local function unshadow(char)
	for _, d in ipairs(char:GetDescendants()) do
		if d:IsA("BasePart") then d.CastShadow = false end
	end
	char.DescendantAdded:Connect(function(d)
		if d:IsA("BasePart") then d.CastShadow = false end
	end)
end

function F.init()
	rig = Instance.new("Part")
	rig.Name = "StaticFlashlight"
	rig.Size = Vector3.new(0.2, 0.2, 0.2)
	rig.Anchored = true
	rig.CanCollide = false
	rig.CanQuery = false
	rig.CanTouch = false
	rig.Transparency = 1
	rig.CastShadow = false
	rig.Parent = workspace.CurrentCamera   -- client-only, never replicated

	spot = Instance.new("SpotLight")
	spot.Name = "Beam"
	spot.Face = Enum.NormalId.Front        -- -Z, which is the camera's look
	spot.Angle = T.Angle
	spot.Range = T.Range
	spot.Brightness = T.Brightness
	spot.Color = T.Color
	spot.Shadows = true                    -- the point of the whole thing
	spot.Parent = rig

	-- A second, much wider and dimmer cone around the first. A single spot has
	-- a hard circular edge that reads as a cutout; the halo softens it into
	-- something that looks like a beam in air.
	halo = Instance.new("SpotLight")
	halo.Name = "Halo"
	halo.Face = Enum.NormalId.Front
	halo.Angle = T.HaloAngle
	halo.Range = T.Range * 0.55
	halo.Brightness = T.HaloBright
	halo.Color = T.Color
	halo.Shadows = false
	halo.Parent = rig

	-- a little near-field so your own feet are not in absolute black
	spill = Instance.new("PointLight")
	spill.Name = "Spill"
	spill.Range = T.SpillRange
	spill.Brightness = T.SpillBright
	spill.Color = T.Color
	spill.Shadows = false
	spill.Parent = rig

	ContextActionService:BindAction("StaticFlashlightToggle", function(_, state)
		if state == Enum.UserInputState.Begin then F.toggle() end
		return Enum.ContextActionResult.Pass
	end, false, Enum.KeyCode.F)

	if not bound then
		bound = true
		-- One writer for the position, on the render step just after CameraFx,
		-- so it always sees a fresh baseCFrame. Heartbeat only drives flicker.
		pcall(function() RunService:UnbindFromRenderStep(BOUND) end)
		RunService:BindToRenderStep(BOUND, Enum.RenderPriority.Camera.Value + 11, sync)
		RunService.Heartbeat:Connect(tick)
	end

	if player.Character then unshadow(player.Character) end

	-- the camera is rebuilt on respawn, so the rig has to follow it
	player.CharacterAdded:Connect(function(char)
		task.wait(0.5)
		if rig and workspace.CurrentCamera then
			rig.Parent = workspace.CurrentCamera
		end
		unshadow(char)
	end)
end

function F.toggle()
	on = not on
	return on
end

function F.setOn(v: boolean) on = v end
function F.isOn(): boolean return on end
function F.setEnabled(v: boolean) enabled = v end
function F.setFlicker(v: number) flicker = math.clamp(v or 0, 0, 1) end

return F
