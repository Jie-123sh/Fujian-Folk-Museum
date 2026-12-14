#!/usr/bin/env python
# -*- coding: utf-8 -*-
"""把一段录好的帧序列拼成联系表，供逐段验收。

用法： python tools/film_sheet.py 07_shop [08_closing ...]

16 格等间隔取帧，格上标时间码。看片时先看这张，觉得哪一格格不对劲再回去看原帧。
"""
import glob
import os
import sys

from PIL import Image, ImageDraw

COLS, ROWS = 4, 4
CELL_W, CELL_H = 480, 270


def sheet(seg, root='Builds/film'):
    files = sorted(glob.glob(os.path.join(root, seg, 'f*.png')))
    if not files:
        print('没有帧：' + seg)
        return None

    n = COLS * ROWS
    picks = [files[min(len(files) - 1, int(i * (len(files) - 1) / (n - 1)))] for i in range(n)]

    out = Image.new('RGB', (COLS * CELL_W, ROWS * CELL_H), (18, 18, 20))
    draw = ImageDraw.Draw(out)
    for i, f in enumerate(picks):
        im = Image.open(f).convert('RGB').resize((CELL_W, CELL_H))
        x = (i % COLS) * CELL_W
        y = (i // COLS) * CELL_H
        out.paste(im, (x, y))
        idx = int(os.path.basename(f)[1:5])
        draw.text((x + 6, y + 4), '%d  %.1fs' % (idx, idx / 30.0), fill=(255, 235, 120))

    path = os.path.join(root, seg, '_sheet.jpg')
    out.save(path, quality=88)
    print('%s  %d 帧 = %.1f 秒 → %s' % (seg, len(files), len(files) / 30.0, path))
    return path


if __name__ == '__main__':
    segs = sys.argv[1:] or ['01_entrance']
    for s in segs:
        sheet(s)
