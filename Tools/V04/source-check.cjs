'use strict'
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict')
const root=path.resolve(__dirname,'../..'),dest=path.join(root,'Design/V041')
const sources={
 '断界_四百与十三_完整叙事设计与游戏剧本_v1.1.md':'59aea3ced7c675193f170d0fb59278e567ec988ab2be9badde933e5d892a9150',
 '断界_四百与十三_叙事中间数据_v1.1.json':'633c0a6384f2d899dae45e824c331a74f191a10d3db54eeeb482d9997520a8d0',
 '断界_四百与十三_v1.0至v1.1剧情变更清单.md':'bd500d50631bd3e686d7f9328352bc4043fc7897af18d3b2ad279f3698d71315',
 '断界_四百与十三_v1.1叙事质量审查报告.md':'e6ff75b052b01e291fa7c42076077be261db59606cc106173a37682fe5378274',
 '断界_四百与十三_叙事中间数据_v1.0.json':'467c208dbba6fea39b82e2fbd4e555f869ea843fde55bc900477e8b190c9eae8'
}
const sha=b=>crypto.createHash('sha256').update(b).digest('hex')
function validate(source=path.join(root,'Narrative')){
 const [md,j,changes,review,old]=Object.entries(sources).map(([k,hash])=>{
   const b=fs.readFileSync(path.join(source,k));assert.equal(sha(b),hash,k)
   return k.endsWith('.json')?JSON.parse(b):b.toString('utf8').replace(/\r\n/g,'\n')
 })
 // Extract all changed fields and apply them to a normalized v1.0 projection. No changelog prose is evaluated.
 function project(x){
  const p=new Map()
  const put=(k,v)=>{assert(!p.has(k),k);p.set(k,v)}
  for(const [k,v] of Object.entries(x)){
   if(k==='nodes'){
    for(const n of v){
     for(const [field,a] of Object.entries(n)){
      if(field==='dialogue'){for(const l of a)put(l.id,l);continue}
      if(field==='choices'){
       for(const {feedback,...c} of a){
        for(const [f,b] of Object.entries(c))put(n.id+'/'+c.id+'/'+f,b)
        for(const l of feedback)put(l.id,l)
       }
       continue
      }
      put(n.id+'/'+field,a)
     }
    }
   }else if(k==='documents'||k==='items'){
    for(const it of v)for(const [field,a] of Object.entries(it)){
     if(field==='blocks')a.forEach((b,i)=>Object.entries(b).forEach(([key,val])=>put(it.id+'/block'+(i+1)+'/'+key,val)))
     else put(it.id+'/'+field,a)
    }
   }else if(k==='characters')for(const c of v)put(k+'/'+c.id,c)
   else if(k==='variables')for(const [key,d] of Object.entries(v))for(const [f,a] of Object.entries(d))put(k+'/'+key+'/'+f,a)
   else if(k==='state_rules')for(const [key,val] of Object.entries(v))put(k+'/'+key,val)
   else put(k,v)
  }
  return p
 }
 const before=project(old),after=project(j),entries=[],categories={}
 const changesOnly=changes.split('## 6. 人物档案')[0]
 const value=part=>{
   const m=part.match(/`{5}(text|json)\n([\s\S]*?)\n`{5}/)
   if(!m){assert(part.includes('不存在'));return undefined}
   return m[1]==='json'?JSON.parse(m[2]):m[2]
 }
 for(const part of changesOnly.split('#### SRC-').slice(1)){
   const [,id,key]=part.match(/^(\d+)｜`([^`]+)`/)
   const cat=part.match(/分类：([^。]+)。/)[1]
   const pieces=part.split('**修改前的完整值**')[1].split('**修改后的完整值**')
   const a=value(pieces[0]),b=value(pieces[1])
   assert.equal(+id,entries.length+1)
   assert.deepEqual(a,before.get(key),'old '+key)
   assert.deepEqual(b,after.get(key),'new '+key)
   assert.notDeepEqual(a,b,key)
   before.set(key,b)
   categories[cat]=(categories[cat]||0)+1
   const applied=key.startsWith('state_rules/')?'runtime':/design_note|meaning|^version|source_boundary|compatibility_note/.test(key)?'author-only':/audio|presentation|characters|stage/.test(key)?'direction':'text'
   entries.push({id:'SRC-'+id,key,cat,applied,tests:[...new Set(part.split('**修改前')[0].match(/RT\d\d/g))],after:sha(JSON.stringify(b))})
 }
 assert.equal(entries.length,215);assert.deepEqual(before,after)
 const condition=t=>!t?'始终':t.eq?t.eq.join(' = '):t.not?'NOT ('+condition(t.not)+')':'('+(t.all||t.any).map(condition).join(t.all?' AND ':' OR ')+')'
 const ordered=(xs,ys)=>assert.deepEqual(xs.map(x=>x.id),ys.filter(x=>xs.some(y=>y.id===x.id)).map(x=>x.id))
 const all=n=>n.dialogue.concat(...n.choices.map(c=>c.feedback))
 const newLines=[],oldSet=new Set(old.nodes.flatMap(all).map(l=>l.id))
 for(const k of ['nodes','documents','items','characters','endings'])ordered(old[k],j[k])
 for(const n of j.nodes){
  const prev=old.nodes.find(p=>p.id===n.id)
  ordered(prev.dialogue,n.dialogue);ordered(prev.choices,n.choices)
  const start=md.indexOf('### '+n.id+'｜')
  assert(start>0,n.id)
  const section=md.slice(start,md.indexOf('\n---',start))
  let pos=0
  for(const l of all(n)){
   const key=(l.when?'【条件：`'+condition(l.when)+'`】':'')+'**'+l.speaker+'：** '+l.text+'  \n`'+l.id+'`'
   const ix=section.indexOf(key,pos)
   assert(ix>=pos,'script line '+l.id+' '+key)
   pos=ix+key.length
   if(!oldSet.has(l.id))newLines.push(l)
  }
  for(const c of n.choices){
   const o=prev.choices.find(x=>x.id===c.id);ordered(o.feedback,c.feedback)
   for(const k of ['when','effects','target'])assert.deepEqual(c[k],o[k])
   const changes=Object.entries(c.effects).map(([k,v])=>'`'+k+' = '+v+'`').join('；')||'无叙事变量变化，只更新节点/提交进度。'
   const option=section.split('#### 选项 '+c.id+'\n')[1].split('#### 选项 ')[0]
   for(const s of ['按钮全文：**「'+c.label+'」**','条件：`'+condition(c.when)+'`','变化：'+changes,'下一节点：['+c.target+']'])assert(option.includes(s),c.id+' '+s)
  }
  for(const c of n.audio.cues){
   const s='`'+c.sfx_id+'`：'+(c.line_id?'在 `'+c.line_id+'` 前一次播放':'进入节点时一次播放')
   assert(section.includes(s),n.id+' '+s)
   assert(n.audio.sfx.includes(c.sfx_id)&&j.audio_ids.includes(c.sfx_id))
   assert(c.event==='before_line'?all(n).some(l=>l.id===c.line_id):c.event==='on_enter'&&!c.line_id)
  }
  assert.deepEqual(new Set(n.audio.sfx),new Set(n.audio.cues.map(c=>c.sfx_id)))
  assert(n.characters.every(id=>j.characters.some(c=>c.id===id)))
  for(const p of n.presentation)assert(section.includes(p)||section.includes(p.replaceAll('\n',' / '))||md.includes(p),n.id+' presentation '+p)
 }
 assert.deepEqual(newLines.filter(l=>l.when).map(l=>l.id),['A4_03_L102','A4_03_L103','A4_03_L104'])
 assert.equal(newLines.length,41)
 for(const d of j.documents){
  const section=md.split('#### '+d.id+'｜'+d.title+'\n')[1].split('\n<a id=')[0]
  let pos=0
  for(const b of d.blocks||[d]){
   const s=(d.blocks?'**拼接条件：`'+condition(b.when)+'`**\n\n':'')+'> '+(b.text||b.body).split('\n').join('\n> ')
   const at=section.indexOf(s,pos);assert(at>=pos,'doc '+d.id+' '+s.slice(0,68));pos=at+s.length
  }
 }
 for(const t of j.items)assert(md.includes('| `'+t.id+'` | '+t.title+' | '+t.description+' |'),t.id)
 for(const t of Object.values(j.ui_strings).flat())assert(md.includes(t),t)
 assert(review.includes('RT')||review.includes('人工试玩'))
 const summary={categories,preserved:oldSet.size,inserted:newLines.map(l=>l.id),cues:j.nodes.flatMap(n=>n.audio.cues).length}
 assert.equal(summary.cues,44)
 fs.mkdirSync(dest,{recursive:true})
 fs.writeFileSync(path.join(dest,'Changes.json'),JSON.stringify({summary,entries},null,2)+'\n')
 console.log('Verified 215 field pairs, v1.0 projection, new script and IR',categories)
}
module.exports={sources,validate}
if(require.main===module)validate(process.argv[2])
