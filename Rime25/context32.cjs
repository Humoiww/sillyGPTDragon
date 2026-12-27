// Regenerate offline particle evidence from the existing simplified vocabulary.
const fs=require("fs"),path=require("path")
const counts=new Map()
for(const line of fs.readFileSync(path.join(__dirname,'../Lex27/core.tsv'),'utf8').split(/\r?\n/)){
 const [s,py,n]=line.split('\t')
 if(!py?.endsWith(' de')||s.length<3||s.length>5||!/[的地得]$/.test(s)||+n<100)continue
 const stem=s.slice(0,-1),row=counts.get(stem)||[0,0,0],i='的地得'.indexOf(s.at(-1))
 row[i]=Math.max(row[i],+n);counts.set(stem,row)
}
const rows=[...counts].filter(([s,[a,b,c]])=>b>=100||c>=1000&&c>a*1.5).map(([s,row])=>'  ["'+s+'"]={'+row.join(',')+'},')
fs.writeFileSync(path.join(__dirname,'lua','aba_evidence.lua'),'-- context32.cjs / Lex27 core / order: 的 地 得\nreturn {\n'+rows.join('\n')+'\n}\n')
console.log(rows.length)
