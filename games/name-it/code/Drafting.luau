--!strict
-- Name It · the technical drawing's layout, shared by server and clients.
-- Four views of the made thing on the sheet's drawing area (first-angle projection, like
-- ГОСТ 2.305): front view, view from the left to its right, view from above under it,
-- isometric view bottom-right. The server also traces the thing's inner edges (rays against
-- its physical shape) so the drawing shows more than outlines; clients draw them as lines.

local Drafting = {}

Drafting.AREA_SIZE = Vector2.new(712, 400) -- the sheet's DrawArea, pixels

-- Where each view sits in the drawing area (centre, room it may take), in DrawArea pixels.
Drafting.CELLS = {
	front = { center = Vector2.new(218, 128), size = Vector2.new(330, 166) },
	left = { center = Vector2.new(508, 128), size = Vector2.new(150, 166) },
	top = { center = Vector2.new(218, 326), size = Vector2.new(330, 112) },
	iso = { center = Vector2.new(566, 318), size = Vector2.new(240, 150) },
}

-- How each view turns the thing (in drawing space: x right, y up, z towards the viewer).
Drafting.VIEW_ROT = {
	front = CFrame.identity,
	left = CFrame.Angles(0, math.rad(90), 0), -- its left side turned to us
	top = CFrame.Angles(math.rad(90), 0, 0), -- its top turned to us, its front down
	iso = CFrame.Angles(math.rad(35.264), 0, 0) * CFrame.Angles(0, math.rad(45), 0),
}

export type Rect = { center: Vector2, half: Vector2 }

-- How the thing lies on the drawing: a long thing standing up (a sword) is laid down along x;
-- anything else stays upright as it was made, its wider side towards us, its own front (-Z)
-- facing the viewer when that side is the wider one. Returns the rotation into drawing space
-- and the box size in drawing space.
function Drafting.orient(size: Vector3): (CFrame, Vector3)
	local h: Vector3
	local v: Vector3
	if size.Y > math.max(size.X, size.Z) * 1.3 then
		h = Vector3.yAxis
		v = if size.X >= size.Z then Vector3.xAxis else Vector3.zAxis
	else
		v = Vector3.yAxis
		h = if size.X >= size.Z then -Vector3.xAxis else Vector3.zAxis
	end
	local rot = CFrame.fromMatrix(Vector3.zero, h, v):Inverse()
	local d = rot:VectorToWorldSpace(size)
	return rot, Vector3.new(math.abs(d.X), math.abs(d.Y), math.abs(d.Z))
end

-- Pixels per stud so that the three projections fit their cells (one scale for all of them).
function Drafting.viewScale(size: Vector3): number
	local cells = Drafting.CELLS
	local w, h, d = math.max(size.X, 0.05), math.max(size.Y, 0.05), math.max(size.Z, 0.05)
	return math.min(cells.front.size.X / w, cells.front.size.Y / h, cells.left.size.X / d, cells.top.size.Y / d)
end

-- Half size on screen (studs) of a box of `size` turned by `rot`.
local function projectedHalf(rot: CFrame, size: Vector3): Vector2
	local hx, hy, hz = size.X / 2, size.Y / 2, size.Z / 2
	local x, y, z = rot.XVector, rot.YVector, rot.ZVector
	return Vector2.new(
		math.abs(x.X) * hx + math.abs(y.X) * hy + math.abs(z.X) * hz,
		math.abs(x.Y) * hx + math.abs(y.Y) * hy + math.abs(z.Y) * hz
	)
end

-- Screen rectangles (DrawArea px, centre + half size) of the four views, and the iso view's own scale.
function Drafting.layout(size: Vector3, s: number): ({ [string]: Rect }, number)
	local cells = Drafting.CELLS
	local isoHalf = projectedHalf(Drafting.VIEW_ROT.iso, size)
	local isoScale = math.min(cells.iso.size.X / (2 * math.max(isoHalf.X, 0.01)), cells.iso.size.Y / (2 * math.max(isoHalf.Y, 0.01)))
	return {
		front = { center = cells.front.center, half = Vector2.new(size.X, size.Y) * s / 2 },
		left = { center = cells.left.center, half = Vector2.new(size.Z, size.Y) * s / 2 },
		top = { center = cells.top.center, half = Vector2.new(size.X, size.Z) * s / 2 },
		iso = { center = cells.iso.center, half = isoHalf * isoScale },
	}, isoScale
end

-- Everything a drawing needs about a model whose pivot is its bounding-box centre.
function Drafting.plan(model: Model): (CFrame, Vector3, number, { [string]: Rect }, number)
	local _, rawSize = model:GetBoundingBox()
	local rot, size = Drafting.orient(rawSize)
	local s = Drafting.viewScale(size)
	local rects, isoScale = Drafting.layout(size, s)
	return rot, size, s, rects, isoScale
end

-- Inner edges ----------------------------------------------------------------------------------

local STEP = 2 -- pixels between rays
local CREASE = math.cos(math.rad(40)) -- normals turning more than this make an edge
local NEIGHBOURS = { { 1, 0 }, { 1, 1 }, { 0, 1 }, { -1, 1 }, { -1, 0 }, { -1, -1 }, { 0, -1 }, { 1, -1 } }

-- Ramer–Douglas–Peucker on a list of Vector2.
local function simplify(points: { Vector2 }, eps: number): { Vector2 }
	if #points < 3 then
		return points
	end
	local keep = table.create(#points, false)
	keep[1], keep[#points] = true, true
	local stack = { { 1, #points } }
	while #stack > 0 do
		local seg = table.remove(stack) :: { number }
		local a, b = seg[1], seg[2]
		local pa, pb = points[a], points[b]
		local d = pb - pa
		local len = d.Magnitude
		local best, bestI = -1, -1
		for i = a + 1, b - 1 do
			local p = points[i] - pa
			local dist = if len < 1e-6 then p.Magnitude else math.abs(p.X * d.Y - p.Y * d.X) / len
			if dist > best then
				best, bestI = dist, i
			end
		end
		if best > eps then
			keep[bestI] = true
			table.insert(stack, { a, bestI })
			table.insert(stack, { bestI, b })
		end
	end
	local out = {}
	for i, p in ipairs(points) do
		if keep[i] then
			table.insert(out, p)
		end
	end
	return out
end

-- One view: rays straight down the view direction on a pixel grid over the view's rectangle;
-- an edge is where the depth jumps (one surface in front of another) or the surface turns
-- sharply. The outline itself is drawn by the client, so silhouette pixels are skipped.
-- Returns polylines as flat { x1, y1, x2, y2, … } in DrawArea pixels.
local function traceView(params: RaycastParams, origin: Vector3, rect: Rect, sv: number, reach: number, outline: boolean?, byPart: boolean?): { { number } }
	local half = rect.half + Vector2.new(4, 4)
	local x0, y0 = rect.center.X - half.X, rect.center.Y - half.Y
	local nx = math.floor(2 * half.X / STEP) + 1
	local ny = math.floor(2 * half.Y / STEP) + 1
	local depth: { [number]: number } = {}
	local normal: { [number]: Vector3 } = {}
	local partAt: { [number]: Instance } = {}
	local dirRay = Vector3.new(0, 0, -2 * reach)
	for j = 0, ny - 1 do
		for i = 0, nx - 1 do
			local px, py = x0 + i * STEP, y0 + j * STEP
			local o = origin + Vector3.new((px - rect.center.X) / sv, (rect.center.Y - py) / sv, reach)
			local hit = workspace:Raycast(o, dirRay, params)
			if hit then
				local k = j * nx + i
				depth[k] = o.Z - hit.Position.Z
				normal[k] = hit.Normal
				partAt[k] = hit.Instance
			end
		end
	end

	-- mark edge pixels (each neighbour pair looked at once: right and down)
	local pixel = STEP / sv -- studs per grid step
	local tolerance = pixel * 0.8 + 0.02
	local marked: { [number]: boolean } = {}
	local function compare(k: number, kk: number, dx: number, dy: number)
		local d1, d2 = depth[k], depth[kk]
		if not d1 or not d2 then
			if outline and (d1 or d2) then
				marked[if d1 then k else kk] = true -- silhouette, when asked for
			end
			return -- otherwise the client's outline covers it
		end
		if byPart and partAt[k] ~= partAt[kk] then
			marked[if d1 < d2 then k else kk] = true -- where one part meets another (an arm along the body)
			return
		end
		local n1, n2 = normal[k], normal[kk]
		-- depth change the surface itself would make over this step (d grows away from the viewer)
		local function predicted(n: Vector3): number?
			if math.abs(n.Z) < 0.2 then
				return nil -- grazing: no good guess
			end
			return (n.X * dx + n.Y * dy) / n.Z
		end
		local p1, p2 = predicted(n1), predicted(n2)
		local jump: boolean
		if p1 and p2 then
			jump = math.abs((d2 - d1) - (p1 + p2) / 2) > tolerance
		else
			jump = math.abs(d2 - d1) > pixel * 6 + 0.05
		end
		if jump then
			marked[if d1 < d2 then k else kk] = true
		elseif n1:Dot(n2) < CREASE then
			marked[k] = true
		end
	end
	for j = 0, ny - 1 do
		for i = 0, nx - 1 do
			local k = j * nx + i
			if depth[k] or outline then
				if i < nx - 1 then
					compare(k, k + 1, pixel, 0)
				end
				if j < ny - 1 then
					compare(k, k + nx, 0, -pixel)
				end
			end
		end
	end

	-- chain marked pixels into polylines
	local visited: { [number]: boolean } = {}
	local function free(k: number): { number }
		local i, j = k % nx, k // nx
		local list = {}
		for _, d in ipairs(NEIGHBOURS) do
			local ii, jj = i + d[1], j + d[2]
			if ii >= 0 and ii < nx and jj >= 0 and jj < ny then
				local kk = jj * nx + ii
				if marked[kk] and not visited[kk] then
					table.insert(list, kk)
				end
			end
		end
		return list
	end
	local function toPoint(k: number): Vector2
		return Vector2.new(x0 + (k % nx) * STEP, y0 + (k // nx) * STEP)
	end
	local lines: { { number } } = {}
	local function trace(start: number)
		visited[start] = true
		local points = { toPoint(start) }
		local cur = start
		local dir = Vector2.zero
		while true do
			local options = free(cur)
			if #options == 0 then
				break
			end
			local best, bestScore = options[1], -math.huge
			local cp = toPoint(cur)
			for _, o in ipairs(options) do
				local step = (toPoint(o) - cp).Unit
				local score = step:Dot(dir) - (if math.abs(step.X) + math.abs(step.Y) > 1.5 then 0.1 else 0)
				if score > bestScore then
					best, bestScore = o, score
				end
			end
			visited[best] = true
			dir = (toPoint(best) - cp).Unit
			cur = best
			table.insert(points, toPoint(best))
		end
		if #points < 4 then
			return -- specks: noise
		end
		local flat = {}
		for _, p in ipairs(simplify(points, STEP * 0.6)) do
			table.insert(flat, math.floor(p.X * 10 + 0.5) / 10)
			table.insert(flat, math.floor(p.Y * 10 + 0.5) / 10)
		end
		table.insert(lines, flat)
	end
	local keys = {}
	for k in pairs(marked) do
		table.insert(keys, k)
	end
	table.sort(keys)
	for _, k in ipairs(keys) do -- line ends first, so lines are traced end to end
		if not visited[k] and #free(k) <= 1 then
			trace(k)
		end
	end
	for _, k in ipairs(keys) do
		if not visited[k] then
			trace(k)
		end
	end
	return lines
end

-- Inner edges of `model` (pivot = bounding-box centre) for every view, in DrawArea pixels.
-- Uses the workspace for a moment (a hidden copy far above the world). Server side.
function Drafting.traceLines(model: Model): { [string]: { { number } } }
	local copy = model:Clone()
	copy:PivotTo(CFrame.identity)
	local boxCF = copy:GetBoundingBox()
	copy:PivotTo(CFrame.new(-boxCF.Position) * copy:GetPivot())
	copy.WorldPivot = CFrame.identity
	for _, d in ipairs(copy:GetDescendants()) do
		if d:IsA("BasePart") then
			d.Anchored = true
			d.CanCollide = false
			d.CanTouch = false
			d.CanQuery = true
			d.Transparency = 1
			d.CastShadow = false
		elseif d:IsA("Script") or d:IsA("LocalScript") or d:IsA("Sound") then
			d:Destroy()
		end
	end
	local rot, size, s, rects, isoScale = Drafting.plan(copy)
	local origin = Vector3.new(0, 6000, 0)
	local params = RaycastParams.new()
	params.FilterType = Enum.RaycastFilterType.Include
	params.FilterDescendantsInstances = { copy }
	local reach = size.Magnitude + 2
	copy.Parent = workspace
	local result: { [string]: { { number } } } = {}
	local ok, err = pcall(function()
		for _, name in ipairs({ "front", "left", "top", "iso" }) do
			copy:PivotTo(CFrame.new(origin) * Drafting.VIEW_ROT[name] * rot)
			local sv = s
			if name == "iso" and isoScale ~= s then
				copy:ScaleTo(copy:GetScale() * isoScale / s)
				sv = isoScale
			end
			result[name] = traceView(params, origin, rects[name], sv, reach * (sv / s))
		end
	end)
	copy:Destroy()
	if not ok then
		error(err)
	end
	return result
end

-- Front view only, for the lobby sheet: `model` stood up as it is (its own front, -Z of its pivot,
-- turned to the viewer), `scale` pixels per stud, its bounding-box centre at `center` (pixels).
-- Returns the edges as polylines (with the outline too when `outline`; with the seams between its
-- parts too when `byPart`) and the box size.
-- Uses the workspace for a moment (a hidden copy far above the world). Server side.
function Drafting.traceFront(model: Model, scale: number, center: Vector2, outline: boolean?, byPart: boolean?): ({ { number } }, Vector3)
	local copy = model:Clone()
	for _, d in ipairs(copy:GetDescendants()) do
		if d:IsA("BasePart") then
			d.Anchored = true
			d.CanCollide = false
			d.CanTouch = false
			d.CanQuery = d.Transparency < 0.95
			d.CastShadow = false
		elseif d:IsA("Script") or d:IsA("LocalScript") or d:IsA("Sound") then
			d:Destroy()
		end
	end
	copy:PivotTo(CFrame.Angles(0, math.pi, 0))
	local boxCF, size = copy:GetBoundingBox()
	local origin = Vector3.new(0, 6400, 0)
	copy:PivotTo(CFrame.new(origin - boxCF.Position) * copy:GetPivot())
	local params = RaycastParams.new()
	params.FilterType = Enum.RaycastFilterType.Include
	params.FilterDescendantsInstances = { copy }
	copy.Parent = workspace
	local ok, result = pcall(traceView, params, origin, { center = center, half = Vector2.new(size.X, size.Y) * scale / 2 }, scale, size.Magnitude + 2, outline, byPart)
	copy:Destroy()
	if not ok then
		error(result)
	end
	return result, size
end

return Drafting
