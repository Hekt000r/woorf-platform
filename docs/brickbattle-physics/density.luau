local rs=game:GetService("RunService")
local v=Vector3.new
local w=workspace
local probes,exps,out={},{},{}
local function round(x) return math.round(x*10000)/10000 end
local function vec(x) return {round(x.X),round(x.Y),round(x.Z)} end
for i,pressure in {500000,500000,500000,500000,500000,500000,500000} do
 local center=v(800+i*50,260,0)
 local e=Instance.new("Explosion")
 e.Position=center e.BlastRadius=12 e.BlastPressure=pressure
 table.insert(exps,e)
 local row={pressure=pressure,parts={}}
 table.insert(out,row)
 local function probe(label,offset,size,anchor,collide,query)
 local p=Instance.new("Part")
 p.Size=size p.Position=center+offset p.Anchored=anchor p.CanCollide=collide p.CanQuery=query
 p.CustomPhysicalProperties=PhysicalProperties.new(({0.35,0.7,1.4,2.8,5.6,7,10})[i],0.3,0.5) p.Parent=w
 if not anchor then p:SetNetworkOwner(nil) end
 local a={label=label,mass=round(p.Mass),hit=false}
 table.insert(row.parts,a)
 probes[p]=a
 end
 local size=({v(1,1,1),v(2,2,2),v(4,4,4),v(2,9.6,12),v(2,9.6,4),v(1,2,3),v(1,1,4)})[i]
 size=v(2,9.6,12) row.size=vec(size)
 probe("x",v(10,0,0),size,false,true,true)
 probe("y",v(0,10,0),size,false,true,true)
 probe("z",v(0,0,10),size,false,true,true)
 e.Hit:Connect(function(p,d) if probes[p] then probes[p].hit=round(d) end end)
end
rs.PreSimulation:Wait()
for _,e in exps do e.Parent=w end
for i=1,5 do rs.PostSimulation:Wait() end
for p,a in probes do a.velocity=vec(p.AssemblyLinearVelocity) a.spin=vec(p.AssemblyAngularVelocity) p:Destroy() end
return game:GetService("HttpService"):JSONEncode(out)
