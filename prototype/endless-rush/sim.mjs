// Headless Multi-Seed Simulator & Unit Assertion Suite for Endless Rush
// Runs directly on engine.mjs (100% single source of truth).
import {
  createEndlessGame,
  performSwap,
  findValidMoves,
  findMatches,
  countOccupied,
  waveMultiplier,
  DEFAULT_CONFIG
} from './engine.mjs';

function assert(cond, msg) {
  if (!cond) throw new Error('ASSERTION FAILED: ' + msg);
}

// --- 1. Core Invariant Unit Tests ---
export function runUnitTests() {
  // Test 1: Initial board 7x7 full, 0 matches, >=2 valid moves
  for (let s = 1; s <= 25; s++) {
    const g = createEndlessGame({}, s * 97);
    assert(g.board.length === 49, '7x7 board size');
    assert(countOccupied(g.board) === 49, 'Initial board must be 100% full');
    assert(findMatches(g.board, 7, 7).cells.length === 0, 'No initial matches');
    assert(findValidMoves(g.board, 7, 7).length >= 2, 'Has valid opening moves');
  }

  // Test 2: Multiplier table
  assert(waveMultiplier(1) === 1.0, 'Wave 1 x1');
  assert(waveMultiplier(2) === 1.5, 'Wave 2 x1.5');
  assert(waveMultiplier(3) === 2.0, 'Wave 3 x2');
  assert(waveMultiplier(4) === 2.5, 'Wave 4 x2.5');
  assert(waveMultiplier(5) === 3.0, 'Wave 5 x3');
  assert(waveMultiplier(8) === 3.0, 'Wave 8+ x3');

  // Test 3: Rival grabs BEFORE Flash Sale on same turn; max +1 energy per move; no double count
  const g = createEndlessGame({ saleEnergyThreshold: 4, rivalIntervalOverride: 4, initialBestScore: 500 }, 12345);
  let sawRivalBeforeSale = false;
  for (let step = 0; step < 30 && !g.gameOver; step++) {
    const moves = findValidMoves(g.board, g.config.rows, g.config.cols);
    if (!moves.length) break;
    const prevEnergy = g.saleEnergy;
    const res = performSwap(g, moves[0].a, moves[0].b);
    assert(res.valid, 'Valid move must succeed');
    const types = res.events.map(e => e.type);
    const grabIdx = types.findIndex(t => t === 'rival-grab' || t === 'rival-miss');
    const saleIdx = types.indexOf('sale-trigger');
    if (grabIdx >= 0 && saleIdx >= 0) {
      assert(grabIdx < saleIdx, 'Rival MUST resolve before Flash Sale on same turn');
      sawRivalBeforeSale = true;
    }
    if (saleIdx < 0) {
      assert(g.saleEnergy === prevEnergy + 1, 'Exactly +1 Sale energy per valid move (cascades add 0)');
    } else {
      assert(g.saleEnergy === 0, 'Sale energy resets to 0 after Flash Sale triggers');
    }
  }
  assert(sawRivalBeforeSale, 'Verified same-turn Rival -> Flash Sale precedence');

  // Test 4: Determinism across identical seeds
  const g1 = createEndlessGame({}, 777);
  const g2 = createEndlessGame({}, 777);
  for (let step = 0; step < 20 && !g1.gameOver; step++) {
    const m1 = findValidMoves(g1.board, 7, 7);
    const m2 = findValidMoves(g2.board, 7, 7);
    assert(m1.length === m2.length, 'Deterministic valid moves');
    if (!m1.length) break;
    performSwap(g1, m1[0].a, m1[0].b);
    performSwap(g2, m2[0].a, m2[0].b);
    assert(g1.score === g2.score && g1.board.join('') === g2.board.join(''), 'Byte-identical deterministic state');
  }
  return { passed: true, checks: 4 };
}

// --- 2. Bot Policies (Random / Greedy / Smart-Combo+Rescue / Balanced-Stock+Combo) ---
function pickMove(state, policy) {
  const moves = findValidMoves(state.board, state.config.rows, state.config.cols);
  if (!moves.length) return null;
  if (policy === 'random') {
    return moves[Math.floor(state.rng() * moves.length)];
  }
  const warned = new Set(state.rivalWarning ? state.rivalWarning.cells : []);
  const { rows, cols, saleEnergyThreshold } = state.config;
  const totalCells = rows * cols;
  const energyNeeded = saleEnergyThreshold - state.saleEnergy;
  let best = moves[0];
  let bestScore = -1e9;

  for (const m of moves) {
    let val = m.cells.length * 10 + (m.hasSquare ? 12 : 0);
    if (policy === 'smart' || policy === 'balanced') {
      // Simulate 1-ply full cascade score + rescue value + preserve mobility
      const copy = state.board.slice();
      copy[m.a] = state.board[m.b];
      copy[m.b] = state.board[m.a];
      let waves = 0, pts = 0, cleared = 0;
      let cur = copy;
      let savedWarned = 0;
      for (const idx of m.cells) if (warned.has(idx)) savedWarned++;
      while (true) {
        const res = findMatches(cur, rows, cols);
        if (!res.cells.length) break;
        waves++;
        cleared += res.cells.length;
        pts += res.cells.length * 10 * waveMultiplier(waves);
        for (const idx of res.cells) cur[idx] = '.';
        // Gravity
        for (let c = 0; c < cols; c++) {
          let w = rows - 1;
          for (let r = rows - 1; r >= 0; r--) if (cur[r * cols + c] !== '.') cur[w-- * cols + c] = cur[r * cols + c];
          while (w >= 0) cur[w-- * cols + c] = '.';
        }
      }
      // Count warned cells that became empty after gravity (gravity rescue!)
      let emptiedWarned = 0;
      for (const idx of warned) if (cur[idx] === '.') emptiedWarned++;
      const nextMoves = findValidMoves(cur, rows, cols).length;
      const remainingStock = countOccupied(cur);
      const urgency = state.rivalWarning ? (state.rivalWarning.movesLeft === 1 ? 45 : 22) : 0;

      if (policy === 'smart') {
        val = pts + (emptiedWarned * urgency) + (savedWarned * 10) + Math.min(nextMoves, 8) * 14 + (nextMoves === 0 ? -500 : 0);
      } else {
        // 'balanced': Human-like stock-aware player.
        // If Flash Sale triggers THIS turn (energyNeeded <= 1), unleash max combo!
        // Otherwise, strongly value keeping enough stock & moves alive to reach Flash Sale.
        if (energyNeeded <= 1) {
          val = pts * 1.15 + (emptiedWarned * urgency) + Math.min(nextMoves, 10) * 8;
        } else {
          const stockRatio = remainingStock / totalCells;
          const survivalBonus = Math.min(nextMoves, 10) * 32 + remainingStock * 7;
          const drainPenalty = stockRatio < 0.55 ? cleared * 12 : cleared * 3;
          const deadPenalty = nextMoves === 0 ? -1500 : (nextMoves === 1 ? -280 : 0);
          val = pts * 0.65 + (emptiedWarned * (urgency + 15)) + survivalBonus - drainPenalty + deadPenalty;
        }
      }
    }
    if (val > bestScore) {
      bestScore = val;
      best = m;
    }
  }
  return best;
}

function percentile(sorted, p) {
  if (!sorted.length) return 0;
  const idx = Math.min(sorted.length - 1, Math.max(0, Math.floor((sorted.length - 1) * p)));
  return sorted[idx];
}

export function simulateConfig(configOverride = {}, { seeds = 100, policy = 'smart', secPerMove = 3.2, maxMoves = 400 } = {}) {
  const results = [];
  // Also simulate sequential "career" best-score progression (sessions of 5 runs per seed cohort)
  let beatBestRuns = 0;
  let totalCareerRuns = 0;
  let runningBest = 0;

  for (let s = 1; s <= seeds; s++) {
    const startBest = configOverride.initialBestScore != null ? configOverride.initialBestScore : runningBest;
    const g = createEndlessGame({ ...DEFAULT_CONFIG, ...configOverride, initialBestScore: startBest }, 10000 + s * 131);

    let totalSaleWaves = 0;
    let maxMovesInRun = 0;
    while (!g.gameOver && g.moves < maxMoves) {
      const m = pickMove(g, policy);
      if (!m) break;
      const res = performSwap(g, m.a, m.b);
      if (!res.valid) break;
      if (res.events.some(e => e.type === 'sale-trigger')) totalSaleWaves++;
      maxMovesInRun = g.moves;
    }

    const diedBeforeFirstSale = g.gameOver && g.salesTriggered === 0;
    const diedBeforePendingSale = g.gameOver && g.saleEnergy > 0;
    const estSeconds = g.moves * secPerMove;
    const beatBest = startBest > 0 && g.score > startBest;
    if (s % 5 === 1) {
      runningBest = g.score; // Run 1 sets initial best for a 5-run player session
    } else {
      totalCareerRuns++;
      if (g.score > runningBest) {
        beatBestRuns++;
        runningBest = g.score;
      }
    }

    results.push({
      seed: s,
      moves: g.moves,
      score: g.score,
      estSeconds,
      sales: g.salesTriggered,
      maxCombo: g.maxCombo,
      comboRate: g.moves > 0 ? g.totalCombos / g.moves : 0,
      rivalGrabs: g.rivalGrabsTotal,
      stolen: g.itemsStolenTotal,
      saved: g.itemsSavedFromRival,
      diedBeforeFirstSale,
      diedBeforePendingSale,
      hitCap: g.moves >= maxMoves,
      beatBest
    });
  }

  const movesArr = results.map(r => r.moves).sort((a, b) => a - b);
  const scoreArr = results.map(r => r.score).sort((a, b) => a - b);
  const avg = arr => arr.reduce((a, b) => a + b, 0) / Math.max(1, arr.length);

  return {
    policy,
    seeds,
    config: { ...DEFAULT_CONFIG, ...configOverride },
    movesAvg: +avg(movesArr).toFixed(1),
    movesP10: percentile(movesArr, 0.10),
    movesMedian: percentile(movesArr, 0.50),
    movesP90: percentile(movesArr, 0.90),
    durationMinMedian: +((percentile(movesArr, 0.50) * secPerMove) / 60).toFixed(2),
    durationMinAvg: +((avg(movesArr) * secPerMove) / 60).toFixed(2),
    scoreAvg: Math.round(avg(scoreArr)),
    scoreP10: percentile(scoreArr, 0.10),
    scoreMedian: percentile(scoreArr, 0.50),
    scoreP90: percentile(scoreArr, 0.90),
    scoreMax: scoreArr[scoreArr.length - 1] || 0,
    comboRatePct: +(avg(results.map(r => r.comboRate)) * 100).toFixed(1),
    maxComboAvg: +avg(results.map(r => r.maxCombo)).toFixed(2),
    salesAvg: +avg(results.map(r => r.sales)).toFixed(1),
    rivalGrabsAvg: +avg(results.map(r => r.rivalGrabs)).toFixed(1),
    stolenAvg: +avg(results.map(r => r.stolen)).toFixed(1),
    savedAvg: +avg(results.map(r => r.saved)).toFixed(1),
    earlyDeathPct: +(results.filter(r => r.moves < 12).length / seeds * 100).toFixed(1),
    tooLongPct: +(results.filter(r => r.moves > 110).length / seeds * 100).toFixed(1),
    hitCapPct: +(results.filter(r => r.hitCap).length / seeds * 100).toFixed(1),
    diedBeforeFirstSalePct: +(results.filter(r => r.diedBeforeFirstSale).length / seeds * 100).toFixed(1),
    diedWithPartialEnergyPct: +(results.filter(r => r.diedBeforePendingSale).length / seeds * 100).toFixed(1),
    careerBeatBestPct: +(beatBestRuns / Math.max(1, totalCareerRuns) * 100).toFixed(1)
  };
}

// CLI execution when run via Node
if (typeof process !== 'undefined' && process.argv && process.argv[1] && process.argv[1].endsWith('sim.mjs')) {
  const unit = runUnitTests();
  console.log('UNIT TESTS PASS:', JSON.stringify(unit));

  const presets = [
    { name: 'Baseline (7x7, 4 items, Sale 4/20, Rival 4) — Balanced Bot', cfg: {}, policy: 'balanced' },
    { name: 'Baseline (7x7, 4 items, Sale 4/20, Rival 4) — Smart Combo Bot', cfg: {}, policy: 'smart' },
    { name: 'Baseline (7x7, 4 items, Sale 4/20, Rival 4) — Greedy Bot', cfg: {}, policy: 'greedy' },
    { name: 'Baseline (7x7, 4 items, Sale 4/20, Rival 4) — Random Bot', cfg: {}, policy: 'random' },
    { name: 'Tuned A: 7x7, 4 items, Sale 3 / Refill All — Balanced Bot', cfg: { saleEnergyThreshold: 3, saleRefillAll: true }, policy: 'balanced' },
    { name: 'Tuned A: 7x7, 4 items, Sale 3 / Refill All — Smart Bot', cfg: { saleEnergyThreshold: 3, saleRefillAll: true }, policy: 'smart' },
    { name: 'Tuned A: 7x7, 4 items, Sale 3 / Refill All — Random Bot', cfg: { saleEnergyThreshold: 3, saleRefillAll: true }, policy: 'random' },
    { name: 'Tuned B: 7x7, 4 items, Sale 3 / Refill 24 — Balanced Bot', cfg: { saleEnergyThreshold: 3, saleRefillCount: 24 }, policy: 'balanced' },
    { name: 'Tuned C: 7x7, 5 items, Sale 4 / Refill All — Balanced Bot', cfg: { itemTypes: 5, saleEnergyThreshold: 4, saleRefillAll: true }, policy: 'balanced' },
    { name: 'Tuned C: 7x7, 5 items, Sale 4 / Refill All — Smart Bot', cfg: { itemTypes: 5, saleEnergyThreshold: 4, saleRefillAll: true }, policy: 'smart' },
    { name: 'Tuned D: 8x8, 4 items, Sale 4 / Refill 28 — Balanced Bot', cfg: { rows: 8, cols: 8, saleEnergyThreshold: 4, saleRefillCount: 28 }, policy: 'balanced' },
    { name: 'Tuned E: 7x7, 4 items, Sale 4 / Refill All — Balanced Bot', cfg: { saleEnergyThreshold: 4, saleRefillAll: true }, policy: 'balanced' }
  ];

  console.log('\n=== ENDLESS RUSH MULTI-SEED SIMULATION (200 seeds each, 3.5s/move est.) ===');
  for (const p of presets) {
    const r = simulateConfig(p.cfg, { seeds: 200, policy: p.policy || 'balanced', secPerMove: 3.5 });
    console.log(`\n[${p.name}] (policy=${r.policy})`);
    console.log(`  Moves: avg=${r.movesAvg} (p10=${r.movesP10}, med=${r.movesMedian}, p90=${r.movesP90}) | Est. time: med=${r.durationMinMedian}m, avg=${r.durationMinAvg}m`);
    console.log(`  Score: avg=${r.scoreAvg} (p10=${r.scoreP10}, med=${r.scoreMedian}, p90=${r.scoreP90}, max=${r.scoreMax})`);
    console.log(`  Combos: ${r.comboRatePct}% moves | Avg maxCombo=${r.maxComboAvg} | Flash Sales/run=${r.salesAvg}`);
    console.log(`  Rival: grabs/run=${r.rivalGrabsAvg}, stolen=${r.stolenAvg}, saved=${r.savedAvg}`);
    console.log(`  Risk: earlyDeath(<12m)=${r.earlyDeathPct}%, tooLong(>110m)=${r.tooLongPct}%, hit400Cap=${r.hitCapPct}%, dieBefore1stSale=${r.diedBeforeFirstSalePct}%, careerBeatBest=${r.careerBeatBestPct}%`);
  }
}
