#!/usr/bin/env python3
"""Rows of a HandsReview sheet under each other, before and after: python3 Tools/hands/beside.py out.jpg <deed> <first> <step> <count> <run> [run ...]   (needs Pillow: uv run --no-project --with pillow python ...; Arms sheets, 8 a row, 480 x 270)"""
import sys
from PIL import Image
out, deed, first, step, count = sys.argv[1], sys.argv[2], *map(int, sys.argv[3:6])
W, H = 480, 270; runs = sys.argv[6:]
page = Image.new("RGB", (W * count, H * len(runs)))
for r, run in enumerate(runs):
    sheet = Image.open(f"Logs/hands/{run}/arms-{deed}.jpg")
    for k in range(count):
        i = first + k * step; page.paste(sheet.crop((i % 8 * W, i // 8 * H, i % 8 * W + W, i // 8 * H + H)), (k * W, r * H))
page.save(out, quality=90)
