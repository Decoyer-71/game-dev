"""두 칸짜리 장작 울타리."""
import kit

TALL = 1.1


def build(m):
    # 지도에서 한 폭의 98%마다 되풀이된다. 양끝 장부만 맞닿게 한다.
    half = TALL * 136 / 53 * .49
    for y in (.27, .72):
        m.box(-half, half, y, y+.176, .236, .386, 'log', lambda r, h, w: kit.beam(r, h, w, 2.25), 'd')
    for x in (-1.18, 0, 1.18):
        top = 1.066 if x else 1.084
        m.box(x-.123, x+.123, 0, top, .034, .27, 'wood', kit.beam, 'dt')
        m.prism(x, .152, 4, .175, .127, top, top+.052, 'log', kit.rings, True, True)
        for y in (.35, .8):
            m.box(x-.029, x+.029, y-.029, y+.029, 0, .044, 'bronze', kit.flat(2))
            for s in (-1, 1):
                a = x+s*.142
                m.box(a-.02, a+.02, y-.106, y+.11, .204, .416, 'dark', kit.beam, 'd')
