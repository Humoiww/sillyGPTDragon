// node --max-old-space-size=3072 Rime25/train33.cjs
const fs=require('fs');process.chdir(__dirname)
const lines=f=>fs.readFileSync(f,'utf8').split(/\r?\n/)
const py=new Map,prior=new Map,tags=new Map,bins=new Map
const han=/^[\u3400-\u9fff]{1,5}$/
let ns=0,nt=0
for(const l of lines('../Lex27/core.tsv')){
 const [w,p,f]=l.split('\t')
 if(!han.test(w)||!p||p.split(' ').length!==w.length||+f<450||prior.get(w)>=+f)continue
 py.set(w,p.replaceAll(' ',''));prior.set(w,+f)
}
for(const [w,p] of py){
 const k=p+'/'+w.length
 if(!bins.has(k))bins.set(k,[])
 bins.get(k).push(w)
}
const amb=w=>py.has(w)&&bins.get(py.get(w)+'/'+w.length).length>1
for(const l of lines('../Training33/jieba.txt')){
 let [w,f,t]=l.split(' ');if(han.test(w)&&t)tags.set(w,t[0])
}
let edges=new Map, pos=new Map
const inc=(m,k,n)=>m.set(k,(m.get(k)||0)+n)
function edge(left,right,value,kind){
 if(!left||!right||!han.test(left)||!han.test(right))return
 if(kind==='ud'&&tags.has(left)&&tags.has(right))inc(pos,tags.get(left)+tags.get(right),1)
 for(const [side,key,w] of [['L',left,right],['R',right,left]]){
  if(!amb(w)||w.length>3||key.length>4)continue
  const id=side+key+':'+py.get(w)+'/'+w.length
  if(!edges.has(id))edges.set(id,new Map)
  const row=edges.get(id)
  if(!row.has(w))row.set(w,[0,0,0])
  const x=row.get(w)
  if(kind==='lex')x[0]=Math.max(x[0],value)
  else x[kind==='ud'?1:2]+=value
 }
}
for(const line of lines('../Lex27/core.tsv')){
 let [word,p,f]=line.split('\t')
 if(!p||word.length>7||word.length<2||+f<300||word.length!==p.split(' ').length)continue
 for(let i=1;i<word.length;i++){
  const l=word.slice(0,i),r=word.slice(i)
  if(!py.has(l)||!py.has(r)||py.get(l)+py.get(r)!==p.replaceAll(' ',''))continue
  edge(l,r,+f,'lex')
 }
}
function sentence(ws,kind){
 for(let i=1;i<ws.length;i++){
  edge(ws[i-1],ws[i],1,kind)
  if(i>=2)edge(ws[i-2]+ws[i-1],ws[i],1,kind)
  if(i>=2)edge(ws[i-2],ws[i-1]+ws[i],1,kind)
 }
}
let sentenceWords=[]
for(const l of lines('../Training33/train.conllu')){
 if(l===''){if(sentenceWords.length){sentence(sentenceWords,'ud');ns++;sentenceWords=[]}continue}
 if(/^\d+\t/.test(l)){sentenceWords.push(l.split('\t')[1]);nt++}
}
for(const l of lines('dialogue33.txt'))if(l&&l[0]!='#')sentence(l.split(' '),'extra')
const out=new Map()
for(const [id,row] of edges){
 const [token,code]=id.slice(1).split(':'),options=bins.get(code)
 const scores=options.map(w=>{
  const [f,n,b]=row.get(w)||[0,0,0]
  const a=tags.get(token),t=tags.get(w)
  const pair=pos.get(id[0]==='L'?a+t:t+a)||0
  const weight=.31*Math.log(prior.get(w))+.12*Math.log(1+pair)+.83*Math.log(1+f/150)+1.95*Math.log(1+n)+6.9*Math.log(1+b)
  return [w,weight,f,n,b]
 }).sort((a,b)=>b[1]-a[1])
 let [w,top,f,n,b]=scores[0]
 if(!b&&f<2000&&n<3)continue
 let margin=top-scores[1][1]
 if(margin<(b?.35:1.25))continue
 // Weak two-character splits rarely outweigh a user's chosen first word.
 if(!b&&!n&&token.length===1&&w.length===1&&f<40000)continue
 out.set(id,w+' '+Math.round(100*Math.min(margin,8))+' '+(b?2:n>=3?1:0))
}
for(const w of py.keys())if(amb(w)&&w.length<=3)out.set('P'+w,py.get(w))
const blocks=Array.from({length:8192},()=>[])
for(const [k,v] of out){
 let h=0;for(const b of Buffer.from(k))h=(h*131+b)%8192
 blocks[h].push(k+'\t'+v+'\n')
}
let offset=0,idx=Buffer.alloc(8193*4),body=[]
for(const [i,b] of blocks.entries()){
 idx.writeUInt32LE(offset,i*4)
 const buf=Buffer.from(b.join(''));body.push(buf);offset+=buf.length
}
idx.writeUInt32LE(offset,8192*4)
fs.writeFileSync('aba33.dat',Buffer.concat([idx,...body]))
console.log({ns,nt,bins:bins.size,ambiguous:[...bins.values()].filter(x=>x.length>1).length,tagBigrams:pos.size,entries:out.size,edges:[...out.keys()].filter(x=>x[0]!='P').length,bytes:offset})
for(const k of ['L人工:zhineng/2','L明天:zai/1','L工作:shi/1','L很:moxing/2','L妹妹:ta/1','R比较:nage/2','L想:wan/1','L这件:shi/1','L作:wei/1'])console.log(k,out.get(k))
