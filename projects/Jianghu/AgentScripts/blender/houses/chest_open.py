"""뚜껑을 젖힌 빈 보물상자."""
from houses.chest import coffer
from houses.parts_rock import finish

TALL = 1.2
THRIFTY = False


def build(m):
    coffer(m, True)
    finish(m,TALL,48/58)
