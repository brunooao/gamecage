# Core Breaker 3D (Godot 4.x)

Jogo 3D de escavação voxel, automação por mini-drones, upgrades permanentes e boss fight geométrico — **sem assets externos** (geometria procedural, shaders padrão e áudio sintetizado via `AudioStreamGenerator`).

## Loop Principal

**Escavação 3D → Automação → Upgrades Permanentes → Boss Fight**

- Entrada imediata: botão `PLAY` sobre a arena 3D já viva e animada.
- Camadas de profundidade: **Terra → Rocha → Cobre → Cristal Neon → Núcleo Cósmico**.
- **Regra de ouro:** morrer **não** apaga minérios nem upgrades; o jogador retorna à base segura no topo com vida cheia.

## Controles

| Ação | Tecla / Mouse |
| --- | --- |
| Mover drone | `WASD` ou Setas |
| Mirar | Mouse (raycast no plano 3D) |
| Laser contínuo | Segurar `Botão Esquerdo do Mouse` |
| Dash com invencibilidade | `Espaço` |
| Abrir/fechar upgrades | `U` ou `TAB` |
| Invocar Boss (com carga 100%) | `B` ou botão `INVOCAR BOSS` |

## Arquitetura do Repositório

```text
project.godot                 # Config Godot 4.3+ (Forward+/Mobile, Input Map, autoloads)
export_presets.cfg            # Preset Windows Desktop (.exe único com PCK embutido)
.gitignore                    # Ignora .godot/, caches, node_modules/ e build/
data/
  blocks.gd                   # Definições de blocos e camadas de profundidade
  upgrades.gd                 # Definições e fórmulas de escala dos 6 upgrades
scripts/
  autoload/
    save_manager.gd           # Save/load automático em user://savegame.json (version: 1)
    audio_manager.gd          # Efeitos sintéticos via AudioStreamGenerator
  main.gd                     # Orquestrador, câmera lerp, screen shake e WorldEnvironment
  world.gd                    # Grade voxel destrutível, rachaduras, estilhaços e orbes magnéticos
  player.gd                   # Drone minerador, mira 3D, laser contínuo e dash
  auto_drone.gd               # Mini-drones orbitais autônomos
  boss.gd                     # Guardião Geométrico 3D com ataques telegrafados
  ui.gd                       # HUD minimalista, números flutuantes, upgrades e reset de save
scenes/
  main.tscn
  world.tscn
  player.tscn
  auto_drone.tscn
  boss.tscn
  ui.tscn
```

> **Prévia web opcional:** a pasta `src/` contém uma prévia jogável em Three.js para testar o loop no navegador e baixar o projeto Godot em `.zip`. Ela é totalmente independente da pasta raiz do Godot.

## Como abrir no Godot 4

1. Instale **Godot 4.3+** (versão Standard).
2. Abra o Godot Project Manager e clique em **Import**.
3. Selecione o arquivo `project.godot` na raiz deste repositório.
4. Pressione **F5** para executar imediatamente.

## Como exportar para `.exe` no Windows (Headless CLI)

1. No Godot, instale os **Export Templates** compatíveis com sua versão (`Editor → Manage Export Templates`).
2. O arquivo `export_presets.cfg` já está configurado na raiz com o preset `"Windows Desktop"` e `binary_format/embed_pck=true` (gera um `.exe` único).
3. Crie a pasta `build/` e execute no terminal:

```bash
mkdir -p build
godot --headless --export-release "Windows Desktop" build/jogo.exe
```

No Windows PowerShell:

```powershell
New-Item -ItemType Directory -Force build | Out-Null
godot --headless --export-release "Windows Desktop" build/jogo.exe
```
