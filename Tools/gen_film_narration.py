#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""生成英文旁白 TTS（edge-tts），逐句对齐《博物馆介绍片_大纲》§5 的时间窗。

用法：
    python Tools/gen_film_narration.py            # 生成全部句子并出报告
    python Tools/gen_film_narration.py --only n002,n003
输出：
    Tools/film_audio/narration/<id>.mp3
    Tools/film_audio/narration_cues.json  （每句：起止、时长、窗、是否溢出）
    Tools/film_audio/narration_report.txt
"""
import asyncio, json, os, subprocess, sys, io

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "film_audio", "narration")
VOICE = "en-GB-RyanNeural"
RATE = "-2%"          # 比默认稍慢，博物馆解说语速
_BIN = (r"C:/Users/Jayson/AppData/Local/Microsoft/WinGet/Packages/"
        r"yt-dlp.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe/"
        r"ffmpeg-N-127043-g5a54fcf75e-win64-gpl/bin/")
FIND_PROBE = _BIN + "ffprobe.exe"
FFMPEG = _BIN + "ffmpeg.exe"

# (id, 镜号, 字幕原文（= 屏上字幕）, 起始秒, 所在镜结束秒)
LINES = [
    ("n002",  "0-2", "In Fujian, they say it's eight mountains, one river, and one field.", 9.85, 15.0),
    ("n003",  "0-3", "You walk it in one line — from the hills down to the sea.", 15.5, 21.0),
    ("n004a", "0-4", "Come up to the map and a card opens by itself.", 21.4, 28.0),
    ("n004b", "0-4", "Chinese, English, or both.", 25.1, 28.0),

    ("n011",  "1-1", "Let's start in the mountains.", 29.2, 33.0),
    ("n012a", "1-2", "This is a tulou: three or four floors, dozens of rooms, one courtyard.", 33.4, 41.0),
    ("n012b", "1-2", "A whole clan lived in it.", 38.9, 41.0),
    ("n013a", "1-3", "Rammed earth, pounded solid in timber formwork.", 41.5, 49.0),
    ("n013b", "1-3", "One layer a day; the next only once it was dry.", 45.2, 49.0),
    ("n014a", "1-4", "Pick it up and turn it over.", 50.2, 58.0),
    ("n014b", "1-4", "You can hold it as long as you like.", 53.6, 58.0),
    ("n015a", "1-5", "Tea leaves, peanuts, sesame and mint, ground against the bowl with that pestle.", 58.8, 68.0),
    ("n015b", "1-5", "Add hot water, and you have lei cha.", 63.6, 68.0),
    ("n016",  "1-6", "It's served before anyone talks business.", 68.6, 72.0),

    ("n021",  "2-1", "Those paintings on the way in are already telling the story.", 72.5, 77.0),
    ("n022a", "2-2", "A tea leaf isn't tea yet.", 78.0, 84.0),
    ("n022b", "2-2", "It has to go through fire first.", 80.7, 84.0),
    ("n023a", "2-3", "Turn the roaster and the coals brighten.", 84.6, 91.0),
    ("n023b", "2-3", "The leaves get turned every few minutes.", 87.75, 91.0),
    ("n024a", "2-4", "This is a Jian tea bowl.", 91.8, 103.0),
    ("n024b", "2-4", "Those streaks in the glaze are hare's fur.", 94.4, 103.0),
    ("n024c", "2-4", "They form in the kiln, and nobody can order them.", 97.9, 103.0),
    ("n025a", "2-5", "Most of it is fire and water.", 103.6, 110.0),
    ("n025b", "2-5", "The rest is a very steady hand.", 106.6, 110.0),

    ("n032a", "3-2", "In Minnan, you didn't buy a house.", 115.2, 121.0),
    ("n032b", "3-2", "You built it — a good one took a lifetime.", 118.4, 121.0),
    ("n033",  "3-3", "Smoke-cured red brick. Two dark streaks from pine ash, and no two the same red.", 121.6, 128.0),
    ("n034a", "3-4", "Lift the ridge. It splits at both ends like a swallow's tail.", 128.6, 139.0),
    ("n034b", "3-4", "Old custom kept it for officials; Quanzhou put one on every house.", 134.0, 139.0),
    ("n035",  "3-5", "The higher the tail, the louder the claim.", 139.4, 144.0),

    ("n041",  "4-1", "This is the other half of Fujian — the part that lives on the water.", 144.5, 150.0),
    ("n042",  "4-2", "It's a Fujian sea-going junk: a sharp bottom, sealed holds, and the bow turned to the sea.", 150.7, 159.0),
    ("n043a", "4-3", "The holds are sealed off from each other.", 159.6, 168.0),
    ("n043b", "4-3", "Stove in one or two, and the rest stay dry.", 163.2, 168.0),
    ("n044a", "4-4", "Before a boat leaves, people pray to Mazu.", 168.7, 175.0),
    ("n044b", "4-4", "Many carry a small image aboard.", 172.45, 175.0),
    ("n045a", "4-5", "Turn that wheel and the tide goes out.", 175.6, 188.0),
    ("n045b", "4-5", "Turn it back, and the water comes up again.", 179.2, 188.0),
    ("n045c", "4-5", "Watch the line on the wall.", 183.4, 188.0),
    ("n046",  "4-6", "The mountains gave a home. The sea gave a road.", 188.1, 192.0),

    ("n052",  "5-2", "When the land runs short, go to sea. However far she sails, this door is home.", 196.9, 204.0),

    ("n061",  "6-1", "Whatever you liked, you can take it home with you.", 210.7, 215.0),
    ("n062",  "6-2", "Pick one up, and drop it in the basket.", 215.8, 227.0),
    ("n063",  "6-3", "Three pieces, ¥398 — paid.", 227.8, 238.0),

    ("n071",  "7-1", "Now let's walk back the way we came.", 238.6, 244.0),
    ("n072",  "7-2", "Tired? The teleport point here takes you back to the entrance.", 244.7, 250.0),
    ("n073a", "7-3", "One switch runs every light in the building.", 250.6, 259.0),
    ("n073b", "7-3", "And there's a night mode, if you want to see it after dark.", 254.2, 259.0),
    ("n074",  "7-4", "Everything you picked up is still sitting in your phone.", 259.7, 267.0),
    ("n075",  "7-5", "Come and walk it yourself.", 267.8, 274.0),
]

# TTS 朗读用文本（数字与符号拼写，字幕保留原写法）
SPEAK = {
    "n063": "Three pieces, three hundred and ninety-eight yuan, and it's paid.",
}


def trim_silence(path):
    """切掉 TTS 前后各约 0.5-1.1 s 的静音，只留人声，便于按时间窗排布。"""
    tmp = path + ".tmp.mp3"
    subprocess.run([FFMPEG, "-y", "-v", "error", "-i", path, "-af",
                    "silenceremove=start_periods=1:start_threshold=-45dB:start_silence=0.02,"
                    "areverse,silenceremove=start_periods=1:start_threshold=-45dB:start_silence=0.02,areverse",
                    "-c:a", "libmp3lame", "-q:a", "2", tmp], check=True)
    os.replace(tmp, path)


def probe(mp3):
    p = subprocess.run([FIND_PROBE, "-v", "error", "-show_entries", "format=duration",
                        "-of", "csv=p=0", mp3], capture_output=True, text=True)
    return round(float(p.stdout.strip()), 3)


async def synth(text, path):
    import edge_tts
    for attempt in range(3):
        try:
            c = edge_tts.Communicate(text, VOICE, rate=RATE)
            await c.save(path)
            if os.path.exists(path) and os.path.getsize(path) > 2000:
                return
        except Exception as e:
            if attempt == 2:
                raise
            await asyncio.sleep(2)


async def main():
    only = None
    if "--only" in sys.argv:
        only = set(sys.argv[sys.argv.index("--only") + 1].split(","))
    os.makedirs(OUT, exist_ok=True)
    rows = []
    for lid, shot, sub, start, limit in LINES:
        if only and lid not in only:
            continue
        txt = SPEAK.get(lid, sub)
        mp3 = os.path.join(OUT, lid + ".mp3")
        await synth(txt, mp3)
        trim_silence(mp3)
        dur = probe(mp3)
        end = round(start + dur, 2)
        rows.append({"id": lid, "shot": shot, "subtitle": sub, "speak": txt,
                     "start": start, "dur": dur, "end": end, "limit": limit,
                     "overflow": round(max(0.0, end - limit), 2),
                     "gap_next": None})
        print("%s  %5s  %.2f-%.2f  (窗止 %.1f)  %s" % (lid, shot, start, end, limit,
              ("溢出 %.2fs" % (end - limit)) if end > limit else "ok"))
    # 合并已有结果
    jpath = os.path.join(OUT, "..", "narration_cues.json")
    if only and os.path.exists(jpath):
        old = {r["id"]: r for r in json.load(io.open(jpath, encoding="utf-8"))}
        for r in rows:
            old[r["id"]] = r
        rows = [old[k] for k in sorted(old, key=lambda k: old[k]["start"])]
    else:
        rows.sort(key=lambda r: r["start"])
    for i, r in enumerate(rows[:-1]):
        r["gap_next"] = round(rows[i + 1]["start"] - r["end"], 2)
    json.dump(rows, io.open(jpath, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    bad = [r for r in rows if r["overflow"] > 0.05]
    rep = ["%s %s %6.2f-%6.2f dur=%5.2f overflow=%5.2f %s" % (r["id"], r["shot"], r["start"], r["end"], r["dur"], r["overflow"], r["subtitle"]) for r in rows]
    rep.append("")
    rep.append("total speech %.1fs in 280s; lines over window: %d" % (sum(r["dur"] for r in rows), len(bad)))
    io.open(os.path.join(OUT, "..", "narration_report.txt"), "w", encoding="utf-8", newline="\n").write("\n".join(rep) + "\n")
    print("\n" + rep[-1])


if __name__ == "__main__":
    asyncio.run(main())
