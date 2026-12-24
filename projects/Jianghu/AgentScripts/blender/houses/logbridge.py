"""통나무를 엮은 다리. 화면 안쪽으로 놓인다."""
import kit

TALL, SEED = 5.0, 261
FIT = False
RATIO = 1


def grow(g):
    m = g.model
    for i in range(18):
        z = 0.15 + i * 0.285
        m.log((-0.78 + 0.03 * (i % 3), 0.13, z), (0.78 - 0.03 * ((i + 1) % 3), 0.13, z), 0.135, 'log' if i % 4 else 'wood', sides=8)
    for x in (-0.62, 0.62):
        m.box(x - 0.045, x + 0.045, 0.24, 0.31, 0.0, 5.1, 'straw', kit.strand(3))
