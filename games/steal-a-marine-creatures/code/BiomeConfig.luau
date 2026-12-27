--!strict
--===========================================================================
--  BiomeConfig -- вся атмосфера пяти глубин в одном месте.
--  Глубины подтягиваются из workspace.BORDERS, тут только запасные.
--  Правь цвета и количества здесь: BiomeMood и BiomeAmbience читают отсюда.
--===========================================================================
local C = Color3.fromRGB
local B = {}

B.FallbackRect = { minX = -464, maxX = -55, minZ = 531, maxZ = 737 }
B.Inflate = 70          -- насколько раздуть прямоугольник вокруг шахты
B.Bottom  = -560        -- дно последнего биома
B.Avoid   = 22          -- с какого расстояния рыба шарахается от игрока

B.List = {
{
    n = 1, id = "CoralShallows", name = "Coral Shallows", icon = "🪸",
    top = -0.7, bottom = -100.5,
    mood = {
        Ambient = C(100,160,175), Outdoor = C(150,215,230), Brightness = 3.0, Exposure = 0.02,
        Density = 0.19, Haze = 2.3, Glare = 0.45, AtmColor = C(120,200,215), AtmDecay = C(40,120,150),
        Tint = C(172,226,236), Saturation = -0.05, Contrast = 0.04,
        Rays = 0.30, Dof = 0.20, Blur = 0.20,
        Motes = 45, MoteColor = C(215,245,255),
        WaterColor = C(58,168,188), WaterTr = 0.46, WaterRef = 0.28, WaterWave = 0.14,
    },
    props = {
        fish    = { count = 30, flock = 6, colors = {C(250,160,40), C(255,235,90), C(90,200,255), C(255,120,90)},
                    scale = {0.8, 1.7}, speed = {7, 12} },
        big     = { count = 2, colors = {C(90,180,220), C(130,205,235)}, size = {7, 11}, speed = {3, 5} },
        orbs    = { count = 0 },
        jelly   = { count = 0 },
        debris  = { count = 0 },
        bubbles = { count = 7, rate = 6, size = 1.0 },
        motes   = { count = 8, rate = 7, color = C(220,245,255), size = 0.26, rise = 0.5 },
        lamps   = { count = 3, color = C(160,225,255), bright = 1.4, range = 40, flicker = 0, pulse = 0 },
    },
},
{
    n = 2, id = "ShellReef", name = "Shell Reef", icon = "🐚",
    top = -100.5, bottom = -201.5,
    mood = {
        Ambient = C(110,140,145), Outdoor = C(190,200,180), Brightness = 2.7, Exposure = 0.00,
        Density = 0.25, Haze = 2.9, Glare = 0.36, AtmColor = C(150,185,175), AtmDecay = C(70,110,120),
        Tint = C(228,226,200), Saturation = -0.02, Contrast = 0.06,
        Rays = 0.24, Dof = 0.26, Blur = 0.26,
        Motes = 65, MoteColor = C(255,240,205),
        WaterColor = C(80,160,152), WaterTr = 0.36, WaterRef = 0.17, WaterWave = 0.10,
    },
    props = {
        fish    = { count = 24, flock = 5, colors = {C(255,190,170), C(245,220,150), C(255,245,230)},
                    scale = {0.9, 1.9}, speed = {5, 9} },
        big     = { count = 2, colors = {C(228,192,150), C(206,168,138)}, size = {8, 12}, speed = {2.5, 4.5} },
        orbs    = { count = 18, colors = {C(255,246,235), C(255,215,225), C(250,235,190)},
                    size = {0.7, 1.8}, glow = 0.55, bob = 1.5, drift = 0.5, react = 1 },
        jelly   = { count = 0 },
        debris  = { count = 0 },
        bubbles = { count = 5, rate = 4, size = 0.9 },
        motes   = { count = 9, rate = 9, color = C(255,238,200), size = 0.3, rise = 0.15 },
        lamps   = { count = 3, color = C(255,215,170), bright = 1.3, range = 42, flicker = 0, pulse = 0 },
    },
},
{
    n = 3, id = "KelpForest", name = "Kelp Forest", icon = "🌿",
    top = -201.5, bottom = -302.5,
    mood = {
        Ambient = C(62,110,90), Outdoor = C(100,160,120), Brightness = 2.1, Exposure = -0.05,
        Density = 0.33, Haze = 3.6, Glare = 0.28, AtmColor = C(78,140,105), AtmDecay = C(24,66,50),
        Tint = C(152,206,166), Saturation = -0.10, Contrast = 0.10,
        Rays = 0.20, Dof = 0.34, Blur = 0.36,
        Motes = 85, MoteColor = C(190,235,175),
        WaterColor = C(44,116,86),  WaterTr = 0.28, WaterRef = 0.10, WaterWave = 0.07,
    },
    props = {
        fish    = { count = 32, flock = 10, colors = {C(150,180,120), C(205,215,195), C(120,160,110)},
                    scale = {0.6, 1.3}, speed = {6, 10} },
        big     = { count = 2, colors = {C(86,118,78), C(120,150,110)}, size = {9, 13}, speed = {2.5, 4} },
        orbs    = { count = 20, colors = {C(190,240,160), C(150,220,140)},
                    size = {0.4, 1.0}, glow = 0.8, bob = 0.8, drift = 1.6, react = 1 },
        jelly   = { count = 0 },
        debris  = { count = 0 },
        bubbles = { count = 4, rate = 3, size = 0.8 },
        motes   = { count = 10, rate = 11, color = C(195,240,170), size = 0.26, rise = 1.1 },
        lamps   = { count = 3, color = C(140,220,150), bright = 1.1, range = 38, flicker = 0, pulse = 0.25 },
    },
},
{
    n = 4, id = "SunkenHarbor", name = "Sunken Harbor", icon = "⚓",
    top = -302.5, bottom = -403.5,
    mood = {
        Ambient = C(48,64,74), Outdoor = C(72,96,104), Brightness = 1.5, Exposure = -0.10,
        Density = 0.45, Haze = 4.8, Glare = 0.16, AtmColor = C(60,84,92), AtmDecay = C(14,30,38),
        Tint = C(128,152,165), Saturation = -0.28, Contrast = 0.16,
        Rays = 0.10, Dof = 0.40, Blur = 0.45,
        Motes = 110, MoteColor = C(172,182,178),
        WaterColor = C(34,58,68),   WaterTr = 0.19, WaterRef = 0.05, WaterWave = 0.04,
    },
    props = {
        fish    = { count = 10, flock = 3, colors = {C(150,170,180), C(120,140,150)},
                    scale = {1.0, 2.2}, speed = {4, 7} },
        -- крупные тени, проплывающие в мути -- главный приём этого биома
        big     = { count = 4, colors = {C(58,70,78), C(42,52,60)}, size = {12, 18}, speed = {2, 3.5} },
        orbs    = { count = 0 },
        jelly   = { count = 0 },
        debris  = { count = 22, colors = {C(96,70,48), C(70,74,78), C(120,58,36)},
                    size = {1.2, 4.0}, spin = 0.5, drift = 0.7 },
        bubbles = { count = 4, rate = 3, size = 1.2 },
        -- «морской снег»: взвесь тут падает вниз, а не поднимается
        motes   = { count = 14, rate = 15, color = C(178,186,180), size = 0.34, rise = -0.55 },
        lamps   = { count = 7, color = C(190,225,235), bright = 2.0, range = 30, flicker = 0.8, pulse = 0 },
    },
},
{
    n = 5, id = "CrystalGrotto", name = "Crystal Grotto", icon = "💎",
    top = -403.5, bottom = -560,
    mood = {
        Ambient = C(34,30,62), Outdoor = C(52,44,96), Brightness = 1.1, Exposure = -0.06,
        Density = 0.53, Haze = 5.6, Glare = 0.60, AtmColor = C(70,50,130), AtmDecay = C(10,8,28),
        Tint = C(150,130,225), Saturation = 0.10, Contrast = 0.24,
        Rays = 0.30, Dof = 0.50, Blur = 0.50,
        Motes = 130, MoteColor = C(185,150,255),
        WaterColor = C(40,24,86),   WaterTr = 0.14, WaterRef = 0.10, WaterWave = 0.03,
    },
    props = {
        fish    = { count = 12, flock = 4, colors = {C(120,240,255), C(200,140,255)},
                    scale = {0.8, 1.6}, speed = {4, 7} },
        big     = { count = 3, colors = {C(150,110,255), C(90,210,255)}, size = {11, 17}, speed = {1.8, 3} },
        orbs    = { count = 26, colors = {C(170,120,255), C(90,220,255), C(240,150,255)},
                    size = {0.6, 2.2}, glow = 1.0, bob = 1.2, drift = 0.4, react = 1 },
        jelly   = { count = 16, colors = {C(180,130,255), C(110,230,255), C(255,140,220)},
                    size = {5.0, 11.0}, speed = {1.2, 2.6} },
        debris  = { count = 0 },
        bubbles = { count = 3, rate = 2, size = 0.7 },
        motes   = { count = 12, rate = 14, color = C(190,155,255), size = 0.3, rise = 0.7 },
        lamps   = { count = 8, color = C(160,110,255), bright = 2.4, range = 46, flicker = 0, pulse = 0.6 },
    },
},
}

B.ById = {}
for _, b in ipairs(B.List) do B.ById[b.id] = b end

function B.At(y: number)
    for _, b in ipairs(B.List) do
        if y <= b.top and y > b.bottom then return b end
    end
    if y > B.List[1].top then return B.List[1] end
    return B.List[#B.List]
end

return B
