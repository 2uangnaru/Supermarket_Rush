// Deterministic Sprint 0 prototype; independent of renderer.
function matches(b,R,C){let m=new Set();for(let r=0;r<R;r++)for(let c=0;c<C;c++){let i=r*C+c,v=b[i];if(v===".")continue;if(c+2<C&&b[i+1]===v&&b[i+2]===v){m.add(i);m.add(i+1);m.add(i+2)}if(r+2<R&&b[i+C]===v&&b[i+2*C]===v){m.add(i);m.add(i+C);m.add(i+2*C)}if(r+1<R&&c+1<C&&b[i+1]===v&&b[i+C]===v&&b[i+C+1]===v){m.add(i);m.add(i+1);m.add(i+C);m.add(i+C+1)}}return [...m].sort((x,y)=>x-y)}

function gravity(b,R,C){let out=b.slice();for(let c=0;c<C;c++){let w=R-1;for(let r=R-1;r>=0;r--)if(b[r*C+c]!==".")out[w--*C+c]=b[r*C+c];while(w>=0)out[w--*C+c]="."}return out}

function index(l,r,c){return Number.isInteger(r)&&Number.isInteger(c)&&r>=1&&r<=l.rows&&c>=1&&c<=l.columns?(r-1)*l.columns+c-1:-1}

function resolve(l,b,g,source,trace,sale=null){
  for(let m=matches(b,l.rows,l.columns);m.length;m=matches(b,l.rows,l.columns)){
    // Eligibility is fixed for this simultaneous clear. The next cascade sees the updated list.
    const chargeCells=sale?m.filter(i=>!(g[b[i]]>0)):[];
    if(chargeCells.length){sale.charge++;sale=null}
    const counts={};
    for(let i of m){
      const x=b[i];counts[x]=(counts[x]||0)+1;
      if(x in g)g[x]=Math.max(0,g[x]-1);
      b[i]=".";
    }
    trace.push({type:"match",source,cells:m,chargeCells,counts,board:b.slice(),remaining:{...g}});
    b=gravity(b,l.rows,l.columns);
    trace.push({type:"gravity",source,board:b.slice(),remaining:{...g}});
  }
  return b;
}

function validMoves(l,b){let out=[];for(let r=1;r<=l.rows;r++)for(let c=1;c<=l.columns;c++)for(let [dr,dc] of [[0,1],[1,0]]){let i=index(l,r,c),j=index(l,r+dr,c+dc);if(j<0||b[i]==="."||b[j]==="."||b[i]===b[j])continue;let x=b.slice();[x[i],x[j]]=[x[j],x[i]];if(matches(x,l.rows,l.columns).length)out.push([r,c,r+dr,c+dc])}return out}

function verdict(l,b,g,supply={}){if(Object.values(g).every(v=>v===0))return ["win",null];if(Object.entries(g).some(([k,v])=>b.filter(x=>x===k).length+(supply[k]||0)<v))return ["lose","stock"];if(!validMoves(l,b).length)return ["lose","dead-board"];return ["playing",null]}

function validateLevel(l){if(!Number.isInteger(l.rows)||!Number.isInteger(l.columns)||l.rows<4||l.rows>8||l.columns<4||l.columns>8||l.board.length!==l.rows||l.board.some(x=>x.length!==l.columns||!/^[TMCELSGRFDBO.]+$/.test(x)))throw Error("Invalid board");if(!Object.keys(l.goal).length||Object.entries(l.goal).some(([k,v])=>!"TMCELSGRFDBO".includes(k)||!Number.isInteger(v)||v<=0))throw Error("Invalid goal");let b=l.board.join("").split("");if(matches(b,l.rows,l.columns).length)throw Error("Initial matches");if(gravity(b,l.rows,l.columns).join("")!==b.join(""))throw Error("Initial floating items");for(let [k,e] of (l.rivalEvents||[]).entries()){let af=e.after??0,rs=e.rest??0;if(!Number.isInteger(af)||af<0||af>k||!Number.isInteger(rs)||rs<0||rs>64||(af===0&&rs!==0))throw Error("Invalid rival chain");if(!Number.isInteger(e.triggerTurn)||e.triggerTurn<0||!Number.isInteger(e.countdown)||e.countdown<(isTimed(e)?0:1)||!Number.isInteger(e.capacity)||e.capacity<1||!(typeof e.target==="string"&&e.target.length===1&&"TMCELSGRFDBO".includes(e.target))||!e.zone.length||e.zone.some(([r,c])=>index(l,r,c)<0)||new Set(e.zone.map(x=>x.join(","))).size!==e.zone.length)throw Error("Invalid rival event");let timed=isTimed(e),blank=x=>x==null||x==="";if(!timed&&!(blank(e.mode)||e.mode==="turn"))throw Error("Invalid rival mode");if(!timed&&(e.timerSeconds||!blank(e.expiry)||!blank(e.activateItem)||e.activateCount))throw Error("Timer fields need a timed rival mode");if(timed&&(typeof e.timerSeconds!=="number"||e.timerSeconds<3||e.timerSeconds>60||!(blank(e.expiry)||e.expiry==="nextMove"||e.expiry==="immediate")))throw Error("Invalid rival timer");let trig=e.mode==="triggered";if(trig&&(typeof e.activateItem!=="string"||e.activateItem.length!==1||!Number.isInteger(e.activateCount)||e.activateCount<1||!(l.goal[e.activateItem]>=e.activateCount)))throw Error("Invalid rival activation");if(!trig&&(!blank(e.activateItem)||e.activateCount))throw Error("Activation needs triggered mode");if(!(blank(e.zoneMode)||["fixed","shrink","replenish","relocate"].includes(e.zoneMode)))throw Error("Invalid zone mode");let alt=e.altZone||[];if(e.zoneMode==="relocate"?!alt.length||alt.length>e.zone.length||alt.some(([r,c])=>index(l,r,c)<0)||new Set(alt.map(x=>x.join(","))).size!==alt.length:alt.length)throw Error("Invalid relocate zone")}if(!hasSale(l)){if(l.saleOverflow||l.saleVisibility||l.saleRescue)throw Error("Sale fields need sale waves");return true}let bl=x=>x==null||x==="";if(!(bl(l.saleOverflow)||l.saleOverflow==="carry"||l.saleOverflow==="discard")||!(bl(l.saleVisibility)||l.saleVisibility==="count"||l.saleVisibility==="items")||!(bl(l.saleRescue)||l.saleRescue==="early"))throw Error("Invalid sale options");l.saleWaves.forEach((w,k)=>{if(!w||!Number.isInteger(w.turn)||w.turn<1||w.turn>64||(k>0&&w.turn<=l.saleWaves[k-1].turn)||!Array.isArray(w.drops)||!w.drops.length||w.drops.some(d=>!d||!Number.isInteger(d.column)||d.column<1||d.column>l.columns||typeof d.items!=="string"||!d.items.length||d.items.length>16||!/^[TMCELSGRFDBO]+$/.test(d.items))||new Set(w.drops.map(d=>d.column)).size!==w.drops.length)throw Error("Invalid sale wave")});if(!validMoves(l,b).length)throw Error("Sale level needs a valid first move");return true}

// Timed rival mirror of RuleEngine.cs: status per event -1 pending, -2 done, -3 untracked turn event, >=0 activation turn.
// Chained events (after = 1-based earlier event, rest = moves after it resolved) are tracked whatever their mode.
// Adaptive zones (zoneMode replenish/relocate) are tracked too: the zone is fixed when the event activates.
function isTimed(e){return e.mode==="time"||e.mode==="triggered"}
function isChained(e){return (e.after??0)>0}
function isAdaptive(e){return e.zoneMode==="replenish"||e.zoneMode==="relocate"}
function isTracked(e){return isTimed(e)||isChained(e)||isAdaptive(e)}
function hasSale(l){return !!(l.saleWaves&&l.saleWaves.length)}
function zoneIdx(l,cells){return cells.map(([r,c])=>index(l,r,c)).sort((a,b)=>a-b)}
function cmp(a,b){for(let i=0;i<a.length;i++)if(a[i]!==b[i])return a[i]-b[i];return 0}
// FLASH SALE: per column, items now + supply that can still land; a cell deeper than that is SOLD OUT for good.
function limits(l,b,sale){if(!sale)return null;let lim=[],discard=l.saleOverflow==="discard";for(let c=0;c<l.columns;c++){let n=sale.carry[c].length;for(let r=0;r<l.rows;r++)if(b[r*l.columns+c]!==".")n++;for(let w=sale.cursor;w<l.saleWaves.length;w++)for(let d of l.saleWaves[w].drops)if(d.column-1===c)n+=discard?Math.min(l.rows,d.items.length):d.items.length;lim.push(Math.min(l.rows,n))}return lim}
function soldOutAt(l,b,lim,i){return b[i]==="."&&(!lim||l.rows-Math.floor(i/l.columns)>lim[i%l.columns])}
function isSoldOut(l,s,i){return soldOutAt(l,s.board,limits(l,s.board,s.sale),i)}
function canRestock(l,s,i){return s.board[i]==="."&&!isSoldOut(l,s,i)}
function resolveZone(l,e,b,lim){let zone=zoneIdx(l,e.zone),dead=i=>soldOutAt(l,b,lim,i),lost=zone.filter(dead);if(!lost.length||!isAdaptive(e))return zone;let kept=zone.filter(i=>!dead(i));if(e.zoneMode==="relocate"){if(lost.length*2>=zone.length){let alt=zoneIdx(l,e.altZone).filter(i=>!dead(i)).slice(0,zone.length);if(alt.length)return alt}return kept}for(let g of lost){let gr=Math.floor(g/l.columns),gc=g%l.columns,best=-1,bk=null;for(let i=0;i<b.length;i++){if(dead(i)||kept.includes(i))continue;let r=Math.floor(i/l.columns),c=i%l.columns,d=Math.abs(r-gr)+Math.abs(c-gc);if(d>2)continue;let k=[b[i]==="."?1:0,d,Math.abs(c-gc),r,c];if(!bk||cmp(k,bk)<0){bk=k;best=i}}if(best>=0)kept.push(best)}return kept.sort((a,b)=>a-b)}
function zone(l,s,k){let e=l.rivalEvents[k],z=(s.zones&&s.zones[k])||zoneIdx(l,e.zone);return e.zoneMode==="shrink"?z.filter(i=>!isSoldOut(l,s,i)):z}
function saleSupply(l,sale){let out={};if(!sale)return out;let add=x=>{for(let ch of x)out[ch]=(out[ch]||0)+1};sale.carry.forEach(add);for(let w=sale.cursor;w<l.saleWaves.length;w++)for(let d of l.saleWaves[w].drops)add(l.saleOverflow==="discard"?d.items.slice(0,l.rows):d.items);return out}
function saleWavesLeft(l,s){return s.sale?l.saleWaves.length-s.sale.cursor:0}
function chargeCost(l,i){return l.saleWaves[i].turn-(i?l.saleWaves[i-1].turn:0)}
function saleMovesLeft(l,s){return saleWavesLeft(l,s)>0?Math.max(0,chargeCost(l,s.sale.cursor)-s.sale.charge):-1}
function work(s){return {b:s.board.slice(),g:{...s.remaining},turn:s.turn,stolen:s.stolen,timed:s.timed?s.timed.slice():null,resolved:s.resolved?s.resolved.slice():null,sale:s.sale?{cursor:s.sale.cursor,charge:s.sale.charge,carry:s.sale.carry.slice()}:null,zones:s.zones?s.zones.slice():null,retargets:s.retargets?s.retargets.slice():null}}
function won(w){return Object.values(w.g).every(v=>v===0)}
function activate(l,w){let {timed,resolved,turn,g}=w;l.rivalEvents.forEach((e,k)=>{if(timed[k]!==-1||turn<e.triggerTurn)return;if(isChained(e)&&(resolved[e.after-1]<0||turn<resolved[e.after-1]+(e.rest??0)))return;if(e.mode==="triggered"&&l.goal[e.activateItem]-g[e.activateItem]<e.activateCount)return;timed[k]=turn;if(isAdaptive(e))w.zones[k]=resolveZone(l,e,w.b,limits(l,w.b,w.sale))})}
function retargetTurn(s,k){return s.retargets?.[k]??-1}
function warningMoves(e,retarget){return retarget>=0?Math.max(1,e.countdown):e.countdown}
function activation(l,s,k){
  const e=l.rivalEvents[k],r=retargetTurn(s,k),start=r>=0?r:e.triggerTurn;
  if(!isTracked(e))return s.turn<start?-1:s.turn<start+e.countdown?start:-2;
  return s.timed[k];
}
function replacementZone(l,board,reference){
  const rows=reference.map(i=>Math.floor(i/l.columns)),cols=reference.map(i=>i%l.columns);
  let best=[],bestKey=[Infinity,0,Infinity,Infinity,Infinity];
  for(let dr=-Math.min(...rows);dr<l.rows-Math.max(...rows);dr++){
    for(let dc=-Math.min(...cols);dc<l.columns-Math.max(...cols);dc++){
      const candidate=reference.map(i=>i+dr*l.columns+dc).filter(i=>board[i]!==".");
      const key=[Math.abs(dr)+Math.abs(dc),-candidate.length,Math.abs(dc),dr,dc];
      if(candidate.length&&cmp(key,bestKey)<0){best=candidate;bestKey=key}
    }
  }
  if(best.length)return best.sort((a,b)=>a-b);
  const distance=i=>Math.min(...reference.map(c=>Math.abs(Math.floor(i/l.columns)-Math.floor(c/l.columns))+Math.abs(i%l.columns-c%l.columns)));
  return board.flatMap((v,i)=>v==="."?[]:[i]).sort((a,b)=>distance(a)-distance(b)||a-b).slice(0,1);
}
function tryRetarget(l,w,k){
  if(l.analysisRivalEra===2)return false;
  if(retargetTurn(w,k)>=0)return false;
  const e=l.rivalEvents[k],original=zoneIdx(l,e.zone),current=w.zones?.[k]??original;
  if(current.some(i=>w.b[i]!=="."))return false;
  const replacement=replacementZone(l,w.b,current.length?current:original);
  if(!replacement.length)return false;
  if(!w.retargets)w.retargets=Array(l.rivalEvents.length).fill(-1);
  if(!w.zones)w.zones=Array(l.rivalEvents.length).fill(null);
  w.retargets[k]=w.turn;w.zones[k]=replacement;
  if(isTracked(e))w.timed[k]=w.turn;
  return true;
}
function retargetEmptyWarnings(l,w){
  if(!w.turn||won(w))return;
  for(let k=0;k<(l.rivalEvents||[]).length;k++){
    const e=l.rivalEvents[k],r=retargetTurn(w,k),start=r>=0?r:e.triggerTurn;
    const active=isTracked(e)?w.timed[k]>=0:w.turn>=start&&w.turn<start+e.countdown;
    if(active)tryRetarget(l,w,k);
  }
}
function grab(l,k,w,trace){
  const event=l.rivalEvents[k], board=w.b;
  const zone=w.zones?.[k]??zoneIdx(l,event.zone);
  const cells=zone.filter(i=>board[i]!==".");
  const counts={};
  for(const i of cells){
    const item=board[i];
    counts[item]=(counts[item]??0)+1;
    board[i]=".";
  }
  w.stolen+=cells.length;
  trace.push({type:cells.length?"grab":"miss",target:event.target,cells,counts,board:board.slice(),remaining:{...w.g}});
  if(cells.length){
    const settled=gravity(board,l.rows,l.columns);
    trace.push({type:"gravity",source:"rival",board:settled.slice(),remaining:{...w.g}});
    w.b=resolve(l,settled,w.g,"rival",trace);
  }
}
function fireWave(l,w,trace,source){w.sale.charge=0;let wave=l.saleWaves[w.sale.cursor++],keep=l.saleOverflow!=="discard"&&w.sale.cursor<l.saleWaves.length,q=w.sale.carry.slice(),landed=[],counts={};for(let d of wave.drops)q[d.column-1]+=d.items;for(let c=0;c<l.columns;c++){let e=0;while(e<l.rows&&w.b[e*l.columns+c]===".")e++;let n=Math.min(e,q[c].length);for(let k=0;k<n;k++){let i=(e-1-k)*l.columns+c;w.b[i]=q[c][k];landed.push(i);counts[q[c][k]]=(counts[q[c][k]]||0)+1}w.sale.carry[c]=keep?q[c].slice(n):""}landed.sort((a,b)=>a-b);trace.push({type:"sale",source,cells:landed,counts,board:w.b.slice(),remaining:{...w.g}});w.b=resolve(l,w.b,w.g,"sale",trace)}
function finish(l,w,trace){while(!won(w)){if(w.timed)activate(l,w);if(!w.sale||l.saleRescue!=="early"||w.sale.cursor>=l.saleWaves.length||validMoves(l,w.b).length)break;fireWave(l,w,trace,"sale-early")}retargetEmptyWarnings(l,w);let [status,reason]=verdict(l,w.b,w.g,saleSupply(l,w.sale)),state={board:w.b,remaining:w.g,turn:w.turn,stolen:w.stolen};if(w.timed)state.timed=w.timed;if(w.resolved)state.resolved=w.resolved;if(w.sale)state.sale=w.sale;if(w.zones)state.zones=w.zones;if(w.retargets)state.retargets=w.retargets;return {...state,status,reason}}

function start(l){validateLevel(l);let ev=l.rivalEvents||[],w={b:l.board.join("").split(""),g:{...l.goal},turn:0,stolen:0,timed:null,resolved:null,sale:null,zones:null};if(ev.some(isChained))w.resolved=ev.map(()=>-1);if(hasSale(l))w.sale={cursor:0,charge:0,carry:Array(l.columns).fill("")};if(ev.some(isAdaptive))w.zones=ev.map(()=>null);if(ev.some(isTracked))w.timed=ev.map(e=>isTracked(e)?-1:-3);return finish(l,w,[])}

function warnings(l,s){if(s.status!=="playing")return [];return (l.rivalEvents||[]).map((e,k)=>[e,activation(l,s,k),k]).filter(([,a])=>a>=0).map(([e,a,k])=>({...e,left:Math.max(0,a+warningMoves(e,retargetTurn(s,k))-s.turn),indices:zone(l,s,k)}))}

function canExpire(l,s,k){let e=(l.rivalEvents||[])[k];return !!e&&s.status==="playing"&&isTimed(e)&&e.expiry==="immediate"&&s.timed[k]>=0&&s.turn-s.timed[k]>=warningMoves(e,retargetTurn(s,k))}
function expire(l,s,k){if(!canExpire(l,s,k))return {valid:false,state:s,trace:[]};let w=work(s),trace=[];if(!tryRetarget(l,w,k)){w.timed[k]=-2;if(w.resolved)w.resolved[k]=s.turn;grab(l,k,w,trace)}return {valid:true,state:finish(l,w,trace),trace}}

function play(l,s,move,expired){
  let [r,c,x,y]=move,i=index(l,r,c),j=index(l,x,y);
  const bad=()=>({valid:false,state:s,trace:[]});
  if(s.status!=="playing"||i<0||j<0||Math.abs(r-x)+Math.abs(c-y)!==1||s.board[i]==="."||s.board[j]==="."||s.board[i]===s.board[j])return bad();
  const w=work(s),trace=[];[w.b[i],w.b[j]]=[w.b[j],w.b[i]];
  if(!matches(w.b,l.rows,l.columns).length)return bad();
  trace.push({type:"swap",cells:[i,j],board:w.b.slice(),remaining:{...w.g}});
  const canCharge=saleWavesLeft(l,s)>0;
  w.b=resolve(l,w.b,w.g,"player",trace,canCharge&&l.analysisRivalEra!==2?w.sale:null);
  if(canCharge&&l.analysisRivalEra===2)w.sale.charge++;
  const turn=++w.turn,timed=w.timed,events=l.rivalEvents||[];
  if(!won(w))for(let k=0;k<events.length;k++){
    const e=events[k],retarget=retargetTurn(w,k),countdown=warningMoves(e,retarget);
    if(!isTracked(e)){
      if(turn!==(retarget>=0?retarget:e.triggerTurn)+countdown)continue;
    }else{
      if(timed[k]<0||turn-timed[k]<countdown)continue;
      if(isTimed(e)&&expired!=null&&!expired[k])continue;
    }
    if(tryRetarget(l,w,k))continue;
    if(isTracked(e))timed[k]=-2;
    if(w.resolved)w.resolved[k]=turn;
    grab(l,k,w,trace);if(won(w))break;
  }
  while(w.sale&&!won(w)&&w.sale.cursor<l.saleWaves.length&&w.sale.charge>=chargeCost(l,w.sale.cursor))fireWave(l,w,trace,"sale");
  return {valid:true,state:finish(l,w,trace),trace};
}

function key(s){let k=[s.board.join(""),s.remaining,s.turn,s.stolen];if(s.timed)k.push(s.timed);if(s.resolved)k.push(s.resolved);if(s.sale)k.push("s",s.sale.cursor,s.sale.charge,s.sale.carry);if(s.zones)k.push("z",s.zones);if(s.retargets)k.push("n",s.retargets);return JSON.stringify(k)}


function solve(l,initial=start(l),budget=100000){let q=[{s:initial,path:[]}],seen=new Set([key(initial)]),wins=[];let first=validMoves(l,initial.board).length;for(let k=0;k<q.length;k++){let {s,path}=q[k];if(s.status==="win"){wins.push({s,path});continue}if(s.status==="lose")continue;for(let move of validMoves(l,s.board)){let v=play(l,s,move).state,h=key(v);if(seen.has(h))continue;if(q.length>=budget)return {status:"unknown",states:q.length,minMoves:wins.length?wins[0].path.length:null,solution:wins[0]?.path||null};seen.add(h);q.push({s:v,path:[...path,move]})}}return {status:wins.length?"solvable":"unsolvable",states:q.length,winningTerminalStates:wins.length,minMoves:wins[0]?.path.length??null,solution:wins[0]?.path||null,validFirstMoves:first,winningStealCounts:[...new Set(wins.map(x=>x.s.stolen))].sort((a,b)=>a-b)}}
export {matches,gravity,validMoves,validateLevel,start,warnings,play,solve,isTimed,isChained,isTracked,isAdaptive,hasSale,activation,canExpire,expire,isSoldOut,canRestock,zone,saleSupply,saleWavesLeft,saleMovesLeft,key,retargetTurn,warningMoves};
