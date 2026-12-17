// Run from the candidate root. No source or old release file is ever a write target.
'use strict'
if(process.argv.includes('--audio'))throw new Error('V0.6.1 protects the approved audio masters. Omit --audio to convert the narrative.')
const fs=require('node:fs'), path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict')
const root=path.resolve(__dirname,'../..'), out=path.join(root,'Design/Evan'),include=path.join(root,'Assets/StreamingAssets')
const SHA=b=>crypto.createHash('sha256').update(b).digest('hex')
const locks={
 '埃文篇-重构稿/02-断界·四百与十三-完整剧本.md':'16556f1450e0898348d89a7fd03190f313bc4332ecfd976f10216b732da01639',
 '埃文篇-重构稿/04-断界·四百与十三-剧情数据.json':'f8d85938e7727cb848bad04a0ce6ace8b9f000949b38cf11ad64b76e14efb91c'
}
const stage=Number(process.argv[2]||4),source=process.argv[3]||path.join(root,'Narrative')
assert([1,2,3,4].includes(stage))
const [book,raw]=Object.entries(locks).map(([file,hash])=>{
 const data=fs.readFileSync(path.join(source,file))
 assert.equal(SHA(data),hash,'Source lock mismatch: '+file)
 return data.toString('utf8')
})
const ir=JSON.parse(raw), V=ir.variables,U=ir.ui_strings
const by=a=>{const m=Object.fromEntries(a.map(x=>[x.id,x]));assert.equal(Object.keys(m).length,a.length);return m}
const N=by(ir.nodes),I=by(ir.items),D=by(ir.documents),lines=ir.nodes.flatMap(n=>n.dialogue.concat(...n.choices.map(c=>c.feedback)))
const choices=ir.nodes.flatMap(n=>n.choices)
by(lines);by(choices)
assert.deepEqual([N,choices,lines,D,I,V,U,ir.audio_ids,ir.endings].map(a=>Object.keys(a).length),[35,56,541,37,43,14,26,34,3])
const definitions=Object.entries(V).map(([key,d])=>{
 assert(['bool','enum'].includes(d.type)&&/^[a-z_]+$/.test(key))
 return {key,kind:d.type,initial:value(key,d.default),domain:d.type==='bool'?['0','1']:d.values.map(v=>value(key,v))}
})
function value(key,v){
 assert(Object.hasOwn(V,key),key)
 if(V[key].type==='bool'){assert(typeof v==='boolean',key);return v?'1':'0'}
 assert(typeof v==='string'&&/^[a-z_]+$/.test(v)&&V[key].values.includes(v),key+'='+v);return v
}
function expr(t){
 assert(t&&typeof t==='object'&&Object.keys(t).length===1)
 const [[op,args]]=Object.entries(t)
 if(op==='not')return expr(args)+' !'
 assert(Array.isArray(args)&&args.length)
 if(op==='ne'||op==='eq'){assert.equal(args.length,2);return args[0]+'='+value(...args)+(op==='ne'?' !':'')}
 assert(['all','any'].includes(op),op)
 return args.map(expr).reduce((a,b)=>a+' '+b+(op==='all'?' &':' |'))
}
let predicates=[]
function inspect(x,key=''){
 if(!x||typeof x!=='object')return
 for(const [k,v] of Object.entries(x)){
  if(k==='when'||k==='condition'||key==='derived_conditions')predicates.push({path:key+'.'+k,code:expr(v)})
  else inspect(v,key?key+'.'+k:k)
 }
}
inspect(ir);assert.equal(predicates.length,135)
for(const bad of [{eq:['copy_temp',1]},{eq:['report_mode','none']},{eq:['foo',false]},{all:[]},{xor:[]},{not:null}])assert.throws(()=>expr(bad))
for(const n of ir.nodes){
 assert(n.required_reads.every(d=>n.inspectables.some(i=>I[i].document_id===d)))
 for(const c of n.choices)assert(N[c.target])
 for(const k of [n.on_enter,...n.choices.map(c=>c.effects)])for(const [name,v] of Object.entries(k))value(name,v)
}
const guard=t=>t?expr(t):''
const index=ir.nodes.findIndex(n=>n.id===[null,'A1_03','A4_06','A5_04','END_SCREEN'][stage])
const chapters=ir.nodes.slice(0,index+1),active=new Set(chapters.map(n=>n.id))
const bindings={},actors={赛琳:'POR_CELINE',玛蕾:'POR_MARE',诺尔:'POR_NOEL',芮莎:'POR_RISA',朵娜:'POR_DONA',奥伦:'POR_OLEN'}
const art={BG_TITLE:'menu',BG_ROOM:'hall',BG_BLACK:'black',OBJ_BOOK:'book',OBJ_LETTER:'letter'}
for(const k of Object.values(actors))art[k]=k.toLowerCase()
for(const [k,v] of Object.entries(art))bindings[k]={resourceId:k,file:'Art/'+v+'.png'}
for(const k of ir.audio_ids)bindings[k]={resourceId:k.replace('MUS_','BGM_'),file:'Audio/'+k.toLowerCase()+'.wav'}
const lights={L_DAY:[.96,.16],L_OVERCAST:[.73,.12],L_NIGHT:[.48,.48],L_DIM:[.38,.17],L_NONE:[1,0]}
const credits=N.CREDITS.presentation[1].split('完整默认文字：\n')[1],frame=N.END_FRAME.dialogue.filter(l=>!l.when).map(l=>l.text)
assert(credits.startsWith(U.title)&&credits.endsWith('本作人物与事件属于虚构世界。'))
assert.deepEqual(frame,['过桥的四百个人，那天下午就点齐了。','三十五天过去了，那十三个人，家里还在等。'])
assert.equal(ir.version,'埃文篇·重构稿 1.0R')
assert.equal(N.A4_06.dialogue.find(l=>l.id==='A4_06_L024').speaker,'文件提示')
assert.equal(N.A4_01.dialogue.find(l=>l.id==='A4_01_L005').text.startsWith('八点四十五'),true)
const papers=ir.documents.map(d=>({id:d.id,title:d.title,blocks:(d.blocks||[{text:d.body}]).map((b,i)=>({text:b.text,guard:guard(b.when),id:d.id+'_'+(i+1)}))}))
const objects=ir.items.map(it=>({id:it.id,name:it.title,description:it.description,image:!it.document_id||['D02','D23','D24','D25'].includes(it.document_id)?'letter':'book',
 routes:(it.document_routes||(it.document_id?[it]:[])).map(r=>({paper:r.document_id,guard:guard(r.when)}))}))
const nodes=[],mapping={},reverse={},events=[],results={A3_02:'IT_FAMILY_INQUIRY',A3_03:'IT_PAY_RECEIPT',A3_04:'IT_PETITION',A4_06:'IT_PRIVATE_RECEIPT'}
const campaign={version:'Evan.1R-'+stage+'-'+SHA(raw),stage,definitions,papers,objects,
 endings:ir.endings.map(e=>({id:e.id,title:e.title,guard:expr(e.condition)})),ui:U,credits,frame:frame.join('\n')}
const data={start:'P00',nodes,items:[],clues:[],campaign}
const audio=k=>k?k.toLowerCase():''
// Source order is authoritative. Build linked lists from the tail without sorting IDs.
function clock(n,line){
 const id=n.id
 if(id==='A2_02')return line && line.startsWith('A2_02_L') && line<'A2_02_L007'?'D1 11:36':'D1 11:40'
 if(id==='A4_03')return n.dialogue.slice(0,n.dialogue.findIndex(l=>l.id==='A4_03_L007')).some(l=>l.id===line)?'D2 09:00':'D2 09:10'
 if(id==='A3_01')return line && line<'A3_01_L009' && line.startsWith('A3_01_L')?'D1 14:50':'D1 15:40'
 if(id==='A3_05')return line && line<'A3_05_L008' && line.startsWith('A3_05_L')?'D1 17:25':'D1 17:40'
 if(id==='A4_01')return ['A4_01_L001','A4_01_L002','A4_01_L003','A4_01_L004'].includes(line)?'D2 08:35':'D2 08:45'
 return n.time
}
for(const n of chapters){
 const id=n.id, st=n.stage, choiceId=id+'_menu',m=mapping[id]={act:n.act,clock:n.time,order:n.dialogue.map(l=>l.id),cast:n.characters,nodes:[],lines:{},options:{},stage:[st.background_id,st.light_id,st.portrait_id]}
 function add(row){
  assert(!reverse[row.id],row.id)
  reverse[row.id]=id;m.nodes.push(row.id)
  nodes.push({origin:id,...row});return nodes.at(-1)
 }
 function chain(list,end){for(let i=0;i<list.length;i++)add({...list[i],next:list[i+1]?.id||end});return list[0]?.id||end}
 const first=[{id,type:'jump'}]
 let seq=0
 const event=(type,extra={})=>({id:id+'_e'+(++seq),type,...extra})
 const cues=at=>n.audio.cues.filter(c=>(c.event==='on_enter'?'in':c.line_id)===at).map(c=>{
  const node=event('sound',{asset:audio(c.sfx_id),once:true})
  events.push({id,at,sound:c.sfx_id,native:node.id,index:n.audio.cues.indexOf(c),choice:n.choices.find(o=>o.feedback.some(l=>l.id===at))?.id||''});return node
 })
 const portrait=p=>event('portrait',{asset:p?art[p]:'',x:710,y:0,width:540,height:720,seconds:.14})
 function rows(ls,end,feedback=''){
  let target=end
  for(const l of ls.slice().reverse()){
   const batch=[]
   if(l.id==='A1_02_L009')batch.push(portrait('POR_MARE'))
   if(l.id==='E_M02_L005'||l.id==='E_C01_L011')batch.push(portrait('POR_DONA'))
   if(l.id==='A4_03_L007'||l.id==='E_M01_L009')batch.push(portrait(null))
   if(l.id==='A4_01_L005')batch.push(portrait('POR_OLEN'))
   if(l.id==='A3_01_L009')batch.push(event('caption',{text:'15:40 原定复开时刻',seconds:1.65}))
   if(l.id==='A3_05_L009')batch.push(event('light',{x:300,y:170,width:1280,height:550,amount:.55,seconds:.28}))
   if(actors[l.speaker]&&id!=='A2_02'&&id!=='A5_02')batch.push(portrait(actors[l.speaker]))
   batch.push(...cues(l.id))
   const gate=l.id==='A4_01_L004'
   batch.push({id:l.id,type:'dialogue',speaker:l.speaker,text:l.text,feedback,
      stamp:clock(n,l.id),pauseAuto:l.id==='A3_05_L008'||id==='END_FRAME',...(gate?{items:['IT_NIGHT_LOG'],required:['D19'],pauseAuto:true}:{}),
      ...(l.id==='A4_06_L024'?{items:['IT_LETTER_OPEN'],pauseAuto:true}:{})})
   if(l.when)batch.unshift(event('condition',{guard:expr(l.when),otherwise:target}))
   m.lines[l.id]=l.id;target=chain(batch,target)
  }
  return target
 }
 if(id==='END_SCREEN'){
  let end=''
  const l=n.dialogue[0];m.lines[l.id]=[]
  for(const e of ir.endings){
   const t=l.id+'_'+e.id
   add({id:t,type:'ending',text:l.text,speaker:l.speaker,value:e.id,stamp:n.time,items:n.inspectables})
   m.lines[l.id].push(t)
   end=end?add({...event('condition',{guard:expr(e.condition),otherwise:end}),next:t}).id:t
  }
  chain([...first,portrait(null),event('crossfade',{asset:art.BG_ROOM,seconds:.45}),event('brightness',{amount:.38}),event('music',{asset:''})],end)
  continue
 }
 const options=[]
 for(const c of n.choices){
  let target=c.target===id?choiceId:active.has(c.target)?c.target:'stage_stop'
  if(results[id])target=chain([event('jump',{publish:results[id],stamp:n.time})],target)
  target=rows(c.feedback,target,c.id)
  const changes=Object.entries(c.effects).map(([key,v])=>event('set',{key,value:value(key,v)}))
  // A retry returns to the existing count sheet without replaying its entrance.
  target=chain(changes,target)
  options.push({id:c.id,text:c.label,guard:guard(c.when),next:target})
  m.options[c.id]={page:choiceId,next:target,target:c.target,feedback:c.feedback.map(f=>f.id)}
 }
 add({id:choiceId,type:'choice',text:id==='CREDITS'?credits:id==='P00'?U.title:id==='END_FRAME'?campaign.frame:n.inspectables.length?U.inspect_prompt:'继续',stamp:clock(n),options,items:n.inspectables,required:n.required_reads,pauseAuto:true})
 if(id!=='P00'){
  if(id==='END_FRAME')first.push(event('music',{asset:'',seconds:0}),portrait(null))
  const [brightness,amount]=lights[st.light_id]
  first.push(event('crossfade',{asset:art[st.background_id],seconds:st.fade_seconds}),
    event('brightness',{amount:id==='A2_01'?.82:brightness,seconds:.18}),
    event('light',{x:320,y:110,width:1280,height:610,amount:id==='A3_05'?.07:amount,seconds:.18}),
    ...(id==='END_FRAME'?[]:[event('music',{asset:audio(n.audio.music),seconds:n.audio.music ? .65 : 0})]),event('ambience',{asset:audio(n.audio.ambience),seconds:.45}))
  if(id==='A3_01')first.push(event('caption',{text:'14:50 支护架受损',seconds:1.65}))
  if(/^E_.01$/.test(id))first.push(event('caption',{text:'《'+ir.endings.find(e=>e.entry===id).title+'》',seconds:2}))
  first.push(...cues('in'))
  if(!st.conditional_portrait&&id!=='END_FRAME')first.push(portrait(id==='A4_01'?'POR_CELINE':id==='E_M02'?null:st.portrait_id))
 }
 let target=rows(n.dialogue,choiceId)
 if(st.conditional_portrait){
  const fallback=chain([portrait(st.portrait_id)],target)
  const [c]=st.conditional_portrait
  assert.equal(st.conditional_portrait.length,1)
  target=chain([event('condition',{guard:expr(c.when),otherwise:fallback}),portrait(c.portrait_id)],target)
 }
 chain(first,target)
}
if(stage<4)nodes.push({id:'stage_stop',origin:'stop',type:'ending',text:'阶段验证'})
const native=by(nodes)
for(const n of nodes){
 for(const k of [n.next,n.otherwise,...(n.options||[]).map(o=>o.next)].filter(Boolean))assert(native[k],k)
 if(n.asset)assert(Object.values(bindings).some(b=>b.file.endsWith('/'+n.asset+(b.file.startsWith('Art/')?'.png':'.wav'))),n.asset)
}
if(stage===4){
 assert.equal(events.length,41)
 assert.equal(new Set(events.map(e=>e.id+'/'+e.index)).size,41)
 assert.equal(events.filter(e=>e.choice).length,0)
 assert.equal(Object.keys(actors).length,6)
 for(const e of events){
   const c=N[e.id].audio.cues[e.index]
   assert.equal(e.at,c.line_id||'in')
   assert.equal(native[e.native].asset,c.sfx_id.toLowerCase())
 }

 for(const l of lines){const targets=[mapping[reverse[l.id]||'END_SCREEN'].lines[l.id]].flat()
  for(const id of targets){assert.equal(native[id].text,l.text);assert.equal(native[id].speaker,l.speaker)}
 }
 for(const c of choices)assert(nodes.some(n=>n.options?.some(o=>o.id===c.id&&o.text===c.label)))
 assert.equal(choices.length,nodes.flatMap(x=>x.options||[]).length)
 for(const id of ir.audio_ids)assert(nodes.some(n=>n.asset===id.toLowerCase()),id)
}
fs.mkdirSync(out,{recursive:true})
const save=(name,x,dir=out)=>fs.writeFileSync(path.join(dir,name),JSON.stringify(x,null,2)+'\n')
for(const b of Object.values(bindings)){
 const f=path.join(root,'Assets/Resources',b.file)
 assert(fs.existsSync(f),b.file)
 b.sha256=SHA(fs.readFileSync(f))
}
const publish=JSON.stringify(data)
for(const k of ['design_note','presentation','characters','meaning','compatibility_note','trigger','source_boundary','state_rules','portrait_rule','core_evidence'])assert(!publish.includes('"'+k+'"'))
assert.equal(SHA(fs.readFileSync(path.join(include,'formal.json'))),'adb21b6ee6b80374948e5054f3d2f305fd9d96f484eea2a0c543f590dffeb3df')
save('Sources.lock.json',locks)
const anchors=Object.fromEntries(events.map(e=>[e.native,{origin:e.id,sourceIndex:e.index,anchor:e.at}]))
const optionsById=Object.fromEntries(chapters.flatMap(n=>n.choices.map(c=>[c.id,{source:n.id,page:mapping[n.id].options[c.id].page}])))
const linesById=Object.fromEntries(chapters.flatMap(n=>n.dialogue.concat(...n.choices.map(c=>c.feedback)).flatMap(l=>[mapping[n.id].lines[l.id]].flat().map(k=>[k,l.id]))))
save('Mapping.json',{stage,revision:campaign.version,sources:mapping,native:reverse,linesById,optionsById,anchors,predicates,events,cast:ir.characters.map(({id,name,portrait})=>({id,name,portrait}))})
save('Resources.json',{bindings,lights,objects:objects.map(x=>[x.id,x.image]),interface:{cover:'menu',theme:'mus_routine',click:'click',paper:'page'}})
save('campaign.json',data,include)
console.log({stage,chapters:chapters.length,native:nodes.length,events:events.length,sha256:SHA(fs.readFileSync(path.join(include,'campaign.json')))})
