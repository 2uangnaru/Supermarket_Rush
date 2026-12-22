// FLASH SALE / SOLD OUT / Adaptive Zone reference checks for the JS mirror. Run: node tests/flash-sale.test.mjs
// C#/JS parity: every pack level's full reachable graph (states, winning ends, min moves, openings, steal counts) must
// equal the verification block written by the C# pipeline (timed-rival salepack).
import {readFileSync} from 'node:fs';
import {start,play,solve,warnings,validMoves,validateLevel,isAdaptive,isTimed,hasSale,isSoldOut,canRestock,zone,saleSupply,saleWavesLeft,saleMovesLeft,activation,retargetTurn} from '../prototype/core.mjs';
const read=p=>JSON.parse(readFileSync(new URL(p,import.meta.url),'utf8'));
const base=read('../levels/prototype_levels.json'),time=read('../levels/time_rival_levels.json'),pack=read('../levels/flash_sale_levels.json');
let n=0;const assert=(x,m)=>{n++;if(!x)throw Error('flash sale: '+m)};
const throws=(f,m)=>{try{f()}catch(e){n++;return}throw Error('flash sale: '+m)};
const L=(board,goal,saleWaves,saleOverflow,rivalEvents=[])=>({id:900,name:'check',rows:board.length,columns:board[0].length,board,goal,rivalEvents,
  ...(saleWaves?{saleWaves}:{}),...(saleOverflow?{saleOverflow}:{})});
const W=(turn,...drops)=>({turn,drops:drops.map(([column,items])=>({column,items}))});
const at=(t,type)=>t.trace.findIndex(e=>e.type===type);

// Legacy levels: no sale state, unchanged keys, authored zones.
for(const l of [...base.levels,...time.levels]){
  const s=start(l);
  assert(!hasSale(l)&&s.sale==null&&s.zones==null&&saleWavesLeft(l,s)===0&&saleMovesLeft(l,s)===-1,'legacy L'+l.id);
  l.rivalEvents.forEach((e,k)=>assert(JSON.stringify(zone(l,s,k).slice().sort((a,b)=>a-b))===JSON.stringify(e.zone.map(([r,c])=>(r-1)*l.columns+c-1).sort((a,b)=>a-b)),'fixed zone L'+l.id));
}
// Validation.
const good=L(['....','.C..','TTCM','MMTC'],{E:3},[W(1,[1,'EEE'])]);
assert(validateLevel(good),'valid sale level');
const bad=f=>{const x=structuredClone(good);f(x);return x};
throws(()=>validateLevel(bad(x=>x.saleWaves=[W(0,[1,'T'])])),'turn 0');
throws(()=>validateLevel(bad(x=>x.saleWaves=[W(2,[1,'T']),W(2,[2,'T'])])),'increasing turns');
throws(()=>validateLevel(bad(x=>x.saleWaves=[W(1,[1,'T'],[1,'M'])])),'one drop per column');
throws(()=>validateLevel(bad(x=>x.saleWaves=[W(1,[5,'T'])])),'column range');
throws(()=>validateLevel(bad(x=>x.saleWaves=[W(1,[1,'TX'])])),'item letters');
throws(()=>validateLevel(bad(x=>x.saleWaves=[W(1,[1,'T'.repeat(17)])])),'drop size');
throws(()=>validateLevel(bad(x=>{delete x.saleWaves;x.saleOverflow='discard'})),'overflow needs waves');
throws(()=>validateLevel({...structuredClone(good),saleWaves:undefined,rivalEvents:[{triggerTurn:0,countdown:2,capacity:1,target:'M',zone:[[4,1]],zoneMode:'relocate'}]}),'relocate needs altZone');
// Scheduled restock, cascade, win; invalid swaps do not count.
{
  const s=start(good);
  assert(saleMovesLeft(good,s)===1&&saleSupply(good,s.sale).E===3,'tracker and supply');
  assert(!play(good,s,[1,1,1,2]).valid,'invalid swap');
  const t=play(good,s,[3,3,4,3]),k=at(t,'sale');
  assert(t.valid&&k>0&&t.trace[k].source==='sale'&&t.state.status==='win'&&t.state.sale.cursor===1,'restock cascade wins');
  const before=t.trace[k-1].board;assert(t.trace[k].cells.every(i=>before[i]==='.'),'restock lands on empty cells only');
}
// A goal is checked before each simultaneous match, never midway through its cells.
{
  const l=L(['ETEMM','CMMEE','TMTEM','ECCME','CETMT'],{M:1,E:1,T:2},[W(3,[1,'TTT'])]);
  const s=start(l),t=play(l,s,[1,3,2,3]);
  assert(t.state.sale.charge===0&&t.state.remaining.M===0&&t.state.remaining.E===0,'no spill from a goal match');
  const u=play(l,t.state,[3,4,3,5]);
  assert(u.state.sale.charge===1&&saleMovesLeft(l,u.state)===2,'completed product charges on its next match');
  const mixed={...l,goal:{M:1,T:2}};
  const x=play(mixed,start(mixed),[1,3,2,3]);
  assert(x.trace[1].chargeCells.join(',')==='7,8,9'&&x.state.sale.charge===1,'mixed match uses only off-list origins');
  const y=play(mixed,start(mixed),[1,4,2,4]);
  assert(!y.trace[1].chargeCells.length&&y.trace[3].chargeCells.length===3&&y.state.sale.charge===1,'later cascade can charge');
  const z=play(mixed,start(mixed),[4,1,5,1]);
  assert(z.state.sale.charge===1&&z.trace.filter(f=>f.chargeCells?.length).length===1,'one charge per move across cascades');
  const a=play({...good,goal:{T:1}},start({...good,goal:{T:1}}),[3,3,4,3]);
  assert(a.state.status==='win'&&a.state.sale.charge===0&&at(a,'sale')<0,'finish without forced charge');
}
// Dead board before the sale. Default: it loses (no early wave). saleRescue "early" (GD opt-in): the next wave comes at once;
// with nothing left the level is lost.
{
  const off=L(['....','....','TTC.','CCTM'],{T:3,M:3},[W(5,[4,'MM'])]),o=play(off,start(off),[3,3,4,3]);
  assert(at(o,'sale')<0&&o.state.status==='lose'&&o.state.reason==='dead-board'&&o.state.sale.cursor===0,'rescue off: dead board loses');
  throws(()=>validateLevel({...off,saleRescue:'always'}),'saleRescue value');
  throws(()=>validateLevel({...L(['TMCE','MCET','CETM','ETMC'],{T:1}),saleRescue:'early'}),'saleRescue needs waves');
  const l={...off,saleRescue:'early'},t=play(l,start(l),[3,3,4,3]),k=at(t,'sale');
  assert(k>0&&t.trace[k].source==='sale-early'&&t.state.sale.cursor===1&&t.state.status!=='lose','early sale on dead board');
  const x={...L(['....','....','TTC.','CCTM'],{T:3,M:2},[W(5,[4,'M'])]),saleRescue:'early'},u=play(x,start(x),[3,3,4,3]);
  assert(at(u,'sale')>0&&u.state.status==='lose','lost after the last wave');
}
// Carry vs discard.
{
  const carry=L(['.....','.....','CCTCC','CTETM','EEMCE'],{T:3},[W(1,[5,'LSLMLS']),W(5,[1,'CCC'])]),discard={...structuredClone(carry),saleOverflow:'discard'};
  const a=play(carry,start(carry),[3,2,3,3]).state,b=play(discard,start(discard),[3,2,3,3]).state;
  assert(a.status==='playing'&&a.sale.cursor===1&&a.sale.carry.join('').length>0,'carry keeps overflow');
  assert(b.sale.carry.join('').length===0,'discard drops overflow');
}
// Rival before sale on the same move.
{
  const l=L(['....','.C..','TTCM','MMTC'],{E:3},[W(1,[1,'EEE'])],null,[{triggerTurn:0,countdown:1,capacity:1,target:'M',zone:[[4,1],[4,2]]}]);
  const t=play(l,start(l),[3,3,4,3]),r=Math.max(at(t,'grab'),at(t,'miss')),k=at(t,'sale');
  assert(r>=0&&k>r,'rival resolves before restock');
}
// Pack: C#/JS graph parity, replay and invariants on deterministic walks.
assert(pack.schemaVersion===2&&pack.levels.length>=8&&pack.levels.length<=15&&pack.progression.length===20,'pack header');
assert(pack.levels.some(l=>!hasSale(l)&&!l.rivalEvents.some(isAdaptive))&&pack.levels.some(l=>l.rivalEvents.some(isAdaptive))&&pack.levels.some(l=>hasSale(l)&&l.rivalEvents.some(isTimed)),'pack coverage');
const known=new Set([...base.levels,...time.levels,...pack.levels].map(l=>l.id));
assert(pack.progression.every(id=>known.has(id))&&new Set(pack.progression).size===pack.progression.length,'progression ids exist once');
let walks=0;
for(const l of pack.levels){
  let s=start(l);for(const m of l.expectedSolution){const v=play(l,s,m);assert(v.valid,'replay L'+l.id);s=v.state}
  assert(s.status==='win','win L'+l.id);
  const r=solve(l,start(l),500000);
  for(const p of ['states','winningTerminalStates','minMoves','validFirstMoves'])assert(r[p]===l.verification[p],'parity L'+l.id+' '+p+' got '+r[p]+' want '+l.verification[p]);
  assert(JSON.stringify(r.winningStealCounts)===JSON.stringify(l.verification.winningStealCounts),'parity steals L'+l.id);
  const total=hasSale(l)?l.saleWaves.reduce((a,w)=>a+w.drops.reduce((b,d)=>b+d.items.length,0),0):0;
  for(let seed=1;seed<=12;seed++){
    walks++;let x=seed*2654435761%4294967296,rand=k=>{x=(x*1103515245+12345)%2147483648;return x%k};
    let cur=start(l),landed=0;const dead=new Set(),announced=new Map();
    // Seed from the start state: a zone announced at turn 0 (and a hole already SOLD OUT) count from there.
    for(let c=0;c<cur.board.length;c++)if(isSoldOut(l,cur,c))dead.add(c);
    l.rivalEvents.forEach((e,k)=>{if(cur.status!=='playing'||activation(l,cur,k)<0)return;const z0=zone(l,cur,k).slice().sort((a,b)=>a-b);announced.set(k,JSON.stringify(z0));if(isAdaptive(e))assert(z0.every(i=>!isSoldOut(l,cur,i)),"announced zone has no SOLD OUT L"+l.id)});
    for(let step=0;step<40&&cur.status==='playing';step++){
      const ms=validMoves(l,cur.board);if(!ms.length)break;
      const t=play(l,cur,ms[rand(ms.length)]);assert(t.valid,'walk move L'+l.id);
      let prev=cur.board,lastRival=-1,firstSale=-1;
      t.trace.forEach((e,i)=>{if(e.type==='grab'||e.type==='miss')lastRival=i;
        if(e.chargeCells?.length)assert(e.source==='player','only player cascades charge L'+l.id);
        if(e.type==='sale'){if(firstSale<0)firstSale=i;landed+=e.cells.length;assert(e.cells.every(c=>prev[c]==='.'&&!dead.has(c)),'restock target L'+l.id)}
        if(e.board)prev=e.board});
      assert(firstSale<0||lastRival<firstSale,'rival before restock L'+l.id);
      const nx=t.state;
      if(cur.sale){
        const gains=t.trace.filter(e=>e.chargeCells?.length).length;
        assert(gains<=1&&nx.sale.charge===(firstSale>=0?0:cur.sale.charge+gains),'one charge or reset L'+l.id);
      }
      for(const c of dead)assert(isSoldOut(l,nx,c)&&nx.board[c]==='.','SOLD OUT never revives L'+l.id);
      nx.board.forEach((v,c)=>{if(isSoldOut(l,nx,c)){assert(v==='.','SOLD OUT empty L'+l.id);dead.add(c)}});
      if(hasSale(l)&&nx.status==='playing')assert(saleMovesLeft(l,nx)!==0&&nx.sale.charge>=0&&nx.sale.charge<=cur.sale.charge+1,'due waves fired L'+l.id);
      const live=warnings(l,nx);
      l.rivalEvents.forEach((e,k)=>{
        if(nx.status!=='playing'||activation(l,nx,k)<0){announced.delete(k);return}
        const z=JSON.stringify(zone(l,nx,k).slice().sort((a,b)=>a-b)),fresh=!announced.has(k);
        const retargeted=retargetTurn(nx,k)!==retargetTurn(cur,k);
        if(!fresh&&e.zoneMode!=='shrink'&&!retargeted)assert(announced.get(k)===z,'zone fixed in countdown L'+l.id);
        if(retargeted)assert(retargetTurn(cur,k)===-1&&zone(l,nx,k).length<=e.zone.length,'one replacement warning L'+l.id);
        announced.set(k,z);
        if(isAdaptive(e)||e.zoneMode==='shrink'){
          if((fresh&&!retargeted)||e.zoneMode==='shrink')assert(zone(l,nx,k).every(i=>!isSoldOut(l,nx,i)),'announced zone has no SOLD OUT L'+l.id);
          assert(zone(l,nx,k).length<=e.zone.length,'zone never grows L'+l.id);
        }
      });
      cur=nx;
    }
    assert(landed<=total,'finite supply L'+l.id);
  }
}
// Review fixes (12/12/2026): relocate never grows the zone or keeps a SOLD OUT cell; replenish prefers stocked cells.
{
  const holes=['..CE','MCET','CETM','ETMC'];
  const ev=(cells,mode,alt)=>({triggerTurn:0,countdown:2,capacity:1,target:'T',zone:cells,zoneMode:mode,...(alt?{altZone:alt}:{})});
  const announced=x=>{validateLevel(x);const s=start(x);const z=zone(x,s,0).slice().sort((a,b)=>a-b);assert(z.every(i=>!isSoldOut(x,s,i)),'announced adaptive zone has no SOLD OUT '+x.rivalEvents[0].zoneMode);assert(z.length<=x.rivalEvents[0].zone.length,'adaptive zone never grows');return JSON.stringify(z)};
  throws(()=>validateLevel(L(holes,{T:1},null,null,[ev([[1,1]],'relocate',[[3,1],[3,2],[3,3]])])),'relocate altZone larger than the zone is rejected');
  assert(announced(L(holes,{T:1},null,null,[ev([[1,1]],'relocate',[[3,2]])]))==='[9]','relocate 1 cell to 1 cell');
  assert(announced(L(holes,{T:1},null,null,[ev([[1,1],[1,3],[2,1],[2,2]],'relocate',[[4,1],[4,2],[4,3],[4,4]])]))==='[2,4,5]','relocate below threshold drops SOLD OUT');
  assert(announced(L(holes,{T:1},null,null,[ev([[1,1],[1,2]],'relocate',[[1,2]])]))==='[]','relocate without live alternative');
  const rep=L(['....','T.CE','MCET','TTCT'],{T:1},[W(5,[2,'M'])],null,[ev([[1,2]],'replenish')]);
  const rs=start(rep);
  assert(isSoldOut(rep,rs,1)&&canRestock(rep,rs,5)&&!canRestock(rep,rs,4),'replenish board cells');
  assert(announced(rep)==='[9]','replenish prefers stocked over restockable empty');
}
console.log('PASS flash sale JS: '+n+' assertions, '+pack.levels.length+' pack levels, '+walks+' walks');
