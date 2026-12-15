// Original temporary Foley and atmosphere. 22.05 kHz mono PCM, deterministic seeds.
const fs=require('node:fs'), path=require('node:path')
module.exports=function render(ids,dir){
 for(const [i,id] of ids.entries()){
  const music=id.startsWith('MUS'),amb=id.startsWith('AMB'),loop=music||amb
  const metal=/IRON|KEY|BELL|HELMET/.test(id), paper=/PAPER|LEDGER|CLOTH|ENVELOPE|GLOVE|STRING/.test(id)
  const thud=/STAMP|GATE|DRAWER|IMPACT|CHAIR/.test(id)
  const rate=22050, length=music?16:amb?8:metal?1.32:thud?.83:.77,n=Math.floor(rate*length)
  let seed=3342+i,low=0,slow=0,prev=0
  const noise=()=>((seed=seed*16807%2147483647)/1073741824-1)
  const pulse=(hz,t)=>Math.sin(2*Math.PI*hz*t)
  const bytes=Buffer.alloc(44+n*2)
  bytes.write('RIFF');bytes.writeUInt32LE(36+n*2,4);bytes.write('WAVEfmt ',8);bytes.writeUInt32LE(16,16)
  bytes.writeUInt16LE(1,20);bytes.writeUInt16LE(1,22);bytes.writeUInt32LE(rate,24);bytes.writeUInt32LE(rate*2,28)
  bytes.writeUInt16LE(2,32);bytes.writeUInt16LE(16,34);bytes.write('data',36);bytes.writeUInt32LE(n*2,40)
  for(let k=0;k<n;k++){
   const t=k/rate,r=noise(),hi=r-prev;prev=r;low+=.08*(r-low);slow+=.012*(low-slow)
   let v=0
   if(music){
    const root=[110,130.8128,146.8324,123.4708][i%4],notes=[[0,7,14,12,10,7,5,2],[0,5,9,12,14,9,7,5],[0,7,12,16,14,12,7,4],[0,4,7,14,12,7,9,4]][i%4]
    for(let j=0;j<8;j++){
     const a=(t-j*2+16)%16,f=2*root*2**(notes[j]/12)
     v+=(1-Math.exp(-a*12))*Math.exp(-a*.96)*(.24*pulse(f,a)+.043*pulse(f*2.004,a)+.018*pulse(f*3.01,a))
    }
    v+=.08*pulse(root,t)+.045*pulse(root*1.501,t)
   }else if(amb){
    v=.06*slow+.015*low
    if(id.includes('CROWD'))v+=(.48*slow+.22*low+.024*pulse(149,t)*pulse(.62,t))*(id.endsWith('FADE')?1-t/length:id.includes('AFTER')?.22:1)
    if(id.endsWith('RAIN'))v+=.052*r+.13*low+(r>.995?.24:0)
    if(id.endsWith('WIND'))v+=(slow+.2*low)*(.29+.16*pulse(.245,t))
    if(id.includes('HAMMER'))v+=.13*pulse(218,t)*Math.exp(-12*(t%1.8))
   }else{
    const pattern=id.endsWith('LOCK_IRON')?[0,.31,.62]:id.endsWith('DRAWER')?[.02,.44]:/RUN|TAGS|WET_BOOT/.test(id)?[0,.16,.32,.51]:[0]
    for(const offset of pattern){
     let a=t-offset;if(a<0)continue
     const f=metal?(id.includes('BELL')?745:244+i*7):thud?68+i*1.25:150+i*10
     let s=metal?(.25*pulse(f,a)+.13*pulse(2.395*f,a)+.083*pulse(f*3.91,a))*Math.exp(-5*a)+.35*r*Math.exp(-56*a)
       :paper||id.endsWith('WAX')?(.36*low+.14*hi)*(.52+.38*pulse(6+i%5,a))*Math.sin(Math.min(1,a/.61)*Math.PI)
       :(.5*low+.32*pulse(f,a)+.08*pulse(f*1.64,a))*Math.exp(-(thud?12:21)*a)+.32*r*Math.exp(-66*a)
     if(id.endsWith('DRAWER')&&!offset)s=.35*low*Math.sin(Math.PI*Math.min(1,a/.45))
     if(id.endsWith('WAX'))s+=.5*r*Math.exp(-52*Math.abs(a-.2))
     if(id.includes('FAR')||id.includes('DISTANT'))s*=.38
     v+=s
    }
   }
   v*=Math.min(1,t/(loop?.29:.003),(length-t)/(loop?.34:.04))
   bytes.writeInt16LE(Math.round(30000*Math.tanh(v)),44+k*2)
  }
  fs.writeFileSync(path.join(dir,id.toLowerCase()+'.wav'),bytes)
 }
}
