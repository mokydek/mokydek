-- BuildShell: оболочка квартиры — полы, потолки, стены, окна, наличники,
-- плинтусы, карнизы, арка-перегородка на X=26.
-- Восстановлено из журнала операций (база: op 303, правка пола санузла: op 328).

local B = require(game.ServerStorage.SFBuild)

local function build()
	local Ap = workspace.SEVENTH_FLOOR.Apartment
	local Shell, Trim, Wins = B.folder("Shell",Ap), B.folder("Trim",Ap), B.folder("Windows",Ap)
	B.clear(Shell); B.clear(Trim); B.clear(Wins)
	local H, DH = 13, 10
	local WALLC, TRIMC = Color3.fromRGB(126,116,104), Color3.fromRGB(158,150,138)
	local TILE = Color3.fromRGB(150,152,148)

	-- 4 комнаты + прихожая-холл + санузел в дальнем углу холла
	local SLABS = {
		{n="Hall",     x1=0,  z1=-12, x2=46, z2=12},
		{n="Hall",     x1=46, z1=-2,  x2=56, z2=12, s="B"},
		{n="Bathroom", x1=46, z1=-12, x2=56, z2=-2, tile=true},
		{n="Kitchen",  x1=0,  z1=-38, x2=28, z2=-12},
		{n="Living",   x1=0,  z1=12,  x2=28, z2=38},
		{n="MarkRoom", x1=28, z1=-38, x2=56, z2=-12},
		{n="LilyRoom", x1=28, z1=12,  x2=56, z2=38},
	}
	for _, r in ipairs(SLABS) do
		B.slab(Shell,"Floor_"..r.n..(r.s or ""),r.x1,r.z1,r.x2,r.z2,
			{y=0,color=r.tile and TILE or Color3.fromRGB(84,66,48),
			 material=r.tile and Enum.Material.Pebble or Enum.Material.WoodPlanks,cat="Floor",room=r.n})
		B.slab(Shell,"Ceil_"..r.n..(r.s or ""),r.x1,r.z1,r.x2,r.z2,
			{y=H,color=Color3.fromRGB(150,142,132),material=Enum.Material.Plaster,cat="Ceiling",room=r.n})
	end

	-- пол санузла — мраморная плитка (отдельная категория скина)
	local bathFloor = Shell:FindFirstChild("Floor_Bathroom")
	if bathFloor then
		bathFloor:SetAttribute("SF", "FloorTile")
		bathFloor.Material = Enum.Material.Marble
		bathFloor.Color = Color3.fromRGB(168,170,166)
	end

	local WALLS = {
		{axis="Z",fixed=0,a=-38.5,b=38.5,room="Hall",mat=Enum.Material.Concrete,door={at=0,w=8},side=1},
		{axis="Z",fixed=56,a=-38.5,b=-12,room="MarkRoom",mat=Enum.Material.Concrete,win={at=-25,w=10},side=-1},
		{axis="Z",fixed=56,a=-12,b=-2,room="Bathroom",mat=Enum.Material.Concrete,win={at=-7,w=4},side=-1},
		{axis="Z",fixed=56,a=-2,b=12,room="Hall",mat=Enum.Material.Concrete,win={at=5,w=8},side=-1},
		{axis="Z",fixed=56,a=12,b=38.5,room="LilyRoom",mat=Enum.Material.Concrete,win={at=25,w=10},side=-1},
		{axis="X",fixed=-38,a=-0.5,b=28,room="Kitchen",mat=Enum.Material.Concrete,win={at=14,w=12},side=1},
		{axis="X",fixed=-38,a=28,b=56.5,room="MarkRoom",mat=Enum.Material.Concrete,win={at=42,w=12},side=1},
		{axis="X",fixed=38,a=-0.5,b=28,room="Living",mat=Enum.Material.Concrete,win={at=14,w=12},side=-1},
		{axis="X",fixed=38,a=28,b=56.5,room="LilyRoom",mat=Enum.Material.Concrete,win={at=42,w=12},side=-1},
		{axis="X",fixed=-12,a=0,b=28,room="Kitchen",door={at=14,w=8},side=-1,side2="Hall"},
		{axis="X",fixed=-12,a=28,b=46,room="MarkRoom",door={at=42,w=7},side=-1,side2="Hall"},
		{axis="X",fixed=-12,a=46,b=56,room="MarkRoom",side=-1,side2="Bathroom"},
		{axis="X",fixed=12,a=0,b=28,room="Living",door={at=14,w=10},side=1,side2="Hall"},
		{axis="X",fixed=12,a=28,b=56,room="LilyRoom",door={at=42,w=7},side=1,side2="Hall"},
		{axis="Z",fixed=28,a=-38,b=-12,room="MarkRoom",side=-1},
		{axis="Z",fixed=28,a=12,b=38,room="LilyRoom",side=-1},
		-- санузел
		{axis="X",fixed=-2,a=46,b=56.5,room="Bathroom",side=-1,side2="Hall"},
		{axis="Z",fixed=46,a=-12,b=-2,room="Bathroom",door={at=-7,w=5},side=1,side2="Hall"},
		-- арка, делящая прихожую и холл
		{axis="Z",fixed=26,a=-12,b=12,room="Hall",door={at=0,w=12,h=10.6},side=1,side2="Hall",thin=true},
	}
	local function segs(a,b,h)
		if not h then return {{a,b}} end
		local l,r = h.at-h.w/2, h.at+h.w/2
		local o={}
		if l-a>0.05 then o[#o+1]={a,l} end
		if b-r>0.05 then o[#o+1]={r,b} end
		return o
	end
	local function trimRun(axis,fixed,a,b,hole,side,room)
		for _, s in ipairs(segs(a,b,hole)) do
			local len=s[2]-s[1]
			if len>0.3 then
				local mid=(s[1]+s[2])/2
				local o1={color=TRIMC,material=Enum.Material.WoodPlanks,cat="Trim",room=room,cast=false,canCollide=false}
				local o2={color=TRIMC,material=Enum.Material.Plaster,cat="Trim",room=room,cast=false,canCollide=false}
				if axis=="X" then
					B.box(Trim,"Base",Vector3.new(len,0.75,0.4),Vector3.new(mid,0.375,fixed+side*0.68),o1)
					B.box(Trim,"Cornice",Vector3.new(len,0.55,0.55),Vector3.new(mid,H-0.28,fixed+side*0.74),o2)
				else
					B.box(Trim,"Base",Vector3.new(0.4,0.75,len),Vector3.new(fixed+side*0.68,0.375,mid),o1)
					B.box(Trim,"Cornice",Vector3.new(0.55,0.55,len),Vector3.new(fixed+side*0.74,H-0.28,mid),o2)
				end
			end
		end
	end
	local function doorFrame(axis,fixed,at,w,room,h)
		local t,d = 0.55, 1.6
		h = h or DH
		local o={color=TRIMC,material=Enum.Material.Wood,cat="Trim",room=room,cast=false,canCollide=false}
		if axis=="X" then
			for _,dx in ipairs({-(w/2+t/2),(w/2+t/2)}) do
				B.box(Trim,"Jamb",Vector3.new(t,h+t,d),Vector3.new(at+dx,(h+t)/2,fixed),o) end
			B.box(Trim,"Lintel",Vector3.new(w+t*2,t,d),Vector3.new(at,h+t/2,fixed),o)
		else
			for _,dz in ipairs({-(w/2+t/2),(w/2+t/2)}) do
				B.box(Trim,"Jamb",Vector3.new(d,h+t,t),Vector3.new(fixed,(h+t)/2,at+dz),o) end
			B.box(Trim,"Lintel",Vector3.new(d,t,w+t*2),Vector3.new(fixed,h+t/2,at),o)
		end
	end
	local function window(axis,fixed,at,w,room,side)
		local s,g=4,10.5
		local wo={color=WALLC,material=Enum.Material.Concrete,cat="Wall",room=room}
		local to={color=TRIMC,material=Enum.Material.WoodPlanks,cat="Trim",room=room,cast=false,canCollide=false}
		local go={color=Color3.fromRGB(34,38,48),material=Enum.Material.Glass,transparency=0.5,cat="Window",room=room,cast=false}
		local glass
		local mull = math.max(1, math.floor(w/5))
		if axis=="X" then
			B.box(Shell,"Sill_"..room..math.floor(at),Vector3.new(w,s,1),Vector3.new(at,s/2,fixed),wo)
			B.box(Trim,"SillTop",Vector3.new(w+1.6,0.4,2),Vector3.new(at,s+0.2,fixed-side*0.4),to)
			glass=B.box(Wins,"Glass_"..room.."_"..math.floor(at),Vector3.new(w,g-s,0.3),Vector3.new(at,(s+g)/2,fixed),go)
			for i=1,mull do
				B.box(Trim,"Mullion",Vector3.new(0.32,g-s,0.55),Vector3.new(at-w/2+i*(w/(mull+1)),(s+g)/2,fixed-side*0.25),to) end
		else
			B.box(Shell,"Sill_"..room..math.floor(at),Vector3.new(1,s,w),Vector3.new(fixed,s/2,at),wo)
			B.box(Trim,"SillTop",Vector3.new(2,0.4,w+1.6),Vector3.new(fixed-side*0.4,s+0.2,at),to)
			glass=B.box(Wins,"Glass_"..room.."_"..math.floor(at),Vector3.new(0.3,g-s,w),Vector3.new(fixed,(s+g)/2,at),go)
			for i=1,mull do
				B.box(Trim,"Mullion",Vector3.new(0.55,g-s,0.32),Vector3.new(fixed-side*0.25,(s+g)/2,at-w/2+i*(w/(mull+1))),to) end
		end
		local sl=Instance.new("SurfaceLight")
		sl.Name="WinLight"
		if axis=="X" then sl.Face=(side==1) and Enum.NormalId.Back or Enum.NormalId.Front
		else sl.Face=(side==1) and Enum.NormalId.Right or Enum.NormalId.Left end
		sl.Range=34; sl.Angle=110; sl.Brightness=0.5
		sl.Color=Color3.fromRGB(140,158,196); sl.Shadows=false; sl.Parent=glass
	end
	for i,w in ipairs(WALLS) do
		local hole = w.door or w.win
		local o={color=WALLC,material=w.mat or Enum.Material.Plaster,cat="Wall",room=w.room,height=H}
		if w.thin then o.thick = 1.2 end
		if hole then o.door={at=hole.at,w=hole.w,h=hole.h or (w.win and 10.5 or DH)} end
		if w.axis=="X" then B.wallX(Shell,"W"..i,w.fixed,w.a,w.b,o) else B.wallZ(Shell,"W"..i,w.fixed,w.a,w.b,o) end
		trimRun(w.axis,w.fixed,w.a,w.b,hole,w.side,w.room)
		if w.side2 then trimRun(w.axis,w.fixed,w.a,w.b,hole,-w.side,w.side2) end
		if w.door then doorFrame(w.axis,w.fixed,w.door.at,w.door.w,w.room,w.door.h)
		elseif w.win then window(w.axis,w.fixed,w.win.at,w.win.w,w.room,w.side) end
	end
end

return build
