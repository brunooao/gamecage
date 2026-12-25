/**
 * Web Audio procedural synth mirroring scripts/autoload/audio_manager.gd.
 * Zero external audio files required.
 */
export class SynthAudio {
  private ctx: AudioContext | null = null;
  private laserOsc: OscillatorNode | null = null;
  private laserGain: GainNode | null = null;
  private muted = false;
  private noiseBuffer: AudioBuffer | null = null;

  public unlock() {
    if (!this.ctx) {
      const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (!AudioCtx) return;
      this.ctx = new AudioCtx();
      this.createNoiseBuffer();
    }
    if (this.ctx.state === 'suspended') {
      void this.ctx.resume();
    }
  }

  public setMuted(m: boolean) {
    this.muted = m;
    if (m) this.setLaserActive(false);
  }

  public isMuted() {
    return this.muted;
  }

  private createNoiseBuffer() {
    if (!this.ctx) return;
    const len = this.ctx.sampleRate * 0.5;
    const buf = this.ctx.createBuffer(1, len, this.ctx.sampleRate);
    const data = buf.getChannelData(0);
    for (let i = 0; i < len; i++) {
      data[i] = Math.random() * 2 - 1;
    }
    this.noiseBuffer = buf;
  }

  public setLaserActive(active: boolean) {
    if (!this.ctx || this.muted) {
      if (this.laserGain && this.ctx) {
        this.laserGain.gain.setTargetAtTime(0, this.ctx.currentTime, 0.03);
      }
      return;
    }
    if (!this.laserOsc || !this.laserGain) {
      this.laserOsc = this.ctx.createOscillator();
      this.laserOsc.type = 'sawtooth';
      this.laserOsc.frequency.value = 112;
      const filter = this.ctx.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.value = 620;
      this.laserGain = this.ctx.createGain();
      this.laserGain.gain.value = 0;
      this.laserOsc.connect(filter);
      filter.connect(this.laserGain);
      this.laserGain.connect(this.ctx.destination);
      this.laserOsc.start();
    }
    this.laserGain.gain.setTargetAtTime(active ? 0.04 : 0, this.ctx.currentTime, 0.025);
  }

  private tone(type: OscillatorType, f0: number, f1: number, dur: number, vol: number) {
    if (!this.ctx || this.muted) return;
    const now = this.ctx.currentTime;
    const osc = this.ctx.createOscillator();
    const gain = this.ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(f0, now);
    osc.frequency.exponentialRampToValueAtTime(Math.max(20, f1), now + dur);
    gain.gain.setValueAtTime(vol, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + dur);
    osc.connect(gain);
    gain.connect(this.ctx.destination);
    osc.start(now);
    osc.stop(now + dur + 0.02);
  }

  private noise(dur: number, vol: number, freq = 600) {
    if (!this.ctx || !this.noiseBuffer || this.muted) return;
    const now = this.ctx.currentTime;
    const src = this.ctx.createBufferSource();
    src.buffer = this.noiseBuffer;
    const filter = this.ctx.createBiquadFilter();
    filter.type = 'lowpass';
    filter.frequency.setValueAtTime(freq, now);
    filter.frequency.exponentialRampToValueAtTime(90, now + dur);
    const gain = this.ctx.createGain();
    gain.gain.setValueAtTime(vol, now);
    gain.gain.exponentialRampToValueAtTime(0.001, now + dur);
    src.connect(filter);
    filter.connect(gain);
    gain.connect(this.ctx.destination);
    src.start(now);
    src.stop(now + dur + 0.02);
  }

  public playMineHit(layer = 0) {
    const base = 210 + layer * 55;
    this.tone('square', base * 1.12, base * 0.6, 0.055, 0.04);
  }

  public playBlockBreak(layer = 0) {
    this.noise(0.16, 0.14, 900);
    this.tone('sine', 300 + layer * 85, 130, 0.14, 0.09);
  }

  public playDash() {
    this.noise(0.14, 0.1, 1800);
    this.tone('sawtooth', 500, 150, 0.18, 0.07);
  }

  public playExplosion() {
    this.noise(0.32, 0.2, 420);
    this.tone('sawtooth', 140, 35, 0.36, 0.11);
  }

  public playPickup() {
    this.tone('sine', 540, 980, 0.1, 0.065);
  }

  public playUpgrade() {
    this.tone('sine', 440, 660, 0.14, 0.09);
    setTimeout(() => this.tone('sine', 660, 1040, 0.22, 0.08), 80);
  }

  public playPlayerHit() {
    this.tone('sawtooth', 190, 62, 0.2, 0.13);
  }

  public playBossTelegraph() {
    this.tone('sine', 240, 460, 0.26, 0.08);
  }

  public playBossDefeat() {
    this.noise(0.65, 0.24, 520);
    this.tone('sine', 523.25, 1046.5, 0.55, 0.11);
  }

  public dispose() {
    this.setLaserActive(false);
    if (this.laserOsc) {
      try {
        this.laserOsc.stop();
      } catch {
        // ignore
      }
      this.laserOsc.disconnect();
      this.laserOsc = null;
    }
    if (this.ctx) {
      void this.ctx.close();
      this.ctx = null;
    }
  }
}
