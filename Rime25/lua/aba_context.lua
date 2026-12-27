-- Local particle scores. Keep only the class scores, never the committed text.
local evidence=require("aba_evidence")
local function words(s)
  local out={}
  for w in s:gmatch("%S+") do out[w]=true end
  return out
end
local manner=words("勤快 勤奋 认真 仔细 努力 轻轻 小心 迅速 及时 反复 热情 轻声 大声 悄悄 默默 飞快 开心 高兴 用力 急忙 自信 大胆 耐心 专心 细心 冷静 慢慢 快速 积极 使劲 拼命 不断 快乐 不停 安静 静静 偷偷 轻松 坚定 温柔 猛烈 突然 紧紧 好好 乖乖 狠狠 迅猛 轻快 诚恳 清晰 深深 清楚 拼死 赶紧 流畅 仔仔细细 开开心心 认认真真 慌慌张张 兴高采烈 小心翼翼")
local verb=words("跑 走 跳 飞 写 唱 说 讲 画 干 吃 睡 笑 哭 游 骑 跑步 跳舞 表现 发挥 处理 学 做 长 变 玩 忙 急 累 热 冷 饿 疼 快 慢 美 气 乐 摔 打 爬 学习 完成 配合 照顾 过")
local possess=words("我 你 他 她 它 我们 你们 他们 她们 它们 大家 自己 谁 这个 那个 这些 那些 今天 昨天 明天 现在 以后 以前 这里 那里 别人 朋友 老师 同学 龙娘 阿巴龙 游戏 软件 手机 电脑 代码 项目 版本 模型 系统 文件 公司 中国 北京 世界 工作 喜欢 想要 看见 知道")
local object=words("人 人们 人儿 同学 朋友 孩子 老师 学生 样子 时候 东西 事情 方法 声音 速度 名字 代码 意思 样貌 样式 方式 地方 原因 结果 文件 时间 问题 话 那个 这个 重要性 水平 动作 工作量 龙 龙娘 小猫 一天")
local action=words("工作 学习 说 说话 走 走路 跑 走开 跑步 跳 飞 看 笑 笑了 笑着 哭 观察 回答 敲门 做 做事 打开 关上 处理 检查 练习 写 写字 整理 干活 干 点头 听 思考 解释 读 读书 发现 完成 参加 前进 生活 睡觉 吃饭 站起来 说出 冲过去 抚摸")
local result=words("好 好看 不错 不好 快 慢 很 太 真 多 少 对 棒 厉害 清楚 漂亮 明白 舒服 高 远 极了 完 美 极 快了 动 起 来 出 不 是 怎么样 好快 好慢 飞快 认真 清晰")
local function enabled()
  local f=io.open((os.getenv("APPDATA") or "")..[[\Rime\aba_context32.off]],"r")
  if not f then return true end
  local line=f:read("*l");f:close();return line~="off"
end
local function score(text)
  text=text:gsub("[ \t]+$","")
  if text:match("[%w_]$") then return {10,0,0} end
  local n=utf8.len(text)
  if not n then return end
  for len=math.min(5,n),1,-1 do
    local s=text:sub(utf8.offset(text,-len))
    local e=evidence[s]
    if manner[s] then return {3,9,1} end
    if possess[s] then return {10,0,0} end
    if e then
      local a,b,c=math.log(1+e[1]),math.log(1+e[2]),math.log(1+e[3])
      return {3+a*.55,b>0 and 2+b*.64 or 0,c>0 and 1+c*.64 or 0}
    end
    -- Single-character verb hints are unsafe inside nouns such as 电脑游戏 or 小说.
    if verb[s] and (n==len or len>=2 or (n==2 and possess[text:sub(1,3)])) then return {3,0,9} end
  end
end
local function prefix(set,s)
  local n=utf8.len(s) or 0
  for len=math.min(4,n),1,-1 do if set[s:sub(1,len*3)] then return true end end
end
local particles={"的","地","得"}
local function rank(q,right)
  local a={q[1],q[2],q[3]}
  if right~="" then
    if prefix(object,right) then a[1]=a[1]+15
    elseif a[3]>0 and prefix(result,right) then a[3]=a[3]+13
    elseif a[2]>0 and prefix(action,right) then a[2]=a[2]+13
    else return end
  end
  local order={1,2,3}
  table.sort(order,function(i,j) return a[i]>a[j] or a[i]==a[j] and i<j end)
  return particles[order[1]],particles[order[2]]
end
local function focus()
  local p=io.open([[\\.\pipe\AbaNestFocus32]],"rb")
  if not p then return nil end
  local tag=p:read("*l");p:close()
  if tag and #tag==32 then return tag end
end
local lm=require("aba_lm33")
local M={}
local previousField,previousWhen=nil,0
local epoch=0
function M.invalidate(ctx)
  epoch=epoch+1;previousField=nil
  pcall(function() ctx.commit_history:clear() end)
end
function M.begin(ctx)
  if not previousField or os.time()-previousWhen>15 or focus()~=previousField then
    M.invalidate(ctx)
  end
end
function M.init(env)
  local ctx=env.engine.context
  env.watch=ctx.commit_notifier:connect(function(c)
    local s=c:get_commit_text()
    if s:match("^[ \t]+$") then return end
    env.enabled=enabled()
    if env.enabled then lm.learn(c.input:gsub("'",""),s) end
    env.scores=env.enabled and score(s) or nil
    env.field=env.enabled and focus() or nil
    local n=utf8.len(s) or 0
    env.tail=n>0 and s:sub(utf8.offset(s,-math.min(n,4))) or ""
    if not env.tail:match("^[\228-\233\128-\191]+$") then env.tail="" end
    previousField,previousWhen=env.field,os.time()
    env.when=os.time()
    env.epoch=epoch
  end)
end
function M.fini(env)
  if env.watch then env.watch:disconnect() end
end
function M.pick(c,env)
  local ctx=env.engine.context
  local code=ctx.input:gsub("'","")
  if c.start~=0 or c._end~=#ctx.input or c.type=="completion" or #code<2 or ctx.caret_pos~=#ctx.input or ctx:get_property("aba_manual")==ctx.input or not enabled() then return false end
  local live=env.epoch==epoch and env.when and os.time()-env.when<=15 and env.field and env.field==previousField
  local a,b=lm.rerank(c,code,live and env.tail or "")
  if a then
    local function item(text)
      if text==c.text then return c end
      return Candidate("aba_local",0,#ctx.input,text,"")
    end
    return {item(a),item(b)},{[a]=true,[b]=true}
  end
  if not code:find("de",1,true) then return false end
  local seen,ordered={},{}
      local left,orig,right="",nil,""
      local q=nil
      if c.start==0 and c._end==#ctx.input and c.type~="completion" then
        if code:sub(1,2)=="de" and live then
          q=env.scores;orig=c.text:sub(1,3);right=c.text:sub(4)
        elseif #code>2 then
          for _,ch in ipairs(particles) do
            local l,r=c.text:match("^(.+)"..ch.."(.*)$")
            if l and ((r=="" and code:sub(-2)=="de") or (r~="" and code:find("de",2,true) and not code:find("di",1,true))) then
              left,orig,right=l,ch,r;q=score(l);break
            end
          end
        end
      end
      if q and (orig=="的" or orig=="地" or orig=="得") then
        local best,second=rank(q,right)
        if best then
          local function emit(w)
            local text=left..w..right
            if not seen[text] then
              seen[text]=true
              ordered[#ordered+1]=text==c.text and c or Candidate("aba_particle",0,#ctx.input,text,"")
            end
          end
          emit(best)
          if code=="de" then
            emit(second)
            for _,ch in ipairs(particles) do emit(ch) end
          elseif orig~=best then emit(orig) end
        end
      end
  if #ordered>0 then return ordered,seen end
end
return M
