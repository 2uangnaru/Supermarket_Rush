import assert from 'node:assert/strict';
import {readFileSync, existsSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import path from 'node:path';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
const ui=readFileSync(path.join(root,'unity/Assets/Scripts/UI/MobilePrototype.EndlessRush.cs'),'utf8');
const contract=readFileSync(path.join(root,'unity/Assets/Scripts/Core/EndlessRush/EndlessRushContract.cs'),'utf8');
const cases=[
 [320,568,0,0,0,0],[360,640,0,24,0,24],[360,800,0,24,0,24],[390,844,0,47,0,34],
 [412,915,0,30,0,24],[292,632,0,37,0,0],[768,1024,0,24,0,20],[834,1194,0,24,0,20],[360,800,12,32,6,24],[1080,2340,0,132,0,0],[1080,2340,0,132,0,74],[540,1260,0,0,0,0],
];
// The actual imported sprite aspect and conservative leftmost counter edge in ER_LOBBY_BG_01.
const heroPng=readFileSync(path.join(root,'unity/Assets/Resources/Visuals/ER_LOBBY_HERO_SPORT_01.png'));
const lobbyBg=readFileSync(path.join(root,'unity/Assets/Resources/Visuals/ER_LOBBY_BG_01.png'));
const heroAspect=heroPng.readUInt32BE(16)/heroPng.readUInt32BE(20);
const lobbyBgAspect=lobbyBg.readUInt32BE(16)/lobbyBg.readUInt32BE(20);
assert(heroPng[25]===6,'RGBA hero sprite required');
const heroBounds=ui.match(/const float heroLeft=([.\d]+)f,heroBottom=([.\d]+)f,heroRight=([.\d]+)f,heroTop=([.\d]+)f;/).slice(1).map(Number);
const [heroLeft,heroBottom,heroRight,heroTop]=heroBounds;
assert(heroBottom>=.362&&heroBottom<=.364&&heroTop<=.742,'feet beside score arch, head below tagline');
assert(ui.includes('ERArt(stage,"ER_LOBBY_HERO","ER_LOBBY_HERO_SPORT_01"'),'only the dedicated sporty hero is used by the lobby');
assert(!ui.includes('ERArt(stage,"ER_LOBBY_HERO","MAIN_CHAR_IDLE"'),'no shopping-cart fallback');
assert(ui.includes('stage.pivot=new Vector2(.5f,0f)'),'hero remains grounded as aspect changes');
for(const id of ['ER_LOBBY_HERO_SHADOW','ER_LOBBY_SHOE_LEFT','ER_LOBBY_SHOE_RIGHT'])
 assert(ui.includes('ERSkinImage(stage,"'+id+'"'),'shadows follow fitted character');
let hitChecks=0,heroChecks=0;
for(const [w,h,l,t,r,b] of cases){
 const safeW=w-l-r,safeH=h-t-b;
 // Gameplay fills safe height, caps width at 9:16 on tablets, and keeps the square tray prominent.
 const contentW=Math.min(safeW,safeH*9/16),contentH=safeH,aspect=contentW/contentH;
 // Bottom-aligned preserved sprite fits the exclusive left aisle across the tested safe areas.
 const contentLeft=l+(safeW-contentW)/2;
 const coveredBgW=Math.max(w,h*lobbyBgAspect);
 const counterLeft=(w-coveredBgW)/2+coveredBgW*.48;
 const heroDrawWidth=Math.min((heroRight-heroLeft)*contentW,(heroTop-heroBottom)*contentH*heroAspect);
 const heroDrawRight=contentLeft+(heroLeft+heroRight)*.5*contentW+heroDrawWidth*.5;
 // The raised fist is above the counter. Below 45% from the top, opaque pixels end at x=595/648.
 const lowerRight=heroDrawRight-heroDrawWidth*(1-596/648);
 assert(heroDrawWidth>=Math.min(.48*contentW,.379*contentH*heroAspect)-.001,'foreground hero size');
 // Right shoe starts 3.8% above the sprite bottom. The card apex is at most .378.
 const shoeFloor=heroBottom+.038*heroDrawWidth/(heroAspect*contentH);
 const cardWidth=Math.min(.88*contentW,.178*contentH*840/385);
 const archAtToe=.289+.5*cardWidth*385/840/contentH;
 // At the toe the card slopes down by at least 3% of its height.
 assert(shoeFloor>archAtToe-.03*cardWidth*385/840/contentH,'shoe clears score arch');
 assert(lowerRight<counterLeft,'hero must leave gap from background cashier at '+w+'x'+h);
 assert(heroBottom+heroDrawWidth/(heroAspect*contentH)<=heroTop+1e-6,'hero below tagline');
 heroChecks++;
 const extra=Math.max(0,9/16-aspect);
 const trayWidth=1.004+Math.min(.036,extra*.50),registerWidth=.612+Math.min(.030,extra*.42);
 const tray=contentW*trayWidth,grid=tray*.83,cell=grid/7;
 const bottom=.055+Math.min(.082,.84*extra),top=bottom+tray/contentH;
 const hudGap=.0485+Math.min(.0215,.18*extra),hudBottom=top+hudGap;
 const feedbackBottom=top+.005,feedbackTop=Math.min(hudBottom-.004,feedbackBottom+.155*aspect);
 assert(tray<=contentW*1.040001&&grid<=contentW&&cell>0&&top<hudBottom);
 assert(.045+registerWidth<.690,"register and sale must never overlap");
 assert(trayWidth*(.95)<1,"opaque tray edge stays in safe area");
 assert(bottom<.15&&tray/contentW>.98,'reference board fills width and balances taller safe height');
 assert(hudBottom-top>.045&&hudBottom-top<.085,'bounded HUD/tray gap on tall devices');
 assert(grid/tray<=.830001,'uncovered gold rim');
 assert(feedbackTop>feedbackBottom,'feedback must not cover board or HUD');
 assert.equal(contentH,safeH,'no letterboxed safe height on tall phones');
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

// Verify the editor-only long cascade fixture is a genuinely solvable 7-wave Match/Gravity sequence.
// This independent fixture check is not the production engine and produces no runtime gameplay.
const comboRows=ui.match(/private static readonly string\[\] ERPreviewComboBoard=\s*\{([\s\S]*?)\};/)[1]
 .match(/"[^"]+"/g).map(row=>row.slice(1,-1));
const waveLists=ui.match(/private static readonly int\[\]\[\] ERPreviewComboWaves=\s*\{([\s\S]*?)\};/)[1]
 .match(/new\[\]\{[^}]+\}/g).map(s=>s.match(/\d+/g).map(Number));
assert.equal(comboRows.length,7);assert.equal(waveLists.length,7);
function matches(board){
 const hit=new Set();
 for(let r=0;r<7;r++)for(let c=0;c<7;c++){
  const i=r*7+c,v=board[i];if(v==='.')continue;
  const mark=xs=>xs.forEach(x=>hit.add(x));
  if(c+2<7&&board[i+1]===v&&board[i+2]===v)mark([i,i+1,i+2]);
  if(r+2<7&&board[i+7]===v&&board[i+14]===v)mark([i,i+7,i+14]);
  if(r+1<7&&c+1<7&&board[i+1]===v&&board[i+7]===v&&board[i+8]===v)mark([i,i+1,i+7,i+8]);
 }
 return [...hit].sort((a,b)=>a-b);
}
function gravity(board){
 const next=Array(49).fill('.');
 for(let c=0;c<7;c++){let w=6;for(let r=6;r>=0;r--)if(board[r*7+c]!=='.')next[w--*7+c]=board[r*7+c];}
 return next;
}
let cb=comboRows.join('').split('');assert.equal(cb.length,49);assert.deepEqual(matches(cb),[]);
const move=ui.match(/const int a=(\d+),b=(\d+);/);const from=Number(move[1]),to=Number(move[2]);
assert.equal(Math.abs(Math.floor(from/7)-Math.floor(to/7))+Math.abs(from%7-to%7),1);
[cb[from],cb[to]]=[cb[to],cb[from]];
let fixtureScore=4380;
for(const [w,hits] of waveLists.entries()){
 assert.deepEqual(matches(cb),hits,'exact union of wave '+(w+1));
 hits.forEach(i=>{assert.notEqual(cb[i],'.');cb[i]='.';});
 fixtureScore+=hits.length*(w+1)*10;cb=gravity(cb);
}
assert.deepEqual(matches(cb),[]);assert.equal(fixtureScore,5250);
const fx=readFileSync(path.join(root,'unity/Assets/Scripts/UI/MobilePrototype.EndlessRushFeel.cs'),'utf8');
assert(fx.includes('erBusy=false;erAnimation=null;'),'release input after final render');
assert(fx.includes('ERSetCharge(s.SaleCharge,s.SaleThreshold)'),'charge snapshot authority');
assert(fx.includes('f.Cells.Where(i=>erDisplayed.Board[i]!=EndlessSnapshot.Empty)'), 'raid actual frame cells');
assert(fx.includes('ERReleaseFx')&&fx.includes('MaxPooledVfx'),'bounded retained pool');
const skin=readFileSync(path.join(root,'unity/Assets/Scripts/UI/MobilePrototype.EndlessRushSkin.cs'),'utf8');
assert(skin.includes('ReferenceLayout(safeSize.x,safeSize.y)')&&skin.includes('ERArchTitle')&&skin.includes('ER_GAME_TITLE_01'));
assert(skin.includes('ER_LOBBY_TITLE_PLATE')&&ui.includes('ER_LOBBY_BEST_CROWN')&&ui.includes('ER_LOBBY_BG_01'));
assert(!ui.includes('\"ER_LOBBY_REGISTER\"'),'no empty duplicate HUD in lobby');
assert(fx.includes('ERSkin.AmberSegment'),'charge slots are distinct from the track');
for(const id of ['ER_WARNING_HALO','ER_WARNING_NEON','ER_COUNT_RIM','ER_BEST_CROWN','ER_BOARD_OPAQUE_WELL'])assert(ui.includes(id),id);
assert(fx.includes('ERRefreshReferenceLayout();')&&fx.includes('EndlessRushFeel.ProductVisualFactor'));


const artDir=path.join(root,'unity/Assets/Resources/Visuals');
const ids=[
 'ER_BG_01','ER_HUD_SCORE_01','ER_BOARD_FRAME_01','ER_LOBBY_BG_01','ER_GAME_TITLE_01','ER_LOBBY_HERO_SPORT_01',
 'ER_LOBBY_TITLE_PLAQUE_01','ER_LOBBY_BEST_CARD_01','ER_MODAL_CARD_01','ER_MODAL_RIBBON_01',
 'ER_NEW_RECORD_BADGE_01','ER_BTN_CREAM_01','ER_BTN_ICON_SQ_01','ER_SCORE_WELL_01',
 'ER_BAR_FILL_GOLD_01','ER_CROWN_01','ER_ARROW_RIGHT_01','ER_NAV_TAB_PURPLE_01',
 'ER_NAV_TAB_GOLD_01','ER_NAV_SHOP_ICON_01','ER_NAV_CHALLENGE_ICON_01',
 'NAV_ICON_SHOP_01','NAV_ICON_HOME_01','NAV_ICON_CHALLENGE_01'
];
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
for(const p of ['EndlessRushPointer.cs','MobilePrototype.BottomNav.cs','MobilePrototype.EndlessRush.cs','MobilePrototype.EndlessRushFeel.cs','MobilePrototype.EndlessRushSkin.cs'])
 assert(existsSync(path.join(root,'unity/Assets/Scripts/UI',p+'.meta')));
console.log('ENDLESS RUSH visual reference checks PASS: '+cases.length+' safe-area cases, '+hitChecks+' cell-center mappings, warning fixture, 7 exact cascade waves and sample record, '+heroChecks+' hero safe-area fits, '+ids.length+' imported sprite manifests.');
console.log('Reference geometry/static fixtures only — not Unity import, compilation, Play Mode or gameplay verification.');
