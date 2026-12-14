# -*- coding: utf-8 -*-
"""ホワイトボード(掲示物)・折りたたみパーティション・ロールアップバナー・イーゼル・吊り下げポスター
build_lobby.py から shelf_props.py の後に読み込まれます(書き出し前の座標系)"""
import math

WB_X0 = SHELF_X0 + COLS*COL_W + 0.05      # 棚の右隣から
WB_W, WB_N = 0.76, 4
WB_FACE_Z = 0.13

def notice(o, idx, cx, cy, w=0.3):
    """合格率の掲示 (Lobby_Notices.png の idx 番目, 4列x2行)"""
    c, r = idx % 4, idx // 4
    rect = (c/4, 1 - (r+1)/2, (c+1)/4, 1 - r/2)
    h = w*0.75
    bx(o, "Acrylic_Sheet", cx - w/2 - 0.005, cy - h/2 - 0.005, WB_FACE_Z, cx + w/2 + 0.005, cy + h/2 + 0.005, WB_FACE_Z + 0.002, xform())
    decal(o, "Notices", w, h, xform(tx=cx, ty=cy, tz=WB_FACE_Z + 0.0025), rect=rect)

def leaf_on_wall(o, x, y, rot, mat, s=1.0):
    f = lambda p: xform(tx=x, ty=y, tz=WB_FACE_Z + 0.004)(xform(roll=rot)(xform(pitch=90, scale=s)(p)))
    maple_leaf(o, f, mat)

def maple_branch(o, x, y, s=1.0):
    """壁に貼った紅葉の枝"""
    pts = [(0, 0), (0.06, 0.1), (0.1, 0.2), (0.13, 0.32), (0.12, 0.42)]
    for i in range(len(pts)-1):
        p0 = (x + pts[i][0]*s, y + pts[i][1]*s, WB_FACE_Z + 0.006); p1 = (x + pts[i+1][0]*s, y + pts[i+1][1]*s, WB_FACE_Z + 0.006)
        rod(o, "Trunk_Brown", p0, p1, 0.003, xform(), seg=5)
    leaves = [(0.05, 0.12, 20, "Maple_Red"), (0.12, 0.08, -40, "Maple_Orange"), (0.02, 0.22, 60, "Maple_Red"), (0.16, 0.2, -10, "Maple_Red"),
              (0.08, 0.3, 30, "Maple_Orange"), (0.18, 0.33, -60, "Maple_Red"), (0.1, 0.42, 10, "Maple_Red"), (0.0, 0.36, 80, "Maple_Orange"),
              (0.2, 0.44, -30, "Maple_Orange"), (0.14, 0.0, 0, "Maple_Red")]
    for (dx, dy, r, m) in leaves:
        leaf_on_wall(o, x + dx*s, y + dy*s, r, m, s=1.3*s)

def build_whiteboards():
    for i in range(WB_N):
        x0 = WB_X0 + i*WB_W; x1 = x0 + WB_W
        o = new(f"Whiteboard_Panel_{i+1:02d}")
        o.box("Wood_Diagonal", x0, 0, 0.06, x1, 0.55, 0.12)                       # 下の斜め張り
        o.box("Wood_Shelf", x0, 0.55, 0.06, x1, 0.6, 0.135)                       # 腰の桟
        o.box("Whiteboard_Gloss", x0, 0.6, 0.06, x1, 2.15, WB_FACE_Z)             # ボード面
        o.box("Wood_Shelf", x0, 2.15, 0.06, x1, 2.2, 0.135)                       # 上の桟
        o.box("Wood_Shelf", x0, 0, 0.06, x0 + 0.05, 2.2, 0.14)                    # 縦の柱
        if i == WB_N - 1:
            o.box("Wood_Shelf", x1 - 0.05, 0, 0.06, x1, 2.2, 0.14)
        for hy in (0.9, 1.9):                                                     # 蝶番
            o.box("Metal_Silver", x0 - 0.008, hy, 0.135, x0 + 0.008, hy + 0.08, 0.142)

    # 写真と同じ並び(正面から見て左から)にするため、パネル番号と左右を反転
    cx = lambda i, f: WB_X0 + (WB_N-1-i)*WB_W + 0.05 + (WB_W - 0.05)*(1-f)
    # 1枚目: ハロウィンの切り抜き + 見学お礼 + 紅葉の枝
    o = new("Board_Felt_Halloween")
    decal(o, "Felt_Halloween", 0.5, 0.31, xform(tx=cx(0, 0.47), ty=1.68, tz=WB_FACE_Z + 0.002))
    o = new("Board_ThankYou_Poster")
    decal(o, "ThankYou", 0.5, 0.36, xform(tx=cx(0, 0.5), ty=1.05, tz=WB_FACE_Z + 0.002))
    for (px, py) in [(-0.24, 0.17), (0.24, 0.17), (-0.24, -0.17), (0.24, -0.17)]:
        cyl(o, "Acrylic_Sheet", 0.008, 0.006, xform(tx=cx(0, 0.5) + px, ty=1.05 + py, tz=WB_FACE_Z, pitch=90), seg=8)
    o = new("Board_Maple_Branch");   maple_branch(o, cx(0, 0.55), 1.62, s=1.0)
    o = new("Board_Maple_Leaves")
    for (i, f, y, r, m) in [(0, 0.12, 1.48, 20, "Maple_Orange"), (1, 0.08, 1.45, -30, "Maple_Orange"), (1, 0.25, 1.35, 40, "Maple_Orange"), (1, 0.45, 1.05, 0, "Maple_Red"), (2, 0.95, 1.18, 30, "Maple_Red")]:
        leaf_on_wall(o, cx(i, f), y, r, m, s=1.4)
    # 2枚目・3枚目: 合格率の掲示
    o = new("Board_Notices")
    for idx, (i, f, y) in enumerate([(1, 0.33, 1.85), (1, 0.62, 1.45), (1, 0.33, 1.15), (1, 0.62, 0.78),
                                     (2, 0.65, 1.88), (2, 0.38, 1.47), (2, 0.65, 1.12), (2, 0.38, 0.78)]):
        notice(o, idx, cx(i, f), y)

def build_partition():
    """アルミ枠の木目パーティション(3枚折り・キャスター付き)"""
    o = new("Folding_Partition")
    segs = [((18.68, 0.6), (19.25, 0.25)), ((19.25, 0.25), (19.9, 0.35)), ((19.9, 0.35), (19.9, 1.0))]
    for (a, b) in segs:
        L = math.hypot(b[0]-a[0], b[1]-a[1]); yaw = math.degrees(math.atan2(-(b[1]-a[1]), b[0]-a[0]))
        f = xform(tx=a[0], tz=a[1], yaw=yaw)
        bx(o, "Wood_Laminate", 0.025, 0.12, -0.012, L-0.025, 1.78, 0.012, f)
        bx(o, "Metal_Silver", 0, 0.1, -0.015, 0.025, 1.8, 0.015, f)
        bx(o, "Metal_Silver", L-0.025, 0.1, -0.015, L, 1.8, 0.015, f)
        bx(o, "Metal_Silver", 0, 1.78, -0.015, L, 1.8, 0.015, f)
        bx(o, "Metal_Silver", 0, 0.1, -0.015, L, 0.12, 0.015, f)
        for t in (0.08, L-0.08):
            bx(o, "Metal_Silver", t-0.015, 0.05, -0.12, t+0.015, 0.08, 0.12, f)         # 足
            for zz in (-0.1, 0.1):
                cyl(o, "Speaker_Gray", 0.025, 0.02, tf(f, xform(tx=t-0.01, ty=0.025, tz=zz, roll=-90)), seg=12)  # キャスター
                bx(o, "Metal_Silver", t-0.012, 0.03, zz-0.01, t+0.012, 0.05, zz+0.01, f)

def build_banner():
    """ロールアップバナー(柄は Textures/Lobby_Banner.png。ロゴ入りの写真に差し替え可)"""
    o = new("Rollup_Banner")
    x, z, w = 19.2, 1.15, 0.8
    bx(o, "Metal_Silver", x - w/2 - 0.02, 0, z - 0.06, x + w/2 + 0.02, 0.09, z + 0.06, xform())
    cyl(o, "Metal_Silver", 0.06, w + 0.04, xform(tx=x - w/2 - 0.02, ty=0.06, tz=z, roll=-90), seg=16)
    for sx in (-1, 1):
        bx(o, "Metal_Silver", x + sx*0.32 - 0.03, 0, z - 0.2, x + sx*0.32 + 0.03, 0.02, z + 0.2, xform())   # 脚
    bx(o, "Paper", x - w/2, 0.1, z - 0.004, x + w/2, 2.05, z, xform())
    decal(o, "Banner", w, 1.95, xform(tx=x, ty=1.075, tz=z + 0.0005))
    bx(o, "Metal_Silver", x - w/2 - 0.01, 2.04, z - 0.012, x + w/2 + 0.01, 2.07, z + 0.008, xform())
    rod(o, "Metal_Silver", (x, 0.09, z - 0.03), (x, 2.04, z - 0.03), 0.008, xform())

def build_easel():
    o = new("Easel_Poster")
    f = xform(tx=18.25, tz=1.75, yaw=-20)
    for sx in (-1, 1):
        rod(o, "Frame_Brown", (sx*0.42, 0, 0.12), (sx*0.36, 1.75, -0.05), 0.015, f)
    rod(o, "Frame_Brown", (0, 0, -0.55), (0, 1.7, -0.06), 0.015, f)
    rod(o, "Frame_Brown", (-0.45, 0.86, 0.15), (0.45, 0.86, 0.15), 0.012, f)
    rod(o, "Frame_Brown", (-0.4, 0.86, 0.15), (-0.4, 0.86, 0.06), 0.01, f); rod(o, "Frame_Brown", (0.4, 0.86, 0.15), (0.4, 0.86, 0.06), 0.01, f)
    t = tf(f, xform(ty=0.88, tz=0.17, pitch=-11))
    bx(o, "Metal_Silver", -0.47, 0, -0.012, 0.47, 0.67, 0.0, t)
    decal(o, "EaselPoster", 0.9, 0.63, tf(t, xform(ty=0.335, tz=0.0006)))

def build_hanging_poster():
    o = new("Hanging_Poster")
    x, z = W - 0.12, 4.4
    f = xform(tx=x, tz=z, yaw=-90)             # -X 向き(室内向き)
    bx(o, "Paper", -0.36, 1.25, -0.003, 0.36, 2.4, 0.0, f)
    decal(o, "HangingPoster", 0.7, 1.1, tf(f, xform(ty=1.825, tz=0.0006)))
    for yy in (1.24, 2.4):
        rod(o, "Metal_Silver", (-0.38, yy, 0.005), (0.38, yy, 0.005), 0.008, f)
    for sx in (-0.3, 0.3):
        rod(o, "Metal_Silver", (sx, 2.4, 0.005), (sx, H, 0.005), 0.0015, f, seg=4)

def build_sign_wall():
    o = new("Sign_Wall_Black")                 # ホワイトボード上の黒い壁 (ロゴ文字は Sign_Logo_Plate_02 に貼る)
    o.box("Mat_Dark", WB_X0 + 0.3, 2.2, 0.0, WB_X0 + 3.2, H - 0.3, 0.05)
    o = new("Sign_Logo_Plate_02")
    o.box("Metal_Dark", WB_X0 + 0.9, 2.3, 0.05, WB_X0 + 2.6, 3.0, 0.08)

build_whiteboards()
build_partition()
build_banner()
build_easel()
build_hanging_poster()
build_sign_wall()
