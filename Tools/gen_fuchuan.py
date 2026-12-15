# -*- coding: utf-8 -*-
"""
Z4_16 福船（1:2 复原）· 程序化建模脚本
=====================================

按《生成任务》A4 组 Z4_16 的判据生成主角大件：
  尖底（V 形横剖）· 水密隔舱横板 6 道可见 · 船头朝海 · 桅杆与硬帆 · 平衡舵 · 艉楼
  总长 3.10 m（1:2 龙骨长）· 单件 ≤ 5k 三角面 · 水密（闭合流形）· 单位米 · Z 轴向上 · 原点在底面中心

运行（Blender 5.x，无头）：
  blender -b --python Tools/gen_fuchuan.py

产物：
  Assets/_Project/Art/Models/Sculta/Z4_16_Fuchuan.obj (+ .mtl)
  docs/a4/Fuchuan_34.png / _side.png / _bow.png / _top.png / _hold.png

坐标约定与 Z2_0x 一致：X 横向（右舷 +X），Y 船长（船头 -Y，Unity 里转 -90° 后朝 +Z），
Z 向上；底面 z=0，原点在龙骨底中心。材质名沿用 M_Art* 调色板，导入后由
HallArtifacts.TryBuildScultaModel 映射回工程材质（需补 M_ArtHull / M_ArtMast / M_ArtSail 三条映射）。
"""

import math
import os

import bpy
import bmesh
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.dirname(HERE)
OBJ_DIR = os.path.join(PROJ, "Assets", "_Project", "Art", "Models", "Sculta")
OBJ_PATH = os.path.join(OBJ_DIR, "Z4_16_Fuchuan.obj")
DOC_DIR = os.path.join(PROJ, "docs", "a4")

# ---------------------------------------------------------------- 主尺度（米）
Y_STERN = 1.55
Y_BOW = -1.55
LOA = Y_STERN - Y_BOW          # 3.10
HULL_T = 0.022

B_TABLE = [(0.00, 0.320), (0.08, 0.395), (0.18, 0.450), (0.30, 0.492), (0.42, 0.518),
           (0.55, 0.528), (0.68, 0.505), (0.80, 0.442), (0.90, 0.330), (1.00, 0.070)]
SH_TABLE = [(0.00, 0.900), (0.10, 0.880), (0.25, 0.862), (0.40, 0.852), (0.55, 0.846),
            (0.70, 0.856), (0.80, 0.884), (0.90, 0.945), (1.00, 1.070)]
K_TABLE = [(0.00, 0.132), (0.10, 0.082), (0.20, 0.050), (0.35, 0.028), (0.50, 0.018),
           (0.65, 0.026), (0.80, 0.072), (0.90, 0.145), (1.00, 0.330)]

# 站位：首尾加密，中段疏一点，省面数
T_STATIONS = [0.0, 0.05, 0.10, 0.16, 0.24, 0.33, 0.42, 0.50, 0.58, 0.66,
              0.74, 0.81, 0.87, 0.92, 0.96, 1.0]
VS = [1.00, 0.94, 0.86, 0.76, 0.66, 0.56, 0.46, 0.36, 0.26, 0.16, 0.07, 0.00]
VS_PTS = VS + list(reversed(VS[:-1]))

CUT_Y = (-0.55, 1.00)      # 左舷观察窗（y 区间）：开在舷顶列板与舷墙之间
CUT_V = (0.42, 0.86)       # 观察窗上下沿（v：0 龙骨 1 舷顶）
HOLE_T = (0.20, 0.64)      # 甲板开口
BULKHEAD_Y = (-0.42, -0.12, 0.18, 0.48, 0.78, 1.08)

# 调色板：与 Assets/Editor/HallArtifacts.Far.cs 里的 M_Art* 一一对应（sRGB 十六进制）
PALETTE_HEX = {
    "M_ArtHull": "6B4A2F",
    "M_ArtWood": "5B3B24",
    "M_ArtMast": "8A6A42",
    "M_ArtSail": "D8CCB2",
    "M_ArtIron": "3A3A3C",
    "M_ArtGlaze": "1F1B19",
}


def hex_to_linear(h):
    vals = []
    for i in (0, 2, 4):
        c = int(h[i:i + 2], 16) / 255.0
        vals.append(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4)
    return tuple(vals)


PALETTE = {k: hex_to_linear(v) for k, v in PALETTE_HEX.items()}


def lerp_table(table, t):
    if t <= table[0][0]:
        return table[0][1]
    if t >= table[-1][0]:
        return table[-1][1]
    for (t0, v0), (t1, v1) in zip(table, table[1:]):
        if t0 <= t <= t1:
            k = (t - t0) / (t1 - t0) if t1 > t0 else 0.0
            return v0 + (v1 - v0) * k
    return table[-1][1]


def t_of_y(y):
    return (Y_STERN - y) / (Y_STERN - Y_BOW)


def y_of(t):
    return Y_STERN + (Y_BOW - Y_STERN) * t


def half_beam(t):
    return lerp_table(B_TABLE, t)


def sheer_z(t):
    return lerp_table(SH_TABLE, t)


def keel_z(t):
    return lerp_table(K_TABLE, t)


def f_width(v):
    if v <= 0.0:
        return 0.055
    return 0.055 + 0.945 * (v ** 1.7)


def section_pts(t):
    b, sh, kz = half_beam(t), sheer_z(t), keel_z(t)
    pts = [(b * f_width(v), kz + (sh - kz) * v) for v in VS]
    pts += [(-b * f_width(v), kz + (sh - kz) * v) for v in reversed(VS[:-1])]
    return pts


class Builder:
    def __init__(self):
        self.verts, self.faces = [], []      # faces: (idx, mat, 是否薄壳)

    def add_vert(self, x, y, z):
        self.verts.append((x, y, z))
        return len(self.verts) - 1

    def add_face(self, idx, mat, shell=False):
        self.faces.append((tuple(idx), mat, shell))

    def add_box(self, center, size, mat, rot_x_deg=0.0, rot_z_deg=0.0):
        cx, cy, cz = center
        sx, sy, sz = size
        ax, az = math.radians(rot_x_deg), math.radians(rot_z_deg)
        ring = []
        for dx, dy, dz in ((-1, -1, -1), (1, -1, -1), (1, 1, -1), (-1, 1, -1),
                           (-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)):
            x, y, z = dx * sx / 2, dy * sy / 2, dz * sz / 2
            y, z = y * math.cos(ax) - z * math.sin(ax), y * math.sin(ax) + z * math.cos(ax)
            x, y = x * math.cos(az) - y * math.sin(az), x * math.sin(az) + y * math.cos(az)
            ring.append(self.add_vert(cx + x, cy + y, cz + z))
        for q in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
                  (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
            self.add_face([ring[i] for i in q], mat)

    def add_tube(self, p0, p1, r0, r1, seg, mat, cap=True):
        p0, p1 = Vector(p0), Vector(p1)
        axis = p1 - p0
        if axis.length < 1e-6:
            return
        axis.normalize()
        ref = Vector((0, 0, 1)) if abs(axis.z) < 0.9 else Vector((1, 0, 0))
        u = axis.cross(ref).normalized()
        w = axis.cross(u).normalized()
        a0, a1 = [], []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            d = u * math.cos(a) + w * math.sin(a)
            a0.append(self.add_vert(*(p0 + d * r0)))
            a1.append(self.add_vert(*(p1 + d * r1)))
        for i in range(seg):
            j = (i + 1) % seg
            self.add_face([a0[i], a0[j], a1[j], a1[i]], mat)
        if not cap:
            return
        c0, c1 = self.add_vert(*p0), self.add_vert(*p1)
        for i in range(seg):
            j = (i + 1) % seg
            self.add_face([c0, a0[j], a0[i]], mat)
            self.add_face([c1, a1[i], a1[j]], mat)

    def add_fan(self, ring, mat, shell=False):
        for k in range(1, len(ring) - 1):
            self.add_face([ring[0], ring[k], ring[k + 1]], mat, shell)

    # ---- 船壳 + 甲板 ----
    def add_hull(self):
        grid, deck = [], []
        for t in T_STATIONS:
            y = y_of(t)
            b, sh = half_beam(t), sheer_z(t)
            grid.append([self.add_vert(x, y, z) for x, z in section_pts(t)])
            drow = [grid[-1][0]]
            for fx in (0.55, 0.0, -0.55):
                drow.append(self.add_vert(b * fx, y, sh + 0.045 * (1 - fx * fx)))
            drow.append(grid[-1][-1])
            deck.append(drow)

        cut_a, cut_b = CUT_Y
        v_a, v_b = CUT_V
        hole_a, hole_b = HOLE_T
        port_start = len(VS)
        for i in range(len(T_STATIONS) - 1):
            t0, t1 = T_STATIONS[i], T_STATIONS[i + 1]
            y_mid = 0.5 * (y_of(t0) + y_of(t1))
            in_window = cut_a <= y_mid <= cut_b
            for j in range(len(VS_PTS) - 1):
                if in_window and j >= port_start:
                    lo, hi = VS_PTS[j], VS_PTS[j + 1]
                    if lo >= v_a - 1e-9 and hi <= v_b + 1e-9:
                        continue
                v_hi = max(VS_PTS[j], VS_PTS[j + 1])
                v_lo = min(VS_PTS[j], VS_PTS[j + 1])
                if v_hi < 0.22:
                    mat = "M_ArtWood"        # 船底：深色
                elif v_lo >= 0.80:
                    mat = "M_ArtMast"        # 舷顶列板：浅色，勾出舷弧
                else:
                    mat = "M_ArtHull"
                self.add_face([grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j]], mat, True)
            for j in range(4):
                if hole_a <= 0.5 * (t0 + t1) <= hole_b and j in (1, 2):
                    continue
                self.add_face([deck[i][j], deck[i][j + 1], deck[i + 1][j + 1], deck[i + 1][j]], "M_ArtWood", True)

        # 艉封板 / 艏截面：扇形三角化。不拼 26 边形——Unity 丢自交面，
        # 窄艏截面那种细长多边形会被判自交，留个洞。
        self.add_fan(grid[0], "M_ArtWood", True)
        self.add_fan(grid[-1], "M_ArtHull", True)

    def add_bulkhead(self, y):
        pts = section_pts(t_of_y(y))
        self.add_face([self.add_vert(x * 0.985, y, z) for x, z in pts], "M_ArtWood", True)


def build_boat():
    b = Builder()
    b.add_hull()

    # ---------- 水密隔舱横板 6 道 ----------
    for y in BULKHEAD_Y:
        b.add_bulkhead(y)

    # ---------- 内龙骨：跟着龙骨线分五段走，不出船底 ----------
    seg = [(-1.20, -0.60), (-0.60, 0.0), (0.0, 0.55), (0.55, 1.05), (1.05, 1.40)]
    for y0, y1 in seg:
        z0 = keel_z(t_of_y(y0)) + 0.055
        z1 = keel_z(t_of_y(y1)) + 0.055
        angle = math.degrees(math.atan2(z1 - z0, y1 - y0))
        b.add_box((0.0, 0.5 * (y0 + y1), 0.5 * (z0 + z1)),
                  (0.048, math.hypot(y1 - y0, z1 - z0) + 0.02, 0.05),
                  "M_ArtWood", angle)

    # ---------- 艏柱、艉柱 ----------
    b.add_tube((0.0, 1.50, 0.16), (0.0, 1.50, 0.72), 0.048, 0.036, 8, "M_ArtWood")
    b.add_tube((0.0, -1.50, 0.34), (0.0, -1.53, 1.06), 0.052, 0.034, 8, "M_ArtWood")

    # ---------- 桅、帆桁、硬帆 ----------
    mast_y = 0.30
    deck_z = sheer_z(t_of_y(mast_y)) + 0.02
    b.add_box((0.0, mast_y, deck_z + 0.028), (0.28, 0.24, 0.055), "M_ArtWood")
    b.add_tube((0.0, mast_y, 0.10), (0.0, mast_y - 0.05, 3.00), 0.048, 0.028, 10, "M_ArtMast")
    for z in (1.62, 2.34):
        b.add_tube((0.0, mast_y - 0.02, z), (0.0, mast_y - 0.02, z + 0.045), 0.051, 0.051, 8,
                   "M_ArtIron")
    b.add_tube((-0.62, mast_y - 0.03, 2.60), (0.62, mast_y - 0.03, 2.60), 0.026, 0.026, 8, "M_ArtMast")

    sail_top, sail_bot = 2.56, 1.34
    rows, cols = 7, [-1.0, -0.5, 0.0, 0.5, 1.0]
    front, back = [], []
    for r in range(rows + 1):
        fz = r / rows
        z = sail_top + (sail_bot - sail_top) * fz
        width = 0.60 * (1.0 - 0.13 * fz)
        fr, bk = [], []
        for c in cols:
            x = c * width
            belly = 0.072 * (1.0 - c * c) * math.sin(math.pi * min(1.0, 0.10 + 0.90 * fz))
            y = mast_y + 0.03 + belly
            fr.append(b.add_vert(x, y - 0.006, z))
            bk.append(b.add_vert(x, y + 0.006, z))
        front.append(fr)
        back.append(bk)
    for r in range(rows):
        for c in range(4):
            b.add_face([front[r][c], front[r][c + 1], front[r + 1][c + 1], front[r + 1][c]], "M_ArtSail")
            b.add_face([back[r][c + 1], back[r][c], back[r + 1][c], back[r + 1][c + 1]], "M_ArtSail")
    for r in range(rows):
        b.add_face([front[r][0], front[r + 1][0], back[r + 1][0], back[r][0]], "M_ArtSail")
        b.add_face([front[r][4], back[r][4], back[r + 1][4], front[r + 1][4]], "M_ArtSail")
    for c in range(4):
        b.add_face([front[0][c], back[0][c], back[0][c + 1], front[0][c + 1]], "M_ArtSail")
        b.add_face([front[-1][c + 1], back[-1][c + 1], back[-1][c], front[-1][c]], "M_ArtSail")

    for i in range(5):
        fz = 0.16 + i * 0.175
        z = sail_top + (sail_bot - sail_top) * fz
        width = 0.60 * (1.0 - 0.13 * fz) + 0.028
        belly = 0.072 * math.sin(math.pi * min(1.0, 0.10 + 0.90 * fz))
        b.add_box((0.0, mast_y + 0.03 + belly * 0.6, z), (2 * width, 0.038, 0.016), "M_ArtMast")

    # ---------- 索具 ----------
    b.add_tube((0.0, mast_y - 0.04, 2.905), (0.0, -1.36, 1.04), 0.008, 0.008, 5, "M_ArtIron")
    for s in (-1, 1):
        b.add_tube((0.0, mast_y - 0.048, 2.87), (s * 0.34, 0.60, sheer_z(t_of_y(0.60))), 0.006, 0.006, 5,
                   "M_ArtIron")
        b.add_tube((0.0, mast_y - 0.046, 2.74), (s * 0.26, 1.26, sheer_z(t_of_y(1.26))), 0.006, 0.006, 5,
                   "M_ArtIron")
        b.add_tube((s * 0.54, mast_y + 0.05, 1.36), (s * 0.22, 1.02, sheer_z(t_of_y(1.02)) + 0.05), 0.005, 0.005, 4,
                   "M_ArtIron")

    # ---------- 甲板横梁（隔舱顶，隔着开口也读得出来） ----------
    for y in BULKHEAD_Y:
        t = t_of_y(y)
        b.add_box((0.0, y, sheer_z(t) - 0.02), (2 * half_beam(t) * 0.9, 0.055, 0.045), "M_ArtMast")

    # ---------- 艉楼 ----------
    sh_s = sheer_z(t_of_y(1.24))
    b.add_box((0.0, 1.24, sh_s + 0.11), (0.74, 0.44, 0.22), "M_ArtWood")
    b.add_box((0.0, 1.24, sh_s + 0.235), (0.84, 0.51, 0.026), "M_ArtMast")
    for i in range(3):
        b.add_box((-0.20 + i * 0.20, 1.022, sh_s + 0.13), (0.10, 0.02, 0.095), "M_ArtGlaze")
    for s in (-1, 1):
        for i in range(3):
            b.add_box((s * 0.35, 1.03 + i * 0.19, sh_s + 0.29), (0.03, 0.03, 0.095), "M_ArtWood")
        b.add_box((s * 0.35, 1.22, sh_s + 0.34), (0.034, 0.42, 0.026), "M_ArtWood")
    b.add_box((0.0, 1.44, sh_s + 0.34), (0.74, 0.034, 0.026), "M_ArtWood")

    # ---------- 右舷栏杆 ----------
    for i in range(7):
        y = -0.30 + i * 0.26
        t = t_of_y(y)
        b.add_box((half_beam(t) * 0.965, y, sheer_z(t) + 0.072), (0.03, 0.03, 0.144), "M_ArtWood")
    y0, y1 = -0.30, 1.08
    t0, t1 = t_of_y(y0), t_of_y(y1)
    b.add_tube((half_beam(t0) * 0.965, y0, sheer_z(t0) + 0.142),
               (half_beam(t1) * 0.965, y1, sheer_z(t1) + 0.142), 0.016, 0.016, 5, "M_ArtWood")

    # ---------- 平衡舵 ----------
    b.add_tube((0.0, 1.50, 0.14), (0.0, 1.545, 0.70), 0.040, 0.034, 6, "M_ArtWood")   # 艉柱延伸
    b.add_box((0.0, 1.585, 0.35), (0.055, 0.22, 0.64), "M_ArtWood", 5.0)
    for z in (0.16, 0.50):
        b.add_box((0.0, 1.575, z), (0.068, 0.105, 0.042), "M_ArtIron")
    b.add_box((0.0, 1.56, 0.68), (0.042, 0.19, 0.042), "M_ArtWood")

    # ---------- 艏台（方头甲板） ----------
    t_bow = t_of_y(-1.26)
    b.add_box((0.0, -1.26, sheer_z(t_bow) - 0.02), (2 * half_beam(t_bow) * 0.82, 0.34, 0.032), "M_ArtWood")

    # ---------- 船眼：贴船体表面的外法线，不在艏部戳出来 ----------
    y_eye = -1.02
    t_eye = t_of_y(y_eye)
    b_eye, sh_eye, k_eye = half_beam(t_eye), sheer_z(t_eye), keel_z(t_eye)
    z_eye = 0.80
    v_eye = (z_eye - k_eye) / (sh_eye - k_eye)
    x_eye = b_eye * f_width(v_eye)
    slope = (half_beam(t_eye - 0.012) - half_beam(t_eye + 0.012)) / 0.074  # db/dy
    norm = Vector((1.0, -slope, 0.0)).normalized()
    for s in (-1, 1):
        n = Vector((s * norm.x, norm.y, 0.0))
        p = Vector((s * x_eye, y_eye, z_eye)) - n * 0.030
        b.add_tube(p, p + n * 0.042, 0.090, 0.090, 10, "M_ArtSail")
        b.add_tube(p + n * 0.038, p + n * 0.050, 0.044, 0.044, 8, "M_ArtGlaze")

    # ---------- 锚：贴着右舷艏部外壳挂 ----------
    t_anc = t_of_y(-0.90)
    x_anc = half_beam(t_anc) * f_width(0.55) - 0.02
    b.add_box((x_anc, -0.90, 0.80), (0.03, 0.03, 0.34), "M_ArtIron")
    b.add_box((x_anc, -0.90, 0.95), (0.20, 0.03, 0.03), "M_ArtIron")
    b.add_box((x_anc, -0.90, 0.64), (0.15, 0.04, 0.04), "M_ArtIron", 20.0)

    # ---------- 缆桩 ----------
    for s in (-1, 1):
        t = t_of_y(-0.62)
        b.add_tube((s * 0.28, -0.62, sheer_z(t)), (s * 0.28, -0.62, sheer_z(t) + 0.10), 0.044, 0.038, 6, "M_ArtWood")

    return b


# ---------------------------------------------------------------- Blender 装配
def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_part(verts, faces, name, mat_names):
    remap, new_verts, new_faces = {}, [], []
    for idx, mat, _ in faces:
        for i in idx:
            if i not in remap:
                remap[i] = len(new_verts)
                new_verts.append(verts[i])
        new_faces.append((tuple(remap[i] for i in idx), mat))

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(new_verts, [], [f[0] for f in new_faces])
    mesh.validate(verbose=False)
    for m in mat_names:
        mesh.materials.append(bpy.data.materials[m])
    for poly, (_, m) in zip(mesh.polygons, new_faces):
        poly.material_index = mat_names.index(m)

    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def make_object(builder, name):
    mat_names = []
    for _, m, _ in builder.faces:
        if m not in mat_names:
            mat_names.append(m)
    for m in mat_names:
        mat = bpy.data.materials.get(m) or bpy.data.materials.new(m)
        color = PALETTE.get(m, (0.5, 0.5, 0.5))
        mat.diffuse_color = (*color, 1.0)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = (*color, 1.0)
            bsdf.inputs["Roughness"].default_value = 0.68

    shell = [f for f in builder.faces if f[2]]
    solid = [f for f in builder.faces if not f[2]]
    shell_obj = make_part(builder.verts, shell, name + "_shell", mat_names)
    solid_obj = make_part(builder.verts, solid, name + "_solid", mat_names)

    clean_and_solidify(shell_obj)

    bpy.ops.object.select_all(action="DESELECT")
    shell_obj.select_set(True)
    solid_obj.select_set(True)
    bpy.context.view_layer.objects.active = shell_obj
    bpy.ops.object.join()
    joined = bpy.context.object
    joined.name = name

    bm = bmesh.new()
    bm.from_mesh(joined.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(joined.data)
    bm.free()
    return joined


def clean_and_solidify(obj, thickness=HULL_T):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(obj.data)
    bm.free()

    mod = obj.modifiers.new("Shell", "SOLIDIFY")
    mod.thickness = thickness
    mod.offset = -1.0
    mod.use_rim = True
    mod.use_even_offset = False
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(obj.data)
    bm.free()


def stats(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    tris = sum(len(f.verts) - 2 for f in bm.faces)
    non_manifold = sum(1 for e in bm.edges if not e.is_manifold)
    bm.free()
    v = obj.data.vertices
    xs, ys, zs = [p.co.x for p in v], [p.co.y for p in v], [p.co.z for p in v]
    return {"verts": len(v), "faces": len(obj.data.polygons), "tris": tris,
            "non_manifold": non_manifold,
            "dims": (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)),
            "zmin": min(zs), "zmax": max(zs)}


def export_obj(obj):
    os.makedirs(OBJ_DIR, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.wm.obj_export(
        filepath=OBJ_PATH, export_selected_objects=True, forward_axis="Y", up_axis="Z",
        export_materials=True, export_normals=True, export_uv=False, apply_modifiers=True,
    )


def setup_render():
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 48
    sc.cycles.use_denoising = True
    sc.render.resolution_x = 1000
    sc.render.resolution_y = 720
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"

    world = bpy.data.worlds.new("W")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.80, 0.83, 0.88, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 0.55
    sc.world = world

    bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, -0.004))
    ground = bpy.context.object
    gm = bpy.data.materials.new("Ground")
    gm.use_nodes = True
    bsdf = gm.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (0.62, 0.62, 0.61, 1)
    bsdf.inputs["Roughness"].default_value = 0.9
    ground.data.materials.append(gm)

    for loc, rot, energy, size in (
        ((3.6, -3.8, 4.4), (math.radians(40), 0, math.radians(43)), 900, 4.5),
        ((-4.4, 1.2, 2.8), (math.radians(66), 0, math.radians(-70)), 260, 4.0),
        ((0.2, 4.4, 3.6), (math.radians(-48), 0, math.radians(180)), 320, 4.0),
    ):
        bpy.ops.object.light_add(type="AREA", location=loc, rotation=rot)
        light = bpy.context.object
        light.data.energy = energy
        light.data.size = size

    bpy.ops.object.camera_add()
    cam = bpy.context.object
    sc.camera = cam
    return cam


def look_at(cam, loc, target, lens=42):
    cam.data.lens = lens
    cam.location = loc
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()


def render_views(cam):
    os.makedirs(DOC_DIR, exist_ok=True)
    views = [
        ("34", (-3.70, -4.30, 2.55), (0.0, -0.05, 1.02), 45),
        ("side", (-6.40, 0.20, 1.65), (0.0, 0.0, 1.00), 48),
        ("bow", (0.30, -6.40, 1.80), (0.0, -0.10, 0.95), 48),
        ("top", (0.05, 0.30, 7.20), (0.0, 0.05, 0.60), 45),
        ("hold", (-2.30, 0.24, 1.30), (0.0, 0.24, 0.72), 62),
    ]
    out = []
    for tag, loc, tgt, lens in views:
        look_at(cam, loc, tgt, lens)
        path = os.path.join(DOC_DIR, f"Fuchuan_{tag}.png")
        bpy.context.scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        out.append(path)
    return out


def main():
    reset_scene()
    obj = make_object(build_boat(), "Z4_16_Fuchuan")

    # 落到底面：把最低点精确对齐 z=0（原点留在底面中心）
    zmin = min(v.co.z for v in obj.data.vertices)
    for v in obj.data.vertices:
        v.co.z -= zmin

    s = stats(obj)
    print("[fuchuan] verts=%d faces=%d tris=%d non_manifold=%d" %
          (s["verts"], s["faces"], s["tris"], s["non_manifold"]))
    print("[fuchuan] dims X=%.3f Y=%.3f Z=%.3f z=[%.3f, %.3f]" %
          (s["dims"][0], s["dims"][1], s["dims"][2], s["zmin"], s["zmax"]))

    export_obj(obj)
    print("[fuchuan] obj ->", OBJ_PATH)

    cam = setup_render()
    for p in render_views(cam):
        print("[fuchuan] png ->", p)


if __name__ == "__main__":
    main()