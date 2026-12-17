// Aggregate actual clicks and layout checks from the three Windows players at each screen size.
'use strict'
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict')
const root=path.resolve(__dirname,'../..')
const verify=path.join(root,'Builds/Verification'), out=path.join(root,'Design/Evan')
const read=p=>fs.readFileSync(p,'utf8').replaceAll('\r','')
const sha=b=>crypto.createHash('sha256').update(b).digest('hex')
const data=fs.readFileSync(path.join(root,'Assets/StreamingAssets/campaign.json'))
assert.equal(sha(data),'fe55e6d83582bb5c6f60a4237662bc426292bbaa9c14ae2b9c5aa6fcb9f2893e')
const {campaign:c,nodes}=JSON.parse(data)
const ids=c.objects.map(o=>o.id).sort(), papers=c.papers.map(o=>o.id).sort()
const cases=['merit','testimony','copy'],sizes=['1280x720','1920x1080','1440x900']
const bindings={}, material={}, evidence={campaign:sha(data),windows:[],screenshots:{}}
const clicked=new Set()
const dest=path.join(out,'Screens')
fs.mkdirSync(dest,{recursive:true})
const wanted=[
 ['A1_01_menu','View-IT_CUP','View-IT_LETTER_SEALED','View-IT_TAGS','A4_01_menu','A3_01_menu','View-IT_TEMP_ORDER','Last-D06','E_M02_menu'],
 ['Props-1','Props-2','Props-3','Props-Light','Stock-1','Stock-2','Stock-3','Stock-Next','View-IT_PERM_ORDER','Last-D20','View-IT_LETTER_OPEN','Private-Last','A5_01_menu','E_T02_menu'],
 ['View-IT_CHAIR_SKETCH','A4_05_menu','View-IT_EXEC_ACK','06-Long','08-Attachments','A5_04_menu','E_C02_menu']
]
function verifyPng(bytes,w,h) {
 assert.equal(bytes.subarray(1,4).toString(),'PNG')
 assert.deepEqual([bytes.readUInt32BE(16),bytes.readUInt32BE(20)],[w,h])
}
for (const [si,size] of sizes.entries()){
 const [width,height]=size.split('x').map(Number), inspected=new Set(), readDocs=new Set(), aligned=new Set()
 const result={size,tests:[]}
 for(const [ri,route] of cases.entries()){
  const dir=si===ri?path.join(verify,'V041','Windows-'+route):path.join(verify,'V05C/Matrix',size,route)
  const report=read(path.join(dir,route+'.txt'))
  const log=read(si===ri?path.join(verify,'V041',route+'-'+width+'-'+height+'.log'):path.join(dir,'Windows.log'))
  // New starts the P00 option. A correction returns to the same question without a commit.
  assert(report.includes('OK Visible TitleScreen/New') && report.includes('OK Evan opening'))
  clicked.add('start')
  assert(report.includes('OK Corrected count') && report.includes('OK Visible Narrative/Page/ChoicesAndItems/count_399'))
  clicked.add('count_399')
  for(const [,id] of report.matchAll(/^OK One receipt (\w+)$/gm))clicked.add(id)
  const checks=Number(report.match(/^PASS (\d+) checks/m)?.[1])
  assert(checks>4000 && report.includes('Screen '+width+' x '+height) && log.includes('[QA] PASS '+checks+' checks'),dir)
  for(const assertion of ['Unified title','Menu credits title','Original Windows save root','Credit text and music',
     'End '+route, 'Art catalogue 43','Art preview preserves story and files','Preview leaves variables',
     'Proof next 2','Clear margins D27 1','D24 authorized','Stored packet','Order withheld before title',
     'Evan menu','Mare marking roster','Dialogue after night card','Last roll call','Epilogue title','Execution sequence',
     'Seal only A5_04_L001','Open letter gate A4_06_L023','Open letter gate A4_06_L024','Epilogue table E_'+['M','T','C'][ri]+'02'])
    assert(report.includes('OK '+assertion),assertion+' in '+dir)
  assert(!/\[QA\] FAIL|Exception:|was not found in the|NullReference/.test(log),dir)
  for(const [,key,tex] of report.matchAll(/^OK Art ID (\w+) (\w+)/gm)){
    assert.equal(bindings[key]??tex,tex)
    bindings[key]=tex
  }
  let leaves=0
  for(const [,key,paper,n,lines] of report.matchAll(/^OK Text leaf (\w+) (\w+) (\d+) (\d+)/gm)){
    inspected.add(key)
    if(paper!=='OBJECT')readDocs.add(paper)
    assert(Number(lines)>0 && Number(lines)<=10)
    leaves++
  }
  for(const [,key] of report.matchAll(/^OK Aligned zone (\w+)/gm))aligned.add(key)
  for(const [,key,stock,seal] of report.matchAll(/^OK Surface (\w+) (P[123]) *(\w*)$/gm)) {
    const binding=stock+(seal?' · '+seal:'')
    assert.equal(material[key]??binding,binding)
    material[key]=binding
  }
  const files=fs.readdirSync(dir).filter(f=>f.endsWith('.png'))
  for(const file of files)verifyPng(fs.readFileSync(path.join(dir,file)),width,height)
  if(si===ri)for(const name of [...wanted[si],'00-Menu','09-Dona','10-400','10-13','10-Frame','11-Credits','12-End']){
    const file=name+'.png',final=size+'-'+file
    const original=fs.readFileSync(path.join(dir,file))
    fs.writeFileSync(path.join(dest,final),original)
    assert.equal(sha(original),sha(fs.readFileSync(path.join(dest,final))))
    evidence.screenshots[final]=sha(original)
  }
  result.tests.push({route,checks,leaves,frames:files.length,logSha:sha(report),cues:report.match(/^CUES (.*)$/m)[1].split(' ').sort()})
 }
 assert.deepEqual([...inspected].sort(),ids)
 assert.deepEqual([...aligned].sort(),ids)
 assert.deepEqual([...readDocs].sort(),papers)
 assert.equal(new Set(result.tests.flatMap(t=>t.cues)).size,41)
 result.documents=[...readDocs].sort()
 result.objects=[...inspected].sort()
 result.aligned=[...aligned].sort()
 evidence.windows.push(result)
 console.log('PASS',size, result.documents.length,'papers',inspected.size,'objects',aligned.size,'aligned',result.tests.map(t=>[t.route,t.checks,t.leaves,t.frames]))
}
assert.deepEqual([...clicked].sort(),nodes.flatMap(n=>(n.options||[]).map(o=>o.id)).sort())
evidence.choices=[...clicked].sort()
console.log('PASS',clicked.size,'story choices across Windows playthroughs')
assert.deepEqual(Object.keys(bindings).sort(),ids)
assert.equal(material.IT_TEMP_ORDER,'P1 · SEAL_BRIDGE')
assert.equal(material.IT_PERM_ORDER,'P1 · SEAL_RIVER')
for(const n of nodes)if(n.items?.length>1)assert.equal(new Set(n.items.map(id=>bindings[id])).size,n.items.length,n.id)
const media=path.join(root,'Assets/Resources/RoomArt'), sources={}
for(const dir of ['Props','Documents'])for(const name of fs.readdirSync(path.join(media,dir)).filter(f=>f.endsWith('.png'))){
 const file=fs.readFileSync(path.join(media,dir,name))
 assert.equal(file[25],6)
 assert.equal(file[24],8)
 sources[name.slice(0,-4)]={path:dir+'/'+name,dimensions:[file.readUInt32BE(16),file.readUInt32BE(20)],sha:sha(file)}
}
assert.equal(Object.keys(sources).length,25)
assert.equal(new Set(Object.values(bindings)).size,20)
evidence.assets=sources
let lines=['# 埃文篇 V0.6.0 调查对象与文书绑定','','以下 43 个图位按 Windows 验收程序实际解析的纹理、阅读窗使用的底纸和当前剧情允许点击的场段生成。所有物件均可在 Props 目录以第一列的 ID 单独换图。已使用通用图的物件可新增专图覆盖。','',
'| 专图 ID | 调查对象 | 随包图 | 文书 | 底纸与印记 | 可点击场段 |','| --- | --- | --- | --- | --- | --- |']
for(const o of c.objects){
 const id=o.id, texture=bindings[id], route=o.routes.map(r=>r.paper).join(' / ')||'实物',
       stages=[...new Set(nodes.filter(n=>n.items?.includes(id)).map(n=>n.origin))].sort().join('、')
 assert(sources[texture])
 assert(!o.routes.length||material[id])
 lines.push('| '+[id,o.name,'['+texture+'](../../Assets/Resources/RoomArt/Props/'+texture+'.png)',route,material[id]||'实物特写',stages].join(' | ')+' |')
}
lines.push('','## 文书载体','','印记只按当前文书 ID 绑定。正文与签署由原有记录选出的内容组成。未授权的私信没有 D24 正文。最终报告按原记录保留 D26 或 D27。','','| 文书 | 原标题 | 底纸与印记 |','| --- | --- | --- |')
for(const paper of c.papers){
 const obj=c.objects.find(o=>o.routes.some(r=>r.paper==paper.id))
 lines.push('| '+[paper.id,paper.title,material[obj.id]].join(' | ')+' |')
}
fs.writeFileSync(path.join(out,'道具与文书绑定表.md'),lines.join('\n')+'\n')
fs.writeFileSync(path.join(out,'Windows.json'),JSON.stringify(evidence,null,2)+'\n')
console.log('PASS',Object.keys(sources).length,'PNG sources',Object.keys(evidence.screenshots).length,'original captures')
