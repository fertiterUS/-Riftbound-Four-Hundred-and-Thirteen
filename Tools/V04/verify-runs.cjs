// Read only real test reports. Require all actual cue IDs and the expected UI flow on both surfaces.
'use strict'
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto')
const root=path.resolve(__dirname,'../..'),out=path.join(root,'Design/V041'),log=path.join(root,'Builds/Verification/V041')
const map=JSON.parse(fs.readFileSync(path.join(out,'Mapping.json')))
const read=f=>fs.readFileSync(path.join(log,f),'utf8').replaceAll('\r','')
const sha=b=>crypto.createHash('sha256').update(b).digest('hex')
const campaign=fs.readFileSync(path.join(root,'Assets/StreamingAssets/campaign.json'))
const report={version:map.revision,sha256:sha(campaign),tests:[],coverage:{},legacy:{},builds:{}}
const expected=Object.keys(map.anchors).sort()
assert.equal(expected.length,44)
const source=JSON.parse(fs.readFileSync(path.join(root,'Narrative','断界_四百与十三_叙事中间数据_v1.1.json')))
const byId=Object.fromEntries(source.nodes.map(n=>[n.id,n]))
// Compare the observed sequence of Unity stable pages and actual clip starts to the IR.
function compareRun(lines,route){
 const receipts=lines.filter(l=>l.startsWith('OK One receipt ')).map(l=>l.slice(15).trim())
 const actual=lines.filter(l=>l.startsWith('OK Audio ')).map(l=>l.slice(9).trim())
 const state=Object.fromEntries(Object.entries(source.variables).map(([k,v])=>[k,v.default]))
 const expected=[],chosen=receipts.slice()
 function visible(c){
  if(!c)return true
  if(c.all)return c.all.every(visible)
  if(c.any)return c.any.some(visible)
  if(c.not)return !visible(c.not)
  if(c.eq)return state[c.eq[0]]===c.eq[1]
  if(c.ne)return state[c.ne[0]]!==c.ne[1]
  throw Error('Bad predicate')
 }
 let id=byId.P00.choices[0].target
 for(let step=0;step<40;step++){
  const n=byId[id]
  let enter=n.audio.cues.filter(c=>c.event==='on_enter')
  function page(key){
   const sounds=enter.concat(n.audio.cues.filter(c=>c.line_id===key)).map(c=>c.sfx_id.toLowerCase())
   enter=[]
   expected.push([key,...sounds].join(',').replace(',',' '))
  }
  if(id==='END_SCREEN'){page(n.dialogue[0].id+'_'+route);break}
  for(const l of n.dialogue)if(visible(l.when))page(l.id)
  const options=id==='A2_03'?['count_399','count_399',receipts.shift()]:[receipts.shift()]
  for(const selection of options){
   page(id+'_menu')
   const option=n.choices.find(c=>c.id===selection)
   assert(option && visible(option.when),id+' '+selection)
   Object.assign(state,option.effects)
   for(const l of option.feedback)if(visible(l.when))page(l.id)
   id=option.target
  }
 }
 assert.equal(receipts.length,0)
 assert.equal(state.ending_id,route)
 assert.deepEqual(actual,expected)
 return {observedPages:actual.length,chosen}
}
const routes={merit:[1280,720,'102','Auto held during pause'],testimony:[1920,1080,'103','Muted clock'],copy:[1440,900,'104','F8 requested']}
function run(file,route,size,surface){
 const source=read(file),lines=source.split('\n')
 assert(!lines.some(l=>l.startsWith('FAIL ')),file)
 const passed=source.match(/^PASS (\d+) checks/m)
 assert(passed&&+passed[1]>2000,file)
 const resolution=source.match(/^Screen (.*)$/m)[1]
 if(size)assert.equal(resolution,size)
 const cues=source.match(/^CUES (.*)$/m)[1].split(' ')
 assert.equal(new Set(cues).size,cues.length)
 const recoveries=lines.filter(l=>l.startsWith('OK Restore no replay ')).map(l=>l.split(' ').at(-1))
 for(const k of ['A4_03_L'+routes[route][2],'A4_03_L115','A4_03_L007','A5_01_L101','A5_04_seal_'+route+'_F101'])assert(recoveries.includes(k),k)
 for(const k of ['Last leaf D06','Last leaf D07','Last leaf D19','Last leaf D20','Last leaf D26','Last leaf D27',
  'Three attacks, delayed last','Single lock group with no page or portrait','Silent frame restored','Credit text and music',
  'Restore reader','Failed autosave, unchanged receipt and sound','Execution sequence','Single tie and knock group',
  'End '+route,'Terminal resume','New run keeps only profile',routes[route][3]])assert(lines.includes('OK '+k),file+' '+k)
 if(route==='merit')assert(lines.includes('OK Recover from mid-knock pause'))
 if(route==='copy')assert(lines.includes('OK Independent copy opening'))
 report.tests.push({surface,route,resolution,...compareRun(lines,route),checks:+passed[1],cues,recoveries,detail:file,sha256:sha(fs.readFileSync(path.join(log,file)))})
 return cues
}
const extra=fs.existsSync(path.join(log,'Windows-merit-1280/merit.txt'))
for(const surface of ['Play','Windows']){
 const union=new Set()
 for(const [route,[w,h]] of Object.entries(routes)){
  const dir=surface==='Play'?'Play':(extra&&route==='merit'?'Windows-merit-1280':'Windows-'+route)
  const ids=run(dir+'/'+route+'.txt',route,surface==='Play'?null:[w,h].join(' x '),surface)
  const detail=read(surface==='Play'?'play-'+route+'.log':route+'-'+w+'-'+h+'.log')
  assert(detail.includes('[QA] PASS '+report.tests.at(-1).checks+' checks'))
  ids.forEach(id=>union.add(id))
 }
 assert.deepEqual([...union].sort(),expected)
 report.coverage[surface]=union.size
}
if(extra){
 const nativeLog=read('merit-1600-900.log')
 const ids=run('Windows-merit/merit.txt','merit','1600 x 900','Windows normal transitions')
 assert(nativeLog.includes('[QA] PASS '+report.tests.at(-1).checks+' checks'))
 assert.deepEqual(ids,report.tests.find(t=>t.surface==='Windows'&&t.route==='merit').cues)
}
for(const key of ['sample','formal','save','load'])report.legacy[key]=+read(key+'-1280-720.log').match(/\[QA\] PASS (\d+) checks/)[1]
const editor=read(process.argv[2]||'../V05C/QA-Final.log')
report.editor=editor.split('\n').filter(l=>/^\[(V041|Checks|Formal)\] /.test(l))
assert(editor.includes('PASS anchors=44') && editor.includes('sources=35 options=56 endings=3 files=37'))
const cold=read('Cold-Windows.log').match(/\[V04\] PASS cold Windows recovery.*/)[0]
const cross=read('CrossRevision.txt').split('. Session')[0]
assert(cross.includes('PASS separate profiles and endings'))
report.restore={cold,cross}
for(const name of ['Checks','Windows','Development']){
 const record=name==='Checks'?editor:read('Candidate-'+name+'.log')
 report.builds[name]=record.match(/^\[Gatekeeper\] Succeeded size=\d+ errors=0 warnings=0.*/m)[0]
 const product=JSON.parse(fs.readFileSync(path.join(root,'Assets/StreamingAssets/ui.json'))).title.replace(': ',' - ')
 const stream=path.join(root,'Builds',name,product+'_Data/StreamingAssets/campaign.json')
 assert.equal(sha(fs.readFileSync(stream)),report.sha256)
}
fs.writeFileSync(path.join(root,'Design/V05C/Runtime.json'),JSON.stringify(report,null,2)+'\n')
console.log('PASS',report.coverage,report.tests.map(t=>t.checks),report.legacy)
