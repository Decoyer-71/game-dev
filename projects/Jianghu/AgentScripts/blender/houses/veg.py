"""배추 심은 밭. 화면 안쪽으로 눕는다."""
import kit
import organic

TALL, FIT, RATIO, SEED = 2.2, False, 1, 271


def grow(g):
    for row in range(4):
        z = 0.3 + row * 0.53
        g.drift((0, -0.05, z), (3.5, 0.2, 0.44), budget=120, mat='mat_earth', rough=0.04, tint=0.82)
        for i in range(8):
            x = -1.52 + i * 0.435 + g.rng.uniform(-0.04, 0.04)
            for k, (dx, dz) in enumerate(((-0.07, 0.03), (0.08, 0.02), (0.0, -0.06))):
                g.leaf((x + dx, 0.06, z + dz), 'tuft_herb' if (row, i) in ((1, 6), (3, 2)) else 'leaf_bush', 0.32, (dx, 0.6, -0.5), shade=0 if k == 2 else 1, foot=True)
