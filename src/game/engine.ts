import * as THREE from 'three';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';
import { SynthAudio } from './audio';
import {
  SaveState,
  UpgradeId,
  computeStats,
  createDefaultSave,
  getUpgradeCost,
  pickBlockForDepth,
} from './data';

const SAVE_KEY = 'core_breaker_3d_save_v1';

const GRID_X = 8;
const GRID_Z = 8;
const GRID_DEPTH = 4;
const VOXEL_SIZE = 1.85;
const ARENA_LIMIT = 14.5;
const SAFE_SPAWN = new THREE.Vector3(0, 1.35, -10.8);

// Pre-allocated math helpers (zero GC inside animation loop)
const _vecA = new THREE.Vector3();
const _vecB = new THREE.Vector3();
const _vecC = new THREE.Vector3();
const _upVec = new THREE.Vector3(0, 1, 0);
const _quat = new THREE.Quaternion();
const _plane = new THREE.Plane(new THREE.Vector3(0, 1, 0), 0.15);
const _rayMouse = new THREE.Vector2();
const _colTmp = new THREE.Color();
const _colDark = new THREE.Color('#0a0e14');
const _colWhite = new THREE.Color('#ffffff');

export interface HudSnapshot {
  save: SaveState;
  playing: boolean;
  hp: number;
  maxHp: number;
  dashRatio: number;
  bossActive: boolean;
  bossHp: number;
  bossMaxHp: number;
  bossTier: number;
  muted: boolean;
}

interface VoxelEntry {
  key: string;
  gx: number;
  gy: number;
  gz: number;
  mesh: THREE.Mesh;
  mat: THREE.MeshStandardMaterial;
  basePos: THREE.Vector3;
  baseColor: THREE.Color;
  emissiveColor: THREE.Color;
  baseEmissive: number;
  hp: number;
  maxHp: number;
  value: number;
  charge: number;
  layer: number;
  shakeTimer: number;
  hitFlash: number;
}

interface DebrisEntry {
  mesh: THREE.Mesh;
  vel: THREE.Vector3;
  rot: THREE.Vector3;
  life: number;
  maxLife: number;
}

interface OrbEntry {
  mesh: THREE.Mesh;
  value: number;
  vel: THREE.Vector3;
  age: number;
}

interface ProjectileEntry {
  mesh: THREE.Mesh;
  vel: THREE.Vector3;
  life: number;
}

interface DroneEntry {
  group: THREE.Group;
  core: THREE.Mesh;
  laser: THREE.Mesh;
  angle: number;
  index: number;
  target: VoxelEntry | null;
  retargetTimer: number;
}

interface FloatingNum {
  el: HTMLDivElement;
  pos: THREE.Vector3;
  vel: THREE.Vector3;
  life: number;
  maxLife: number;
}

function detectSoftwareWebGL(): boolean {
  try {
    const canvas = document.createElement('canvas');
    const gl = canvas.getContext('webgl2');
    if (!gl) return true;
    const ext = gl.getExtension('WEBGL_debug_renderer_info');
    const param = ext ? ext.UNMASKED_RENDERER_WEBGL : gl.RENDERER;
    const gpu = String(gl.getParameter(param));
    gl.getExtension('WEBGL_lose_context')?.loseContext();
    return /SwiftShader|llvmpipe|softpipe|Software|Basic Render/i.test(gpu);
  } catch {
    return false;
  }
}

function createContactShadowTexture(): THREE.CanvasTexture {
  const size = 128;
  const c = document.createElement('canvas');
  c.width = size;
  c.height = size;
  const ctx = c.getContext('2d')!;
  const grad = ctx.createRadialGradient(size / 2, size / 2, 4, size / 2, size / 2, size / 2);
  grad.addColorStop(0, 'rgba(0,0,0,0.62)');
  grad.addColorStop(0.55, 'rgba(0,0,0,0.22)');
  grad.addColorStop(1, 'rgba(0,0,0,0)');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, size, size);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

export class CoreBreakerEngine {
  private container: HTMLElement;
  private floatLayer: HTMLElement;
  private onHudUpdate: (snap: HudSnapshot) => void;

  private isSoftwareGl: boolean;
  private renderer: THREE.WebGLRenderer;
  private scene: THREE.Scene;
  private camera: THREE.PerspectiveCamera;
  private raycaster = new THREE.Raycaster();
  private clock = new THREE.Clock();
  private audio = new SynthAudio();

  private voxelGeo: THREE.BoxGeometry;
  private debrisGeo: THREE.BoxGeometry;
  private orbGeo: THREE.OctahedronGeometry;
  private projGeo: THREE.SphereGeometry;
  private beamGeo: THREE.CylinderGeometry;

  private voxelGroup = new THREE.Group();
  private fxGroup = new THREE.Group();
  private dronesGroup = new THREE.Group();

  private voxels = new Map<string, VoxelEntry>();
  private voxelMeshes: THREE.Mesh[] = [];
  private debris: DebrisEntry[] = [];
  private orbs: OrbEntry[] = [];
  private projectiles: ProjectileEntry[] = [];
  private drones: DroneEntry[] = [];
  private floatPool: FloatingNum[] = [];

  // Player composite model
  private playerGroup = new THREE.Group();
  private playerVisual = new THREE.Group();
  private playerRing!: THREE.Mesh;
  private playerHullMat!: THREE.MeshStandardMaterial;
  private playerLaser!: THREE.Mesh;
  private playerPos = SAFE_SPAWN.clone();
  private playerVel = new THREE.Vector3();
  private aimPoint = new THREE.Vector3();
  private aimMarker!: THREE.Mesh;

  // Boss composite model
  private bossGroup = new THREE.Group();
  private bossCore!: THREE.Mesh;
  private bossCoreMat!: THREE.MeshStandardMaterial;
  private bossRingA!: THREE.Mesh;
  private bossRingB!: THREE.Mesh;
  private bossTelegraph!: THREE.Mesh;
  private bossActive = false;
  private bossHp = 1100;
  private bossMaxHp = 1100;
  private bossTier = 1;
  private bossState: 'idle' | 'slam' | 'charge' | 'ring' = 'idle';
  private bossStateTimer = 1.4;
  private bossCycle = 0;
  private bossTargetPos = new THREE.Vector3();
  private bossHurtFlash = 0;

  // Game state
  private save: SaveState;
  private playing = false;
  private hp = 100;
  private maxHp = 100;
  private dashTimer = 0;
  private dashCooldown = 0;
  private dashDir = new THREE.Vector3(0, 0, 1);
  private invulnTimer = 0;
  private hurtFlash = 0;
  private shakeStrength = 0;
  private orbitTime = 0;
  private saveDirty = false;
  private saveTimer = 0;
  private hudTimer = 0;
  private dmgNumberCooldown = 0;

  // Inputs
  private keys = new Set<string>();
  private pointerDown = false;
  private pointerNdc = new THREE.Vector2(0, 0);
  private modalOpen = false;

  // Loop management
  private disposed = false;
  private frameId = 0;
  private resizeObserver: ResizeObserver;
  private shadowTex: THREE.CanvasTexture;

  constructor(
    container: HTMLElement,
    floatLayer: HTMLElement,
    onHudUpdate: (snap: HudSnapshot) => void
  ) {
    this.container = container;
    this.floatLayer = floatLayer;
    this.onHudUpdate = onHudUpdate;
    this.save = this.loadSave();
    this.isSoftwareGl = detectSoftwareWebGL();

    // Renderer
    this.renderer = new THREE.WebGLRenderer({
      antialias: !this.isSoftwareGl,
      powerPreference: 'high-performance',
    });
    this.renderer.outputColorSpace = THREE.SRGBColorSpace;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.12;
    this.renderer.setPixelRatio(this.isSoftwareGl ? 1 : Math.min(window.devicePixelRatio, 2));
    this.renderer.shadowMap.enabled = !this.isSoftwareGl;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.renderer.setSize(container.clientWidth || window.innerWidth, container.clientHeight || window.innerHeight);
    container.appendChild(this.renderer.domElement);

    // Scene & Atmosphere
    this.scene = new THREE.Scene();
    this.scene.background = new THREE.Color('#090d14');
    this.scene.fog = new THREE.FogExp2('#090d14', 0.017);

    // Studio environment map for realistic PBR metals & crystals
    const pmrem = new THREE.PMREMGenerator(this.renderer);
    this.scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
    pmrem.dispose();

    // Camera
    const aspect = (container.clientWidth || window.innerWidth) / Math.max(1, container.clientHeight || window.innerHeight);
    this.camera = new THREE.PerspectiveCamera(50, aspect, 0.2, 180);
    this.camera.position.set(18, 16.5, 18);
    this.camera.lookAt(0, -1.8, 0);

    // Shared geometries
    this.voxelGeo = new THREE.BoxGeometry(VOXEL_SIZE - 0.1, VOXEL_SIZE - 0.1, VOXEL_SIZE - 0.1);
    this.debrisGeo = new THREE.BoxGeometry(0.28, 0.28, 0.28);
    this.orbGeo = new THREE.OctahedronGeometry(0.26, 0);
    this.projGeo = new THREE.SphereGeometry(0.36, 12, 10);
    this.beamGeo = new THREE.CylinderGeometry(0.08, 0.1, 1, 8, 1, true);
    this.shadowTex = createContactShadowTexture();

    this.setupLighting();
    this.buildArena();
    this.buildPlayer();
    this.buildBoss();

    this.scene.add(this.voxelGroup);
    this.scene.add(this.fxGroup);
    this.scene.add(this.dronesGroup);

    this.rebuildGrid(this.save.bossTier);
    this.syncStats(true);
    this.rebuildDrones();

    if (!this.isSoftwareGl) {
      this.renderer.compile(this.scene, this.camera);
    }

    this.bindEvents();
    this.resizeObserver = new ResizeObserver(() => this.handleResize());
    this.resizeObserver.observe(this.container);

    this.emitHud();
    this.clock.start();
    this.tick();
  }

  private setupLighting() {
    // Cool hemisphere sky/ground fill
    const hemi = new THREE.HemisphereLight('#78a6d8', '#141923', 0.85);
    this.scene.add(hemi);

    // Warm key directional light
    const key = new THREE.DirectionalLight('#f6e8d5', 1.65);
    key.position.set(14, 24, 12);
    if (!this.isSoftwareGl) {
      key.castShadow = true;
      key.shadow.mapSize.width = 1024;
      key.shadow.mapSize.height = 1024;
      key.shadow.camera.left = -20;
      key.shadow.camera.right = 20;
      key.shadow.camera.top = 20;
      key.shadow.camera.bottom = -20;
      key.shadow.camera.near = 2;
      key.shadow.camera.far = 60;
      key.shadow.bias = -0.0005;
      key.shadow.normalBias = 0.02;
    }
    this.scene.add(key);

    // Crisp cyan rim backlight
    const rim = new THREE.DirectionalLight('#1bb9e8', 0.9);
    rim.position.set(-16, 12, -16);
    this.scene.add(rim);

    // Subtle deep pit amber glow
    const coreGlow = new THREE.PointLight('#f59e0b', 1.6, 26, 1.5);
    coreGlow.position.set(0, -GRID_DEPTH * VOXEL_SIZE + 0.5, 0);
    this.scene.add(coreGlow);
  }

  private buildArena() {
    // Extended subterranean floor stretching into fog
    const abyssMat = new THREE.MeshStandardMaterial({
      color: '#0a0f18',
      roughness: 0.95,
      metalness: 0.12,
    });
    const abyssFloor = new THREE.Mesh(new THREE.CircleGeometry(75, 48), abyssMat);
    abyssFloor.rotation.x = -Math.PI / 2;
    abyssFloor.position.y = -GRID_DEPTH * VOXEL_SIZE - 1.3;
    this.scene.add(abyssFloor);

    // Main circular mining deck foundation
    const deckMat = new THREE.MeshStandardMaterial({
      color: '#111a28',
      roughness: 0.72,
      metalness: 0.42,
    });
    const deck = new THREE.Mesh(new THREE.CylinderGeometry(16.8, 19.2, 1.2, 16), deckMat);
    deck.position.y = -GRID_DEPTH * VOXEL_SIZE - 0.7;
    deck.receiveShadow = true;
    this.scene.add(deck);

    // Outer industrial perimeter apron
    const rimMat = new THREE.MeshStandardMaterial({
      color: '#1a2538',
      roughness: 0.48,
      metalness: 0.72,
      emissive: '#06b6d4',
      emissiveIntensity: 0.42,
    });
    const rimRing = new THREE.Mesh(new THREE.TorusGeometry(11.35, 0.24, 8, 36), rimMat);
    rimRing.rotation.x = Math.PI / 2;
    rimRing.position.y = 0.08;
    this.scene.add(rimRing);

    // Perimeter industrial pylons for spatial framing
    const pylonMat = new THREE.MeshStandardMaterial({
      color: '#1d2738',
      roughness: 0.5,
      metalness: 0.78,
    });
    const capMat = new THREE.MeshStandardMaterial({
      color: '#22d3ee',
      emissive: '#06b6d4',
      emissiveIntensity: 1.5,
      roughness: 0.2,
    });
    for (let i = 0; i < 8; i++) {
      const ang = (Math.PI * 2 * i) / 8 + Math.PI / 8;
      const dist = 15.2;
      const px = Math.cos(ang) * dist;
      const pz = Math.sin(ang) * dist;
      const pylon = new THREE.Group();
      const base = new THREE.Mesh(new THREE.BoxGeometry(1.1, 2.2, 1.1), pylonMat);
      base.position.y = 0.4;
      const cap = new THREE.Mesh(new THREE.BoxGeometry(0.6, 0.24, 0.6), capMat);
      cap.position.y = 1.62;
      pylon.add(base, cap);
      pylon.position.set(px, -0.5, pz);
      pylon.lookAt(0, -0.5, 0);
      this.scene.add(pylon);
    }

    // Safe spawn pad at North (-Z)
    const padGroup = new THREE.Group();
    const padBase = new THREE.Mesh(
      new THREE.CylinderGeometry(2.4, 2.8, 0.28, 8),
      new THREE.MeshStandardMaterial({
        color: '#152538',
        roughness: 0.45,
        metalness: 0.65,
      })
    );
    const padGlow = new THREE.Mesh(
      new THREE.TorusGeometry(2.05, 0.08, 6, 8),
      new THREE.MeshStandardMaterial({
        color: '#22d3ee',
        emissive: '#22d3ee',
        emissiveIntensity: 1.8,
        roughness: 0.2,
      })
    );
    padGlow.rotation.x = Math.PI / 2;
    padGlow.position.y = 0.16;
    padGroup.add(padBase, padGlow);
    padGroup.position.set(SAFE_SPAWN.x, 0.14, SAFE_SPAWN.z);
    this.scene.add(padGroup);

    // Subtle ground aim reticle
    this.aimMarker = new THREE.Mesh(
      new THREE.RingGeometry(0.32, 0.45, 24),
      new THREE.MeshBasicMaterial({
        color: '#22d3ee',
        transparent: true,
        opacity: 0.65,
        side: THREE.DoubleSide,
        depthWrite: false,
      })
    );
    this.aimMarker.rotation.x = -Math.PI / 2;
    this.aimMarker.visible = false;
    this.scene.add(this.aimMarker);
  }

  private buildPlayer() {
    this.playerGroup.position.copy(this.playerPos);

    // Soft contact shadow directly underneath
    const shadowPlane = new THREE.Mesh(
      new THREE.PlaneGeometry(2.4, 2.4),
      new THREE.MeshBasicMaterial({
        map: this.shadowTex,
        transparent: true,
        depthWrite: false,
        opacity: 0.5,
      })
    );
    shadowPlane.rotation.x = -Math.PI / 2;
    shadowPlane.position.y = -1.05;
    this.playerGroup.add(shadowPlane);

    // Main metallic chassis
    this.playerHullMat = new THREE.MeshStandardMaterial({
      color: '#dce7f3',
      roughness: 0.3,
      metalness: 0.78,
    });
    const darkMetalMat = new THREE.MeshStandardMaterial({
      color: '#1f2b3d',
      roughness: 0.45,
      metalness: 0.85,
    });
    const visorMat = new THREE.MeshStandardMaterial({
      color: '#22d3ee',
      emissive: '#06b6d4',
      emissiveIntensity: 2.0,
      roughness: 0.12,
      metalness: 0.35,
    });
    const thrusterMat = new THREE.MeshStandardMaterial({
      color: '#f59e0b',
      emissive: '#f59e0b',
      emissiveIntensity: 1.8,
      roughness: 0.2,
    });

    const chassis = new THREE.Mesh(new THREE.BoxGeometry(1.12, 0.52, 1.32), this.playerHullMat);
    chassis.position.y = 0.4;
    chassis.castShadow = !this.isSoftwareGl;

    const topPlate = new THREE.Mesh(new THREE.BoxGeometry(0.76, 0.2, 0.82), darkMetalMat);
    topPlate.position.set(0, 0.72, -0.05);

    const visor = new THREE.Mesh(new THREE.SphereGeometry(0.34, 16, 12), visorMat);
    visor.scale.set(1.0, 0.68, 1.0);
    visor.position.set(0, 0.78, 0.12);

    // Side thruster pods
    const podL = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.34, 0.9), darkMetalMat);
    podL.position.set(-0.7, 0.38, -0.05);
    const podR = podL.clone();
    podR.position.x = 0.7;

    const glowL = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.12, 0.16, 8), thrusterMat);
    glowL.rotation.x = Math.PI / 2;
    glowL.position.set(-0.7, 0.36, -0.56);
    const glowR = glowL.clone();
    glowR.position.x = 0.7;

    // Front laser barrel + collar (pointing +Z in local space)
    const barrel = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.16, 0.86, 10), darkMetalMat);
    barrel.rotation.x = Math.PI / 2;
    barrel.position.set(0, 0.38, 0.86);

    const muzzleCollar = new THREE.Mesh(new THREE.TorusGeometry(0.14, 0.035, 6, 12), visorMat);
    muzzleCollar.position.set(0, 0.38, 1.24);

    // Hovering antigravity ring
    this.playerRing = new THREE.Mesh(new THREE.TorusGeometry(0.76, 0.065, 8, 24), visorMat);
    this.playerRing.rotation.x = Math.PI / 2;
    this.playerRing.position.y = 0.08;

    this.playerVisual.add(chassis, topPlate, visor, podL, podR, glowL, glowR, barrel, muzzleCollar, this.playerRing);
    this.playerGroup.add(this.playerVisual);
    this.scene.add(this.playerGroup);

    // Player Laser Beam
    const laserMat = new THREE.MeshBasicMaterial({
      color: '#22d3ee',
      transparent: true,
      opacity: 0.92,
      blending: THREE.AdditiveBlending,
      depthWrite: false,
    });
    this.playerLaser = new THREE.Mesh(this.beamGeo, laserMat);
    this.playerLaser.visible = false;
    this.scene.add(this.playerLaser);
  }

  private buildBoss() {
    this.bossCoreMat = new THREE.MeshStandardMaterial({
      color: '#f43f5e',
      emissive: '#fb7185',
      emissiveIntensity: 1.9,
      roughness: 0.2,
      metalness: 0.55,
      flatShading: true,
    });
    this.bossCore = new THREE.Mesh(new THREE.IcosahedronGeometry(1.42, 0), this.bossCoreMat);

    this.bossRingA = new THREE.Mesh(
      new THREE.TorusGeometry(2.35, 0.18, 6, 18),
      new THREE.MeshStandardMaterial({
        color: '#263042',
        emissive: '#f59e0b',
        emissiveIntensity: 1.15,
        roughness: 0.28,
        metalness: 0.85,
      })
    );

    this.bossRingB = new THREE.Mesh(
      new THREE.TorusGeometry(3.05, 0.12, 6, 12),
      new THREE.MeshStandardMaterial({
        color: '#171d29',
        emissive: '#ef4444',
        emissiveIntensity: 1.25,
        roughness: 0.34,
        metalness: 0.8,
      })
    );

    // 4 floating geometric shards around core
    const shardMat = new THREE.MeshStandardMaterial({
      color: '#fb7185',
      emissive: '#e11d48',
      emissiveIntensity: 1.1,
      roughness: 0.25,
      metalness: 0.7,
    });
    for (let i = 0; i < 4; i++) {
      const ang = (Math.PI * 2 * i) / 4;
      const shard = new THREE.Mesh(new THREE.OctahedronGeometry(0.42, 0), shardMat);
      shard.position.set(Math.cos(ang) * 2.0, 0, Math.sin(ang) * 2.0);
      this.bossRingA.add(shard);
    }

    this.bossGroup.add(this.bossCore, this.bossRingA, this.bossRingB);
    this.bossGroup.visible = false;
    this.scene.add(this.bossGroup);

    // Red ground telegraph disc
    this.bossTelegraph = new THREE.Mesh(
      new THREE.RingGeometry(0.4, 4.6, 32),
      new THREE.MeshBasicMaterial({
        color: '#ef4444',
        transparent: true,
        opacity: 0.42,
        side: THREE.DoubleSide,
        depthWrite: false,
      })
    );
    this.bossTelegraph.rotation.x = -Math.PI / 2;
    this.bossTelegraph.position.y = 0.22;
    this.bossTelegraph.visible = false;
    this.scene.add(this.bossTelegraph);
  }

  private rebuildGrid(tier: number) {
    for (const v of this.voxels.values()) {
      this.voxelGroup.remove(v.mesh);
      v.mat.dispose();
    }
    this.voxels.clear();
    this.voxelMeshes.length = 0;

    const halfX = (GRID_X - 1) * 0.5;
    const halfZ = (GRID_Z - 1) * 0.5;

    for (let gx = 0; gx < GRID_X; gx++) {
      for (let gz = 0; gz < GRID_Z; gz++) {
        for (let gy = 0; gy < GRID_DEPTH; gy++) {
          const def = pickBlockForDepth(gy, tier);
          const mat = new THREE.MeshStandardMaterial({
            color: def.color,
            emissive: def.emissive,
            emissiveIntensity: def.emissionEnergy,
            roughness: def.roughness,
            metalness: def.metallic,
          });
          const mesh = new THREE.Mesh(this.voxelGeo, mat);
          const bx = (gx - halfX) * VOXEL_SIZE;
          const by = -gy * VOXEL_SIZE - 0.88;
          const bz = (gz - halfZ) * VOXEL_SIZE;
          mesh.position.set(bx, by, bz);
          mesh.castShadow = !this.isSoftwareGl && gy === 0;
          mesh.receiveShadow = !this.isSoftwareGl;

          const key = `${gx},${gy},${gz}`;
          const entry: VoxelEntry = {
            key,
            gx,
            gy,
            gz,
            mesh,
            mat,
            basePos: new THREE.Vector3(bx, by, bz),
            baseColor: new THREE.Color(def.color),
            emissiveColor: new THREE.Color(def.emissive),
            baseEmissive: def.emissionEnergy,
            hp: def.maxHp,
            maxHp: def.maxHp,
            value: def.value,
            charge: def.charge,
            layer: def.layer,
            shakeTimer: 0,
            hitFlash: 0,
          };
          mesh.userData.voxelKey = key;
          this.voxels.set(key, entry);
          this.voxelMeshes.push(mesh);
          this.voxelGroup.add(mesh);
        }
      }
    }
  }

  private rebuildDrones() {
    for (const d of this.drones) {
      this.dronesGroup.remove(d.group);
      this.scene.remove(d.laser);
    }
    this.drones.length = 0;

    const count = computeStats(this.save).droneCount;
    for (let i = 0; i < count; i++) {
      const g = new THREE.Group();
      const core = new THREE.Mesh(
        new THREE.OctahedronGeometry(0.36, 0),
        new THREE.MeshStandardMaterial({
          color: '#1e293b',
          emissive: '#38bdf8',
          emissiveIntensity: 1.5,
          roughness: 0.25,
          metalness: 0.85,
        })
      );
      const ring = new THREE.Mesh(
        new THREE.TorusGeometry(0.46, 0.045, 6, 16),
        new THREE.MeshStandardMaterial({
          color: '#22d3ee',
          emissive: '#06b6d4',
          emissiveIntensity: 1.4,
          roughness: 0.2,
        })
      );
      ring.rotation.x = Math.PI / 2;
      g.add(core, ring);
      g.position.copy(this.playerPos).add(new THREE.Vector3(2.2, 0.8, 0));
      this.dronesGroup.add(g);

      const laser = new THREE.Mesh(
        this.beamGeo,
        new THREE.MeshBasicMaterial({
          color: '#38bdf8',
          transparent: true,
          opacity: 0.8,
          blending: THREE.AdditiveBlending,
          depthWrite: false,
        })
      );
      laser.visible = false;
      this.scene.add(laser);

      this.drones.push({
        group: g,
        core,
        laser,
        angle: (Math.PI * 2 * i) / Math.max(1, count),
        index: i,
        target: null,
        retargetTimer: 0,
      });
    }
  }

  private damageVoxel(v: VoxelEntry, amount: number, blastRadius: number, blastDamage: number, showNum: boolean) {
    if (!this.voxels.has(v.key)) return;
    v.hp -= amount;
    v.shakeTimer = 0.14;
    v.hitFlash = 0.11;

    if (showNum && this.dmgNumberCooldown <= 0 && amount >= 2) {
      this.spawnFloat(v.basePos.x, v.basePos.y + 1.0, v.basePos.z, `-${Math.max(1, Math.round(amount * 10))}`, '#' + v.emissiveColor.getHexString());
      this.dmgNumberCooldown = 0.11;
    }

    if (v.hp <= 0) {
      this.breakVoxel(v, blastRadius, blastDamage);
      return;
    }

    const ratio = Math.max(0, Math.min(1, v.hp / v.maxHp));
    v.mesh.scale.setScalar(0.84 + ratio * 0.16);
    _colTmp.copy(v.baseColor).lerp(_colDark, (1 - ratio) * 0.45);
    v.mat.color.copy(_colTmp);
    if (Math.random() < 0.22) this.audio.playMineHit(v.layer);
  }

  private breakVoxel(v: VoxelEntry, blastRadius: number, blastDamage: number) {
    if (!this.voxels.has(v.key)) return;
    this.voxels.delete(v.key);
    this.voxelGroup.remove(v.mesh);
    const idx = this.voxelMeshes.indexOf(v.mesh);
    if (idx >= 0) this.voxelMeshes.splice(idx, 1);

    const pos = v.basePos.clone();
    const color = v.baseColor.clone();
    const emissive = v.emissiveColor.clone();
    v.mat.dispose();

    this.spawnDebris(pos, color, emissive, 7, 7.5);
    this.spawnOrb(pos.x, pos.y + 0.5, pos.z, v.value, emissive);
    this.audio.playBlockBreak(v.layer);
    this.save.totalMinedBlocks += 1;
    this.save.bossCharge = Math.min(100, this.save.bossCharge + v.charge);
    this.markDirty();
    this.shakeStrength = Math.max(this.shakeStrength, 0.16);
    this.spawnFloat(pos.x, pos.y + 1.2, pos.z, `+${Math.round(v.value * this.save.bossMultiplier)}`, '#' + emissive.getHexString());

    if (blastRadius > 0.1 && blastDamage > 0.1) {
      this.audio.playExplosion();
      this.shakeStrength = Math.max(this.shakeStrength, 0.32);
      const snapshot = Array.from(this.voxels.values());
      for (const other of snapshot) {
        if (other.basePos.distanceTo(pos) <= blastRadius) {
          this.damageVoxel(other, blastDamage, 0, 0, false);
        }
      }
    }

    if (this.voxels.size <= 14) {
      this.rebuildGrid(this.save.bossTier);
    }
  }

  private spawnDebris(pos: THREE.Vector3, baseColor: THREE.Color, emissive: THREE.Color, count: number, speed: number) {
    if (this.debris.length > 90) return;
    for (let i = 0; i < count; i++) {
      const mat = new THREE.MeshStandardMaterial({
        color: baseColor,
        emissive,
        emissiveIntensity: 0.9,
        roughness: 0.45,
      });
      const mesh = new THREE.Mesh(this.debrisGeo, mat);
      mesh.position.set(
        pos.x + (Math.random() - 0.5) * 0.6,
        pos.y + Math.random() * 0.5,
        pos.z + (Math.random() - 0.5) * 0.6
      );
      const maxLife = 0.4 + Math.random() * 0.38;
      this.fxGroup.add(mesh);
      this.debris.push({
        mesh,
        vel: new THREE.Vector3(
          (Math.random() - 0.5) * speed * 1.4,
          3.2 + Math.random() * speed * 0.7,
          (Math.random() - 0.5) * speed * 1.4
        ),
        rot: new THREE.Vector3(Math.random() * 8 - 4, Math.random() * 8 - 4, Math.random() * 8 - 4),
        life: maxLife,
        maxLife,
      });
    }
  }

  private spawnOrb(x: number, y: number, z: number, value: number, color: THREE.Color) {
    const mat = new THREE.MeshStandardMaterial({
      color,
      emissive: color,
      emissiveIntensity: 1.9,
      roughness: 0.2,
    });
    const mesh = new THREE.Mesh(this.orbGeo, mat);
    mesh.position.set(x, y, z);
    this.fxGroup.add(mesh);
    this.orbs.push({
      mesh,
      value,
      vel: new THREE.Vector3((Math.random() - 0.5) * 3.5, 4.4, (Math.random() - 0.5) * 3.5),
      age: 0,
    });
  }

  private spawnFloat(x: number, y: number, z: number, text: string, color: string) {
    if (this.floatPool.length >= 24) return;
    const el = document.createElement('div');
    el.textContent = text;
    el.style.position = 'absolute';
    el.style.left = '0';
    el.style.top = '0';
    el.style.color = color === '#000000' ? '#e2e8f0' : color;
    el.style.fontFamily = 'var(--font-mono)';
    el.style.fontWeight = '600';
    el.style.fontSize = '13px';
    el.style.pointerEvents = 'none';
    el.style.textShadow = '0 1px 4px rgba(0,0,0,0.85)';
    el.style.willChange = 'transform, opacity';
    this.floatLayer.appendChild(el);
    this.floatPool.push({
      el,
      pos: new THREE.Vector3(x, y, z),
      vel: new THREE.Vector3((Math.random() - 0.5) * 0.7, 2.2, 0),
      life: 0.65,
      maxLife: 0.65,
    });
  }

  private positionBeam(mesh: THREE.Mesh, from: THREE.Vector3, to: THREE.Vector3) {
    _vecA.subVectors(to, from);
    const len = _vecA.length();
    if (len < 0.08) {
      mesh.visible = false;
      return;
    }
    mesh.visible = true;
    mesh.position.addVectors(from, to).multiplyScalar(0.5);
    _vecA.normalize();
    _quat.setFromUnitVectors(_upVec, _vecA);
    mesh.quaternion.copy(_quat);
    mesh.scale.set(1, len, 1);
  }

  private findNearestVoxel(origin: THREE.Vector3, maxDist: number): VoxelEntry | null {
    let best: VoxelEntry | null = null;
    let bestD2 = maxDist * maxDist;
    for (const v of this.voxels.values()) {
      const d2 = origin.distanceToSquared(v.basePos);
      if (d2 < bestD2) {
        bestD2 = d2;
        best = v;
      }
    }
    return best;
  }

  private updatePlayer(dt: number) {
    const stats = computeStats(this.save);

    this.playerVisual.position.y = Math.sin(performance.now() * 0.005) * 0.12;
    this.playerRing.rotation.z += dt * 2.2;

    if (this.invulnTimer > 0) this.invulnTimer = Math.max(0, this.invulnTimer - dt);
    if (this.dashCooldown > 0) this.dashCooldown = Math.max(0, this.dashCooldown - dt);
    if (this.hurtFlash > 0) {
      this.hurtFlash = Math.max(0, this.hurtFlash - dt);
      _colTmp.set('#ef4444').lerp(new THREE.Color('#dce7f3'), 1 - this.hurtFlash / 0.2);
      this.playerHullMat.color.copy(_colTmp);
    }

    if (!this.playing || this.modalOpen) {
      this.playerLaser.visible = false;
      this.aimMarker.visible = false;
      this.audio.setLaserActive(false);
      return;
    }

    if (this.hp < this.maxHp) {
      this.hp = Math.min(this.maxHp, this.hp + stats.hpRegen * dt);
    }

    let ix = 0;
    let iz = 0;
    if (this.keys.has('KeyA') || this.keys.has('ArrowLeft')) ix -= 1;
    if (this.keys.has('KeyD') || this.keys.has('ArrowRight')) ix += 1;
    if (this.keys.has('KeyW') || this.keys.has('ArrowUp')) iz -= 1;
    if (this.keys.has('KeyS') || this.keys.has('ArrowDown')) iz += 1;
    _vecA.set(ix, 0, iz);
    if (_vecA.lengthSq() > 0) _vecA.normalize();

    if (this.dashTimer > 0) {
      this.dashTimer = Math.max(0, this.dashTimer - dt);
      this.playerVel.copy(this.dashDir).multiplyScalar(stats.dashSpeed);
    } else {
      const k = Math.min(1, dt * 12);
      this.playerVel.x = THREE.MathUtils.lerp(this.playerVel.x, _vecA.x * 11.2, k);
      this.playerVel.z = THREE.MathUtils.lerp(this.playerVel.z, _vecA.z * 11.2, k);
    }

    this.playerPos.x = THREE.MathUtils.clamp(this.playerPos.x + this.playerVel.x * dt, -ARENA_LIMIT, ARENA_LIMIT);
    this.playerPos.z = THREE.MathUtils.clamp(this.playerPos.z + this.playerVel.z * dt, -ARENA_LIMIT, ARENA_LIMIT);
    this.playerGroup.position.copy(this.playerPos);

    // Raycast mouse aim onto ground plane
    this.raycaster.setFromCamera(this.pointerNdc, this.camera);
    if (this.raycaster.ray.intersectPlane(_plane, this.aimPoint)) {
      this.aimMarker.visible = true;
      this.aimMarker.position.set(this.aimPoint.x, 0.25, this.aimPoint.z);
      const dx = this.aimPoint.x - this.playerPos.x;
      const dz = this.aimPoint.z - this.playerPos.z;
      if (dx * dx + dz * dz > 0.04) {
        this.playerVisual.rotation.y = Math.atan2(dx, dz);
      }
    }

    // Laser beam firing
    this.audio.setLaserActive(this.pointerDown);
    if (!this.pointerDown) {
      this.playerLaser.visible = false;
      return;
    }

    const yaw = this.playerVisual.rotation.y;
    _vecB.set(
      this.playerPos.x + Math.sin(yaw) * 1.15,
      this.playerPos.y + 0.38,
      this.playerPos.z + Math.cos(yaw) * 1.15
    );
    _vecC.copy(this.aimPoint).sub(_vecB);
    if (_vecC.lengthSq() < 0.01) _vecC.set(Math.sin(yaw), 0, Math.cos(yaw));
    _vecC.normalize();

    this.raycaster.set(_vecB, _vecC);
    this.raycaster.far = stats.laserRange;

    let hitEnd = _vecA.copy(_vecB).addScaledVector(_vecC, stats.laserRange);

    if (this.bossActive) {
      const bossHits = this.raycaster.intersectObject(this.bossCore, false);
      if (bossHits.length > 0) {
        hitEnd.copy(bossHits[0].point);
        this.damageBoss(stats.laserDps * dt);
        this.shakeStrength = Math.max(this.shakeStrength, 0.08);
        this.positionBeam(this.playerLaser, _vecB, hitEnd);
        return;
      }
    }

    const hits = this.raycaster.intersectObjects(this.voxelMeshes, false);
    if (hits.length > 0) {
      const hit = hits[0];
      hitEnd.copy(hit.point);
      const key = hit.object.userData.voxelKey as string;
      const v = this.voxels.get(key);
      if (v) {
        this.damageVoxel(v, stats.laserDps * dt, stats.blastRadius, stats.blastDamage, true);
        this.shakeStrength = Math.max(this.shakeStrength, 0.05);
      }
    }
    this.positionBeam(this.playerLaser, _vecB, hitEnd);
  }

  private updateDrones(dt: number) {
    const stats = computeStats(this.save);
    for (const d of this.drones) {
      d.angle += dt * (stats.droneSpeed * 0.38);
      const rad = 2.5 + (d.index % 2) * 0.85;
      _vecA.set(
        this.playerPos.x + Math.cos(d.angle) * rad,
        this.playerPos.y + 0.9 + Math.sin(d.angle * 2) * 0.25,
        this.playerPos.z + Math.sin(d.angle) * rad
      );
      d.group.position.lerp(_vecA, Math.min(1, dt * 6.5));
      d.core.rotation.y += dt * 2.4;

      if (!this.playing) {
        d.laser.visible = false;
        continue;
      }

      d.retargetTimer -= dt;
      if (!d.target || !this.voxels.has(d.target.key) || d.retargetTimer <= 0) {
        d.target = this.findNearestVoxel(d.group.position, 15);
        d.retargetTimer = 0.45;
      }

      if (d.target && this.voxels.has(d.target.key)) {
        this.positionBeam(d.laser, d.group.position, d.target.basePos);
        this.damageVoxel(d.target, stats.droneDps * dt, 0, 0, false);
      } else {
        d.laser.visible = false;
      }
    }
  }

  private updateWorldFx(dt: number) {
    const stats = computeStats(this.save);

    for (const v of this.voxels.values()) {
      if (v.shakeTimer > 0) {
        v.shakeTimer = Math.max(0, v.shakeTimer - dt);
        v.mesh.position.set(
          v.basePos.x + (Math.random() - 0.5) * 0.14,
          v.basePos.y + (Math.random() - 0.5) * 0.08,
          v.basePos.z + (Math.random() - 0.5) * 0.14
        );
      } else {
        v.mesh.position.copy(v.basePos);
      }
      if (v.hitFlash > 0) {
        v.hitFlash = Math.max(0, v.hitFlash - dt);
        v.mat.emissiveIntensity = v.baseEmissive + 2.4 * (v.hitFlash / 0.11);
      } else {
        v.mat.emissiveIntensity = v.baseEmissive;
      }
    }

    // Orbs with magnet pull towards player or nearest drone
    for (let i = this.orbs.length - 1; i >= 0; i--) {
      const o = this.orbs[i];
      o.age += dt;
      let target = this.playerPos;
      let bestDist = o.mesh.position.distanceTo(this.playerPos);
      for (const d of this.drones) {
        const dd = o.mesh.position.distanceTo(d.group.position);
        if (dd < bestDist) {
          bestDist = dd;
          target = d.group.position;
        }
      }
      if (bestDist <= stats.magnetRange && o.age > 0.12) {
        _vecA.subVectors(target, o.mesh.position).normalize().multiplyScalar(19);
        o.vel.lerp(_vecA, Math.min(1, dt * 10));
      } else {
        o.vel.y -= 13.5 * dt;
        if (o.mesh.position.y < 0.35) {
          o.mesh.position.y = 0.35;
          o.vel.y = Math.abs(o.vel.y) * 0.32;
          o.vel.x *= 0.9;
          o.vel.z *= 0.9;
        }
      }
      o.mesh.position.addScaledVector(o.vel, dt);
      o.mesh.rotation.y += dt * 3;
      if (bestDist < 1.25) {
        this.save.ore += Math.round(o.value * this.save.bossMultiplier);
        this.markDirty();
        this.audio.playPickup();
        this.fxGroup.remove(o.mesh);
        (o.mesh.material as THREE.Material).dispose();
        this.orbs.splice(i, 1);
      }
    }

    // Debris particles
    for (let i = this.debris.length - 1; i >= 0; i--) {
      const d = this.debris[i];
      d.life -= dt;
      if (d.life <= 0) {
        this.fxGroup.remove(d.mesh);
        (d.mesh.material as THREE.Material).dispose();
        this.debris.splice(i, 1);
        continue;
      }
      d.vel.y -= 19 * dt;
      d.mesh.position.addScaledVector(d.vel, dt);
      d.mesh.rotation.x += d.rot.x * dt;
      d.mesh.rotation.y += d.rot.y * dt;
      d.mesh.scale.setScalar((d.life / d.maxLife) * 0.95);
    }

    // Floating damage numbers projected to DOM
    const w = this.container.clientWidth || window.innerWidth;
    const h = this.container.clientHeight || window.innerHeight;
    for (let i = this.floatPool.length - 1; i >= 0; i--) {
      const f = this.floatPool[i];
      f.life -= dt;
      if (f.life <= 0) {
        f.el.remove();
        this.floatPool.splice(i, 1);
        continue;
      }
      f.pos.addScaledVector(f.vel, dt);
      _vecA.copy(f.pos).project(this.camera);
      const sx = (_vecA.x * 0.5 + 0.5) * w;
      const sy = (-_vecA.y * 0.5 + 0.5) * h;
      f.el.style.transform = `translate3d(${sx}px, ${sy}px, 0) translate(-50%, -50%)`;
      f.el.style.opacity = String(f.life / f.maxLife);
    }
  }

  private damageBoss(amount: number) {
    if (!this.bossActive) return;
    this.bossHp = Math.max(0, this.bossHp - amount);
    this.bossHurtFlash = 0.12;
    if (this.dmgNumberCooldown <= 0 && amount >= 2) {
      this.spawnFloat(
        this.bossGroup.position.x,
        this.bossGroup.position.y + 2.2,
        this.bossGroup.position.z,
        `-${Math.round(amount * 10)}`,
        '#fb7185'
      );
      this.dmgNumberCooldown = 0.12;
    }
    if (this.bossHp <= 0) {
      const dp = this.bossGroup.position.clone();
      this.spawnDebris(dp, new THREE.Color('#f59e0b'), new THREE.Color('#f59e0b'), 28, 12);
      this.spawnDebris(dp, new THREE.Color('#f43f5e'), new THREE.Color('#fb7185'), 22, 10);
      this.audio.playBossDefeat();
      this.shakeStrength = 0.9;
      this.despawnBoss();
      this.save.bossTier += 1;
      this.save.bossMultiplier = Math.round(this.save.bossMultiplier * 1.35 * 100) / 100;
      this.save.bossCharge = 0;
      this.persistSave();
      this.syncStats(true);
      this.rebuildGrid(this.save.bossTier);
    }
  }

  private updateBoss(dt: number) {
    if (!this.bossActive) return;
    const now = performance.now() * 0.001;
    this.bossCore.rotation.y += dt * 1.1;
    this.bossRingA.rotation.x += dt * 1.5;
    this.bossRingA.rotation.z += dt * 0.85;
    this.bossRingB.rotation.y -= dt * 1.8;
    this.bossRingB.rotation.x -= dt * 0.65;

    if (this.bossHurtFlash > 0) {
      this.bossHurtFlash = Math.max(0, this.bossHurtFlash - dt);
      _colTmp.copy(_colWhite).lerp(new THREE.Color('#fb7185'), 1 - this.bossHurtFlash / 0.12);
      this.bossCoreMat.emissive.copy(_colTmp);
    }

    this.bossStateTimer -= dt;
    if (this.bossState === 'idle') {
      _vecA.set(Math.sin(now * 1.2) * 5.2, 2.8 + Math.sin(now * 3) * 0.35, Math.cos(now * 1.0) * 4.2);
      this.bossGroup.position.lerp(_vecA, Math.min(1, dt * 2.4));
      if (this.bossStateTimer <= 0) {
        this.bossCycle = (this.bossCycle + 1) % 3;
        if (this.bossCycle === 0) {
          this.bossState = 'slam';
          this.bossTargetPos.set(this.playerPos.x, 0.25, this.playerPos.z);
          this.bossTelegraph.visible = true;
          this.bossStateTimer = 1.05;
          this.audio.playBossTelegraph();
        } else if (this.bossCycle === 1) {
          this.bossState = 'ring';
          this.spawnBossProjectiles(8 + Math.min(8, this.bossTier * 2));
          this.bossStateTimer = 0.9;
          this.audio.playBossTelegraph();
        } else {
          this.bossState = 'charge';
          this.bossTargetPos.set(this.playerPos.x, 2.1, this.playerPos.z);
          this.bossStateTimer = 0.95;
          this.audio.playDash();
        }
      }
    } else if (this.bossState === 'slam') {
      this.bossTelegraph.position.set(this.bossTargetPos.x, 0.25, this.bossTargetPos.z);
      const pulse = 0.85 + Math.abs(Math.sin(now * 14)) * 0.2;
      this.bossTelegraph.scale.setScalar(pulse);
      _vecA.set(this.bossTargetPos.x, 5.2, this.bossTargetPos.z);
      this.bossGroup.position.lerp(_vecA, Math.min(1, dt * 5));
      if (this.bossStateTimer <= 0) {
        this.bossTelegraph.visible = false;
        this.bossGroup.position.set(this.bossTargetPos.x, 1.8, this.bossTargetPos.z);
        this.audio.playExplosion();
        this.shakeStrength = Math.max(this.shakeStrength, 0.55);
        this.spawnDebris(this.bossTargetPos, new THREE.Color('#ef4444'), new THREE.Color('#ef4444'), 16, 9);
        if (this.playerPos.distanceTo(this.bossTargetPos) < 4.9) {
          this.damagePlayer(20 + (this.bossTier - 1) * 6);
        }
        this.bossState = 'idle';
        this.bossStateTimer = Math.max(0.95, 1.5 - (this.bossTier - 1) * 0.1);
      }
    } else if (this.bossState === 'charge') {
      _vecA.subVectors(this.bossTargetPos, this.bossGroup.position);
      _vecA.y = 0;
      if (_vecA.lengthSq() > 0.2) {
        _vecA.normalize();
        this.bossGroup.position.addScaledVector(_vecA, (14 + (this.bossTier - 1) * 1.8) * dt);
      }
      if (this.playerPos.distanceTo(this.bossGroup.position) < 2.6) {
        this.damagePlayer(16 + (this.bossTier - 1) * 5);
      }
      if (this.bossStateTimer <= 0) {
        this.bossState = 'idle';
        this.bossStateTimer = 1.2;
      }
    } else if (this.bossState === 'ring' && this.bossStateTimer <= 0) {
      this.bossState = 'idle';
      this.bossStateTimer = 1.3;
    }

    // Projectiles
    for (let i = this.projectiles.length - 1; i >= 0; i--) {
      const p = this.projectiles[i];
      p.life -= dt;
      if (p.life <= 0) {
        this.fxGroup.remove(p.mesh);
        (p.mesh.material as THREE.Material).dispose();
        this.projectiles.splice(i, 1);
        continue;
      }
      p.mesh.position.addScaledVector(p.vel, dt);
      if (this.playerPos.distanceTo(p.mesh.position) < 1.15) {
        this.damagePlayer(12 + (this.bossTier - 1) * 4);
        this.fxGroup.remove(p.mesh);
        (p.mesh.material as THREE.Material).dispose();
        this.projectiles.splice(i, 1);
      }
    }
  }

  private spawnBossProjectiles(count: number) {
    const spd = 8.4 + (this.bossTier - 1) * 1.1;
    for (let i = 0; i < count; i++) {
      const ang = (Math.PI * 2 * i) / count;
      const dir = new THREE.Vector3(Math.cos(ang), 0, Math.sin(ang));
      const mat = new THREE.MeshStandardMaterial({
        color: '#fb7185',
        emissive: '#ef4444',
        emissiveIntensity: 2.2,
      });
      const mesh = new THREE.Mesh(this.projGeo, mat);
      mesh.position.set(this.bossGroup.position.x + dir.x * 2.2, 1.35, this.bossGroup.position.z + dir.z * 2.2);
      this.fxGroup.add(mesh);
      this.projectiles.push({ mesh, vel: dir.multiplyScalar(spd), life: 3.4 });
    }
  }

  private despawnBoss() {
    this.bossActive = false;
    this.bossGroup.visible = false;
    this.bossTelegraph.visible = false;
    for (const p of this.projectiles) {
      this.fxGroup.remove(p.mesh);
      (p.mesh.material as THREE.Material).dispose();
    }
    this.projectiles.length = 0;
  }

  private damagePlayer(amount: number) {
    if (this.invulnTimer > 0 || !this.playing) return;
    this.hp = Math.max(0, this.hp - amount);
    this.invulnTimer = 0.45;
    this.hurtFlash = 0.2;
    this.shakeStrength = Math.max(this.shakeStrength, 0.4);
    this.audio.playPlayerHit();
    if (this.hp <= 0) {
      // Regra de ouro: nunca apaga upgrades nem minérios.
      this.despawnBoss();
      this.playerPos.copy(SAFE_SPAWN);
      this.playerVel.set(0, 0, 0);
      this.syncStats(true);
      this.shakeStrength = 0.65;
    }
  }

  private updateCamera(dt: number) {
    if (!this.playing) {
      this.orbitTime += dt * 0.2;
      _vecA.set(Math.cos(this.orbitTime) * 20, 15.8, Math.sin(this.orbitTime) * 20);
      _vecB.set(0, -1.6, 0);
    } else {
      _vecA.set(this.playerPos.x, this.playerPos.y + 17.5, this.playerPos.z + 15.5);
      _vecB.set(this.playerPos.x, this.playerPos.y - 0.6, this.playerPos.z - 1.0);
    }

    this.camera.position.lerp(_vecA, Math.min(1, dt * 6));
    if (this.shakeStrength > 0.002) {
      this.camera.position.x += (Math.random() - 0.5) * this.shakeStrength * 1.6;
      this.camera.position.y += (Math.random() - 0.5) * this.shakeStrength * 1.4;
      this.shakeStrength = Math.max(0, this.shakeStrength - dt * 2.4);
    }
    this.camera.lookAt(_vecB);
  }

  private afterDraw(cb: () => void) {
    const gl = this.renderer.getContext() as WebGL2RenderingContext;
    const sync = gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0);
    gl.flush();
    const poll = () => {
      if (this.disposed) {
        if (sync) gl.deleteSync(sync);
        return;
      }
      const state = sync && gl.getSyncParameter(sync, gl.SYNC_STATUS);
      if (state === gl.UNSIGNALED) {
        this.frameId = window.setTimeout(poll, 5);
      } else {
        if (sync) gl.deleteSync(sync);
        this.frameId = window.setTimeout(cb, 80);
      }
    };
    this.frameId = window.setTimeout(poll, 5);
  }

  private tick = () => {
    if (this.disposed) return;
    const dt = Math.min(0.05, this.clock.getDelta());

    if (this.dmgNumberCooldown > 0) this.dmgNumberCooldown -= dt;
    this.updatePlayer(dt);
    this.updateDrones(dt);
    this.updateBoss(dt);
    this.updateWorldFx(dt);
    this.updateCamera(dt);

    if (this.saveDirty) {
      this.saveTimer += dt;
      if (this.saveTimer >= 0.75) {
        this.persistSave();
      }
    }

    this.hudTimer += dt;
    if (this.hudTimer >= 0.08) {
      this.hudTimer = 0;
      this.emitHud();
    }

    this.renderer.render(this.scene, this.camera);

    if (this.isSoftwareGl) {
      this.afterDraw(this.tick);
    } else {
      this.frameId = requestAnimationFrame(this.tick);
    }
  };

  // --- Public API for React UI ---
  public startGame() {
    this.audio.unlock();
    this.playing = true;
    this.syncStats(true);
    this.emitHud();
  }

  public setModalOpen(open: boolean) {
    this.modalOpen = open;
    if (open) {
      this.pointerDown = false;
      this.audio.setLaserActive(false);
    }
  }

  public summonBoss() {
    if (this.bossActive || this.save.bossCharge < 100) return;
    this.audio.unlock();
    this.save.bossCharge = 0;
    this.persistSave();
    this.bossTier = this.save.bossTier;
    this.bossMaxHp = 1100 * Math.pow(1.62, this.bossTier - 1);
    this.bossHp = this.bossMaxHp;
    this.bossGroup.position.set(0, 3.0, 4.2);
    this.bossState = 'idle';
    this.bossStateTimer = 1.4;
    this.bossCycle = 0;
    this.bossActive = true;
    this.bossGroup.visible = true;
    this.bossTelegraph.visible = false;
    this.audio.playBossTelegraph();
    this.shakeStrength = Math.max(this.shakeStrength, 0.45);
    this.emitHud();
  }

  public buyUpgrade(id: UpgradeId): boolean {
    const lv = this.save.upgradeLevels[id];
    const cost = getUpgradeCost(id, lv);
    if (cost < 0 || this.save.ore < cost) return false;
    this.audio.unlock();
    this.save.ore -= cost;
    this.save.upgradeLevels[id] = lv + 1;
    this.persistSave();
    this.audio.playUpgrade();
    this.syncStats(false);
    this.rebuildDrones();
    this.emitHud();
    return true;
  }

  public resetSave() {
    this.despawnBoss();
    this.save = createDefaultSave();
    this.persistSave();
    this.playerPos.copy(SAFE_SPAWN);
    this.playerVel.set(0, 0, 0);
    this.syncStats(true);
    this.rebuildDrones();
    this.rebuildGrid(1);
    this.emitHud();
  }

  public toggleMute(): boolean {
    const next = !this.audio.isMuted();
    this.audio.setMuted(next);
    this.emitHud();
    return next;
  }

  private syncStats(healFull: boolean) {
    const stats = computeStats(this.save);
    const prev = this.maxHp;
    this.maxHp = stats.maxHp;
    if (healFull || this.hp <= 0) this.hp = this.maxHp;
    else if (this.maxHp > prev) this.hp = Math.min(this.maxHp, this.hp + (this.maxHp - prev));
  }

  private triggerDash() {
    if (!this.playing || this.modalOpen || this.dashCooldown > 0) return;
    const stats = computeStats(this.save);
    let ix = 0;
    let iz = 0;
    if (this.keys.has('KeyA') || this.keys.has('ArrowLeft')) ix -= 1;
    if (this.keys.has('KeyD') || this.keys.has('ArrowRight')) ix += 1;
    if (this.keys.has('KeyW') || this.keys.has('ArrowUp')) iz -= 1;
    if (this.keys.has('KeyS') || this.keys.has('ArrowDown')) iz += 1;
    if (ix === 0 && iz === 0) {
      const yaw = this.playerVisual.rotation.y;
      this.dashDir.set(Math.sin(yaw), 0, Math.cos(yaw)).normalize();
    } else {
      this.dashDir.set(ix, 0, iz).normalize();
    }
    this.dashTimer = stats.dashDuration;
    this.dashCooldown = stats.dashCooldown;
    this.invulnTimer = this.dashTimer + 0.14;
    this.audio.playDash();
  }

  private emitHud() {
    const stats = computeStats(this.save);
    this.onHudUpdate({
      save: {
        ...this.save,
        upgradeLevels: { ...this.save.upgradeLevels },
      },
      playing: this.playing,
      hp: this.hp,
      maxHp: this.maxHp,
      dashRatio: stats.dashCooldown > 0 ? Math.max(0, Math.min(1, 1 - this.dashCooldown / stats.dashCooldown)) : 1,
      bossActive: this.bossActive,
      bossHp: this.bossHp,
      bossMaxHp: this.bossMaxHp,
      bossTier: this.bossTier,
      muted: this.audio.isMuted(),
    });
  }

  private markDirty() {
    this.saveDirty = true;
  }

  private persistSave() {
    this.saveDirty = false;
    this.saveTimer = 0;
    try {
      localStorage.setItem(SAVE_KEY, JSON.stringify(this.save));
    } catch {
      // ignore storage quota errors
    }
  }

  private loadSave(): SaveState {
    try {
      const raw = localStorage.getItem(SAVE_KEY);
      if (!raw) return createDefaultSave();
      const parsed = JSON.parse(raw) as Partial<SaveState>;
      if (parsed.version !== 1) return createDefaultSave();
      const base = createDefaultSave();
      return {
        ...base,
        ...parsed,
        upgradeLevels: {
          ...base.upgradeLevels,
          ...(parsed.upgradeLevels || {}),
        },
      };
    } catch {
      return createDefaultSave();
    }
  }

  private onKeyDown = (e: KeyboardEvent) => {
    this.keys.add(e.code);
    if (e.code === 'Space' && this.playing && !this.modalOpen) {
      e.preventDefault();
      this.triggerDash();
    }
  };

  private onKeyUp = (e: KeyboardEvent) => {
    this.keys.delete(e.code);
  };

  private onPointerMove = (e: PointerEvent) => {
    const rect = this.renderer.domElement.getBoundingClientRect();
    this.pointerNdc.x = ((e.clientX - rect.left) / Math.max(1, rect.width)) * 2 - 1;
    this.pointerNdc.y = -((e.clientY - rect.top) / Math.max(1, rect.height)) * 2 + 1;
  };

  private onPointerDown = (e: PointerEvent) => {
    if (e.button !== 0 || this.modalOpen || !this.playing) return;
    this.audio.unlock();
    this.pointerDown = true;
  };

  private onPointerUp = () => {
    this.pointerDown = false;
  };

  private onContextLost = (e: Event) => {
    e.preventDefault();
  };

  private bindEvents() {
    window.addEventListener('keydown', this.onKeyDown);
    window.addEventListener('keyup', this.onKeyUp);
    this.renderer.domElement.addEventListener('pointermove', this.onPointerMove);
    this.renderer.domElement.addEventListener('pointerdown', this.onPointerDown);
    window.addEventListener('pointerup', this.onPointerUp);
    this.renderer.domElement.addEventListener('webglcontextlost', this.onContextLost);
  }

  private handleResize() {
    const w = this.container.clientWidth || window.innerWidth;
    const h = Math.max(1, this.container.clientHeight || window.innerHeight);
    this.camera.aspect = w / h;
    this.camera.updateProjectionMatrix();
    this.renderer.setSize(w, h);
  }

  public dispose() {
    this.disposed = true;
    cancelAnimationFrame(this.frameId);
    clearTimeout(this.frameId);
    this.resizeObserver.disconnect();
    window.removeEventListener('keydown', this.onKeyDown);
    window.removeEventListener('keyup', this.onKeyUp);
    this.renderer.domElement.removeEventListener('pointermove', this.onPointerMove);
    this.renderer.domElement.removeEventListener('pointerdown', this.onPointerDown);
    window.removeEventListener('pointerup', this.onPointerUp);
    this.renderer.domElement.removeEventListener('webglcontextlost', this.onContextLost);
    this.audio.dispose();
    this.voxelGeo.dispose();
    this.debrisGeo.dispose();
    this.orbGeo.dispose();
    this.projGeo.dispose();
    this.beamGeo.dispose();
    this.shadowTex.dispose();
    for (const f of this.floatPool) f.el.remove();
    this.floatPool.length = 0;
    this.renderer.dispose();
    this.renderer.domElement.remove();
  }
}
