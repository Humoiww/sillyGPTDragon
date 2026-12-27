-- Bounded lookup of contrastive local n-gram scores. No network or document access.
local root=(os.getenv("APPDATA") or "")..[[\Rime\]]
local path=root.."aba33.dat"
local file,cache,count=nil,{},0
local function get(k)
  if cache[k]~=nil then return cache[k] end
  if not file then file=io.open(path,"rb") end
  if not file then return end
  local h=0
  for i=1,#k do h=(h*131+k:byte(i))%8192 end
  file:seek("set",h*4)
  local index=file:read(8)
  if not index or #index~=8 then return end
  local a,b=string.unpack("<I4I4",index)
  if b<=a or b-a>65536 then return end
  file:seek("set",32772+a)
  local block="\n"..(file:read(b-a) or "")
  local _,j=block:find("\n"..k.."\t",1,true)
  local val=j and block:match("([^\n]+)",j+1) or false
  if count>=2048 then cache={};count=0 end
  -- Do not retain the user's unmatched strings.
  if val then cache[k]=val;count=count+1 end
  return val
end
local function guess(left,right,py,n,allowLex)
  local past,best=0,nil
  for _,side in ipairs({"L","R"}) do
    local src=side=="L" and left or right
    for l=math.min(4,#src//3),1,-1 do
      local token=side=="L" and src:sub(-3*l) or src:sub(1,3*l)
      local v=get(side..token..":"..py.."/"..n)
      if v then
        local w,m,kind=v:match("^(%S+) (%d+) (%d)$")
        if w and (allowLex or kind=="2") then
          local score=tonumber(m)+l*105+tonumber(kind)*130
          if score>past then best=w;past=score end
          break
        end
      end
    end
  end
  return best,past
end
local aliases={zhanghao={"账号","帐号"},zhanghu={"账户","帐户"}}
local function personal(code)
  local t=aliases[code]
  if not t then return end
  local f=io.open(root.."aba_"..code..".pref","r")
  local index=f and tonumber(f:read("*l")) or 1
  if f then f:close() end
  if index==2 then return t[2],t[1] end
  return t[1],t[2]
end
local function learn(code,text)
  local t=aliases[code]
  if not t or (text~=t[1] and text~=t[2]) or personal(code)==text then return end
  local f=io.open(root.."aba_"..code..".pref","w")
  if f then f:write(text==t[1] and "1" or "2");f:close() end
end
local function rerank(c,code,left)
  local s=c.text
  local a,b=personal(code)
  if a and (s==a or s==b) then return a,b end
  local n=utf8.len(s)
  if not n or n>28 or #s~=3*n or #code<2*n then return end
  for _,cp in utf8.codes(s) do if cp<0x3400 or cp>0x9fff then return end end
  local score,alt=0,nil
  -- Exact spelling and equal-length alternatives only. Protect unrelated
  -- completions, initials, user shortcuts and partial segment selections.
  for i=1,n do
    for len=math.min(3,n-i+1),1,-1 do
      local j=i+len-1
      local part=s:sub(i*3-2,j*3)
      local py=get("P"..part)
      if py and py~="de" and ((i==1 and code:sub(1,#py)==py) or (j==n and code:sub(-#py)==py) or
         (i>1 and j<n and code:find(py,2,true))) then
        local before,after=s:sub(1,i*3-3),s:sub(j*3+1)
        local cross=i==1 and left~="" and j==n
        local prospect,strength=guess(left..before,after,py,len,cross)
        if prospect and prospect~=part and strength>score and (cross or strength>450) then
          score=strength;alt=before..prospect..after
        end
      end
    end
  end
  if alt then return alt,s end
end
local function rank(...)
  local ok,a,b=pcall(rerank,...)
  if file then file:close();file=nil end
  if ok then return a,b end
end
return {rerank=rank,learn=learn}
