"""눈 덮인 전나무. 층층이 처진 가지마다 눈이 앉았다."""
TALL, SEED = 5.4, 21


def grow(g):
    g.limb([(0, 0, 0.9, 0.20), (0.04, 2.2, 0.9, 0.14), (0, 5.1, 0.9, 0.04)], 'mat_barkdark', flare=0.5, budget=160)
    rows = 9
    for i in range(rows):
        k = i / (rows - 1)
        g.tier((0.02, 0.85 + 4.15 * k, 0.9), 1.45 * (1 - k) ** 0.85 + 0.26, 'leaf_sprucesnow', 1.15 * (1 - k) + 0.42, count=11 - int(k * 5), droop=0.30 * (1 - k) + 0.1)
    g.leaf((0.0, 5.12, 0.88), 'leaf_pinesnow', 0.5)
    g.drift((0, 0, 0.75), (1.9, 0.22, 1.2), budget=130)
