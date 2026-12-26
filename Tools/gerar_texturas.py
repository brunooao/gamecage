"""Gera as texturas do jogo (repetíveis nas bordas). Uso: python3 Tools/gerar_texturas.py
Saída em Assets/Resources/Tex: *_A.png (cor em cinza + altura no alfa) e
*_N.png (normal em RG/B + rugosidade no alfa)."""
import os
import numpy as np
from PIL import Image

N = 1024
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Tex")
rng = np.random.default_rng(7)


def norm(a):
    return (a - a.min()) / (a.max() - a.min())


def noise(slope, lo=1, hi=N):
    """Ruído fractal pela FFT: repete nas bordas por construção."""
    f = np.fft.fftfreq(N) * N
    r = np.sqrt(f[None, :] ** 2 + f[:, None] ** 2)
    amp = np.where((r >= lo) & (r <= hi), np.maximum(r, 1) ** -slope, 0)
    spec = amp * np.exp(2j * np.pi * rng.random((N, N)))
    return norm(np.fft.ifft2(spec).real)


def voronoi(cells, warp=0.0):
    """Distâncias às duas células mais próximas, com repetição nas bordas."""
    y, x = np.mgrid[0:N, 0:N] / N * cells
    if warp:
        x = x + (noise(2.0, 2, 64) - 0.5) * warp
        y = y + (noise(2.0, 2, 64) - 0.5) * warp
    pts = rng.random((cells, cells, 2))
    tone = rng.random((cells, cells))
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    d1 = np.full((N, N), 9.0)
    d2 = np.full((N, N), 9.0)
    ident = np.zeros((N, N))
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            cx, cy = ix + dx, iy + dy
            p = pts[cy % cells, cx % cells]
            d = np.hypot(x - cx - p[..., 0], y - cy - p[..., 1])
            closer = d < d1
            d2 = np.where(closer, d1, np.minimum(d2, d))
            ident = np.where(closer, tone[cy % cells, cx % cells], ident)
            d1 = np.minimum(d1, d)
    return d1, d2, ident


def smooth(a, lo, hi):
    t = np.clip((a - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def save(name, albedo, height, rough, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    # Linhas da imagem crescem para baixo; no Unity o V cresce para cima.
    n = np.dstack([-dx, dy, np.ones_like(dx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    to8 = lambda a: (np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(np.dstack([to8(albedo)] * 3 + [to8(height)]), "RGBA").save(f"{OUT}/{name}_A.png", optimize=True)
    Image.fromarray(np.dstack([to8(n * 0.5 + 0.5), to8(rough)]), "RGBA").save(f"{OUT}/{name}_N.png", optimize=True)


def rocha():
    d1, d2, ident = voronoi(5, 0.9)
    crack = smooth(d2 - d1, 0.0, 0.09)
    e1, e2, _ = voronoi(17, 1.4)
    fine = smooth(e2 - e1, 0.0, 0.12)
    big, mid, grain = noise(2.2, 1, 40), noise(1.6, 8, 200), noise(0.7, 100)
    strata = noise(2.4, 2, 24)
    height = norm(big * 0.55 + mid * 0.3 + crack * 0.22 + fine * 0.05 + ident * 0.18 + grain * 0.04)
    albedo = 0.62 + (ident - 0.5) * 0.22 + (strata - 0.5) * 0.3 + (mid - 0.5) * 0.28 + (grain - 0.5) * 0.16
    albedo *= 0.55 + 0.45 * crack
    albedo *= 0.9 + 0.1 * fine
    rough = 0.82 + (mid - 0.5) * 0.3 - smooth(grain, 0.75, 0.95) * 0.35
    save("Rocha", albedo, height, rough, 9.0)


def metal():
    brushed = noise(0.9, 20)
    k = np.ones(41) / 41
    brushed = norm(sum(np.roll(brushed, i, 1) for i in range(-20, 21)) / 41)
    wear = smooth(noise(1.5, 8, 300), 0.66, 0.86) * 0.45
    grime = noise(2.0, 2, 60)
    y, x = np.mgrid[0:N, 0:N]
    u, v = x % 512, y % 512
    edge = np.minimum(np.minimum(u, 511 - u), np.minimum(v, 511 - v))
    groove = smooth(edge, 1, 9)
    rivet = np.zeros((N, N))
    for cx in (36, 475):
        for cy in (36, 475):
            rivet = np.maximum(rivet, 1 - smooth(np.hypot(u - cx, v - cy), 9, 15))
    height = 0.45 * groove + 0.35 * rivet + brushed * 0.02 - wear * 0.02
    albedo = 0.6 + (brushed - 0.5) * 0.14 + wear * 0.28 - smooth(grime, 0.45, 0.8) * 0.2
    albedo *= 0.6 + 0.4 * groove
    rough = 0.5 - wear * 0.25 + smooth(grime, 0.45, 0.8) * 0.3 + (brushed - 0.5) * 0.15
    save("Metal", albedo, height, rough, 7.0)


def piso():
    y, x = np.mgrid[0:N, 0:N]
    s = 256
    row = y // s
    u = (x + (row % 2) * s // 2) % s
    v = y % s
    edge = np.minimum(np.minimum(u, s - 1 - u), np.minimum(v, s - 1 - v))
    wob = (noise(1.8, 6, 200) - 0.5) * 14
    groove = smooth(edge + wob, 2, 12)
    mid, grain, big = noise(1.5, 6, 250), noise(0.7, 100), noise(2.3, 1, 30)
    height = norm(groove * 0.5 + mid * 0.14 + big * 0.12 + grain * 0.03)
    albedo = 0.6 + (mid - 0.5) * 0.3 + (big - 0.5) * 0.25 + (grain - 0.5) * 0.14
    albedo *= 0.55 + 0.45 * groove
    rough = 0.72 + (mid - 0.5) * 0.35 - smooth(big, 0.6, 0.85) * 0.35
    save("Piso", albedo, height, rough, 8.0)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    rocha(); metal(); piso()
    print(sorted(os.listdir(OUT)))
