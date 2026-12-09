import {readFileSync} from 'node:fs';
import * as e from '../prototype/core.mjs';
function evaluate(e,l,profile,budget=50000){
 const sum=o=>Object.values(o).reduce((a,b)=>a+b,0);
 const candidates=s=>e.validMoves(l,s.board).map(m=>{const v=e.play(l,s,m),next=v.state;let risk=0;for(const w of e.warnings(l,s)){let target=w.target,need=next.remaining[target]||0,stock=next.board.filter(c=>c===target).length,exposure=next.turn<w.triggerTurn+w.countdown?Math.min(w.capacity,w.zone.filter(([r,c])=>next.board[(r-1)*l.columns+c-1]===target).length):0;risk+=Math.max(0,need-stock+exposure)}return {next,collected:v.trace.filter(x=>x.type==="match"&&x.source==="player").reduce((n,x)=>n+x.cells.length,0),gain:sum(s.remaining)-sum(next.remaining),risk,stolen:next.stolen-s.stolen}});
 const objective=c=>100*c.gain+c.collected;
 const rescue=c=>c.next.status==="win"?1e9:c.next.status==="lose"?-1e9:-100000*c.risk-10000*c.stolen+objective(c);
 const score=c=>profile==="Random"?0:profile==="Greedy"?c.collected:profile==="Objective"?objective(c):profile==="Rescue"?rescue(c):c.next.status==="win"?2e9:c.next.status==="lose"?-2e9:rescue(c)+Math.max(-1e9,...candidates(c.next).map(rescue));
 const memo=new Map();let states=0;
 function visit(s){const key=JSON.stringify([s.board.join(""),s.remaining,s.turn,s.stolen]);if(memo.has(key))return memo.get(key);if(states>=budget)return [0,0,0,0,1,0,0];states++;const out=[0,0,0,0,0,0,0];if(s.status==="win")out[0]=1;else if(s.status==="lose")out[s.reason==="stock"?1:s.reason==="dead-board"?2:3]=1;else{const ranked=candidates(s).map(c=>({c,score:score(c)})),best=Math.max(...ranked.map(x=>x.score)),selected=ranked.filter(x=>x.score===best);for(const {c} of selected){const v=visit(c.next).slice();v[5]++;v[6]+=c.stolen;v.forEach((x,i)=>out[i]+=x/selected.length)}}memo.set(key,out);return out}
 const [win,stockLoss,deadBoardLoss,otherLoss,unknown,turns,stolen]=visit(e.start(l));return {profile,states,win,stockLoss,deadBoardLoss,otherLoss,unknown,turns,stolen}
}
const f=JSON.parse(readFileSync(new URL('../levels/prototype_levels.json',import.meta.url),'utf8'));
const expected=JSON.parse(readFileSync(new URL('./bot-reference-results.json',import.meta.url),'utf8'));
for(const l of f.levels)for(const b of expected.find(x=>x.id===l.id).bots){const actual=evaluate(e,l,b.profile);for(const k of Object.keys(b))if(typeof b[k]==='number'?Math.abs(b[k]-actual[k])>1e-9:b[k]!==actual[k])throw Error('Bot mismatch L'+l.id+' '+b.profile+' '+k);if(Math.abs(actual.win+actual.stockLoss+actual.deadBoardLoss+actual.otherLoss+actual.unknown-1)>1e-9)throw Error('Probability mass');}
console.log('Bot reference: 25 policies match expected results');
