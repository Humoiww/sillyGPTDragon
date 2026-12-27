const fs=require("fs"),crypto=require("crypto");process.chdir(__dirname)
const data=(f)=>fs.readFileSync(f,"utf8").replace(/^\ufeff/,"").split(/\r?\n/), syll=new Map()
for(const f of ["8105.dict.yaml","base.dict.yaml","custom.tsv"])for(const l of data("../../../Lex24/"+f)){
 let [w,p,c]=l.split("\t");if(!p||!/^[a-z]+( [a-z]+)*$/.test(p)||w.startsWith("#"))continue
 if((syll.get(w)?.[0]??-1)<(+c||1))syll.set(w,[+c||1,p])
}
function pinyin(w){let py=[]
 for(let i=0;i<w.length;){
 let n=Math.min(w.length-i,8);for(;n>0;n--)if(syll.has(w.slice(i,i+n)))break
 if(!n)return ""
 py.push(syll.get(w.slice(i,i+n))[1]);i+=n
 }return py.join(" ")
}
const groups={},seen=new Set()
fs.mkdirSync("out",{recursive:true})
function collect(g,f,score){
 if(!fs.existsSync(f))return
 const items=groups[g]??=new Map()
 for(const raw of data(f)){
  let [w,p]=raw.trim().split(f.includes("acg-chinese")?/ +/:"\t");w=w.trim()
  if(!/^[\u3400-\u9fff]{2,11}$/.test(w)||seen.has(w)||/^(?:分类|模板|用户|文件|模组|讨论|页面|沙盒|消歧义|重定向|帮助|模块)/.test(w))continue
  if(!p||!/^[a-z]+( [a-z]+)*$/.test(p)||p.split(" ").length!==w.length)p=pinyin(w)
  if(!p||p.split(" ").length!==w.length)continue
  seen.add(w);items.set(w,[p,score])
 }
}



for(const {target:f,hash} of JSON.parse(fs.readFileSync("manifest.json","utf8").replace(/^\ufeff/,""))){
 const b=fs.readFileSync(f)
 const digest=hash.startsWith("sha256:")?"sha256:"+crypto.createHash("sha256").update(b).digest("hex"):crypto.createHash("sha1").update("blob "+b.length+"\0").update(b).digest("hex")
 if(digest!==hash)throw Error("bad hash: "+f)
}
for(const fn of fs.readdirSync("raw/GenshinWords").sort())if(fn.endsWith(".txt"))collect("genshin","raw/GenshinWords/"+fn,2600)
collect("arknights","raw/fcitx5-pinyin-arknights/an_all.dict.yaml",1700)
collect("wow","simplified/luna_pinyin.game_wow.dict.yaml",830)
for(const [word,g,w] of [["鬼畜","kichiku",4400],["宅舞","kichiku",2400],["游戏","games",2700],["动画","anime",2500]])collect(g,"raw/acg-chinese-words/"+word+".txt",w)
collect("games","simplified/luna_pinyin.game.dict.yaml",1800)
collect("anime","simplified/luna_pinyin.anime.dict.yaml",1600)
collect("moegirl","raw/mw2fcitx/moegirl.dict.yaml",530)
for(const [g,items] of Object.entries(groups)){
 const sorted=[...items.entries()].sort((a,b)=>a[1][1]-b[1][1]||a[0].localeCompare(b[0],"zh-CN"))
 fs.writeFileSync("out/"+g+".tsv",sorted.map(([w,[p,n]])=>[w,p,n].join("\t")+"\n").join(""))
 console.log(g,items.size,sorted.slice(0,2))
}
