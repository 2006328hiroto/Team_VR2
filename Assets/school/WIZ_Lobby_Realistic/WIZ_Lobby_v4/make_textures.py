"""ロビー用のシームレステクスチャ生成 (albedo + normal)"""
import numpy as np, cv2, os, sys
OUT = sys.argv[1] if len(sys.argv) > 1 else "out/Textures"
os.makedirs(OUT, exist_ok=True)
N = 1024
rng = np.random.default_rng(7)

def pnoise(sx, sy=None, n=N, h=None):
    """周期的(シームレス)なノイズ。sx, sy はガウスフィルタの幅(px)"""
    h = h or n
    sy = sx if sy is None else sy
    w = rng.standard_normal((h, n))
    F = np.fft.fft2(w)
    fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.fftfreq(n)[None, :]
    g = np.exp(-2 * (np.pi**2) * ((fx*sx)**2 + (fy*sy)**2))
    r = np.real(np.fft.ifft2(F * g))
    r = (r - r.mean()) / (r.std() + 1e-9)
    return r

def normal_from_height(hm, strength=2.0):
    gx = (np.roll(hm, -1, 1) - np.roll(hm, 1, 1)) * strength
    gy = (np.roll(hm, -1, 0) - np.roll(hm, 1, 0)) * strength
    nz = np.ones_like(hm)
    l = np.sqrt(gx*gx + gy*gy + nz*nz)
    nx, ny, nz = -gx/l, gy/l, nz/l          # OpenGL形式(Unity向け: Y+)
    img = np.stack([(nz+1)/2, (ny+1)/2, (nx+1)/2], -1)  # BGR
    return np.clip(img*255, 0, 255).astype(np.uint8)

def save(name, rgb):
    cv2.imwrite(os.path.join(OUT, name), cv2.cvtColor(np.clip(rgb, 0, 255).astype(np.uint8), cv2.COLOR_RGB2BGR))

def granite(base, h=N, grain=1.0, contrast=1.0):
    img = np.ones((h, N, 3)) * np.array(base, float)
    cloud = pnoise(60*grain, h=h) * 6 * contrast
    img += cloud[..., None]
    fine = pnoise(1.2*grain, h=h)
    mid = pnoise(2.5*grain, h=h)
    dark = (fine + 0.6*mid) > 2.0
    img[dark] = img[dark]*0.35 + np.array([40, 38, 36])*0.65
    gray = ((fine - 0.4*mid) < -1.7)
    img[gray] = img[gray]*0.5 + np.array([120, 115, 110])*0.5
    pink = pnoise(1.6*grain, h=h) > 2.1
    img[pink] = img[pink]*0.4 + np.array([215, 175, 160])*0.6
    white = pnoise(1.4*grain, h=h) > 2.3
    img[white] = img[white]*0.3 + np.array([245, 243, 240])*0.7
    img += (rng.standard_normal((h, N, 1)) * 3 * contrast)
    return img

# ---------- 床: 御影石タイル 600mm (テクスチャ1枚=1.2m=2x2枚) ----------
floor = granite((200, 190, 177), grain=1.0)
tiles = N // 2
hm = np.zeros((N, N))
for i in range(2):
    for j in range(2):
        floor[i*tiles:(i+1)*tiles, j*tiles:(j+1)*tiles] *= 1 + rng.uniform(-0.035, 0.035)
grout = np.zeros((N, N), bool)
for k in [0, tiles]:
    for d in range(-2, 2):
        grout[(k+d) % N, :] = True; grout[:, (k+d) % N] = True
floor[grout] = floor[grout]*0.35 + np.array([105, 100, 94])*0.65
hm[grout] = -1
save("Lobby_Floor_Albedo.png", floor)
cv2.imwrite(os.path.join(OUT, "Lobby_Floor_Normal.png"), normal_from_height(cv2.GaussianBlur(hm, (5, 5), 1.0), 3))

# ---------- 壁: 御影石パネル (テクスチャ1枚=2.4m角, パネル1.2m x 0.8m) ----------
wall = granite((168, 160, 152), grain=1.3, contrast=1.2)
hm = np.zeros((N, N))
pw, ph = N // 2, N // 3
for i in range(3):
    for j in range(2):
        y0, y1 = i*ph, (i+1)*ph if i < 2 else N
        wall[y0:y1, j*pw:(j+1)*pw] *= 1 + rng.uniform(-0.04, 0.04)
seam = np.zeros((N, N), bool)
for y in [0, ph, 2*ph]:
    seam[(y-1) % N:(y+1) % N + 1, :] = True
for x in [0, pw]:
    seam[:, (x-1) % N:(x+1) % N + 1] = True
wall[seam] = wall[seam]*0.7 + np.array([215, 212, 208])*0.3
hm[seam] = -0.6
save("Lobby_Wall_Albedo.png", wall)
cv2.imwrite(os.path.join(OUT, "Lobby_Wall_Normal.png"), normal_from_height(cv2.GaussianBlur(hm, (5, 5), 1.0), 2))

# ---------- 木: 縦張りパイン板 (テクスチャ1枚=1.2m, 板幅12cm x 10枚) ----------
boards = 10; bw = N // boards
wood = np.zeros((N, N, 3)); hm = np.zeros((N, N))
yy, xx = np.mgrid[0:N, 0:N].astype(float)
for b in range(boards):
    x0 = b*bw; x1 = x0 + bw
    base = np.array([218, 152, 84]) * rng.uniform(0.9, 1.06)
    sl = slice(x0, x1)
    warp = pnoise(4, 120)[:, sl] * 6
    rings = np.sin((xx[:, sl] - x0) * rng.uniform(0.18, 0.3) + warp + rng.uniform(0, 6))
    grain = pnoise(0.8, 25)[:, sl]
    shade = 1 + 0.07*rings + 0.04*grain
    col = base[None, None, :] * shade[..., None]
    # 節 (knots)
    for _ in range(rng.integers(1, 4)):
        ky = rng.uniform(0, N); kx = x0 + rng.uniform(15, bw-15); r = rng.uniform(5, 12)
        dy = (yy[:, sl] - ky + N/2) % N - N/2; dx = xx[:, sl] - kx
        d = np.sqrt(dx**2 + (dy*0.7)**2)
        core = np.clip(1 - d/r, 0, 1)
        halo = np.exp(-d/(r*2.5)) * (0.5 + 0.5*np.sin(d*0.9))
        col *= (1 - 0.55*core[..., None] - 0.12*halo[..., None])
    col[:, :2] *= 0.45; col[:, -1:] *= 0.6   # 板の隙間
    hm[:, x0:x0+2] = -1
    wood[:, sl] = col
save("Lobby_WoodPlank_Albedo.png", wood)
cv2.imwrite(os.path.join(OUT, "Lobby_WoodPlank_Normal.png"), normal_from_height(cv2.GaussianBlur(hm, (3, 3), 0.8) + pnoise(0.8, 25)*0.03, 3))

# ---------- 木: 集成材 (天板・棚, テクスチャ1枚=0.8m, 4cm幅のラミナ) ----------
strips = 20; sh = N // strips
blk = np.zeros((N, N, 3)); hm = np.zeros((N, N))
for s in range(strips):
    y0 = s*sh; sl = slice(y0, y0+sh)
    base = np.array([214, 150, 82]) * rng.uniform(0.86, 1.08)
    warp = pnoise(90, 3)[sl, :] * 5
    rings = np.sin((yy[sl, :]-y0) * rng.uniform(0.25, 0.5) + warp + rng.uniform(0, 6))
    grain = pnoise(20, 0.7)[sl, :]
    col = base[None, None, :] * (1 + 0.06*rings + 0.035*grain)[..., None]
    # フィンガージョイント
    jx = int(rng.uniform(0, N))
    col[:, (jx + np.arange(3)) % N] *= 0.85
    col[:1, :] *= 0.8
    blk[sl] = col
    hm[y0, :] = -0.3
save("Lobby_WoodBlock_Albedo.png", blk)
cv2.imwrite(os.path.join(OUT, "Lobby_WoodBlock_Normal.png"), normal_from_height(hm + pnoise(20, 0.7)*0.02, 2))

# ---------- 天井: 細い筋の入った白い天井材 (1.0m) ----------
ceil = np.ones((N, N, 3)) * 232 + pnoise(30)[..., None]*2
lines = (np.arange(N) % 6) < 1
ceil[:, lines] -= 9
ceil += pnoise(0.7, 8)[..., None] * 3
save("Lobby_Ceiling_Albedo.png", ceil)
hm = np.zeros((N, N)); hm[:, lines] = -0.5
cv2.imwrite(os.path.join(OUT, "Lobby_Ceiling_Normal.png"), normal_from_height(hm, 1.5))

print("textures written to", OUT)
