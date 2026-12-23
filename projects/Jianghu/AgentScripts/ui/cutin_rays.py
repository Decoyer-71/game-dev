"""절초 컷 — 배경의 기운 줄기(rays.png)를 그리고, GPT 가 그린 그림을 도트 칸으로 줄인다.

  python cutin_rays.py rays <결과.png>
  python cutin_rays.py dots <원본.png> <결과.png>      얼굴(<모습>_gather · open · raise · eyes · shout)과 세계(rift · wall · sky · rocks · smoke)
"""
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "dots"))
import pack_dots

def rays(target, wide=960, high=540):
    """옆으로 흐르는 먹빛 바탕의 빛줄기. 가로로 이어 붙는다. 희게 그려 두고 게임이 사람의 빛깔로 물들인다.

    줄기는 양 끝이 바늘처럼 뾰족하다. 끝이 잘린 막대로 그렸더니 네모난 판이 날아다니는 것으로 보였다(2026-12-24 사용자).
    같은 까닭으로 바탕의 밝기도 단을 나누지 않는다.
    """
    rng = np.random.default_rng(7)
    rows = np.arange(high)
    ground = 0.035 + 0.17 * np.exp(-((rows - high * 0.52) / (high * 0.30)) ** 2)
    a = np.repeat(ground[:, None], wide, 1)
    for _ in range(230):
        middle, length = rng.uniform(0, high), int(rng.integers(160, 860))
        start, half = int(rng.integers(0, wide)), float(rng.choice([0.5, 0.6, 0.7, 0.9, 1.3, 1.9]))
        light = rng.uniform(0.16, 0.95) * (0.4 + 0.6 * np.exp(-((middle - high * 0.52) / (high * 0.34)) ** 2))
        along = np.linspace(0, 1, length)
        head = rng.uniform(0.55, 0.8)                                       # 가장 굵은 곳은 앞쪽에 치우친다
        taper = np.where(along < head, along / head, (1 - along) / (1 - head))
        spot = (start + np.arange(length)) % wide
        for row in range(max(0, int(middle - 3)), min(high, int(middle + 4))):
            cover = np.clip(half * taper + 0.5 - abs(row - middle), 0, 1)   # 가늘어지는 끝은 옅어지며 사라진다
            a[row, spot] = np.maximum(a[row, spot], ground[row] + light * cover * taper ** 0.7)
    g = (np.clip(a, 0.03, 1) * 255).astype(np.uint8)
    Image.fromarray(np.dstack([g, g, g, np.full_like(g, 255)]), "RGBA").save(target)


def dots(source, target, colors=64, shrink=4):
    """원본의 도트 한 칸(4px 안팎)을 한 점으로 줄인다. 투명한 곳은 그대로 뚫린다."""
    a = pack_dots.load(source)
    Image.fromarray(pack_dots.regrid(a, 1 / shrink, colors).astype(np.uint8), "RGBA").save(target)


if __name__ == "__main__":
    rays(sys.argv[2]) if sys.argv[1] == "rays" else dots(sys.argv[2], sys.argv[3])
