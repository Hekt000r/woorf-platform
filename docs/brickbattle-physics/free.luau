local rs=game:GetService("RunService")
local v=Vector3.new
local w=workspace
local probes,exps,out={},{},{}
local function round(x) return math.round(x*10000)/10000 end
local function vec(x) return {round(x.X),round(x.Y),round(x.Z)} end
for i,pressure in {0,100000,250000,500000,1000000,500000,1000000} do
 local center=v(800+i*50,260,0)
 local e=Instance.new("Explosion")
 e.Position=center e.BlastRadius=12 e.BlastPressure=pressure
 table.insert(exps,e)
 local row={pressure=pressure,parts={}}
 table.insert(out,row)
 local function probe(label,offset,size,anchor,collide,query)
 local p=Instance.new("Part")
 p.Size=size p.Position=center+offset p.Anchored=anchor p.CanCollide=collide p.CanQuery=query
 p.Parent=w
 if not anchor then p:SetNetworkOwner(nil) end
 local a={label=label,mass=round(p.Mass),hit=false}
 table.insert(row.parts,a)
 probes[p]=a
 end
 probe("near",v(3,0,0),v(1,1,1),false,true,true)
 probe("far",v(-10,0,0),v(1,1,1),false,true,true)
 probe("large",v(0,0,9),v(2,9.6,12),false,true,true)
 probe("partial",v(0,0,-15),v(2,9.6,12),false,true,true)
 probe("anchor",v(0,8,0),v(1,1,1),true,true,true)
 probe("nocollide",v(0,-8,0),v(1,1,1),true,false,true)
 probe("noquery",v(0,-6,0),v(1,1,1),true,false,false)
 probe("wide",v(0,-11,60),v(10,2,128),true,true,true)
 e.Hit:Connect(function(p,d) if probes[p] then probes[p].hit=round(d) end end)
end
rs.PreSimulation:Wait()
for _,e in exps do e.Parent=w end
for i=1,5 do rs.PostSimulation:Wait() end
for p,a in probes do a.velocity=vec(p.AssemblyLinearVelocity) a.spin=vec(p.AssemblyAngularVelocity) p:Destroy() end
return game:GetService("HttpService"):JSONEncode(out)
