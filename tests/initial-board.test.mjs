// INITIAL BOARD MUST BE FULL (ĐÃ DUYỆT 20/12/2026) on the JS reference engine. Run: node tests/initial-board.test.mjs
// Every catalog in use (Prototype, Time Rival and FLASH SALE packs, Production V5.0, Balanced V5.2, Scale V5.2) starts
// with every cell holding an item: no empty cell, no SOLD OUT cell, no initial match, at least one valid move, and the
// recorded expected solution wins from that board. Empty and SOLD OUT cells only appear in play. The archived V5.1
// candidate catalogs keep their recorded boards and are not checked here (same scope as InitialBoardChecks.cs).
import {readFileSync} from 'node:fs';
import {matches,validMoves,start,play,isSoldOut} from '../prototype/core.mjs';
const read=p=>JSON.parse(readFileSync(new URL(p,import.meta.url),'utf8'));
let n=0,levels=0;const assert=(x,m)=>{n++;if(!x)throw Error('initial board: '+m)};
function audit(l){
  // start() rejects a board with an initial match, so SOLD OUT is only counted on a startable board.
  const b=l.board.join('').split(''),m=matches(b,l.rows,l.columns).length,s=m?null:start(l);
  return {empty:b.filter(x=>x==='.').length,soldOut:s?b.filter((x,i)=>isSoldOut(l,s,i)).length:0,
    matches:m,moves:validMoves(l,b).length};
}
// The audit itself on hand boards.
const hand=board=>({id:9000,name:'hand',rows:board.length,columns:board[0].length,board,goal:{C:3},rivalEvents:[],expectedSolution:[]});
let a=audit(hand(['CTMT','TMCM','CTMT','MCTC']));
assert(a.empty===0&&a.soldOut===0&&a.matches===0&&a.moves>0,'a full board without match passes');
a=audit(hand(['CT.T','TMCM','CTMT','MCTC']));
assert(a.empty===1&&a.soldOut===1,'a hole without FLASH SALE is SOLD OUT from the start');
a=audit(hand(['CCCT','TMCM','CTMT','MCTC']));
assert(a.matches===3,'an initial match is counted');
a=audit(hand(['MMCC','TSLE','EMCS','MESL']));
assert(a.matches===0&&a.moves===0,'a board without a valid move is counted');
for(const [name,file] of [['Prototype','../levels/prototype_levels.json'],['Time Rival pack','../levels/time_rival_levels.json'],
  ['FLASH SALE pack','../levels/flash_sale_levels.json'],['Production V5.0','../levels/production_v5_levels.json'],['Journey 1-30','../levels/production_journey_levels.json'],
  ['Journey 31-50','../levels/journey_31_50_experimental.json'],
  ['Balanced V5.2','../levels/production_v5_2_balanced.json'],['Scale V5.2','../levels/v5_2_scale_21_50_experimental.json']]){
  const c=read(file);assert(c.levels.length>0,name+' loaded');
  for(const l of c.levels){
    const r=audit(l),tag=`${name} L${l.id} (${JSON.stringify(r)})`;
    assert(r.empty===0,tag+' initialEmptyCells == 0');
    assert(r.soldOut===0,tag+' initialSoldOutCells == 0');
    assert(r.matches===0,tag+' initialMatchCount == 0');
    assert(r.moves>0,tag+' has a valid move');
    let s=start(l);for(const m of l.expectedSolution){const v=play(l,s,m);assert(v.valid,tag+' expected move valid');s=v.state}
    assert(s.status==='win',tag+' expected solution wins from the full board');
    levels++;
  }
}
console.log(`PASS initial board JS: ${n} assertions, ${levels} levels full at start`);
