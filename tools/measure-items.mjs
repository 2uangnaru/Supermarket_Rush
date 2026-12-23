// Measures how easily players can tell product sprites apart, for ItemCatalog (docs/ITEM_DIRECTOR.md).
//   node tools/measure-items.mjs                 compare every pair with the table in ItemCatalog.cs
//   node tools/measure-items.mjs N=ITEM_13 P=ITEM_14   also print the C# rows for new products (letter=sprite)
//   node tools/measure-items.mjs --check         exit 1 when the table and the sprites disagree on which pairs are allowed
// Confusion 0..1 = .5 x (1 - mean CIELAB distance / 60) + .3 x HSV hue histogram (12 bins) overlap + .2 x 24 px silhouette IoU.
import {readFileSync} from 'node:fs';
import {inflateSync} from 'node:zlib';
import {fileURLToPath} from 'node:url';
const root=fileURLToPath(new URL('..',import.meta.url));

function png(path){
  const b=readFileSync(path);if(b.readUInt32BE(0)!==0x89504e47)throw new Error(path+' is not a PNG');
  let at=8,w,h,type;const data=[];
  while(at<b.length){const n=b.readUInt32BE(at),t=b.toString('latin1',at+4,at+8),d=b.subarray(at+8,at+8+n);at+=12+n;
    if(t==='IHDR'){w=d.readUInt32BE(0);h=d.readUInt32BE(4);type=d[9];if(d[8]!==8||d[12]||![2,6].includes(type))throw new Error(path+': need 8-bit RGB(A), not interlaced');}
    else if(t==='IDAT')data.push(d);}
  const bpp=type===6?4:3,raw=inflateSync(Buffer.concat(data)),line=w*bpp,out=Buffer.alloc(line*h);
  for(let y=0;y<h;y++){const f=raw[y*(line+1)];for(let x=0;x<line;x++){
    const v=raw[y*(line+1)+1+x],l=x>=bpp?out[y*line+x-bpp]:0,u=y?out[(y-1)*line+x]:0,c=y&&x>=bpp?out[(y-1)*line+x-bpp]:0;
    const p=l+u-c,pa=Math.abs(p-l),pb=Math.abs(p-u),pc=Math.abs(p-c),paeth=pa<=pb&&pa<=pc?l:pb<=pc?u:c;
    out[y*line+x]=v+[0,l,u,(l+u)>>1,paeth][f];}}
  return {w,h,bpp,px:out};
}
const lin=v=>(v/=255)<=.04045?v/12.92:((v+.055)/1.055)**2.4;
function lab(r,g,b){[r,g,b]=[lin(r),lin(g),lin(b)];const f=t=>t>.008856?Math.cbrt(t):7.787*t+16/116;
  const x=f((.4124*r+.3576*g+.1805*b)/.95047),y=f(.2126*r+.7152*g+.0722*b),z=f((.0193*r+.1192*g+.9505*b)/1.08883);return [116*y-16,500*(x-y),200*(y-z)];}
const hueBin=(r,g,b)=>{const mx=Math.max(r,g,b),d=mx-Math.min(r,g,b);if(!d)return 0;return Math.min(11,Math.floor((mx===r?((g-b)/d+6)%6:mx===g?(b-r)/d+2:(r-g)/d+4)*2));};
function features(path){
  const {w,h,bpp,px}=png(path),mean=[0,0,0],hue=new Array(12).fill(0),mask=new Array(576).fill(0);let n=0;
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){const i=(y*w+x)*bpp;if(bpp===4&&px[i+3]<128)continue;
    const [L,a,b]=lab(px[i],px[i+1],px[i+2]);mean[0]+=L;mean[1]+=a;mean[2]+=b;n++;mask[Math.floor(y*24/h)*24+Math.floor(x*24/w)]++;
    hue[hueBin(px[i],px[i+1],px[i+2])]++;}
  const cell=w*h/576;return {mean:mean.map(v=>v/n),hue:hue.map(v=>v/n),mask:mask.map(v=>v/cell>.5)};
}
// Warning floor colour (tile surface x threat tint), solved from the contrasts recorded for ITEM_01-12 on 22/12/2026.
const FLOOR=[35.5,41.9,-27.1],contrast=m=>Math.round(Math.hypot(...m.map((v,i)=>v-FLOOR[i])));
const parts=(a,b)=>({colour:Math.max(0,1-Math.hypot(...a.mean.map((v,i)=>v-b.mean[i]))/60),hue:a.hue.reduce((s,v,i)=>s+Math.min(v,b.hue[i]),0),
  shape:a.mask.filter((v,i)=>v&&b.mask[i]).length/a.mask.filter((v,i)=>v||b.mask[i]).length});
const confusion=p=>.5*p.colour+.3*p.hue+.2*p.shape;

const cs=readFileSync(root+'unity/Assets/Scripts/Core/ItemCatalog.cs','utf8');
const items=[...cs.matchAll(/I\('(\w)',"(ITEM_\d+)"/g)].map(m=>[m[1],m[2]]),max=+cs.match(/ConfusionMax=(\.\d+)/)[1];
const table=new Map([...cs.matchAll(/"(\w)(\w)",(\.\d+)/g)].flatMap(m=>[[m[1]+m[2],+m[3]],[m[2]+m[1],+m[3]]]));
const args=process.argv.slice(2),fresh=args.filter(a=>/^\w=\w+$/.test(a)).map(a=>a.split('='));
const all=[...items,...fresh],f=new Map(all.map(([c,v])=>[c,features(root+'unity/Assets/Resources/Visuals/'+v+'.png')]));
let worst=0,flips=[];
for(const m of cs.matchAll(/I\('(\w)',"ITEM_\d+".*?(?:true|false),(\d+)\)/g))if(Math.abs(contrast(f.get(m[1]).mean)-m[2])>1)flips.push(`${m[1]} warning contrast ${contrast(f.get(m[1]).mean)}, table ${m[2]}`);const rows=[];
for(let i=0;i<all.length;i++)for(let j=i+1;j<all.length;j++){
  const [a,b]=[all[i][0],all[j][0]],p=parts(f.get(a),f.get(b)),v=confusion(p),t=table.get(a+b);
  if(t===undefined){rows.push(`"${a}${b}",.${String(Math.min(99,Math.round(v*100))).padStart(2,'0')}`);continue;}
  worst=Math.max(worst,Math.abs(v-t));if((v>max)!==(t>max))flips.push(`${a}${b} measured ${v.toFixed(2)}, table ${t}`);
  if(args.includes('-v'))console.log(a+b,'table',t.toFixed(2),'measured',v.toFixed(2),'colour',p.colour.toFixed(2),'hue',p.hue.toFixed(2),'shape',p.shape.toFixed(2));
}
console.log(`${items.length} products, ${items.length*(items.length-1)/2} pairs; largest difference from the table ${worst.toFixed(2)}; pairs judged differently: ${flips.length?flips.join('; '):'none'}`);
for(const [c,v] of fresh)console.log(`Row for ItemCatalog.All: I('${c}',"${v}","Name","tên",false,${contrast(f.get(c).mean)})`);
if(rows.length)console.log('Rows for ItemCatalog.Pairs:\n  '+rows.join(','));
if(args.includes('--check')&&flips.length)process.exit(1);
