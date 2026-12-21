// Timed rival reference checks for the JS mirror (prototype/core.mjs). Run: node tests/timed-rival.test.mjs
import {readFileSync} from 'node:fs';
import {start,play,solve,warnings,isTimed,isChained,activation,canExpire,expire,validMoves,validateLevel} from '../prototype/core.mjs';
const read=p=>JSON.parse(readFileSync(new URL(p,import.meta.url),'utf8'));
const base=read('../levels/prototype_levels.json'),pack=read('../levels/time_rival_levels.json');
let n=0;const assert=(x,m)=>{n++;if(!x)throw Error('timed: '+m)};
const core=s=>JSON.stringify([s.board.join(''),s.remaining,s.turn,s.stolen,s.status]);
const timed=(l,mode='time',timerSeconds=8,expiry='nextMove')=>{const c=structuredClone(l);Object.assign(c.rivalEvents[0],{mode,timerSeconds,expiry});return c};
const L=id=>base.levels.find(l=>l.id===id);

// Turn levels: no timed state, worst-case timed replay equals turn replay, solver agrees.
for(const l of base.levels){
  assert(start(l).timed===undefined,'legacy state L'+l.id);
  if(!l.rivalEvents.length)continue;
  const t=timed(l);let a=start(l),b=start(t);
  for(const m of l.expectedSolution){a=play(l,a,m).state;const v=play(t,b,m);assert(v.valid,'timed replay L'+l.id);b=v.state;assert(core(a)===core(b),'worst case = turn L'+l.id)}
  const x=solve(l),y=solve(t);assert(x.minMoves===y.minMoves&&x.winningTerminalStates===y.winningTerminalStates,'solver agrees L'+l.id);
}
// Hybrid timing on L7: no grab while running; grab right after the first move once expired and floor met.
{
  const l=timed(L(7)),s=start(l),[m0,m1]=l.expectedSolution;
  assert(s.timed[0]===0&&warnings(l,s).length===1&&activation(l,s,0)===0,'active from turn 0');
  const a=play(l,s,m0,[false]),b=play(l,a.state,m1,[false]);
  assert(![...a.trace,...b.trace].some(e=>e.type==='grab'||e.type==='miss'),'no grab before expiry');
  const c=play(l,s,m0,[true]);assert(!c.trace.some(e=>e.type==='grab'||e.type==='miss'),'floor protects early moves');
  const d=play(l,c.state,m1,[true]);assert(d.state.status==='win'||d.trace.some(e=>e.type==='grab'||e.type==='miss'),'rival acts after floor move');
  assert(!expire(l,s,0).valid,'nextMove never expires without a move');
}
// Immediate expiry: idle-board grab once the floor is met, without consuming a turn.
{
  const l=timed(L(7),'time',8,'immediate'),s=start(l);
  assert(!canExpire(l,s,0),'immediate waits for floor');
  const b=play(l,play(l,s,l.expectedSolution[0],[false]).state,l.expectedSolution[1],[false]).state;
  if(b.status==='playing'){const x=expire(l,b,0);assert(x.valid&&x.state.turn===b.turn&&x.state.timed[0]===-2,'immediate grab keeps the turn');assert(!expire(l,x.state,0).valid,'once')}
}
// Floor 0 (true timing): the rival may act at turn 0 on an idle board; hybrid floor 0 still waits for a move.
{
  const t=timed(L(7),'time',8,'immediate');t.rivalEvents[0].countdown=0;const s=start(t);
  assert(canExpire(t,s,0),'true floor 0 may expire before any move');
  const x=expire(t,s,0);assert(x.valid&&x.state.turn===0&&x.state.timed[0]===-2,'true floor 0 grabs at turn 0 without a move');
  const h=timed(L(7));h.rivalEvents[0].countdown=0;const hs=start(h);
  assert(!canExpire(h,hs,0)&&!expire(h,hs,0).valid,'hybrid floor 0 waits for a move');
  const d=play(h,hs,h.expectedSolution[0],[true]);assert(d.state.status==='win'||d.trace.some(e=>e.type==='grab'||e.type==='miss')||d.state.retargets?.[0]===d.state.turn,'hybrid floor 0 acts or reannounces an empty zone after the first late move');
}
// Time-Based Rival x SOLD OUT (mirror of C# section 19): idle timed grab -> gravity -> rival cascade; stamps = settled empties only.
{
  const l={id:990,name:'Timed SOLD OUT',rows:4,columns:4,board:['ESLC','LCSE','STEL','TMTL'],goal:{E:2},
    rivalEvents:[{target:'M',zone:[[4,2]],capacity:1,triggerTurn:0,countdown:0,mode:'time',timerSeconds:5,expiry:'immediate'}],expectedSolution:[]};
  const s=start(l);assert(canExpire(l,s,0),'timed SOLD OUT: idle expiry allowed');
  const x=expire(l,s,0);
  assert(x.trace.map(f=>f.type).join(',')==='grab,gravity,match,gravity'&&x.trace[2].source==='rival','timed SOLD OUT: grab, gravity, rival cascade, gravity');
  const fresh=x.state.board.map((v,i)=>v==='.'&&s.board[i]!=='.'?i:-1).filter(i=>i>=0);
  assert(JSON.stringify(fresh)==='[0,1,2,5]','timed SOLD OUT: stamps exactly the unrefillable cells');
  const holes=x.trace.filter(f=>f.type==='grab'||f.type==='match').flatMap(f=>f.cells);
  assert(holes.length===fresh.length&&holes.every(i=>x.state.board[i]!=='.'),'timed SOLD OUT: temporary holes are refilled, never stamped');
  assert(x.state.turn===0&&x.state.status==='playing','timed SOLD OUT: idle grab consumes no turn');
  assert(!play(l,x.state,[2,2,3,2]).valid,'timed SOLD OUT: cannot swap into a stamped cell');
}
// Multi-rival chain (mirror of C# section 23): #2 activates rest moves after #1 resolved, grabs countdown moves later;
// a true #1 resolved by an idle expiry starts the rest at that turn; two timers never run at once.
{
  const chain=(id,second,first)=>{const l=structuredClone(L(id));if(first)Object.assign(l.rivalEvents[0],first);l.rivalEvents=[l.rivalEvents[0],second];validateLevel(l);return l};
  const e7=L(7).rivalEvents[0],copy=(countdown,after,rest,extra={})=>({triggerTurn:0,countdown,capacity:e7.capacity,target:e7.target,zone:structuredClone(e7.zone),after,rest,...extra});
  const sweep=(l,visit,cap=600)=>{const ev=l.rivalEvents.length,off=Array(ev).fill(false),on=Array(ev).fill(true),seen=new Set(),q=[start(l)];
    while(q.length&&seen.size<cap){const s=q.shift(),k=JSON.stringify([s.board.join(''),s.remaining,s.turn,s.stolen,s.timed,s.resolved]);if(s.status!=='playing'||seen.has(k))continue;seen.add(k);
      const next=[];for(let i=0;i<ev;i++)if(canExpire(l,s,i))next.push(expire(l,s,i).state);
      for(const m of validMoves(l,s.board)){next.push(play(l,s,m,off).state);next.push(play(l,s,m,on).state)}
      for(const x of next){visit(s,x);q.push(x)}}};
  const tt=chain(7,copy(1,1,1));const s0=start(tt);
  assert(isChained(tt.rivalEvents[1])&&s0.timed[0]===-3&&s0.timed[1]===-1&&JSON.stringify(s0.resolved)==='[-1,-1]'&&warnings(tt,s0).length===1,'chain: #2 waits, one threat at start');
  let ok=true,acts=0,grabs=0;
  sweep(tt,(a,b)=>{const act=b.timed[1];if(act>=0){acts++;ok&&=b.resolved[0]>=0&&act===Math.max(0,b.resolved[0]+1)}
    if(b.resolved[1]>=0&&a.resolved[1]<0){grabs++;ok&&=b.resolved[1]===a.timed[1]+1&&b.timed[1]===-2}});
  assert(ok&&acts>0&&grabs>0,'chain: activation = resolution + rest, grab = activation + countdown');
  const th=chain(7,copy(1,1,1,{mode:'time',timerSeconds:6,expiry:'nextMove'}),{mode:'time',timerSeconds:5,expiry:'immediate',countdown:0});
  const x=expire(th,start(th),0);assert(x.valid&&x.state.resolved[0]===0&&x.state.timed[1]===-1,'chain: idle expiry resolves #1 at turn 0');
  let overlap=0;ok=true;sweep(th,(a,b)=>{if(b.timed[0]>=0&&b.timed[1]>=0)overlap++;if(b.timed[1]>=0)ok&&=b.timed[1]===b.resolved[0]+1});
  assert(ok&&overlap===0,'chain: never two timers at once');
  for(const [after,rest] of [[2,0],[-1,0],[0,1],[1,65]]){const bad=structuredClone(tt);Object.assign(bad.rivalEvents[1],{after,rest});let threw=false;try{validateLevel(bad)}catch{threw=true}assert(threw,'chain: invalid '+after+'/'+rest)}
  assert(start(L(7)).resolved===undefined,'single-event levels keep the legacy state');
}
// Pack: every level replays, verification matches the solver under worst-case timing.

assert(pack.schemaVersion===2&&pack.progression.length===base.levels.length+pack.levels.length,'pack header');
assert(pack.levels.some(l=>l.rivalEvents.some(e=>e.expiry==='immediate'))&&pack.levels.some(l=>l.rivalEvents.some(e=>e.mode==='triggered')),'pack covers true and triggered timing');
assert(pack.levels.filter(l=>l.rivalEvents.length>1).length>=2&&pack.levels.some(l=>l.rivalEvents.length>=3)&&pack.levels.some(l=>l.rivalEvents.length>1&&l.rivalEvents.some(isTimed)&&l.rivalEvents.some(e=>!isTimed(e))),'pack has chained multi-event levels, one with 3 events, one mixing turn and time');
for(const l of pack.levels.filter(l=>l.rivalEvents.length>1))assert(l.rivalEvents.slice(1).every((e,k)=>e.after>=1&&e.after<=k+1)&&pack.progression.indexOf(l.id)>=10,'multi L'+l.id+' is chained and comes after the basics');
for(const l of pack.levels){
  assert(l.id>100&&(l.rivalEvents.some(isTimed)||l.rivalEvents.length>1),'pack level L'+l.id);
  let s=start(l);for(const m of l.expectedSolution){const v=play(l,s,m);assert(v.valid,'pack replay L'+l.id);s=v.state}
  assert(s.status==='win','pack win L'+l.id);
  const r=solve(l,start(l),500000);
  for(const p of ['states','winningTerminalStates','minMoves','validFirstMoves'])assert(r[p]===l.verification[p],'pack L'+l.id+' '+p+' got '+r[p]);
  assert(JSON.stringify(r.winningStealCounts)===JSON.stringify(l.verification.winningStealCounts),'pack steals L'+l.id);
}
console.log('PASS timed rival JS: '+n+' assertions');
