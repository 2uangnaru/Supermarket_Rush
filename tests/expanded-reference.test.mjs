import {readFileSync} from 'node:fs';
import * as engine from '../prototype/core.mjs';

function checkSoldOut(engine, levels, check) {
    const index = (level, row, column) => (row - 1) * level.columns + column - 1;
    for (const level of levels) {
        let previous = engine.start(level);
        for (const move of level.expectedSolution) {
            const turn = engine.play(level, previous, move);
            check(previous.board.every((item, i) => item !== "." || turn.state.board[i] === "."),
                "SOLD OUT persists through later turns");
            const removals = turn.trace.filter(frame => frame.type === "match" || frame.type === "grab");
            check(removals.every(frame => frame.cells.every(i => previous.board[i] !== ".")),
                "Neither side collects a SOLD OUT cell");
            check(engine.validMoves(level, turn.state.board).every(([r1, c1, r2, c2]) =>
                turn.state.board[index(level, r1, c1)] !== "." &&
                turn.state.board[index(level, r2, c2)] !== "."), "Solver skips SOLD OUT cells");
            previous = turn.state;
        }
    }
    const level = levels[1];
    const start = engine.start(level);
    const opening = engine.play(level, start, level.expectedSolution[0]);
    check(opening.state.board.filter(item => item === ".").length === 5, "Five simultaneous SOLD OUT cells");
    check(opening.trace.some(frame => frame.type === "match" &&
        frame.cells.some(i => opening.state.board[i] !== ".")), "Gravity fills temporary match holes");
    const rival = engine.play(level, opening.state, level.expectedSolution[1]);
    check(rival.trace.filter(frame => frame.type === "match").length === 2 &&
        rival.trace.some(frame => frame.type === "grab"), "SOLD OUT follows both cascade and rival");
    const restored = level.expectedSolution.slice(0, 2).reduce(
        (state, move) => engine.play(level, state, move).state, engine.start(level));
    check(JSON.stringify(restored) === JSON.stringify(rival.state), "Replay restore retains stock and rival state");
    check(engine.start(level).board.every(item => item !== "."), "Reset clears depletion");
}

function expanded(e,f){let n=0;const check=(ok,m)=>{n++;if(!ok)throw Error(m)};const winning=[4,6,5,3,10,7,11,3,8,13,10,7,3,9,8], losing=[0,2,2,2,3,0,1,1,0,2,0,3,3,0,5];let out=[];const replay=(l,k)=>l.expectedSolution.slice(0,k).reduce((s,m)=>{const r=e.play(l,s,m);check(r.valid,"valid replay");check(s.board.filter(x=>x!==".").length-r.state.board.filter(x=>x!==".").length===r.trace.filter(x=>["match","grab"].includes(x.type)).reduce((a,x)=>a+x.cells.length,0),"stock conservation");return r.state},e.start(l));
check(e.matches("TTTTT".split(""),1,5).length===5,"line5");check(e.matches("TTT".split(""),3,1).length===3,"vertical");check(e.matches("TTTT".split(""),2,2).length===4,"square");check(e.matches("TTTTTTTTT".split(""),3,3).length===9,"union");check(e.matches("....".split(""),2,2).length===0,"empty");check(e.gravity("T.C..M..".split(""),4,2).join("")==="....T.CM","gravity");
for(const l of f.levels){const s=e.start(l);check(s.status==="playing","start");for(const m of [[1,1,1,1],[0,1,1,1],[1,1,2,2]]){let p=e.play(l,s,m);check(!p.valid&&p.state===s&&p.trace.length===0,"invalid")}check(replay(l,l.expectedSolution.length).status==="win","win");const r=e.solve(l);for(const k of ["states","minMoves","winningTerminalStates","validFirstMoves"])check(r[k]===l.verification[k],"parity "+k);check(JSON.stringify(r.winningStealCounts)===JSON.stringify(l.verification.winningStealCounts),"steals");let b=e.validMoves(l,s.board).map(m=>e.solve(l,e.play(l,s,m).state).status);check(b.filter(x=>x==="solvable").length===winning[l.id-1],"winning branches");check(b.filter(x=>x==="unsolvable").length===losing[l.id-1],"losing branches");check(e.solve(l,s,1).status==="unknown","budget");out.push({id:l.id,states:r.states,winning:winning[l.id-1],losing:losing[l.id-1]})}
const l=f.levels[1];check(e.warnings(l,e.start(l)).length===0,"early warning");let s=replay(l,1);check(e.warnings(l,s)[0].left===1,"trigger");check(e.warnings(l,e.play(l,s,[1,1,1,1]).state)[0].left===1,"invalid countdown");let p=e.play(l,s,l.expectedSolution[1]);check(e.warnings(l,p.state).length===0,"warning resolved");check(p.state.stolen===4&&p.trace.filter(x=>x.type==="grab").length===1,"grab");check(p.trace.find(x=>x.type==="grab").counts.M===1,"milk counted in mixed grab");check(p.state.remaining.M===1&&p.state.board.filter(x=>x==="M").length>=1,"milk surplus after steal");check(e.play(l,p.state,l.expectedSolution[2]).state.status==="win","win after steal");const l3=JSON.parse(JSON.stringify(f.levels[2]));l3.rivalEvents[0].countdown=1;let win=e.play(l3,e.start(l3),l3.expectedSolution[0]);check(win.state.status==="win"&&!win.trace.some(x=>["grab","miss"].includes(x.type)),"win before rival");
for(const l of f.levels.slice(3,5)){let s=replay(l,1);check(s.remaining.M===l.goal.M,"not collect");let p=e.play(l,s,l.expectedSolution[1]);check(p.state.retargets[0]===2&&p.state.stolen===0&&e.warnings(l,p.state)[0].left===l.rivalEvents[0].countdown,"reannouncement");let q=[e.start(l)],min=null,seen=new Set();const w=l.rivalEvents[0],due=w.triggerTurn+w.countdown;for(let i=0;i<q.length;i++){let a=q[i],key=JSON.stringify(a);if(seen.has(key))continue;seen.add(key);if(a.status==="lose")continue;let stock=a.board.filter(x=>x==="M").length,exposure=a.turn<due?w.zone.filter(([r,c])=>a.board[(r-1)*l.columns+c-1]==="M").length:0;if(a.status==="win"||stock-exposure>=a.remaining.M){min=a.turn;break}if(a.turn<due)for(let m of e.validMoves(l,a.board))q.push(e.play(l,a,m).state)}check(min===(l.id===4?1:2),"safe moves L"+l.id);out[l.id-1].minSafeMoves=min}
checkSoldOut(e,f.levels,check);
const clip=f.levels[3], open=e.play(clip,e.start(clip),[1,1,2,1]).state;
const turn=e.play(clip,open,[3,3,3,4]), taken=turn.trace.find(x=>x.type==="grab");
check(taken.cells.join(",")==="3,8"&&taken.counts.C===1&&taken.counts.M===1&&taken.board[22]==="M","L4 captures all remaining red stock after gravity");
return {assertions:n,levels:out}}
const f=JSON.parse(readFileSync(new URL('../levels/prototype_levels.json',import.meta.url),'utf8'));
console.log(JSON.stringify(expanded(engine,f),null,2));
