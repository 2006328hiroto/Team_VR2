# -*- coding: utf-8 -*-
"""
展示棚と小物 (build_lobby.py から読み込まれます)
座標: 書き出し前のワールド座標。棚は南の壁(z=0)に沿って置かれ、前面は +Z 向き。
小物の位置を変えたいときは COLUMN_ITEMS を編集してください。
"""
import math

SHELF_X0, COLS, COL_W = 7.0, 9, 0.95
SH_H = 2.40                      # 棚の高さ
SIDE_T = 0.045                   # 側板の厚み
Z_BACK = 0.02
def front_z(y):                  # 前面は上に行くほど奥に下がる(台形の側板)
    return 0.56 - 0.16 * (y / SH_H)
Y_ITEMS, Y_MID, Y_TOP = 0.86, 1.45, 1.88     # 棚板の高さ
BOARD_T = 0.035

# ---------------- 汎用プリミティブ ----------------
def tf(base, local):
    """ローカル変換(local)の後にbase変換"""
    return lambda p: base(local(p))

def cyl(o, mat, r, h, xf, seg=16, r_top=None, caps=(True, True), inner=False):
    """ローカルY軸の円柱(0..h)。xfで配置"""
    rt = r if r_top is None else r_top
    for i in range(seg):
        a0 = 2*math.pi*i/seg; a1 = 2*math.pi*(i+1)/seg; am = (a0+a1)/2
        b0 = (r*math.cos(a0), 0, r*math.sin(a0)); b1 = (r*math.cos(a1), 0, r*math.sin(a1))
        t0 = (rt*math.cos(a0), h, rt*math.sin(a0)); t1 = (rt*math.cos(a1), h, rt*math.sin(a1))
        n = (math.cos(am), (r-rt)/max(h, 1e-6)*0.5, math.sin(am))
        if inner: n = (-n[0], -n[1], -n[2])
        _q(o, mat, [b0, b1, t1, t0], n, xf, uvs=[(r*a0, 0), (r*a1, 0), (r*a1, h), (r*a0, h)])
        if caps[1] and rt > 0: _q(o, mat, [(0, h, 0), t0, t1], (0, 1, 0), xf)
        if caps[0]: _q(o, mat, [(0, 0, 0), b0, b1], (0, -1, 0), xf)

def sph(o, mat, rx, ry, rz, xf, seg=14, rings=9, ribs=0, rib_depth=0.08):
    """楕円球。ribs>0 でカボチャのような溝"""
    def P(a, p):
        k = 1 - rib_depth * (0.5 - 0.5*math.cos(ribs*a)) if ribs else 1
        return (rx*k*math.cos(p)*math.cos(a), ry*math.sin(p), rz*k*math.cos(p)*math.sin(a))
    for j in range(rings):
        p0 = math.pi*j/rings - math.pi/2; p1 = math.pi*(j+1)/rings - math.pi/2
        for i in range(seg):
            a0 = 2*math.pi*i/seg; a1 = 2*math.pi*(i+1)/seg
            am, pm = (a0+a1)/2, (p0+p1)/2
            pts = [P(a0, p0), P(a1, p0), P(a1, p1), P(a0, p1)]
            if j == 0: pts = [P(a0, p0), P(a1, p1), P(a0, p1)]
            elif j == rings-1: pts = [P(a0, p0), P(a1, p0), P(a1, p1)]
            _q(o, mat, pts, (math.cos(pm)*math.cos(am), math.sin(pm), math.cos(pm)*math.sin(am)), xf)

def _q(o, mat, pts, n, xf, uvs=None):
    c = (sum(p[0] for p in pts)/len(pts), sum(p[1] for p in pts)/len(pts), sum(p[2] for p in pts)/len(pts))
    a = xf(c); b = xf((c[0]+n[0], c[1]+n[1], c[2]+n[2]))
    o.quad(mat, [xf(p) for p in pts], (b[0]-a[0], b[1]-a[1], b[2]-a[2]), uvs=uvs)

def bx(o, mat, x0, y0, z0, x1, y1, z1, xf, skip=()):
    o.box(mat, x0, y0, z0, x1, y1, z1, xf=xf, skip=skip)

def decal(o, mat, w, h, xf, both=False, rect=(0, 0, 1, 1)):
    """ローカル原点中心・+Z向きの画像面(w x h)。書き出し時のZ反転を見越してUのみ反転。rect=(u0,v0,u1,v1)"""
    u0, v0, u1, v1 = rect
    pts = [(-w/2, -h/2, 0), (w/2, -h/2, 0), (w/2, h/2, 0), (-w/2, h/2, 0)]
    uvs = [(u1, v0), (u0, v0), (u0, v1), (u1, v1)]
    _q(o, mat, pts, (0, 0, 1), xf, uvs=uvs)
    if both: _q(o, mat, pts[::-1], (0, 0, -1), xf, uvs=uvs[::-1])

def prism_x(o, mat, x0, x1, poly):
    """YZ平面の多角形(z, y)をX方向に押し出す"""
    n = len(poly)
    o.quad(mat, [(x0, y, z) for z, y in poly], (-1, 0, 0))
    o.quad(mat, [(x1, y, z) for z, y in poly], (1, 0, 0))
    cz = sum(p[0] for p in poly)/n; cy = sum(p[1] for p in poly)/n
    for i in range(n):
        (za, ya), (zb, yb) = poly[i], poly[(i+1) % n]
        mz, my = (za+zb)/2 - cz, (ya+yb)/2 - cy
        o.quad(mat, [(x0, ya, za), (x1, ya, za), (x1, yb, zb), (x0, yb, zb)], (0, my, mz))

def at(x, y, z, yaw=0, pitch=0, roll=0, s=1.0):
    return xform(tx=x, ty=y, tz=z, yaw=yaw, pitch=pitch, roll=roll, scale=s)

# ---------------- 小物 ----------------
def excavator(o, xf, body="Toy_Orange"):
    for sx in (-1, 1):                                   # クローラー
        bx(o, "Rubber_Black", sx*0.05-0.022, 0, -0.1, sx*0.05+0.022, 0.035, 0.1, xf)
        for zz in (-0.085, 0.085):
            cyl(o, "Rubber_Black", 0.0175, 0.044, tf(xf, xform(tx=sx*0.05-0.022, ty=0.0175, tz=zz, roll=-90)), seg=10)
    bx(o, "Rubber_Black", -0.03, 0.035, -0.03, 0.03, 0.045, 0.03, xf)
    bx(o, body, -0.065, 0.045, -0.08, 0.065, 0.085, 0.07, xf)                 # 上部旋回体
    bx(o, body, -0.065, 0.045, -0.105, 0.065, 0.1, -0.075, xf)                # カウンターウェイト
    bx(o, body, 0.0, 0.085, 0.0, 0.06, 0.145, 0.065, xf)                      # キャブ
    bx(o, "Toy_Window", 0.0, 0.095, 0.0651, 0.058, 0.14, 0.066, xf)
    bx(o, "Toy_Window", 0.0601, 0.095, 0.005, 0.0611, 0.14, 0.06, xf)
    boom = tf(xf, xform(tx=-0.02, ty=0.09, tz=0.06, pitch=-50))
    bx(o, body, -0.016, 0, 0, 0.016, 0.022, 0.2, boom)
    arm = tf(xf, xform(tx=-0.02, ty=0.09 + 0.2*math.sin(math.radians(50)), tz=0.06 + 0.2*math.cos(math.radians(50)), pitch=40))
    bx(o, body, -0.012, 0, 0, 0.012, 0.018, 0.15, arm)
    bucket = tf(arm, xform(tz=0.15, pitch=20))
    bx(o, "Metal_Dark", -0.03, -0.05, -0.005, 0.03, 0.0, 0.03, bucket)
    for sx in (-1, 1):                                    # 油圧シリンダー
        bx(o, "Metal_Silver", sx*0.02-0.004, 0.03, 0.02, sx*0.02+0.004, 0.038, 0.14, tf(xf, xform(ty=0.06, tz=0.04, pitch=-35)))

def wheel_loader(o, xf):
    bx(o, "Toy_Yellow", -0.045, 0.03, -0.09, 0.045, 0.07, 0.05, xf)
    bx(o, "Toy_Yellow", -0.035, 0.07, -0.02, 0.035, 0.125, 0.035, xf)     # キャブ
    bx(o, "Toy_Window", -0.034, 0.078, 0.0351, 0.034, 0.12, 0.036, xf)
    bx(o, "Toy_Yellow", -0.04, 0.07, -0.09, 0.04, 0.09, -0.04, xf)
    for sx in (-1, 1):
        for zz in (-0.06, 0.03):
            cyl(o, "Rubber_Black", 0.032, 0.026, tf(xf, xform(tx=sx*0.047 - (0.026 if sx > 0 else 0), ty=0.032, tz=zz, roll=-90)), seg=14)
            cyl(o, "Toy_Yellow", 0.016, 0.027, tf(xf, xform(tx=sx*0.047 - (0.0265 if sx > 0 else 0.0005), ty=0.032, tz=zz, roll=-90)), seg=10)
        bx(o, "Toy_Yellow", sx*0.03-0.006, 0.03, 0.05, sx*0.03+0.006, 0.045, 0.11, xf)  # リフトアーム
    bx(o, "Toy_Yellow", -0.055, 0.005, 0.1, 0.055, 0.05, 0.13, xf)            # バケット
    bx(o, "Toy_Yellow", -0.055, 0.005, 0.1, 0.055, 0.012, 0.16, xf)

def truck(o, xf, trailer="Metal_Silver", cab="Toy_White"):
    L = 0.42
    bx(o, cab, -0.04, 0.025, 0.0, 0.04, 0.12, 0.08, xf)                    # キャブ
    bx(o, "Toy_Window", -0.038, 0.08, 0.0801, 0.038, 0.115, 0.081, xf)
    bx(o, "Metal_Silver", -0.04, 0.025, 0.08, 0.04, 0.05, 0.085, xf)       # バンパー
    bx(o, trailer, -0.042, 0.04, -L, 0.042, 0.135, -0.01, xf)              # 荷台
    bx(o, "Rubber_Black", -0.03, 0.02, -L, 0.03, 0.04, 0.06, xf)
    for zz in (0.045, -0.04, -0.3, -0.34, -0.38):
        for sx in (-1, 1):
            cyl(o, "Rubber_Black", 0.02, 0.016, tf(xf, xform(tx=sx*0.04 - (0.016 if sx > 0 else 0), ty=0.02, tz=zz, roll=-90)), seg=10)

def model_car(o, xf, color="Toy_Red"):
    bx(o, color, -0.035, 0.012, -0.08, 0.035, 0.035, 0.08, xf)
    bx(o, "Toy_Window", -0.03, 0.035, -0.035, 0.03, 0.055, 0.035, xf)
    for zz in (-0.05, 0.05):
        for sx in (-1, 1):
            cyl(o, "Rubber_Black", 0.013, 0.01, tf(xf, xform(tx=sx*0.035 - (0.01 if sx > 0 else 0), ty=0.013, tz=zz, roll=-90)), seg=8)

def boxed_car(o, xf, oa=None):
    oa = oa or o
    bx(o, "Rubber_Black", -0.12, 0, -0.06, 0.12, 0.02, 0.06, xf)
    bx(o, "Toy_Red", -0.12, 0.02, -0.06, 0.12, 0.13, -0.05, xf)            # 台紙
    bx(oa, "Acrylic", -0.12, 0.02, -0.06, 0.12, 0.13, 0.06, xf)
    bx(o, "Toy_Red", -0.12, 0.13, -0.06, 0.12, 0.15, 0.06, xf)
    bx(o, "Toy_White", -0.11, 0.025, 0.061, 0.11, 0.04, 0.062, xf)
    model_car(o, tf(xf, xform(ty=0.02, yaw=90)), "Toy_White")

def tablet(o, xf, cable=False):
    bx(o, "Wood_Top", -0.13, 0, -0.04, 0.13, 0.025, 0.04, xf)              # 木のスタンド
    t = tf(xf, xform(ty=0.02, tz=-0.005, pitch=-12))
    bx(o, "Black_Plastic", -0.125, 0, -0.008, 0.125, 0.19, 0.0, t)
    decal(o, "Screen", 0.215, 0.155, tf(t, xform(ty=0.095, tz=0.0005)))
    if cable:
        bx(o, "Furniture_White", 0.2, 0, 0.0, 0.24, 0.035, 0.03, xf)       # 充電器
        for i in range(10):                                                # ゆるく垂れたケーブル
            a = i/9*math.pi
            x = 0.13 + 0.07*i/9*1.0; z = 0.04 + 0.05*math.sin(a)
            bx(o, "Furniture_White", x, 0.002, z, x+0.012, 0.007, z+0.006, xf)

def white_monitor(o, xf):
    t = tf(xf, xform(ty=0.03, pitch=-15))
    bx(o, "Furniture_White", -0.2, 0, -0.012, 0.2, 0.26, 0.0, t)
    decal(o, "Screen", 0.35, 0.21, tf(t, xform(ty=0.135, tz=0.0005)))
    bx(o, "Furniture_White", -0.05, 0, -0.08, 0.05, 0.035, 0.02, xf)

def pumpkin_bucket(o, xf, r=0.13, h=0.2):
    cyl(o, "Orange_Plastic", r*0.82, h, xf, seg=28, r_top=r, caps=(True, False))
    cyl(o, "Orange_Plastic", r*0.78, h-0.005, tf(xf, xform(ty=0.005)), seg=28, r_top=r*0.96, caps=(False, False), inner=True)
    cyl(o, "Orange_Plastic", r+0.006, 0.015, tf(xf, xform(ty=h-0.015)), seg=28)
    face = r*0.9 + 0.002
    def surf(ang, y, rr):  # 側面上の点
        k = 0.82 + 0.18*(y/h); R = r*k + 0.0025
        return (R*math.cos(ang), y, R*math.sin(ang))
    # 目(三角)と口
    for da in (-0.33, 0.33):
        a = math.pi/2 + da
        p = [surf(a-0.12, 0.11, 0), surf(a+0.12, 0.11, 0), surf(a, 0.15, 0)]
        _q(o, "Pumpkin_Face", p, (math.cos(a), 0, math.sin(a)), xf)
    for i in range(8):
        a0 = math.pi/2 - 0.5 + i*0.125; a1 = a0 + 0.125
        y0 = 0.055 - 0.02*math.sin((i+0.5)/8*math.pi); y1 = 0.075 + 0.005*((i % 2)*2-1)
        _q(o, "Pumpkin_Face", [surf(a0, y0, 0), surf(a1, y0, 0), surf(a1, y1, 0), surf(a0, y1, 0)],
           (math.cos((a0+a1)/2), 0, math.sin((a0+a1)/2)), xf)
    for i in range(14):                                                    # 細い持ち手
        a0 = math.pi*i/14; a1 = math.pi*(i+1)/14
        p0 = (-r*math.cos(a0), h + 0.1*math.sin(a0)); p1 = (-r*math.cos(a1), h + 0.1*math.sin(a1))
        L = math.hypot(p1[0]-p0[0], p1[1]-p0[1]); ang = math.degrees(math.atan2(p1[1]-p0[1], p1[0]-p0[0]))
        bx(o, "Orange_Plastic", 0, -0.003, -0.004, L, 0.003, 0.004, tf(xf, xform(tx=p0[0], ty=p0[1], roll=ang)))

def pumpkin_pail(o, xf, r=0.075):
    sph(o, "Pumpkin_Orange", r, r*0.82, r, tf(xf, xform(ty=r*0.82)), seg=24, rings=10, ribs=8, rib_depth=0.1)
    def surf(ang, y):
        R = r*math.sqrt(max(0, 1 - ((y - r*0.82)/(r*0.82))**2)) + 0.003
        return (R*math.cos(ang), y, R*math.sin(ang))
    for da in (-0.35, 0.35):
        a = math.pi/2 + da
        _q(o, "Pumpkin_Face", [surf(a-0.15, 0.085), surf(a+0.15, 0.085), surf(a, 0.11)], (math.cos(a), 0, math.sin(a)), xf)
    for i in range(6):
        a0 = math.pi/2 - 0.45 + i*0.15; a1 = a0 + 0.15
        _q(o, "Pumpkin_Face", [surf(a0, 0.045), surf(a1, 0.045), surf(a1, 0.065), surf(a0, 0.065)], (math.cos(a0+0.075), 0, math.sin(a0+0.075)), xf)
    cyl(o, "Trunk_Brown", 0.008, 0.025, tf(xf, xform(ty=r*1.6)), seg=8)       # ヘタ
    for i in range(12):                                                      # 黒い持ち手
        a0 = math.pi*i/12; a1 = math.pi*(i+1)/12
        p0 = (-r*0.8*math.cos(a0), r*1.45 + 0.08*math.sin(a0)); p1 = (-r*0.8*math.cos(a1), r*1.45 + 0.08*math.sin(a1))
        L = math.hypot(p1[0]-p0[0], p1[1]-p0[1]); ang = math.degrees(math.atan2(p1[1]-p0[1], p1[0]-p0[0]))
        bx(o, "Black_Plastic", 0, -0.0025, -0.0025, L, 0.0025, 0.0025, tf(xf, xform(tx=p0[0], ty=p0[1], roll=ang)))

def witch_hat(o, xf, mat="Black_Plastic", band="Orange_Plastic", r=0.11):
    cyl(o, mat, r*1.5, 0.008, xf, seg=24)
    cyl(o, mat, r*0.75, 0.3, tf(xf, xform(ty=0.008, pitch=-6)), seg=20, r_top=0.004, caps=(False, False))
    cyl(o, band, r*0.76, 0.03, tf(xf, xform(ty=0.01)), seg=20, r_top=r*0.69, caps=(False, False))

def folder_open(o, xf, w=0.2, h=0.3, angle=40):
    """三つ折りの紺の表紙を立てて開いた書類 (中央パネル + 左右が手前に開く)"""
    bx(o, "Navy_Cover", -w/2, 0, -0.006, w/2, h, 0.0, xf)
    decal(o, "Doc_Page", w*0.88, h*0.9, tf(xf, xform(ty=h/2, tz=0.0006)))
    for hinge, yaw, cxl in ((-w/2, angle, -w/2), (w/2, -angle, w/2)):
        p = tf(xf, xform(tx=hinge, yaw=yaw))
        bx(o, "Navy_Cover", min(0, 2*cxl), 0, -0.006, max(0, 2*cxl), h, 0.0, p)
        decal(o, "Doc_Page", w*0.88, h*0.9, tf(p, xform(tx=cxl, ty=h/2, tz=0.0006)))

def folder_closed(o, xf, w=0.2, h=0.3):
    bx(o, "Navy_Cover", -w/2, 0, -0.012, w/2, h, 0.0, xf)
    bx(o, "Paper", -w/2+0.004, 0.004, -0.011, w/2-0.002, h-0.004, -0.001, xf, skip=("+z", "-z"))
    bx(o, "Metal_Gold", -0.04, h*0.6, 0.0, 0.04, h*0.6+0.012, 0.0005, xf)

def poster_stand(o, xf, w=0.24, h=0.33, oa=None):
    oa = oa or o
    t = tf(xf, xform(pitch=-10))
    bx(oa, "Acrylic", -w/2-0.01, 0, -0.012, w/2+0.01, h+0.02, 0.0, t)
    decal(o, "Poster", w, h, tf(t, xform(ty=h/2+0.01, tz=-0.006)))
    for sx in (-1, 1):
        for sy in (0.03, h-0.01):
            cyl(o, "Metal_Silver", 0.006, 0.004, tf(t, xform(tx=sx*(w/2-0.005), ty=sy, pitch=90)), seg=8)
    bx(oa, "Acrylic", -w/2, 0, -0.06, w/2, 0.006, 0.0, xf)

def airplane(o, xf):
    bx(o, "Toy_White", -0.012, 0, -0.07, 0.012, 0.018, 0.07, xf)
    bx(o, "Booklet_Blue", -0.09, 0.006, -0.01, 0.09, 0.01, 0.02, xf)
    bx(o, "Booklet_Blue", -0.035, 0.008, -0.07, 0.035, 0.011, -0.055, xf)
    bx(o, "AED_Red", -0.002, 0.018, -0.07, 0.002, 0.05, -0.05, xf)

def succulent(o, xf):
    bx(o, "Furniture_White", -0.03, 0, -0.03, 0.03, 0.05, 0.03, xf)
    bx(o, "Soil", -0.026, 0.05, -0.026, 0.026, 0.051, 0.026, xf)
    for i in range(9):
        a = i*2.4; rr = 0.008 + 0.002*i
        cyl(o, "Succulent_Green", 0.008, 0.035, tf(xf, xform(tx=rr*math.cos(a), ty=0.05, tz=rr*math.sin(a), pitch=25*math.sin(a), roll=25*math.cos(a))), seg=6, r_top=0.0)

def maple_leaf(o, xf, mat):
    """もみじ (5つの切れ込み+ギザギザ)"""
    pts = []
    n = 60
    for i in range(n):
        th = 2*math.pi*i/n
        lobe = abs(math.cos(2.5*(th - math.pi/2)))**2.5
        up = 0.7 + 0.3*max(0, math.sin(th))            # 下側の葉片は小さく
        saw = 0.003*(i % 2)                            # 縁のギザギザ
        r = (0.01 + 0.032*lobe*up) + saw
        pts.append((r*math.cos(th), 0, r*math.sin(th) + 0.004))
    c = (0, 0.002, 0.004)
    for i in range(n):
        p0, p1 = pts[i], pts[(i+1) % n]
        _q(o, mat, [c, p0, p1], (0, 1, 0), xf)
        _q(o, mat, [c, p1, p0], (0, -1, 0), xf)
    bx(o, "Trunk_Brown", -0.0012, 0, -0.03, 0.0012, 0.002, 0.0, xf)

def persimmon(o, xf):
    sph(o, "Persimmon", 0.028, 0.022, 0.028, tf(xf, xform(ty=0.022)), seg=14, rings=8, ribs=4, rib_depth=0.06)
    for i in range(4):
        a = i*math.pi/2 + 0.4
        bx(o, "Leaf_Green", -0.006, 0.043, 0, 0.006, 0.046, 0.018, tf(xf, xform(yaw=math.degrees(a))))

def chestnut(o, xf):
    sph(o, "Chestnut", 0.016, 0.014, 0.014, tf(xf, xform(ty=0.014)), seg=8, rings=5)

def dodeca_speaker(o, xf):
    sph(o, "Speaker_Gray", 0.045, 0.045, 0.045, tf(xf, xform(ty=0.045)), seg=5, rings=3)

def white_cube(o, xf, s=0.11):
    bx(o, "Furniture_White", -s/2, 0, -s/2, s/2, s, s/2, xf)
    bx(o, "Metal_Dark", -0.012, s*0.55, s/2, 0.012, s*0.65, s/2+0.0005, xf)

def controller(o, xf):
    bx(o, "Black_Plastic", -0.06, 0, -0.025, 0.06, 0.025, 0.025, xf)
    for sx in (-1, 1):
        bx(o, "Black_Plastic", sx*0.06-0.022, 0, -0.01, sx*0.06+0.022, 0.022, 0.05, tf(xf, xform(yaw=-sx*15)))
        cyl(o, "Rubber_Black", 0.009, 0.012, tf(xf, xform(tx=sx*0.025, ty=0.025)), seg=10)

def it_pop(o, xf):
    t = tf(xf, xform(pitch=-12))
    bx(o, "Furniture_White", -0.075, 0, -0.004, 0.075, 0.24, 0.0, t)
    decal(o, "IT_Pop", 0.145, 0.225, tf(t, xform(ty=0.12, tz=0.0005)))
    bx(o, "Wood_Top", -0.04, 0, -0.05, -0.03, 0.08, 0.0, xf); bx(o, "Wood_Top", 0.03, 0, -0.05, 0.04, 0.08, 0.0, xf)

def award_frame(o, xf, w=0.24, h=0.33, mat="Black_Plastic"):
    t = tf(xf, xform(pitch=-14))
    bx(o, mat, -w/2, 0, -0.015, w/2, h, 0.0, t)
    decal(o, "Doc_Page", w-0.04, h-0.04, tf(t, xform(ty=h/2, tz=0.0005)))

def rotary_phone(o, xf):
    bx(o, "Black_Plastic", -0.1, 0, -0.08, 0.1, 0.05, 0.08, xf)
    bx(o, "Black_Plastic", -0.09, 0.05, -0.08, 0.09, 0.09, 0.02, xf)
    t = tf(xf, xform(ty=0.06, tz=0.05, pitch=35))
    cyl(o, "Black_Plastic", 0.055, 0.012, t, seg=20)
    cyl(o, "Paper", 0.022, 0.013, t, seg=14)
    for i in range(10):
        a = 0.6 + i*0.5
        cyl(o, "Metal_Silver", 0.006, 0.0135, tf(t, xform(tx=0.04*math.cos(a), tz=0.04*math.sin(a))), seg=6)
    bx(o, "Black_Plastic", -0.11, 0.095, -0.03, 0.11, 0.115, 0.0, xf)            # 受話器
    for sx in (-1, 1):
        bx(o, "Black_Plastic", sx*0.1-0.022, 0.08, -0.045, sx*0.1+0.022, 0.11, 0.012, xf)

def fire_alarm_panel(o, xf):
    bx(o, "Metal_Silver", -0.17, 0, -0.03, 0.17, 0.62, 0.0, xf)
    bx(o, "Metal_Silver", -0.15, 0.02, -0.03, 0.15, 0.6, 0.006, xf, skip=("-z",))
    cyl(o, "AED_Red", 0.075, 0.035, tf(xf, xform(ty=0.44, tz=0.006, pitch=90)), seg=24)     # ベル
    cyl(o, "Metal_Silver", 0.02, 0.04, tf(xf, xform(ty=0.44, tz=0.006, pitch=90)), seg=12)
    bx(o, "AED_Red", -0.06, 0.13, 0.006, 0.06, 0.27, 0.03, xf)                             # 押しボタン
    cyl(o, "AED_Red", 0.035, 0.012, tf(xf, xform(ty=0.2, tz=0.03, pitch=90)), seg=20)
    cyl(o, "Paper", 0.022, 0.013, tf(xf, xform(ty=0.2, tz=0.03, pitch=90)), seg=16)

def toy_block(o, xf):
    bx(o, "Wood_Top", -0.02, 0, -0.02, 0.02, 0.04, 0.02, xf)

def certificate(o, xf, mat, w=0.62, h=0.44):
    bx(o, "Wood_Top", -w/2, 0, -0.022, w/2, h, 0.0, xf)                    # 額縁
    bx(o, "Wood_Top", -w/2, 0, 0.0, w/2, 0.028, 0.008, xf)
    bx(o, "Wood_Top", -w/2, h-0.028, 0.0, w/2, h, 0.008, xf)
    bx(o, "Wood_Top", -w/2, 0.028, 0.0, -w/2+0.028, h-0.028, 0.008, xf)
    bx(o, "Wood_Top", w/2-0.028, 0.028, 0.0, w/2, h-0.028, 0.008, xf)
    decal(o, mat, w-0.056, h-0.056, tf(xf, xform(ty=h/2, tz=0.0008)))

def plant_dracaena(o, xf):
    cyl(o, "Pot_Wicker", 0.17, 0.32, xf, seg=24, r_top=0.2)
    cyl(o, "Soil", 0.19, 0.005, tf(xf, xform(ty=0.29)), seg=24)
    trunks = [((0.02, 0.0), 1.25, 4), ((-0.03, 0.03), 0.9, -6)]
    for (tx_, tz_), top, lean in trunks:
        segs = 8
        for i in range(segs):
            y0 = 0.3 + (top-0.3)*i/segs; y1 = 0.3 + (top-0.3)*(i+1)/segs
            wob = 0.015*math.sin(i*1.7)
            cyl(o, "Trunk_Brown", 0.028 - 0.002*i, y1-y0, tf(xf, xform(tx=tx_+wob + lean*0.002*i, ty=y0, tz=tz_)), seg=10, r_top=0.026-0.002*i)
        cx, cz = tx_ + lean*0.002*segs, tz_
        n = 34
        for k in range(n):                                               # 細長くしなる葉
            t_k = k/n
            a = k*2.39996 + (0.5 if lean < 0 else 0)
            yb = top - 0.18*(1-t_k)                                      # 下の葉ほど幹の低い位置から
            L = 0.30 + 0.25*(1-t_k) + 0.06*math.sin(k*1.3)
            up = 1.4*t_k - 0.1                                           # 上の葉は立ち、下の葉は水平〜垂れる
            droop = 0.9 + 0.5*(1-t_k)
            wdt = 0.03 + 0.008*math.sin(k)
            twist = 0.4*math.sin(k*0.7)
            segs_l = 8
            L_pts, R_pts = [], []
            for s_ in range(segs_l+1):
                t = s_/segs_l
                rad = L*t*math.cos(math.atan(up)*0.8)
                h = L*t*math.sin(math.atan(up)) - droop*(L*t)**2*0.9
                ww = wdt*math.sin(math.pi*min(1.0, 0.08 + t*1.05))
                px, pz = cx + rad*math.cos(a), cz + rad*math.sin(a)
                ox, oz = -math.sin(a)*ww*math.cos(twist*t), math.cos(a)*ww*math.cos(twist*t)
                oy = ww*math.sin(twist*t)
                L_pts.append((px+ox, yb+h+oy, pz+oz)); R_pts.append((px-ox, yb+h-oy, pz-oz))
            for s_ in range(segs_l):
                q = [L_pts[s_], R_pts[s_], R_pts[s_+1], L_pts[s_+1]]
                _q(o, "Leaf_Green", q, (0, 1, 0), xf); _q(o, "Leaf_Green", q[::-1], (0, -1, 0), xf)


# ---------------- 追加の小物 (2枚目の写真の棚) ----------------
def rod(o, mat, p0, p1, r, xf, seg=8):
    """p0→p1 の細い円柱(ローカル座標)"""
    dx, dy, dz = p1[0]-p0[0], p1[1]-p0[1], p1[2]-p0[2]
    L = math.sqrt(dx*dx + dy*dy + dz*dz) or 1e-6
    th = math.degrees(math.acos(max(-1, min(1, dy/L)))); ph = math.degrees(math.atan2(dx, dz))
    cyl(o, mat, r, L, tf(xf, xform(tx=p0[0], ty=p0[1], tz=p0[2], pitch=th, yaw=ph)), seg=seg)

def felt_hat(o, xf, mat, face, r=0.13, h=0.32, bend=0.08):
    """フェルトの魔女帽子(先が折れ曲がる)+ 顔"""
    sph(o, mat, r*1.45, 0.012, r*1.45, tf(xf, xform(ty=0.008)), seg=24, rings=4)   # つば(少し波打つ)
    n = 8
    for i in range(n):
        t0, t1 = i/n, (i+1)/n
        y0, y1 = 0.01 + h*t0, 0.01 + h*t1
        off0, off1 = bend*t0**3, bend*t1**3
        r0, r1 = r*(1-t0*0.97), r*(1-t1*0.97)
        cyl(o, mat, r0, y1-y0, tf(xf, xform(tx=-off0, ty=y0)), seg=18, r_top=r1, caps=(False, i == n-1))
    def surf(a, y):
        rr = r*(1 - (y-0.01)/h*0.97) + 0.003
        return (rr*math.cos(a), y, rr*math.sin(a))
    fa = math.pi/2
    for s_ in (-1, 1):   # 三角の目
        a = fa + s_*0.42
        _q(o, face, [surf(a-0.22, 0.12), surf(a+0.22, 0.12), surf(a + s_*0.1, 0.165)], (math.cos(a), 0.2, math.sin(a)), xf)
    for k in range(7):   # ギザギザの口
        a0 = fa - 0.6 + k*0.17; a1 = a0 + 0.17
        ytop = 0.085 if k % 2 == 0 else 0.07
        _q(o, face, [surf(a0, 0.045), surf(a1, 0.045), surf(a1, ytop), surf(a0, ytop)], (math.cos(a0+0.085), 0.1, math.sin(a0+0.085)), xf)

def folder_bifold(o, xf, w=0.2, h=0.3, angle=28):
    for sgn in (-1, 1):
        p = tf(xf, xform(yaw=sgn*angle))
        bx(o, "Navy_Cover", min(0, sgn*w), 0, -0.006, max(0, sgn*w), h, 0.0, p)
        decal(o, "Doc_Page", w*0.88, h*0.9, tf(p, xform(tx=sgn*w/2, ty=h/2, tz=0.0006)))

def envelope(o, xf):
    t = tf(xf, xform(pitch=-12))
    bx(o, "Paper", -0.07, 0, -0.008, 0.07, 0.27, 0.0, t)
    decal(o, "Mokuroku", 0.138, 0.268, tf(t, xform(ty=0.135, tz=0.0005)))
    for k, m in enumerate(["AED_Red", "Paper", "AED_Red"]):
        bx(o, m, -0.071, 0.06 + k*0.006, 0.0005, 0.071, 0.064 + k*0.006, 0.004, t)
    rod(o, "AED_Red", (0.03, 0.065, 0.004), (0.05, 0.0, 0.01), 0.003, t)
    rod(o, "AED_Red", (0.03, 0.065, 0.004), (0.065, 0.01, 0.01), 0.003, t)

def jack_o_lantern(o, xf, r=0.075):
    sph(o, "Pumpkin_Yellow", r, r*0.85, r, tf(xf, xform(ty=r*0.85)), seg=24, rings=10, ribs=8, rib_depth=0.12)
    def surf(a, y):
        R = r*math.sqrt(max(0, 1 - ((y - r*0.85)/(r*0.85))**2)) + 0.003
        return (R*math.cos(a), y, R*math.sin(a))
    for d_ in (-0.38, 0.38):
        a = math.pi/2 + d_
        _q(o, "Pumpkin_Face", [surf(a-0.17, 0.09), surf(a+0.17, 0.09), surf(a, 0.12)], (math.cos(a), 0, math.sin(a)), xf)
    for i in range(7):
        a0 = math.pi/2 - 0.55 + i*0.157; a1 = a0 + 0.157
        _q(o, "Pumpkin_Face", [surf(a0, 0.04), surf(a1, 0.04), surf(a1, 0.07 - 0.012*(i % 2)), surf(a0, 0.07 - 0.012*(i % 2))], (math.cos(a0), 0, math.sin(a0)), xf)
    cyl(o, "Leaf_Green", 0.01, 0.03, tf(xf, xform(ty=r*1.65)), seg=8)

def router(o, xf):
    bx(o, "Furniture_White", -0.06, 0, -0.02, 0.06, 0.14, 0.02, xf)
    bx(o, "Black_Plastic", -0.04, 0.09, 0.0201, 0.04, 0.12, 0.021, xf)
    for k in range(3):
        cyl(o, "Booklet_Blue", 0.004, 0.002, tf(xf, xform(tx=-0.03 + k*0.02, ty=0.05, tz=0.021, pitch=90)), seg=6)
    rod(o, "Black_Plastic", (-0.05, 0.14, -0.01), (-0.06, 0.26, -0.02), 0.005, xf)
    rod(o, "Black_Plastic", (0.05, 0.14, -0.01), (0.065, 0.25, -0.02), 0.005, xf)

def clear_case(o, xf, oa):
    bx(oa, "Acrylic", -0.05, 0, -0.04, 0.05, 0.09, 0.04, xf)
    bx(o, "Metal_Dark", -0.03, 0.005, -0.02, 0.03, 0.05, 0.02, xf)
    bx(o, "Toy_Yellow", -0.01, 0.05, -0.01, 0.01, 0.07, 0.01, xf)

def keychains(o, xf):
    for k, m in enumerate(["Booklet_Blue", "Accent_Orange", "Toy_Red", "Succulent_Green", "Booklet_Yellow"]):
        bx(o, m, -0.1 + k*0.04, 0, -0.01, -0.08 + k*0.04, 0.006, 0.02, tf(xf, xform(yaw=k*17)))
        bx(o, "Metal_Silver", -0.095 + k*0.04, 0, 0.02, -0.085 + k*0.04, 0.003, 0.04, xf)

def award_big(o, xf, w=0.32, h=0.42):
    t = tf(xf, xform(pitch=-13))
    bx(o, "Frame_Brown", -w/2, 0, -0.02, w/2, h, 0.0, t)
    decal(o, "Award", w-0.05, h-0.05, tf(t, xform(ty=h/2, tz=0.0006)))

def acrylic_figure(o, xf, oa):
    bx(oa, "Acrylic", -0.045, 0, -0.045, 0.045, 0.1, 0.045, xf)
    bx(o, "Wood_Top", -0.012, 0.0, -0.01, 0.012, 0.03, 0.01, xf)
    bx(o, "Wood_Top", -0.02, 0.03, -0.012, 0.02, 0.06, 0.012, xf)
    bx(o, "Wood_Top", -0.014, 0.06, -0.012, 0.014, 0.085, 0.012, xf)

def chestnut_burr(o, xf, r=0.03):
    sph(o, "Chestnut", r, r*0.8, r, tf(xf, xform(ty=r*0.8)), seg=10, rings=6)
    for k in range(46):
        th = math.acos(1 - 2*(k + 0.5)/46); ph = k*2.39996
        d_ = (math.sin(th)*math.cos(ph), math.cos(th)*0.8, math.sin(th)*math.sin(ph))
        if d_[1] < -0.5: continue
        p0 = (d_[0]*r*0.9, r*0.8 + d_[1]*r*0.9, d_[2]*r*0.9)
        p1 = (d_[0]*r*1.8, r*0.8 + d_[1]*r*1.8, d_[2]*r*1.8)
        rod(o, "Chestnut", p0, p1, 0.0015, xf, seg=4)

def drone_big(o, xf):
    """大型の空撮ドローン(白いボディ+カーボンのアーム)"""
    bx(o, "Furniture_White", -0.055, 0.1, -0.12, 0.055, 0.17, 0.1, xf)
    sph(o, "Furniture_White", 0.055, 0.035, 0.05, tf(xf, xform(ty=0.135, tz=0.1)), seg=12, rings=6)
    bx(o, "Black_Plastic", -0.03, 0.17, -0.06, 0.03, 0.19, 0.04, xf)
    bx(o, "Black_Plastic", -0.02, 0.06, 0.02, 0.02, 0.1, 0.06, xf)                     # ジンバル
    sph(o, "Black_Plastic", 0.03, 0.03, 0.03, tf(xf, xform(ty=0.05, tz=0.04)), seg=10, rings=6)
    cyl(o, "Toy_Window", 0.012, 0.01, tf(xf, xform(ty=0.05, tz=0.068, pitch=90)), seg=10)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m = (sx*0.24, 0.3, sz*0.17)
            rod(o, "Carbon", (sx*0.05, 0.16, sz*0.06), m, 0.011, xf)
            cyl(o, "Black_Plastic", 0.02, 0.035, tf(xf, xform(tx=m[0], ty=m[1], tz=m[2])), seg=12)
            pr = tf(xf, xform(tx=m[0], ty=m[1] + 0.037, tz=m[2], yaw=35*sx*sz))
            bx(o, "Furniture_White", -0.13, 0, -0.012, 0.13, 0.004, 0.012, pr)          # プロペラ
            cyl(o, "Furniture_White", 0.012, 0.01, tf(xf, xform(tx=m[0], ty=m[1] + 0.035, tz=m[2])), seg=10)
        mid = (sx*0.145, 0.23, 0.0)
        rod(o, "Carbon", (sx*0.145, 0.23, -0.115), (sx*0.16, 0.0, -0.1), 0.007, xf)    # 脚
        rod(o, "Carbon", (sx*0.145, 0.23, 0.115), (sx*0.16, 0.0, 0.1), 0.007, xf)
        rod(o, "Carbon", (sx*0.16, 0.006, -0.13), (sx*0.16, 0.006, 0.13), 0.007, xf)

def drone_small(o, xf, frame="Black_Plastic", guards=False, s=1.0):
    t = tf(xf, xform(scale=s))
    bx(o, frame, -0.03, 0.02, -0.045, 0.03, 0.045, 0.045, t)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m = (sx*0.075, 0.035, sz*0.075)
            rod(o, frame, (0, 0.033, 0), m, 0.007, t, seg=6)
            cyl(o, frame, 0.012, 0.025, tf(t, xform(tx=m[0], ty=0.025, tz=m[2])), seg=10)
            bx(o, "Rubber_Black", -0.045, 0, -0.006, 0.045, 0.003, 0.006, tf(t, xform(tx=m[0], ty=0.051, tz=m[2], yaw=30*sx)))
            rod(o, frame, (m[0], 0.025, m[2]), (m[0]*1.05, 0.0, m[2]*1.05), 0.004, t, seg=5)
            if guards:
                cyl(o, frame, 0.055, 0.012, tf(t, xform(tx=m[0], ty=0.04, tz=m[2])), seg=20, caps=(False, False))
                cyl(o, frame, 0.052, 0.012, tf(t, xform(tx=m[0], ty=0.04, tz=m[2])), seg=20, caps=(False, False), inner=True)

def vr_goggles(o, xf):
    bx(o, "Black_Plastic", -0.09, 0.0, -0.05, 0.09, 0.1, 0.05, xf)
    bx(o, "Carbon", -0.085, 0.01, 0.05, 0.085, 0.09, 0.055, xf)
    bx(o, "Speaker_Gray", -0.08, 0.005, -0.08, 0.08, 0.095, -0.05, xf)
    for sx in (-1, 1):
        bx(o, "Black_Plastic", sx*0.09-0.006, 0.03, -0.16, sx*0.09+0.006, 0.07, -0.05, xf)

def card_stand(o, xf, w=0.15, h=0.2):
    t = tf(xf, xform(pitch=-12))
    bx(o, "Paper", -w/2, 0, -0.004, w/2, h, 0.0, t)
    decal(o, "Doc_Page", w-0.012, h-0.012, tf(t, xform(ty=h/2, tz=0.0005)))
    bx(o, "Wood_Top", -w/2, 0, -0.03, w/2, 0.02, 0.01, xf)

def hip_roof(o, mat, xf, w, d, h, ridge, y):
    """寄棟屋根 (幅w 奥行d 高さh, 棟の長さridge)"""
    A = (-w/2, y, -d/2); B = (w/2, y, -d/2); C = (w/2, y, d/2); Dd = (-w/2, y, d/2)
    R1 = (-ridge/2, y+h, 0); R2 = (ridge/2, y+h, 0)
    _q(o, mat, [Dd, C, R2, R1], (0, 0.6, 1), xf)
    _q(o, mat, [B, A, R1, R2], (0, 0.6, -1), xf)
    _q(o, mat, [A, Dd, R1], (-1, 0.6, 0), xf)
    _q(o, mat, [C, B, R2], (1, 0.6, 0), xf)
    _q(o, mat, [A, B, C, Dd], (0, -1, 0), xf)

def temple_model(o, xf, kind=0):
    bx(o, "Black_Plastic", -0.17, 0, -0.12, 0.17, 0.02, 0.12, xf)                  # 台座
    bx(o, "Model_Stone", -0.15, 0.02, -0.1, 0.15, 0.04, 0.1, xf)
    if kind == 1:                                                                   # 舞台造り
        for i in range(6):
            for j in range(3):
                rod(o, "Model_Wood_Dark", (-0.12 + i*0.048, 0.04, -0.06 + j*0.06), (-0.12 + i*0.048, 0.12, -0.06 + j*0.06), 0.004, xf, seg=5)
        bx(o, "Model_Wood_Dark", -0.14, 0.12, -0.09, 0.14, 0.13, 0.09, xf)
        base = 0.13
    else:
        base = 0.04
    bx(o, "Model_Wood_Dark", -0.11, base, -0.07, 0.11, base + 0.07, 0.07, xf)
    for i in range(8):
        x = -0.1 + i*0.0286
        rod(o, "Toy_Red" if kind == 1 else "Model_Wood_Dark", (x, base, 0.072), (x, base + 0.07, 0.072), 0.0035, xf, seg=5)
    hip_roof(o, "Model_Roof", xf, 0.3, 0.2, 0.05, 0.12, base + 0.07)
    bx(o, "Model_Wood_Dark", -0.08, base + 0.1, -0.05, 0.08, base + 0.14, 0.05, xf)
    hip_roof(o, "Model_Roof", xf, 0.25, 0.16, 0.07, 0.1, base + 0.14)
    for sx in (-1, 1):
        bx(o, "Metal_Gold", sx*0.05 - 0.006, base + 0.205, -0.006, sx*0.05 + 0.006, base + 0.235, 0.006, xf)   # 鴟尾

def spire_model(o, xf):
    """尖塔がたくさんある大聖堂の模型"""
    bx(o, "Model_Gold", -0.09, 0, -0.07, 0.09, 0.02, 0.07, xf)
    bx(o, "Model_Gold", -0.06, 0.02, -0.04, 0.06, 0.12, 0.04, xf)
    spires = [(-0.05, 0.03, 0.3), (-0.02, 0.035, 0.36), (0.02, 0.035, 0.36), (0.05, 0.03, 0.3),
              (-0.04, -0.03, 0.26), (0.04, -0.03, 0.26), (0.0, 0.0, 0.42), (0.0, -0.04, 0.33)]
    for (x, z, hh) in spires:
        cyl(o, "Model_Gold", 0.016, hh, tf(xf, xform(tx=x, ty=0.02, tz=z)), seg=8, r_top=0.003)
        for k in range(3):
            cyl(o, "Model_Gold", 0.017 - k*0.003, 0.006, tf(xf, xform(tx=x, ty=0.06 + k*hh*0.25, tz=z)), seg=8)
        sph(o, "Metal_Gold", 0.007, 0.007, 0.007, tf(xf, xform(tx=x, ty=0.02 + hh, tz=z)), seg=6, rings=4)

def arch_model(o, xf):
    """2階建ての建築模型"""
    bx(o, "Furniture_White", -0.17, 0, -0.1, 0.17, 0.01, 0.1, xf)
    bx(o, "Model_Pink", -0.15, 0.01, -0.07, 0.0, 0.17, 0.07, xf)
    bx(o, "Wood_Top", 0.0, 0.01, -0.08, 0.15, 0.1, 0.07, xf)
    bx(o, "Wood_Top", -0.15, 0.17, -0.08, 0.15, 0.185, 0.08, xf)
    for x in (-0.12, -0.07):
        bx(o, "Toy_Window", x, 0.04, 0.0701, x+0.035, 0.08, 0.0711, xf)
        bx(o, "Toy_Window", x, 0.11, 0.0701, x+0.035, 0.15, 0.0711, xf)
    bx(o, "Toy_Window", 0.03, 0.02, 0.0701, 0.12, 0.08, 0.0711, xf)
    bx(o, "Model_Pink", 0.0, 0.1, -0.07, 0.15, 0.17, 0.07, xf)
    bx(o, "Toy_Window", 0.02, 0.11, 0.0701, 0.13, 0.155, 0.0711, xf)

def mini_furniture(o, xf, oa):
    """建築模型用の小さな家具など(火災報知器の上)"""
    bx(o, "Furniture_White", -0.2, 0, -0.06, 0.2, 0.008, 0.06, xf)
    sph(o, "Furniture_White", 0.022, 0.025, 0.022, tf(xf, xform(tx=-0.16, ty=0.035)), seg=10, rings=6)   # エッグチェア
    cyl(o, "Furniture_White", 0.005, 0.02, tf(xf, xform(tx=-0.16, ty=0.008)), seg=6)
    bx(o, "Furniture_White", -0.08, 0.008, -0.03, -0.02, 0.07, 0.03, xf)                                  # 白い建物
    bx(oa, "Acrylic", -0.02, 0.008, -0.03, 0.04, 0.06, 0.03, xf)
    bx(o, "Model_Wood_Dark", 0.06, 0.008, -0.02, 0.07, 0.05, 0.02, xf)
    cyl(o, "Black_Plastic", 0.012, 0.025, tf(xf, xform(tx=0.12, ty=0.008)), seg=10)                       # 観葉植物
    sph(o, "Leaf_Green", 0.022, 0.02, 0.022, tf(xf, xform(tx=0.12, ty=0.045)), seg=8, rings=5)
    bx(o, "Black_Plastic", 0.155, 0.008, -0.012, 0.18, 0.03, 0.012, xf)                                   # 黒い椅子
    bx(o, "Black_Plastic", 0.155, 0.03, -0.012, 0.158, 0.06, 0.012, xf)

def fire_alarm_unit(o, xf):
    """ステンレスの箱に入った火災報知器(ランプ・スピーカー・押しボタン)"""
    bx(o, "Metal_Silver", -0.18, 0, -0.16, 0.18, 0.52, 0.0, xf)
    bx(o, "Metal_Silver", -0.185, 0.5, -0.16, 0.185, 0.52, 0.01, xf)
    bx(o, "Furniture_White", -0.075, 0.04, 0.0, 0.075, 0.47, 0.02, xf)
    bx(o, "Paper", -0.065, 0.05, 0.02, 0.065, 0.46, 0.022, xf)
    sph(o, "Lamp_Red", 0.03, 0.03, 0.015, tf(xf, xform(ty=0.395, tz=0.022)), seg=16, rings=6)          # 赤いランプ
    for i in range(5):                                                                                     # スピーカー穴
        for j in range(5):
            bx(o, "Metal_Dark", -0.035 + i*0.016, 0.24 + j*0.016, 0.022, -0.031 + i*0.016, 0.244 + j*0.016, 0.0225, xf)
    cyl(o, "AED_Red", 0.045, 0.012, tf(xf, xform(ty=0.12, tz=0.022, pitch=90)), seg=24)                  # 押しボタン
    cyl(o, "Black_Plastic", 0.018, 0.016, tf(xf, xform(ty=0.12, tz=0.022, pitch=90)), seg=16)

def power_strip(o, xf):
    bx(o, "Furniture_White", -0.03, 0, -0.012, 0.03, 0.02, 0.012, xf)
    for k in range(2):
        bx(o, "Metal_Dark", -0.02 + k*0.025, 0.02, -0.004, -0.012 + k*0.025, 0.0205, 0.004, xf)

# ---------------- 棚本体 ----------------
def shelf_unit(o, x0, x1, cert_mat):
    xi0, xi1 = x0 + SIDE_T, x1 - SIDE_T
    side = [(Z_BACK, 0.0), (front_z(0), 0.0), (front_z(SH_H), SH_H), (Z_BACK, SH_H)]
    prism_x(o, "Wood_Shelf", x0, xi0, side)
    prism_x(o, "Wood_Shelf", xi1, x1, side)
    # 天板
    prism_x(o, "Wood_Shelf", xi0, xi1, [(Z_BACK, SH_H-0.04), (front_z(SH_H-0.04), SH_H-0.04), (front_z(SH_H), SH_H), (Z_BACK, SH_H)])
    # 上段の背板(斜め張り)
    o.box("Wood_Diagonal", xi0, Y_MID, Z_BACK, xi1, SH_H-0.04, Z_BACK+0.015)
    # 棚板 (前縁は少し引っ込める)
    for y in (Y_MID, Y_TOP):
        fz = front_z(y) - 0.02
        o.box("Wood_Shelf", xi0, y, Z_BACK, xi1, y+BOARD_T, fz)
    o.box("Wood_Shelf", xi0, Y_ITEMS, Z_BACK, xi1, Y_ITEMS+BOARD_T, 0.36)       # 模型を置く奥の棚
    # 下の引き出し(前板は少し後ろに傾斜、斜め張り)
    fz0 = front_z(0)
    prism_x(o, "Wood_Shelf", xi0, xi1, [(Z_BACK, 0.0), (fz0-0.03, 0.0), (fz0-0.06, 0.40), (Z_BACK, 0.40)])
    o.box("Wood_Diagonal", xi0+0.005, 0.01, fz0-0.035, xi1-0.005, 0.39, fz0-0.02,
          xf=xform(pitch=-4.3, pivot=(0, 0.0, fz0-0.03)))
    # 証書を立てかける傾斜板と受け
    zb, yb, zt, yt = fz0-0.07, 0.42, 0.37, Y_ITEMS
    ang = math.degrees(math.atan2(zb - zt, yt - yb))
    Lsl = math.hypot(zb - zt, yt - yb)
    o.box("Wood_Shelf", xi0, 0, -0.025, xi1, Lsl, 0.0, xf=xform(ty=yb, tz=zb, pitch=-ang))
    o.box("Wood_Shelf", xi0, 0.40, zb-0.01, xi1, 0.44, zb+0.05)                   # 受けの桟
    certificate(o, xform(tx=(x0+x1)/2, ty=0.44, tz=zb + 0.02, pitch=-ang), cert_mat)

def build_shelves():
    for c in range(COLS):
        x0 = SHELF_X0 + c*COL_W; x1 = x0 + COL_W
        o = new(f"Display_Shelf_{c+1:02d}")
        shelf_unit(o, x0, x1, "Cert_A" if c % 3 != 2 else "Cert_B")

    # ---- 小物 (列ごと)。xm: 列の中心X, 各段の上面Y ----
    def col(c): return SHELF_X0 + c*COL_W + COL_W/2
    yI, yM, yT = Y_ITEMS + BOARD_T, Y_MID + BOARD_T, Y_TOP + BOARD_T

    o = new("Prop_Poster_Stand"); poster_stand(o, at(col(0) - 0.12, yT, 0.17), oa=new("Prop_Poster_Stand_Acrylic"))
    o = new("Prop_Airplane");     airplane(o, at(col(0) + 0.2, yT, 0.18, yaw=-30))
    o = new("Prop_Excavator_01"); excavator(o, at(col(0) - 0.2, yM, 0.2, yaw=60, s=1.3))
    o = new("Prop_WheelLoader");  wheel_loader(o, at(col(0) + 0.05, yM, 0.25, yaw=-70, s=1.2))
    o = new("Prop_Wood_Block");   toy_block(o, at(col(0) + 0.25, yM, 0.25))
    o = new("Prop_Truck_01");     truck(o, at(col(0) + 0.05, yI, 0.17, yaw=90, s=1.0))
    o = new("Prop_Excavator_02"); excavator(o, at(col(0) - 0.25, yI, 0.12, yaw=110, s=1.1))

    o = new("Prop_Folder_Closed"); folder_closed(o, at(col(1) - 0.2, yT, 0.12, yaw=0))
    o = new("Prop_Folder_01");     folder_open(o, at(col(1) + 0.12, yT, 0.12))
    o = new("Prop_Tablet_01");     tablet(o, at(col(1) - 0.17, yM, 0.18))
    o = new("Prop_Pumpkin_Bucket");pumpkin_bucket(o, at(col(1) + 0.18, yM, 0.2, yaw=0))
    o = new("Prop_Boxed_Car");     boxed_car(o, at(col(1) - 0.12, yI, 0.2, yaw=0), oa=new("Prop_Boxed_Car_Acrylic"))
    o = new("Prop_Model_Car");     model_car(o, at(col(1) - 0.12, yI + 0.15, 0.2, yaw=90))
    o = new("Prop_Truck_02");      truck(o, at(col(1) + 0.08, yI, 0.26, yaw=90, s=0.85), trailer="Metal_Silver")
    o = new("Prop_Model_Car_02");  model_car(o, at(col(1) + 0.25, yI, 0.1, yaw=80), "Toy_Red")

    o = new("Prop_Folder_02");     folder_open(o, at(col(2), yT, 0.12))
    o = new("Prop_Tablet_02");     tablet(o, at(col(2) - 0.15, yM, 0.18), cable=True)
    o = new("Prop_White_Monitor"); white_monitor(o, at(col(2) - 0.05, yI, 0.2))
    o = new("Prop_Succulent");     succulent(o, at(col(2) + 0.28, yI, 0.28))
    o = new("Prop_Maple_01")
    for i, (dx, dz, m) in enumerate([(-0.3, 0.3, "Maple_Orange"), (-0.25, 0.25, "Maple_Red"), (-0.2, 0.32, "Maple_Orange"), (0.1, 0.3, "Maple_Red")]):
        maple_leaf(o, at(col(2) + dx, yI + 0.004*i, dz, yaw=i*47), m)
    o = new("Prop_Persimmon_01");  persimmon(o, at(col(2) - 0.22, yI, 0.3))

    o = new("Prop_Folder_03");     folder_open(o, at(col(3), yT, 0.12))
    o = new("Prop_Pumpkin_Pail");  pumpkin_pail(o, at(col(3) + 0.05, yM, 0.2))
    o = new("Prop_IT_Pop");        it_pop(o, at(col(3) - 0.2, yI, 0.22))
    o = new("Prop_Speaker");       dodeca_speaker(o, at(col(3) + 0.1, yI + 0.11, 0.2))
    o = new("Prop_White_Cube");    white_cube(o, at(col(3) + 0.1, yI, 0.2))
    o = new("Prop_Controller_01"); controller(o, at(col(3) - 0.28, yI, 0.32, yaw=20))
    o = new("Prop_Chestnuts")
    for i in range(3): chestnut(o, at(col(3) - 0.1 + i*0.03, yI, 0.33 - i*0.01))
    o = new("Prop_Persimmon_02");  persimmon(o, at(col(3) + 0.02, yI, 0.33))

    # ---- 5列目: 黒い帽子 / 表彰状 ----
    o = new("Prop_Folder_04");      folder_bifold(o, at(col(4), yT, 0.12))
    o = new("Prop_Felt_Hat_Black"); felt_hat(o, at(col(4) - 0.17, yM, 0.2, yaw=-10), "Felt_Black", "Felt_Orange")
    o = new("Prop_Tablet_03");      tablet(o, at(col(4) + 0.12, yM, 0.18))
    o = new("Prop_Award_Hyoushou"); award_big(o, at(col(4) + 0.08, yI, 0.13))
    o = new("Prop_Acrylic_Figure"); acrylic_figure(o, at(col(4) - 0.27, yI, 0.27), new("Prop_Acrylic_Figure_Case"))
    o = new("Prop_Maple_02")
    for i, (dx, dz, m) in enumerate([(-0.2, 0.33, "Maple_Red"), (-0.12, 0.3, "Maple_Orange"), (-0.05, 0.34, "Maple_Red"), (0.0, 0.31, "Maple_Red")]):
        maple_leaf(o, at(col(4) + dx, yI + 0.004*i, dz, yaw=i*61), m)
    o = new("Prop_Chestnut_Burr");  chestnut_burr(o, at(col(4) - 0.1, yI, 0.3))
    o = new("Prop_Persimmon_03");   persimmon(o, at(col(4) - 0.02, yI, 0.33))

    # ---- 6列目: 紫の帽子 / 黒電話 ----
    o = new("Prop_Folder_05");      folder_bifold(o, at(col(5), yT, 0.12))
    o = new("Prop_Succulent_02");   succulent(o, at(col(5) - 0.3, yM, 0.25))
    o = new("Prop_Tablet_04");      tablet(o, at(col(5) - 0.12, yM, 0.18))
    o = new("Prop_Felt_Hat_Purple");felt_hat(o, at(col(5) + 0.16, yM, 0.22, yaw=8), "Felt_Purple", "Felt_Black", r=0.12)
    o = new("Prop_Router");         router(o, at(col(5) - 0.3, yI, 0.2))
    o = new("Prop_Jack_O_Lantern"); jack_o_lantern(o, at(col(5) - 0.17, yI, 0.26))
    o = new("Prop_Clear_Case");     clear_case(o, at(col(5) - 0.06, yI, 0.22), new("Prop_Clear_Case_Acrylic"))
    o = new("Prop_Rotary_Phone");   rotary_phone(o, at(col(5) + 0.15, yI, 0.22, yaw=5))
    o = new("Prop_Keychains");      keychains(o, at(col(5) - 0.15, yI, 0.35))

    # ---- 7列目: 目録 / 火災報知器 ----
    o = new("Prop_Envelope_Mokuroku"); envelope(o, at(col(6) - 0.2, yT, 0.14, yaw=-5))
    o = new("Prop_Folder_06");      folder_open(o, at(col(6) + 0.08, yT, 0.12, ), w=0.17)
    o = new("Prop_Mini_Furniture"); mini_furniture(o, at(col(6), yM, 0.25), new("Prop_Mini_Furniture_Acrylic"))
    o = new("Prop_Fire_Alarm");     fire_alarm_unit(o, at(col(6), yI - 0.01, 0.48))

    # ---- 8列目: ドローン / 建築模型 ----
    o = new("Prop_Drone_Big");      drone_big(o, at(col(7), yT, 0.2, yaw=15))
    o = new("Prop_Arch_Model");     arch_model(o, at(col(7) - 0.05, yM, 0.2))
    o = new("Prop_Power_Strip");    power_strip(o, at(col(7) + 0.3, yM, 0.25))
    o = new("Prop_VR_Goggles");     vr_goggles(o, at(col(7) - 0.25, yI, 0.2, yaw=10))
    o = new("Prop_Drone_Small_01"); drone_small(o, at(col(7) + 0.05, yI + 0.02, 0.18, yaw=20))
    o = new("Prop_Drone_Small_02"); drone_small(o, at(col(7) - 0.08, yI, 0.3, yaw=-10), frame="Furniture_White", guards=True, s=0.8)
    o = new("Prop_Controller_02");  controller(o, at(col(7) + 0.2, yI, 0.3, yaw=-15))

    # ---- 9列目: 寺の模型 / 大聖堂の模型 ----
    o = new("Prop_Temple_Model_01"); temple_model(o, at(col(8) - 0.12, yT, 0.2), kind=1)
    o = new("Prop_Card_01");         card_stand(o, at(col(8) + 0.22, yT, 0.2))
    o = new("Prop_Temple_Model_02"); temple_model(o, at(col(8) - 0.12, yM, 0.2), kind=0)
    o = new("Prop_Card_02");         card_stand(o, at(col(8) + 0.22, yM, 0.2))
    o = new("Prop_Spire_Model");     spire_model(o, at(col(8) - 0.12, yI, 0.2))
    o = new("Prop_Card_03");         card_stand(o, at(col(8) + 0.2, yI, 0.22))

    o = new("Plant_Potted");       plant_dracaena(o, at(col(0) - 0.15, 0, 0.85))

build_shelves()
