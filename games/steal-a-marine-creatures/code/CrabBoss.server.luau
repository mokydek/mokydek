-- Стражи логовищ. У каждой локации свой босс: стоит у постаментов,
-- пока никто не трогает руны. Сбили руну -- встаёт на дыбы (фора вору),
-- потом бежит. Догнал -- отталкивает, руна возвращается, страж идёт назад.

local Players = game:GetService("Players")
local Run = game:GetService("RunService")
local SS = game:GetService("ServerStorage")
local RS = game:GetService("ReplicatedStorage")
local Knockback = RS:WaitForChild("ShopRemotes"):WaitForChild("Knockback")
local Notice = RS:WaitForChild("ShopRemotes"):WaitForChild("RuneNotice")

local Config = require(RS:WaitForChild("RuneConfig"))
local PoolCfg = require(game:GetService("ReplicatedStorage"):WaitForChild("PoolConfig"))

local Events = SS:WaitForChild("GameEvents")
local ChaseStart  = Events:WaitForChild("ChaseStart")
local ChaseStop   = Events:WaitForChild("ChaseStop")
local ThiefCaught = Events:WaitForChild("ThiefCaught")

local SPEED_HOME  = 26
local SPEED_BASE  = 22
local WINDUP      = PoolCfg.ChaseWindup or 0.5
local ACCEL       = 1.8
local CATCH_DIST  = PoolCfg.ChaseCatch or 10
local GIVE_UP     = 320
local KNOCKBACK   = 95
local TURN        = 6
local MAX_CLIMB   = 50
local DOWN_LIMIT  = 14
local UP_LIMIT    = 70
local CHASE_UP    = 520       -- в погоне страж поднимается за вором до самой поверхности
local BOSS_LEN    = 34        -- к какой длине приводим клонированных боссов
local SWIMMERS    = { [3] = true }  -- кто плывёт (наклон носа и крен); остальные ходят по дну
local PITCH_MAX   = math.rad(30)  -- как круто страж задирает нос, когда плывёт вверх
local PITCH_SMOOTH= 5             -- плавность наклона носа

local RAGE = Color3.fromRGB(255, 46, 32)

local BOSS_ID = {
    [1] = "GuardianCrab", [2] = "GiantLobster", [3] = "GiantMoray",
    [4] = "SharkGuardian", [5] = "CrystalCrab",
}

--------------------------------------------------------------- утилиты ---
local function parts(m)
    local list = {}
    for _, p in ipairs(m:GetDescendants()) do
        if p:IsA("BasePart") then table.insert(list, p) end
    end
    return list
end

local function bbox(list)
    local lo, hi
    for _, p in ipairs(list) do
        local h = p.Size * 0.5
        local a, b = p.Position - h, p.Position + h
        lo = lo and Vector3.new(math.min(lo.X,a.X), math.min(lo.Y,a.Y), math.min(lo.Z,a.Z)) or a
        hi = hi and Vector3.new(math.max(hi.X,b.X), math.max(hi.Y,b.Y), math.max(hi.Z,b.Z)) or b
    end
    return lo, hi
end

local function scaleAbout(list, origin, k)
    for _, p in ipairs(list) do
        local cf = p.CFrame
        p.Size = p.Size * k
        p.CFrame = CFrame.new(origin + (cf.Position - origin) * k) * (cf - cf.Position)
    end
end

-- ищем уже стоящего в мире босса (модель могли переименовать)
local function findInWorld(id)
    local key = id:lower()
    for _, d in ipairs(workspace:GetDescendants()) do
        if d:IsA("Model") and d.Name:lower():find(key, 1, true)
           and not d:IsDescendantOf(workspace.Creatures) then
            return d
        end
    end
    -- у первой локации босс живёт прямо в галерее существ, там он и стоит по месту
    local gallery = workspace:FindFirstChild("Creatures")
    if gallery then
        for _, f in ipairs(gallery:GetChildren()) do
            for _, d in ipairs(f:GetChildren()) do
                if d:IsA("Model") and d.Name:lower():find(key, 1, true) then return d, true end
            end
        end
    end
    return nil
end

--------------------------------------------------------------- логова ---
-- куда у модели морда: считаем по партам с именем Eye относительно центра тела,
-- и разворачиваем модель так, чтобы она плыла головой вперёд, а не боком
local function faceOffset(model)
    local inv = model:GetPivot():Inverse()
    local bx, bz, n = 0, 0, 0
    local ex, ez, en = 0, 0, 0
    for _, d in ipairs(model:GetDescendants()) do
        if d:IsA("BasePart") then
            local lp = inv * d.CFrame
            bx += lp.X; bz += lp.Z; n += 1
            if d.Name == "Eye" then ex += lp.X; ez += lp.Z; en += 1 end
        end
    end
    if n == 0 or en == 0 then return 0 end
    local hx, hz = ex / en - bx / n, ez / en - bz / n
    local len = math.sqrt(hx * hx + hz * hz)
    if len < 0.5 then return 0 end
    local th = math.atan2(hz / len, hx / len) + math.pi * 0.5
    local q = math.pi * 0.5 * math.floor(th / (math.pi * 0.5) + 0.5)
    if math.abs(th - q) < math.rad(32) then th = q end
    return th
end

local function lairs()
    local list = {}
    for _, d in ipairs(workspace:GetDescendants()) do
        if d.Name == "RuneAltars" and (d:IsA("Folder") or d:IsA("Model")) then
            local level = tonumber(d:GetAttribute("Level"))
                or tonumber(tostring(d.Parent and d.Parent.Name or ""):match("%d+")) or 1
            local pts = {}
            for _, a in ipairs(d:GetChildren()) do
                if a:IsA("Model") or a:IsA("Folder") then
                    local lo, hi = bbox(parts(a))
                    if lo then table.insert(pts, (lo + hi) * 0.5) end
                end
            end
            if #pts > 0 then
                local sum = Vector3.zero
                for _, p in ipairs(pts) do sum += p end
                list[level] = { folder = d, centre = sum / #pts }
            end
        end
    end
    return list
end

local function waitForLairs()
    for _ = 1, 200 do
        local l = lairs()
        if next(l) then return l end
        task.wait(0.1)
    end
    return {}
end

local found = waitForLairs()

--------------------------------------------------------------- стражи ---
local guards = {}

local rp = RaycastParams.new()
rp.IgnoreWater = true
rp.FilterType = Enum.RaycastFilterType.Exclude


local function rebuildFilter()
    local list = {}
    for _, g in pairs(guards) do table.insert(list, g.model) end
    for _, n in ipairs({ "Creatures", "Pets", "UnderwaterFX", "Reef", "Ambience", "FishTank" }) do
        local f = workspace:FindFirstChild(n)
        if f then table.insert(list, f) end
    end
    for _, d in ipairs(workspace:GetDescendants()) do
        if d.Name == "RuneAltars" then table.insert(list, d) end
    end
    for _, p in ipairs(Players:GetPlayers()) do
        if p.Character then table.insert(list, p.Character) end
    end
    rp.FilterDescendantsInstances = list

end

local function groundY(x, z, near, maxUp)
    -- ищем пол не выше, чем на maxUp над ногами: иначе страж запрыгивает
    -- на пандусы и площадки, которые проходят у него над головой
    local hit = workspace:Raycast(Vector3.new(x, near + (maxUp or 30), z), Vector3.new(0, -220, 0), rp)
    return hit and hit.Position.Y or nil
end

local function makeGuard(level, lair)
    local id = BOSS_ID[level]
    if not id then return end
    local model, inGallery = findInWorld(id)
    if not model then return end

    if inGallery then
        if level == 1 then
            -- первая локация: краб уже стоит на своём месте, не трогаем
        else
            local clone = model:Clone()
            clone.Name = id .. "_Guard"
            local list = parts(clone)
            local lo, hi = bbox(list)
            local size = hi - lo
            local maxDim = math.max(size.X, size.Y, size.Z, 0.001)
            scaleAbout(list, (lo + hi) * 0.5, BOSS_LEN / maxDim)
            lo, hi = bbox(list)
            local centre = (lo + hi) * 0.5
            local drop = Vector3.new(lair.centre.X - centre.X,
                lair.centre.Y - lo.Y + 1.0, lair.centre.Z + 15 - centre.Z)
            for _, p in ipairs(list) do
                p.CFrame = p.CFrame + drop
                p.Anchored = true
                p.CanCollide = false
                p.CastShadow = false
                p.Massless = true
            end
            clone.PrimaryPart = nil
            -- WorldPivot клона остаётся от оригинала: без этого GetPivot врёт
            -- и страж «возвращается» в галерею существ
            local nlo, nhi = bbox(list)
            clone.WorldPivot = CFrame.new((nlo + nhi) * 0.5)
            clone.Parent = workspace
            model = clone
        end
    end

    local home = model:GetPivot()
    local eyes = {}
    for _, p in ipairs(model:GetDescendants()) do
        if p:IsA("BasePart") and p.Name == "Eye" then
            table.insert(eyes, { part = p, calm = p.Color })
        elseif p:IsA("PointLight") then
            table.insert(eyes, { light = p, calm = p.Color })
        end
    end

    -- У слитых боссов направление морды уже запечено в модель: после слияния
    -- центр масс деталей другой, и счёт по глазам дал бы другой угол
    local gFace = tonumber(model:GetAttribute("FaceOffset")) or faceOffset(model)
    local gHeadLocal = CFrame.Angles(0, -gFace, 0):VectorToWorldSpace(Vector3.new(0, 0, -1))
    local gHeadWorld = home:VectorToWorldSpace(gHeadLocal)
    local gYaw = math.atan2(gHeadWorld.X, gHeadWorld.Z)

    -- ОДНА деталь вместо тысяч.
    --
    -- Раньше в погоне сервер каждый кадр двигал ВСЮ модель: у акульего стража
    -- это 9000 деталей, и каждая уезжала к клиенту отдельным пакетом. Сеть
    -- захлёбывалась, до игрока доходил каждый третий-четвёртый кадр -- босс
    -- ехал рывками, как картинка. Теперь сервер двигает только этот невидимый
    -- кубик (он же -- позиция босса для всей логики), а тело расставляет и
    -- анимирует клиент по нему. Трафик падает в тысячи раз.
    local root = model:FindFirstChild("MotionRoot")
    if not root then
        root = Instance.new("Part")
        root.Name = "MotionRoot"
        root.Size = Vector3.new(1, 1, 1)
    end
    root.Transparency = 1
    root.Anchored = true
    root.CanCollide = false
    root.CanQuery = false
    root.CanTouch = false
    root.CastShadow = false
    root.Massless = true
    root.Locked = true
    root.CFrame = home
    root.Parent = model
    -- клиенту: где тело лежит в покое, чтобы он считал смещения от этой точки
    model:SetAttribute("RestPivot", home)
    model:SetAttribute("GuardState", "idle")
    model:SetAttribute("MoveSpeed", 0)
    -- куда у модели морда в её собственных координатах: клиенту нужно,
    -- чтобы волна шла от головы к хвосту, а лапы шагали вперёд
    model:SetAttribute("FaceOffset", gFace)

    -- ГДЕ У СТРАЖА ЗУБЫ.
    -- Хватка считалась от ЦЕНТРА модели. У краба это почти одно и то же, а у
    -- мурены центр -- середина туловища: она проходила сквозь игрока целиком,
    -- и убийства не было.
    --
    -- Вынос вперёд тоже не годится: мурена свёрнута кольцом, её коробка
    -- 150x36x149, а голова лежит в 115 студах от центра и вовсе не по курсу.
    -- Поэтому запоминаем не расстояние, а САМУ ТОЧКУ головы в собственных
    -- координатах модели. Тело может быть какой угодно формы -- точка едет
    -- вместе с ним и всегда там, где пасть.
    --
    -- Голову находим по деталям Eye: они есть у всех стражей и лежат ровно
    -- на морде, где бы ни изогнулось туловище.
    local gMouth, gBite = Vector3.zero, 6
    do
        local sum, cnt = Vector3.zero, 0
        for _, p in ipairs(model:GetDescendants()) do
            if p:IsA("BasePart") and p.Name == "Eye" then
                sum += p.Position; cnt += 1
            end
        end
        if cnt > 0 then
            local eyeC = sum / cnt
            -- разброс глаз -- ширина головы, от неё и радиус укуса
            local spread = 0
            for _, p in ipairs(model:GetDescendants()) do
                if p:IsA("BasePart") and p.Name == "Eye" then
                    spread = math.max(spread, (p.Position - eyeC).Magnitude)
                end
            end
            -- морда: смещаем точку чуть вперёд от глаз, по направлению морды.
            --
            -- Берём ТОЛЬКО детали головы -- те, чей центр лежит внутри полутора
            -- разбросов глаз. Раньше радиус был втрое шире и в него попадали
            -- куски туловища; вдобавок запас считался как половина САМОГО
            -- ДЛИННОГО ребра детали, поэтому одна вытянутая пластина уносила
            -- точку укуса на 30 студов в открытую воду впереди морды.
            -- Теперь запас -- проекция коробки детали именно на направление
            -- морды, а весь вынос ограничен шириной головы.
            local fwd = Vector3.new(math.sin(gYaw), 0, math.cos(gYaw))
            local head = math.max(spread * 1.7, 4)
            local nose = 0
            for _, p in ipairs(model:GetDescendants()) do
                if p:IsA("BasePart") and (p.Position - eyeC).Magnitude <= head then
                    local cf, s = p.CFrame, p.Size
                    local halfF = 0.5 * (math.abs(fwd:Dot(cf.RightVector)) * s.X
                        + math.abs(fwd:Dot(cf.UpVector)) * s.Y
                        + math.abs(fwd:Dot(cf.LookVector)) * s.Z)
                    nose = math.max(nose, fwd:Dot(p.Position - eyeC) + halfF)
                end
            end
            nose = math.clamp(nose, 0, spread * 1.5)
            local mouthW = eyeC + fwd * nose
            gMouth = home:PointToObjectSpace(mouthW)

            -- РАДИУС УКУСА.
            -- Страж ведёт к вору пасть и смотрит на него носом. Но голова
            -- сидит не на оси тела, а вбок и выше её (у акулы -- на 41 студ,
            -- у мурены -- на 24). Пока нос смотрит на игрока, этот поперечный
            -- вынос убрать нечем: чтобы свести его в ноль, акуле пришлось бы
            -- встать вертикально носом вниз. Поэтому зона укуса -- шар РАЗМЕРОМ
            -- С ГОЛОВУ: поперечный вынос плюс ширина морды. Он привязан к
            -- голове, а не к центру тела, поэтому туловище и хвост по-прежнему
            -- могут пройти сквозь игрока без всякого вреда.
            local off = mouthW - home.Position
            local perp = (off - fwd * fwd:Dot(off)).Magnitude
            gBite = math.clamp(perp + spread * 1.5, 10, 55)
        end
    end

    guards[level] = {
        mouth = gMouth, bite = gBite,
        level = level, model = model, home = home, homeY = home.Position.Y,
        root = root, pose = home,
        eyes = eyes, state = "idle", target = nil, windup = 0, speedNow = 0,
        curY = home.Position.Y, foot = 0, lift = 7,
        face = gFace, bank = 0, pitch = 0, lastYaw = nil, swim = SWIMMERS[level] or false,
        yaw = gYaw, homeYaw = gYaw, turn = (SWIMMERS[level] and 1.5 or 2.6),
    }
    return guards[level]
end

-- поза стража: тело клиент расставит сам, сервер двигает только корень
local function setPose(g, cf)
    g.pose = cf
    if g.root then g.root.CFrame = cf end
end

local function setState(g, s)
    if g.state ~= s then
        g.state = s
        g.model:SetAttribute("GuardState", s)
    end
end

for level, lair in pairs(found) do makeGuard(level, lair) end
rebuildFilter()

-- подъём над землёй считаем после того, как фильтр готов
for _, g in pairs(guards) do
    local gy = groundY(g.home.Position.X, g.home.Position.Z, g.homeY)
    g.lift = g.homeY - (gy or (g.homeY - 7))
end

local function setRage(g, on)
    for _, e in ipairs(g.eyes) do
        local c = on and RAGE or e.calm
        if e.part then e.part.Color = c end
        if e.light then e.light.Color = c end
    end
end

local function goHome(g)
    g.target = nil
    setState(g, "return")
    g.speedNow = 0
    g.sent = nil
    g.model:SetAttribute("Chasing", nil)
    setRage(g, false)
end

-- СКОРОСТЬ ПОГОНИ И КТО ГОНИТСЯ.
--
-- Раньше у каждой руны в конфиге стояло ручное число chase (19..50), и
-- любой игрок со скоростью выше 7 убегал от кого угодно. Теперь скорость
-- стража считается по УРОВНЮ руны формулой из PoolConfig, а внутри уровня
-- лучшая руна защищена чуть злее самой дешёвой. При добавлении уровней
-- 6..15 ничего править не надо: достаточно проставить level у руны.
--
-- share: 0 у самой дешёвой руны уровня, 1 у самой дорогой.
local shareOf = {}
do
    local byLevel = {}
    for _, r in ipairs(Config.Runes) do
        local lv = r.level or 1
        byLevel[lv] = byLevel[lv] or {}
        table.insert(byLevel[lv], r)
    end
    for _, list in pairs(byLevel) do
        table.sort(list, function(a, b) return (a.income or 0) < (b.income or 0) end)
        for i, r in ipairs(list) do
            shareOf[r.id] = (#list > 1) and ((i - 1) / (#list - 1)) or 0.5
        end
    end
end

-- Скорость стража считается ПОД КОНКРЕТНОГО ИГРОКА, а не под уровень.
-- Не дотянул до гейта -- страж быстрее и заберёт добычу гарантированно.
-- Дотянул -- страж на 10% медленнее и идёт по пятам весь маршрут.
local function statOf(plr)
    if not plr then return 0 end
    local ls = plr:FindFirstChild("leaderstats")
    local sp = ls and ls:FindFirstChild("Speed")
    return (sp and tonumber(sp.Value)) or 0
end

-- Скорость одна для всех: страж догоняет и того, у кого гейт, и того,
-- у кого миллиард. Разница только в том, сколько ударов ты переживёшь.
local function chaseSpeed(def, plr)
    if not def then return SPEED_BASE end
    return PoolCfg.bossSpeed(def.level or 1)
end

-- Дотянул ли игрок до гейта этой реликвии. Не дотянул -- страж гонится, пока
-- не отберёт, и уйти нельзя. Дотянул -- страж бросается, идёт по пятам
-- ChaseScare секунд и отваливает: добыча остаётся у вора.
local function mustCatch(def, plr)
    if not (def and plr) then return true end
    return not PoolCfg.escapes(statOf(plr), def.level or 1, shareOf[def.id] or 0.5)
end

-- НА ЧЬЕЙ ЗЕМЛЕ ОТОБРАЛИ.
--
-- Реликвия возвращается в логово только если вора взяли НА ЛОКАЦИИ
-- ЭТОГО СТРАЖА. Если он утащил её на чужой уровень и попался уже там --
-- реликвия остаётся лежать ровно там, где её отобрали, и ждёт следующего.
-- Кто её поднимет -- за тем страж рванёт без раскачки и вчетверо быстрее.
--
-- Раньше это решалось по тому, СВОЯ ли у стража реликвия, а своя она
-- ВСЕГДА: гонится ровно тот страж, чью реликвию унесли. Поэтому ветка
-- "остаётся лежать" не включалась ни разу. Теперь решает МЕСТО захвата.
-- Локации различаются ГЛУБИНОЙ, а не местом на карте: логова лежат
-- друг под другом на -67, -169, -286, -356, -445. Поэтому "чей это участок"
-- считается по глубине, а граница между соседними -- ровно посередине.
-- По ближайшему логову считать нельзя: всплывая со своей глубины, вор
-- проходит рядом с чужими логовами на любом маршруте.
local function zoneAt(y)
    local P = PoolCfg.Progression
    local M = P and P.MeasuredDepth
    if not M or #M == 0 then return nil end
    local d = -y
    for L = 1, #M - 1 do
        if d < (M[L] + M[L + 1]) * 0.5 then return L end
    end
    return #M
end

local function onHomeGround(level, pos)
    if typeof(pos) ~= "Vector3" then return true end
    local z = zoneAt(pos.Y)
    if not z then return true end
    return z == level
end

-- Если для уровня своего стража ещё не поставили, гонится ближайший
-- снизу -- но со скоростью, положенной уровню добычи. Так реликвия
-- никогда не остаётся без защиты.
local function guardFor(level)
    if guards[level] then return guards[level] end
    for lv = level - 1, 1, -1 do
        if guards[lv] then return guards[lv] end
    end
    for lv = level + 1, PoolCfg.Levels or 15 do
        if guards[lv] then return guards[lv] end
    end
    return nil
end

ChaseStart.Event:Connect(function(plr, runeId, loose)
    local def = runeId and Config.ByID[runeId]
    local level = (def and def.level) or 1
    local g = guardFor(level)
    if not g then return end
    g.target = plr
    setState(g, "windup")
    g.windup = WINDUP
    g.speedNow = 0
    g.model:SetAttribute("Chasing", plr.UserId)
    g.model:SetAttribute("ChaseSpeed", chaseSpeed(def, plr))
    g.runeDef = def
    g.ownsRune = (def ~= nil) and (guards[def.level or 1] == g) or false
    g.mustCatch = mustCatch(def, plr)
    -- БРОШЕННАЯ РЕЛИКВИЯ. Страж уже уходил домой, а её подобрали снова --
    -- значит он далеко. Не раскачивается вовсе и идёт рывком, пока не сблизится:
    -- поднял чужую находку -- он уже над тобой.
    if loose then
        g.windup = 0.15
        g.rush = true
    else
        g.rush = false
    end
    setRage(g, true)
end)

ChaseStop.Event:Connect(function(plr)
    for _, g in pairs(guards) do
        if g.target == plr then goHome(g) end
    end
end)

Players.PlayerRemoving:Connect(function(plr)
    for _, g in pairs(guards) do
        if g.target == plr then goHome(g) end
    end
end)

local filterT = 0
Run.Heartbeat:Connect(function(dt)
    filterT -= dt
    if filterT <= 0 then filterT = 0.5; rebuildFilter() end

    for _, g in pairs(guards) do
        local pivot = g.pose
        local pos = pivot.Position

        if g.state == "windup" then
            g.windup -= dt
            local char = g.target and g.target.Character
            local hrp = char and char:FindFirstChild("HumanoidRootPart")
            if hrp then
                local flat = Vector3.new(hrp.Position.X - pos.X, 0, hrp.Position.Z - pos.Z)
                if flat.Magnitude > 0.1 then
                    local d0 = flat.Unit
                    local wantYaw = math.atan2(d0.X, d0.Z)
                    local diff = wantYaw - g.yaw
                    if diff > math.pi then diff -= math.pi * 2 elseif diff < -math.pi then diff += math.pi * 2 end
                    g.yaw = g.yaw + math.clamp(diff, -g.turn * 1.3 * dt, g.turn * 1.3 * dt)
                    local fwd = Vector3.new(math.sin(g.yaw), 0, math.cos(g.yaw))
                    local rot = (CFrame.lookAt(pos, pos + fwd) * CFrame.Angles(0, g.face, 0)).Rotation
                    setPose(g, CFrame.new(pos) * rot)
                end
            else
                goHome(g)
            end
            if g.windup <= 0 then setState(g, "chase") end
        else
            local goal, speed

            if g.state == "chase" and g.target then
                local char = g.target.Character
                local hrp = char and char:FindFirstChild("HumanoidRootPart")
                local hum = char and char:FindFirstChildOfClass("Humanoid")
                if not (hrp and hum and hum.Health > 0) then
                    goHome(g)
                else
                    goal = hrp.Position
                    local top = g.model:GetAttribute("ChaseSpeed") or SPEED_BASE
                    -- РЫВОК НА СБЛИЖЕНИЕ. Пока страж далеко от вора,
                    -- подобравшего брошенную реликвию, он идёт втрое быстрее:
                    -- иначе половину маршрута он бы просто догонял.
                    if g.rush then
                        -- Пока страж дальше 35 студов -- идёт вчетверо быстрее.
                        -- Он мог уйти в логово через полкарты, и плестись обратно
                        -- шагом означало бы, что брошенную реликвию уносят
                        -- безнаказанно. Сблизился -- дальше как обычно.
                        if (goal - pos).Magnitude > 35 then
                            top = math.min(PoolCfg.SwimCap * 3, top * 4)
                        else
                            g.rush = false
                        end
                    end
                    -- бросок, а не разгон: полная скорость за четверть секунды
                    g.speedNow = math.min(top, g.speedNow + top * 6 * dt)
                    if g.speedNow > top then g.speedNow = top end
                    speed = g.speedNow

                    local flat = Vector3.new(goal.X - pos.X, 0, goal.Z - pos.Z)
                    -- Точка укуса едет вместе с телом: она записана в
                    -- собственных координатах стража, поэтому всегда там, где
                    -- пасть, как бы он ни повернулся. Тело может пройти сквозь
                    -- игрока сколько угодно -- решают только зубы.
                    local mouth = pivot:PointToWorldSpace(g.mouth or Vector3.zero)
                    if (goal - mouth).Magnitude <= math.max(CATCH_DIST, g.bite or CATCH_DIST) then
                        -- ОТБРАСЫВАЕМ В СТОРОНУ, а не назад: страж бьёт
                        -- вбок, вора сносит с траектории и он теряет ход.
                        -- Сторону выбираем ту, в которую его уже несёт, --
                        -- так удар читается как подсечка, а не как отскок.
                        local fwd = flat.Magnitude > 0.1 and flat.Unit or Vector3.new(1, 0, 0)
                        local side = Vector3.new(-fwd.Z, 0, fwd.X)
                        local drift = hrp.AssemblyLinearVelocity
                        if side:Dot(Vector3.new(drift.X, 0, drift.Z)) < 0 then side = -side end
                        local push = side * KNOCKBACK + fwd * (KNOCKBACK * 0.22)
                            + Vector3.new(0, 34, 0)
                        hrp.AssemblyLinearVelocity = push
                        Knockback:FireClient(g.target, push)

                        -- ОДИН УДАР -- И ДОБЫЧА ВЫПАЛА. Никаких серий:
                        -- догнал, врезал, реликвии у вора больше нет.
                        --   своя добыча  -- страж уносит её обратно в логово;
                        --   чужая        -- реликвия остаётся стоять ровно там,
                        --                   где её отобрали, и ждёт следующего.
                        -- ГРАНИЦА УРОВНЯ. Добычу отбирают ТОЛЬКО у того, кто не дотянул
                        -- до порога этого уровня. Кто дотянул -- получает толчок и
                        -- едет дальше: страж висит на хвосте до самого берега, но
                        -- отобрать уже не может.
                        -- БЕЗ ЭТОЙ ПРОВЕРКИ реликвию нельзя донести НИКОГДА и ни с
                        -- какой скоростью: страж (30..46) быстрее потолка воды (22),
                        -- то есть догоняет всех и всегда. Арифметика -- в
                        -- ProgressionConfig, п.7.
                        if g.mustCatch then
                            -- куда денется реликвия, решает МЕСТО, где её отобрали:
                            -- своя локация -- в логово; чужая -- остаётся лежать здесь
                            local lv = (g.runeDef and g.runeDef.level) or g.level
                            ThiefCaught:Fire(g.target,
                                onHomeGround(lv, hrp.Position) and g.ownsRune ~= false,
                                hrp.Position)
                            g.runeDef, g.ownsRune = nil, nil
                            goHome(g)
                        else
                            g.speedNow = 0
                            g.windup = PoolCfg.HitCooldown or 6
                            setState(g, "windup")
                        end
                        goal = nil
                    end
                        -- Страж НЕ бросает погоню. Ни на границе уровня, ни
                        -- когда вор ушёл далеко от логова. Гонится до самого
                        -- берега: либо отберёт, либо реликвию засчитают.
                        -- GIVE_UP больше не применяется.
                end
            end

            if g.state == "return" then
                goal = g.home.Position
                speed = SPEED_HOME
                if Vector3.new(pos.X - goal.X, 0, pos.Z - goal.Z).Magnitude < 1.5 then
                    setPose(g, g.home)
                    g.yaw = g.homeYaw
                    g.curY, g.speedNow = g.homeY, 0
                    g.sent = 0
                    g.model:SetAttribute("MoveSpeed", 0)
                    setState(g, "idle")
                    goal = nil
                end
            end

            -- ОХОТА. Страж не плывёт как игрок. Он разворачивается носом на
            -- вора и идёт по прямой в трёх измерениях на полной скорости.
            -- Ни ограничения разворота, ни торможения в повороте, ни сброса
            -- скорости у самой цели -- всё это давало от босса уйти.
            if g.state == "chase" and goal and speed then
                local from = Vector3.new(pos.X, g.curY, pos.Z)
                -- ЦЕЛИМСЯ ПАСТЬЮ, А НЕ ЦЕНТРОМ ТЕЛА.
                -- У мурены голова вынесена на 91 студ вперёд и на 24 вверх от
                -- корня, у акулы -- на 41 студ вверх. Если вести к вору корень,
                -- зубы пройдут выше и позади него: тело накроет игрока целиком,
                -- а укуса не будет -- ровно то, на что жаловались. Поэтому корню
                -- задаём ту точку, в которой ПАСТЬ окажется на игроке. Голова
                -- приходит первой, туловище тянется следом.
                -- ДВЕ РАЗНЫЕ ВЕЩИ, и в этом вся суть:
                --   КУДА СМОТРЕТЬ -- всегда на вора, чтобы зубы были направлены в него;
                --   КУДА ИДТИ   -- в ту точку, где пасть окажется НА воре.
                -- Раньше к вору вели корень тела. У мурены голова вынесена на
                -- 91 студ вперёд и 24 вверх, у акулы -- на 41 вверх: корень вставал
                -- ровно на игрока, тело накрывало его целиком, а зубы проходили в сотне
                -- студов мимо -- ровно то, на что жаловались. Теперь страж
                -- доворачивает морду на вора и подходит ровно на длину своей
                -- головы: голова приходит первой, туловище тянется следом.
                local jaw = pivot:PointToWorldSpace(g.mouth or Vector3.zero) - pos
                local to = (goal - jaw) - from
                local dist = to.Magnitude
                local step = math.min(speed * dt, dist)
                local nextPos = (dist > 0.05) and (from + to.Unit * step) or from
                -- нос смотрит НА ВОРА, а не по ходу движения
                local look = goal - nextPos
                local dir = (look.Magnitude > 0.01) and look.Unit
                    or ((dist > 0.05) and to.Unit or Vector3.new(0, 0, 1))
                do
                    g.curY = nextPos.Y
                    g.yaw = math.atan2(dir.X, dir.Z)
                    g.lastYaw = g.yaw
                    g.pitch = math.clamp(math.asin(math.clamp(dir.Y, -1, 1)), -PITCH_MAX, PITCH_MAX)
                    g.bank = 0
                    g.foot += dt * speed * 0.3
                    local rot = (CFrame.lookAt(nextPos, nextPos + dir) * CFrame.Angles(0, g.face, 0)).Rotation
                    setPose(g, CFrame.new(nextPos) * rot)
                    if math.abs((g.sent or 0) - speed) > 0.6 then
                        g.sent = speed
                        g.model:SetAttribute("MoveSpeed", speed)
                    end
                end
                goal = nil
            end

            if goal and speed and g.state ~= "idle" then
                local flat = Vector3.new(goal.X - pos.X, 0, goal.Z - pos.Z)
                if flat.Magnitude >= 0.05 then
                    local dir = flat.Unit
                    -- доворачиваем нос к вору с ограниченной скоростью и плывём ТОЛЬКО вперёд:
                    -- боком животное не двигается
                    local wantYaw = math.atan2(dir.X, dir.Z)
                    local diff = wantYaw - g.yaw
                    if diff > math.pi then diff -= math.pi * 2 elseif diff < -math.pi then diff += math.pi * 2 end
                    -- у самой цели вертимся резче и идём медленнее, иначе животное
                    -- кружит вокруг неё по дуге и не может подойти
                    local tr = g.turn * ((flat.Magnitude < 18) and 2.0 or 1)
                    g.yaw = g.yaw + math.clamp(diff, -tr * dt, tr * dt)
                    local fwd = Vector3.new(math.sin(g.yaw), 0, math.cos(g.yaw))
                    -- на крутом развороте притормаживаем, как настоящее животное
                    local slow = math.clamp(1 - math.abs(diff) * 0.38, 0.28, 1)
                    local near = math.clamp(flat.Magnitude / 14, 0.35, 1)
                    local step = math.min(speed * slow * near * dt, flat.Magnitude)
                    local nx, nz = pos.X + fwd.X * step, pos.Z + fwd.Z * step

                    -- по вертикали идём за вором: он выше -- поднимаемся к нему
                    local gy = groundY(nx, nz, g.curY - g.lift, 7)
                    local wantY = gy and (gy + g.lift) or g.curY
                    if g.state == "chase" then
                        -- Идём за вором по высоте всегда. Раньше это работало,
                        -- только когда он ближе 45 студов, и от стража можно
                        -- было просто уплыть вверх -- скорость была ни при чём.
                        local aimY = goal.Y - 3 + g.lift
                        if aimY > wantY then wantY = math.min(aimY, wantY + 18) end
                    end
                    wantY = math.clamp(wantY, g.homeY - DOWN_LIMIT,
                        g.homeY + ((g.state == "chase") and CHASE_UP or UP_LIMIT))
                    local prevY = g.curY
                    -- вверх идём не быстрее, чем плывём вперёд: получается наклон, а не свечка
                    local climb = math.max(speed, 6) * ((g.state == "chase") and 0.9 or 0.55)
                    if g.state ~= "chase" then climb = math.min(MAX_CLIMB, climb) end
                    g.curY = g.curY + math.clamp(wantY - g.curY, -climb * dt, climb * dt)

                    g.foot += dt * speed * 0.3
                    local bob = math.abs(math.sin(g.foot)) * 0.3
                    local nextPos = Vector3.new(nx, g.curY + bob, nz)

                    -- нос смотрит точно по ходу: и в стороны, и вверх/вниз
                    local vy = (dt > 0) and ((g.curY - prevY) / dt) or 0
                    local wantPitch = g.swim and math.clamp(math.atan2(vy, math.max(speed, 6)), -PITCH_MAX, PITCH_MAX) or 0
                    g.pitch = g.pitch + (wantPitch - g.pitch) * math.min(dt * PITCH_SMOOTH, 1)
                    local cp, sp = math.cos(g.pitch), math.sin(g.pitch)
                    local look = Vector3.new(fwd.X * cp, sp, fwd.Z * cp)

                    -- крен в повороте, как у рыбы
                    local yawNow = g.yaw
                    local dyaw = yawNow - (g.lastYaw or yawNow)
                    if dyaw > math.pi then dyaw -= math.pi * 2 elseif dyaw < -math.pi then dyaw += math.pi * 2 end
                    g.lastYaw = yawNow
                    local wantBank = g.swim and math.clamp(-((dt > 0) and (dyaw / dt) or 0) * 0.18, -0.32, 0.32) or 0
                    g.bank = g.bank + (wantBank - g.bank) * math.min(dt * 3, 1)
                    local bank = g.bank + math.sin(g.foot) * (g.swim and 0.05 or 0.035)

                    local head = CFrame.Angles(0, -g.face, 0):VectorToWorldSpace(Vector3.new(0, 0, -1))
                    local wantRot = (CFrame.lookAt(nextPos, nextPos + look)
                        * CFrame.Angles(0, g.face, 0)
                        * CFrame.fromAxisAngle(head, bank)).Rotation
                    setPose(g, CFrame.new(nextPos) * wantRot)
                    -- клиенту для походки: с какой скоростью сейчас идём.
                    -- Обновляем только при заметном изменении, чтобы не шлать каждый кадр
                    local now = step / math.max(dt, 1e-3)
                    if math.abs(now - (g.sent or -99)) > 1.5 then
                        g.sent = now
                        g.model:SetAttribute("MoveSpeed", math.floor(now))
                    end
                end
            end
        end
    end
end)

-- Отчёт при старте: где свой страж, где подстраховка, и какой Speed
-- нужен, чтобы унести добычу этого уровня. Так сразу видно, если при
-- добавлении уровней 6..15 забыли поставить босса.
do
    local names, borrowed = {}, {}
    for lv = 1, (PoolCfg.Levels or 15) do
        local own = guards[lv]
        if own then
            table.insert(names, ("ур.%d %s"):format(lv, own.model.Name))
        else
            local sub = guardFor(lv)
            if sub then table.insert(borrowed, lv) end
        end
    end
    print("[Стражи] свои: " .. (#names > 0 and table.concat(names, ", ") or "нет"))
    if #borrowed > 0 then
        warn("[Стражи] нет своего босса на уровнях: " .. table.concat(borrowed, ", ")
            .. " -- гонится ближайший, но со скоростью нужного уровня. Поставь им боссов.")
    end

    local function short(v)
        for _, u in ipairs({{1e12,"T"},{1e9,"B"},{1e6,"M"},{1e3,"K"}}) do
            if v >= u[1] then return string.format("%.1f%s", v / u[1], u[2]) end
        end
        return string.format("%d", v)
    end
    local rows = {}
    for lv = 1, (PoolCfg.Levels or 15) do
        rows[#rows+1] = string.format("ур.%d %s(%.0f)", lv,
            short(PoolCfg.speedNeeded(lv, 0.5)), PoolCfg.chaseSpeed(lv, 0.5))
    end
    print("[Погоня] нужно Speed(скорость стража): " .. table.concat(rows, "  "))
end
