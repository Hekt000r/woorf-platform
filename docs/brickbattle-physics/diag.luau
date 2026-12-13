local v=Vector3.new
local rows={}
local parts={}
for _,radius in {4,12} do
local e=Instance.new('Explosion')
e.Position=v(1500,200,0) e.BlastRadius=radius e.BlastPressure=0
for _,length in {v(2,9.6,12),v(2,2,15.7),v(1,1,15.99),v(1,1,16),v(10,10,10),v(9,9,9),v(2,2,47.9),v(2,2,48),v(30,30,30)} do
 local row={radius=radius,size=tostring(length),hits={}}
 table.insert(rows,row)
 for _,d in {0} do
 local p=Instance.new("Part") p.Anchored=true p.Size=length p.Position=e.Position+v(0,0,d) p.Parent=workspace
 parts[p]=row
 end end
e.Hit:Connect(function(p,d) if parts[p] then table.insert(parts[p].hits,d) end end)
e.Parent=workspace task.wait(.2)
for p in parts do p:Destroy() end
table.clear(parts) end for _,r in rows do table.sort(r.hits) end
return game:GetService("HttpService"):JSONEncode(rows)
