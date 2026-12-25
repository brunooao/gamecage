import { useEffect, useRef, useState } from 'react';
import { FolderCode, Volume2, VolumeX, Wrench, Skull } from 'lucide-react';
import { CoreBreakerEngine, HudSnapshot } from './game/engine';
import { UpgradeId, createDefaultSave } from './game/data';
import { UpgradesModal } from './components/UpgradesModal';
import { GodotExplorer } from './components/GodotExplorer';

const INITIAL_HUD: HudSnapshot = {
  save: createDefaultSave(),
  playing: false,
  hp: 100,
  maxHp: 100,
  dashRatio: 1,
  bossActive: false,
  bossHp: 0,
  bossMaxHp: 1100,
  bossTier: 1,
  muted: false,
};

export default function App() {
  const mountRef = useRef<HTMLDivElement | null>(null);
  const floatRef = useRef<HTMLDivElement | null>(null);
  const engineRef = useRef<CoreBreakerEngine | null>(null);

  const [hud, setHud] = useState<HudSnapshot>(INITIAL_HUD);
  const [upgradesOpen, setUpgradesOpen] = useState(false);
  const [explorerOpen, setExplorerOpen] = useState(false);

  useEffect(() => {
    const mount = mountRef.current;
    const floatLayer = floatRef.current;
    if (!mount || !floatLayer) return;

    const engine = new CoreBreakerEngine(mount, floatLayer, (snap) => {
      setHud(snap);
    });
    engineRef.current = engine;

    return () => {
      engine.dispose();
      engineRef.current = null;
    };
  }, []);

  useEffect(() => {
    engineRef.current?.setModalOpen(upgradesOpen || explorerOpen);
  }, [upgradesOpen, explorerOpen]);

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.code === 'Escape') {
        setUpgradesOpen(false);
        setExplorerOpen(false);
        return;
      }
      if (!hud.playing || explorerOpen) return;
      if (e.code === 'KeyU' || e.code === 'Tab') {
        e.preventDefault();
        setUpgradesOpen((prev) => !prev);
      } else if (e.code === 'KeyB' && hud.save.bossCharge >= 100 && !hud.bossActive) {
        engineRef.current?.summonBoss();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [hud.playing, hud.save.bossCharge, hud.bossActive, explorerOpen]);

  const handlePlay = () => {
    engineRef.current?.startGame();
  };

  const handleBuy = (id: UpgradeId) => {
    engineRef.current?.buyUpgrade(id);
  };

  const handleReset = () => {
    engineRef.current?.resetSave();
    setUpgradesOpen(false);
  };

  const hpPct = Math.max(0, Math.min(100, (hud.hp / Math.max(1, hud.maxHp)) * 100));
  const bossPct = Math.max(0, Math.min(100, (hud.bossHp / Math.max(1, hud.bossMaxHp)) * 100));
  const bossReady = hud.save.bossCharge >= 100 && !hud.bossActive;

  return (
    <div className="relative h-screen w-screen overflow-hidden bg-[#090d14] select-none">
      {/* Isolated WebGL mount container */}
      <div ref={mountRef} className="h-full w-full" />

      {/* Lightweight projected floating damage / ore numbers layer */}
      <div ref={floatRef} className="pointer-events-none absolute inset-0 overflow-hidden" />

      {/* Top-right Godot 4 repository button (available on title and during play) */}
      <div className="absolute right-5 top-5 z-20 flex items-center gap-2">
        <button
          onClick={() => engineRef.current?.toggleMute()}
          className="flex h-10 w-10 items-center justify-center rounded-lg border border-slate-700/80 bg-[#0c1320]/90 text-slate-300 transition-colors hover:bg-slate-800 hover:text-white"
          aria-label={hud.muted ? 'Ativar áudio' : 'Silenciar áudio'}
        >
          {hud.muted ? <VolumeX className="h-4 w-4" /> : <Volume2 className="h-4 w-4" />}
        </button>
        <button
          onClick={() => setExplorerOpen(true)}
          className="inline-flex h-10 items-center gap-2 whitespace-nowrap rounded-lg border border-slate-700/80 bg-[#0c1320]/90 px-4 text-xs font-semibold text-slate-100 transition-colors hover:border-cyan-500/60 hover:bg-[#131d2f]"
        >
          <FolderCode className="h-4 w-4 text-cyan-400" />
          Arquivos Godot 4
        </button>
      </div>

      {/* Minimal Title Overlay directly over live animated 3D world */}
      {!hud.playing && (
        <div className="pointer-events-none fixed inset-0 z-10 flex flex-col items-center justify-center px-6">
          <div className="pointer-events-auto flex flex-col items-center text-center">
            <h1 className="font-display text-balance text-5xl font-bold tracking-wider text-slate-50 drop-shadow-[0_4px_24px_rgba(0,0,0,0.85)] sm:text-6xl">
              CORE BREAKER 3D
            </h1>
            <p className="mt-3 text-sm text-slate-300 drop-shadow-[0_2px_10px_rgba(0,0,0,0.9)]">
              Escavação Voxel · Drones Autônomos · Upgrades Permanentes · Boss Fight
            </p>
            <div className="mt-8 flex items-center gap-3">
              <button
                onClick={handlePlay}
                className="font-display rounded-lg bg-cyan-500 px-10 py-3.5 text-lg font-bold tracking-widest text-slate-950 shadow-[0_0_28px_rgba(6,182,212,0.45)] transition-transform duration-150 hover:scale-[1.03] hover:bg-cyan-400 active:scale-[0.98]"
              >
                PLAY
              </button>
            </div>
            <p className="mt-5 font-mono text-xs text-slate-400 drop-shadow-[0_2px_8px_rgba(0,0,0,0.9)]">
              WASD mover · Mouse + Clique laser · Espaço dash · U upgrades
            </p>
          </div>
        </div>
      )}

      {/* Minimal HUD when playing */}
      {hud.playing && (
        <>
          {/* Top-left Resource Counter (unboxed clean typography) */}
          <div className="pointer-events-none absolute left-5 top-5 z-20 rounded-lg border border-slate-800/90 bg-[#0b111c]/88 px-4 py-2.5">
            <div className="font-mono-num text-2xl font-semibold leading-none text-amber-400">
              {hud.save.ore.toLocaleString('pt-BR')}
              <span className="ml-2 text-xs font-medium text-amber-200/75">Minério</span>
            </div>
            <div className="mt-1.5 flex items-center gap-2 font-mono-num text-xs text-slate-400">
              <span>Tier {hud.save.bossTier}</span>
              <span aria-hidden="true">·</span>
              <span>x{hud.save.bossMultiplier.toFixed(2)}</span>
              <span aria-hidden="true">·</span>
              <span>{hud.save.upgradeLevels.auto_drones} drones</span>
            </div>
          </div>

          {/* Top-center Boss Health Bar */}
          {hud.bossActive && (
            <div className="pointer-events-none absolute left-1/2 top-5 z-20 w-[min(420px,82vw)] -translate-x-1/2 rounded-lg border border-rose-500/40 bg-[#120b12]/90 px-4 py-2.5">
              <div className="mb-1.5 flex items-center justify-between text-xs font-semibold tracking-wide text-rose-300">
                <span className="font-display">Guardião Geométrico · Tier {hud.bossTier}</span>
                <span className="font-mono-num">
                  {Math.ceil(hud.bossHp)}/{Math.ceil(hud.bossMaxHp)}
                </span>
              </div>
              <div className="h-2.5 w-full overflow-hidden rounded-full bg-slate-900">
                <div
                  className="h-full bg-rose-500 transition-[width] duration-75"
                  style={{ width: `${bossPct}%` }}
                />
              </div>
            </div>
          )}

          {/* Unified Bottom Dock (keeps center 3D viewport unobstructed) */}
          <div className="absolute bottom-5 left-1/2 z-20 flex w-[min(780px,94vw)] -translate-x-1/2 flex-wrap items-center justify-between gap-4 rounded-xl border border-slate-700/80 bg-[#0b111c]/92 px-4 py-3 shadow-2xl">
            <div className="flex flex-1 items-center gap-5 min-w-[240px]">
              {/* HP Bar */}
              <div className="flex-1 min-w-[96px]">
                <div className="mb-1 flex items-center justify-between text-[11px] font-medium text-slate-400">
                  <span>Vida</span>
                  <span className="font-mono-num text-slate-200">
                    {Math.ceil(hud.hp)}/{Math.ceil(hud.maxHp)}
                  </span>
                </div>
                <div className="h-2 w-full overflow-hidden rounded-full bg-slate-800">
                  <div
                    className="h-full bg-emerald-400 transition-[width] duration-100"
                    style={{ width: `${hpPct}%` }}
                  />
                </div>
              </div>

              {/* Dash Cooldown */}
              <div className="w-20 shrink-0">
                <div className="mb-1 text-[11px] font-medium text-slate-400">Dash</div>
                <div className="h-2 w-full overflow-hidden rounded-full bg-slate-800">
                  <div
                    className="h-full bg-sky-400 transition-[width] duration-75"
                    style={{ width: `${hud.dashRatio * 100}%` }}
                  />
                </div>
              </div>

              {/* Boss Charge */}
              <div className="w-24 shrink-0">
                <div className="mb-1 flex items-center justify-between text-[11px] font-medium text-slate-400">
                  <span>Boss</span>
                  <span className="font-mono-num text-rose-300">
                    {Math.floor(hud.save.bossCharge)}%
                  </span>
                </div>
                <div className="h-2 w-full overflow-hidden rounded-full bg-slate-800">
                  <div
                    className={`h-full transition-[width] duration-100 ${
                      bossReady ? 'bg-amber-400' : 'bg-rose-500/80'
                    }`}
                    style={{ width: `${hud.save.bossCharge}%` }}
                  />
                </div>
              </div>
            </div>

            <div className="flex shrink-0 items-center gap-2">
              <button
                onClick={() => engineRef.current?.summonBoss()}
                disabled={!bossReady}
                className={`inline-flex items-center gap-1.5 whitespace-nowrap rounded-lg px-3.5 py-2 text-xs font-semibold transition-colors ${
                  bossReady
                    ? 'bg-rose-500 text-white hover:bg-rose-400'
                    : 'cursor-not-allowed border border-slate-700/70 bg-slate-800/50 text-slate-500'
                }`}
              >
                <Skull className="h-3.5 w-3.5" />
                Invocar Boss
              </button>
              <button
                onClick={() => setUpgradesOpen(true)}
                className="inline-flex items-center gap-1.5 whitespace-nowrap rounded-lg bg-cyan-500 px-3.5 py-2 text-xs font-semibold text-slate-950 transition-colors hover:bg-cyan-400"
              >
                <Wrench className="h-3.5 w-3.5" />
                Upgrades (U)
              </button>
            </div>
          </div>
        </>
      )}

      {/* Upgrades Modal */}
      {upgradesOpen && (
        <UpgradesModal
          save={hud.save}
          onBuy={handleBuy}
          onReset={handleReset}
          onClose={() => setUpgradesOpen(false)}
        />
      )}

      {/* Godot 4 Project Inspector & ZIP Export Modal */}
      {explorerOpen && <GodotExplorer onClose={() => setExplorerOpen(false)} />}
    </div>
  );
}
