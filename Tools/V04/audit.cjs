// Compare the exported native instruction stream to a separate tree evaluator for every reachable logical state.
'use strict'
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto')
const root=path.resolve(__dirname,'../..'),read=p=>JSON.parse(fs.readFileSync(p,'utf8'))
const design=path.join(root,'Design/V04')
const json=path.join(root,'Assets/StreamingAssets/campaign.json')
const data=read(json),meta=data.campaign,idx=a=>Object.fromEntries(a.map(x=>[x.id,x]))
const lock=read(path.join(design,'Sources.lock.json'))
for(const [file,hash] of Object.entries(lock))assert.equal(crypto.createHash('sha256').update(fs.readFileSync(path.join(process.argv[2]||path.dirname(root),file))).digest('hex'),hash)
const ir=read(path.join(process.argv[2]||path.dirname(root),Object.keys(lock).find(x=>x.endsWith('json'))))
const graph=idx(data.nodes),N=idx(ir.nodes),I=idx(ir.items),D=idx(ir.documents),objects=idx(meta.objects),papers=idx(meta.papers)
const keys=Object.keys(ir.variables),typed=(k,v)=>ir.variables[k].type==='bool'?v==='1':v
const canonical=s=>keys.map(k=>s[k]).join('/')
const init=Object.fromEntries(meta.definitions.map(d=>[d.key,typed(d.key,d.initial)]))
assert.deepEqual(init,Object.fromEntries(keys.map(k=>[k,ir.variables[k].default])))
assert.deepEqual(meta.ui,ir.ui_strings)
for(const it of ir.items){
 const t=objects[it.id]
 assert.deepEqual([t.name,t.description],[it.title,it.description])
}
for(const d of ir.documents){
 assert.equal(papers[d.id].title,d.title)
 assert.deepEqual(papers[d.id].blocks.map(b=>b.text),d.blocks?d.blocks.map(b=>b.text):[d.body])
}
function has(t,s) {
  if (!t) return true
  if (t.eq) return s[t.eq[0]] === t.eq[1]
  if (t.ne) return s[t.ne[0]] !== t.ne[1]
  if (t.all) return t.all.every(c => has(c,s))
  if (t.any) return t.any.some(c => has(c,s))
  if (t.not) return !has(t.not,s)
  throw Error(JSON.stringify(t))
}

const cache=new Map()
function test(code,s){
 if(!code)return true
 if(!cache.has(code))cache.set(code,code.split(' ').map(t=>t.split('=')))
 const stack=[]
 for(const [k,v] of cache.get(code)){
  if(v)stack.push(s[k]===typed(k,v))
  else if(k==='!')stack.push(!stack.pop())
  else {const a=stack.pop(),b=stack.pop();stack.push(k==='&'?a&&b:a||b)}
 }
 assert.equal(stack.length,1);return stack[0]
}
const sources=new Set(),native=new Set(),opts=new Set(),block=new Set(),initial=new Set(),lines=new Set(),docs=new Set(),items=new Set(),variants=new Set()
const walked=new Map(),endings={merit:0,testimony:0,copy:0}
let strong=0,transitions=0,loops=0
function paper(k,s,publish){
 items.add(k)
 const src=I[k],r=objects[k].routes.filter(r=>test(r.guard,s))
 const want=src.document_routes?src.document_routes.filter(v=>has(v.when,s)).map(v=>v.document_id):src.document_id?[src.document_id]:[]
 assert.deepEqual(r.map(x=>x.paper),want)
 if(!want.length)return
 assert.equal(want.length,1)
 const d=want[0],rows=papers[d].blocks.filter(b=>test(b.guard,s))
 docs.add(d);assert(rows.length>0)
 if(D[d].blocks){
  assert.deepEqual(rows.map(b=>b.text),D[d].blocks.filter(b=>has(b.when,s)).map(b=>b.text))
  for(const b of rows){block.add(b.id);if(!publish)initial.add(b.id)}
  if(d==='D28')variants.add(rows.map(b=>b.id).join('/'))
 }
 return d
}
function run(id,s,origin,feedback=false){
 const shown=[],available=new Set(),gates=[]
 let budget=1024
 while(--budget){
  const p=graph[id];assert(p,id)
  if(origin!==p.origin||feedback&&p.type==='choice')break
  native.add(id)
  if(p.publish)paper(p.publish,s,true)
  if(p.type==='set')s[p.key]=typed(p.key,p.value)
  if(p.items)for(const k of p.items)available.add(paper(k,s,false))
  for(const d of p.required||[]){assert(available.has(d));if(!gates.includes(d))gates.push(d)}
  if(id==='A4_01_L002')assert(available.has('D19')&&!available.has('D20'))
  if(id==='A4_01_L003')assert(gates.includes('D19'))
  if(p.type==='dialogue'){lines.add(id);shown.push(id)}
  if(['choice','ending'].includes(p.type))break
  id=p.type==='condition'&&!test(p.guard,s)?p.otherwise:p.next
 }
 assert(budget>0)
 return {to:id,shown,gates}
}
function dfs(k,s){
 const src=N[k],name=k+'/'+canonical(s)
 if(walked.has(name)){assert(walked.get(name),'cycle');return walked.get(name)}
 walked.set(name,null);sources.add(k)
 const copy={...s},res=run(k,copy,k),page=graph[res.to]
 assert.deepEqual(copy,{...s,...src.on_enter})
 assert.deepEqual(res.gates,src.required_reads)
 assert.deepEqual(page.items||[],src.inspectables)
 const shown=src.dialogue.filter(l=>has(l.when,s)).map(l=>l.id)
 if(page.type==='ending'){
  assert.equal(k,'END_SCREEN');assert.equal(page.value,s.ending_id)
  assert.deepEqual(ir.endings.filter(e=>has(e.condition,s)).map(e=>e.id),[s.ending_id])
  assert.deepEqual(meta.endings.filter(e=>test(e.guard,s)).map(e=>e.id),[s.ending_id])
  assert.equal(page.text,src.dialogue[0].text);lines.add(shown[0])
  endings[s.ending_id]++
  if(s.ending_id==='testimony'&&has(ir.derived_conditions.strong_case,s))strong++
  walked.set(name,1);return 1
 }
 assert.deepEqual(shown,res.shown)
 const visible=page.options.filter(c=>test(c.guard,s))
 const allowed=src.choices.filter(c=>has(c.when,s))
 assert(visible.length);assert.deepEqual(visible.map(c=>c.id),allowed.map(c=>c.id))
 let paths=0
 for(const [i,c] of visible.entries()){
  const o=allowed[i],after={...s}
  opts.add(o.id);transitions++
  const fb=run(c.next,after,k,true)
  assert.deepEqual(after,{...s,...o.effects})
  assert.deepEqual(fb.shown,o.feedback.filter(l=>has(l.when,after)).map(l=>l.id))
  if(o.target===k){
   assert.equal(o.id,'count_399');assert.equal(fb.to,page.id);assert.deepEqual(after,s);loops++;continue
  }
  assert.equal(fb.to,o.target)
  paths+=dfs(fb.to,after)
 }
 assert(paths>0)
 walked.set(name,paths)
 return paths
}
const paths=dfs(data.start,init)
const report={sourceNodes:sources.size,nativeNodes:data.nodes.length,visitedNative:native.size,choices:opts.size,dialogueAndFeedback:lines.size,papers:docs.size,objects:items.size,states:walked.size,transitions,selfStates:loops,finals:Object.values(endings).reduce((a,b)=>a+b),paths,endings,strong,limited:endings.testimony-strong,blocks:block.size,onlyAfterCommit:[...block].filter(x=>!initial.has(x)).sort(),D28:variants.size}
console.log(report)
assert.deepEqual([sources.size,opts.size,lines.size,docs.size,items.size,walked.size,transitions,loops,paths,report.finals,strong,block.size,initial.size],[35,56,395,37,43,99075,99270,4,26624,13312,1248,57,49])
assert.deepEqual(endings,{merit:3072,testimony:6656,copy:3584})
assert.equal(native.size,data.nodes.length)
fs.writeFileSync(path.join(design,'Coverage.json'),JSON.stringify(report,null,2)+'\n')
