// Generator V5 production progression (default run) on the JS reference engine. Run: node tests/production-v5.test.mjs
// Independent of the C# evaluator: replays, C#/JS graph parity against the verification block, and an exhaustive
// restock-history walk proving that from display Level 4 every winning state was reached after a wave that landed
// items and never after a wave that landed nothing (Sale trace cells, not the configured wave size).
import {readFileSync,existsSync} from 'node:fs';
import {start,play,solve,validMoves,hasSale,isTimed,key,retargetTurn,warningMoves} from '../prototype/core.mjs';
const read=p=>JSON.parse(readFileSync(new URL(p,import.meta.url),'utf8'));
let n=0;const assert=(x,m)=>{n++;if(!x)throw Error('production v5: '+m)};
// anyTiming (V5.2): at every move, every expired/not-yet combination of the timed events already past their countdown
// floor, so the walk holds every real expiry time of every timer (mixed with turn and chained events). Without it the
// walk uses the worst case (every timer expired), as the solver does.
function timings(l,s){
  const ev=l.rivalEvents||[],open=[];
  ev.forEach((e,k)=>{if(isTimed(e)&&s.timed&&s.timed[k]>=0&&s.turn+1-s.timed[k]>=warningMoves(e,retargetTurn(s,k)))open.push(k)});
  const out=[];for(let mask=0;mask<(1<<open.length);mask++){const f=ev.map(()=>false);open.forEach((k,b)=>{f[k]=!!(mask&(1<<b))});out.push(f)}
  return out;
}
// Bit 0: some wave landed >= 1 item on the way; bit 1: some fired wave landed 0. Union over every path (DAG by turn).
function history(l,budget=400000,anyTiming=false){
  const s0=start(l),idx=new Map([[key(s0),0]]),nodes=[{s:s0,mask:0}];
  let wins=0,winNoRefill=0,winAfterEmpty=0;
  for(let i=0;i<nodes.length;i++){
    const {s,mask}=nodes[i];
    if(s.status==='win'){wins++;if(!(mask&1))winNoRefill++;if(mask&2)winAfterEmpty++;continue}
    if(s.status!=='playing')continue;
    for(const m of validMoves(l,s.board))for(const ex of anyTiming?timings(l,s):[undefined]){
      const t=play(l,s,m,ex);let add=0;
      for(const e of t.trace)if(e.type==='sale')add|=e.cells.length>0?1:2;
      const h=key(t.state);let j=idx.get(h);
      if(j===undefined){if(nodes.length>=budget)return null;j=nodes.length;idx.set(h,j);nodes.push({s:t.state,mask:mask|add})}
      else nodes[j].mask|=mask|add;   // BFS by turn: a node's parents are all expanded before it
    }
  }
  return {states:nodes.length,wins,winNoRefill,winAfterEmpty};
}
// Key-order independent deep equality (canonical writers may order object keys differently).
const norm=x=>Array.isArray(x)?x.map(norm):x&&typeof x==='object'?Object.keys(x).sort().reduce((o,k)=>(o[k]=norm(x[k]),o),{}):x;
const same=(a,b)=>JSON.stringify(norm(a))===JSON.stringify(norm(b));
function checkCatalog(c,label,firstDisplay,approved,contiguous=true,historical=false){
  assert(c.schemaVersion===2&&typeof c.catalogVersion==='string'&&c.catalogVersion.startsWith('v5'),label+' header');
  assert(new Set(c.progression).size===c.progression.length&&c.progression.length===c.levels.length,label+' progression lists every level once');
  const byId=new Map(c.levels.map(l=>[l.id,l])),boards=new Set();
  c.progression.forEach((id,k)=>{
    const l=byId.get(id),display=contiguous?firstDisplay+k:l&&l.v5&&l.v5.display;
    if(historical)l.analysisRivalEra=2;
    assert(l&&l.v5&&l.v5.display===display&&display>=firstDisplay&&(k===0||display>byId.get(c.progression[k-1]).v5.display),label+' display '+display);
    assert(l.v5.target===l.v5.measured,label+' L'+id+' measured class = planned class');
    assert(['Easy','Normal','Hard','SuperHard'].includes(l.v5.target)&&l.v5.difficulty>=0&&l.v5.difficulty<=100,label+' L'+id+' class and score');
    const b=l.board.join('/');assert(!boards.has(b),label+' L'+id+' unique board');boards.add(b);
    let s=start(l);for(const m of l.expectedSolution){const v=play(l,s,m);assert(v.valid,label+' replay L'+id);s=v.state}
    assert(s.status==='win',label+' expected solution wins L'+id);
    if(display<=3){
      const a=approved.levels.find(x=>x.id===id);
      assert(a&&same(a.board,l.board)&&same(a.goal,l.goal)&&same(a.rivalEvents,l.rivalEvents)&&same(a.expectedSolution,l.expectedSolution)&&!hasSale(l),label+' L'+id+' is the approved level, no SALE');
      return;
    }
    assert(hasSale(l),label+' L'+id+' has a FLASH SALE from Level 4');
    const r=solve(l,start(l),500000);
    for(const p of ['states','winningTerminalStates','minMoves','validFirstMoves'])assert(r[p]===l.verification[p],label+' parity L'+id+' '+p+' got '+r[p]+' want '+l.verification[p]);
    assert(same(r.winningStealCounts,l.verification.winningStealCounts),label+' parity steals L'+id);
    const h=history(l);
    assert(h&&h.states===r.states&&h.wins===r.winningTerminalStates,label+' L'+id+' history walk complete');
    assert(h.winNoRefill===0,label+' L'+id+' every winning state had a landed restock ('+h.winNoRefill+' without)');
    assert(h.winAfterEmpty===0,label+' L'+id+' no winning state after an empty wave ('+h.winAfterEmpty+')');
    // Timed rivals: the same two facts at every expiry time of every timer, not only the worst case.
    if((l.rivalEvents||[]).some(isTimed)){
      const t=history(l,1200000,true);
      assert(t&&t.states>=h.states,label+' L'+id+' any-timing walk complete');
      assert(t.winNoRefill===0&&t.winAfterEmpty===0,label+' L'+id+' at every timer expiry: no win without restock ('+t.winNoRefill+') or after an empty wave ('+t.winAfterEmpty+')');
      timedChecked++;
    }
  });
}
let timedChecked=0;
const approved=read('../levels/prototype_levels.json');
const prod=read('../levels/production_v5_levels.json');
assert(prod.progression.length===20,'production has 20 levels');
checkCatalog(prod,'production',1,approved);
// The Unity mirror carries the same order and metadata.
const mirror=read('../unity/Assets/Resources/ProductionV50Levels.json');
assert(same(mirror.progression,prod.progression)&&mirror.meta.length===20&&mirror.meta.every((m,k)=>m.display===k+1&&m.id===prod.progression[k]),'unity mirror order and meta');
// Default run since 23/12/2026: the 50-level journey (ĐỀ XUẤT), same per-level gates on the JS engine, four classes, every product known to the engine.
const journey=read('../levels/production_journey_levels.json');
assert(journey.progression.length===50,'journey has 50 levels');
checkCatalog(journey,'journey',1,approved);
const journeyMirror=read('../unity/Assets/Resources/ProductionLevels.json');
assert(same(journeyMirror.progression,journey.progression)&&journeyMirror.meta.length===50&&journeyMirror.levels.every((l,k)=>l.id===journey.progression[k]&&l.difficultyClass===journeyMirror.meta[k].measured&&journeyMirror.meta[k].display===k+1),'journey mirror order, meta and badge class');
assert(['Easy','Normal','Hard','SuperHard'].every(c=>journey.levels.some(l=>l.v5.measured===c)),'journey uses the four classes');
// Experimental scale pack (display 21-50, slots without a candidate are left out, not filled): same gates per level,
// never part of the default run.
const scaleUrl=new URL('../levels/v5_scale_21_50_experimental.json',import.meta.url);
if(existsSync(scaleUrl)){const sc=read('../levels/v5_scale_21_50_experimental.json');checkCatalog(sc,'scale',21,approved,false,true);
  assert(sc.levels.every(l=>!prod.levels.some(p=>p.board.join('/')===l.board.join('/'))),'scale boards differ from production')}
// The HUD difficulty badge reads the official measured V5 class from the mirror (difficultyClass), never a heuristic.
const classes=['Easy','Normal','Hard','SuperHard'];
assert(mirror.levels.every((l,k)=>l.difficultyClass===mirror.meta[k].measured&&classes.includes(l.difficultyClass)),'unity mirror difficultyClass = official measured class');
// V5.1 (ĐỀ XUẤT): candidate progression and scale pack on the V5.1 classifier, never the default run. Same per-level gates,
// plus mechanics that must really happen on the JS engine: an adaptive zone announced away from its authored cells
// somewhere in the reachable graph, chained multi-rival events, turn and timer mixed, several SALE waves.
const zoneIdx=(l,z)=>z.map(([r,c])=>(r-1)*l.columns+c-1).sort((a,b)=>a-b).join(',');
function relocates(l,budget=200000){
  const ev=l.rivalEvents||[];if(!ev.some(e=>e.zoneMode==='replenish'||e.zoneMode==='relocate'))return false;
  const s0=start(l),seen=new Set([key(s0)]),q=[s0];
  for(let i=0;i<q.length&&q.length<budget;i++){
    const s=q[i];
    if(s.zones&&s.zones.some((z,k)=>z&&z.slice().sort((a,b)=>a-b).join(',')!==zoneIdx(l,ev[k].zone)))return true;
    if(s.status!=='playing')continue;
    for(const m of validMoves(l,s.board)){const t=play(l,s,m).state,h=key(t);if(!seen.has(h)){seen.add(h);q.push(t)}}
  }
  return false;
}
// Candidate catalogs per generator version (ĐỀ XUẤT, never the default run): V5.1 stays as regression, V5.2 is current.
for(const v of ['v5.1','v5.2']){
const tag=v.replace('.','_');
const v51=[['../levels/production_'+tag+'_balanced.json',v+' balanced',1,true],['../levels/'+tag+'_scale_21_50_experimental.json',v+' scale',21,false]]
  .filter(([p])=>existsSync(new URL(p,import.meta.url))).map(([p,label,first,contiguous])=>{const c=read(p);checkCatalog(c,label,first,approved,contiguous,v==='v5.1');return c});
if(v51.length){
  const all=v51.flatMap(c=>c.levels.filter(l=>l.v5.display>=4));
  assert(v51.every(c=>c.catalogVersion.startsWith(v)),v+' catalog versions');
  assert(classes.every(x=>v51.flatMap(c=>c.levels).some(l=>l.v5.measured===x)),v+' catalogs cover the four difficulty classes');
  assert(all.some(l=>l.rivalEvents.length>=2&&l.rivalEvents.some(e=>e.after>0)),v+' has a chained multi-rival level');
  assert(all.some(l=>l.rivalEvents.length>=2&&!['time','triggered'].includes(l.rivalEvents[0].mode)&&l.rivalEvents.some(e=>e.mode==='time')),v+' mixes turn and timer rivals in one level');
  assert(all.some(l=>(l.saleWaves||[]).length>=2),v+' has multi-wave SALE');
  const adaptive=all.filter(l=>l.rivalEvents.some(e=>e.zoneMode==='replenish'||e.zoneMode==='relocate'));
  assert(adaptive.length>0&&adaptive.every(l=>relocates(l)),v+' adaptive zones really move in play ('+adaptive.map(l=>l.id).join(',')+')');
  // The balanced catalog replaces production (it may keep a production board); the scale pack comes after both.
  const scale=v51.find(c=>c.catalogVersion.includes('scale')),earlier=v51.filter(c=>c!==scale).flatMap(c=>c.levels).concat(prod.levels);
  if(scale)assert(scale.levels.every(l=>!earlier.some(p=>p.board.join('/')===l.board.join('/'))),v+' scale boards differ from production and balanced');
  // Balanced candidate: FLASH SALE from Level 4 on, never in 1-3; the mirror's difficultyClass is the official measured class.
  const bal=v51.find(c=>c.catalogVersion.includes('balanced'));
  if(bal){const ord=bal.progression.map(id=>bal.levels.find(l=>l.id===id));
    assert(ord.slice(0,3).every(l=>!(l.saleWaves||[]).length)&&ord.slice(3).every(l=>(l.saleWaves||[]).length>0),v+' balanced: SALE from Level 4 only');
    const mirrorUrl=new URL('fixtures/'+tag+'/'+(v==='v5.1'?'ProductionV51Balanced':'BalancedV52')+'.json',import.meta.url);
    if(existsSync(mirrorUrl)){const mr=JSON.parse(readFileSync(mirrorUrl,'utf8'));
      assert(mr.levels.length===20&&mr.levels.every((l,k)=>l.id===ord[k].id&&l.difficultyClass===ord[k].v5.measured&&mr.meta[k].measured===l.difficultyClass),v+' mirror difficultyClass = official measured class');}}
}
}
// Timer regression (V5.2): the any-timing walk contains the worst case (every timer expired) and the never-expired walk,
// and on levels with several timers it reaches states that neither extreme reaches (mixed expiry really explored).
function reach(l,mode,budget=300000){
  const s0=start(l),seen=new Set([key(s0)]),q=[s0];
  for(let i=0;i<q.length;i++){
    const s=q[i];if(s.status!=='playing')continue;
    const opts=mode==='any'?timings(l,s):[mode==='never'?(l.rivalEvents||[]).map(()=>false):undefined];
    for(const m of validMoves(l,s.board))for(const ex of opts){const t=play(l,s,m,ex).state,h=key(t);if(!seen.has(h)){if(seen.size>=budget)return null;seen.add(h);q.push(t)}}
  }
  return seen;
}
{
  const pack=read('../levels/time_rival_levels.json').levels.filter(l=>(l.rivalEvents||[]).some(isTimed));
  let mixed=0,checked=0;
  for(const l of pack){
    const any=reach(l,'any'),worst=reach(l,'worst'),never=reach(l,'never');
    if(!any||!worst||!never)continue;checked++;
    assert([...worst].every(k=>any.has(k))&&[...never].every(k=>any.has(k)),'L'+l.id+' any-timing walk contains both extreme timings');
    if([...any].some(k=>!worst.has(k)&&!never.has(k)))mixed++;
  }
  assert(checked>=3,'timer regression covers '+checked+' timed pack levels');
  assert(mixed>=1,'mixed expiry reaches states neither extreme reaches ('+mixed+' levels)');
  assert(timedChecked>=1,'V5 catalogs: '+timedChecked+' timed SALE levels checked at every timer expiry');
  console.log('timer regression: '+checked+' pack levels, '+mixed+' with mixed-only states, '+timedChecked+' timed SALE catalog levels');
}
console.log('production v5: '+n+' assertions');
