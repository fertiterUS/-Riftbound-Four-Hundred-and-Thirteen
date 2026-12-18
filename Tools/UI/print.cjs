// Deterministic print textures. No source bitmaps, words or game data are baked in.
const fs = require("node:fs"), zlib = require("node:zlib"), path = require("node:path");
const dir=path.resolve(__dirname,"../../Assets/Resources/Press");
fs.mkdirSync(dir,{recursive:true});
function uint(n){const v=Buffer.alloc(4);v.writeUInt32BE(n);return v}
function chunk(name,data){
    const body=Buffer.concat([Buffer.from(name),data]);
    return Buffer.concat([uint(data.length),body,uint(zlib.crc32(body))]);
}
function field(x,y){
    let k=Math.imul(x,0x92fe33b1)^Math.imul(y,0x693ee21b);
    k=Math.imul(k^(k>>>16),0x7feb352d);
    k=Math.imul(k^(k>>>15),0x846ca68b);
    return ((k^(k>>>16))>>>0)/4294967296;
}
const lerp=(a,b,f)=>a+(b-a)*f, sat=x=>Math.min(1,Math.max(0,x));
const smooth=x=>sat(x)**2*(3-2*sat(x));
function n(x,y){
    const i=Math.floor(x),j=Math.floor(y),u=smooth(x-i),v=smooth(y-j);
    return lerp(lerp(field(i,j),field(i+1,j),u),lerp(field(i,j+1),field(i+1,j+1),u),v)-.5;
}
function print(name,w,h,f){
    const b=Buffer.alloc((w*4+1)*h);
    let i=0;
    for(let y=0;y<h;++y){
        i++;
        for(let x=0;x<w;++x){
            const values=f(x,y,x/(w-1),y/(h-1),field(x,y)-.5);
            for(const v of values)b[i++]=Math.round(sat(v/255)*255);
        }
    }
    fs.writeFileSync(path.join(dir,name+".png"),Buffer.concat([
        Buffer.from("89504e470d0a1a0a","hex"),
        chunk("IHDR",Buffer.concat([uint(w),uint(h),Buffer.from([8,6,0,0,0])])),
        chunk("IDAT",zlib.deflateSync(b,{level:9})),chunk("IEND",Buffer.alloc(0))
    ]));
}
// Distressed calfskin, bookbinder's polish and tarnished edges.
print("Hide",1024,768,(x,y,u,v,g)=>{
    const d=Math.min(x,1023-x,y,767-y);
    const edge=Math.exp(-d/24);
    const veins=n(x/87,y/94)*11+n(x/19,y/12)*6+n(x/4,y/3)*6;
    const wear=Math.max(0,g+veins*.048+n(x/2,y/7)*.3-.5);
    const chalk=(1-v)*Math.pow(1-u,3);
    const grain=veins*.8+g*7+wear*24+(1-v)*4;
    const stain=edge*(9+10*g+wear*58);
    return [14+grain+stain+chalk*12,21+grain+stain*.74+chalk*12,23+grain+stain*.42+chalk*10,255];
});
print("Margin",1024,200,(x,y,u,v,g)=>{
    const f=n(x/174,y/23)*6+n(x/36,y/15)*7+n(x/6,y/2)*4+g*10;
    const lit=Math.exp(-v*3)*(10+8*(1-u));
    const speck=Math.max(0,g+.3*n(x/2,y/4)-.46)*75;
    return [11+f+lit*.68+speck,17+f+lit+speck,19+f+lit+speck*.7,255];
});
// Broken foil on the deckled top of the dialogue strip.
print("Foil",2048,32,(x,y,u,v,g)=>{
    const contour=11+2*n(x/160,0)+6*n(x/30,0)+5*n(x/5,1)+g*3;
    const d=y-contour;
    const m=n(x/18,0)*28+n(x/4,y/2)*25+g*61;
    const a=(d<0?sat(1+d/8)*.38:d<3.1?.95:Math.max(0,.26-d*.025));
    return [192+m,149+m,84+m*.68,255*a*(.82+.18*Math.sin(u*67))];
});
// Dry brush. Inner solid pigment on wide strokes, rough exposed fibres at the tails.
for(const side of [false,true]){
    print(side?"Swash":"Ribbon",768,112,(x,y,u,v,g)=>{
        const z=side?u:Math.abs(u-.5)*2;
        const depth=1-Math.abs(2*v-1);
        const strands=n(x/170,y/1.55)*.22+n(x/72,y/7)*.16+n(x/8,y/2)*.07;
        const bristle= n(x/181,y/7)*.58+n(x/42,y/2)*.29+g*.12;
        const end=1-z+(z**2)*strands*1.5;
        const a=smooth((depth-.06+strands*.66-.19*z**4)*5)*smooth(end*(side?1.65:2.3));
        let tone=202+bristle*79+n(x/13,y/8)*23+g*34;
        if(depth<.2)tone-=48;
        if(side && x<3)tone*=.78;
        return [tone,tone,tone,255*a*sat(1.02+bristle*.32+g*.11)];
    });
}
// Red woven, split-ended marker for a ledger or a chapter heading.
print("Bookmark",96,256,(x,y,u,v,g)=>{
    const edge=Math.min(x,95-x);
    const fold=n(x/26,y/170)*31+n(x/3,y/15)*16+g*37+Math.sin(x*Math.PI*.5)*4;
    const cut=255-y-Math.min(45,edge)*.9+n(x/3,y/3)*4+g*8;
    const gilt=(Math.abs(edge-7)<1.1 || Math.abs(edge-11)<.7 || Math.abs(cut-10)<1.5);
    const m=fold+Math.min(0,(edge-9)*5);
    return gilt?[207+m,156+m,86+m,196*sat(cut)]:[133+m,35+m*.51,29+m*.46,255*sat(cut)*sat(edge+g*3)];
});
// Hammered gold leaf. The title remains live TMP text, with UVs over each letter.
print("Gilding",192,192,(x,y,u,v,g)=>{
    const stains=n(x/21,y/15)*22+n(x/7,y/6)*25+n(x/4,y/2)*21;
    const abrasions=smooth((g+n(x/3,y/5)*.56-.48)*8)*89;
    const glint=31*Math.exp(-(((v+.24*u-.42)*6)**2))+10*Math.sin(v*20+u);
    const pigment=stains+glint+g*27-abrasions;
    return [246+pigment,206+pigment*1.16,136+pigment*1.31,255];
});
