// The release tree must contain only the approved runtime projection, no source dossier or legacy JSON.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto')
const root=path.resolve(__dirname,'../..'),sources=process.argv[2]||path.join(root,'Narrative')
const title='Worldsunder: Four Hundred and Thirteen',product=title.replace(': ',' - ')
const release=path.join(root,'Builds/Windows'),stream=path.join(release,product+'_Data/StreamingAssets')
assert(fs.existsSync(path.join(release,product+'.exe')) && !fs.existsSync(path.join(release,'Gatekeeper.exe')))
const sha=b=>crypto.createHash('sha256').update(b).digest('hex'),readJson=p=>JSON.parse(fs.readFileSync(p,'utf8'))
const locks=readJson(path.join(root,'Design/Evan/Sources.lock.json'))
const [book,ir]=Object.keys(locks).map(x=>{
 const bytes=fs.readFileSync(path.join(sources,x))
 assert.equal(locks[x],sha(bytes))
 return x.endsWith('.md')?bytes.toString('utf8'):JSON.parse(bytes)
})
assert.deepEqual(fs.readdirSync(stream).sort(),['FONT-LICENSE.txt','campaign.json','ui.json'])
for(const name of fs.readdirSync(stream))assert.equal(sha(fs.readFileSync(path.join(stream,name))),sha(fs.readFileSync(path.join(root,'Assets/StreamingAssets',name))))
const compiled=readJson(path.join(stream,'campaign.json')),main=compiled.campaign
assert.equal(main.stage,4)
assert.equal(main.version,'Evan.1R-4-'+Object.values(locks)[1])
assert.equal(main.frame,ir.nodes.find(n=>n.id==='END_FRAME').dialogue.filter(l=>!l.when).map(l=>l.text).join('\n'))
assert.equal(sha(fs.readFileSync(path.join(stream,'campaign.json'))),sha(fs.readFileSync(path.join(root,'Builds/Checks',product+'_Data/StreamingAssets/campaign.json'))))
function exact(t,keys){for(const k of Object.keys(t))assert(keys.split(' ').includes(k),'unexpected field '+k)}
exact(compiled,'start nodes items clues campaign')
assert.equal(compiled.items.length+compiled.clues.length,0)
exact(main,'version stage definitions papers objects endings ui credits frame')
assert.deepEqual(main.ui,ir.ui_strings)
for(const v of main.definitions)exact(v,'key kind initial domain')
for(const d of main.papers){exact(d,'id title blocks');for(const b of d.blocks)exact(b,'id guard text')}
for(const t of main.objects){exact(t,'id name description image routes');for(const r of t.routes)exact(r,'paper guard')}
for(const e of main.endings)exact(e,'id title guard')
const ui=readJson(path.join(stream,'ui.json'))
exact(ui,'title version sampleVersion toSample toFormal cover theme start resume preferences team quit narrator notes history pause auto next inspect ending returnMenu')
assert.equal(main.credits,ir.nodes.find(x=>x.id==='CREDITS').presentation[1].split('完整默认文字：\n')[1])
assert.equal(ui.title,title)
assert.equal(ui.version,'V0.6.7')
assert(main.credits.startsWith(main.ui.title+'\n'+main.ui.subtitle+'\n\n'))
const whitelist=new Set(['继续','14:50 支护架受损','15:40 原定复开时刻',main.credits,main.frame,...ir.endings.map(e=>'《'+e.title+'》'),...Object.values(ir.ui_strings).flat()])
for(const n of ir.nodes){
 for(const l of n.dialogue.concat(...n.choices.map(c=>c.feedback)))whitelist.add(l.text)
 for(const c of n.choices)whitelist.add(c.label)
}
for(const p of compiled.nodes){
 exact(p,'id origin type text speaker stamp feedback guard once amount asset seconds options items required pauseAuto publish key value next otherwise x y width height')
 if(p.text)assert(whitelist.has(p.text),p.id)
 for(const o of p.options||[]){exact(o,'id text guard next');assert(whitelist.has(o.text))}
}
// Full UTF-8 and UTF-16 probes from the actual private source, not a blacklist of ambiguous in-story words.
const protectedText=book.split(/\r?\n/).slice(0,34).filter(l=>l.length>25)
const probes=['AUTHOR_ONLY','design_note','source_boundary','compatibility_note','portrait_rule','断界_四百与十三_叙事中间数据','剧情导入技术审查报告',
 ...protectedText.map(x=>x.slice(-25)),...ir.nodes.map(n=>n.design_note).filter(x=>x&&x.length>10)]
const needles=probes.flatMap(p=>[Buffer.from(p),Buffer.from(p,'utf16le')])
const hashes=[]
for(const rel of fs.readdirSync(release,{recursive:true})){
 const full=path.join(release,rel)
 if(!fs.statSync(full).isFile())continue
 assert(!/\.md$|\.cs$|\.ps1$|\.cjs$|\.pdb$|\.bak$|\.zip$|\.pending$|Mapping\.json|Resources\.json|DoNotShip|DontShipIt/i.test(rel),rel)
 const bytes=fs.readFileSync(full)
 hashes.push(sha(bytes)+'  '+rel)
 for(const needle of needles)assert(!bytes.includes(needle),'Forbidden content in '+rel)
}
const list=path.join(root,'Builds/Verification/Evan/Player.sha256')
fs.writeFileSync(list,hashes.sort().join('\n')+'\n')
console.log('PASS',hashes.length,'release files,',needles.length,'byte probes/file, 3 approved StreamingAssets, exact field checks')
