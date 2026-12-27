// Validate the final tables without modifying them.
const fs=require('fs'),assert=require('node:assert/strict');
process.chdir(__dirname);
const seen=new Set();
for(const f of ['slang','bili','abstract','abbr']){
 const rows=fs.readFileSync(f+'.tsv','utf8').trim().split(/\r?\n/);
 for(const line of rows){
  const [w,py,n,...rest]=line.split('\t');
  assert.equal(rest.length,0);assert.ok(Number(n)>0);
  assert.match(w,/^[\u3400-\u9fff]{2,22}$/);
  if(f==='abbr')assert.match(py,/^[a-z]{3,12}$/);
  else{assert.match(py,/^[a-z]+( [a-z]+)*$/);assert.equal(py.split(' ').length,w.length);}
  const key=(f==='abbr'?'a:'+py:'w:'+w);
  assert.ok(!seen.has(key),key);seen.add(key);
 }
 console.log(f,rows.length);
}