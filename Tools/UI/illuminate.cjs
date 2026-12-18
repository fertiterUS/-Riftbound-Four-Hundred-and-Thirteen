// In-house cloth grain and painted panel edges. No input images or lettering.
const fs=require('node:fs'),z=require('node:zlib'),path=require('node:path');
const dir=path.resolve(__dirname,'../../Assets/Resources/Press');
function u32(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function part(s,data){const b=Buffer.concat([Buffer.from(s),data]);return Buffer.concat([u32(data.length),b,u32(z.crc32(b))])}
function noise(x,y){
 let k=Math.imul(x,1597334677)^Math.imul(y,3812015801);
 k=Math.imul(k^(k>>>16),2246822519);k=Math.imul(k^(k>>>13),3266489917);
 return ((k^(k>>>16))>>>0)/4294967296-.5
}
const sat=t=>Math.max(0,Math.min(1,t)), lerp=(x,y,t)=>x+(y-x)*t;
function n(x,y){
 const X=Math.floor(x),Y=Math.floor(y),u=x-X,v=y-Y
 return lerp(lerp(noise(X,Y),noise(X+1,Y),u),lerp(noise(X,Y+1),noise(X+1,Y+1),u),v)
}
function paint(name,w,h,color){
 const b=Buffer.alloc(h*(w*4+1));let i=0;
 for(let y=0;y<h;y++){i++;for(let x=0;x<w;x++){
  for(const v of color(x,y,noise(x,y)))b[i++]=Math.round(sat(v/255)*255)
 }}
 fs.writeFileSync(path.join(dir,name+'.png'),Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),part('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),part('IDAT',z.deflateSync(b,{level:9})),part('IEND',Buffer.alloc(0))]))
}
paint('Livery',864,128,(x,y,g)=>{
 const a=Math.min(x,863-x), b=Math.min(y,127-y);
 const edge=Math.min(b-6,a-9-(b-6)*.68)+g*1.6+n(x/19,y/22)*2;
 const t=224+g*31+n(x/37,y/45)*21+n(x/3,y/3)*17+Math.sin(x*1.45)*5+Math.cos(y*2)*6;
 const c=t-(edge<2?60:edge<5?-18:0);
 return [c,c,c,255*sat(edge)]
})
// A manuscript's interlaced headband with tiny paint chips and foil lozenges.
paint('Headband',1920,24,(x,y,g)=>{
 const p=Math.abs((x+24)%48-24),d=p+Math.abs(2*y-23),v=Math.min(y,23-y);
 const gold=[216,163,76],blue=[29,48,83],red=[125,34,25],black=[54,23,14];
 let ink=v<2?black:v<4?gold:v<6?black:d<5?gold:d<13?red:d<16?gold:d<32?blue:d<35?gold:red;
 const j=16*n(x/50,y/5)+g*(ink===gold?78:25);
 return [...ink.map(i=>i+j),255]
})
