"""상단의 천막 — 쪽빛 줄무늬."""
from houses.parts_tent import pavilion

TALL = 3.0
THRIFTY = False


def build(m):
    pavilion(m, 'sand|indigo', 'jade|door|paper|gold')
