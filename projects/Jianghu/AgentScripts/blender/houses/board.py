"""마을 방 — 기와를 얹은 널판에 방문이 붙어 있다."""
import kit

TALL = 2.3


def build(m):
    X, Y = kit.draft(119, TALL)
    z = 0.24
    boards = lambda r, h, w: kit.planks(r, h, w, 11, 2.8, False)
    for sign in (-1, 1):
        x = sign * 0.80
        m.box(x - 0.14, x + 0.14, 0, 0.20, z - 0.17, z + 0.17, 'wood', kit.beam)
        m.post(x, z, 0.20, 1.72, 0.085, False)
    m.box(-0.74, 0.74, 0.44, 1.62, z - 0.03, z + 0.05, 'wood', boards)
    m.cut(kit.piece('notices'), 0, 0.52, z - 0.05, 'paper|wood', 0.0, 0.98)
    m.box(-0.90, 0.90, 0.36, 0.46, z - 0.08, z + 0.08, 'wood', kit.beam)
    m.box(-0.96, 0.96, 1.52, 1.66, z - 0.10, z + 0.10, 'wood', kit.beam)
    y = m.roof(1.12, 0.70, -0.22, z, z, 1.80, 0.36, 0.18, 'teal', 0.27, 0.23, radius=0.085, hip=(0.065, 0.11), horn=0.42, fine=0.6)
    m.ridge(0.70, y, z, 'teal', size=0.42, fine=0.62)
