"""짐을 진 채 무릎을 꿇고 쉬는 낙타."""
from houses.parts_camel import couched

TALL = 1.7
THRIFTY = False


def build(m):
    couched(m, 'camel', True)
