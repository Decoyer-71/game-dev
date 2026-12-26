"""짐을 부리고 목을 낮춘 채 조는 낙타."""
from houses.parts_camel import couched

TALL = 1.45
THRIFTY = False


def build(m):
    couched(m, 'camel_dark', False, True)
