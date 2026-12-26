# -*- coding: utf-8 -*-
# 지도에서 내가 선 자리의 깃발 → Assets/Resources/Map/pin.png (projects/Jianghu 에서 돌린다)
# 예전 물방울 핀은 요즘 길찾기 지도의 표식이라 바꿨다(2026-12-26). 얼굴 구멍과 깃대 끝의 자리는 MapScreen 의 PinHole 과 같아야 한다.
import random
from PIL import Image, ImageDraw, ImageFilter

K, W, H = 6, 144, 174
CX, CY, TIP = 57, 82, 167
random.seed(7)


def rough(points, step=5, sway=1.1):
    """붓으로 그은 듯 가장자리를 조금씩 흔든다."""
    out = []
    for (x0, y0), (x1, y1) in zip(points, points[1:] + points[:1]):
        n = max(1, int(max(abs(x1 - x0), abs(y1 - y0)) / step))
        for i in range(n):
            t = i / n
            out.append(((x0 + (x1 - x0) * t + random.uniform(-sway, sway)) * K, (y0 + (y1 - y0) * t + random.uniform(-sway, sway)) * K))
    return out


big = Image.new('RGBA', (W * K, H * K))
pen = ImageDraw.Draw(big)
ink, red, deep, gold = (22, 18, 18, 255), (178, 30, 30, 255), (128, 18, 22, 255), (222, 176, 84, 255)
pen.polygon(rough([(CX - 3, 6), (CX + 3, 6), (CX + 2.5, 158), (CX, TIP), (CX - 2.5, 158)], sway=0.4), ink)          # 깃대
pen.polygon([(CX * K, 0), ((CX + 7) * K, 11 * K), (CX * K, 20 * K), ((CX - 7) * K, 11 * K)], gold)                    # 창날 꼭지
cloth = [(CX - 40, 30), (CX + 40, 30), (CX + 38, 142), (CX + 14, 130), (CX, 146), (CX - 14, 130), (CX - 38, 142)]
pen.polygon(rough(cloth, sway=1.4), ink)
inner = [(CX - 35, 35), (CX + 35, 35), (CX + 33, 132), (CX + 13, 122), (CX, 137), (CX - 13, 122), (CX - 33, 132)]
pen.polygon(rough(inner, sway=0.8), red)
pen.polygon(rough([(CX + 24, 35), (CX + 35, 35), (CX + 33, 132), (CX + 23, 127)], sway=0.6), deep)                    # 접힌 그늘
pen.rounded_rectangle([(CX - 46) * K, 25 * K, (CX + 46) * K, 32 * K], 3 * K, ink)                                      # 가로대
for r, ink_of in ((34, ink), (31.5, gold), (28.5, (232, 218, 186, 255))):
    pen.ellipse([(CX - r) * K, (CY - r) * K, (CX + r) * K, (CY + r) * K], ink_of)
big.resize((W, H), Image.LANCZOS).filter(ImageFilter.UnsharpMask(1, 60)).save('Assets/Resources/Map/pin.png')
