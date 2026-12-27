// Source data in this directory from https://github.com/iDvel/rime-ice at 1b6b7d8f02889df9a7fb17e6597bcb4b3835c8f9
// GPL-3.0, see LICENSE and upstream README.md. Regenerate with node Lex24/build.cjs.
const fs=require("fs");process.chdir(__dirname)
const rows=[], shortcuts=new Map()
for(const name of ["8105.dict.yaml","base.dict.yaml","custom.tsv"]){
 let count=0
 for(const line of fs.readFileSync(name,"utf8").replace(/^\uFEFF/,"").split(/\r?\n/)){
  const [word,py,w]=line.split("\t")
  if(!py||!word||word.startsWith("#")||!/^[a-z]+( [a-z]+)*$/.test(py))continue
  let code=py.replaceAll(" ",""),score=parseInt(w)||1
  rows.push([code,word,score,py]);count++
  if(!py.includes(" ")) continue
  const initials=py.split(" ").map(x=>x[0]).join("")
  if(initials.length<=9){
   if(!shortcuts.has(initials))shortcuts.set(initials,[])
   let a=shortcuts.get(initials)
   a.push(["~"+initials,word,score,py])

  }
 }
 console.log(name,count)
}
for(const a of shortcuts.values())rows.push(...a.sort((a,b)=>b[2]-a[2]))
rows.sort((a,b)=>a[0]<b[0]?-1:a[0]>b[0]?1:b[2]-a[2])
let fd=fs.openSync("pinyin.dat","w")
for(let i=0;i<rows.length;i+=5000)fs.writeSync(fd,rows.slice(i,i+5000).map(a=>a.join("\t")+"\n").join(""))
fs.closeSync(fd);console.log("index",rows.length)