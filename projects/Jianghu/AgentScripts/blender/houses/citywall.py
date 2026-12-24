"""낙양 성벽 — 여장을 두 줄로 두른 벽돌 성벽. 옆으로 이어 세우고, 성문과 높이가 같다."""
import kit

TALL = 5.6
HALF = 366 / 269 * TALL * 0.98 / 2
WALK, LOW, TOP, DEEP = 3.72, 4.14, 4.72, 1.68          # 성벽 위 길 · 여장의 낮은 곳과 높은 곳 · 두께


def rampart(m, x0, x1, count, z=0.0, arch=None):
    """여장을 count 개 세운 성벽 한 토막. arch 는 (가운데, 반너비, 무지개가 시작하는 높이, 오르는 높이)."""
    face = kit.bricks(15, 38, 2.5)
    if arch:
        m.arch_wall(x0, x1, 0, WALK, z, *arch, 'brick', face, 12)
    else:
        m.wall(x0, x1, 0.44, WALK, z, None, 'brick', face)
        m.box(x0, x1, 0, 0.46, z - 0.07, z, 'brick', kit.bricks(22, 44, 3.4), 'bdlr')
    m.quad([(x0, WALK, z), (x0, WALK, DEEP), (x1, WALK, DEEP), (x1, WALK, z)], (0, 1, 0), 'brick', kit.bricks(16, 34, 4.0))
    for sign, x in ((-1, x0), (1, x1)):                  # 줄의 끝을 막는 마구리
        m.quad([(x, 0, z), (x, WALK, z), (x, WALK, DEEP), (x, 0, DEEP)], (sign, 0, 0), 'brick', face)
    step = (x1 - x0) / count
    for near, far in ((z - 0.05, z + 0.32), (DEEP - 0.34, DEEP)):
        m.box(x0, x1, WALK - 0.10 if near < 1 else WALK, LOW - 0.12, near, far, 'brick', kit.bricks(12, 30, 2.4), 'bdlr')
        m.box(x0, x1, LOW - 0.12, LOW, near - 0.03, far, 'brick', kit.bricks(8, 44, 4.0), 'bdlr')
        for k in range(count):
            x = x0 + step * (k + 0.5)
            half = step * 0.26
            m.box(x - half, x + half, LOW, TOP - 0.18, near - 0.02, far, 'brick', kit.smoothstone(2.2))
            m.box(x - half - 0.03, x + half + 0.03, TOP - 0.20, TOP, near - 0.05, far + 0.03, 'brick', kit.smoothstone(3.8))
            if near < 1 and not arch:                    # 여장 밑의 물받이 돌
                m.box(x - half * 0.8, x + half * 0.8, WALK - 0.24, WALK - 0.10, z - 0.12, z, 'brick', kit.smoothstone(3.2))
                m.box(x - 0.14, x + 0.14, WALK - 0.44, WALK - 0.22, z - 0.18, z, 'brick', kit.smoothstone(2.8))


def build(m):
    rampart(m, -HALF, HALF, 4)
