// node --max-old-space-size=3500 Lex27/merge.cjs
const fs=require('fs');process.chdir(__dirname)
const read=f=>fs.readFileSync(f,'utf8').replace(/^\uFEFF/,'').split(/\r?\n/)
const write=(f,a)=>fs.writeFileSync(f,a.join('\n')+'\n')
const raw=f=>read('Sources/'+f)
let words=new Map(),keys=new Set(),groups=[],claimed=new Set()
let fixed=read('../Rime25/aba_shortcuts.txt').filter(s=>s&&s[0]!='#')
let priority=new Set(fixed.map(s=>s.split('\t')[0]))
const base=read('../Rime25/aba_pinyin.dict.yaml').filter(l=>l[0]!='#'&&l.includes('\t')&&!priority.has(l.split('\t')[0]))
for(const line of base){
 const [w,p,n]=line.split('\t')
 if(!words.has(w)||words.get(w)[0]<+n)words.set(w,[+n,p])
}
write('core.tsv',base);console.log("core",base.length)
const auto=w=>{
 let p=[]
 for(let i=0;i<w.length;){
  let len=Math.min(8,w.length-i)
  while(len>0&&!words.has(w.slice(i,i+len)))len--
  if(!len)return ''
  p.push(words.get(w.slice(i,i+len))[1]);i+=len
 }
 return p.join(" ")
}
const norm=s=>s.toLowerCase().replace(/[üǖǘǚǜ]/g,'v').normalize("NFD").replace(/\p{M}/gu,"").trim().replace(/\s+/g,' ')
function group(id,name,desc,on,lines,defaultWt=600){
 const isKey=id.startsWith("key_"),out=[]
 for(const s of lines){
  if(!s||s.startsWith('#'))continue
  let [w,p,n]=s.split('\t')
  w=w.trim()
  if(!/^[\u3400-\u9fff]{2,20}$/.test(w)||!p)continue
  p=norm(p)
  if(isKey){
   if(!/^[a-z]{3,16}$/.test(p)||keys.has(w+' '+p))continue
   keys.add(w+' '+p)
  }else{
   if(words.has(w)||claimed.has(w)||priority.has(w))continue
   if(/^\d+$/.test(p))p=auto(w)
   if(!/^[a-z]+( [a-z]+)+$/.test(p)||p.split(' ').length!==w.length)continue
   claimed.add(w)
  }
  out.push([w,p,Math.min(60000,Math.max(1,parseInt(n)||defaultWt))].join('\t'))
 }
 if(!out.length)return
 write(id+'.tsv',out)
 groups.push([id,name,desc,out.length,+on].join('\t'));console.log(id,out.length,out[0].split('\t')[0])
}
group('key_slang','流行简码','yyds、xswl、awsl、yjsl 等快捷短语',1,raw('webwords/abbr.tsv').filter(s=>!s.match(/妈|逼|我操|我日|草泥马|你爹|他娘/)))
group('key_spicy','直球简码','wdnmd 等多种写法，含粗口',1,fixed.concat(raw('webwords/abbr.tsv').filter(s=>s.match(/妈|逼|我操|我日|草泥马|你爹|他娘/))))
const comms=read('comms.txt').join(' ').trim().split(/\s+/).map(w=>w+'\t'+auto(w)+'\t7000')
group('comms','开黑与报点','搜打撤、射击、团战、排位、抽卡与副本',1,comms)
const specialist=new Set(['genshin','arknights'].flatMap(id=>raw('games/out/'+id+'.tsv').map(l=>l.split('\t')[0])))
for(const [id,n,d] of [['bili','B 站弹幕','一键三连、弹幕互动、视频区常用语'],['abstract','抽象语录','口头禅、整活、复读与调侃'],['slang','网络黑话','社区热梗、社交用语，含少量粗口']])group(id,n,d,1,raw('webwords/'+id+'.tsv').filter(l=>!specialist.has(l.split('\t')[0])))
group('hot','热词补充','白霜拼音的网络热门用语快照',1,raw('hot.yaml').filter(l=>!specialist.has(l.split('\t')[0])),1800)
for(const [id,n,d,on] of [
 ['kichiku','鬼畜与宅舞','鬼畜素材、舞见及曲目名称',1],
 ['games','游戏综合','游戏名、人物、道具、玩家用语',1],
 ['genshin','原神','角色、地名、装备与技能',1],
 ['arknights','明日方舟','干员、关卡与材料 · 非商用',1],
 ['anime','动漫综合','作品、角色及动画相关名词',1],
 ['wow','魔兽世界','地图、任务、物品与副本',0],
 ['moegirl','萌娘百科','二次元条目标题补充 · 非商用',0]
])group(id,n,d,on,raw('games/out/'+id+'.tsv'))
group('dialect','方言俚语','地方口语、俗语和地域表达',1,raw('fangyan.yaml'))
group('key_daily','日常长简拼','万象高频短语简码，三键起，可能改变首选',0,raw('abbrev.yaml').filter(s=>{
 let [w,p]=s.split('\t')
 if(!p||p.length<3||p==='wdnmd')return false
 let py=auto(w);return py&&py.split(" ").map(a=>a[0]).join("")===p
}).map((s,i)=>s+'\t'+Math.max(1,50000-i)))
for(const [id,n,d,files] of [
 ['tech','程序与信息技术','开发、运维和计算机术语',['IT.txt']],
 ['artist','演艺与人物','影视艺人、历史人物及名人',['yiren.yaml','mingren.yaml']],
 ['life','美食和汽车','菜品、食材、车型和汽车术语',['food.txt','car.txt']],
 ['culture','诗句与成语','常用诗句、俗语和成语',['poem.txt','chengyu.txt']],
 ['law','法律术语','法律文书与司法专业用语',['law.txt']],
 ['place','行政地名','省市、区县、乡镇和街道',['diming.yaml']],
 ['science','化学与物种','化学名词、植物与动物学名',['huaxue.yaml','wuzhong.yaml']],
 ['medical','医学与药名','医学词汇及药品名称',['yixue.yaml','yaopin.yaml']],
 ['extended','雾凇扩展','长尾多字词、日常表达与较冷门的专名',['ext.dict.yaml']]
])group(id,n,d,0,files.flatMap(raw))
groups.splice(9,0,['titles','游戏长标题与别名','终末地、丝之歌等系列全称与容错读音',read('../Lex28/terms.tsv').filter(Boolean).length,1].join('\t'))
write('groups.tsv',groups)
for(const state of [1,0])console.log(state?'on':'off',groups.reduce((s,row)=>+row.split('\t')[4]===state?s+Number(row.split('\t')[3]):s,0))
