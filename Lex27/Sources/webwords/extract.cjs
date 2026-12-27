// Node 20+. Build only local, licensed source snapshots. No downloads.
const fs=require('fs'),crypto=require('crypto');
process.chdir(__dirname);
const md='./raw/chinese-meme-dict/';
const source=require(md+'data/memes.json');
if(source.license!=='CC-BY-4.0'||source.entries.length!==10808)throw Error('unexpected source');
const tree=require('./chinese-meme-dict.tree.json');
for(let file of ['data/memes.json','LICENSE','ATTRIBUTION.md','README.md']){
 const data=fs.readFileSync(md+file);
 const h=crypto.createHash('sha1').update('blob '+data.length+'\0').update(data).digest('hex');
 if(h!==tree.tree.find(x=>x.path===file).sha)throw Error(file);
}
const lex=new Map(),origin=new Set();
for(let file of ['8105.dict.yaml','base.dict.yaml']){
 for(const l of fs.readFileSync('../../../Lex24/'+file,'utf8').split(/\r?\n/)){
   let [w,p,s]=l.split('\t');
   if(!p||!/^[a-z]+( [a-z]+)*$/.test(p)||w.length!==p.split(' ').length)continue;
   origin.add(w);
   s=+s||1;
   if(!lex.has(w)||lex.get(w)[1]<s)lex.set(w,[p,s]);
 }
}
const override={
 '哈基米':'ha ji mi','蚌埠住了':'beng bu zhu le','蚌埠住':'beng bu zhu','一键三连':'yi jian san lian','鬼畜':'gui chu','弹幕':'dan mu','绷不住':'beng bu zhu','绷不住了':'beng bu zhu le','家人们':'jia ren men','二次元':'er ci yuan','爷青回':'ye qing hui','好家伙':'hao jia huo','真香':'zhen xiang','你干嘛':'ni gan ma','你干嘛哎哟':'ni gan ma ai yo','好耶':'hao ye','我裂开了':'wo lie kai le','我服了':'wo fu le','懂得都懂':'dong de dou dong','啊我死了':'a wo si le','我真的会谢':'wo zhen de hui xie','磕死我了':'ke si wo le','笑死我了':'xiao si wo le','给力':'gei li','一眼丁真':'yi yan ding zhen','绝绝子':'jue jue zi','单推':'dan tui','大会员':'da hui yuan','原来如此':'yuan lai ru ci','什么':'shen me','这里':'zhe li','这么':'zhe me','这样':'zhe yang','怎么':'zen me','为啥':'wei sha','了':'le','吗':'ma','吧':'ba','的':'de','似的':'shi de','啊':'a','得':'de','地球':'di qiu','行不行':'xing bu xing','看不懂':'kan bu dong','真有你的':'zhen you ni de','炫耀':'xuan yao','我去':'wo qu','重生':'chong sheng','谁':'shei','寄了':'ji le','坏了':'huai le','打工人':'da gong ren','乐子人':'le zi ren','混剪':'hun jian','别急':'bie ji','吃瓜':'chi gua','一骑绝尘':'yi qi jue chen','我直接好家伙':'wo zhi jie hao jia huo','泪目':'lei mu','干饭人':'gan fan ren','爱了爱了':'ai le ai le','破防了':'po fang le','啥':'sha','抽象':'chou xiang','觉醒':'jue xing','好好好':'hao hao hao','前方高能':'qian fang gao neng'
};
for(const [x,y] of Object.entries(override))lex.set(x,[y,500001]);
function pinyin(w){
 const scores=Array(w.length+1).fill(-1e9),py=[];scores[0]=0;py[0]='';
 for(let end=1;end<=w.length;end++){
  for(let i=Math.max(0,end-12);i<end;i++){
   const sub=w.slice(i,end);const pair=lex.get(sub);
   if(!pair||!py[i]&&i)continue;
   const weight=scores[i]+Math.log(1+pair[1])-(sub.length===1?21:17)+(override[sub]?2:0);
   if(weight>scores[end]){scores[end]=weight;py[end]=(py[i]+' '+pair[0]).trim()}
  }
 }
 return (override[w]||py[w.length])?.split(' ').map((s,i)=>w[i]==='血'?'xue':s==='zhei'?'zhe':s).join(' ');
}
const buckets={bili:new Map(),slang:new Map(),abstract:new Map(),abbr:new Map()};
const desc={},bad=[];
const manual={
 bili:'一键三连 三连支持 一键三连了 下次一定 这次一定 三连了 三连了三连了 白嫖怪 白嫖党 投币收藏 已投币 已三连 前方高能 全程高能 高能预警 正片开始 梦开始的地方 进度条君 进度条危 进度条撑住 空降成功 空降指挥部 空降坐标 课代表来了 弹幕护体 弹幕礼仪 弹幕大神 前方核能 这谁顶得住啊 名场面打卡 欢迎回来 爷青回 爷青结 我还能再看一遍 你币有了 你号没了 你人还怪好的哩 看番 追番 搞笑区 鬼畜区 鬼畜调教 生活区 科技区 知识区 动画区 百大创作 百大阿婆主 阿婆主 肝帝 镇站之宝 每日一遍 防止抑郁 文艺复兴 野生字幕君 野生翻译君 传送门已开 此生无悔入华夏 空耳大师 新人报道 大型纪录片 节目效果爆炸 这是我能免费看的吗 这波必须三连 两枚硬币 我在现场 青春回来了 请配合弹幕食用 建议反复观看 真正的粉丝 视频已缓存',
 abstract:'抽象中的抽象 抽象派艺术家 太抽象了 不是哥们 不是哥们儿 哥们你谁啊 我嘞个豆 我嘞个去 我嘞个骚刚 我真绷不住了 遥遥领先 绷不住了 绷不住 辣么大一个 蚌埠住了 抱一丝 我真的会谢 呜呜呜呜 嘿嘿嘿嘿嘿嘿 喵喵喵 哈基米 哈基米南北绿豆 阿巴阿巴 蒜鸟蒜鸟 包的牢弟 包的兄弟 包的包的 我不道啊 道理我都懂 这合理吗 啊对对对 听君一席话如听一席话 你搁这搁这呢 我直接一个好家伙 说了又好像没说 有被冒犯到 我知道你很急但你先别急 你先别急 我宣布个事 你说得对但是 整不会了 我人傻了 我人麻了 我裂开了 你是懂的 不愧是你 就挺秃然的 这很难评 先天抽象圣体 我有一个朋友 我有一计 三句话让男人为我花了十八万 阴暗爬行 扭曲爬行 尖叫扭曲阴暗地爬行 发疯文学 精神状态良好 老天奶 我请问呢 放过我吧 我没招了 这下老实了 求你别说了 这下尴尬了 给我整笑了 这下不得不看了 何意味 好好好 反向操作 小丑竟是我自己 纯纯的牛马',
 slang:'永远的神 我真的栓 我太难了 笑死我了 真的吗我不信 好家伙 谁懂啊 家人们谁懂啊 吃瓜群众 前排吃瓜 赛博吃瓜 电子榨菜 我先蹲一个 偷偷冒个泡 我不理解 这波血赚 不明觉厉 大佬带带我 有一说一 破防了 破大防了 绝绝子 确实如此 懂得都懂 典急孝 麻了寄了 不懂就问'
};
function add(w,g,weight,from){
 if(!/^[\u3400-\u9fff]{2,22}$/.test(w)||desc[w])return;
 if(origin.has(w)&&from==='source'&&w.length<=3)return;
 const py=pinyin(w);
 if(!py){bad.push(w);return;}
 buckets[g].set(w,[w,py,weight]);desc[w]=from;
}
for(const [g,text] of Object.entries(manual))for(const w of text.split(' '))add(w,g,13000,'curated');
const codeOverrides={"yyds":"永远的神","xswl":"笑死我了","yysy":"有一说一","uysy":"有一说一","zdjd":"真的假的","tmd":"他妈的","nmsl":"你妈死了","nbcs":"没人在乎","bushi":"不是","xsl":"笑死了","wsl":"我死了","awsl":"啊我死了","wcnm":"我操你妈","woc":"卧槽","tql":"太强了","drl":"打扰了","nsdd":"你说得对","zqsg":"真情实感","qswl":"气死我了","xmsl":"羡慕死了","nbnhhsh":"能不能好好说话","slay":"太飒了","ylq":"娱乐圈","hhhhh":"哈哈哈哈哈","plmm":"漂亮妹妹","yjjc":"一骑绝尘","gkd":"搞快点","xsr":"笑死人","ssmy":"盛世美颜","zbc":"真不错","xgg":"小哥哥","dbq":"对不起","npy":"男朋友","pyq":"朋友圈","yqh":"爷青回","yqj":"爷青结","jrm":"家人们","jrmsd":"家人们谁懂","sda":"谁懂啊","dsg":"单身狗","qfgn":"前方高能","qcgn":"全程高能","jjz":"绝绝子","jdt":"进度条","yjsl":"一键三连","tbsc":"投币收藏","xcyd":"下次一定","zcyd":"这次一定","ysl":"已三连","dmht":"弹幕护体","smdx":"什么东西","nmb":"你妈逼","wrnm":"我日你妈","wdnm":"我叼你妈","cnm":"草泥马","zqll":"真情流露","bszd":"不是真的","fswl":"烦死我了","eswl":"饿死我了","lswl":"累死我了","blbl":"哔哩哔哩","bili":"哔哩哔哩","wtf":"什么鬼","omg":"我的天","lol":"笑死了","btw":"顺便一提","asap":"尽快","ggwp":"打得好","afk":"暂离","cry":"哭了","orz":"膜拜","doge":"狗头","emmm":"呃呃呃","ahhh":"啊啊啊","hhhh":"哈哈哈哈","hhhhhh":"哈哈哈哈哈哈","wzfl":"我真服了","bbzl":"绷不住了","nszd":"你是真的","hhh":"哈哈哈","ddd":"顶顶顶"};
const extras=Object.keys(codeOverrides);
for(const key of extras)buckets.abbr.set(key,[codeOverrides[key],key,1200]);
for(const x of source.entries){
 let t=x.t.trim(),tags=x.tag.join(' '),ctx=[x.o,x.m,tags,t].join(' ');
 const re=x.m.match(/^([\u3400-\u9fff]{2,8})的(?:拼音)?(?:首字母)?缩写/);
 if(/^[a-z]{3,8}$/.test(t)&&re&&re[1].length===t.length&&!buckets.abbr.has(t))buckets.abbr.set(t,[re[1],t,950]);
 const bili=/[Bb]站|哔哩|[Bb]ilibili|鬼畜|弹幕|虚拟主播|番剧|音MAD|三连|UP主|追番|空耳|二次元|新番|字幕组|虚拟偶像|拜年祭|拜年纪|梗百科|阿婆主|混剪|动画区|番剧|宅舞|动漫圈/;
 const abstract=/抽象|发疯|谐音|语录|搞笑|弱智|发癫|句式|歇后语|复读|口头禅|谐音梗|废话文学|地狱笑话|土味|表情包|名场面|台词|喊麦|整活|恶搞|发癫|复读机|阴阳怪气|玩梗|烂梗|魔性/;
 const g=bili.test(ctx)?'bili':abstract.test(ctx)||t.length>=8?'abstract':'slang';
 if(g==='slang'&&/军事|金融|星座|重疾|中医|地理|城市名|剧名|人物|影视人物|品牌|硬件|软件|股票|型号|上市公司|美食|基金|诗词|古诗|历史人物|人工智能|产品/.test(tags)&&!/梗|吐槽|调侃|黑话|隐喻|谐音|自嘲|缩写|戏称|段子/.test(tags))continue;
 const w=t.replace(/[，。！？、；…！“”《》：]/g,'');
 add(w,g,/梗|流行|黑话|缩写|网络|弹幕|谐音|吐槽|自嘲/.test(tags)?3600:1100,'source');
}
for(const [g,b] of Object.entries(buckets)){
 fs.writeFileSync(g+'.tsv',[...b.values()].map(a=>a.join('\t')).join('\n')+'\n');
 console.log(g,b.size);
}
console.log('unpronounced',bad.length,bad.slice(0,40),'source count',Object.values(desc).filter(x=>x==='source').length);
