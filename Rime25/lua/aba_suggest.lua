-- Only an unresolved composition crosses the bridge. Never send surrounding text.
local sensitive={"密码","验证码","账号","住址","身份证","病历","银行卡","私钥","密钥","邮箱","手机号","订单","患者","电话"}
local function eligible(c,code,manual)
  if #code<3 or #code>80 or not code:match("^[a-z]+$") then return false end
  for _,term in ipairs(sensitive) do if c.text:find(term,1,true) then return false end end
  for _,term in ipairs({"mima","yanzhengma","shenfenzheng","yinhangka","shoujihao","siyao","miyao","zhanghao","youxiang","password","token","secret","apikey","passwd"}) do
    if code:find(term,1,true) then return false end
  end
  if manual then return true end
  local n=utf8.len(c.text) or 0
  if #code<4 then return false end
  if c.type=="user_phrase" then return n>=3 and #code>=6 end
  if c.type=="sentence" then return n>=3 or #code>=7 end
  if c.type=="completion" or c._end<#code then return #code>=5 end
  -- A whole local phrase or an explicit abbreviation is already a confident hit.
  return false
end
local function cancel()
  local p=io.open([[\\.\pipe\AbaNestSuggest25]],"r+b")
  if p then p:write("-\n");p:close() end
end
local function lookup(code,manual)
  local pipe=io.open([[\\.\pipe\AbaNestSuggest25]],"r+b")
  if not pipe then return nil,false end
  pipe:setvbuf("no")
  pipe:write((manual and "!" or "")..code.."\n")
  pipe:close()
  local reply=io.open([[\\.\pipe\AbaNestReply25]],"rb")
  if not reply then return nil,true end
  local s=reply:read("*l")
  reply:close()
  if s and #s<=204 then
    local key,text=s:match("^([a-z]+)\t(.+)$")
    if key==code then return text,true end
  end
  return nil,true
end
local guide=require("aba_context")
local fuzzy=require("aba_fuzzy34")
local function suggest(input,env)
  local ctx=env.engine.context
  local raw=ctx.input
  local code=raw:gsub("'","")
  local manual=ctx:get_property("aba_manual")==raw and raw~=""
  local slot,extra,second,seen
  env.fuzzy=nil
  local m,used,pos,idx=nil,{},0,1
  local function push(c)
    if c._end==#raw and c.text~="" then
      if used[c.text] then return end
      used[c.text]=true
      if m and m.found[c.text] and not m.exact[c.text] and c.type~="aba_fuzzy" then
        c=Candidate("aba_fuzzy",0,#raw,c.text,m.found[c.text].hint)
      end
    end
    pos=pos+1
    yield(c)
  end
  local function insert()
    while m and idx<=math.min(#m.list,10) do
      local r=m.list[idx];idx=idx+1
      if not used[r.text] then push(Candidate("aba_fuzzy",0,#raw,r.text,r.hint));return end
    end
  end
  local function emit(c)
    if m and pos>=m.at-1 and idx<=#m.list and (pos<5 or pos%2==1) then insert() end
    push(c)
  end
  local i=0
  for c in input:iter() do
    i=i+1
    if i==1 then
      local chosen
      chosen,seen=guide.pick(c,env)
      if (not chosen or (chosen[1].type=="aba_local" and utf8.len(c.text)>=5)) and c.start==0 and ctx.caret_pos==#raw and eligible(c,code,manual) then
        local ok,result,connected=pcall(lookup,code,manual and env.manual~=raw)
        if env.code~=raw or env.word~=c.text or manual and not env.manual then
          env.code,env.word,env.reserve,env.extra=raw,c.text,ok and connected,nil
        end
        env.manual=manual and raw or nil
        if result and ok then env.extra=result end
        slot=env.reserve
        extra=env.extra
        if extra=="-" or extra==c.text or (chosen and extra==chosen[1].text) then slot=false end
      elseif env.code then
        env.code,env.word,env.reserve,env.extra,env.manual=nil,nil,nil,nil,nil
        pcall(cancel)
      end
      if c.start==0 and ctx.caret_pos==#raw and not manual then
        local ok,res=pcall(fuzzy.rank,raw,c,chosen)
        if ok then m=res;env.fuzzy=m end
      end
      local original=chosen and chosen[1] or c
      if m and m.first then
        if extra==m.list[1].text then slot=false end
        insert()
      else push(original) end
      if slot then
        if extra then push(Candidate("suggest",0,#raw,extra,"✦"))
        else push(Candidate("aba_pending",0,#raw,"",string.rep("　",math.min(10,utf8.len(c.text)+1)))) end
      end
      if m and m.first then push(original) end
      if chosen then for j=2,#chosen do push(chosen[j]) end end
    elseif seen and seen[c.text] and c._end==#raw then -- already ranked
    elseif slot and not seen and i==2 then second=c
    else
      if slot and i==6 and second and second.text~=extra then emit(second);second=nil end
      if not slot or c.text~=extra then emit(c)
      elseif second and second.text~=extra then emit(second);second=nil end
    end
  end
  if second and second.text~=extra then emit(second) end
  while m and idx<=math.min(10,#m.list) do insert() end
end
return {init=function(env) guide.init(env);fuzzy.attach(env) end,func=suggest,
  fini=function(env) if env.fuzzyWatch then env.fuzzyWatch:disconnect() end;guide.fini(env) end}
