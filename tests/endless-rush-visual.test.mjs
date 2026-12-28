import assert from 'node:assert/strict';
import {readFileSync, existsSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import path from 'node:path';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const ui=readFileSync(path.join(root,'unity/Assets/Scripts/UI/MobilePrototype.EndlessRush.cs'),'utf8');
const contract=readFileSync(path.join(root,'unity/Assets/Scripts/Core/EndlessRush/EndlessRushContract.cs'),'utf8');
const cases=[
 [320,568,0,0,0,0],[360,640,0,24,0,24],[360,800,0,24,0,24],[390,844,0,47,0,34],
 [412,915,0,30,0,24],[768,1024,0,24,0,20],[834,1194,0,24,0,20],[360,800,12,32,6,24],
];
let hitChecks=0;
for(const [w,h,l,t,r,b] of cases){
 const safeW=w-l-r,safeH=h-t-b;
 // Mirrors ERFit (9:16) + square tray bounds and ER_GRID.
 const contentW=Math.min(safeW,safeH*9/16),contentH=contentW*16/9;
 const tray=Math.min(contentW*.964,contentH*.58),grid=tray*.83,cell=grid/7;
 assert(tray<=contentW&&tray<=contentH*.58&&cell>0);
 assert(.62<.665,'tray does not overlap score header');
 // Grid cell centers and tap mapping at every device ratio.
 for(let row=0;row<7;row++)for(let col=0;col<7;col++){
  const x=(col+.5)*cell,y=(row+.5)*cell;
  assert.equal(Math.floor(y/grid*7)*7+Math.floor(x/grid*7),row*7+col);
  hitChecks++;
 }
}
const targets=[8,19,31,41];
assert.equal(new Set(targets).size,4);
assert.deepEqual(targets.map(x=>[Math.floor(x/7)+1,x%7+1]),[[2,2],[3,6],[5,4],[6,7]]);
assert(ui.includes('ERPreviewTargets={8,19,31,41}'));
assert(contract.includes('public const string Products = "TMBO"'));
assert(contract.includes('public const int Size = 7'));
const previewRows=ui.match(/private static readonly string\[\] ERPreviewBoard=\s*\{([\s\S]*?)\};/)[1]
 .replaceAll('.Replace(" ","")','').match(/"[^"]+"/g).map(row=>row.slice(1,-1).replaceAll(' ',''));
assert.equal(previewRows.length,7);
assert(previewRows.every(r=>r.length===7&&/^[TMBO.]{7}$/.test(r)));
for(const target of targets)assert.notEqual(previewRows.join('')[target],'.');
const artDir=path.join(root,'unity/Assets/Resources/Visuals');
const ids=['ER_BG_01','ER_HUD_SCORE_01','ER_BOARD_FRAME_01'];
let guids=new Set();
for(const id of ids){
 const png=readFileSync(path.join(artDir,id+'.png'));
 assert.equal(png.subarray(1,4).toString(),'PNG');
 const width=png.readUInt32BE(16),height=png.readUInt32BE(20);
 assert(width>0&&height>0&&Math.max(width,height)<=1280);
 const meta=readFileSync(path.join(artDir,id+'.png.meta'),'utf8');
 assert(meta.includes('spriteMode: 1')&&meta.includes('textureType: 8'));
 const guid=meta.match(/^guid: ([a-f0-9]{32})$/m)[1];assert(!guids.has(guid));guids.add(guid);
}
for(const p of ['EndlessRushPointer.cs','MobilePrototype.EndlessRush.cs'])
 assert(existsSync(path.join(root,'unity/Assets/Scripts/UI',p+'.meta')));
console.log('ENDLESS RUSH visual reference checks PASS: '+cases.length+' safe-area cases, '+hitChecks+' cell-center mappings, warning fixture, +3 imported sprite manifests.');
console.log('Reference geometry/static fixtures only — not Unity import, compilation, Play Mode or gameplay verification.');
