"""상단의 천막 — 벽돌빛 줄무늬."""
from houses.parts_tent import RUG, pavilion

TALL = 3.0
THRIFTY = False


def build(m):
    pavilion(m, 'sand|brickred', RUG)


import kit                                                     # noqa: E402
kit.RAMPS['brickred'] = [(74, 26, 20), (112, 42, 30), (150, 62, 42), (178, 84, 58), (204, 116, 84), (228, 158, 122)]
