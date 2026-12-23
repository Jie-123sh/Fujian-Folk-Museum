#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""把《博物馆介绍片》的字全部做成后期 ASS：字幕（严格贴旁白）、厅名牌、片名/片尾字卡。

字幕文字与起止取自 Tools/film_audio/narration_cues.json（= §5.3，= 旁白实际起落），
厅名牌与字卡从 DemoFilm.FilmV2.cs 里解析（TagNow / CardRoutine 与其前的 At(t)）。

用法：python Tools/gen_film_ass.py [--style a|b]
输出：Tools/film_audio/film_en.ass
"""
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
PROJ = os.path.dirname(HERE)
SRC = os.path.join(PROJ, "Assets", "_Project", "Scripts", "Demo", "DemoFilm.FilmV2.cs")
CUES = os.path.join(HERE, "film_audio", "narration_cues.json")
OUT = os.path.join(HERE, "film_audio", "film_en.ass")

# 段名 → 全片起点（§5.3 段起点）
SEG_START = {
    "Seg01EntranceV2": 4.0,
    "Seg02MountainV2": 28.0,
    "Seg03TeaV2": 72.0,
    "Seg04CourtV2": 110.0,
    "Seg05SeaV2": 144.0,
    "Seg06FinaleV2": 192.0,
    "Seg07ShopV2": 210.0,
    "Seg08ClosingV2": 238.0,
}


def ass_time(t):
    t = max(0.0, t)
    h = int(t // 3600)
    m = int(t % 3600 // 60)
    s = t % 60
    return "%d:%02d:%05.2f" % (h, m, s)


def parse_code():
    src = open(SRC, encoding="utf-8").read()
    lines = src.splitlines()
    segs = {}
    cur = None
    t = 0.0
    i = 0
    while i < len(lines):
        ln = lines[i]
        m = re.search(r"IEnumerator (Seg\d\w*V2)\(\)", ln)
        if m:
            cur = m.group(1)
            segs.setdefault(cur, [])
            t = 0.0
        ma = re.search(r"At\(([\d.]+)f?\)", ln)
        if ma:
            t = float(ma.group(1))
        # 多行调用：拼到右括号够数为止
        def grab(name):
            nonlocal i
            buf = ""
            depth = 0
            j = i
            while j < len(lines):
                buf += lines[j] + "\n"
                depth += lines[j].count("(") - lines[j].count(")")
                if depth <= 0 and name in buf:
                    break
                j += 1
            i = j
            return buf

        if cur and "TagNow(" in ln:
            buf = grab("TagNow(")
            mm = re.search(r'TagNow\("([^"]*)",\s*([\d.]+)f?\)', buf)
            if mm:
                segs[cur].append(("tag", t, mm.group(1), float(mm.group(2))))
        elif cur and "CardRoutine(" in ln:
            buf = grab("CardRoutine(")
            mm = re.search(r'CardRoutine\("([^"]*)",\s*"([^"]*)",\s*([\d.]+)f?\)', buf)
            if mm:
                segs[cur].append(("card", t, (mm.group(1), mm.group(2)), float(mm.group(3))))
        i += 1
    return segs


STYLE = sys.argv[sys.argv.index("--style") + 1] if "--style" in sys.argv else "a"

HEAD = """[Script Info]
Title: Shanhai Bamin - Museum Walkthrough (EN)
ScriptType: v4.00+
WrapStyle: 0
ScaledBorderAndShadow: yes
YCbCr Matrix: TV.709
PlayResX: 1920
PlayResY: 1080

[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Sub,Segoe UI,46,&H00F4F1E9,&H00FFFFFF,&H7A0E0B08,&H64000000,1,0,0,0,100,100,0.5,0,1,1.4,2.0,2,180,180,74,1
Style: Tag,Microsoft YaHei,27,&H00FBF7EC,&H00FFFFFF,&H00000000,&H50000000,1,0,0,0,100,100,2.4,0,3,9,0,1,104,150,196,1
Style: CardTitle,Microsoft YaHei,82,&H00F7F2E6,&H00FFFFFF,&H50100D0B,&H50000000,1,0,0,0,100,100,3.0,0,1,1.4,2.2,5,120,120,0,1
Style: CardSub,Microsoft YaHei,34,&H00CFC7B4,&H00FFFFFF,&H50100D0B,&H50000000,0,0,0,0,100,100,2.6,0,1,1.0,1.4,5,120,120,0,1

[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
"""


def esc(t):
    return t.replace("\n", " ")


def cut_map():
    """剧本时间 → 实际成片时间（每段实际帧数多出 1-2 帧，累计到片尾约 0.4 s）。"""
    p = os.path.join(HERE, "film_audio", "cut_points.json")
    if not os.path.exists(p):
        return lambda t: t
    cp = json.load(open(p, encoding="utf-8"))
    P, A = cp["planned"], cp["actual"]

    def f(t):
        for k in range(len(P) - 1):
            if P[k] <= t < P[k + 1]:
                return A[k] + (t - P[k]) * (A[k + 1] - A[k]) / (P[k + 1] - P[k])
        return t + (A[-1] - P[-1])

    return f


def main():
    cmap = cut_map()
    cues = json.load(open(CUES, encoding="utf-8"))
    segs = parse_code()
    ev = []

    # 字幕：起 = 旁白起，止 = 旁白止 + 0.15（人声一停立刻收）
    for c in cues:
        s = cmap(c["start"])
        e = cmap(c["end"] + 0.15)
        ev.append((s, e, "Sub",
                   "{\\fad(110,170)}" + esc(c["subtitle"])))

    for seg, items in segs.items():
        base = SEG_START.get(seg, 0.0)
        for kind, t, txt, hold in items:
            s = cmap(base + t)
            e = cmap(base + t + hold)
            if kind == "tag":
                ev.append((s, e, "Tag", "{\\fad(220,260)}" + esc(txt)))
            else:
                title, sub = txt
                ev.append((s, e, "CardTitle", "{\\fad(420,420)}" + esc(title)))
                ev.append((s + 0.05, e, "CardSub", "{\\fad(420,420)}" + esc(sub)))

    ev.sort(key=lambda x: x[0])
    body = []
    for s, e, st, tx in ev:
        body.append("Dialogue: 0,%s,%s,%s,,0,0,0,,%s" % (ass_time(s), ass_time(e), st, tx))
    open(OUT, "w", encoding="utf-8").write(HEAD + "\n".join(body) + "\n")

    print("事件 %d 条 → %s" % (len(body), OUT))
    for s, e, st, tx in ev:
        print("  %6.2f-%6.2f  %-9s %s" % (s, e, st, re.sub(r"\{[^}]*\}", "", tx)[:70]))


if __name__ == "__main__":
    main()
