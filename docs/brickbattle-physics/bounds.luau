local v=Vector3.new
local rows={}
local parts={}
local e=Instance.new('Explosion')
e.Position=v(1500,200,0) e.BlastRadius=12 e.BlastPressure=0
for _,length in {2,12,24,32,48,64,128,256,512} do
 local row={length=length,hits={}}
 table.insert(rows,row)
 for _,d in {0,10,12,13,16,18,20,22,24,25,28,30,32,36,40,48,60,100,130} do
 local p=Instance.new("Part") p.Anchored=true p.Size=v(2,2,length) p.Position=e.Position+v(0,0,d) p.Parent=workspace
 parts[p]=row
 end end
e.Hit:Connect(function(p,d) if parts[p] then table.insert(parts[p].hits,d) end end)
e.Parent=workspace task.wait(.2)
for p in parts do p:Destroy() end
for _,r in rows do table.sort(r.hits) end
return game:GetService("HttpService"):JSONEncode(rows)
