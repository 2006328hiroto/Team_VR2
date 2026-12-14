# -*- coding: utf-8 -*-
"""掲示物・ポスター・バナーなどのテクスチャ"""
import numpy as np, cv2, os, sys, math, random
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_prop_textures import jp, SERIF, SANS, KANJI, OUT as _OUT  # noqa
OUT = sys.argv[1] if len(sys.argv) > 1 else _OUT
os.makedirs(OUT, exist_ok=True)
random.seed(5); rng = np.random.default_rng(21)
RED = (220, 70, 80)

def ctext(d, cx, y, s, f, fill):
    w = d.textlength(s, font=f); d.text((cx - w/2, y), s, font=f, fill=fill)

# ---------- 合格率の掲示 (アトラス 4列x2行, 各 600x450) ----------
NOTICES = [
    ("自動車分野", "2024年度実績", ["【国家資格】", "一級小型自動車整備士", "二級ガソリン・ジーゼル整備士", "二級二輪自動車整備士", "自動車車体整備士"], "100%", "", (130, 130, 130), "全制覇!"),
    ("電気分野", "2025年度実績", ["【国家資格】第一種電気工事士試験", "(学科・技能)", "13人中11人合格"], "84.6%", "全国合格率:(学科57.9%)(技能60.3%)", (90, 150, 210), None),
    ("放射線分野", "2025年度実績", ["【国家資格】エックス線作業主任者", "10人中8人合格"], "80.0%", "全国合格率:非公開", (120, 130, 210), None),
    ("建築分野", "2025年度実績", ["【国家資格】二級建築士試験", "(学科・製図試験)", "10人中4人合格"], "40.0%", "全国合格率:22.6%", (140, 130, 80), None),
    ("情報分野", "2025年度実績", ["【国家資格】基本情報技術者試験(秋期)", "16人中7人合格"], "43.8%", "全国合格率:38.0%", (80, 140, 210), None),
    ("ドローン分野", "2025年度実績", ["【国家資格】一等無人航空機操縦士", "(学科試験)", "6人中5人合格"], "83.3%", "全国合格率:非公開", (80, 140, 210), None),
    ("ゲーム分野", "2025年度実績", ["東北ゲームアワード2025", "12作品が予選で選ばれる中", "本校から3作品が予選通過!", "さらに1作品が"], "大賞受賞!", "", (150, 110, 190), "東北一!"),
    ("建築分野", "2025年度実績", ["【国家資格】2級建築施工管理技術検定", "(第一次検定)", "21人中21人合格", "4年連続合格率"], "100%", "全国合格率:45.0%", (140, 130, 80), None),
]
CW, CH = 600, 450
atlas = Image.new("RGB", (CW*4, CH*2), (255, 255, 255))
for i, (title, year, lines, big, small, col, bubble) in enumerate(NOTICES):
    cell = Image.new("RGB", (CW, CH), (255, 255, 255)); d = ImageDraw.Draw(cell)
    d.rectangle([0, 0, CW-1, CH-1], fill=col)
    d.rectangle([16, 16, CW-17, CH-17], fill=(252, 252, 252))
    d.rectangle([24, 24, CW-25, CH-25], outline=col, width=2)
    ft = jp(SANS, 40); fy = jp(SANS, 22)
    tw = d.textlength(title, font=ft); yw = d.textlength(f"({year})", font=fy)
    x0 = CW/2 - (tw + yw)/2
    d.text((x0, 45), title, font=ft, fill=(30, 30, 30)); d.text((x0 + tw, 60), f"({year})", font=fy, fill=(40, 40, 40))
    fl = jp(SANS, 24) if len(lines) < 5 else jp(SANS, 21)
    y = 110
    for ln in lines:
        ctext(d, CW/2, y, ln, fl, (50, 50, 50)); y += fl.size + 6
    if title != "ゲーム分野":
        ctext(d, CW/2, y + 4, "合格率", jp(SANS, 24), RED); y += 32
        ctext(d, CW/2, y, big, jp(SANS, 84), RED)
    else:
        ctext(d, CW/2, y + 10, big, jp(SANS, 64), RED)
    if small: ctext(d, CW/2, CH-58, small, jp(SANS, 16), (60, 60, 60))
    if bubble:
        bx0, by0 = CW-190, (y + 10 if title != "ゲーム分野" else y - 5)
        d.rounded_rectangle([bx0, by0, bx0+140, by0+50], 14, fill=RED)
        d.polygon([(bx0+20, by0+48), (bx0+10, by0+70), (bx0+45, by0+48)], fill=RED)
        ctext(d, bx0+70, by0+10, bubble, jp(SANS, 24), (255, 255, 255))
    for (px, py) in [(30, 30), (CW-30, 30), (30, CH-30), (CW-30, CH-30)]:      # 押しピン
        d.ellipse([px-9, py-9, px+9, py+9], fill=(215, 225, 230), outline=(150, 160, 165))
    atlas.paste(cell, ((i % 4)*CW, (i // 4)*CH))
atlas.save(os.path.join(OUT, "Lobby_Notices.png"))

# ---------- ハロウィンのフェルト切り抜き (透過PNG) ----------
W, H = 1024, 640
im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
OR = (245, 140, 40, 255)
def pumpkin(cx, cy, r):
    d.ellipse([cx-r, cy-r*0.85, cx+r, cy+r*0.85], fill=OR)
    d.rectangle([cx-r*0.12, cy-r*1.1, cx+r*0.12, cy-r*0.8], fill=OR)
    # 顔は抜き
    for s in (-1, 1):
        d.polygon([(cx+s*r*0.45, cy-r*0.15), (cx+s*r*0.2, cy-r*0.15), (cx+s*r*0.32, cy-r*0.42)], fill=(0, 0, 0, 0))
    d.chord([cx-r*0.55, cy-r*0.2, cx+r*0.55, cy+r*0.55], 0, 180, fill=(0, 0, 0, 0))
row1 = [(110, 130, 85), (290, 120, 95), (470, 135, 80), (640, 125, 90), (810, 130, 80)]
row3 = [(150, 520, 70), (320, 530, 75), (500, 515, 70), (680, 525, 75), (860, 520, 65)]
for p in row1 + row3: pumpkin(*p)
for (x, y) in [(40, 60), (960, 60), (60, 300), (980, 440), (560, 40)]:
    pts = [(x + 30*math.cos(a)*(1 if k % 2 == 0 else 0.45), y + 30*math.sin(a)*(1 if k % 2 == 0 else 0.45))
           for k, a in enumerate([math.pi/2*3 + i*math.pi/5 for i in range(10)])]
    d.polygon(pts, fill=OR)
f = jp(SANS, 118)
tw = d.textlength("HALLOWEEN", font=f)
d.rounded_rectangle([70, 230, 954, 420], 40, fill=OR)
d.text((W/2 - tw/2, 250), "HALLOWEEN", font=f, fill=(0, 0, 0, 0))
im.save(os.path.join(OUT, "Lobby_FeltHalloween.png"))

# ---------- 見学お礼の掲示 (オレンジ台紙 + カード) ----------
W, H = 900, 640
im = Image.new("RGB", (W, H), (240, 110, 40)); d = ImageDraw.Draw(im)
d.rectangle([310, 30, 590, 210], fill=(255, 255, 255))
ctext(d, 450, 70, "見学させていただき、", jp(SANS, 24), (40, 40, 40))
ctext(d, 450, 115, "ありがとうございました!!", jp(SANS, 22), (40, 40, 40))
for c in range(3):
    for r in range(3):
        if r == 0 and c == 1: continue
        x0 = 30 + c*290; y0 = 30 + r*205
        d.rectangle([x0, y0, x0+260, y0+180], fill=(252, 250, 245))
        for k in range(14):                               # 花柄の縁
            for (px, py) in [(x0+10+k*18, y0+8), (x0+10+k*18, y0+168)]:
                d.ellipse([px-4, py-4, px+4, py+4], fill=random.choice([(240, 150, 160), (150, 200, 140), (250, 200, 90)]))
        for ln in range(5):                               # 手書き風の線
            yy = y0 + 35 + ln*25
            pts = [(x0+20 + t*11, yy + random.uniform(-2, 2)) for t in range(random.randint(14, 20))]
            d.line(pts, fill=(80, 80, 90), width=2)
im.filter(ImageFilter.GaussianBlur(0.5)).save(os.path.join(OUT, "Lobby_ThankYou.png"))

# ---------- 表彰状 ----------
W, H = 600, 800
im = Image.new("RGB", (W, H), (250, 248, 238)); d = ImageDraw.Draw(im)
for k in range(0, W, 24):                                   # 唐草風の枠
    for (y) in (20, H-44):
        d.arc([k, y, k+26, y+24], 0, 360, fill=(120, 150, 90), width=3)
for k in range(0, H, 24):
    for x in (20, W-44):
        d.arc([x, k, x+24, k+26], 0, 360, fill=(120, 150, 90), width=3)
d.rectangle([60, 60, W-60, H-60], outline=(170, 150, 90), width=2)
ctext(d, W/2, 95, "表 彰 状", jp(SERIF, 64), (30, 30, 30))
d.text((90, 210), "大賞", font=jp(SERIF, 34), fill=(30, 30, 30))
fs = jp(SERIF, 26)
for i, ln in enumerate(["あなたはこの度の", "ゲームアワードにおいて", "頭書の成績をおさめました", "よってここに表彰します"]):
    d.text((90, 300 + i*48), ln, font=fs, fill=(40, 40, 40))
d.text((90, 560), "令和八年二月", font=jp(SERIF, 22), fill=(40, 40, 40))
d.text((90, 610), "ゲームアワード事務局", font=jp(SERIF, 28), fill=(30, 30, 30))
im.filter(ImageFilter.GaussianBlur(0.5)).save(os.path.join(OUT, "Lobby_Award.png"))

# ---------- 目録 (のし袋) ----------
W, H = 300, 600
im = Image.new("RGB", (W, H), (252, 252, 250)); d = ImageDraw.Draw(im)
f = jp(SERIF, 110)
d.text((95, 90), "目", font=f, fill=(20, 20, 20)); d.text((95, 220), "録", font=f, fill=(20, 20, 20))
d.polygon([(200, 20), (230, 20), (230, 200), (215, 180), (200, 200)], fill=(220, 50, 50))
d.line([(0, 420), (W, 400)], fill=(220, 50, 50), width=6); d.line([(0, 430), (W, 410)], fill=(240, 240, 240), width=4)
d.line([(0, 440), (W, 420)], fill=(220, 50, 50), width=6)
im.save(os.path.join(OUT, "Lobby_Mokuroku.png"))

# ---------- ロールアップバナー (市松模様。ロゴ・校名は写真に差し替えてください) ----------
W, H = 512, 1536
im = Image.new("RGB", (W, H), (255, 255, 255)); d = ImageDraw.Draw(im)
rows = 8; rh = H / rows
for r in range(rows):
    for c in range(2):
        if (r + c) % 2 == 0:
            d.rectangle([c*W/2, r*rh, (c+1)*W/2, (r+1)*rh], fill=(235, 120, 35))
im.save(os.path.join(OUT, "Lobby_Banner.png"))

# ---------- イーゼルのポスター ----------
W, H = 1000, 700
im = Image.new("RGB", (W, H), (255, 255, 255)); d = ImageDraw.Draw(im)
d.polygon([(0, 0), (260, 0), (0, 200)], fill=(220, 50, 50))
d.polygon([(W, H), (W-400, H), (W, H-260)], fill=(220, 50, 50))
for _ in range(40):
    x, y = random.uniform(0, W), random.uniform(0, H)
    d.polygon([(x, y-8), (x+3, y), (x, y+8), (x-3, y)], fill=random.choice([(240, 180, 60), (220, 60, 60)]))
ctext(d, W/2, 60, "二級建築士 学科試験", jp(SANS, 70), (40, 40, 40))
ctext(d, W/2, 160, "全員合格!", jp(SANS, 150), (220, 40, 40))
d.rectangle([200, 360, 800, 420], fill=(220, 50, 50))
ctext(d, W/2, 368, "建築専攻科 7名全員合格", jp(SANS, 40), (255, 250, 200))
d.rounded_rectangle([200, 450, 800, 640], 20, outline=(220, 50, 50), width=4)
ctext(d, W/2, 480, "初心者でも最短3年で", jp(SANS, 44), (60, 60, 60))
ctext(d, W/2, 550, "二級建築士の合格が目指せます。", jp(SANS, 40), (60, 60, 60))
im.save(os.path.join(OUT, "Lobby_EaselPoster.png"))

# ---------- 吊り下げポスター (受賞紹介) ----------
W, H = 700, 1100
im = Image.new("RGB", (W, H), (250, 250, 248)); d = ImageDraw.Draw(im)
ctext(d, W/2, 20, "最優秀賞受賞", jp(SERIF, 80), (120, 100, 40))
d.rectangle([20, 130, W-20, 700], fill=(70, 160, 80))
d.rectangle([35, 145, W-35, 685], fill=(250, 250, 248))
def photo(x0, y0, x1, y1, c1, c2):
    for k in range(int(y1-y0)):
        t = k/max(1, (y1-y0)); col = tuple(int(c1[j]*(1-t) + c2[j]*t) for j in range(3))
        d.line([(x0, y0+k), (x1, y0+k)], fill=col)
photo(50, 160, 340, 330, (150, 190, 230), (90, 120, 80))
photo(360, 160, 650, 330, (200, 200, 190), (120, 110, 100))
photo(50, 350, 250, 520, (230, 230, 225), (170, 170, 165))
photo(270, 350, 650, 520, (40, 40, 50), (90, 90, 110))
for i in range(6):
    d.text((50, 540 + i*24), "".join(random.choice(KANJI) for _ in range(24)), font=jp(SERIF, 18), fill=(60, 60, 60))
for i in range(3):
    x0 = 30 + i*220
    d.rectangle([x0, 730, x0+200, 1060], fill=(70, 160, 80)); d.rectangle([x0+8, 790, x0+192, 1052], fill=(250, 250, 248))
    d.ellipse([x0+120, 735, x0+190, 805], fill=(220, 190, 80))
    photo(x0+15, 810, x0+185, 930, (60, 70, 90), (150, 160, 170))
    for k in range(4): d.line([(x0+15, 950+k*22), (x0+185, 950+k*22)], fill=(150, 150, 150), width=3)
im.filter(ImageFilter.GaussianBlur(0.5)).save(os.path.join(OUT, "Lobby_HangingPoster.png"))

# ---------- パーティションの木目化粧板 (シームレス) ----------
N = 1024
def pnoise(sx, sy):
    w = rng.standard_normal((N, N)); F = np.fft.fft2(w)
    fy = np.fft.fftfreq(N)[:, None]; fx = np.fft.fftfreq(N)[None, :]
    r = np.real(np.fft.ifft2(F*np.exp(-2*(math.pi**2)*((fx*sx)**2 + (fy*sy)**2)))); return (r-r.mean())/r.std()
xx = np.arange(N)[None, :] * np.ones((N, 1))
warp = pnoise(30, 200)*40 + pnoise(8, 60)*6
rings = np.sin((xx + warp) * 2*math.pi/64 * 1.0)
grain = pnoise(1.0, 30)
img = np.array([222, 180, 120])[None, None, :] * (1 + 0.06*rings + 0.03*grain)[..., None]
cv2.imwrite(os.path.join(OUT, "Lobby_WoodLaminate_Albedo.png"), cv2.cvtColor(np.clip(img, 0, 255).astype(np.uint8), cv2.COLOR_RGB2BGR))
flat = np.zeros((N, N, 3), np.uint8); flat[..., 0] = 255; flat[..., 1] = 128; flat[..., 2] = 128
cv2.imwrite(os.path.join(OUT, "Lobby_WoodLaminate_Normal.png"), flat)
print("extra textures ok")
