"""스승의 무덤 — 솔잎 덮인 봉분 앞에 아무것도 새기지 않은 돌 하나."""
import flora
import kit

TALL, SEED = 1.9, 71


def grow(g):
    flora.recolor('mat_turf', 'mat_drygrass', (128, 128, 66), 0.8)
    flora.recolor('tuft_grass', 'tuft_dry', (140, 136, 70), 0.6)
    g.drift((0, 0, 1.35), (3.0, 1.55, 2.2), budget=480, mat='mat_drygrass', rough=0.02, tint=1.0)
    rock = kit.cracked(2.9, 1)
    g.model.box(-0.52, 0.52, 0, 0.16, -0.06, 0.42, 'ash', rock)                    # 받침돌
    g.model.box(-0.31, 0.31, 0.16, 1.42, 0.08, 0.28, 'ash', kit.smoothstone(3.3))    # 아무것도 새기지 않은 비석
    g.model.box(-0.23, 0.23, 1.42, 1.50, 0.10, 0.26, 'ash', rock)
    g.tuft([(-1.4, 0.2), (-0.9, -0.05), (0.85, -0.08), (1.35, 0.2)], 'tuft_dry', 0.36)
    for x, y, z in ((-0.8, 0.95, 0.5), (0.75, 1.05, 0.55), (0.0, 1.5, 1.05), (-1.0, 0.5, 0.35), (1.05, 0.5, 0.35)):
        g.leaf((x, y, z), 'tuft_dry', 0.28, foot=True)
