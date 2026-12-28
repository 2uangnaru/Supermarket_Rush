// Supermarket Rush — Endless Rush (Challenge) Deterministic Rule Engine
// Standalone prototype engine. Zero dependency on Play mode core, levels, or progression.

export const ITEM_POOL = ['T', 'M', 'C', 'E', 'L', 'S'];

export const ITEM_META = {
  T: { id: 'ITEM_01', name: 'Tomato',  color: '#ef4444' },
  M: { id: 'ITEM_02', name: 'Milk',    color: '#38bdf8' },
  C: { id: 'ITEM_03', name: 'Cheese',  color: '#facc15' },
  E: { id: 'ITEM_04', name: 'Eggs',    color: '#fb923c' },
  L: { id: 'ITEM_05', name: 'Lettuce', color: '#4ade80' },
  S: { id: 'ITEM_06', name: 'Steak',   color: '#f472b6' }
};

export const DEFAULT_CONFIG = {
  rows: 7,
  cols: 7,
  itemTypes: 4,
  saleEnergyThreshold: 4,
  saleRefillCount: 20,
  saleRefillAll: false,
  rivalCellCount: 4,
  rivalWarningMoves: 2,
  rivalIntervalOverride: 0, // 0 = Difficulty Director auto; >=3 = fixed moves between grabs (incl. 2 warning moves)
  initialBestScore: 0,
  basePointsPerItem: 10
};

export function createRng(seed) {
  let a = (seed >>> 0) || 1;
  return function next() {
    a |= 0;
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export function waveMultiplier(wave) {
  if (wave <= 1) return 1.0;
  if (wave === 2) return 1.5;
  if (wave === 3) return 2.0;
  if (wave === 4) return 2.5;
  return 3.0;
}

export function comboLabel(wave) {
  if (wave <= 1) return '';
  if (wave === 2) return 'NICE!';
  if (wave === 3) return 'GREAT!';
  if (wave === 4) return 'AMAZING!';
  return 'SUPER RUSH!';
}

export function findMatches(board, rows, cols) {
  const matched = new Set();
  const squares = [];
  let hasLine = false;

  // Horizontal 3+
  for (let r = 0; r < rows; r++) {
    let c = 0;
    while (c < cols) {
      const v = board[r * cols + c];
      if (v === '.') { c++; continue; }
      let end = c + 1;
      while (end < cols && board[r * cols + end] === v) end++;
      if (end - c >= 3) {
        hasLine = true;
        for (let k = c; k < end; k++) matched.add(r * cols + k);
      }
      c = end;
    }
  }

  // Vertical 3+
  for (let c = 0; c < cols; c++) {
    let r = 0;
    while (r < rows) {
      const v = board[r * cols + c];
      if (v === '.') { r++; continue; }
      let end = r + 1;
      while (end < rows && board[end * cols + c] === v) end++;
      if (end - r >= 3) {
        hasLine = true;
        for (let k = r; k < end; k++) matched.add(k * cols + c);
      }
      r = end;
    }
  }

  // 2x2 Squares
  for (let r = 0; r < rows - 1; r++) {
    for (let c = 0; c < cols - 1; c++) {
      const i = r * cols + c;
      const v = board[i];
      if (v === '.') continue;
      if (board[i + 1] === v && board[i + cols] === v && board[i + cols + 1] === v) {
        squares.push([i, i + 1, i + cols, i + cols + 1]);
        matched.add(i);
        matched.add(i + 1);
        matched.add(i + cols);
        matched.add(i + cols + 1);
      }
    }
  }

  const cells = [...matched].sort((a, b) => a - b);
  return { cells, hasSquare: squares.length > 0, hasLine, squares };
}

export function applyGravity(board, rows, cols) {
  const next = board.slice();
  const moves = []; // { from, to, item }
  for (let c = 0; c < cols; c++) {
    let write = rows - 1;
    for (let r = rows - 1; r >= 0; r--) {
      const src = r * cols + c;
      const item = board[src];
      if (item !== '.') {
        const dst = write * cols + c;
        next[dst] = item;
        if (src !== dst) moves.push({ from: src, to: dst, item });
        write--;
      }
    }
    while (write >= 0) {
      next[write * cols + c] = '.';
      write--;
    }
  }
  return { board: next, moves };
}

export function findValidMoves(board, rows, cols) {
  const out = [];
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      const i = r * cols + c;
      if (board[i] === '.') continue;
      // Right swap
      if (c + 1 < cols) {
        const j = i + 1;
        if (board[j] !== '.' && board[i] !== board[j]) {
          const copy = board.slice();
          copy[i] = board[j];
          copy[j] = board[i];
          const res = findMatches(copy, rows, cols);
          if (res.cells.length > 0) out.push({ a: i, b: j, cells: res.cells, hasSquare: res.hasSquare });
        }
      }
      // Down swap
      if (r + 1 < rows) {
        const j = i + cols;
        if (board[j] !== '.' && board[i] !== board[j]) {
          const copy = board.slice();
          copy[i] = board[j];
          copy[j] = board[i];
          const res = findMatches(copy, rows, cols);
          if (res.cells.length > 0) out.push({ a: i, b: j, cells: res.cells, hasSquare: res.hasSquare });
        }
      }
    }
  }
  return out;
}

export function countOccupied(board) {
  let n = 0;
  for (let i = 0; i < board.length; i++) if (board[i] !== '.') n++;
  return n;
}

export function generateInitialBoard(rows, cols, itemTypes, rng) {
  const types = ITEM_POOL.slice(0, Math.max(3, Math.min(ITEM_POOL.length, itemTypes)));
  for (let attempt = 0; attempt < 200; attempt++) {
    const board = new Array(rows * cols).fill('.');
    for (let r = 0; r < rows; r++) {
      for (let c = 0; c < cols; c++) {
        const idx = r * cols + c;
        const allowed = types.filter(t => {
          // Avoid horizontal 3
          if (c >= 2 && board[idx - 1] === t && board[idx - 2] === t) return false;
          // Avoid vertical 3
          if (r >= 2 && board[idx - cols] === t && board[idx - 2 * cols] === t) return false;
          // Avoid 2x2 square
          if (r >= 1 && c >= 1 && board[idx - 1] === t && board[idx - cols] === t && board[idx - cols - 1] === t) return false;
          return true;
        });
        const choices = allowed.length ? allowed : types;
        board[idx] = choices[Math.floor(rng() * choices.length)];
      }
    }
    if (findMatches(board, rows, cols).cells.length === 0) {
      const moves = findValidMoves(board, rows, cols);
      if (moves.length >= 2) return board;
    }
  }
  // Fallback deterministic pattern with guaranteed valid swap
  const board = new Array(rows * cols);
  for (let r = 0; r < rows; r++) {
    for (let c = 0; c < cols; c++) {
      board[r * cols + c] = types[(r * 2 + c) % types.length];
    }
  }
  return board;
}

// Difficulty Director: returns total interval (in valid moves, INCLUDING the 2 warning moves)
// between consecutive Rival grabs, based on score vs runStartBestScore, moves, sales, and fullness.
export function computeDirectorInterval(state) {
  const cfg = state.config;
  if (cfg.rivalIntervalOverride >= 3) {
    return cfg.rivalIntervalOverride;
  }

  // Reference Best Score at start of run; fallback to 2500 on first-ever run so pressure still arcs smoothly.
  const refBest = state.runStartBestScore > 0 ? state.runStartBestScore : 2500;
  const scoreRatio = state.score / refBest;
  const movePressure = state.moves / 38;
  const salePressure = state.salesTriggered / 9;
  const effectiveRatio = Math.max(scoreRatio, Math.min(0.95, 0.55 * movePressure + 0.45 * salePressure));

  let minInt, maxInt;
  if (effectiveRatio < 0.40) {
    minInt = 7; maxInt = 8;
  } else if (effectiveRatio < 0.70) {
    minInt = 5; maxInt = 6;
  } else if (effectiveRatio < 0.90) {
    minInt = 4; maxInt = 5;
  } else {
    minInt = 3; maxInt = 4;
  }

  let interval = minInt + (state.rng() < 0.5 ? 0 : (maxInt - minInt));

  // Gentle anti-unfairness breath when board is very sparse (< 35% full) early/mid game:
  // never forces loss, keeps tension fair and readable.
  const filledRatio = countOccupied(state.board) / (cfg.rows * cfg.cols);
  if (filledRatio < 0.35 && effectiveRatio < 0.85) {
    interval += 1;
  }
  return Math.max(cfg.rivalWarningMoves + 1, interval);
}

// Pick K occupied cells prioritizing non-adjacent scattered targets (no clumped Red Zone).
export function pickScatteredRivalCells(board, rows, cols, count, rng) {
  const occupied = [];
  for (let i = 0; i < board.length; i++) {
    if (board[i] !== '.') occupied.push(i);
  }
  if (occupied.length === 0 || count <= 0) return [];
  const targetCount = Math.min(count, occupied.length);

  // Fisher-Yates shuffle for unbiased deterministic selection
  for (let i = occupied.length - 1; i > 0; i--) {
    const j = Math.floor(rng() * (i + 1));
    [occupied[i], occupied[j]] = [occupied[j], occupied[i]];
  }

  const picked = [];
  const distCheb = (a, b) => Math.max(
    Math.abs(Math.floor(a / cols) - Math.floor(b / cols)),
    Math.abs((a % cols) - (b % cols))
  );
  const distMan = (a, b) =>
    Math.abs(Math.floor(a / cols) - Math.floor(b / cols)) +
    Math.abs((a % cols) - (b % cols));

  // Pass 1: strictly non-adjacent including diagonals (Chebyshev >= 2)
  for (const cell of occupied) {
    if (picked.length >= targetCount) break;
    if (picked.every(p => distCheb(p, cell) >= 2)) picked.push(cell);
  }
  // Pass 2: orthogonally non-adjacent (Manhattan >= 2)
  if (picked.length < targetCount) {
    for (const cell of occupied) {
      if (picked.length >= targetCount) break;
      if (picked.includes(cell)) continue;
      if (picked.every(p => distMan(p, cell) >= 2)) picked.push(cell);
    }
  }
  // Pass 3: fallback any remaining occupied cell
  if (picked.length < targetCount) {
    for (const cell of occupied) {
      if (picked.length >= targetCount) break;
      if (!picked.includes(cell)) picked.push(cell);
    }
  }

  return picked.sort((a, b) => a - b);
}

export function createEndlessGame(userConfig = {}, seed = Date.now()) {
  const config = { ...DEFAULT_CONFIG, ...userConfig };
  config.rows = Math.max(5, Math.min(8, Math.round(config.rows)));
  config.cols = Math.max(5, Math.min(8, Math.round(config.cols)));
  config.itemTypes = Math.max(3, Math.min(ITEM_POOL.length, Math.round(config.itemTypes)));
  config.saleEnergyThreshold = Math.max(2, Math.min(8, Math.round(config.saleEnergyThreshold)));
  config.saleRefillCount = Math.max(4, Math.min(config.rows * config.cols, Math.round(config.saleRefillCount)));
  config.rivalCellCount = Math.max(1, Math.min(8, Math.round(config.rivalCellCount)));
  config.rivalWarningMoves = 2;

  const rng = createRng(seed);
  const board = generateInitialBoard(config.rows, config.cols, config.itemTypes, rng);

  const state = {
    seed,
    config,
    rng,
    board,
    score: 0,
    runStartBestScore: Math.max(0, Math.round(config.initialBestScore || 0)),
    bestScore: Math.max(0, Math.round(config.initialBestScore || 0)),
    newRecordTriggered: false,
    moves: 0,
    saleEnergy: 0,
    salesTriggered: 0,
    rivalWarning: null, // null | { cells: number[], movesLeft: 2|1 }
    movesUntilNextWarning: 0,
    rivalGrabsTotal: 0,
    itemsStolenTotal: 0,
    itemsSavedFromRival: 0,
    rivalMissesTotal: 0,
    maxCombo: 0,
    totalCombos: 0, // moves with cascade >= 2
    totalMatchedItems: 0,
    gameOver: false,
    gameOverReason: null
  };

  // Schedule first Rival warning using Difficulty Director (total interval minus 2 warning moves)
  const firstInterval = computeDirectorInterval(state);
  state.movesUntilNextWarning = Math.max(1, firstInterval - config.rivalWarningMoves);
  return state;
}

function checkNewRecord(state, events) {
  if (state.score > state.bestScore) {
    state.bestScore = state.score;
  }
  if (!state.newRecordTriggered && state.runStartBestScore > 0 && state.score > state.runStartBestScore) {
    state.newRecordTriggered = true;
    events.push({
      type: 'new-record',
      score: state.score,
      previousBest: state.runStartBestScore
    });
  }
}

function resolveMatchesLoop(state, source, awardScore, events) {
  const { rows, cols, basePointsPerItem } = state.config;
  let wave = 0;
  let totalCleared = 0;
  let totalPoints = 0;

  while (true) {
    const m = findMatches(state.board, rows, cols);
    if (m.cells.length === 0) break;
    wave++;
    const mult = waveMultiplier(wave);
    const points = awardScore ? Math.round(m.cells.length * basePointsPerItem * mult) : 0;
    const matchedItems = m.cells.map(idx => ({ idx, item: state.board[idx] }));

    for (const idx of m.cells) {
      state.board[idx] = '.';
    }
    totalCleared += m.cells.length;
    if (awardScore) {
      state.score += points;
      state.totalMatchedItems += m.cells.length;
      totalPoints += points;
    }

    events.push({
      type: 'match',
      source,
      wave,
      multiplier: mult,
      label: awardScore ? comboLabel(wave) : '',
      cells: m.cells,
      matchedItems,
      hasSquare: m.hasSquare,
      points,
      scoreAfter: state.score,
      boardAfter: state.board.slice()
    });

    if (awardScore) checkNewRecord(state, events);

    const grav = applyGravity(state.board, rows, cols);
    state.board = grav.board;
    events.push({
      type: 'gravity',
      source,
      wave,
      moves: grav.moves,
      boardAfter: state.board.slice()
    });
  }

  return { waves: wave, totalCleared, totalPoints };
}

function executeFlashSale(state, events) {
  const { rows, cols, itemTypes, saleRefillCount, saleRefillAll } = state.config;
  const types = ITEM_POOL.slice(0, itemTypes);

  state.saleEnergy = 0;
  state.salesTriggered++;

  events.push({
    type: 'sale-trigger',
    waveNumber: state.salesTriggered,
    saleEnergy: 0
  });

  // Collect empty column counts (since gravity packed board, empty slots in col c are rows 0..emptyCount-1)
  const colEmpty = [];
  let totalEmpty = 0;
  for (let c = 0; c < cols; c++) {
    let e = 0;
    while (e < rows && state.board[e * cols + c] === '.') e++;
    colEmpty.push(e);
    totalEmpty += e;
  }

  const targetRefill = saleRefillAll ? totalEmpty : Math.min(saleRefillCount, totalEmpty);
  const colDrops = new Array(cols).fill(0);

  if (targetRefill >= totalEmpty) {
    for (let c = 0; c < cols; c++) colDrops[c] = colEmpty[c];
  } else if (targetRefill > 0) {
    // Distribute drops evenly across empty columns with slight randomness so board fills gracefully
    let rem = targetRefill;
    const colOrder = Array.from({ length: cols }, (_, c) => c);
    while (rem > 0) {
      // Shuffle order each pass
      for (let i = colOrder.length - 1; i > 0; i--) {
        const j = Math.floor(state.rng() * (i + 1));
        [colOrder[i], colOrder[j]] = [colOrder[j], colOrder[i]];
      }
      let placedAny = false;
      for (const c of colOrder) {
        if (rem <= 0) break;
        if (colDrops[c] < colEmpty[c]) {
          colDrops[c]++;
          rem--;
          placedAny = true;
        }
      }
      if (!placedAny) break;
    }
  }

  const drops = []; // { idx, col, row, item }
  for (let c = 0; c < cols; c++) {
    const n = colDrops[c];
    const emptyTop = colEmpty[c];
    // Fill bottom-most empty slots in column c first (items land on top of existing stack)
    for (let k = 0; k < n; k++) {
      const r = emptyTop - 1 - k;
      const idx = r * cols + c;
      const item = types[Math.floor(state.rng() * types.length)];
      state.board[idx] = item;
      drops.push({ idx, row: r, col: c, item });
    }
  }

  events.push({
    type: 'sale-refill',
    waveNumber: state.salesTriggered,
    drops,
    refilledCount: drops.length,
    boardAfter: state.board.slice()
  });

  // Resolve any cascades triggered by Flash Sale: awards score, NEVER adds Sale energy.
  const saleRes = resolveMatchesLoop(state, 'sale', true, events);
  if (saleRes.waves > state.maxCombo) state.maxCombo = saleRes.waves;
  return { refilledCount: drops.length, saleWaves: saleRes.waves, salePoints: saleRes.totalPoints };
}

export function performSwap(state, a, b) {
  if (state.gameOver) return { valid: false, reason: 'game-over', events: [] };
  const { rows, cols, saleEnergyThreshold, rivalCellCount, rivalWarningMoves } = state.config;
  if (a < 0 || b < 0 || a >= rows * cols || b >= rows * cols || a === b) {
    return { valid: false, reason: 'out-of-bounds', events: [] };
  }
  const ar = Math.floor(a / cols), ac = a % cols;
  const br = Math.floor(b / cols), bc = b % cols;
  if (Math.abs(ar - br) + Math.abs(ac - bc) !== 1) {
    return { valid: false, reason: 'not-adjacent', events: [] };
  }
  if (state.board[a] === '.' || state.board[b] === '.' || state.board[a] === state.board[b]) {
    return { valid: false, reason: 'invalid-cells', events: [] };
  }

  // Test swap
  const testBoard = state.board.slice();
  testBoard[a] = state.board[b];
  testBoard[b] = state.board[a];
  const initialMatch = findMatches(testBoard, rows, cols);
  if (initialMatch.cells.length === 0) {
    return { valid: false, reason: 'no-match', events: [{ type: 'invalid-swap', a, b }] };
  }

  const events = [];
  state.board = testBoard;
  state.moves++;
  events.push({ type: 'swap', a, b, boardAfter: state.board.slice() });

  // 1. Player Match -> Gravity -> Cascade
  const playerRes = resolveMatchesLoop(state, 'player', true, events);
  if (playerRes.waves > state.maxCombo) state.maxCombo = playerRes.waves;
  if (playerRes.waves >= 2) state.totalCombos++;

  // Charge Flash Sale energy: strictly +1 per valid player match move (cascades don't add extra)
  const prevEnergy = state.saleEnergy;
  state.saleEnergy = Math.min(saleEnergyThreshold, state.saleEnergy + 1);
  const firstPlayerMatch = events.find(e => e.type === 'match' && e.source === 'player');
  const chargeOrigin = firstPlayerMatch ? firstPlayerMatch.cells : [a, b];
  events.push({
    type: 'sale-charge',
    from: prevEnergy,
    to: state.saleEnergy,
    threshold: saleEnergyThreshold,
    originCells: chargeOrigin.slice(0, 3)
  });

  // 2. Rival Grab if due (ALWAYS before Flash Sale on the same turn!)
  if (state.rivalWarning) {
    state.rivalWarning.movesLeft--;
    if (state.rivalWarning.movesLeft <= 0) {
      const warned = state.rivalWarning.cells.slice();
      const stolen = [];
      const missed = [];
      for (const idx of warned) {
        if (state.board[idx] !== '.') {
          stolen.push({ idx, item: state.board[idx] });
          state.board[idx] = '.';
        } else {
          missed.push(idx);
        }
      }
      state.rivalGrabsTotal++;
      state.itemsStolenTotal += stolen.length;
      state.itemsSavedFromRival += missed.length;
      if (stolen.length === 0) state.rivalMissesTotal++;
      state.rivalWarning = null;

      events.push({
        type: stolen.length > 0 ? 'rival-grab' : 'rival-miss',
        warnedCells: warned,
        stolen,
        missed,
        boardAfter: state.board.slice()
      });

      if (stolen.length > 0) {
        const grav = applyGravity(state.board, rows, cols);
        state.board = grav.board;
        events.push({
          type: 'gravity',
          source: 'rival',
          wave: 0,
          moves: grav.moves,
          boardAfter: state.board.slice()
        });
        // Incidental cascade after AI grab: resolves board, awards 0 score & 0 energy
        resolveMatchesLoop(state, 'rival', false, events);
      }

      // Schedule next warning via Difficulty Director
      const nextInterval = computeDirectorInterval(state);
      state.movesUntilNextWarning = Math.max(1, nextInterval - rivalWarningMoves);
    } else {
      events.push({
        type: 'rival-warn-update',
        cells: state.rivalWarning.cells.slice(),
        movesLeft: state.rivalWarning.movesLeft
      });
    }
  } else {
    state.movesUntilNextWarning--;
  }

  // 3. Flash Sale if energy is full -> Refill -> Cascade
  if (state.saleEnergy >= saleEnergyThreshold) {
    executeFlashSale(state, events);
  }

  // 4. Announce next Rival warning if rest interval elapsed and no warning currently active
  if (!state.rivalWarning && state.movesUntilNextWarning <= 0) {
    const picked = pickScatteredRivalCells(state.board, rows, cols, rivalCellCount, state.rng);
    if (picked.length > 0) {
      state.rivalWarning = { cells: picked, movesLeft: rivalWarningMoves };
      events.push({
        type: 'rival-announce',
        cells: picked.slice(),
        movesLeft: rivalWarningMoves
      });
    }
  }

  // 5. Game Over check (only after Rival & Flash Sale fully resolved!)
  const remainingMoves = findValidMoves(state.board, rows, cols);
  if (remainingMoves.length === 0) {
    state.gameOver = true;
    state.gameOverReason = 'no-moves';
    events.push({
      type: 'game-over',
      reason: 'no-moves',
      score: state.score,
      bestScore: state.bestScore,
      isNewRecord: state.score > state.runStartBestScore && state.score > 0
    });
  }

  return {
    valid: true,
    events,
    playerWaves: playerRes.waves,
    validMovesCount: remainingMoves.length
  };
}

// --- Debug / QA helper actions ---
export function debugForceWarning(state, movesLeft = 2) {
  const { rows, cols, rivalCellCount } = state.config;
  const picked = pickScatteredRivalCells(state.board, rows, cols, rivalCellCount, state.rng);
  if (!picked.length) return [];
  state.rivalWarning = { cells: picked, movesLeft: Math.max(1, Math.min(2, movesLeft)) };
  state.movesUntilNextWarning = 0;
  return [{ type: 'rival-announce', cells: picked.slice(), movesLeft: state.rivalWarning.movesLeft }];
}

export function debugForceRivalGrab(state) {
  const events = [];
  if (!state.rivalWarning) {
    events.push(...debugForceWarning(state, 1));
  }
  if (!state.rivalWarning) return events;
  const { rows, cols, rivalWarningMoves } = state.config;
  const warned = state.rivalWarning.cells.slice();
  const stolen = [];
  const missed = [];
  for (const idx of warned) {
    if (state.board[idx] !== '.') {
      stolen.push({ idx, item: state.board[idx] });
      state.board[idx] = '.';
    } else {
      missed.push(idx);
    }
  }
  state.rivalGrabsTotal++;
  state.itemsStolenTotal += stolen.length;
  state.itemsSavedFromRival += missed.length;
  state.rivalWarning = null;
  events.push({
    type: stolen.length > 0 ? 'rival-grab' : 'rival-miss',
    warnedCells: warned,
    stolen,
    missed,
    boardAfter: state.board.slice()
  });
  if (stolen.length > 0) {
    const grav = applyGravity(state.board, rows, cols);
    state.board = grav.board;
    events.push({ type: 'gravity', source: 'rival', wave: 0, moves: grav.moves, boardAfter: state.board.slice() });
    resolveMatchesLoop(state, 'rival', false, events);
  }
  const nextInterval = computeDirectorInterval(state);
  state.movesUntilNextWarning = Math.max(1, nextInterval - rivalWarningMoves);
  return events;
}

export function debugForceFlashSale(state) {
  const events = [];
  state.saleEnergy = state.config.saleEnergyThreshold;
  executeFlashSale(state, events);
  return events;
}

export function debugStampSoldOut(state, count = 8) {
  const { rows, cols } = state.config;
  const occupied = [];
  for (let i = 0; i < state.board.length; i++) if (state.board[i] !== '.') occupied.push(i);
  for (let i = occupied.length - 1; i > 0; i--) {
    const j = Math.floor(state.rng() * (i + 1));
    [occupied[i], occupied[j]] = [occupied[j], occupied[i]];
  }
  const remove = occupied.slice(0, Math.min(count, Math.max(0, occupied.length - 6)));
  for (const idx of remove) state.board[idx] = '.';
  const grav = applyGravity(state.board, rows, cols);
  state.board = grav.board;
  return [{ type: 'gravity', source: 'debug', wave: 0, moves: grav.moves, boardAfter: state.board.slice() }];
}

export function debugForceNewRecord(state) {
  const events = [];
  if (state.runStartBestScore <= 0) state.runStartBestScore = Math.max(500, state.score + 100);
  state.newRecordTriggered = false;
  state.score = Math.max(state.score + 150, state.runStartBestScore + 120);
  checkNewRecord(state, events);
  return events;
}

export function debugForceGameOver(state) {
  state.gameOver = true;
  state.gameOverReason = 'debug';
  return [{
    type: 'game-over',
    reason: 'debug',
    score: state.score,
    bestScore: state.bestScore,
    isNewRecord: state.score > state.runStartBestScore && state.score > 0
  }];
}

export function debugSimulateCombo(state) {
  // Triggers a guaranteed synthetic 3-wave cascade visual test on current board by crafting a cascading column/row
  const events = [];
  const { rows, cols, basePointsPerItem } = state.config;
  const occupied = [];
  for (let i = 0; i < state.board.length; i++) if (state.board[i] !== '.') occupied.push(i);
  if (occupied.length < 9) {
    events.push(...debugForceFlashSale(state));
  }
  for (let wave = 1; wave <= 3; wave++) {
    const avail = [];
    for (let i = 0; i < state.board.length; i++) if (state.board[i] !== '.') avail.push(i);
    if (avail.length < 3) break;
    const cells = avail.slice(0, Math.min(4, avail.length));
    const matchedItems = cells.map(idx => ({ idx, item: state.board[idx] }));
    for (const idx of cells) state.board[idx] = '.';
    const mult = waveMultiplier(wave);
    const points = Math.round(cells.length * basePointsPerItem * mult);
    state.score += points;
    state.totalMatchedItems += cells.length;
    events.push({
      type: 'match',
      source: 'player',
      wave,
      multiplier: mult,
      label: comboLabel(wave),
      cells,
      matchedItems,
      hasSquare: wave === 2,
      points,
      scoreAfter: state.score,
      boardAfter: state.board.slice()
    });
    checkNewRecord(state, events);
    const grav = applyGravity(state.board, rows, cols);
    state.board = grav.board;
    events.push({ type: 'gravity', source: 'player', wave, moves: grav.moves, boardAfter: state.board.slice() });
  }
  if (3 > state.maxCombo) state.maxCombo = 3;
  state.totalCombos++;
  return events;
}
