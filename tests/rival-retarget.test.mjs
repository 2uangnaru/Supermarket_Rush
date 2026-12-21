import {readFileSync} from 'node:fs';
import assert from 'node:assert/strict';
import {start, play, warnings, zone, canExpire, expire, validMoves} from '../prototype/core.mjs';

const catalog=JSON.parse(readFileSync(new URL('../levels/prototype_levels.json',import.meta.url),'utf8'));
const level=catalog.levels.find(l=>l.id===15);
let state=start(level);
const original=zone(level,state,0);
state=play(level,state,level.expectedSolution[0]).state;
assert.deepEqual(zone(level,state,0),original);
const announced=play(level,state,level.expectedSolution[1]);
state=announced.state;
assert.equal(state.retargets[0],2);
assert.ok(original.every(i=>state.board[i]==='.'));
assert.deepEqual(zone(level,state,0),[0,6]);
assert.ok(zone(level,state,0).every(i=>state.board[i]!=='.'));
assert.equal(warnings(level,state)[0].left,2);
assert.ok(!announced.trace.some(f=>f.type==='grab'||f.type==='miss'));
const newZone=zone(level,state,0);
const saved=JSON.stringify(state);
assert.deepEqual(play(level,state,[1,1,1,1]).state,JSON.parse(saved));
state=play(level,state,level.expectedSolution[2]).state;
assert.equal(warnings(level,state)[0].left,1);
assert.deepEqual(zone(level,state,0),newZone);
const stolen=play(level,state,level.expectedSolution[3]);
assert.ok(stolen.trace.some(f=>f.type==='grab'&&f.cells.every(i=>newZone.includes(i))));
assert.equal(warnings(level,stolen.state).length,0);
assert.equal(stolen.state.retargets[0],2);

// A timed warning restarts the floor even when its original floor was zero.
const timed=structuredClone(catalog.levels.find(l=>l.id===7));
Object.assign(timed.rivalEvents[0],{mode:'time',timerSeconds:5,expiry:'immediate',countdown:0});
state=play(timed,start(timed),timed.expectedSolution[0],[true]).state;
assert.equal(state.retargets[0],1);
assert.equal(warnings(timed,state)[0].left,1);
assert.equal(canExpire(timed,state,0),false);
assert.equal(expire(timed,state,0).valid,false);
assert.ok(validMoves(timed,state.board).length);
console.log('PASS: replacement zone, warning reset, stable zone, theft and timer floor');
