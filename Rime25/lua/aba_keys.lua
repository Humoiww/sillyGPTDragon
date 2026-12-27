local state=require("aba_context")
return function(key,env)
  local ctx=env.engine.context
  local n=key.keycode
  if n>=97 and n<=122 and not key:release() and not ctx:is_composing() and not ctx:get_option("ascii_mode") then state.begin(ctx) end
  if not key:release() and (n==0xff08 or n==0xffff or n==0xff0d or n==0xff09 or n==0xff1b
      or (n>=0xff50 and n<=0xff57) or key:ctrl() or key:alt()) then
    state.invalidate(ctx)
  end
  if not key:release() and key:ctrl() and n==0xff54 and ctx:is_composing() then
    ctx:set_property("aba_manual",ctx.input)
    ctx:refresh_non_confirmed_composition()
    return 1
  end
  if not key:release() and n~=0xffd5 and ctx:get_property("aba_manual")~="" then
    ctx:set_property("aba_manual","")
  end
  if ctx:is_composing() and not key:release() and not key:ctrl() and not key:alt() and not key:shift() then
    local seg=ctx.composition:back()
    if seg then
      local idx=seg.selected_index
      local second=(n==0x32 or n==0xffb2) and idx<5
      if second or (idx==1 and (n==0x20 or n==0xff0d)) then
        local c=seg:get_candidate_at(1)
        if c and c.type=="aba_pending" then return 1 end
      end
    end
  end
  if n==0xffd5 and ctx:is_composing() then
    if not key:release() then ctx:refresh_non_confirmed_composition() end
    return 1
  end
  local ctrl=n==0xffe3 or n==0xffe4
  local shift=n==0xffe1 or n==0xffe2
  if (ctrl or shift) then
    if key:release() and env.combo then
      env.combo=false
      if ctx:is_composing() then ctx:clear() end
      ctx:set_option("ascii_mode",not ctx:get_option("ascii_mode"))
      return 1
    end
    if not key:release() and ((ctrl and key:shift()) or (shift and key:ctrl())) and not key:alt() then
      env.combo=true
      return 1
    end
  elseif not key:release() then env.combo=false end
  return 2
end
