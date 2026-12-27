-- Local, whole-word matching. Skeleton is a coarse index only.
local root=(os.getenv("APPDATA") or "")..[[\Rime\]]
local function read(name)
  local f=io.open(root..name,"rb")
  if f then local s=f:read(16384); f:close();return s end
end
local cache,num={},0
local function rows(k)
  if cache[k] then return cache[k] end
  local f=io.open(root.."aba34.dat","rb")
  if not f then return end
  local h=0
  for i=1,#k do h=(h*131+k:byte(i))%65536 end
  f:seek("set",h*4)
  local index=f:read(8)
  if not index or #index~=8 then f:close();return end
  local a,b=string.unpack("<I4I4",index)
  if b<=a or b-a>131072 then f:close();return end
  f:seek("set",262148+a)
  local data="\n"..(f:read(b-a) or "")
  f:close()
  local _,j=data:find("\n"..k.."\t",1,true)
  if not j then return end
  local s=data:match("([^\n]+)",j+1)
  if num>=512 then cache,num={},0 end
  cache[k]=s;num=num+1
  return s
end
local heads={z="zh",zh="z",c="ch",ch="c",s="sh",sh="s",n="l",l="n"}
local flags={z=1,c=2,s=3,n=9,l=9,an=4,en=5,["in"]=6,ian=7,uan=8}
local function align(py,raw,enabled)
  local syl={}
  for s in py:gmatch("[a-z]+") do syl[#syl+1]=s end
  local function walk(i,p)
    if i>#syl then if p>#raw then return 0,"" end; return end
    local s=syl[i]
    local head=s:match("^[zcs]h?") or s:match("^[nl]")
    local tail=s:match("[iu]?ang?$") or s:match("eng?$") or s:match("ing?$")
    local hs=head and enabled(flags[head:sub(1,1)])
    local ts=tail and enabled(flags[(tail:gsub("g$",""))])
    local best,hint
    for mask=0,3 do
      local h,t=mask%2==1,mask>=2
      if (not h or hs) and (not t or ts) then
        local form=s
        if h then form=heads[head]..form:sub(#head+1) end
        if t then form=form:sub(-1)=="g" and form:sub(1,-2) or form.."g" end
        local q=p+#form
        if raw:sub(p,q-1)==form then
          if raw:sub(q,q)=="'" then q=q+1 end
          local n,rest=walk(i+1,q)
          if n then
            n=n+(h and 1 or 0)+(t and 1 or 0)
            if not best or n<best then
              best=n;hint=mask==0 and rest or s..(rest=="" and "" or " "..rest)
            end
          end
        end
      end
    end
    return best,hint
  end
  return walk(1,1)
end
local pref="aba34.pref"
local function id(code,w)
  local k=code.."/"..w
  local x=7
  for i=1,#k do x=(x*131+k:byte(i))&0x7fffffffffffffff end
  return tostring(x)
end
local function rank(raw,c,chosen)
  if #raw<2 or #raw>54 or raw:find("[^a-z']") or raw:sub(-1)=="'" then return end
  local code=raw:gsub("'","")
  if not code:find("[zcsnl]") then return end
  local opts=read("aba34.cfg") or "111111110"
  if not opts:find("1") then return end
  local function on(i) return i and opts:sub(i,i)=="1" end
  local k=code:gsub("([zcs])h","%1"):gsub("ng+","n"):gsub("l","n")
  local data=rows(k)
  if not data then return end
  local history=read(pref) or ""
  local exact,base,found,parsed={},0,{},{}
  for w,py,f in data:gmatch("([^:|]+):([^:|]+):(%d+)") do
    if not parsed[py] then parsed[py]={align(py,raw,on)} end
    local edits,hint=table.unpack(parsed[py])
    f=tonumber(f)
    if edits==0 then exact[w]=true;base=math.max(base,f)
    elseif edits and edits<=5 and f>=10 then
      local key=id(code,w)
      local votes=tonumber(history:match("\n"..key.." (%d)")) or 0
      local score=math.log(1+f)-0.90*edits+math.min(votes,3)*1.65
      local prev=found[w]
      if not prev or score>prev.score then
        found[w]={text=w,hint="("..hint..")",score=score,votes=votes,key=key,f=f,edits=edits}
      end
    end
  end
  local list={}
  for w,r in pairs(found) do if not exact[w] then list[#list+1]=r end end
  if #list==0 then return end
  table.sort(list,function(a,b) if a.score==b.score then return a.text<b.text end;return a.score>b.score end)
  local top=list[1]
  local single=utf8.len(top.text)==1
  local protect=chosen or (c.type=="user_phrase" and top.votes==0) or c.type=="aba_shortcuts" or c.type=="table"
  local strong=top.score>math.log(1+base)+0.65 and (top.votes>0 or top.f>=15000)
  local first=not protect and not single and strong and (base<10000 or top.votes>0)
    and (base>0 or c.type=="sentence" or c.type=="completion" or c._end<#raw or c.text==top.text or top.votes>0)
  return {list=list,original=c.text,first=first,at=single and 4 or (base>=100000 and top.votes==0 and 3 or 2),raw=raw,found=found,exact=exact}
end
local function attach(env)
  env.fuzzyWatch=env.engine.context.commit_notifier:connect(function(c)
    local m=env.fuzzy
    env.fuzzy=nil
    if not m or m.raw~=c.input then return end
    local w=c:get_commit_text()
    local item=m.found[w]
    -- Count a deliberate choice, never reinforce our own automatic first place.
    if m.first and w==m.list[1].text then return end
    local old=read(pref) or ""
    local body=old
    if m.first and m.list[1].votes>0 and w==m.original then
      body=body:gsub("\n"..m.list[1].key.." %d","")
    elseif item and not m.exact[w] then
      local key=item.key
      local n=tonumber(old:match("\n"..key.." (%d)")) or 0
      if n>=3 then return end
      body="\n"..key.." "..(n+1)..old:gsub("\n"..key.." %d","")
    else return end
    local f=io.open(root..pref,"wb")
    if f then f:write((body:sub(1,8192):gsub("\n%d*$","")));f:close() end
  end)
end
return {rank=rank,attach=attach}
