"""棚の小物用テクスチャ (認定証、書類、ポスター、画面、斜め張りの木)"""
import numpy as np, cv2, os, sys, math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
OUT = sys.argv[1] if len(sys.argv) > 1 else "out/Textures"
os.makedirs(OUT, exist_ok=True)
random.seed(3); rng = np.random.default_rng(11)
SERIF = "/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc"
SANS = "/usr/share/fonts/opentype/noto/NotoSansCJK-Black.ttc"
def font(path, size, idx=0):
    try: return ImageFont.truetype(path, size, index=idx)
    except Exception: return ImageFont.load_default()
# JP face index in Noto CJK ttc
def jp(path, size):
    for i in range(10):
        try:
            f = ImageFont.truetype(path, size, index=i)
            if "JP" in " ".join(f.getname()): return f
        except Exception: break
    return font(path, size)

KANJI = "本校学科課程認定職業実践専門情報処理技術者養成年度令和規定基準適合証明交付教育内容企業連携実習評価"

def vtext(d, x, y, s, f, fill, step=None):
    step = step or f.size + 2
    for ch in s:
        d.text((x, y), ch, font=f, fill=fill); y += step

def certificate(name, accent):
    W, H = 1024, 768
    im = Image.new("RGB", (W, H), (251, 249, 241)); d = ImageDraw.Draw(im)
    # 模様の帯と枠
    d.rectangle([20, 20, W-20, H-20], outline=accent, width=6)
    d.rectangle([34, 34, W-34, H-34], outline=tuple(min(255, c+40) for c in accent), width=2)
    for x in range(60, W-60, 26):
        d.arc([x, 40, x+40, 80], 0, 180, fill=accent, width=3)
        d.arc([x, H-80, x+40, H-40], 180, 360, fill=accent, width=3)
    d.polygon([(W//2-60, 30), (W//2+60, 30), (W//2+40, 70), (W//2-40, 70)], fill=accent)
    # 青い円形の紋章
    cx, cy, R = 330, 430, 170
    blue = (120, 168, 214)
    for k in range(16):
        a0 = k*22.5; d.pieslice([cx-R, cy-R, cx+R, cy+R], a0+1, a0+21.5, fill=blue)
    d.ellipse([cx-R*0.62, cy-R*0.62, cx+R*0.62, cy+R*0.62], fill=(251, 249, 241))
    d.ellipse([cx-R*0.5, cy-R*0.5, cx+R*0.5, cy+R*0.5], fill=blue)
    d.ellipse([cx-R*0.3, cy-R*0.3, cx+R*0.3, cy+R*0.3], fill=(251, 249, 241))
    d.ellipse([cx-40, cy-R-70, cx+40, cy-R+10], fill=blue)
    # 縦書きの文字
    fb = jp(SERIF, 40); fs = jp(SERIF, 22)
    vtext(d, W-115, 90, "文部科学大臣認定", fb, (40, 40, 40), 46)
    vtext(d, W-180, 90, "職業実践専門課程認定証明書", jp(SERIF, 34), (40, 40, 40), 38)
    x = W-250
    for col in range(8):
        n = random.randint(10, 20)
        s = "".join(random.choice(KANJI) for _ in range(n))
        vtext(d, x, 100 + random.randint(0, 30), s, fs, (70, 70, 70), 25); x -= 34
    d.text((90, H-140), "令和" + "".join(random.choice("一二三四五") for _ in range(2)) + "年", font=fs, fill=(70, 70, 70))
    d.rectangle([120, 120, 175, 175], fill=(200, 60, 50)); d.rectangle([128, 128, 167, 167], outline=(240, 200, 190), width=2)
    im = im.filter(ImageFilter.GaussianBlur(0.6))
    im.save(os.path.join(OUT, name))

certificate("Lobby_Certificate_A.png", (150, 200, 150))
certificate("Lobby_Certificate_B.png", (210, 195, 90))

# 書類 (見開きの片ページ)
def docpage(name):
    W, H = 512, 720
    im = Image.new("RGB", (W, H), (250, 250, 247)); d = ImageDraw.Draw(im)
    f = jp(SERIF, 16); ft = jp(SERIF, 24)
    d.text((W//2-110, 40), "".join(random.choice(KANJI) for _ in range(8)), font=ft, fill=(30, 30, 30))
    y = 100
    while y < H-170:
        n = random.randint(18, 26); indent = 40 if random.random() < 0.2 else 20
        d.text((indent+20, y), "".join(random.choice(KANJI) for _ in range(n)), font=f, fill=(60, 60, 60)); y += 26
    for sx in (110, 330):
        d.text((sx-60, H-130), "".join(random.choice(KANJI) for _ in range(4)), font=f, fill=(60, 60, 60))
        d.line([(sx-60, H-80), (sx+80, H-80)], fill=(120, 120, 120), width=1)
        d.ellipse([sx+40, H-110, sx+80, H-70], outline=(200, 50, 40), width=4)
    im.filter(ImageFilter.GaussianBlur(0.5)).save(os.path.join(OUT, name))
docpage("Lobby_DocPage.png")

# ゲームコンテストのポスター(オリジナルデザイン)
W, H = 600, 800
yy = np.linspace(0, 1, H)[:, None, None]
grad = (np.array([30, 20, 70])*(1-yy) + np.array([90, 60, 160])*yy) * np.ones((H, W, 3))
for _ in range(250):
    x, y = rng.integers(0, W), rng.integers(0, H)
    grad[y, x] = 255
im = Image.fromarray(grad.astype(np.uint8)); d = ImageDraw.Draw(im)
d.text((40, 30), "ゲームコンテスト", font=jp(SANS, 70), fill=(255, 255, 255))
d.text((70, 130), "学生作品 受賞のお知らせ", font=jp(SANS, 34), fill=(255, 230, 120))
for i, (c1, c2) in enumerate([((60, 150, 220), (20, 40, 90)), ((230, 120, 60), (80, 30, 20)), ((90, 200, 140), (20, 60, 50))]):
    y0 = 210 + i*190
    for k in range(160):
        t = k/160; col = tuple(int(c1[j]*(1-t)+c2[j]*t) for j in range(3))
        d.line([(40, y0+k), (W-40, y0+k)], fill=col)
    d.rectangle([40, y0, W-40, y0+160], outline=(255, 255, 255), width=3)
    d.text((60, y0+110), ["大賞", "優秀賞", "審査員特別賞"][i], font=jp(SANS, 30), fill=(255, 255, 255))
im.filter(ImageFilter.GaussianBlur(0.6)).save(os.path.join(OUT, "Lobby_Poster.png"))

# IT資格のスタンドPOP (オリジナル)
W, H = 360, 560
yy = np.linspace(0, 1, H)[:, None, None]
sky = (np.array([60, 140, 220])*(1-yy) + np.array([180, 220, 250])*yy) * np.ones((H, W, 3))
im = Image.fromarray(sky.astype(np.uint8)); d = ImageDraw.Draw(im)
d.rectangle([0, 0, W, 70], fill=(220, 50, 60))
d.text((20, 12), "IT資格", font=jp(SANS, 40), fill=(255, 255, 255))
d.text((20, 90), "合格を目指そう!", font=jp(SANS, 36), fill=(255, 255, 255))
for cx, cy in [(90, 260), (250, 330), (150, 420)]:
    for dx in (-40, 0, 40): d.ellipse([cx+dx-45, cy-30, cx+dx+45, cy+30], fill=(255, 255, 255))
for i in range(4):
    d.rectangle([40+i*75, 470-i*30, 95+i*75, 540], fill=(70, 90, 130))
im.save(os.path.join(OUT, "Lobby_ITPop.png"))

# タブレット/モニター画面 (消灯した黒いガラス)
S = 256
g = np.zeros((S, S, 3), np.float32) + 14
xx, yy2 = np.meshgrid(np.arange(S), np.arange(S))
g += (np.clip(1 - np.abs((xx + yy2) - S*0.9)/40, 0, 1) * 22)[..., None]
cv2.imwrite(os.path.join(OUT, "Lobby_Screen.png"), g.astype(np.uint8))

# 斜め張りの木 (引き出しの前板) – シームレス
N = 1024
def pnoise_aniso(s_along, s_across):
    w = rng.standard_normal((N, N)); F = np.fft.fft2(w)
    fy = np.fft.fftfreq(N)[:, None]; fx = np.fft.fftfreq(N)[None, :]
    a = (fx + fy)/math.sqrt(2); b = (fx - fy)/math.sqrt(2)     # aが板の幅方向
    g = np.exp(-2*(math.pi**2)*((a*s_across)**2 + (b*s_along)**2))
    r = np.real(np.fft.ifft2(F*g)); return (r - r.mean())/r.std()
yy3, xx3 = np.mgrid[0:N, 0:N]
s = (xx3 + yy3) % N
bw = N // 8
board = s // bw
base = np.array([214, 152, 86], float)
tone = np.array([rng.uniform(0.88, 1.08) for _ in range(8)])[board]
grain = pnoise_aniso(40, 1.0)
rings = np.sin((s % bw) * 0.22 + pnoise_aniso(120, 6)*5)
img = base[None, None, :] * (tone*(1 + 0.05*rings + 0.04*grain))[..., None]
gap = (s % bw) < 3
img[gap] *= 0.55
cv2.imwrite(os.path.join(OUT, "Lobby_WoodDiagonal_Albedo.png"), cv2.cvtColor(np.clip(img, 0, 255).astype(np.uint8), cv2.COLOR_RGB2BGR))
hm = -gap.astype(float)
hm = cv2.GaussianBlur(hm, (3, 3), 0.8)
gx = (np.roll(hm, -1, 1) - np.roll(hm, 1, 1))*3; gy = (np.roll(hm, -1, 0) - np.roll(hm, 1, 0))*3
l = np.sqrt(gx*gx + gy*gy + 1)
nmap = np.stack([(1/l+1)/2, (gy/l+1)/2, (-gx/l+1)/2], -1)
cv2.imwrite(os.path.join(OUT, "Lobby_WoodDiagonal_Normal.png"), (nmap*255).astype(np.uint8))
print("prop textures ok")
