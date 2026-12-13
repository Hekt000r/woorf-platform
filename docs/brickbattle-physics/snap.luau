local v=Vector3.new
local out={}
local items={}
for i,size in {v(2,2,2),v(2,2,20),v(2,2,2),v(2,2,2)} do
 local p=Instance.new("Part") p.Size=size p.Anchored=i~=3 p.Position=v(900+40*i,200,0) p.Parent=workspace
 local q=Instance.new("Part") q.Size=v(2,2,2) q.Position=p.Position+v(8,0,0) q.Parent=workspace
 local j=Instance.new("Snap") j.C0=CFrame.new(8,0,0) j.Part0=p j.Part1=q j.Parent=p
 local e=Instance.new("Explosion") e.BlastRadius=4 e.Position=p.Position e.BlastPressure=500000
 if i==4 then e.DestroyJointRadiusPercent=0 end
 local row={anchored=p.Anchored,size=tostring(size),percent=e.DestroyJointRadiusPercent,hit=false}
 e.Hit:Connect(function(x) if x==p then row.hit=true end end)
 table.insert(out,row) table.insert(items,{p,q,j,e,row})
end
task.wait(.1)
for _,a in items do a[4].Parent=workspace end
task.wait(.2)
for _,a in items do a[5].parentGone=a[3].Parent==nil a[5].joints=#a[1]:GetJoints() a[1]:Destroy() a[2]:Destroy() end
return game:GetService("HttpService"):JSONEncode(out)
