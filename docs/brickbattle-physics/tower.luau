local v=Vector3.new
local w=workspace
local rs=game:GetService("RunService")
local out={}
local probes={}
local function round(x) return math.round(x*1000)/1000 end
local function vec(x) return {round(x.X),round(x.Y),round(x.Z)} end
local function setup(name,center,r,pressure)
 local row={name=name,center=vec(center),radius=r,pressure=pressure,parts={},hits={},frames={}}
 table.insert(out,row)
 local parts={}
 for _,p in w.Doomspires[name]:GetDescendants() do
 if p:IsA("BasePart") and p.Name=="WallBrickLong" and p.Position.Y<19 and (p.Position-center).Magnitude<21 then
 table.insert(parts,p)
 table.insert(row.parts,{vec(p.Position),#p:GetJoints()})
 end end
 local e=Instance.new("Explosion")
 e.Position=center e.BlastRadius=r e.BlastPressure=pressure e.DestroyJointRadiusPercent=1
 e.Hit:Connect(function(p,d) if p:IsDescendantOf(w.Doomspires) or p.Name=="Baseplate" then table.insert(row.hits,{p.Name,round(d),table.find(parts,p) or 0}) end end)
 table.insert(probes,{parts,row,e})
end
setup("BLUE",v(22,1.2,131),4,500000)
setup("GREEN",v(-22,1.2,-131),12,1000000)
setup("YELLOW",v(125,1.2,-23),12,1000000)
setup("RED",v(-131,1.2,22),0,0)
rs.PreSimulation:Wait()
for _,q in probes do if q[2].radius>0 then q[3].Parent=w end end
local t=0
for i=1,60 do
 t+=rs.PostSimulation:Wait()
 if i<=3 or i==6 or i==15 or i==30 or i==60 then
 for _,q in probes do
 local f={round(t)}
 for _,p in q[1] do table.insert(f,{#p:GetJoints(),vec(p.Position),vec(p.AssemblyLinearVelocity),vec(p.AssemblyAngularVelocity),tostring(p.AssemblyRootPart)}) end
 table.insert(q[2].frames,f)
 end end end
return game:GetService("HttpService"):JSONEncode(out)
