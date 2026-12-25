import projectGodot from '../../project.godot?raw';
import exportPresets from '../../export_presets.cfg?raw';
import readmeMd from '../../README.md?raw';
import gitignore from '../../.gitignore?raw';
import dataBlocks from '../../data/blocks.gd?raw';
import dataUpgrades from '../../data/upgrades.gd?raw';
import saveManager from '../../scripts/autoload/save_manager.gd?raw';
import audioManager from '../../scripts/autoload/audio_manager.gd?raw';
import mainGd from '../../scripts/main.gd?raw';
import worldGd from '../../scripts/world.gd?raw';
import playerGd from '../../scripts/player.gd?raw';
import autoDroneGd from '../../scripts/auto_drone.gd?raw';
import bossGd from '../../scripts/boss.gd?raw';
import uiGd from '../../scripts/ui.gd?raw';
import mainTscn from '../../scenes/main.tscn?raw';
import worldTscn from '../../scenes/world.tscn?raw';
import playerTscn from '../../scenes/player.tscn?raw';
import autoDroneTscn from '../../scenes/auto_drone.tscn?raw';
import bossTscn from '../../scenes/boss.tscn?raw';
import uiTscn from '../../scenes/ui.tscn?raw';

export interface GodotRepoFile {
  path: string;
  group: 'Config' | 'Dados' | 'Autoloads' | 'Scripts' | 'Cenas';
  content: string;
}

export const GODOT_FILES: GodotRepoFile[] = [
  { path: 'project.godot', group: 'Config', content: projectGodot },
  { path: 'export_presets.cfg', group: 'Config', content: exportPresets },
  { path: '.gitignore', group: 'Config', content: gitignore },
  { path: 'README.md', group: 'Config', content: readmeMd },
  { path: 'data/blocks.gd', group: 'Dados', content: dataBlocks },
  { path: 'data/upgrades.gd', group: 'Dados', content: dataUpgrades },
  { path: 'scripts/autoload/save_manager.gd', group: 'Autoloads', content: saveManager },
  { path: 'scripts/autoload/audio_manager.gd', group: 'Autoloads', content: audioManager },
  { path: 'scripts/main.gd', group: 'Scripts', content: mainGd },
  { path: 'scripts/world.gd', group: 'Scripts', content: worldGd },
  { path: 'scripts/player.gd', group: 'Scripts', content: playerGd },
  { path: 'scripts/auto_drone.gd', group: 'Scripts', content: autoDroneGd },
  { path: 'scripts/boss.gd', group: 'Scripts', content: bossGd },
  { path: 'scripts/ui.gd', group: 'Scripts', content: uiGd },
  { path: 'scenes/main.tscn', group: 'Cenas', content: mainTscn },
  { path: 'scenes/world.tscn', group: 'Cenas', content: worldTscn },
  { path: 'scenes/player.tscn', group: 'Cenas', content: playerTscn },
  { path: 'scenes/auto_drone.tscn', group: 'Cenas', content: autoDroneTscn },
  { path: 'scenes/boss.tscn', group: 'Cenas', content: bossTscn },
  { path: 'scenes/ui.tscn', group: 'Cenas', content: uiTscn },
];
