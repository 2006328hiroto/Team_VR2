"""
WIZ風ロビー OBJ ジェネレーター v2 (リアル版)
単位: メートル / Y軸が上 / 右手系 (UnityのOBJインポートで自動変換されます)
各パーツは個別の `o` オブジェクト → Unity では子GameObjectとして分かれて入ります。
寸法を変えたい場合は数値を編集して `python3 build_lobby.py <出力フォルダ>` で再生成できます。
"""
import math, os, sys

OUT = sys.argv[1] if len(sys.argv) > 1 else "out"

# ---------------- 部屋のパラメータ ----------------
W, D, H = 20.0, 14.0, 4.2          # 幅(X) 奥行(Z) 天井高
CX, CZ, CR = 5.6, 11.6, 2.6        # 受付カウンター(円弧)の中心と半径
COUNTER_H = 1.05
CANOPY_Y = 2.55

# ---------------- マテリアル ----------------
# 名前: (色RGB, テクスチャ名 or None, テクスチャ1枚の実寸[m] (u, v))
MATERIALS = {
    "Floor_Granite":   ((1, 1, 1),          "Floor",     (1.2, 1.2)),
    "Wall_Granite":    ((1, 1, 1),          "Wall",      (2.4, 2.4)),
    "Ceiling_White":   ((1, 1, 1),          "Ceiling",   (1.0, 1.0)),
    "Wood_Pine":       ((1, 1, 1),          "WoodPlank", (1.2, 1.2)),
    "Wood_Top":        ((1, 1, 1),          "WoodBlock", (0.8, 0.8)),
    "Wood_Shelf":      ((1, 1, 1),          "WoodBlock", (0.8, 0.8)),
    "White_Paint":     ((0.95, 0.95, 0.94), None, (1, 1)),
    "Light_Panel":     ((1.00, 1.00, 0.98), None, (1, 1)),
    "Light_Frame":     ((0.92, 0.92, 0.92), None, (1, 1)),
    "Metal_Silver":    ((0.72, 0.73, 0.75), None, (1, 1)),
    "Glass":           ((0.78, 0.86, 0.90), None, (1, 1)),
    "Furniture_White": ((0.96, 0.96, 0.96), None, (1, 1)),
    "TV_Screen":       ((0.06, 0.06, 0.12), None, (1, 1)),
    "Black_Plastic":   ((0.05, 0.05, 0.05), None, (1, 1)),
    "Door_Mauve":      ((0.42, 0.30, 0.34), None, (1, 1)),
    "Door_Gray":       ((0.62, 0.62, 0.60), None, (1, 1)),
    "AED_Red":         ((0.78, 0.08, 0.10), None, (1, 1)),
    "Paper":           ((0.97, 0.97, 0.95), None, (1, 1)),
    "Plant_Green":     ((0.16, 0.38, 0.18), None, (1, 1)),
    "Pot_Beige":       ((0.72, 0.62, 0.46), None, (1, 1)),
    "Accent_Orange":   ((0.93, 0.47, 0.13), None, (1, 1)),
    "Booklet_Blue":    ((0.25, 0.45, 0.70), None, (1, 1)),
    "Booklet_Yellow":  ((0.92, 0.80, 0.25), None, (1, 1)),
    "Mat_Dark":        ((0.13, 0.14, 0.15), None, (1, 1)),
    "Tactile_Yellow":  ((0.55, 0.55, 0.52), None, (1, 1)),
    "Exterior_Asphalt":((0.28, 0.28, 0.29), None, (1, 1)),
    "Exterior_Sidewalk":((0.62, 0.60, 0.57), None, (1, 1)),
    "Exterior_Building":((0.78, 0.76, 0.72), None, (1, 1)),
    "Exterior_Window": ((0.25, 0.32, 0.40), None, (1, 1)),
    # ---- 展示棚の小物 ----
    "Wood_Diagonal":   ((1, 1, 1), "WoodDiagonal", (0.8, 0.8)),
    "Cert_A":          ((1, 1, 1), "Certificate_A", (1, 1)),
    "Cert_B":          ((1, 1, 1), "Certificate_B", (1, 1)),
    "Doc_Page":        ((1, 1, 1), "DocPage", (1, 1)),
    "Poster":          ((1, 1, 1), "Poster", (1, 1)),
    "IT_Pop":          ((1, 1, 1), "ITPop", (1, 1)),
    "Screen":          ((1, 1, 1), "Screen", (1, 1)),
    "Navy_Cover":      ((0.08, 0.10, 0.22), None, (1, 1)),
    "Metal_Gold":      ((0.80, 0.65, 0.30), None, (1, 1)),
    "Metal_Dark":      ((0.25, 0.25, 0.27), None, (1, 1)),
    "Acrylic":         ((0.92, 0.95, 0.97), None, (1, 1)),
    "Orange_Plastic":  ((0.98, 0.45, 0.05), None, (1, 1)),
    "Pumpkin_Orange":  ((0.95, 0.42, 0.06), None, (1, 1)),
    "Pumpkin_Face":    ((0.05, 0.04, 0.03), None, (1, 1)),
    "Toy_Orange":      ((0.95, 0.40, 0.08), None, (1, 1)),
    "Toy_Yellow":      ((0.95, 0.78, 0.10), None, (1, 1)),
    "Toy_White":       ((0.93, 0.93, 0.92), None, (1, 1)),
    "Toy_Red":         ((0.75, 0.08, 0.08), None, (1, 1)),
    "Toy_Window":      ((0.10, 0.13, 0.16), None, (1, 1)),
    "Rubber_Black":    ((0.06, 0.06, 0.06), None, (1, 1)),
    "Trunk_Brown":     ((0.42, 0.33, 0.22), None, (1, 1)),
    "Leaf_Green":      ((0.12, 0.33, 0.28), None, (1, 1)),
    "Succulent_Green": ((0.35, 0.55, 0.35), None, (1, 1)),
    "Soil":            ((0.20, 0.15, 0.10), None, (1, 1)),
    "Pot_Wicker":      ((0.55, 0.48, 0.38), None, (1, 1)),
    "Persimmon":       ((0.95, 0.45, 0.05), None, (1, 1)),
    "Maple_Red":       ((0.80, 0.15, 0.05), None, (1, 1)),
    "Maple_Orange":    ((0.95, 0.50, 0.08), None, (1, 1)),
    "Chestnut":        ((0.35, 0.18, 0.08), None, (1, 1)),
    "Speaker_Gray":    ((0.22, 0.24, 0.26), None, (1, 1)),
    "Hat_Purple":      ((0.50, 0.25, 0.70), None, (1, 1)),
    # ---- 追加分 ----
    "Felt_Black":      ((0.06, 0.06, 0.06), None, (1, 1)),
    "Felt_Orange":     ((0.95, 0.45, 0.08), None, (1, 1)),
    "Felt_Purple":     ((0.50, 0.30, 0.80), None, (1, 1)),
    "Pumpkin_Yellow":  ((0.98, 0.70, 0.08), None, (1, 1)),
    "Frame_Brown":     ((0.25, 0.14, 0.10), None, (1, 1)),
    "Carbon":          ((0.10, 0.10, 0.11), None, (1, 1)),
    "Model_Stone":     ((0.55, 0.53, 0.50), None, (1, 1)),
    "Model_Wood_Dark": ((0.22, 0.17, 0.14), None, (1, 1)),
    "Model_Roof":      ((0.15, 0.15, 0.16), None, (1, 1)),
    "Model_Gold":      ((0.72, 0.60, 0.38), None, (1, 1)),
    "Model_Pink":      ((0.88, 0.72, 0.68), None, (1, 1)),
    "Lamp_Red":        ((0.95, 0.10, 0.08), None, (1, 1)),
    "Whiteboard_Gloss":((0.96, 0.97, 0.97), None, (1, 1)),
    "Acrylic_Sheet":   ((0.92, 0.95, 0.97), None, (1, 1)),
    "Wood_Laminate":   ((1, 1, 1), "WoodLaminate", (0.8, 0.8)),
    "Notices":         ((1, 1, 1), "Notices", (1, 1)),
    "Felt_Halloween":  ((1, 1, 1), "FeltHalloween", (1, 1)),
    "ThankYou":        ((1, 1, 1), "ThankYou", (1, 1)),
    "Award":           ((1, 1, 1), "Award", (1, 1)),
    "Mokuroku":        ((1, 1, 1), "Mokuroku", (1, 1)),
    "Banner":          ((1, 1, 1), "Banner", (1, 1)),
    "EaselPoster":     ((1, 1, 1), "EaselPoster", (1, 1)),
    "HangingPoster":   ((1, 1, 1), "HangingPoster", (1, 1)),
}

DECAL_TEX = {"Certificate_A", "Certificate_B", "DocPage", "Poster", "ITPop", "Screen",
             "Notices", "FeltHalloween", "ThankYou", "Award", "Mokuroku", "Banner", "EaselPoster", "HangingPoster"}
CUTOUT_TEX = {"FeltHalloween"}

# ---------------- メッシュ構築 ----------------
def _normal(pts):
    a, b, c = pts[0], pts[1], pts[2]
    u = (b[0]-a[0], b[1]-a[1], b[2]-a[2]); v = (c[0]-a[0], c[1]-a[1], c[2]-a[2])
    n = (u[1]*v[2]-u[2]*v[1], u[2]*v[0]-u[0]*v[2], u[0]*v[1]-u[1]*v[0])
    l = math.sqrt(sum(x*x for x in n)) or 1
    return (n[0]/l, n[1]/l, n[2]/l)

def xform(tx=0, ty=0, tz=0, yaw=0, pitch=0, pivot=(0, 0, 0), roll=0, scale=1.0):
    """ローカル → ワールド。scale → pitch(X軸) → roll(Z軸) → yaw(Y軸) の順に回転して移動"""
    cy, sy = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    cp, sp = math.cos(math.radians(pitch)), math.sin(math.radians(pitch))
    cr, sr = math.cos(math.radians(roll)), math.sin(math.radians(roll))
    def f(p):
        x, y, z = p[0]*scale-pivot[0], p[1]*scale-pivot[1], p[2]*scale-pivot[2]
        y, z = y*cp - z*sp, y*sp + z*cp
        x, y = x*cr - y*sr, x*sr + y*cr
        x, y, z = x+pivot[0], y+pivot[1], z+pivot[2]
        x, z = x*cy + z*sy, -x*sy + z*cy
        return (x+tx, y+ty, z+tz)
    return f

class Obj:
    def __init__(self, name):
        self.name = name
        self.faces = []   # (material, pts, uvs or None)

    def quad(self, mat, pts, normal=None, uvs=None):
        if normal is not None:
            n = _normal(pts)
            if n[0]*normal[0] + n[1]*normal[1] + n[2]*normal[2] < 0:
                pts = pts[::-1]
                if uvs: uvs = uvs[::-1]
        self.faces.append((mat, pts, uvs))

    def box(self, mat, x0, y0, z0, x1, y1, z1, skip=(), xf=None):
        x0, x1 = min(x0, x1), max(x0, x1)
        y0, y1 = min(y0, y1), max(y0, y1)
        z0, z1 = min(z0, z1), max(z0, z1)
        F = {
            "+y": ([(x0,y1,z0),(x0,y1,z1),(x1,y1,z1),(x1,y1,z0)], (0,1,0)),
            "-y": ([(x0,y0,z0),(x1,y0,z0),(x1,y0,z1),(x0,y0,z1)], (0,-1,0)),
            "+x": ([(x1,y0,z0),(x1,y1,z0),(x1,y1,z1),(x1,y0,z1)], (1,0,0)),
            "-x": ([(x0,y0,z0),(x0,y0,z1),(x0,y1,z1),(x0,y1,z0)], (-1,0,0)),
            "+z": ([(x0,y0,z1),(x1,y0,z1),(x1,y1,z1),(x0,y1,z1)], (0,0,1)),
            "-z": ([(x0,y0,z0),(x0,y1,z0),(x1,y1,z0),(x1,y0,z0)], (0,0,-1)),
        }
        for k, (pts, n) in F.items():
            if k in skip: continue
            if xf:
                c = (sum(p[0] for p in pts)/4, sum(p[1] for p in pts)/4, sum(p[2] for p in pts)/4)
                a = xf(c); b = xf((c[0]+n[0], c[1]+n[1], c[2]+n[2]))
                n = (b[0]-a[0], b[1]-a[1], b[2]-a[2])
                pts = [xf(p) for p in pts]
            self.quad(mat, pts, n)

    def cylinder(self, mat, cx, cz, r, y0, y1, seg=16, caps=True, r_top=None):
        rt = r if r_top is None else r_top
        for i in range(seg):
            a0 = 2*math.pi*i/seg; a1 = 2*math.pi*(i+1)/seg
            am = (a0+a1)/2
            b0 = (cx+r*math.cos(a0), cz+r*math.sin(a0)); b1 = (cx+r*math.cos(a1), cz+r*math.sin(a1))
            t0 = (cx+rt*math.cos(a0), cz+rt*math.sin(a0)); t1 = (cx+rt*math.cos(a1), cz+rt*math.sin(a1))
            s0, s1 = r*a0, r*a1
            self.quad(mat, [(b0[0],y0,b0[1]),(b1[0],y0,b1[1]),(t1[0],y1,t1[1]),(t0[0],y1,t0[1])],
                      (math.cos(am),0,math.sin(am)), uvs=[(s0,y0),(s1,y0),(s1,y1),(s0,y1)])
            if caps:
                self.quad(mat, [(cx,y1,cz),(t0[0],y1,t0[1]),(t1[0],y1,t1[1])], (0,1,0))
                self.quad(mat, [(cx,y0,cz),(b0[0],y0,b0[1]),(b1[0],y0,b1[1])], (0,-1,0))

    def sphere(self, mat, cx, cy, cz, rx, ry, rz, seg=12, rings=8):
        for j in range(rings):
            p0 = math.pi*j/rings - math.pi/2; p1 = math.pi*(j+1)/rings - math.pi/2
            for i in range(seg):
                a0 = 2*math.pi*i/seg; a1 = 2*math.pi*(i+1)/seg
                def P(a, p): return (cx+rx*math.cos(p)*math.cos(a), cy+ry*math.sin(p), cz+rz*math.cos(p)*math.sin(a))
                pts = [P(a0,p0), P(a1,p0), P(a1,p1), P(a0,p1)]
                am, pm = (a0+a1)/2, (p0+p1)/2
                self.quad(mat, pts, (math.cos(pm)*math.cos(am), math.sin(pm), math.cos(pm)*math.sin(am)))

    def arc(self, mat, cx, cz, r0, r1, a0, a1, y0, y1, seg=48, sides=("out","in","top","bot","ends")):
        """円弧状の厚みのある板 (角度は度, XZ平面, 0°=+X, 90°=+Z)。曲面のUVは弧長で展開"""
        A0, A1 = math.radians(a0), math.radians(a1)
        def P(r, a): return (cx + r*math.cos(a), cz + r*math.sin(a))
        for i in range(seg):
            t0 = A0 + (A1-A0)*i/seg; t1 = A0 + (A1-A0)*(i+1)/seg
            tm = (t0+t1)/2; d = (math.cos(tm), 0, math.sin(tm))
            o0, o1, i0, i1 = P(r1,t0), P(r1,t1), P(r0,t0), P(r0,t1)
            if "out" in sides:
                s0, s1 = r1*(t0-A0), r1*(t1-A0)
                self.quad(mat, [(o0[0],y0,o0[1]),(o1[0],y0,o1[1]),(o1[0],y1,o1[1]),(o0[0],y1,o0[1])], d,
                          uvs=[(s0,y0),(s1,y0),(s1,y1),(s0,y1)])
            if "in" in sides and r0 > 0:
                s0, s1 = r0*(t0-A0), r0*(t1-A0)
                self.quad(mat, [(i0[0],y0,i0[1]),(i1[0],y0,i1[1]),(i1[0],y1,i1[1]),(i0[0],y1,i0[1])], (-d[0],0,-d[2]),
                          uvs=[(s0,y0),(s1,y0),(s1,y1),(s0,y1)])
            for key, yy, nn in (("top", y1, 1), ("bot", y0, -1)):
                if key in sides:
                    sm0, sm1 = r1*(t0-A0), r1*(t1-A0)
                    self.quad(mat, [(i0[0],yy,i0[1]),(o0[0],yy,o0[1]),(o1[0],yy,o1[1]),(i1[0],yy,i1[1])], (0,nn,0),
                              uvs=[(sm0,r0),(sm0,r1),(sm1,r1),(sm1,r0)])
        if "ends" in sides:
            for t, s in ((A0, -1), (A1, 1)):
                a, b = P(r0, t), P(r1, t)
                tan = (-math.sin(t)*s, 0, math.cos(t)*s)
                self.quad(mat, [(a[0],y0,a[1]),(b[0],y0,b[1]),(b[0],y1,b[1]),(a[0],y1,a[1])], tan)

objects = []
def new(name):
    o = Obj(name); objects.append(o); return o

# ================= 建物 =================
o = new("Floor")
o.quad("Floor_Granite", [(0,0,0),(0,0,D),(W,0,D),(W,0,0)], (0,1,0))

o = new("Ceiling")
o.quad("Ceiling_White", [(0,H,0),(W,H,0),(W,H,D),(0,H,D)], (0,-1,0))

o = new("Wall_North")
o.quad("Wall_Granite", [(0,0,D),(W,0,D),(W,H,D),(0,H,D)], (0,0,-1))

o = new("Wall_South")
o.quad("Wall_Granite", [(0,0,0),(0,H,0),(W,H,0),(W,0,0)], (0,0,1))

o = new("Wall_East")
o.quad("Wall_Granite", [(W,2.8,0),(W,H,0),(W,H,D),(W,2.8,D)], (-1,0,0))
o.quad("Wall_Granite", [(W,0,0),(W,2.8,0),(W,2.8,3.5),(W,0,3.5)], (-1,0,0))
o = new("Glass_East")
o.box("Glass", W-0.015, 0, 3.5, W, 2.8, D)
o = new("Glass_East_Mullions")
for z in [3.5, 6.0, 8.5, 11.0, D]:
    o.box("Metal_Silver", W-0.1, 0, z-0.06, W, 2.8, z)
o.box("Metal_Silver", W-0.1, 2.75, 3.5, W, 2.85, D)

o = new("Wall_West")
o.quad("Wall_Granite", [(0,3.0,0),(0,3.0,D),(0,H,D),(0,H,0)], (1,0,0))
o.quad("Wall_Granite", [(0,0,0),(0,0,1.5),(0,3.0,1.5),(0,3.0,0)], (1,0,0))
o.quad("Wall_Granite", [(0,0,8.5),(0,0,D),(0,3.0,D),(0,3.0,8.5)], (1,0,0))

o = new("Entrance_Glass")
o.box("Glass", -0.015, 0, 1.5, 0, 3.0, 8.5)
o = new("Entrance_Frames")
for z in [1.5, 3.25, 5.0, 6.75, 8.5]:
    o.box("Metal_Silver", -0.06, 0, z-0.04, 0.05, 3.0, z+0.04)
o.box("Metal_Silver", -0.06, 2.3, 1.5, 0.05, 2.42, 8.5)
o.box("Metal_Silver", -0.06, 2.92, 1.5, 0.05, 3.04, 8.5)
o.box("Metal_Silver", -0.06, 0, 1.5, 0.05, 0.05, 8.5)
o.box("Metal_Silver", 0.05, 2.0, 1.5, 0.08, 2.42, 1.9)   # ドアセンサー/表示
o = new("Entrance_Mat")
o.box("Mat_Dark", 0.05, 0, 3.0, 2.5, 0.012, 7.0)

o = new("Tactile_Paving")                 # 点字ブロック
for k in range(12):
    x = 0.3 + k*0.3
    o.box("Tactile_Yellow", x, 0, 4.7, x+0.3, 0.005, 5.0)
    for a in range(3):
        for b in range(3):
            o.cylinder("Tactile_Yellow", x+0.06+a*0.09, 4.76+b*0.09, 0.012, 0.005, 0.01, seg=6)

o = new("Pillar_Round")
o.cylinder("Wall_Granite", 1.6, 2.0, 0.38, 0, H, seg=32, caps=False)

# 天井照明: 1灯ずつ別オブジェクト (Unityスクリプトがここにライトを置きます)
li = 1
for x in [3.0, 7.0, 11.0, 15.0, 18.5]:
    for z in [2.5, 6.0, 9.5, 12.5]:
        if 0.5 < x < 10.2 and z > 10.0:      # 事務室の上は照明なし
            continue
        o = new(f"LightPanel_{li:02d}"); li += 1
        o.box("Light_Frame", x-0.32, H-0.015, z-0.32, x+0.32, H, z+0.32, skip=("-y",))
        o.box("Light_Frame", x-0.32, H-0.02, z-0.32, x+0.32, H-0.015, z-0.29)
        o.box("Light_Frame", x-0.32, H-0.02, z+0.29, x+0.32, H-0.015, z+0.32)
        o.box("Light_Frame", x-0.32, H-0.02, z-0.29, x-0.29, H-0.015, z+0.29)
        o.box("Light_Frame", x+0.29, H-0.02, z-0.29, x+0.32, H-0.015, z+0.29)
        o.quad("Light_Panel", [(x-0.29,H-0.016,z-0.29),(x+0.29,H-0.016,z-0.29),(x+0.29,H-0.016,z+0.29),(x-0.29,H-0.016,z+0.29)], (0,-1,0))
di = 1
for x in [1.5, 5.0, 9.0, 13.0, 17.0]:
    for z in [1.2, 4.3, 7.8, 11.0]:
        if x < 10.2 and z > 10.0: continue
        o = new(f"Downlight_{di:02d}"); di += 1
        o.cylinder("Light_Frame", x, z, 0.09, H-0.012, H, seg=20, caps=False)
        o.cylinder("Light_Panel", x, z, 0.07, H-0.012, H-0.011, seg=20)
o = new("Ceiling_AirCon")
for (x, z) in [(9.0, 6.0), (16.5, 4.0)]:
    o.box("White_Paint", x-0.45, H-0.07, z-0.45, x+0.45, H, z+0.45)
    o.box("Mat_Dark", x-0.25, H-0.071, z-0.25, x+0.25, H-0.07, z+0.25)
    for s in (-1, 1):
        o.box("Black_Plastic", x-0.35, H-0.071, z+s*0.36-0.04, x+0.35, H-0.07, z+s*0.36+0.04)
o = new("Ceiling_Speakers")
for (x, z) in [(10.5, 0.12), (13.6, 0.12)]:
    o.box("Black_Plastic", x-0.12, 2.9, z, x+0.12, 3.3, z+0.18)

# ================= 受付まわり =================
A0, A1 = 180, 360
o = new("Reception_Counter_Body")        # 縦張りの木の前板
o.arc("Wood_Pine", CX, CZ, CR-0.04, CR, A0, A1, 0.10, 0.88, seg=64)
o.arc("White_Paint", CX, CZ, CR-0.55, CR-0.51, A0, A1, 0.0, 0.88, seg=48, sides=("out","in","top","ends"))
o = new("Reception_Counter_Base")        # 足元の白い帯(少し引っ込める)
o.arc("White_Paint", CX, CZ, CR-0.5, CR-0.015, A0, A1, 0.0, 0.10, seg=64)
o = new("Reception_Counter_Band")        # 天板下の白い帯
o.arc("White_Paint", CX, CZ, CR-0.5, CR+0.025, A0, A1, 0.88, 0.985, seg=64)
o = new("Reception_Counter_Top")         # 集成材の天板
o.arc("Wood_Top", CX, CZ, CR-0.56, CR+0.07, A0, A1, 0.985, COUNTER_H, seg=64)
o = new("Reception_Desk_Inner")
o.arc("Wood_Top", CX, CZ, CR-1.25, CR-0.6, A0+8, A1-8, 0.70, 0.73, seg=40)
o = new("Reception_Canopy")              # 上部の白い円弧ひさし
o.arc("White_Paint", CX, CZ, CR-0.9, CR+0.35, A0, A1, CANOPY_Y, CANOPY_Y+0.32, seg=72)
o.arc("Light_Panel", CX, CZ, CR-0.4, CR-0.38, A0+5, A1-5, CANOPY_Y-0.002, CANOPY_Y, seg=48, sides=("bot",))  # 間接照明ライン
o = new("Reception_Canopy_Poles")
for ang in (232, 308):
    a = math.radians(ang); r = CR - 0.25
    o.cylinder("Metal_Silver", CX + r*math.cos(a), CZ + r*math.sin(a), 0.045, COUNTER_H, CANOPY_Y, seg=20)

o = new("Office_Window_Counter")         # 入口横のまっすぐな窓口
o.box("Wood_Pine", 0.6, 0.10, 9.2, 2.8, 0.88, 9.24)
o.box("White_Paint", 0.6, 0.0, 9.22, 2.8, 0.10, 9.7)
o.box("White_Paint", 0.6, 0.88, 9.2, 2.8, 0.985, 9.7)
o.box("Wood_Top", 0.6, 0.985, 9.13, 2.85, 1.04, 9.78)
o.box("White_Paint", 0.5, 2.4, 9.0, 2.9, 2.7, 10.0)
o.box("Light_Panel", 0.6, 2.398, 9.2, 2.8, 2.4, 9.3)

o = new("Office_Block")
o.box("White_Paint", 0.3, 0, 10.0, 0.5, 2.7, D)
o.box("White_Paint", 9.6, 0, 10.6, 10.0, 2.7, D)
o.box("White_Paint", 3.0, 0, 11.6, 9.6, 2.7, 11.8)
o.box("White_Paint", 0.5, 2.4, 10.0, 3.0, 2.7, 11.8)
o.box("White_Paint", 2.8, 0, 10.0, 3.0, 2.7, 11.8)
o.box("White_Paint", 0.3, 2.7, 9.0, 10.0, 2.95, D)
o = new("Office_Window_Glass")
o.box("Glass", 0.5, 1.04, 9.97, 2.8, 2.4, 9.99)
o = new("Office_Door")
o.box("Door_Gray", 3.5, 0, 11.56, 4.4, 2.1, 11.6)
o.box("Metal_Silver", 4.22, 0.98, 11.48, 4.34, 1.0, 11.56)
o.box("White_Paint", 3.45, 0, 11.55, 3.5, 2.15, 11.6); o.box("White_Paint", 4.4, 0, 11.55, 4.45, 2.15, 11.6)
o.box("White_Paint", 3.45, 2.1, 11.55, 4.45, 2.15, 11.6)

o = new("Sign_Wall_Wood")                # ロゴの木の壁 (横張り板)
o.box("Wood_Pine", 4.6, 1.1, 11.52, 7.6, 2.55, 11.6)
o = new("Sign_Logo_Plate")               # ロゴ画像を貼る板
o.box("Metal_Silver", 5.4, 1.95, 11.46, 6.8, 2.4, 11.52)
o = new("Sign_Shelf_White")
o.box("White_Paint", 4.6, 1.6, 11.1, 9.6, 1.8, 11.52)
o = new("Wall_Switches")
o.box("White_Paint", 3.0, 1.2, 11.58, 3.12, 1.32, 11.6)

o = new("Display_Niche")
o.box("White_Paint", 8.3, 0, 10.6, 9.6, 1.3, 11.6)
o.box("Wood_Top", 8.3, 1.3, 10.6, 9.6, 1.33, 11.6)
o = new("Award_Frames")
for i, x in enumerate([8.4, 8.75, 9.05, 9.3]):
    h = 0.38 - 0.06*i
    o.box("Wood_Top" if i % 2 == 0 else "Black_Plastic", x, 1.33, 11.38, x+0.26, 1.33+h, 11.42)
    o.box("Paper", x+0.03, 1.36, 11.375, x+0.23, 1.30+h, 11.38)
o = new("AED_Box")
o.box("White_Paint", 8.35, 0.95, 10.5, 8.85, 1.45, 10.6)
o.box("AED_Red", 8.45, 1.02, 10.485, 8.75, 1.32, 10.5)

for n, x in ((1, 8.9), (2, 9.7)):
    o = new(f"Magazine_Rack_{n:02d}")
    o.box("Wood_Shelf", x, 0, 10.1, x+0.75, 0.75, 10.55)
    o.box("Wood_Shelf", x, 0.75, 10.38, x+0.75, 1.15, 10.55)
    o.box("Wood_Shelf", x, 0.75, 10.1, x+0.03, 1.0, 10.38); o.box("Wood_Shelf", x+0.72, 0.75, 10.1, x+0.75, 1.0, 10.38)
    o.box("Black_Plastic", x+0.37, 0.05, 10.09, x+0.38, 0.7, 10.1)
    for k in range(2):
        z0 = 10.1 + 0.13*k; y0 = 0.75 + 0.17*k
        o.box("Wood_Shelf", x+0.03, y0, z0, x+0.72, y0+0.16, z0+0.02)
        for b in range(4):
            mat = ["Booklet_Blue", "Paper", "Booklet_Yellow", "Accent_Orange"][(b+k+n) % 4]
            bx = x + 0.05 + b*0.165
            o.box(mat, bx, y0+0.05, z0+0.025, bx+0.15, y0+0.33, z0+0.045, xf=xform(pitch=-15, pivot=(0, y0+0.05, z0+0.025)))

o = new("Back_Hall_Opening")
o.box("Mat_Dark", 10.05, 0, 13.0, 11.2, 2.7, 13.02)
o = new("TV_Wall")
o.box("White_Paint", 11.2, 0, 13.0, 14.8, 2.7, D)
o.box("White_Paint", 10.0, 2.7, 11.8, 14.8, 2.95, D)
o = new("TV_Desk")
o.box("Wood_Top", 11.4, 0.70, 12.4, 14.6, 0.74, 13.0)
o.box("Wood_Shelf", 11.4, 0.0, 12.4, 11.45, 0.70, 13.0)
o.box("Wood_Shelf", 14.55, 0.0, 12.4, 14.6, 0.70, 13.0)
o.box("Wood_Pine", 11.2, 0.0, 12.97, 14.8, 0.7, 13.0)
o = new("TV_Monitor")
o.box("Black_Plastic", 11.85, 1.25, 12.93, 14.15, 2.55, 12.98)
o = new("TV_Screen")                     # 画面だけ別オブジェクト(動画テクスチャ用)
o.quad("TV_Screen", [(11.88,1.28,12.928),(14.12,1.28,12.928),(14.12,2.52,12.928),(11.88,2.52,12.928)], (0,0,-1),
       uvs=[(0,0),(1,0),(1,1),(0,1)])
o = new("PC_Tower")
o.box("Black_Plastic", 11.6, 0.0, 12.5, 11.8, 0.42, 12.95)
o = new("Game_Console")
o.box("Furniture_White", 11.55, 0.74, 12.7, 11.65, 1.12, 12.95)
o = new("Cables")
o.box("Black_Plastic", 11.8, 0.0, 12.7, 13.0, 0.01, 12.72)

# ================= 展示棚 & 掲示板 =================
o = new("Elevator_Door")
o.box("Metal_Silver", 4.55, 0, 0.0, 6.05, 2.3, 0.06)
o.box("Door_Mauve", 4.65, 0, 0.06, 5.95, 2.2, 0.08)
o.box("Black_Plastic", 5.295, 0, 0.08, 5.305, 2.2, 0.085)
o.box("Paper", 4.85, 1.45, 0.08, 5.1, 1.6, 0.085); o.box("Paper", 5.5, 1.45, 0.08, 5.75, 1.6, 0.085)
o = new("Elevator_Button")
o.box("Metal_Silver", 6.25, 1.0, 0.0, 6.35, 1.2, 0.02)

o = new("Fire_Extinguisher")
o.cylinder("AED_Red", 3.5, 0.15, 0.07, 0, 0.5, seg=16)
o.cylinder("Black_Plastic", 3.5, 0.15, 0.02, 0.5, 0.6, seg=8)
o = new("Easel_Board")
for xl in (2.8, 3.75):
    o.box("Wood_Shelf", xl, 0, 0.55, xl+0.04, 1.6, 0.59, xf=xform(pitch=8, pivot=(0, 0, 0.57)))
o.box("Paper", 2.75, 0.55, 0.62, 3.85, 1.65, 0.64, xf=xform(pitch=8, pivot=(0, 0, 0.57)))
o.box("Accent_Orange", 2.85, 0.75, 0.645, 3.3, 1.05, 0.65, xf=xform(pitch=8, pivot=(0, 0, 0.57)))

# 展示棚と小物は shelf_props.py で作ります
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "shelf_props.py"), encoding="utf-8").read())
shelf_x0, cols, col_w = SHELF_X0, COLS, COL_W

# ホワイトボード・パーティション・バナー・イーゼル・吊り下げポスターは lobby_extras.py で作ります
exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "lobby_extras.py"), encoding="utf-8").read())



# ================= 外まわり (ガラス越しに見える景色。不要なら Exterior_* を削除) =================
o = new("Exterior_Sidewalk")
o.box("Exterior_Sidewalk", -6, -0.02, -10, 0, 0, D+10)
o.box("Exterior_Sidewalk", W, -0.02, -10, W+5, 0, D+10)
o = new("Exterior_Road")
o.box("Exterior_Asphalt", -30, -0.04, -10, -6, -0.02, D+10)
o.box("Exterior_Asphalt", W+5, -0.04, -10, W+30, -0.02, D+10)
o = new("Exterior_Buildings")
for (x0, z0, x1, z1, h) in [(-40, -8, -30, 6, 9), (-40, 8, -32, 22, 6), (W+30, -5, W+42, 10, 12), (W+30, 12, W+40, 24, 7)]:
    o.box("Exterior_Building", x0, -0.04, z0, x1, h, z1)
    side = x1 if x0 < 0 else x0
    sgn = 0.02 if x0 < 0 else -0.02
    for fy in range(1, int(h // 3) + 1):
        y = fy*3 - 1.8
        for zz in range(int(z0)+1, int(z1)-1, 3):
            o.box("Exterior_Window", side, y, zz, side+sgn, y+1.4, zz+1.8)
o = new("Exterior_Canopy")                   # 入口の外のひさし
o.box("White_Paint", -4, 3.0, 1.0, 0, 3.3, 9.0)
for z in (1.5, 8.5):
    o.cylinder("Metal_Silver", -3.6, z, 0.1, 0, 3.0, seg=16)

# ================= テーブル & 椅子 =================
def table(name, x0, z0, w=1.25, d=0.75, h=0.74):
    o = new(name)
    o.box("Furniture_White", x0, h-0.022, z0, x0+w, h, z0+d)
    o.box("Furniture_White", x0+0.03, h-0.08, z0+0.03, x0+w-0.03, h-0.022, z0+0.05)
    o.box("Furniture_White", x0+0.03, h-0.08, z0+d-0.05, x0+w-0.03, h-0.022, z0+d-0.03)
    t = 0.035
    for (lx, lz) in [(x0+0.02, z0+0.02), (x0+w-t-0.02, z0+0.02), (x0+0.02, z0+d-t-0.02), (x0+w-t-0.02, z0+d-t-0.02)]:
        o.box("Furniture_White", lx, 0, lz, lx+t, h-0.022, lz+t)

def chair(name, x, z, yaw):
    """ローカル: 座面中心が原点, 前は+Z, 背もたれは-Z側 (IKEA TEODORES風)"""
    o = new(name)
    f = xform(tx=x, tz=z, yaw=yaw)
    sw, sd2, sh = 0.44, 0.42, 0.45
    # 座面(前縁を少し丸める)
    o.box("Furniture_White", -sw/2, sh-0.02, -sd2/2, sw/2, sh, sd2/2-0.02, xf=f)
    o.box("Furniture_White", -sw/2, sh-0.035, sd2/2-0.02, sw/2, sh-0.005, sd2/2, xf=f)
    o.box("Furniture_White", -sw/2+0.02, sh-0.06, -sd2/2+0.02, sw/2-0.02, sh-0.02, -sd2/2+0.05, xf=f)
    t = 0.028
    # 前脚(やや外に開く)
    for sx in (-1, 1):
        o.box("Furniture_White", sx*(sw/2-0.02)-t/2, 0, sd2/2-0.05, sx*(sw/2-0.02)+t/2, sh-0.02, sd2/2-0.05+t,
              xf=lambda p, sx=sx: f((p[0] + sx*0.03*(1-p[1]/sh), p[1], p[2] + 0.02*(1-p[1]/sh))))
    # 後脚は背もたれまで伸びる(後ろに傾斜)
    for sx in (-1, 1):
        o.box("Furniture_White", sx*(sw/2-0.02)-t/2, 0, -sd2/2+0.01, sx*(sw/2-0.02)+t/2, 0.84, -sd2/2+0.01+t,
              xf=lambda p, sx=sx: f((p[0] + sx*0.02*max(0, 1-p[1]/sh), p[1], p[2] - 0.06*abs(p[1]-sh)/sh)))
    # 曲面の背もたれ(座る人を包むように両端が前へ)
    seg = 6; R = 0.6; TH = 0.018
    def bp(a, y, r):
        lean = -0.06*(y-sh)/sh
        return (r*math.sin(a), y, -sd2/2 + 0.03 + (R - r*math.cos(a)) + lean)
    def dirw(p, n):
        a = f(p); b = f((p[0]+n[0], p[1]+n[1], p[2]+n[2]))
        return (b[0]-a[0], b[1]-a[1], b[2]-a[2])
    for i in range(seg):
        a0 = -0.36 + 0.72*i/seg; a1 = -0.36 + 0.72*(i+1)/seg; am = (a0+a1)/2
        for r, sgn in ((R, 1), (R-TH, -1)):
            pl = [bp(a0, 0.62, r), bp(a1, 0.62, r), bp(a1, 0.84, r), bp(a0, 0.84, r)]
            nl = (math.sin(am)*sgn, 0, -math.cos(am)*sgn)
            o.quad("Furniture_White", [f(p) for p in pl], dirw(pl[0], nl))
        for y, ny in ((0.62, -1), (0.84, 1)):
            pl = [bp(a0, y, R), bp(a1, y, R), bp(a1, y, R-TH), bp(a0, y, R-TH)]
            o.quad("Furniture_White", [f(p) for p in pl], dirw(pl[0], (0, ny, 0)))
    for a, sgn in ((-0.36, -1), (0.36, 1)):
        pl = [bp(a, 0.62, R), bp(a, 0.62, R-TH), bp(a, 0.84, R-TH), bp(a, 0.84, R)]
        o.quad("Furniture_White", [f(p) for p in pl], dirw(pl[0], (sgn*math.cos(a), 0, sgn*math.sin(a))))

ti = 1; ci = 1
for gx in [8.0, 11.2, 14.4]:
    gz = 2.6
    for k in range(2):
        tx = gx + k*1.25
        table(f"Table_{ti:02d}", tx, gz); ti += 1
        for cxk in (tx + 0.32, tx + 0.93):
            chair(f"Chair_{ci:02d}", cxk, gz - 0.12, 0); ci += 1        # 南側(棚側)の椅子 → +Z向き
            chair(f"Chair_{ci:02d}", cxk, gz + 0.87, 180); ci += 1      # 北側の椅子 → -Z向き

# ================= 書き出し =================
os.makedirs(OUT, exist_ok=True)
parts_dir = os.path.join(OUT, "parts"); os.makedirs(parts_dir, exist_ok=True)

def write_mtl(path, texdir):
    with open(path, "w") as f:
        for m, (rgb, tex, _) in MATERIALS.items():
            f.write(f"newmtl {m}\nKa 0 0 0\nKd {rgb[0]:.3f} {rgb[1]:.3f} {rgb[2]:.3f}\nKs 0.1 0.1 0.1\nNs 60\n")
            if m == "Glass": f.write("d 0.25\nTr 0.75\n")
            if m == "Light_Panel": f.write("Ke 1 1 1\n")
            if tex in DECAL_TEX:
                f.write(f"map_Kd {texdir}Lobby_{tex}.png\n")
                if tex in CUTOUT_TEX: f.write(f"map_d {texdir}Lobby_{tex}.png\n")
            elif tex:
                f.write(f"map_Kd {texdir}Lobby_{tex}_Albedo.png\n")
                f.write(f"map_Bump {texdir}Lobby_{tex}_Normal.png\n")
            f.write("illum 2\n\n")

VERTICAL_GRAIN = {"Wood_Shelf"}   # 縦の面では木目を縦向きにする(集成材の側板など)

def uv_for(p, n, mat):
    su, sv = MATERIALS[mat][2]
    ax = max(range(3), key=lambda i: abs(n[i]))
    if ax == 0: u, v = p[2], p[1]
    elif ax == 1: u, v = p[0], p[2]
    else: u, v = p[0], p[1]
    if mat in VERTICAL_GRAIN and ax != 1:
        u, v = v, u
    return (u/su, v/sv)

def write_obj(path, objs, mtl_name):
    v_off = vt_off = vn_off = 0
    with open(path, "w") as f:
        f.write("# WIZ lobby v2 - generated by build_lobby.py (meters, Y-up)\n")
        f.write(f"mtllib {mtl_name}\n")
        for ob in objs:
            f.write(f"\no {ob.name}\n")
            by_mat = {}
            for mat, pts, uvs in ob.faces:
                # 写真と同じ向きにするため南北(Z)を反転して書き出す
                pts = [(p[0], p[1], D - p[2]) for p in pts][::-1]
                if uvs: uvs = uvs[::-1]
                by_mat.setdefault(mat, []).append((pts, uvs))
            for mat, polys in by_mat.items():
                f.write(f"usemtl {mat}\n")
                su, sv = MATERIALS[mat][2]
                for pts, uvs in polys:
                    n = _normal(pts)
                    for p in pts:
                        f.write(f"v {p[0]:.4f} {p[1]:.4f} {p[2]:.4f}\n")
                    for i, p in enumerate(pts):
                        if uvs:
                            u, v = uvs[i]
                            if mat != "TV_Screen": u, v = u/su, v/sv
                        else:
                            u, v = uv_for(p, n, mat)
                        f.write(f"vt {u:.4f} {v:.4f}\n")
                    f.write(f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}\n")
                    vn_off += 1
                    f.write("f " + " ".join(f"{v_off+i+1}/{vt_off+i+1}/{vn_off}" for i in range(len(pts))) + "\n")
                    v_off += len(pts); vt_off += len(pts)

write_mtl(os.path.join(OUT, "lobby.mtl"), "Textures/")
write_obj(os.path.join(OUT, "lobby.obj"), objects, "lobby.mtl")
write_mtl(os.path.join(parts_dir, "lobby_parts.mtl"), "../Textures/")
for ob in objects:
    write_obj(os.path.join(parts_dir, f"{ob.name}.obj"), [ob], "lobby_parts.mtl")

print(len(objects), "objects,", sum(len(o.faces) for o in objects), "faces")
