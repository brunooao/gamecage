import { X, RotateCcw } from 'lucide-react';
import {
  SaveState,
  UPGRADES,
  UPGRADE_ORDER,
  UpgradeId,
  formatUpgradePreview,
  getUpgradeCost,
} from '../game/data';

interface UpgradesModalProps {
  save: SaveState;
  onBuy: (id: UpgradeId) => void;
  onReset: () => void;
  onClose: () => void;
}

export function UpgradesModal({ save, onBuy, onReset, onClose }: UpgradesModalProps) {
  return (
    <div
      className="fixed inset-0 z-40 flex items-center justify-center bg-black/70 p-4"
      role="dialog"
      aria-modal="true"
      aria-label="Upgrades Permanentes"
      onClick={onClose}
    >
      <div
        className="w-full max-w-xl rounded-xl border border-slate-700/80 bg-[#0d1420] p-6 shadow-2xl"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="mb-5 flex items-center justify-between border-b border-slate-800 pb-4">
          <div>
            <h2 className="font-display text-xl font-semibold tracking-wide text-slate-100">
              Upgrades Permanentes
            </h2>
            <p className="mt-1 text-xs text-slate-400">
              Minério disponível:{' '}
              <span className="font-mono-num font-semibold text-amber-400">
                {save.ore.toLocaleString('pt-BR')}
              </span>{' '}
              · Morrer mantém todo o progresso
            </p>
          </div>
          <button
            onClick={onClose}
            className="flex h-9 w-9 items-center justify-center rounded-lg border border-slate-700 text-slate-300 transition-colors hover:bg-slate-800 hover:text-white"
            aria-label="Fechar upgrades"
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        <div className="space-y-2.5">
          {UPGRADE_ORDER.map((id) => {
            const def = UPGRADES[id];
            const lv = save.upgradeLevels[id];
            const cost = getUpgradeCost(id, lv);
            const maxed = cost < 0;
            const affordable = !maxed && save.ore >= cost;

            return (
              <div
                key={id}
                className="flex items-center justify-between gap-4 rounded-lg border border-slate-800 bg-[#121b2b] px-4 py-3"
              >
                <div className="min-w-0">
                  <div className="flex items-baseline gap-2">
                    <span className="truncate text-sm font-semibold text-slate-100">
                      {def.name}
                    </span>
                    <span className="font-mono-num text-xs text-slate-400">
                      Nv. {lv}/{def.maxLevel}
                    </span>
                  </div>
                  <p className="mt-0.5 text-xs text-slate-400">
                    {maxed ? def.desc : `${formatUpgradePreview(id, lv)} · ${def.desc}`}
                  </p>
                </div>

                <button
                  onClick={() => onBuy(id)}
                  disabled={!affordable}
                  className={`shrink-0 whitespace-nowrap rounded-lg px-4 py-2 font-mono-num text-xs font-semibold transition-colors ${
                    maxed
                      ? 'cursor-default border border-slate-700 bg-slate-800/60 text-slate-500'
                      : affordable
                        ? 'bg-cyan-500 text-slate-950 hover:bg-cyan-400'
                        : 'cursor-not-allowed border border-slate-700/80 bg-slate-800/40 text-slate-500'
                  }`}
                >
                  {maxed ? 'Máximo' : cost.toLocaleString('pt-BR')}
                </button>
              </div>
            );
          })}
        </div>

        <div className="mt-5 flex items-center justify-between border-t border-slate-800 pt-4">
          <button
            onClick={onReset}
            className="inline-flex items-center gap-2 rounded-lg border border-rose-500/30 px-3 py-2 text-xs font-medium text-rose-300 transition-colors hover:bg-rose-500/10"
          >
            <RotateCcw className="h-3.5 w-3.5" />
            Resetar Save
          </button>
          <span className="text-xs text-slate-500">Atalho: U ou Tab</span>
        </div>
      </div>
    </div>
  );
}
