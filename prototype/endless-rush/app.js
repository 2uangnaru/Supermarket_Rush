// Supermarket Rush — Endless Rush (Challenge) Playable Prototype Controller
import {
  ITEM_META,
  DEFAULT_CONFIG,
  createEndlessGame,
  performSwap,
  findValidMoves,
  countOccupied,
  waveMultiplier,
  debugForceWarning,
  debugForceRivalGrab,
  debugForceFlashSale,
  debugStampSoldOut,
  debugForceNewRecord,
  debugForceGameOver,
  debugSimulateCombo
} from './engine.mjs';
import { simulateConfig } from './sim.mjs';
import { EndlessAudio } from './audio.js';

const VISUAL_BASE = '../../unity/Assets/Resources/Visuals/';
const STORAGE_KEYS = {
  best: 'rush.endless.bestScore.v1',
  runs: 'rush.endless.runsCount.v1',
  tutSeen: 'rush.endless.tutSeen.v1',
  settings: 'rush.endless.settings.v1'
};

const audio = new EndlessAudio();

// Persistent user preferences & career stats
function loadNumber(key, fallback = 0) {
  try {
    const v = Number(localStorage.getItem(key));
    return Number.isFinite(v) && v >= 0 ? Math.round(v) : fallback;
  } catch (_) {
    return fallback;
  }
}
function saveValue(key, val) {
  try { localStorage.setItem(key, String(val)); } catch (_) {}
}
function loadSettings() {
  try {
    const raw = localStorage.getItem(STORAGE_KEYS.settings);
    if (raw) {
      const parsed = JSON.parse(raw);
      return {
        sound: parsed.sound !== false,
        haptics: parsed.haptics !== false,
        reducedMotion: Boolean(parsed.reducedMotion)
      };
    }
  } catch (_) {}
  return { sound: true, haptics: true, reducedMotion: false };
}

const settings = loadSettings();
let savedBestScore = loadNumber(STORAGE_KEYS.best, 0);
let savedRunsCount = loadNumber(STORAGE_KEYS.runs, 0);
let tutSeen = (() => {
  try { return localStorage.getItem(STORAGE_KEYS.tutSeen) === '1'; } catch (_) { return false; }
})();

// Runtime state
let activeConfig = { ...DEFAULT_CONFIG };
let game = null;
let renderedBoard = [];
let displayedScore = 0;
let scoreAnimFrame = null;
let selectedCell = -1;
let isAnimating = false;
let currentScreen = 'lobby';
let pendingStartAfterTut = false;
let toastTimer = null;
let comboTimer = null;
let idleHintTimer = null;

// Drag / swipe pointer state
let dragState = null;

// DOM refs
const $ = id => document.getElementById(id);
const dom = {
  appRoot: $('appRoot'),
  phoneStage: $('phoneStage'),
  lobbyScreen: $('lobbyScreen'),
  gameScreen: $('gameScreen'),
  tutModal: $('tutModal'),
  settingsModal: $('settingsModal'),
  gameOverModal: $('gameOverModal'),
  debugDrawer: $('debugDrawer'),

  // Lobby
  lobbyBestScore: $('lobbyBestScore'),
  lobbyRunsMeta: $('lobbyRunsMeta'),
  btnStartEndless: $('btnStartEndless'),
  btnShowTut: $('btnShowTut'),
  btnResetBest: $('btnResetBest'),
  btnLobbyDebug: $('btnLobbyDebug'),
  btnLobbySettings: $('btnLobbySettings'),
  tabShop: $('tabShop'),
  tabPlay: $('tabPlay'),
  tabChallenge: $('tabChallenge'),
  navToast: $('navToast'),

  // Gameplay HUD
  btnBackToLobby: $('btnBackToLobby'),
  btnGameDebug: $('btnGameDebug'),
  btnGameSettings: $('btnGameSettings'),
  registerHud: $('registerHud'),
  newRecordChip: $('newRecordChip'),
  scoreTarget: $('scoreTarget'),
  hudMoveCount: $('hudMoveCount'),
  hudScore: $('hudScore'),
  hudBestPct: $('hudBestPct'),
  hudBest: $('hudBest'),
  recordFill: $('recordFill'),
  saleHud: $('saleHud'),
  saleTarget: $('saleTarget'),
  saleTagImg: $('saleTagImg'),
  saleEnergyText: $('saleEnergyText'),
  saleBarFill: $('saleBarFill'),
  saleSegments: $('saleSegments'),
  comboCallout: $('comboCallout'),
  boardTray: $('boardTray'),
  boardGrid: $('boardGrid'),
  fxLayer: $('fxLayer'),
  saleSweepBanner: $('saleSweepBanner'),
  footerStock: $('footerStock'),
  footerSales: $('footerSales'),
  footerMovesAvail: $('footerMovesAvail'),

  // Modals
  btnTutGotIt: $('btnTutGotIt'),
  togSound: $('togSound'),
  togHaptics: $('togHaptics'),
  togMotion: $('togMotion'),
  btnSettingsTut: $('btnSettingsTut'),
  btnSettingsResume: $('btnSettingsResume'),
  btnSettingsRetry: $('btnSettingsRetry'),
  btnSettingsLobby: $('btnSettingsLobby'),
  goTitle: $('goTitle'),
  goSubLabel: $('goSubLabel'),
  goFinalScore: $('goFinalScore'),
  goBestLine: $('goBestLine'),
  goMoves: $('goMoves'),
  goCombo: $('goCombo'),
  goSales: $('goSales'),
  goRival: $('goRival'),
  btnGoRetry: $('btnGoRetry'),
  btnGoLobby: $('btnGoLobby'),

  // Debug
  btnCloseDebug: $('btnCloseDebug'),
  preBaseline: $('preBaseline'),
  preTuned3All: $('preTuned3All'),
  pre5Items: $('pre5Items'),
  pre8x8: $('pre8x8'),
  cfgSize: $('cfgSize'),
  valSize: $('valSize'),
  cfgItems: $('cfgItems'),
  valItems: $('valItems'),
  cfgSaleEnergy: $('cfgSaleEnergy'),
  valSaleEnergy: $('valSaleEnergy'),
  cfgSaleRefill: $('cfgSaleRefill'),
  valSaleRefill: $('valSaleRefill'),
  cfgSaleAll: $('cfgSaleAll'),
  cfgRivalCells: $('cfgRivalCells'),
  valRivalCells: $('valRivalCells'),
  cfgRivalInt: $('cfgRivalInt'),
  valRivalInt: $('valRivalInt'),
  cfgRefBest: $('cfgRefBest'),
  btnApplyConfig: $('btnApplyConfig'),
  qaCombo: $('qaCombo'),
  qaWarn2: $('qaWarn2'),
  qaWarn1: $('qaWarn1'),
  qaGrab: $('qaGrab'),
  qaSoldOut: $('qaSoldOut'),
  qaFlashSale: $('qaFlashSale'),
  qaNewRecord: $('qaNewRecord'),
  qaGameOver: $('qaGameOver'),
  dbgLiveState: $('dbgLiveState'),
  btnRunSim: $('btnRunSim'),
  dbgSimOut: $('dbgSimOut')
};

function fmt(n) {
  return Math.round(n || 0).toLocaleString('en-US');
}

function wait(ms) {
  const scaled = settings.reducedMotion ? Math.min(ms, 28) : ms;
  return new Promise(resolve => setTimeout(resolve, scaled));
}

function itemSpriteUrl(code) {
  const meta = ITEM_META[code];
  return meta ? `${VISUAL_BASE}${meta.id}.png` : '';
}

function showNavToast(msg) {
  dom.navToast.textContent = msg;
  dom.navToast.classList.add('show');
  if (toastTimer) clearTimeout(toastTimer);
  toastTimer = setTimeout(() => dom.navToast.classList.remove('show'), 2000);
}

// ==================== SETTINGS ====================
function applySettingsUI() {
  audio.soundEnabled = settings.sound;
  audio.hapticsEnabled = settings.haptics;
  dom.appRoot.classList.toggle('reduced-motion', settings.reducedMotion);

  const syncToggle = (el, on) => {
    el.textContent = on ? 'ON' : 'OFF';
    el.classList.toggle('on', on);
    el.classList.toggle('off', !on);
  };
  syncToggle(dom.togSound, settings.sound);
  syncToggle(dom.togHaptics, settings.haptics);
  syncToggle(dom.togMotion, settings.reducedMotion);
  saveValue(STORAGE_KEYS.settings, JSON.stringify(settings));
}

// ==================== SCREEN NAVIGATION ====================
function refreshLobby() {
  dom.lobbyBestScore.textContent = fmt(savedBestScore);
  const runsLabel = savedRunsCount === 0
    ? 'No runs yet'
    : `${savedRunsCount} ${savedRunsCount === 1 ? 'run' : 'runs'} played`;
  dom.lobbyRunsMeta.textContent = `${runsLabel} • ${activeConfig.rows}×${activeConfig.cols} Board • ${activeConfig.itemTypes} Items`;
}

function showScreen(name) {
  currentScreen = name;
  dom.lobbyScreen.classList.toggle('hidden', name !== 'lobby');
  dom.gameScreen.classList.toggle('hidden', name !== 'game');
  dom.btnSettingsRetry.style.display = name === 'game' ? '' : 'none';
  dom.btnSettingsLobby.style.display = name === 'game' ? '' : 'none';
  if (name === 'lobby') {
    clearIdleHint();
    refreshLobby();
  }
}

function openModal(el) { el.classList.remove('hidden'); }
function closeModal(el) { el.classList.add('hidden'); }

// ==================== GAME LIFECYCLE ====================
function startNewRun(customSeed) {
  audio.unlock();
  closeModal(dom.gameOverModal);
  closeModal(dom.settingsModal);
  clearIdleHint();
  isAnimating = false;
  selectedCell = -1;
  dom.fxLayer.querySelectorAll('.trail-orb, .float-pts, .rival-hand-actor, .miss-puff').forEach(n => n.remove());

  const refBestInput = Number(dom.cfgRefBest.value);
  const startBest = Number.isFinite(refBestInput) && refBestInput > 0 ? Math.round(refBestInput) : savedBestScore;
  const seed = customSeed != null ? customSeed : ((Date.now() ^ (Math.random() * 0xffffffff)) >>> 0);

  game = createEndlessGame({ ...activeConfig, initialBestScore: startBest }, seed);
  renderedBoard = game.board.slice();
  displayedScore = 0;

  dom.newRecordChip.classList.remove('show');
  dom.recordFill.classList.remove('beaten');
  dom.comboCallout.className = 'combo-callout';
  dom.comboCallout.textContent = '';

  buildBoardGrid();
  buildSaleSegments();
  renderBoardSnapshot(renderedBoard, { animateSoldOut: false });
  updateHudImmediate();
  updateDebugLiveState();
  showScreen('game');
  scheduleIdleHint();
}

function persistBestIfNeeded() {
  if (!game) return;
  if (game.score > savedBestScore) {
    savedBestScore = game.score;
    saveValue(STORAGE_KEYS.best, savedBestScore);
  }
}

// ==================== BOARD RENDERING ====================
function buildBoardGrid() {
  const { rows, cols } = game.config;
  dom.boardGrid.style.gridTemplateColumns = `repeat(${cols}, 1fr)`;
  dom.boardGrid.style.gridTemplateRows = `repeat(${rows}, 1fr)`;
  dom.boardGrid.innerHTML = '';

  for (let i = 0; i < rows * cols; i++) {
    const cell = document.createElement('div');
    cell.className = 'cell';
    cell.dataset.idx = String(i);
    dom.boardGrid.appendChild(cell);
  }
}

function buildSaleSegments() {
  const n = game.config.saleEnergyThreshold;
  dom.saleSegments.innerHTML = '';
  for (let i = 0; i < n; i++) {
    const seg = document.createElement('div');
    seg.className = 'sale-seg';
    dom.saleSegments.appendChild(seg);
  }
}

function getCellEl(idx) {
  return dom.boardGrid.children[idx] || null;
}

function renderBoardSnapshot(board, {
  animateSoldOut = false,
  prevBoard = null,
  dropIndices = null,
  gravityMoves = null,
  warning = game ? game.rivalWarning : null
} = {}) {
  const warnMap = new Map();
  if (warning && warning.cells) {
    for (const c of warning.cells) warnMap.set(c, warning.movesLeft);
  }
  const dropSet = dropIndices ? new Set(dropIndices) : null;
  const gravFromRow = new Map();
  if (gravityMoves && game) {
    const cols = game.config.cols;
    for (const mv of gravityMoves) {
      const dr = Math.floor(mv.to / cols) - Math.floor(mv.from / cols);
      if (dr > 0) gravFromRow.set(mv.to, dr);
    }
  }

  for (let i = 0; i < board.length; i++) {
    const cell = getCellEl(i);
    if (!cell) continue;
    const item = board[i];
    const wasEmpty = prevBoard ? prevBoard[i] === '.' : false;
    const isEmpty = item === '.';

    cell.classList.toggle('empty', isEmpty);
    cell.classList.toggle('selected', i === selectedCell && !isEmpty);

    // Warning border classes
    const wLeft = warnMap.get(i);
    cell.classList.toggle('warn-2', wLeft === 2);
    cell.classList.toggle('warn-1', wLeft === 1);

    cell.innerHTML = '';

    if (isEmpty) {
      const stamp = document.createElement('img');
      stamp.className = 'sold-out-stamp' + (animateSoldOut && !wasEmpty ? ' slam' : '');
      stamp.src = VISUAL_BASE + 'BOARD_SOLD_OUT_01.png';
      stamp.alt = 'SOLD OUT';
      cell.appendChild(stamp);
    } else {
      const img = document.createElement('img');
      img.className = 'item-img';
      img.src = itemSpriteUrl(item);
      img.alt = ITEM_META[item] ? ITEM_META[item].name : item;

      if (dropSet && dropSet.has(i)) {
        img.classList.add('drop-in');
        const col = i % game.config.cols;
        const row = Math.floor(i / game.config.cols);
        img.style.animationDelay = `${(col * 28 + (game.config.rows - row) * 14)}ms`;
      } else if (gravFromRow.has(i) && !settings.reducedMotion) {
        const deltaRows = gravFromRow.get(i);
        img.style.transition = 'none';
        img.style.transform = `translateY(${-deltaRows * 104}%)`;
        requestAnimationFrame(() => {
          requestAnimationFrame(() => {
            img.style.transition = 'transform 0.21s cubic-bezier(0.22, 1.15, 0.36, 1)';
            img.style.transform = 'translateY(0)';
          });
        });
      }
      cell.appendChild(img);
    }

    if (wLeft === 2 || wLeft === 1) {
      const badge = document.createElement('div');
      badge.className = `warn-badge ${wLeft === 1 ? 'w1' : 'w2'}`;
      badge.textContent = String(wLeft);
      cell.appendChild(badge);
    }
  }
  renderedBoard = board.slice();
}

function updateWarningVisualsOnly(warning) {
  if (!game) return;
  const warnMap = new Map();
  if (warning && warning.cells) {
    for (const c of warning.cells) warnMap.set(c, warning.movesLeft);
  }
  for (let i = 0; i < renderedBoard.length; i++) {
    const cell = getCellEl(i);
    if (!cell) continue;
    const wLeft = warnMap.get(i);
    cell.classList.toggle('warn-2', wLeft === 2);
    cell.classList.toggle('warn-1', wLeft === 1);
    const oldBadge = cell.querySelector('.warn-badge');
    if (oldBadge) oldBadge.remove();
    if (wLeft === 2 || wLeft === 1) {
      const badge = document.createElement('div');
      badge.className = `warn-badge ${wLeft === 1 ? 'w1' : 'w2'}`;
      badge.textContent = String(wLeft);
      cell.appendChild(badge);
    }
  }
}

// ==================== HUD UPDATES ====================
function animateScoreTo(target) {
  if (scoreAnimFrame) cancelAnimationFrame(scoreAnimFrame);
  const start = displayedScore;
  const diff = target - start;
  if (diff === 0 || settings.reducedMotion) {
    displayedScore = target;
    dom.hudScore.textContent = fmt(displayedScore);
    return;
  }
  const duration = Math.min(340, Math.max(140, Math.abs(diff) * 0.8));
  const t0 = performance.now();
  function tick(now) {
    const p = Math.min(1, (now - t0) / duration);
    const eased = 1 - Math.pow(1 - p, 3);
    displayedScore = Math.round(start + diff * eased);
    dom.hudScore.textContent = fmt(displayedScore);
    if (p < 1) {
      scoreAnimFrame = requestAnimationFrame(tick);
    } else {
      displayedScore = target;
      dom.hudScore.textContent = fmt(target);
      scoreAnimFrame = null;
    }
  }
  scoreAnimFrame = requestAnimationFrame(tick);
}

function updateScoreAndBestHud(scoreVal, bestVal, startBestVal) {
  animateScoreTo(scoreVal);
  dom.hudScore.classList.remove('pop');
  void dom.hudScore.offsetWidth;
  dom.hudScore.classList.add('pop');
  setTimeout(() => dom.hudScore.classList.remove('pop'), 150);

  const shownBest = Math.max(bestVal, scoreVal);
  dom.hudBest.textContent = fmt(shownBest);

  if (startBestVal > 0) {
    const pct = Math.min(100, Math.round((scoreVal / startBestVal) * 100));
    dom.hudBestPct.textContent = scoreVal > startBestVal ? 'NEW!' : `${pct}%`;
    dom.recordFill.style.width = `${pct}%`;
    dom.recordFill.classList.toggle('beaten', scoreVal > startBestVal);
  } else {
    const refPct = Math.min(100, Math.round((scoreVal / 1500) * 100));
    dom.hudBestPct.textContent = scoreVal > 0 ? '1ST RUN' : '0%';
    dom.recordFill.style.width = `${refPct}%`;
    dom.recordFill.classList.remove('beaten');
  }
}

function updateSaleHud(energy, threshold, pulse = false) {
  const clamped = Math.max(0, Math.min(threshold, energy));
  const pct = (clamped / threshold) * 100;
  dom.saleBarFill.style.width = `${pct}%`;
  dom.saleEnergyText.textContent = `${clamped} / ${threshold}`;
  const charged = clamped >= threshold;
  dom.saleHud.classList.toggle('charged', charged);
  dom.saleTagImg.src = VISUAL_BASE + (charged ? 'FLASH_SALE_BODY_GOLD.png' : 'FLASH_SALE_BODY_GRAY.png');
  if (pulse) {
    dom.saleHud.classList.remove('pulse');
    void dom.saleHud.offsetWidth;
    dom.saleHud.classList.add('pulse');
  }
}

function updateFooterHud() {
  if (!game) return;
  const total = game.config.rows * game.config.cols;
  const occ = countOccupied(game.board);
  const avail = findValidMoves(game.board, game.config.rows, game.config.cols).length;
  dom.hudMoveCount.textContent = `MOVE ${game.moves}`;
  dom.footerStock.textContent = `ITEMS: ${occ} / ${total}`;
  dom.footerSales.textContent = `FLASH SALES: ${game.salesTriggered}`;
  dom.footerMovesAvail.textContent = `MOVES: ${avail}`;
}

function updateHudImmediate() {
  if (!game) return;
  displayedScore = game.score;
  dom.hudScore.textContent = fmt(game.score);
  updateScoreAndBestHud(game.score, game.bestScore, game.runStartBestScore);
  updateSaleHud(game.saleEnergy, game.config.saleEnergyThreshold, false);
  updateFooterHud();
}

// ==================== VFX HELPERS ====================
function getRelativeCenter(el) {
  const stageRect = dom.phoneStage.getBoundingClientRect();
  const r = el.getBoundingClientRect();
  return {
    x: r.left - stageRect.left + r.width / 2,
    y: r.top - stageRect.top + r.height / 2,
    w: r.width,
    h: r.height
  };
}

function spawnCollectOrb(fromIdx, targetEl, color, delayMs = 0) {
  if (settings.reducedMotion) return;
  const cell = getCellEl(fromIdx);
  if (!cell || !targetEl) return;
  const start = getRelativeCenter(cell);
  const end = getRelativeCenter(targetEl);

  const orb = document.createElement('div');
  orb.className = 'trail-orb';
  orb.style.background = `radial-gradient(circle at 35% 35%, #fff, ${color} 60%, #ff9d14 100%)`;
  orb.style.color = color;
  orb.style.left = `${start.x - 9}px`;
  orb.style.top = `${start.y - 9}px`;
  dom.fxLayer.appendChild(orb);

  // Midpoint curved arc
  const ctrlX = (start.x + end.x) / 2 + (Math.random() - 0.5) * 90;
  const ctrlY = Math.min(start.y, end.y) - 40 - Math.random() * 45;
  const duration = 380;

  setTimeout(() => {
    const t0 = performance.now();
    function frame(now) {
      const p = Math.min(1, (now - t0) / duration);
      const u = 1 - p;
      const x = u * u * start.x + 2 * u * p * ctrlX + p * p * end.x;
      const y = u * u * start.y + 2 * u * p * ctrlY + p * p * end.y;
      const sc = 1.05 - p * 0.45;
      orb.style.left = `${x - 9}px`;
      orb.style.top = `${y - 9}px`;
      orb.style.transform = `scale(${sc})`;
      orb.style.opacity = String(p > 0.85 ? (1 - p) / 0.15 : 1);
      if (p < 1) {
        requestAnimationFrame(frame);
      } else {
        orb.remove();
      }
    }
    requestAnimationFrame(frame);
  }, delayMs);
}

function spawnFloatText(cells, text, cssClass = 'float-pts') {
  if (!cells.length) return;
  let sumX = 0, sumY = 0, count = 0;
  for (const idx of cells) {
    const el = getCellEl(idx);
    if (!el) continue;
    const c = getRelativeCenter(el);
    sumX += c.x;
    sumY += c.y;
    count++;
  }
  if (!count) return;
  const el = document.createElement('div');
  el.className = cssClass;
  el.textContent = text;
  el.style.left = `${sumX / count}px`;
  el.style.top = `${sumY / count}px`;
  dom.fxLayer.appendChild(el);
  setTimeout(() => el.remove(), 760);
}

function showComboCallout(text, isHigh = false) {
  dom.comboCallout.textContent = text;
  dom.comboCallout.className = 'combo-callout' + (isHigh ? ' tier-high' : '');
  void dom.comboCallout.offsetWidth;
  dom.comboCallout.classList.add('show');
  if (comboTimer) clearTimeout(comboTimer);
  comboTimer = setTimeout(() => {
    dom.comboCallout.classList.remove('show');
  }, 900);
}

function shakeBoard() {
  if (settings.reducedMotion) return;
  dom.boardTray.classList.remove('shake');
  void dom.boardTray.offsetWidth;
  dom.boardTray.classList.add('shake');
  setTimeout(() => dom.boardTray.classList.remove('shake'), 260);
}

function spawnRecordConfetti() {
  if (settings.reducedMotion) return;
  const stageW = dom.phoneStage.clientWidth || 390;
  const colors = ['#ffe16b', '#ff5e7e', '#5eead4', '#a855f7', '#4ade80'];
  for (let i = 0; i < 24; i++) {
    const dot = document.createElement('div');
    dot.className = 'trail-orb';
    const sz = 7 + Math.random() * 7;
    dot.style.width = `${sz}px`;
    dot.style.height = `${sz}px`;
    dot.style.borderRadius = i % 2 === 0 ? '3px' : '50%';
    dot.style.background = colors[i % colors.length];
    dot.style.color = colors[i % colors.length];
    const startX = stageW * 0.5 + (Math.random() - 0.5) * 80;
    const startY = 120;
    const vx = (Math.random() - 0.5) * 280;
    const vy = -120 - Math.random() * 140;
    dot.style.left = `${startX}px`;
    dot.style.top = `${startY}px`;
    dom.fxLayer.appendChild(dot);

    const t0 = performance.now();
    const dur = 850 + Math.random() * 350;
    function step(now) {
      const p = Math.min(1, (now - t0) / dur);
      const sec = p * (dur / 1000);
      const x = startX + vx * sec;
      const y = startY + vy * sec + 420 * sec * sec;
      dot.style.left = `${x}px`;
      dot.style.top = `${y}px`;
      dot.style.transform = `rotate(${p * 360}deg)`;
      dot.style.opacity = String(1 - p);
      if (p < 1) requestAnimationFrame(step);
      else dot.remove();
    }
    requestAnimationFrame(step);
  }
}

// Sequential Rival Hand swoop using real HAND_02.png
async function animateRivalGrabSequence(ev) {
  const stageW = dom.phoneStage.clientWidth || 390;
  const cols = game.config.cols;

  // Show SAVED! puffs on any cells player already cleared
  if (ev.missed && ev.missed.length) {
    audio.play('rivalMiss', { volume: 0.72 });
    for (const mIdx of ev.missed) {
      spawnFloatText([mIdx], 'SAVED!', 'miss-puff');
    }
  }

  if (!ev.stolen || ev.stolen.length === 0) {
    updateWarningVisualsOnly(null);
    await wait(240);
    return;
  }

  const workBoard = renderedBoard.slice();
  for (let i = 0; i < ev.stolen.length; i++) {
    const target = ev.stolen[i];
    const cellEl = getCellEl(target.idx);
    if (!cellEl) continue;

    const pt = getRelativeCenter(cellEl);
    const col = target.idx % cols;
    const fromLeft = col < cols / 2;

    if (!settings.reducedMotion) {
      const actor = document.createElement('div');
      actor.className = 'rival-hand-actor';

      const handImg = document.createElement('img');
      handImg.className = 'hand-sprite';
      handImg.src = VISUAL_BASE + 'HAND_02.png';
      handImg.alt = 'Rival Hand';
      actor.appendChild(handImg);

      // HAND_02 reaches left; anchor fingers over cell center
      const gripOffsetX = fromLeft ? -74 : -24;
      const targetX = pt.x + gripOffsetX;
      const targetY = pt.y - 54;
      const startX = fromLeft ? -135 : stageW + 30;
      const startY = targetY + 14;
      const scaleFlip = fromLeft ? -1 : 1;

      actor.style.left = `${startX}px`;
      actor.style.top = `${startY}px`;
      actor.style.transform = `scaleX(${scaleFlip}) rotate(-10deg)`;
      actor.style.transition = 'left 0.14s cubic-bezier(0.22, 1, 0.36, 1), top 0.14s ease, transform 0.14s ease';
      dom.fxLayer.appendChild(actor);

      // Swoop in to grab
      await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
      actor.style.left = `${targetX}px`;
      actor.style.top = `${targetY}px`;
      actor.style.transform = `scaleX(${scaleFlip}) rotate(6deg) scale(1.06)`;
      await wait(145);

      // Snatch item onto hand + hide item on board
      audio.play('rivalGrab', { rate: 0.96 + i * 0.08, volume: 0.8 });
      audio.vibrate(22);

      const cargo = document.createElement('img');
      cargo.className = 'stolen-cargo';
      cargo.src = itemSpriteUrl(target.item);
      actor.appendChild(cargo);

      workBoard[target.idx] = '.';
      const itemNode = cellEl.querySelector('.item-img');
      if (itemNode) itemNode.style.opacity = '0';
      cellEl.classList.remove('warn-1', 'warn-2');
      const badge = cellEl.querySelector('.warn-badge');
      if (badge) badge.remove();

      // Pull out swiftly
      actor.style.transition = 'left 0.16s cubic-bezier(0.55, 0, 0.85, 0.45), top 0.16s ease, transform 0.16s ease';
      actor.style.left = `${startX}px`;
      actor.style.top = `${startY - 12}px`;
      actor.style.transform = `scaleX(${scaleFlip}) rotate(-16deg) scale(0.95)`;
      await wait(165);
      actor.remove();
    } else {
      audio.play('rivalGrab', { volume: 0.7 });
      workBoard[target.idx] = '.';
    }
  }

  renderBoardSnapshot(ev.boardAfter, { animateSoldOut: false, prevBoard: renderedBoard, warning: null });
}

// ==================== EVENT SEQUENCER ====================
async function playEvents(events) {
  isAnimating = true;
  clearIdleHint();
  selectedCell = -1;

  try {
    for (const ev of events) {
      if (ev.type === 'invalid-swap') {
        audio.play('invalid', { volume: 0.7 });
        audio.vibrate([15, 25, 15]);
        [ev.a, ev.b].forEach(idx => {
          const img = getCellEl(idx) && getCellEl(idx).querySelector('.item-img');
          if (img) {
            img.classList.remove('invalid-shake');
            void img.offsetWidth;
            img.classList.add('invalid-shake');
          }
        });
        await wait(220);
      } else if (ev.type === 'swap') {
        audio.play('swap', { volume: 0.72 });
        renderBoardSnapshot(ev.boardAfter, { animateSoldOut: false, warning: game.rivalWarning });
        await wait(115);
      } else if (ev.type === 'match') {
        const pitch = 1 + Math.min(5, ev.wave - 1) * 0.095;
        if (ev.source === 'rival') {
          audio.play('match', { rate: 0.85, volume: 0.45 });
        } else {
          audio.play(ev.hasSquare ? 'square' : 'match', { rate: pitch, volume: 0.78 });
          if (ev.wave >= 2) {
            audio.play('combo', { rate: 0.95 + (ev.wave - 2) * 0.12, volume: 0.75 });
            audio.vibrate(ev.wave >= 3 ? [25, 25, 35] : 22);
          } else {
            audio.vibrate(12);
          }
        }

        // Pop matched cells & launch collect orbs to Score HUD
        for (let k = 0; k < ev.matchedItems.length; k++) {
          const { idx, item } = ev.matchedItems[k];
          const cell = getCellEl(idx);
          const img = cell ? cell.querySelector('.item-img') : null;
          if (img) img.classList.add('pop-out');
          if (ev.points > 0) {
            const col = ITEM_META[item] ? ITEM_META[item].color : '#ffe16b';
            spawnCollectOrb(idx, dom.scoreTarget, col, k * 24);
          }
        }

        if (ev.points > 0) {
          const multTag = ev.multiplier > 1 ? ` ×${ev.multiplier}` : '';
          spawnFloatText(ev.cells, `+${fmt(ev.points)}${multTag}`, 'float-pts');
          updateScoreAndBestHud(ev.scoreAfter, Math.max(game.bestScore, ev.scoreAfter), game.runStartBestScore);
          if (ev.wave >= 2 && ev.label) {
            showComboCallout(`${ev.label} ×${ev.multiplier}`, ev.wave >= 3);
            if (ev.wave >= 3) shakeBoard();
          }
        }

        await wait(210);
        renderBoardSnapshot(ev.boardAfter, { animateSoldOut: false, prevBoard: renderedBoard });
        await wait(40);
      } else if (ev.type === 'gravity') {
        const prev = renderedBoard.slice();
        let newlyEmpty = 0;
        for (let i = 0; i < ev.boardAfter.length; i++) {
          if (prev[i] !== '.' && ev.boardAfter[i] === '.') newlyEmpty++;
        }
        renderBoardSnapshot(ev.boardAfter, {
          animateSoldOut: newlyEmpty > 0,
          prevBoard: prev,
          gravityMoves: ev.moves
        });
        if (newlyEmpty > 0) {
          audio.play('soldOut', { rate: 0.98, volume: 0.42 });
        }
        await wait(ev.moves && ev.moves.length ? 225 : 150);
      } else if (ev.type === 'sale-charge') {
        if (ev.originCells && ev.originCells.length) {
          ev.originCells.forEach((idx, k) => spawnCollectOrb(idx, dom.saleTarget, '#ffd84a', k * 35));
        }
        await wait(160);
        updateSaleHud(ev.to, ev.threshold, true);
        await wait(110);
      } else if (ev.type === 'rival-warn-update') {
        updateWarningVisualsOnly({ cells: ev.cells, movesLeft: ev.movesLeft });
        await wait(90);
      } else if (ev.type === 'rival-grab' || ev.type === 'rival-miss') {
        await animateRivalGrabSequence(ev);
      } else if (ev.type === 'sale-trigger') {
        audio.play('flashSale', { volume: 0.85 });
        audio.vibrate([30, 30, 50]);
        shakeBoard();
        dom.saleSweepBanner.classList.remove('go');
        void dom.saleSweepBanner.offsetWidth;
        dom.saleSweepBanner.classList.add('go');
        showComboCallout(`⚡ FLASH SALE #${ev.waveNumber}!`, true);
        await wait(340);
        updateSaleHud(0, game.config.saleEnergyThreshold, false);
      } else if (ev.type === 'sale-refill') {
        const dropIds = ev.drops.map(d => d.idx);
        renderBoardSnapshot(ev.boardAfter, {
          animateSoldOut: false,
          prevBoard: renderedBoard,
          dropIndices: dropIds
        });
        await wait(360);
      } else if (ev.type === 'rival-announce') {
        updateWarningVisualsOnly({ cells: ev.cells, movesLeft: ev.movesLeft });
        await wait(120);
      } else if (ev.type === 'new-record') {
        audio.play('record', { volume: 0.88 });
        audio.vibrate([40, 40, 70]);
        dom.newRecordChip.classList.add('show');
        dom.recordFill.classList.add('beaten');
        showComboCallout('👑 NEW RECORD!', true);
        spawnRecordConfetti();
        persistBestIfNeeded();
        await wait(240);
      } else if (ev.type === 'game-over') {
        persistBestIfNeeded();
        savedRunsCount++;
        saveValue(STORAGE_KEYS.runs, savedRunsCount);
        audio.play(ev.isNewRecord ? 'record' : 'gameOver', { volume: 0.82 });
        await wait(360);
        openGameOverModal(ev);
      }
    }
  } finally {
    // Sync final state cleanly
    if (game) {
      persistBestIfNeeded();
      renderBoardSnapshot(game.board, { animateSoldOut: false, warning: game.rivalWarning });
      updateHudImmediate();
      updateDebugLiveState();
      if (!game.gameOver) scheduleIdleHint();
    }
    isAnimating = false;
  }
}

function openGameOverModal(ev) {
  if (window.innerWidth <= 820) {
    dom.debugDrawer.classList.add('hidden');
  }
  const isNew = Boolean(ev.isNewRecord);
  dom.goTitle.textContent = isNew ? '👑 NEW RECORD!' : 'OUT OF MOVES!';
  dom.goSubLabel.textContent = isNew ? 'BEST SCORE SMASHED' : 'FINAL SCORE';
  dom.goFinalScore.textContent = fmt(game.score);
  dom.goBestLine.textContent = `BEST SCORE: ${fmt(Math.max(savedBestScore, game.bestScore))}`;
  dom.goMoves.textContent = String(game.moves);
  dom.goCombo.textContent = `×${waveMultiplier(Math.max(1, game.maxCombo))}`;
  dom.goSales.textContent = String(game.salesTriggered);
  dom.goRival.textContent = `${game.itemsSavedFromRival} / ${game.itemsStolenTotal}`;
  openModal(dom.gameOverModal);
}

// ==================== IDLE HINT (SUBTLE UX POLISH) ====================
function clearIdleHint() {
  if (idleHintTimer) {
    clearTimeout(idleHintTimer);
    idleHintTimer = null;
  }
  dom.boardGrid.querySelectorAll('.cell.hint-glow').forEach(el => {
    el.classList.remove('hint-glow');
    el.style.outline = '';
  });
}

function scheduleIdleHint() {
  clearIdleHint();
  if (!game || game.gameOver || currentScreen !== 'game') return;
  idleHintTimer = setTimeout(() => {
    if (!game || game.gameOver || isAnimating || currentScreen !== 'game') return;
    const moves = findValidMoves(game.board, game.config.rows, game.config.cols);
    if (!moves.length) return;
    const hint = moves[0];
    [hint.a, hint.b].forEach(idx => {
      const cell = getCellEl(idx);
      if (cell) {
        cell.classList.add('hint-glow');
        cell.style.outline = '3px dashed rgba(255, 248, 170, 0.9)';
      }
    });
  }, 8500);
}

// ==================== POINTER INPUT (TAP + SWIPE 4-WAY) ====================
function getCellIndexFromEvent(e) {
  const target = e.target.closest('.cell');
  if (!target || !dom.boardGrid.contains(target)) return -1;
  return Number(target.dataset.idx);
}

function areAdjacent(a, b) {
  if (!game || a < 0 || b < 0) return false;
  const cols = game.config.cols;
  const dr = Math.abs(Math.floor(a / cols) - Math.floor(b / cols));
  const dc = Math.abs((a % cols) - (b % cols));
  return dr + dc === 1;
}

async function tryPlayerSwap(a, b) {
  if (!game || game.gameOver || isAnimating) return;
  audio.unlock();
  clearIdleHint();
  const res = performSwap(game, a, b);
  if (res.events && res.events.length) {
    await playEvents(res.events);
  }
}

dom.boardGrid.addEventListener('pointerdown', e => {
  if (!game || game.gameOver || isAnimating) return;
  audio.unlock();
  clearIdleHint();
  const idx = getCellIndexFromEvent(e);
  if (idx < 0 || game.board[idx] === '.') return;

  const cellEl = getCellEl(idx);
  const rect = cellEl.getBoundingClientRect();
  dragState = {
    idx,
    startX: e.clientX,
    startY: e.clientY,
    threshold: Math.max(14, rect.width * 0.28),
    swiped: false,
    pointerId: e.pointerId
  };
  try { dom.boardGrid.setPointerCapture(e.pointerId); } catch (_) {}
});

dom.boardGrid.addEventListener('pointermove', e => {
  if (!dragState || dragState.swiped || isAnimating || !game || game.gameOver) return;
  const dx = e.clientX - dragState.startX;
  const dy = e.clientY - dragState.startY;
  if (Math.hypot(dx, dy) < dragState.threshold) return;

  const { rows, cols } = game.config;
  const r = Math.floor(dragState.idx / cols);
  const c = dragState.idx % cols;
  let nr = r, nc = c;
  if (Math.abs(dx) >= Math.abs(dy)) nc += dx > 0 ? 1 : -1;
  else nr += dy > 0 ? 1 : -1;

  dragState.swiped = true;
  selectedCell = -1;
  if (nr >= 0 && nr < rows && nc >= 0 && nc < cols) {
    const targetIdx = nr * cols + nc;
    if (game.board[targetIdx] !== '.') {
      tryPlayerSwap(dragState.idx, targetIdx);
    }
  }
});

function handlePointerEnd(e) {
  if (!dragState) return;
  const st = dragState;
  dragState = null;
  try { dom.boardGrid.releasePointerCapture(st.pointerId); } catch (_) {}
  if (st.swiped || isAnimating || !game || game.gameOver) return;

  const idx = st.idx;
  if (selectedCell === -1) {
    selectedCell = idx;
    const cell = getCellEl(idx);
    if (cell) cell.classList.add('selected');
  } else if (selectedCell === idx) {
    const prev = getCellEl(selectedCell);
    if (prev) prev.classList.remove('selected');
    selectedCell = -1;
  } else if (areAdjacent(selectedCell, idx)) {
    const first = selectedCell;
    selectedCell = -1;
    tryPlayerSwap(first, idx);
  } else {
    const prev = getCellEl(selectedCell);
    if (prev) prev.classList.remove('selected');
    selectedCell = idx;
    const cell = getCellEl(idx);
    if (cell) cell.classList.add('selected');
  }
}

dom.boardGrid.addEventListener('pointerup', handlePointerEnd);
dom.boardGrid.addEventListener('pointercancel', () => { dragState = null; });

// ==================== DEBUG & BALANCE PANEL ====================
function syncDebugInputsFromConfig() {
  dom.cfgSize.value = String(activeConfig.rows);
  dom.valSize.textContent = `${activeConfig.rows}×${activeConfig.cols}`;
  dom.cfgItems.value = String(activeConfig.itemTypes);
  dom.valItems.textContent = String(activeConfig.itemTypes);
  dom.cfgSaleEnergy.value = String(activeConfig.saleEnergyThreshold);
  dom.valSaleEnergy.textContent = String(activeConfig.saleEnergyThreshold);
  dom.cfgSaleRefill.value = String(activeConfig.saleRefillCount);
  dom.valSaleRefill.textContent = activeConfig.saleRefillAll ? 'ALL' : String(activeConfig.saleRefillCount);
  dom.cfgSaleAll.checked = Boolean(activeConfig.saleRefillAll);
  dom.cfgRivalCells.value = String(activeConfig.rivalCellCount);
  dom.valRivalCells.textContent = String(activeConfig.rivalCellCount);
  dom.cfgRivalInt.value = String(activeConfig.rivalIntervalOverride || 0);
  dom.valRivalInt.textContent = activeConfig.rivalIntervalOverride >= 3 ? `${activeConfig.rivalIntervalOverride}m` : 'Auto';
  dom.cfgRefBest.value = String(savedBestScore);
}

function readDebugConfigFromInputs() {
  const sz = Number(dom.cfgSize.value);
  const rawInt = Number(dom.cfgRivalInt.value);
  return {
    ...DEFAULT_CONFIG,
    rows: sz,
    cols: sz,
    itemTypes: Number(dom.cfgItems.value),
    saleEnergyThreshold: Number(dom.cfgSaleEnergy.value),
    saleRefillCount: Number(dom.cfgSaleRefill.value),
    saleRefillAll: dom.cfgSaleAll.checked,
    rivalCellCount: Number(dom.cfgRivalCells.value),
    rivalIntervalOverride: rawInt >= 3 ? rawInt : 0
  };
}

function updateDebugLiveState() {
  if (!game) {
    dom.dbgLiveState.textContent = 'No active run. Press PLAY ENDLESS to start.';
    return;
  }
  const refBest = game.runStartBestScore > 0 ? game.runStartBestScore : 2500;
  const pct = Math.round((game.score / refBest) * 100);
  const occ = countOccupied(game.board);
  const total = game.config.rows * game.config.cols;
  const warnTxt = game.rivalWarning
    ? `ACTIVE (${game.rivalWarning.movesLeft} moves left, ${game.rivalWarning.cells.length} cells)`
    : `Next in ${game.movesUntilNextWarning} moves`;

  dom.dbgLiveState.textContent =
    `Seed: ${game.seed} | Moves: ${game.moves} | Stock: ${occ}/${total} (${Math.round(occ / total * 100)}%)\n` +
    `Score: ${game.score} | RunStartBest: ${game.runStartBestScore} (${pct}% of ref ${refBest})\n` +
    `Sale: ${game.saleEnergy}/${game.config.saleEnergyThreshold} (Waves: ${game.salesTriggered})\n` +
    `Rival: ${warnTxt}\n` +
    `Stats: MaxCombo=W${game.maxCombo} | Combos=${game.totalCombos} | Saved=${game.itemsSavedFromRival} | Stolen=${game.itemsStolenTotal}`;
}

function toggleDebugDrawer() {
  dom.debugDrawer.classList.toggle('hidden');
  if (!dom.debugDrawer.classList.contains('hidden')) updateDebugLiveState();
}

function ensureInGameForQA() {
  if (currentScreen !== 'game' || !game) {
    startNewRun();
  }
}

// ==================== WIRE ALL CONTROLS ====================
dom.btnStartEndless.addEventListener('click', () => {
  audio.unlock();
  if (!tutSeen) {
    pendingStartAfterTut = true;
    openModal(dom.tutModal);
  } else {
    startNewRun();
  }
});

dom.btnShowTut.addEventListener('click', () => {
  pendingStartAfterTut = false;
  openModal(dom.tutModal);
});

dom.btnTutGotIt.addEventListener('click', () => {
  tutSeen = true;
  saveValue(STORAGE_KEYS.tutSeen, '1');
  closeModal(dom.tutModal);
  if (pendingStartAfterTut) {
    pendingStartAfterTut = false;
    startNewRun();
  }
});

dom.btnResetBest.addEventListener('click', () => {
  savedBestScore = 0;
  savedRunsCount = 0;
  saveValue(STORAGE_KEYS.best, 0);
  saveValue(STORAGE_KEYS.runs, 0);
  dom.cfgRefBest.value = '0';
  refreshLobby();
  showNavToast('Best Score reset to 0');
});

dom.tabShop.addEventListener('click', () => showNavToast('Shop — Demo Prototype (Play Mode untouched)'));
dom.tabPlay.addEventListener('click', () => showNavToast('Play Mode — Untouched on main branch'));
dom.tabChallenge.addEventListener('click', () => showNavToast('Challenge: Endless Rush Prototype'));

dom.btnBackToLobby.addEventListener('click', () => {
  if (isAnimating) return;
  persistBestIfNeeded();
  showScreen('lobby');
});

dom.btnLobbySettings.addEventListener('click', () => openModal(dom.settingsModal));
dom.btnGameSettings.addEventListener('click', () => openModal(dom.settingsModal));
dom.btnLobbyDebug.addEventListener('click', toggleDebugDrawer);
dom.btnGameDebug.addEventListener('click', toggleDebugDrawer);
dom.btnCloseDebug.addEventListener('click', () => dom.debugDrawer.classList.add('hidden'));

// Settings modal buttons
dom.togSound.addEventListener('click', () => { settings.sound = !settings.sound; applySettingsUI(); });
dom.togHaptics.addEventListener('click', () => { settings.haptics = !settings.haptics; applySettingsUI(); });
dom.togMotion.addEventListener('click', () => { settings.reducedMotion = !settings.reducedMotion; applySettingsUI(); });
dom.btnSettingsTut.addEventListener('click', () => {
  closeModal(dom.settingsModal);
  pendingStartAfterTut = false;
  openModal(dom.tutModal);
});
dom.btnSettingsResume.addEventListener('click', () => closeModal(dom.settingsModal));
dom.btnSettingsRetry.addEventListener('click', () => startNewRun());
dom.btnSettingsLobby.addEventListener('click', () => {
  closeModal(dom.settingsModal);
  persistBestIfNeeded();
  showScreen('lobby');
});

// Game over buttons
dom.btnGoRetry.addEventListener('click', () => startNewRun());
dom.btnGoLobby.addEventListener('click', () => {
  closeModal(dom.gameOverModal);
  showScreen('lobby');
});

// Debug slider live labels
dom.cfgSize.addEventListener('input', () => { dom.valSize.textContent = `${dom.cfgSize.value}×${dom.cfgSize.value}`; });
dom.cfgItems.addEventListener('input', () => { dom.valItems.textContent = dom.cfgItems.value; });
dom.cfgSaleEnergy.addEventListener('input', () => { dom.valSaleEnergy.textContent = dom.cfgSaleEnergy.value; });
dom.cfgSaleRefill.addEventListener('input', () => {
  dom.valSaleRefill.textContent = dom.cfgSaleAll.checked ? 'ALL' : dom.cfgSaleRefill.value;
});
dom.cfgSaleAll.addEventListener('change', () => {
  dom.valSaleRefill.textContent = dom.cfgSaleAll.checked ? 'ALL' : dom.cfgSaleRefill.value;
});
dom.cfgRivalCells.addEventListener('input', () => { dom.valRivalCells.textContent = dom.cfgRivalCells.value; });
dom.cfgRivalInt.addEventListener('input', () => {
  const v = Number(dom.cfgRivalInt.value);
  dom.valRivalInt.textContent = v >= 3 ? `${v}m` : 'Auto';
});

function applyPreset(cfgPatch) {
  activeConfig = { ...DEFAULT_CONFIG, ...cfgPatch };
  syncDebugInputsFromConfig();
  startNewRun();
}

dom.preBaseline.addEventListener('click', () => applyPreset({}));
dom.preTuned3All.addEventListener('click', () => applyPreset({ saleEnergyThreshold: 4, saleRefillAll: true }));
dom.pre5Items.addEventListener('click', () => applyPreset({ saleEnergyThreshold: 3, saleRefillCount: 24, saleRefillAll: false }));
dom.pre8x8.addEventListener('click', () => applyPreset({ rows: 8, cols: 8, saleEnergyThreshold: 4, saleRefillCount: 28, saleRefillAll: false }));

dom.btnApplyConfig.addEventListener('click', () => {
  activeConfig = readDebugConfigFromInputs();
  startNewRun();
});

// Instant QA Triggers
dom.qaCombo.addEventListener('click', async () => {
  if (isAnimating) return;
  ensureInGameForQA();
  const evs = debugSimulateCombo(game);
  await playEvents(evs);
});
dom.qaWarn2.addEventListener('click', async () => {
  if (isAnimating) return;
  ensureInGameForQA();
  const evs = debugForceWarning(game, 2);
  await playEvents(evs);
});
dom.qaWarn1.addEventListener('click', async () => {
  if (isAnimating) return;
  ensureInGameForQA();
  const evs = debugForceWarning(game, 1);
  await playEvents(evs);
});
dom.qaGrab.addEventListener('click', async () => {
  if (isAnimating) return;
  ensureInGameForQA();
  const evs = debugForceRivalGrab(game);
  await playEvents(evs);
});
dom.qaSoldOut.addEventListener('click', async () => {
  if (isAnimating) return;
  ensureInGameForQA();
  const evs = debugStampSoldOut(game, 10);
  await playEvents(evs);
});
dom.qaFlashSale.addEventListener('click', async () => {
  if (isAnimating) return;
  ensureInGameForQA();
  const evs = debugForceFlashSale(game);
  await playEvents(evs);
});
dom.qaNewRecord.addEventListener('click', async () => {
  if (isAnimating) return;
  ensureInGameForQA();
  const evs = debugForceNewRecord(game);
  await playEvents(evs);
});
dom.qaGameOver.addEventListener('click', async () => {
  if (isAnimating) return;
  ensureInGameForQA();
  const evs = debugForceGameOver(game);
  await playEvents(evs);
});

// In-UI 60-seed benchmark runner
dom.btnRunSim.addEventListener('click', () => {
  const cfg = readDebugConfigFromInputs();
  dom.dbgSimOut.textContent = 'Running 60-seed sim (Balanced + Smart Combo bots)...';
  setTimeout(() => {
    const rb = simulateConfig(cfg, { seeds: 60, policy: 'balanced', secPerMove: 3.5 });
    const rs = simulateConfig(cfg, { seeds: 60, policy: 'smart', secPerMove: 3.5 });
    dom.dbgSimOut.textContent =
      `Config: ${cfg.rows}×${cfg.cols}, ${cfg.itemTypes} items, Sale ${cfg.saleEnergyThreshold}/${cfg.saleRefillAll ? 'ALL' : cfg.saleRefillCount}, AI ${cfg.rivalCellCount}\n` +
      `[Balanced Human-Proxy]\n` +
      `  Moves: avg ${rb.movesAvg} (med ${rb.movesMedian}, p90 ${rb.movesP90}) ~ ${rb.durationMinMedian}–${rb.durationMinAvg}m\n` +
      `  Score: avg ${fmt(rb.scoreAvg)} (med ${fmt(rb.scoreMedian)}, max ${fmt(rb.scoreMax)})\n` +
      `  Combos: ${rb.comboRatePct}% | Sales/run: ${rb.salesAvg} | EarlyDeath: ${rb.earlyDeathPct}% | BeatBest: ${rb.careerBeatBestPct}%\n` +
      `[Smart Combo-Chaser]\n` +
      `  Moves: avg ${rs.movesAvg} (med ${rs.movesMedian}) | Score: avg ${fmt(rs.scoreAvg)} | Combos: ${rs.comboRatePct}%`;
  }, 20);
});

// ==================== BOOT ====================
applySettingsUI();
syncDebugInputsFromConfig();
refreshLobby();
showScreen('lobby');
