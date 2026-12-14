#!/usr/bin/env bash
# 把 DemoFilm 录出的 PNG 序列合成 mp4。
#
# 用法（在工程根目录）：
#   tools/film_encode.sh                       # 双语字幕版：film/      → 03_Submission/Video_Segments/bilingual
#   tools/film_encode.sh --src en              # 全英文版：  film_en/   → 03_Submission/Video_Segments/english
#   tools/film_encode.sh --src none            # 无字幕版：  film_none/ → 03_Submission/Video_Segments/no_subtitles
#   tools/film_encode.sh --only 02_mountain               # 只出这一段（可跟 --src/--out）
#
# 三版来自同一份 exe 的两条启动参数：-lang:en|zh|both 与 -sub:bi|en|none。
# 帧目录由 -out:<tag> 分开，所以这里按 tag 选源目录，互不覆盖。
#
# 不混任何音轨：这批片子是无声的，交付要求里也没有配音。
#
# 编码参数：30fps 与录制时一致；yuv420p 是为了 QuickTime / PowerPoint 都能直接播；
# crf 20 对 UI 文字足够，再高会在细笔画上起块。

set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SUBMIT="${ROOT}/../../03_Submission"

SRC_TAG=""
OUT_NAME="03_Submission/Video_Segments/bilingual"
ONLY=()

while [ $# -gt 0 ]; do
  case "$1" in
    --src)  SRC_TAG="$2"; shift 2
            case "$SRC_TAG" in
              en)   OUT_NAME="03_Submission/Video_Segments/english" ;;
              none) OUT_NAME="03_Submission/Video_Segments/no_subtitles" ;;
              *)    OUT_NAME="03_Submission/Video_Segments/$SRC_TAG" ;;
            esac ;;
    --out)  OUT_NAME="$2"; shift 2 ;;
    --only) ONLY+=("$2"); shift 2 ;;
    *)      ONLY+=("$1"); shift ;;
  esac
done

SRC="${ROOT}/Builds/film${SRC_TAG:+_${SRC_TAG}}"
OUT="${SUBMIT}/${OUT_NAME}"

# ffmpeg 是原生 Windows 程序，喂 /f/... 这种 MSYS 路径会被当成 C:/f/...：
# 单段编码还能蒙对（它相对当前盘解析），但 concat 读清单里的绝对路径会直接找不到文件。
# 统一换成 F:/... 的混合路径（cygpath -m）。没有 cygpath 就退回原样。
if command -v cygpath >/dev/null 2>&1; then
  OUT_WIN="$(cygpath -m "${OUT}")"
else
  OUT_WIN="${OUT}"
fi

SEGS=(01_entrance 02_mountain 03_tea 04_court 05_sea 06_finale 07_shop 08_closing)
if [ ${#ONLY[@]} -gt 0 ]; then
  SEGS=("${ONLY[@]}")
fi

mkdir -p "$OUT"
LIST="$(mktemp)"
trap 'rm -f "$LIST"' EXIT

echo "源 ${SRC}"
echo "出 ${OUT}"

for seg in "${SEGS[@]}"; do
  dir="${SRC}/${seg}"
  if [ ! -d "$dir" ] || [ -z "$(ls -A "$dir" 2>/dev/null | grep -E '^f[0-9]+\.png$' || true)" ]; then
    echo "跳过 ${seg}：没有帧"
    continue
  fi

  count=$(ls "$dir" | grep -cE '^f[0-9]+\.png$')
  echo "合成 ${seg}：${count} 帧 = $(awk "BEGIN{printf \"%.1f\", ${count}/30}") 秒"

  ffmpeg -y -hide_banner -loglevel error \
    -framerate 30 -start_number 0 -i "${dir}/f%04d.png" \
    -c:v libx264 -preset slow -crf 20 -pix_fmt yuv420p \
    -movflags +faststart \
    "${OUT_WIN}/${seg}.mp4"

  echo "file '${OUT_WIN}/${seg}.mp4'" >> "$LIST"
done

if [ "$(wc -l < "$LIST")" -gt 1 ]; then
  echo "合成总片…"
  ffmpeg -y -hide_banner -loglevel error -f concat -safe 0 -i "$LIST" \
    -c copy "${OUT_WIN}/ShanhaiBamin_walkthrough_full.mp4"
fi

ls -lh "${OUT}"/*.mp4 2>/dev/null || true
