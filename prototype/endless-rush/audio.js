// Real project SFX playback via WebAudio API with dynamic combo pitch scaling & haptics.
const AUDIO_BASE = '../../unity/Assets/Resources/Audio/';

const SFX_FILES = {
  swap: 'SFX_01.wav',
  invalid: 'SFX_02.wav',
  match: 'SFX_03.wav',
  square: 'SFX_04.wav',
  rivalGrab: 'SFX_05.wav',
  rivalMiss: 'SFX_06.wav',
  combo: 'SFX_07.wav',
  record: 'SFX_08.wav',
  gameOver: 'SFX_09.wav',
  soldOut: 'SFX_10.wav',
  flashSale: 'SFX_INTRO_SIGN.wav'
};

export class EndlessAudio {
  constructor() {
    this.ctx = null;
    this.buffers = new Map();
    this.loading = false;
    this.soundEnabled = true;
    this.hapticsEnabled = true;
  }

  unlock() {
    if (!this.ctx) {
      const AC = window.AudioContext || window.webkitAudioContext;
      if (AC) this.ctx = new AC();
    }
    if (this.ctx && this.ctx.state === 'suspended') {
      this.ctx.resume().catch(() => {});
    }
    if (!this.loading && this.ctx) {
      this.loading = true;
      this.preloadAll();
    }
  }

  async preloadAll() {
    const entries = Object.entries(SFX_FILES);
    await Promise.all(entries.map(async ([key, file]) => {
      try {
        const res = await fetch(AUDIO_BASE + file);
        if (!res.ok) return;
        const arr = await res.arrayBuffer();
        const buf = await this.ctx.decodeAudioData(arr);
        this.buffers.set(key, buf);
      } catch (_) {
        // Silent fallback if audio file unavailable
      }
    }));
  }

  play(key, { rate = 1.0, volume = 0.72 } = {}) {
    if (!this.soundEnabled) return;
    this.unlock();
    if (!this.ctx) return;
    const buf = this.buffers.get(key);
    if (!buf) return;
    try {
      const src = this.ctx.createBufferSource();
      src.buffer = buf;
      src.playbackRate.value = Math.max(0.6, Math.min(1.8, rate));
      const gain = this.ctx.createGain();
      gain.gain.value = volume;
      src.connect(gain);
      gain.connect(this.ctx.destination);
      src.start(0);
    } catch (_) {}
  }

  vibrate(pattern) {
    if (!this.hapticsEnabled) return;
    if (typeof navigator !== 'undefined' && typeof navigator.vibrate === 'function') {
      try { navigator.vibrate(pattern); } catch (_) {}
    }
  }
}
