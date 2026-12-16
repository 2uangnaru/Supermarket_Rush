// Generator V5 production progression (default run) on the JS reference engine. Run: node tests/production-v5.test.mjs
// Independent of the C# evaluator: replays, C#/JS graph parity against the verification block, and an exhaustive
// restock-history walk proving that from display Level 4 every winning state was reached after a wave that landed
// items and never after a wave that landed nothing (Sale trace cells, not the configured wave size).
import {readFileSync,existsSync} from 'node:fs';
import {start,play,solve,validMoves,hasSale} from '../prototype/core.mjs';
const read=p=>JSON.parse(readFileSync(new URL(p,import.meta.url),'utf8'));
let n=0;const assert=(x,m)=>{n++;if(!x)throw Error('production v5: '+m)};
const key=s=>{let k=[s.board.join(""),s.remaining,s.turn,s.stolen];if(s.timed)k.push(s.timed);if(s.resolved)k.push(s.resolved);if(s.sale)k.push("s",s.sale.cursor,s.sale.carry);if(s.zones)k.push("z",s.zones);return JSON.stringify(k)};
// Bit 0: some wave landed >= 1 item on the way; bit 1: some fired wave landed 0. Union over every path (DAG by turn).
function history(l,budget=400000){
  const s0=start(l),idx=new Map([[key(s0),0]]),nodes=[{s:s0,mask:0}];
  let wins=0,winNoRefill=0,winAfterEmpty=0;
  for(let i=0;i<nodes.length;i++){
    const {s,mask}=nodes[i];
    if(s.status==='win'){wins++;if(!(mask&1))winNoRefill++;if(mask&2)winAfterEmpty++;continue}
    if(s.status!=='playing')continue;
    for(const m of validMoves(l,s.board)){
      const t=play(l,s,m);let add=0;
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
function checkCatalog(c,label,firstDisplay,approved,contiguous=true){
  assert(c.schemaVersion===2&&typeof c.catalogVersion==='string'&&c.catalogVersion.startsWith('v5'),label+' header');
  assert(new Set(c.progression).size===c.progression.length&&c.progression.length===c.levels.length,label+' progression lists every level once');
  const byId=new Map(c.levels.map(l=>[l.id,l])),boards=new Set();
  c.progression.forEach((id,k)=>{
    const l=byId.get(id),display=contiguous?firstDisplay+k:l&&l.v5&&l.v5.display;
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
  });
}
const approved=read('../levels/prototype_levels.json');
const prod=read('../levels/production_v5_levels.json');
assert(prod.progression.length===20,'production has 20 levels');
checkCatalog(prod,'production',1,approved);
// The Unity mirror carries the same order and metadata.
const mirror=read('../unity/Assets/Resources/ProductionLevels.json');
assert(same(mirror.progression,prod.progression)&&mirror.meta.length===20&&mirror.meta.every((m,k)=>m.display===k+1&&m.id===prod.progression[k]),'unity mirror order and meta');
// Experimental scale pack (display 21-50, slots without a candidate are left out, not filled): same gates per level,
// never part of the default run.
const scaleUrl=new URL('../levels/v5_scale_21_50_experimental.json',import.meta.url);
if(existsSync(scaleUrl)){const sc=read('../levels/v5_scale_21_50_experimental.json');checkCatalog(sc,'scale',21,approved,false);
  assert(sc.levels.every(l=>!prod.levels.some(p=>p.board.join('/')===l.board.join('/'))),'scale boards differ from production')}
console.log('production v5: '+n+' assertions');
