import { readFileSync, writeFileSync } from 'node:fs';
import { deflateSync, inflateSync } from 'node:zlib';

// Orthographic renders of one lathed stamp. Units are relative to a 512px pose.
// Each pivot is the centre of the bottom plane, including the frames that show its underside.
const size = 512, samples = 2, renderSize = size * samples;
const atlasWidth = size * 4, atlasHeight = size * 3;
const pivotY = 0.29;
const elevation = radians(29);
const pngSignature=Buffer.from([137,80,78,71,13,10,26,10]);
const [inkFile, atlasFile] = process.argv.slice(2);
if (!inkFile || !atlasFile) throw new Error('Usage: node render-pose-atlas.mjs INK.png ATLAS.png');
const ink = decode(readFileSync(inkFile));

// Profile knots are [radius, height]. Continuous tooling fillets flank the brass bands.
const profiles = [
    ['rubber', [[.386,0],[.405,.008],[.417,.024],[.419,.038],[.410,.053]]],
    ['gold',   [[.410,.053],[.423,.060],[.431,.073],[.429,.093],[.419,.103],[.406,.105]]],
    ['base',   [[.406,.105],[.417,.114],[.418,.141],[.408,.165],[.387,.195],[.351,.215],[.302,.227],[.172,.228]]],
    ['gold',   [[.172,.228],[.157,.232],[.158,.243],[.157,.257],[.144,.270],[.117,.278],[.092,.279]]],
    ['handle', [[.092,.279],[.079,.299],[.081,.331],[.101,.365],[.142,.405],[.169,.456],
                [.174,.504],[.154,.555],[.117,.591],[.064,.610],[.000,.614]]],
];
const diskRadius = profiles[0][1][0][0];

// First half rolls right into contact. Lift peels the base towards the opposite side.
const poses = [[-63,-11],[-54,-9],[-44,-7],[-27,-4],[-12,-1],[0,0],
    [-10,2],[-23,5],[-37,9],[-51,13],[-64,16]];
const atlas = Buffer.alloc(atlasWidth * atlasHeight * 4);
for (let i = 0; i < poses.length; i++) {
    const frame = render(...poses[i]);
    for (let y = 0; y < size; y++) {
        const offset = (Math.floor(i/4) * size + y) * atlasWidth + (i % 4) * size;
        frame.copy(atlas, offset * 4, y * size * 4, (y + 1) * size * 4);
    }
}
writeFileSync(atlasFile, encode(atlasWidth, atlasHeight, atlas));

function render(pitch, roll) {
    const ca = Math.cos(radians(pitch)), sa = Math.sin(radians(pitch));
    const cb = Math.cos(radians(roll)), sb = Math.sin(radians(roll));
    const ce = Math.cos(elevation), se = Math.sin(elevation);
    const light = normalize([-.58,.75,.63]);
    const fill = normalize([.64,.41,.65]);
    const specular = normalize([light[0],light[1],light[2]+1]);
    const rim = normalize([.75,.72,-.32]);
    const buffer = Buffer.alloc(renderSize * renderSize * 4);
    const depth = new Float32Array(renderSize * renderSize).fill(-Infinity);
    const sides = 128;

    function turn(x,y,z) {
        const dy = ca*y - sa*z, dz = sa*y + ca*z;
        const xx = cb*x - sb*dy, yy = sb*x + cb*dy;
        return [xx, ce*yy-se*dz, se*yy+ce*dz];
    }
    function point(x,y,z,nx,ny,nz) {
        const [px,py,d] = turn(x,y,z);
        return [(px+.5)*renderSize, (1-pivotY-py)*renderSize, d, ...turn(nx,ny,nz), x, z, y];
    }
    for (const [material, knots] of profiles) {
        let previous;
        for (let k = 0; k <= (knots.length-1)*5; k++) {
            const t = k/5;
            const [radius,y] = spline(knots,t);
            const [r0,y0] = spline(knots, Math.max(0,t-.002));
            const [r1,y1] = spline(knots, Math.min(knots.length-1,t+.002));
            const [radial, vertical] = normalize([y1-y0,r0-r1]);
            const row = Array.from({length:sides+1}, (_,j) => {
                const angle = 2*Math.PI*j/sides, cos = Math.cos(angle), sin = Math.sin(angle);
                return point(radius*cos,y,radius*sin,radial*cos,vertical,radial*sin);
            });
            if (previous) for (let j=0; j<sides; j++) {
                triangle(previous[j], previous[j+1], row[j], material);
                triangle(row[j], previous[j+1], row[j+1], material);
            }
            previous = row;
        }
    }
    const centre = point(0,-.0001,0,0,-1,0);
    for (let j=0; j<sides; j++) {
        const a = 2*Math.PI*j/sides, b = 2*Math.PI*(j+1)/sides;
        triangle(centre,
            point(diskRadius*Math.cos(a),-.0001,diskRadius*Math.sin(a),0,-1,0),
            point(diskRadius*Math.cos(b),-.0001,diskRadius*Math.sin(b),0,-1,0),'face');
    }

    function triangle(a,b,c,material) {
        if (a[5] <= 0 && b[5] <= 0 && c[5] <= 0) return;
        const area = cross(b[0]-a[0], b[1]-a[1], c[0]-a[0], c[1]-a[1]);
        if (Math.abs(area) < .001) return;
        const minX = Math.max(0,Math.floor(Math.min(a[0],b[0],c[0])));
        const maxX = Math.min(renderSize-1,Math.ceil(Math.max(a[0],b[0],c[0])));
        const minY = Math.max(0,Math.floor(Math.min(a[1],b[1],c[1])));
        const maxY = Math.min(renderSize-1,Math.ceil(Math.max(a[1],b[1],c[1])));
        for (let y=minY; y<=maxY; y++) for (let x=minX; x<=maxX; x++) {
            const dx=x+.5-a[0], dy=y+.5-a[1];
            const wb=cross(dx,dy,c[0]-a[0],c[1]-a[1])/area;
            const wc=cross(b[0]-a[0],b[1]-a[1],dx,dy)/area;
            const wa=1-wb-wc;
            if (wa<0 || wb<0 || wc<0) continue;
            const p=y*renderSize+x;
            const interp=j=>wa*a[j]+wb*b[j]+wc*c[j];
            const d=interp(2);
            if (depth[p] >= d) continue;
            const n=normalize([interp(3),interp(4),interp(5)]);
            if (n[2] < -.02) continue;
            const xx=interp(6), zz=interp(7), h=interp(8);
            const color=shade(material,n,xx,zz,h);
            depth[p]=d;
            for(let k=0; k<3; k++) buffer[p*4+k]=color[k];
            buffer[p*4+3]=255;
        }
    }

    function shade(material,n,x,z,h) {
        const diffuse=Math.max(0,dot(n,light));
        const bounce=Math.max(0,dot(n,fill));
        const glint=Math.max(0,dot(n,specular));
        const edge=Math.pow(1-Math.min(1,Math.max(0,n[2])),3)*Math.max(0,dot(n,rim));
        let rgb, value, shine;
        switch (material) {
            case 'face': {
                const radial=Math.hypot(x,z)/diskRadius;
                const u=.5+x/(diskRadius*1.85), v=.5-z/(diskRadius*1.85);
                const ix=Math.floor(u*ink.width), iy=Math.floor(v*ink.height);
                const p=(iy*ink.width+ix)*4;
                const alpha=(ix>=0 && ix<ink.width && iy>=0 && iy<ink.height?ink.pixels[p+3]:0)/255;
                const pad=[238,168,100];
                const deep = alpha && ink.pixels[p] > ink.pixels[p+1]*1.45;
                const detail = deep ? [154,31,23] : [251,203,133];
                rgb = radial > .96 ? [168,47,28] : pad.map((channel,i)=>channel*(1-alpha)+detail[i]*alpha);
                value=.79+.22*diffuse+.09*bounce-.10*Math.pow(radial,4);
                shine=0;
                break;
            }
            case 'gold':
                rgb=[255,170,68]; value=.56+.45*diffuse+.23*bounce;
                shine=43*glint**22+18*glint**6+24*edge; break;
            case 'rubber':
                rgb=[190,39,27]; value=.54+.47*diffuse+.18*bounce;
                shine=11*glint**16+12*edge; break;
            case 'base':
                rgb=[226,55,38]; value=.61+.43*diffuse+.19*bounce-.09*(1-(h-.105)/.123);
                shine=32*glint**28+10*glint**8+23*edge; break;
            default:
                rgb=[231,49,36]; value=.51+.53*diffuse+.23*bounce-.08*Math.max(0,1-(h-.28)/.20);
                shine=45*glint**31+27*glint**13+28*edge; break;
        }
        return rgb.map((channel,i)=>Math.round(Math.min(255,Math.max(0,channel*value+shine*[1,.88,.70][i]))));
    }
    const output=Buffer.alloc(size*size*4);
    for(let y=0; y<size; y++) for(let x=0; x<size; x++) {
        let count=0, r=0, g=0, b=0;
        for(let dy=0;dy<samples;dy++) for(let dx=0;dx<samples;dx++) {
            const p=((y*samples+dy)*renderSize+x*samples+dx)*4;
            if(buffer[p+3]) { count++; r+=buffer[p]; g+=buffer[p+1]; b+=buffer[p+2]; }
        }
        if (!count) continue;
        const p=(y*size+x)*4;
        output[p]=Math.round(r/count); output[p+1]=Math.round(g/count);
        output[p+2]=Math.round(b/count); output[p+3]=Math.round(count*255/(samples*samples));
    }
    return output;
}

function spline(knots,t) {
    const i=Math.min(knots.length-2,Math.floor(t)), u=t-i;
    const a=knots[Math.max(0,i-1)], b=knots[i], c=knots[i+1], d=knots[Math.min(knots.length-1,i+2)];
    return b.map((v,k)=>.5*(2*v+(c[k]-a[k])*u+(2*a[k]-5*v+4*c[k]-d[k])*u*u+
        (3*v-3*c[k]+d[k]-a[k])*u*u*u));
}
function radians(degrees) { return degrees * Math.PI / 180; }
function normalLength(v) { return Math.hypot(...v) || 1; }
function normalize(v) { const m=normalLength(v); return v.map(x=>x/m); }
function dot(a,b) { return a[0]*b[0]+a[1]*b[1]+a[2]*b[2]; }
function cross(ax,ay,bx,by) { return ax*by-ay*bx; }


function decode(png) {
    const width=png.readUInt32BE(16), height=png.readUInt32BE(20);
    if(png[24]!==8 || png[25]!==6 || png[28]!==0) throw new Error('Expected a non-interlaced RGBA8 ink PNG');
    const pieces=[];
    for(let k=8;k<png.length;) {
        const length=png.readUInt32BE(k);
        if(png.toString('ascii',k+4,k+8)==='IDAT') pieces.push(png.subarray(k+8,k+8+length));
        k+=length+12;
    }
    const source=inflateSync(Buffer.concat(pieces));
    const stride=width*4, pixels=Buffer.alloc(stride*height);
    for(let y=0;y<height;y++) {
        const type=source[y*(stride+1)];
        if(type>4) throw new Error('Invalid PNG filter');
        for(let x=0;x<stride;x++) {
            const i=y*stride+x, left=x>=4?pixels[i-4]:0, top=y?pixels[i-stride]:0, topLeft=y&&x>=4?pixels[i-stride-4]:0;
            const predictors=[0,left,top,Math.floor((left+top)/2),paeth(left,top,topLeft)];
            pixels[i]=source[y*(stride+1)+x+1]+predictors[type];
        }
    }
    return {width,height,pixels};
}
function paeth(a,b,c) {
    const p=a+b-c, da=Math.abs(p-a), db=Math.abs(p-b), dc=Math.abs(p-c);
    if(da<=db&&da<=dc) return a;
    return db<=dc?b:c;
}
function encode(width,height,pixels) {
    const header=Buffer.alloc(13);
    header.writeUInt32BE(width,0); header.writeUInt32BE(height,4); header[8]=8; header[9]=6;
    const stride=width*4, body=Buffer.alloc((stride+1)*height);
    for(let y=0;y<height;y++) {
        body[y*(stride+1)]=1;
        for(let x=0;x<stride;x++) body[y*(stride+1)+1+x]=pixels[y*stride+x]-(x>=4?pixels[y*stride+x-4]:0);
    }
    return Buffer.concat([pngSignature,chunk('IHDR',header),chunk('IDAT',deflateSync(body,{level:9})),chunk('IEND',Buffer.alloc(0))]);
}
function chunk(tag,data) {
    const result=Buffer.alloc(data.length+12);
    result.writeUInt32BE(data.length);
    result.write(tag,4);
    data.copy(result,8);
    let crc=-1;
    for(let i=4;i<result.length-4;i++) {
        crc^=result[i];
        for(let j=0;j<8;j++) crc=(crc>>>1)^((crc&1)?0xedb88320:0);
    }
    result.writeUInt32BE((crc^-1)>>>0,result.length-4);
    return result;
}
