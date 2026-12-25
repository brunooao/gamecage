import { useState } from 'react';
import JSZip from 'jszip';
import { Check, Copy, Download, FileCode2, X } from 'lucide-react';
import { GODOT_FILES, GodotRepoFile } from '../godot/files';

interface GodotExplorerProps {
  onClose: () => void;
}

const GROUPS: GodotRepoFile['group'][] = ['Config', 'Dados', 'Autoloads', 'Scripts', 'Cenas'];

export function GodotExplorer({ onClose }: GodotExplorerProps) {
  const [selectedPath, setSelectedPath] = useState<string>('project.godot');
  const [copied, setCopied] = useState(false);
  const [copiedCmd, setCopiedCmd] = useState(false);
  const [downloading, setDownloading] = useState(false);

  const selected = GODOT_FILES.find((f) => f.path === selectedPath) ?? GODOT_FILES[0];
  const exportCmd = 'godot --headless --export-release "Windows Desktop" build/jogo.exe';

  const handleCopy = async () => {
    await navigator.clipboard.writeText(selected.content);
    setCopied(true);
    setTimeout(() => setCopied(false), 1600);
  };

  const handleCopyCmd = async () => {
    await navigator.clipboard.writeText(exportCmd);
    setCopiedCmd(true);
    setTimeout(() => setCopiedCmd(false), 1600);
  };

  const handleDownloadZip = async () => {
    setDownloading(true);
    try {
      const zip = new JSZip();
      for (const file of GODOT_FILES) {
        zip.file(file.path, file.content);
      }
      const blob = await zip.generateAsync({ type: 'blob' });
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'core-breaker-3d-godot4.zip';
      a.click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    } finally {
      setDownloading(false);
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/75 p-4"
      role="dialog"
      aria-modal="true"
      aria-label="Arquivos Godot 4"
      onClick={onClose}
    >
      <div
        className="flex h-[84vh] w-full max-w-5xl flex-col overflow-hidden rounded-xl border border-slate-700/80 bg-[#0b111b] shadow-2xl"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="flex flex-wrap items-center justify-between gap-4 border-b border-slate-800 px-5 py-4">
          <div>
            <h2 className="font-display text-lg font-semibold tracking-wide text-slate-100">
              Projeto Godot 4.x · {GODOT_FILES.length} arquivos no repositório
            </h2>
            <p className="mt-0.5 text-xs text-slate-400">
              Sincronizado diretamente com a raiz do projeto (project.godot, .gd, .tscn, export_presets.cfg e README.md)
            </p>
          </div>
          <div className="flex items-center gap-2">
            <button
              onClick={() => void handleDownloadZip()}
              disabled={downloading}
              className="inline-flex items-center gap-2 whitespace-nowrap rounded-lg bg-cyan-500 px-4 py-2 text-xs font-semibold text-slate-950 transition-colors hover:bg-cyan-400 disabled:opacity-60"
            >
              <Download className="h-3.5 w-3.5" />
              {downloading ? 'Gerando ZIP...' : 'Baixar projeto Godot (.zip)'}
            </button>
            <button
              onClick={onClose}
              className="flex h-9 w-9 items-center justify-center rounded-lg border border-slate-700 text-slate-300 transition-colors hover:bg-slate-800 hover:text-white"
              aria-label="Fechar explorador"
            >
              <X className="h-4 w-4" />
            </button>
          </div>
        </div>

        <div className="flex min-h-0 flex-1 flex-col md:flex-row">
          <aside className="w-full shrink-0 overflow-y-auto border-b border-slate-800 bg-[#090e17] p-3 md:w-64 md:border-b-0 md:border-r">
            {GROUPS.map((group) => (
              <div key={group} className="mb-4 last:mb-0">
                <div className="px-2 pb-1.5 text-[11px] font-semibold uppercase tracking-wider text-slate-500">
                  {group}
                </div>
                <div className="space-y-0.5">
                  {GODOT_FILES.filter((f) => f.group === group).map((file) => {
                    const active = file.path === selected.path;
                    return (
                      <button
                        key={file.path}
                        onClick={() => setSelectedPath(file.path)}
                        className={`flex w-full items-center gap-2 rounded-md px-2.5 py-1.5 text-left font-mono text-xs transition-colors ${
                          active
                            ? 'bg-cyan-500/15 text-cyan-300'
                            : 'text-slate-400 hover:bg-slate-800/70 hover:text-slate-200'
                        }`}
                      >
                        <FileCode2 className="h-3.5 w-3.5 shrink-0 opacity-70" />
                        <span className="truncate">{file.path}</span>
                      </button>
                    );
                  })}
                </div>
              </div>
            ))}
          </aside>

          <div className="flex min-w-0 flex-1 flex-col bg-[#0d1420]">
            <div className="flex items-center justify-between border-b border-slate-800 px-4 py-2.5">
              <span className="truncate font-mono text-xs font-medium text-slate-200">
                {selected.path}
              </span>
              <button
                onClick={() => void handleCopy()}
                className="inline-flex items-center gap-1.5 whitespace-nowrap rounded-md border border-slate-700 px-2.5 py-1 text-xs text-slate-300 transition-colors hover:bg-slate-800 hover:text-white"
              >
                {copied ? <Check className="h-3.5 w-3.5 text-emerald-400" /> : <Copy className="h-3.5 w-3.5" />}
                {copied ? 'Copiado' : 'Copiar arquivo'}
              </button>
            </div>
            <pre className="min-h-0 flex-1 overflow-auto p-4 font-mono text-[12px] leading-relaxed text-slate-200">
              <code>{selected.content}</code>
            </pre>
            <div className="flex items-center justify-between gap-3 border-t border-slate-800 bg-[#090e17] px-4 py-2.5">
              <code className="truncate font-mono text-xs text-amber-300">{exportCmd}</code>
              <button
                onClick={() => void handleCopyCmd()}
                className="shrink-0 whitespace-nowrap rounded-md border border-slate-700 px-2.5 py-1 text-xs text-slate-300 transition-colors hover:bg-slate-800 hover:text-white"
              >
                {copiedCmd ? 'Copiado' : 'Copiar comando .exe'}
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
