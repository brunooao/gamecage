extends Node
## Autoload de áudio procedural via AudioStreamGenerator.
## Zero arquivos .wav/.ogg externos — tudo sintetizado em tempo real.

const MIX_RATE: float = 22050.0
const BUFFER_LEN: float = 0.08

var muted: bool = false

var _player: AudioStreamPlayer
var _playback: AudioStreamGeneratorPlayback
var _voices: Array[Dictionary] = []
var _laser_active: bool = false
var _laser_phase: float = 0.0
var _noise_seed: int = 1337


func _ready() -> void:
	_player = AudioStreamPlayer.new()
	var stream := AudioStreamGenerator.new()
	stream.mix_rate = MIX_RATE
	stream.buffer_length = BUFFER_LEN
	_player.stream = stream
	_player.volume_db = -8.0
	add_child(_player)
	_player.play()
	_playback = _player.get_stream_playback() as AudioStreamGeneratorPlayback


func _process(_delta: float) -> void:
	if _playback == null:
		return
	var frames_available: int = _playback.get_frames_available()
	if frames_available <= 0:
		return

	var inv_rate: float = 1.0 / MIX_RATE
	for _i: int in range(frames_available):
		var sample: float = 0.0
		if not muted:
			# Zumbido contínuo do laser do jogador.
			if _laser_active:
				_laser_phase += 118.0 * inv_rate
				if _laser_phase > 1.0:
					_laser_phase -= 1.0
				var saw: float = (_laser_phase * 2.0 - 1.0)
				sample += saw * 0.085

			# Vozes de efeitos pontuais (one-shots).
			for v_idx: int in range(_voices.size() - 1, -1, -1):
				var v: Dictionary = _voices[v_idx]
				var t: float = float(v["t"])
				var dur: float = float(v["dur"])
				if t >= dur:
					_voices.remove_at(v_idx)
					continue
				var progress: float = t / dur
				var env: float = pow(1.0 - progress, float(v["decay"]))
				var freq: float = lerpf(float(v["f0"]), float(v["f1"]), progress)
				var phase: float = float(v["phase"]) + freq * inv_rate
				if phase > 1.0:
					phase -= floorf(phase)
				v["phase"] = phase
				v["t"] = t + inv_rate

				var wave: float = 0.0
				var kind: String = str(v["kind"])
				match kind:
					"sine":
						wave = sin(phase * TAU)
					"square":
						wave = 1.0 if phase < 0.5 else -1.0
					"saw":
						wave = phase * 2.0 - 1.0
					"noise":
						wave = _next_noise()
				sample += wave * env * float(v["amp"])

		sample = clampf(sample, -0.85, 0.85)
		_playback.push_frame(Vector2(sample, sample))


func _next_noise() -> float:
	_noise_seed = (_noise_seed * 1664525 + 1013904223) & 0x7fffffff
	return (float(_noise_seed) / float(0x3fffffff)) - 1.0


func _spawn_voice(kind: String, f0: float, f1: float, dur: float, amp: float, decay: float = 1.8) -> void:
	if muted or _voices.size() > 16:
		return
	_voices.append({
		"kind": kind,
		"f0": f0,
		"f1": f1,
		"dur": dur,
		"amp": amp,
		"decay": decay,
		"t": 0.0,
		"phase": 0.0,
	})


func set_laser_active(active: bool) -> void:
	_laser_active = active


func play_mine_hit(depth_layer: int = 0) -> void:
	var base_freq: float = 210.0 + float(depth_layer) * 58.0
	_spawn_voice("square", base_freq * 1.15, base_freq * 0.55, 0.06, 0.14, 2.2)


func play_block_break(depth_layer: int = 0) -> void:
	_spawn_voice("noise", 220.0, 90.0, 0.16, 0.24, 2.0)
	_spawn_voice("sine", 320.0 + float(depth_layer) * 90.0, 140.0, 0.14, 0.18, 1.9)


func play_dash() -> void:
	_spawn_voice("noise", 800.0, 220.0, 0.14, 0.18, 1.6)
	_spawn_voice("saw", 520.0, 160.0, 0.18, 0.16, 1.8)


func play_explosion() -> void:
	_spawn_voice("noise", 160.0, 40.0, 0.36, 0.34, 1.6)
	_spawn_voice("saw", 140.0, 38.0, 0.42, 0.22, 1.4)


func play_pickup() -> void:
	_spawn_voice("sine", 540.0, 980.0, 0.11, 0.14, 1.6)


func play_upgrade() -> void:
	_spawn_voice("sine", 440.0, 660.0, 0.16, 0.18, 1.4)
	_spawn_voice("sine", 660.0, 1040.0, 0.24, 0.16, 1.5)


func play_player_hit() -> void:
	_spawn_voice("saw", 190.0, 62.0, 0.22, 0.26, 1.9)


func play_boss_telegraph() -> void:
	_spawn_voice("sine", 240.0, 460.0, 0.28, 0.16, 1.2)


func play_boss_defeat() -> void:
	_spawn_voice("noise", 180.0, 30.0, 0.75, 0.32, 1.3)
	_spawn_voice("sine", 523.25, 1046.5, 0.65, 0.22, 1.1)
