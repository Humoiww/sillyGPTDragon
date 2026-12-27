const fs=require("fs"), path=require("path")
process.chdir(__dirname)
let map=new Map()
for(const f of ["8105.dict.yaml","base.dict.yaml","custom.tsv"]){
 for(const l of fs.readFileSync(path.join("../Lex24",f),"utf8").replace(/^\uFEFF/,"").split(/\r?\n/)){
  const [w,p,n]=l.split("\t")
  if(w&&!w.startsWith("#")&&p&&/^[a-z]+( [a-z]+)*$/.test(p))map.set(w+"\t"+p,parseInt(n)||1)
 }
}
let out=fs.openSync("aba_pinyin.dict.yaml","w")
fs.writeSync(out,"# Based on iDvel/rime-ice (GPLv3), see ../Lex24/LICENSE and ../Lex24/README.md\n---\nname: aba_pinyin\nversion: '25.2'\nsort: by_weight\n...\n")
let buf=""
for(const [k,n] of map){buf+=k+"\t"+n+"\n";if(buf.length>100000){fs.writeSync(out,buf);buf=""}}
fs.writeSync(out,buf);fs.closeSync(out);console.log(map.size)
