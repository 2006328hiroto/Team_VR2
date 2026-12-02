#!/usr/bin/env python3
"""
エレベーター内部モデル 再生成スクリプト
  設定ファイル(JSON) → パーツ別OBJ / 結合OBJ / パーツ一覧CSV / プレビュー画像

使い方:
  python generate.py ../config/elevator_room.json --out ..           (全部)
  python generate.py ../config/elevator_room.json --out .. --no-preview
  python generate.py ../config/elevator_room.json --out .. --only door_leaf_01 mirror

必要: Python 3.8+ / numpy / Pillow (プレビューのみ)

座標系: JSON は Unity 座標(左手系, Y-up, 単位m)。
OBJ は一般的な右手系で書き出すため X を反転して保存する(Unity で読み込むと元の向きに戻る)。
"""
import argparse, csv, json, math, os, sys
import numpy as np

# ----------------------------------------------------------------------------- config

OVERRIDE_KEYS = ("position", "rotation", "size", "hole", "holeOffset")


def expand_parts(cfg):
    """parts + arrays(個数・間隔) を個別パーツへ展開し、overrides を適用する。"""
    out = []
    for p in cfg.get("parts", []):
        q = dict(p); q["array"] = ""; q["index"] = 0
        out.append(q)
    for a in cfg.get("arrays", []):
        ov = {o["index"]: o for o in a.get("overrides", [])}
        for k in ov:
            if not 1 <= k <= a["count"]:
                print(f"[warn] {a['name']}: override index {k} は count={a['count']} の範囲外", file=sys.stderr)
        for i in range(a["count"]):
            q = {k: v for k, v in a.items() if k not in ("count", "step", "overrides")}
            q["position"] = [a["position"][j] + a["step"][j] * i for j in range(3)]
            q["name"] = f"{a['name']}_{i+1:02d}"
            q["nameJp"] = f"{a['nameJp']} {i+1}"
            q["array"] = a["name"]; q["index"] = i + 1
            o = ov.get(i + 1)
            if o and o.get("hidden"):
                continue   # 個別に削除 / 単独パーツへ切り離し済み
            if o:
                for k in OVERRIDE_KEYS:
                    if o.get(k):
                        q[k] = list(o[k])
                for k in ("material", "source", "sourceDetail"):
                    if o.get(k):
                        q[k] = o[k]
            out.append(q)
    names = [p["name"] for p in out]
    dup = {n for n in names if names.count(n) > 1}
    if dup:
        raise SystemExit(f"パーツ名が重複しています: {sorted(dup)}")
    mats = {m["name"] for m in cfg.get("materials", [])}
    for p in out:
        if p["material"] not in mats:
            raise SystemExit(f"{p['name']}: マテリアル '{p['material']}' が materials に定義されていません")
    return out

# ----------------------------------------------------------------------------- mesh building


class Mesh:
    def __init__(self):
        self.v, self.n, self.uv, self.tri = [], [], [], []

    def add_quad(self, pts, normal, uvs=None, normals=None):
        """pts: 4点(反時計/時計どちらでも)。法線方向を向くよう自動で巻き順を決める。"""
        pts = [np.asarray(p, float) for p in pts]
        nrm = np.asarray(normal, float)
        if np.dot(np.cross(pts[1] - pts[0], pts[2] - pts[0]), nrm) < 0:
            pts = pts[::-1]
            if uvs is not None: uvs = uvs[::-1]
            if normals is not None: normals = normals[::-1]
        base = len(self.v)
        for k, p in enumerate(pts):
            self.v.append(p)
            self.n.append(np.asarray(normals[k], float) if normals is not None else nrm)
            self.uv.append(uvs[k] if uvs is not None else (0.0, 0.0))
        self.tri += [(base, base + 1, base + 2), (base, base + 2, base + 3)]

    def add_tri(self, pts, normal, uvs):
        pts = [np.asarray(p, float) for p in pts]
        nrm = np.asarray(normal, float)
        if np.dot(np.cross(pts[1] - pts[0], pts[2] - pts[0]), nrm) < 0:
            pts = pts[::-1]; uvs = uvs[::-1]
        base = len(self.v)
        for k, p in enumerate(pts):
            self.v.append(p); self.n.append(nrm); self.uv.append(uvs[k])
        self.tri.append((base, base + 1, base + 2))


# 面ごとの (法線, U軸, V軸)  … UV = 1m で 1.0
FACES = [((1, 0, 0), (0, 0, -1), (0, 1, 0)), ((-1, 0, 0), (0, 0, 1), (0, 1, 0)),
         ((0, 1, 0), (1, 0, 0), (0, 0, -1)), ((0, -1, 0), (1, 0, 0), (0, 0, 1)),
         ((0, 0, 1), (1, 0, 0), (0, 1, 0)), ((0, 0, -1), (-1, 0, 0), (0, 1, 0))]


def add_box(m, size, center=(0, 0, 0)):
    s = np.asarray(size, float) / 2; c = np.asarray(center, float)
    for n, u, v in FACES:
        n, u, v = (np.asarray(a, float) for a in (n, u, v))
        hn, hu, hv = np.abs(n) @ s, np.abs(u) @ s, np.abs(v) @ s
        pts, uvs = [], []
        for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            p = c + n * hn + u * hu * a + v * hv * b
            pts.append(p); uvs.append((float(p @ u), float(p @ v)))
        m.add_quad(pts, n, uvs)


def add_cylinder(m, diameter, length, segments=16):
    r, h = diameter / 2, length / 2
    seg = max(3, int(segments))
    ang = [2 * math.pi * i / seg for i in range(seg + 1)]
    for i in range(seg):
        a0, a1 = ang[i], ang[i + 1]
        c0, s0, c1, s1 = math.cos(a0), math.sin(a0), math.cos(a1), math.sin(a1)
        pts = [(r * c0, -h, r * s0), (r * c1, -h, r * s1), (r * c1, h, r * s1), (r * c0, h, r * s0)]
        nr = [(c0, 0, s0), (c1, 0, s1), (c1, 0, s1), (c0, 0, s0)]
        uvs = [(a0 * r, -h), (a1 * r, -h), (a1 * r, h), (a0 * r, h)]
        mid = ((c0 + c1) / 2, 0, (s0 + s1) / 2)
        m.add_quad(pts, mid, uvs, nr)
        for y, ny in ((h, 1), (-h, -1)):
            tp = [(0, y, 0), (r * c0, y, r * s0), (r * c1, y, r * s1)]
            m.add_tri(tp, (0, ny, 0), [(p[0], p[2]) for p in tp])


def add_frame(m, size, border, open_bottom=False):
    w, h, d = size; b = border
    add_box(m, (b, h, d), (-(w - b) / 2, 0, 0))
    add_box(m, (b, h, d), ((w - b) / 2, 0, 0))
    add_box(m, (w - 2 * b, b, d), (0, (h - b) / 2, 0))
    if not open_bottom:
        add_box(m, (w - 2 * b, b, d), (0, -(h - b) / 2, 0))


def add_panel_with_hole(m, size, hole, off):
    w, h, d = size; hw, hh = hole; ox, oy = off
    l, r = ox - hw / 2, ox + hw / 2
    bt, tp = oy - hh / 2, oy + hh / 2
    if l > -w / 2: add_box(m, (l + w / 2, h, d), ((-w / 2 + l) / 2, 0, 0))
    if r < w / 2: add_box(m, (w / 2 - r, h, d), ((r + w / 2) / 2, 0, 0))
    if bt > -h / 2: add_box(m, (hw, bt + h / 2, d), (ox, (-h / 2 + bt) / 2, 0))
    if tp < h / 2: add_box(m, (hw, h / 2 - tp, d), (ox, (tp + h / 2) / 2, 0))


def build_mesh(p):
    m = Mesh(); t = p["type"]; s = p["size"]
    if t == "box":
        add_box(m, s)
    elif t == "cylinder":
        add_cylinder(m, s[0], s[1], p.get("segments", 16))
    elif t == "frame":
        add_frame(m, s, p["border"], p.get("openBottom", False))
    elif t == "panelWithHole":
        add_panel_with_hole(m, s, p["hole"], p["holeOffset"])
    else:
        raise SystemExit(f"{p['name']}: 未対応の形状 '{t}'")
    return m


def unity_rotation(euler_deg):
    """Unity の Quaternion.Euler と同じ順序 (Z→X→Y)。"""
    x, y, z = (math.radians(a) for a in euler_deg)
    Rx = np.array([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]])
    Ry = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    Rz = np.array([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]])
    return Ry @ Rx @ Rz

# ----------------------------------------------------------------------------- OBJ


def write_obj(path, meshes, mtllib):
    """meshes: [(name, material, V, N, UV, TRI)] を Unity座標で受け取り、X反転して右手系OBJで書く。"""
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("# elevator_room generate.py  units=m, Y-up, right-handed (Unity: X is flipped on import)\n")
        f.write(f"mtllib {mtllib}\n")
        vo = 1
        for name, mat, V, N, UV, T in meshes:
            f.write(f"o {name}\n")
            for v in V: f.write(f"v {-v[0]:.5f} {v[1]:.5f} {v[2]:.5f}\n")
            for uv in UV: f.write(f"vt {uv[0]:.5f} {uv[1]:.5f}\n")
            for n in N: f.write(f"vn {-n[0]:.4f} {n[1]:.4f} {n[2]:.4f}\n")
            f.write(f"usemtl {mat}\ns off\n")
            for a, b, c in T:   # X反転で巻き順も反転
                a, b, c = a + vo, b + vo, c + vo
                f.write(f"f {a}/{a}/{a} {c}/{c}/{c} {b}/{b}/{b}\n")
            vo += len(V)


def write_mtl(path, materials):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        for m in materials:
            r, g, b = hex_rgb(m["color"])
            f.write(f"newmtl {m['name']}\nKd {r:.4f} {g:.4f} {b:.4f}\nKa 0 0 0\n")
            f.write(f"Ks {0.04 + 0.5 * m['metallic']:.3f} {0.04 + 0.5 * m['metallic']:.3f} {0.04 + 0.5 * m['metallic']:.3f}\n")
            f.write(f"Ns {10 + 900 * m['smoothness']:.0f}\nd {m['alpha']:.3f}\n")
            if m.get("emission", 0) > 0:
                f.write(f"Ke {r:.4f} {g:.4f} {b:.4f}\n")
            f.write("illum 2\n\n")


def hex_rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))

# ----------------------------------------------------------------------------- CSV

CSV_HEAD = ["name", "nameJp", "type", "category", "array", "index",
            "pos_x", "pos_y", "pos_z", "rot_x", "rot_y", "rot_z", "size_x", "size_y", "size_z",
            "border", "hole_w", "hole_h", "holeOffset_x", "holeOffset_y",
            "material", "source", "sourceDetail", "tolerance", "basis", "obj"]


def write_csv(path, parts):
    with open(path, "w", encoding="utf-8-sig", newline="") as f:
        w = csv.writer(f); w.writerow(CSV_HEAD)
        for p in parts:
            w.writerow([p["name"], p["nameJp"], p["type"], p["category"], p["array"], p["index"] or "",
                        *[round(v, 4) for v in p["position"]], *p["rotation"], *[round(v, 4) for v in p["size"]],
                        p.get("border", 0), *p.get("hole", [0, 0]), *p.get("holeOffset", [0, 0]),
                        p["material"], p["source"], p.get("sourceDetail", ""), p.get("tolerance", ""),
                        p.get("basis", ""), f"obj/{p['category']}/{p['name']}.obj"])

# ----------------------------------------------------------------------------- preview renderer


def render(tris, cols, ids, eye, target, fov_deg, W, H, up=(0, 1, 0), near=0.02):
    eye = np.asarray(eye, float); f = np.asarray(target, float) - eye; f /= np.linalg.norm(f)
    r = np.cross(np.asarray(up, float), f)   # 左手系: up × forward = right
    if np.linalg.norm(r) < 1e-6: r = np.array([1.0, 0, 0])
    r /= np.linalg.norm(r); u = np.cross(f, r)
    fy = 1 / math.tan(math.radians(fov_deg) / 2); fx = fy * H / W
    img = np.ones((H, W, 3)) * np.array([0.93, 0.93, 0.95])
    zb = np.full((H, W), np.inf); idb = np.full((H, W), -1, int)
    cam = (tris - eye) @ np.stack([r, u, f], 1)          # (n,3,3) camera space
    light = -f * 0.6 + u * 0.5 + r * 0.2
    for k in range(len(cam)):
        poly = clip_near(cam[k], near)
        if len(poly) < 3: continue
        n_world = np.cross(tris[k][1] - tris[k][0], tris[k][2] - tris[k][0])
        nl = np.linalg.norm(n_world)
        if nl < 1e-12: continue
        n_world /= nl
        if np.dot(n_world, tris[k][0] - eye) > 0: continue   # back-face
        shade = 0.55 + 0.45 * abs(np.dot(n_world, light / np.linalg.norm(light)))
        c = np.clip(np.asarray(cols[k]) * shade, 0, 1)
        P = np.array([[W / 2 * (1 + fx * p[0] / p[2]), H / 2 * (1 - fy * p[1] / p[2]), p[2]] for p in poly])
        for j in range(1, len(P) - 1):
            raster(P[0], P[j], P[j + 1], c, ids[k], img, zb, idb)
    # outline where part id changes
    e = np.zeros((H, W), bool)
    e[:, 1:] |= idb[:, 1:] != idb[:, :-1]; e[1:, :] |= idb[1:, :] != idb[:-1, :]
    img[e] *= 0.45
    return (np.clip(img, 0, 1) * 255).astype(np.uint8)


def clip_near(tri, near):
    out = []
    for i in range(3):
        a, b = tri[i], tri[(i + 1) % 3]
        ia, ib = a[2] >= near, b[2] >= near
        if ia: out.append(a)
        if ia != ib:
            t = (near - a[2]) / (b[2] - a[2]); out.append(a + (b - a) * t)
    return out


def raster(a, b, c, col, pid, img, zb, idb):
    H, W = zb.shape
    x0, x1 = int(max(0, math.floor(min(a[0], b[0], c[0])))), int(min(W - 1, math.ceil(max(a[0], b[0], c[0]))))
    y0, y1 = int(max(0, math.floor(min(a[1], b[1], c[1])))), int(min(H - 1, math.ceil(max(a[1], b[1], c[1]))))
    if x0 > x1 or y0 > y1: return
    area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    if abs(area) < 1e-9: return
    xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
    w0 = ((b[0] - xs) * (c[1] - ys) - (b[1] - ys) * (c[0] - xs)) / area
    w1 = ((c[0] - xs) * (a[1] - ys) - (c[1] - ys) * (a[0] - xs)) / area
    w2 = 1 - w0 - w1
    inside = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
    if not inside.any(): return
    invz = w0 / a[2] + w1 / b[2] + w2 / c[2]
    z = 1 / np.where(inside, invz, 1)
    sub = zb[y0:y1 + 1, x0:x1 + 1]
    m = inside & (z < sub - 1e-5)
    sub[m] = z[m]
    img[y0:y1 + 1, x0:x1 + 1][m] = col
    idb[y0:y1 + 1, x0:x1 + 1][m] = pid


TINT = {"JIS規格": np.array([0.35, 0.62, 1.0]), "目視推定": np.array([1.0, 0.55, 0.1])}


def make_previews(cfg, parts, world, outdir, photos=None):
    from PIL import Image, ImageDraw, ImageFont
    os.makedirs(outdir, exist_ok=True)
    mats = {m["name"]: m for m in cfg["materials"]}
    Wr, Dr, Hr = cfg["room"]["width"], cfg["room"]["depth"], cfg["room"]["height"]
    font = load_font(ImageFont, 20); small = load_font(ImageFont, 15)

    def gather(tint, hide=()):
        T, C, I = [], [], []
        for pid, (p, (V, Tr)) in enumerate(zip(parts, world)):
            if p["name"] in hide or p["category"] in hide: continue
            col = np.array(hex_rgb(mats[p["material"]]["color"]))
            if mats[p["material"]].get("emission", 0) > 0: col = np.minimum(1, col * 1.15)
            if tint and p["source"] != "実測":
                tc = TINT.get(p.get("sourceDetail", ""), TINT["目視推定"])
                col = col * 0.35 + tc * 0.65
            for t in Tr:
                T.append(V[list(t)]); C.append(col); I.append(pid)
        return np.array(T), C, I

    hz, hx = Dr / 2, Wr / 2
    views = [  # name, eye, target, fov, size, hide
        ("view1_door", (-0.05, 1.55, -hz + 0.25), (-0.05, 1.0, hz), 92, (600, 800), ()),
        ("view2_mirror", (0.0, 1.55, hz - 0.25), (0.0, 1.0, -hz), 92, (600, 800), ()),
        ("view3_right_wall", (-hx + 0.25, 1.55, 0.0), (hx, 1.05, 0.0), 92, (600, 800), ()),
        ("view4_left_wall", (hx - 0.25, 1.55, 0.0), (-hx, 1.05, 0.0), 92, (600, 800), ()),
        ("view5_ceiling", (-0.3, 1.45, -0.1), (0.35, Hr, 0.15), 95, (600, 800), ()),
        ("view6_overview", (2.4, 3.6, -2.6), (0, 0.9, 0), 42, (900, 800), ("ceiling", "ceiling_light_01", "ceiling_light_02", "ceiling_vent", "ceiling_speaker", "wall_R_01", "wall_R_02", "wall_R_03", "kick_R", "cop_R", "handrail_R", "handrail_bracket_R_01", "handrail_bracket_R_02", "wall_B_01", "wall_B_02", "kick_B", "mirror", "mirror_frame", "corner_trim_02", "corner_trim_01")),
        ("view7_overview_back", (-2.4, 3.6, 2.8), (0, 0.9, 0), 42, (900, 800), ("ceiling", "ceiling_light_01", "ceiling_light_02", "ceiling_vent", "ceiling_speaker", "wall_L_01", "wall_L_02", "wall_L_03", "kick_L", "cop_L", "handrail_L", "handrail_bracket_L_01", "handrail_bracket_L_02", "wall_F_left", "wall_F_right", "wall_F_transom", "panel_column", "floor_indicator", "door_frame", "door_leaf_01", "door_leaf_02", "door_glass_01", "door_glass_02", "door_window_frame_01", "door_window_frame_02")),
    ]
    results = {}
    for tint in (True, False):
        for name, eye, tgt, fov, (w, h), hide in views:
            T, C, I = gather(tint, set(hide))
            img = Image.fromarray(render(T, C, I, eye, tgt, fov, w, h))
            results[(name, tint)] = img
            img.save(os.path.join(outdir, f"{name}{'_colored' if tint else ''}.png"))

    # legend sheet (色分け)
    def legend(d, x, y):
        items = [("実測(写真比率)", None), ("推定(JIS規格)", TINT["JIS規格"]), ("推定(目視)", TINT["目視推定"])]
        for k, (t, c) in enumerate(items):
            cc = (220, 214, 200) if c is None else tuple(int(v * 255) for v in c)
            d.rectangle([x, y + k * 26, x + 20, y + k * 26 + 20], fill=cc, outline=(60, 60, 60))
            d.text((x + 28, y + k * 26), t, fill=(20, 20, 20), font=small)

    names = [v[0] for v in views[:5]]
    sheet = Image.new("RGB", (5 * 300 + 60, 400 + 460 + 120), "white"); d = ImageDraw.Draw(sheet)
    d.text((20, 10), "推定パーツ色分け  (橙=目視推定 / 青=JIS規格による推定 / 素の色=写真から実測)", fill=(0, 0, 0), font=font)
    for i, n in enumerate(names):
        sheet.paste(results[(n, True)].resize((300, 400)), (20 + i * 304, 50))
    sheet.paste(results[("view6_overview", True)].resize((500, 444)), (20, 460))
    sheet.paste(results[("view7_overview_back", True)].resize((500, 444)), (540, 460))
    legend(d, 1080, 480)
    sheet.save(os.path.join(outdir, "preview_sheet_colored.png"))

    if photos:   # 写真との比較シート
        pairs = [("view1_door", "Image (3).jpg"), ("view2_mirror", "Image (5).jpg"),
                 ("view3_right_wall", "Image (1).jpg"), ("view4_left_wall", "Image (2).jpg"),
                 ("view5_ceiling", "Image (4).jpg")]
        cmp_ = Image.new("RGB", (5 * 304 + 20, 2 * 404 + 60), "white"); d = ImageDraw.Draw(cmp_)
        d.text((20, 10), "上: 写真 / 下: モデル(同じ方向から)", fill=(0, 0, 0), font=font)
        for i, (v, ph) in enumerate(pairs):
            pp = os.path.join(photos, ph)
            if os.path.exists(pp):
                from PIL import ImageOps
                im = ImageOps.exif_transpose(Image.open(pp)).convert("RGB").resize((300, 400))
                cmp_.paste(im, (20 + i * 304, 50))
            cmp_.paste(results[(v, False)].resize((300, 400)), (20 + i * 304, 454))
        cmp_.save(os.path.join(outdir, "compare_photo_vs_model.png"))


def load_font(ImageFont, size):
    for f in ("/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc", "/usr/share/fonts/truetype/noto/NotoSansCJK-Regular.ttc",
              "C:/Windows/Fonts/meiryo.ttc", "/System/Library/Fonts/ヒラギノ角ゴシック W3.ttc"):
        if os.path.exists(f):
            try: return ImageFont.truetype(f, size)
            except Exception: pass
    return ImageFont.load_default()

# ----------------------------------------------------------------------------- main


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("config"); ap.add_argument("--out", default=".")
    ap.add_argument("--no-preview", action="store_true")
    ap.add_argument("--photos", help="写真フォルダ(比較シート用、任意)")
    ap.add_argument("--only", nargs="*", help="指定パーツのOBJだけ再生成")
    a = ap.parse_args()
    cfg = json.load(open(a.config, encoding="utf-8"))
    parts = expand_parts(cfg)
    objdir = os.path.join(a.out, "obj"); os.makedirs(objdir, exist_ok=True)
    write_mtl(os.path.join(objdir, "materials.mtl"), cfg["materials"])
    world, combined, ntri = [], [], 0
    for p in parts:
        m = build_mesh(p)
        V, N, UV, T = np.array(m.v), np.array(m.n), m.uv, m.tri
        if not a.only or p["name"] in a.only:
            d = os.path.join(objdir, p["category"]); os.makedirs(d, exist_ok=True)
            write_obj(os.path.join(d, p["name"] + ".obj"), [(p["name"], p["material"], V, N, UV, T)], "../materials.mtl")
        R = unity_rotation(p["rotation"])
        Vw = V @ R.T + np.asarray(p["position"]); Nw = N @ R.T
        world.append((Vw, T)); combined.append((p["name"], p["material"], Vw, Nw, UV, T)); ntri += len(T)
    os.makedirs(os.path.join(objdir, "_combined"), exist_ok=True)
    write_obj(os.path.join(objdir, "_combined", "elevator_all.obj"), combined, "../materials.mtl")
    write_csv(os.path.join(a.out, "config", "parts.csv") if os.path.isdir(os.path.join(a.out, "config"))
              else os.path.join(a.out, "parts.csv"), parts)
    print(f"{len(parts)} parts / {ntri} triangles -> {objdir}")
    if not a.no_preview:
        make_previews(cfg, parts, world, os.path.join(a.out, "preview"), a.photos)
        print("previews ->", os.path.join(a.out, "preview"))


if __name__ == "__main__":
    main()
