# -*- coding: utf-8 -*-
"""OBB 版共面扫描：只比较朝向一致的两个 Cube，看它们是否落在同一层
（在共法线轴上的区间几乎相同）且在切平面内真的互相重叠 -> z-fighting。
斜置物体用自身朝向做投影，不会像 AABB 那样虚假放大。
"""
import re, itertools, collections

SCENE = "Assets/_Project/Scenes/Main.unity"
CUBE = "10202"
EPS = 0.006
MIN_A = 0.15   # 切平面内两方向重叠都要超过 15 cm

text = open(SCENE, encoding="utf-8").read()
docs = re.split(r"^--- !u!(\d+) &(\d+)[^\n]*$", text, flags=re.M)
K = {}
for i in range(1, len(docs), 3):
    K.setdefault(docs[i], {})[docs[i + 1]] = docs[i + 2]


def vec(body, key, n=3):
    m = re.search(key + r": \{([^}]*)\}", body)
    if not m:
        return [0.0] * n
    v = dict(re.findall(r"(\w+): ([-\d.eE+]+)", m.group(1)))
    return [float(v.get(k, 0)) for k in ("x", "y", "z", "w")[:n]]


trs = {}
for tid, b in K.get("4", {}).items():
    go = re.search(r"m_GameObject: \{fileID: (\d+)\}", b)
    fa = re.search(r"m_Father: \{fileID: (\d+)\}", b)
    trs[tid] = dict(go=go.group(1) if go else "0", fa=fa.group(1) if fa else "0",
                    p=vec(b, "m_LocalPosition"), r=vec(b, "m_LocalRotation", 4),
                    s=vec(b, "m_LocalScale"))
names = {g: (re.search(r"^  m_Name: (.*)$", b, re.M).group(1).strip() if re.search(r"^  m_Name: (.*)$", b, re.M) else "?")
         for g, b in K.get("1", {}).items()}
mesh_of, mat_of = {}, {}
for fid, b in K.get("33", {}).items():
    go = re.search(r"m_GameObject: \{fileID: (\d+)\}", b)
    me = re.search(r"m_Mesh: \{fileID: (\d+)", b)
    if go and me:
        mesh_of[go.group(1)] = me.group(1)
for rid, b in K.get("23", {}).items():
    go = re.search(r"m_GameObject: \{fileID: (\d+)\}", b)
    if go:
        seg = b.split("m_Materials:")[1] if "m_Materials:" in b else ""
        g = re.search(r"guid: (\w+)", seg)
        mat_of[go.group(1)] = g.group(1) if g else "-"


def qmul(a, b):
    ax, ay, az, aw = a
    bx, by, bz, bw = b
    return [aw * bx + ax * bw + ay * bz - az * by,
            aw * by - ax * bz + ay * bw + az * bx,
            aw * bz + ax * by - ay * bx + az * bw,
            aw * bw - ax * bx - ay * by - az * bz]


def basis(q):
    x, y, z, w = q
    return [[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
            [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
            [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]


cache = {}


def world(tid):
    if tid in cache:
        return cache[tid]
    t = trs[tid]
    B = basis(t["r"])
    R = [[B[r][c] * t["s"][c] for c in range(3)] for r in range(3)]
    pos = list(t["p"])
    if t["fa"] in trs and t["fa"] != "0":
        pp, PR = world(t["fa"])
        R = [[sum(PR[r][k] * R[k][c] for k in range(3)) for c in range(3)] for r in range(3)]
        pos = [sum(PR[r][k] * t["p"][k] for k in range(3)) + pp[r] for r in range(3)]
    cache[tid] = (pos, R)
    return cache[tid]


items = []
for tid, t in trs.items():
    if mesh_of.get(t["go"]) != CUBE:
        continue
    pos, R = world(tid)
    # 提取朝向（列向量归一化）与半边长
    norms = [sum(R[r][c] ** 2 for r in range(3)) ** 0.5 for c in range(3)]
    ax = [[R[r][c] / norms[c] for r in range(3)] for c in range(3)]
    items.append(dict(id=tid, name=names.get(t["go"], "?"), c=pos, ax=ax,
                      h=[norms[c] * 0.5 for c in range(3)], mat=mat_of.get(t["go"], "-")))

print("Cube:", len(items))

hits = []
for A, B in itertools.combinations(items, 2):
    if max(abs(A["c"][k] - B["c"][k]) for k in range(3)) > 25:
        continue
    # 朝向一致？三根轴都要平行
    same = all(abs(sum(A["ax"][i][k] * B["ax"][j][k] for k in range(3))) > 0.999
               for i in range(3) for j in range(3) if i == j) and \
           abs(sum(A["ax"][0][k] * B["ax"][0][k] for k in range(3))) > 0.999 and \
           abs(sum(A["ax"][1][k] * B["ax"][1][k] for k in range(3))) > 0.999
    if not same:
        continue
    d = [B["c"][k] - A["c"][k] for k in range(3)]
    for n in range(3):
        u, v = [k for k in range(3) if k != n]
        # B 在 A 的三根轴上的投影半径
        dB = [abs(sum(d[k] * A["ax"][i][k] for k in range(3))) for i in range(3)]
        # 同层判定：沿法线方向，两面之间的距离 ~ 0，且厚度相当
        if abs(dB[n]) > EPS:
            continue
        if abs(A["h"][n] - B["h"][n]) > EPS:
            continue
        ov = []
        ok = True
        for i in (u, v):
            o = A["h"][i] + B["h"][i] - dB[i]
            if o <= MIN_A:
                ok = False
                break
            ov.append(o)
        if ok:
            hits.append((n, ov[0] * ov[1], A, B))

hits.sort(key=lambda h: -h[1])
print("同层重叠:", len(hits))


def chain(tid):
    out, cur, g = [], tid, 0
    while cur in trs and g < 12:
        out.append(names.get(trs[cur]["go"], "?"))
        cur = trs[cur]["fa"]
        g += 1
    return " / ".join(reversed(out[-3:]))


for n, area, A, B in hits:
    pd = abs(sum((B["c"][k] - A["c"][k]) * A["ax"][n][k] for k in range(3)))
    print(f"{area:6.2f} m2  plane={pd*1000:5.1f}mm  {A['name'][:26]:26s} | {B['name'][:26]:26s}")
    print(f"          {chain(A['id'])}")
    if chain(A["id"]) != chain(B["id"]):
        print(f"          {chain(B['id'])}")

# ---------- 第二部分：同平面上留缝（看得到背景/黑线的那种） ----------
print("\n=== 同平面留缝（0.3 mm ~ 60 mm）===")
gaps = []
for A, B in itertools.combinations(items, 2):
    if max(abs(A["c"][k] - B["c"][k]) for k in range(3)) > 25:
        continue
    ok = all(abs(sum(A["ax"][i][k] * B["ax"][i][k] for k in range(3))) > 0.999 for i in range(3))
    if not ok:
        continue
    d = [B["c"][k] - A["c"][k] for k in range(3)]
    dB = [abs(sum(d[k] * A["ax"][i][k] for k in range(3))) for i in range(3)]
    for n in range(3):
        u, v = [k for k in range(3) if k != n]
        if abs(A["h"][n] - B["h"][n]) > EPS:
            continue
        g = dB[n] - (A["h"][n] + B["h"][n])
        if not (0.0003 < g < 0.06):
            continue
        ov = [A["h"][i] + B["h"][i] - dB[i] for i in (u, v)]
        if min(ov) > 0.10:
            gaps.append((g, ov[0] * ov[1], A, B))
gaps.sort(key=lambda x: -x[1])
print("总数:", len(gaps))
for g, area, A, B in gaps[:14]:
    print(f"缝{g*1000:5.1f}mm 面{area:5.2f}m2  {A['name'][:24]:24s}|{B['name'][:24]:24s} @ {chain(A['id'])}")

# ---------- 第三部分：允许轴互换的朝向判定（90° 旋转也算同向） ----------
print("\n=== 轴可互换的同层重叠 ===")
hits2 = []
for A, B in itertools.combinations(items, 2):
    if max(abs(A["c"][k] - B["c"][k]) for k in range(3)) > 20:
        continue
    # 找一个排列，使 B 的第 p[i] 轴与 A 的第 i 轴平行
    perm = None
    for p in itertools.permutations(range(3)):
        if all(abs(sum(A["ax"][i][k] * B["ax"][p[i]][k] for k in range(3))) > 0.999 for i in range(3)):
            perm = p
            break
    if perm is None:
        continue
    d = [B["c"][k] - A["c"][k] for k in range(3)]
    dB = [abs(sum(d[k] * A["ax"][i][k] for k in range(3))) for i in range(3)]
    for n in range(3):
        u, v = [k for k in range(3) if k != n]
        if abs(dB[n]) > EPS or abs(A["h"][n] - B["h"][perm[n]]) > EPS:
            continue
        ov = [A["h"][i] + B["h"][perm[i]] - dB[i] for i in (u, v)]
        if min(ov) > 0.06:
            hits2.append((ov[0] * ov[1], A, B, perm))
hits2.sort(key=lambda x: -x[0])
print("总数:", len(hits2))
for area, A, B, p in hits2[:12]:
    print(f"面{area:5.2f}m2  {A['name'][:26]:26s}|{B['name'][:26]:26s} @ {chain(A['id'])[-28:]}")
