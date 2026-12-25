export interface BlockDef {
  id: string;
  name: string;
  layer: number;
  maxHp: number;
  value: number;
  charge: number;
  color: string;
  emissive: string;
  emissionEnergy: number;
  roughness: number;
  metallic: number;
}

export const BLOCK_DEFS: Record<string, BlockDef> = {
  soil: {
    id: 'soil',
    name: 'Terra Compacta',
    layer: 0,
    maxHp: 30,
    value: 6,
    charge: 5,
    color: '#4a3a30',
    emissive: '#1a120d',
    emissionEnergy: 0.1,
    roughness: 0.9,
    metallic: 0.05,
  },
  stone: {
    id: 'stone',
    name: 'Rocha Basáltica',
    layer: 1,
    maxHp: 72,
    value: 14,
    charge: 7.5,
    color: '#384352',
    emissive: '#131a24',
    emissionEnergy: 0.14,
    roughness: 0.82,
    metallic: 0.18,
  },
  copper: {
    id: 'copper',
    name: 'Veio de Cobre',
    layer: 2,
    maxHp: 145,
    value: 30,
    charge: 11,
    color: '#b5653b',
    emissive: '#ff7b29',
    emissionEnergy: 0.55,
    roughness: 0.38,
    metallic: 0.72,
  },
  crystal: {
    id: 'crystal',
    name: 'Cristal Neon',
    layer: 3,
    maxHp: 265,
    value: 65,
    charge: 16,
    color: '#148aa8',
    emissive: '#06d6f5',
    emissionEnergy: 1.25,
    roughness: 0.22,
    metallic: 0.45,
  },
  core: {
    id: 'core',
    name: 'Núcleo Cósmico',
    layer: 4,
    maxHp: 490,
    value: 140,
    charge: 24,
    color: '#7c3a85',
    emissive: '#f59e0b',
    emissionEnergy: 1.65,
    roughness: 0.18,
    metallic: 0.85,
  },
};

export const LAYER_ORDER = ['soil', 'stone', 'copper', 'crystal', 'core'] as const;

export function pickBlockForDepth(depthIndex: number, tier: number): BlockDef {
  let idx = Math.max(0, Math.min(LAYER_ORDER.length - 1, depthIndex));
  const roll = Math.random();
  if (roll > 0.86 && idx < LAYER_ORDER.length - 1) idx += 1;
  else if (roll < 0.08 && idx > 0) idx -= 1;

  const base = BLOCK_DEFS[LAYER_ORDER[idx]];
  const tierMult = 1 + Math.max(0, tier - 1) * 0.42;
  return {
    ...base,
    maxHp: base.maxHp * tierMult,
    value: Math.round(base.value * (1 + Math.max(0, tier - 1) * 0.6)),
  };
}

export type UpgradeId =
  | 'laser_damage'
  | 'blast_radius'
  | 'dash_tuning'
  | 'magnet_range'
  | 'auto_drones'
  | 'hull_regen';

export interface UpgradeDef {
  id: UpgradeId;
  name: string;
  desc: string;
  baseCost: number;
  costGrowth: number;
  maxLevel: number;
  accent: string;
}

export const UPGRADE_ORDER: UpgradeId[] = [
  'laser_damage',
  'blast_radius',
  'dash_tuning',
  'magnet_range',
  'auto_drones',
  'hull_regen',
];

export const UPGRADES: Record<UpgradeId, UpgradeDef> = {
  laser_damage: {
    id: 'laser_damage',
    name: 'Dano do Laser',
    desc: 'Aumenta o DPS do feixe principal.',
    baseCost: 25,
    costGrowth: 1.55,
    maxLevel: 15,
    accent: '#06b6d4',
  },
  blast_radius: {
    id: 'blast_radius',
    name: 'Área de Explosão',
    desc: 'Dano em área ao quebrar cada voxel.',
    baseCost: 45,
    costGrowth: 1.72,
    maxLevel: 10,
    accent: '#f59e0b',
  },
  dash_tuning: {
    id: 'dash_tuning',
    name: 'Velocidade e Recarga do Dash',
    desc: 'Dash mais longo com cooldown menor.',
    baseCost: 35,
    costGrowth: 1.62,
    maxLevel: 8,
    accent: '#38bdf8',
  },
  magnet_range: {
    id: 'magnet_range',
    name: 'Alcance do Ímã',
    desc: 'Atrai orbes de minério de mais longe.',
    baseCost: 28,
    costGrowth: 1.5,
    maxLevel: 10,
    accent: '#10b981',
  },
  auto_drones: {
    id: 'auto_drones',
    name: 'Mini-Drones',
    desc: 'Adiciona drones autônomos e reforça seus lasers.',
    baseCost: 65,
    costGrowth: 1.85,
    maxLevel: 6,
    accent: '#22d3ee',
  },
  hull_regen: {
    id: 'hull_regen',
    name: 'Vida Máxima e Regen',
    desc: 'Aumenta blindagem e regeneração passiva.',
    baseCost: 30,
    costGrowth: 1.58,
    maxLevel: 12,
    accent: '#fb7185',
  },
};

export interface SaveState {
  version: 1;
  ore: number;
  totalMinedBlocks: number;
  bossTier: number;
  bossMultiplier: number;
  bossCharge: number;
  upgradeLevels: Record<UpgradeId, number>;
}

export function createDefaultSave(): SaveState {
  return {
    version: 1,
    ore: 0,
    totalMinedBlocks: 0,
    bossTier: 1,
    bossMultiplier: 1,
    bossCharge: 0,
    upgradeLevels: {
      laser_damage: 0,
      blast_radius: 0,
      dash_tuning: 0,
      magnet_range: 0,
      auto_drones: 0,
      hull_regen: 0,
    },
  };
}

export function getUpgradeCost(id: UpgradeId, currentLevel: number): number {
  const def = UPGRADES[id];
  if (currentLevel >= def.maxLevel) return -1;
  return Math.round(def.baseCost * Math.pow(def.costGrowth, currentLevel));
}

export function formatUpgradePreview(id: UpgradeId, lv: number): string {
  switch (id) {
    case 'laser_damage':
      return `${58 + lv * 26} → ${58 + (lv + 1) * 26} DPS`;
    case 'blast_radius': {
      const curr = lv === 0 ? 0 : 1.55 + lv * 0.42;
      const next = 1.55 + (lv + 1) * 0.42;
      return `${curr.toFixed(1)}m → ${next.toFixed(1)}m`;
    }
    case 'dash_tuning': {
      const curr = Math.max(0.45, 1.35 - lv * 0.11);
      const next = Math.max(0.45, 1.35 - (lv + 1) * 0.11);
      return `${curr.toFixed(2)}s → ${next.toFixed(2)}s CD`;
    }
    case 'magnet_range':
      return `${(4.2 + lv * 1.35).toFixed(1)}m → ${(4.2 + (lv + 1) * 1.35).toFixed(1)}m`;
    case 'auto_drones':
      return `${lv} → ${lv + 1} drones`;
    case 'hull_regen':
      return `${100 + lv * 24} → ${100 + (lv + 1) * 24} HP`;
  }
}

export interface ComputedStats {
  laserDps: number;
  laserRange: number;
  blastRadius: number;
  blastDamage: number;
  dashSpeed: number;
  dashCooldown: number;
  dashDuration: number;
  magnetRange: number;
  droneCount: number;
  droneDps: number;
  droneSpeed: number;
  maxHp: number;
  hpRegen: number;
}

export function computeStats(save: SaveState): ComputedStats {
  const lv = save.upgradeLevels;
  const mult = save.bossMultiplier;
  return {
    laserDps: (58 + lv.laser_damage * 26) * mult,
    laserRange: 12.5 + lv.laser_damage * 0.3,
    blastRadius: lv.blast_radius === 0 ? 0 : 1.55 + lv.blast_radius * 0.42,
    blastDamage: (lv.blast_radius === 0 ? 0 : 28 + lv.blast_radius * 22) * mult,
    dashSpeed: 26 + lv.dash_tuning * 2.4,
    dashCooldown: Math.max(0.45, 1.35 - lv.dash_tuning * 0.11),
    dashDuration: 0.18 + lv.dash_tuning * 0.012,
    magnetRange: 4.4 + lv.magnet_range * 1.35,
    droneCount: lv.auto_drones,
    droneDps: (22 + lv.auto_drones * 10) * mult,
    droneSpeed: 4.8 + lv.auto_drones * 0.65,
    maxHp: 100 + lv.hull_regen * 24,
    hpRegen: 1.2 + lv.hull_regen * 1.6,
  };
}
