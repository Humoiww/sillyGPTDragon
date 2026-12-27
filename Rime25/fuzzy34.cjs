// Rebuild from the same base vocabulary as the Rime translator (GPLv3).
const fs=require('fs');process.chdir(__dirname)
const groups=new Map()
for(const line of fs.readFileSync('../Lex27/core.tsv','utf8').split(/\r?\n/)){
 const [word,py,f]=line.split('\t')
 if(!/^[\u3400-\u9fff]{1,10}$/.test(word)||!py||!/^[a-z]+( [a-z]+)*$/.test(py)||py.split(' ').length!==word.length||!(+f>0)) continue
 // Hash collisions and ambiguous syllable boundaries are verified at query time.
 const k=py.replaceAll(' ','').replace(/([zcs])h/g,'$1').replace(/ng+/g,'n').replace(/l/g,'n')
 if(!/[zcsn]/.test(k))continue
 if(!groups.has(k))groups.set(k,[])
 groups.get(k).push({word,py,f:+f})
}
const blocks=Array.from({length:65536},()=>[])
let entries=0
for(const [key,rows] of groups){
 let h=0;for(const b of Buffer.from(key))h=(h*131+b)%65536
 const seen=new Map(),out=[]
 for(const {word,py,f} of rows.sort((a,b)=>b.f-a.f)){
   const n=seen.get(py)||0
   if(n>=12)continue
   seen.set(py,n+1);out.push(word+':'+py+':'+f);entries++
 }
 blocks[h].push(key+'\t'+out.join('|')+'\n')
}
let off=0,idx=Buffer.alloc(65537*4),body=[]
for(const [i,b] of blocks.entries()){
 idx.writeUInt32LE(off,i*4)
 const d=Buffer.from(b.join(''));body.push(d);off+=d.length
}
idx.writeUInt32LE(off,65536*4)
fs.writeFileSync('aba34.dat',Buffer.concat([idx,...body]))
console.log({keys:groups.size,entries,off})
for(const k of ['sicuan','cendu','xinqin','cifan','zidao','senyin','sisi','cusi','xinqi','sencun','suan','zongguo','zonguo']) console.log(k,groups.get(k)?.slice(0,4))
