"""나무와 바위 무리를 짓는 손버릇. organic.Grown 하나를 받아 거기에 심는다."""
import math

import numpy as np

import organic


def pale(name, new, keep=0.25, lift=1.08):
    """잎 그림의 빛깔을 빼서 흰 꽃을 만든다."""
    for key in [k for k in organic.ART if k.startswith(name + '/')]:
        art = organic.ART[key].astype(np.float32).copy()
        grey = art[..., :3].max(2, keepdims=True)
        art[..., :3] = np.clip((art[..., :3] * keep + grey * (1 - keep) * np.array((1.0, 0.97, 0.88))) * lift, 0, 255)
        organic.ART[new + key[len(name):]] = art.astype('uint8')


def recolor(name, new, tone, mix=0.7):
    """그림 한 장이나 한 벌의 빛깔을 tone 쪽으로 옮긴다. 밝고 어두운 결은 남는다."""
    for key in [k for k in organic.ART if k == name or k.startswith(name + '/')]:
        art = organic.ART[key].astype(np.float32).copy()
        light = art[..., :3].mean(2, keepdims=True) / 128
        art[..., :3] = np.clip(art[..., :3] * (1 - mix) + light * np.array(tone, np.float32) * mix, 0, 255)
        organic.ART[new + key[len(name):]] = art.astype('uint8')


def trunk(g, path, thick, thin, mat='mat_bark', flare=0.6, budget=340, sides=8, snow=0.0, tint=1.0, knots=0.12, blunt=False):
    """path 는 (x, y, z). 굵기가 thick 에서 thin 으로 준다. 줄기의 k(0~1) 자리를 돌려주는 함수를 낸다."""
    path = np.array(path, float)
    k = np.linspace(0, 1, len(path))
    g.limb([(x, y, z, thick + (thin - thick) * s ** 0.8) for (x, y, z), s in zip(path, k)], mat, sides=sides, budget=budget, flare=flare, snow=snow, tint=tint, knots=knots, blunt=blunt)
    return lambda s: np.array([np.interp(s, k, path[:, i]) for i in range(3)])


def bough(g, a, b, thick, mat='mat_bark', sag=0.0, budget=70, tint=1.0, snow=0.0):
    a, b = np.array(a, float), np.array(b, float)
    mid = (a + b) / 2 + (0, sag, 0)
    g.limb([(*a, thick), (*mid, thick * 0.75), (*b, thick * 0.4)], mat, sides=5, budget=budget, tint=tint, snow=snow)


def pads(g, at, spots, name, tall, mat='mat_bark', thick=0.09, fill=6.5, flat=0.34, tint=1.0, snow=0.0):
    """소나무의 납작한 잎 구름. spots 는 (줄기의 어디 0~1, x, y, z, 너비)."""
    for s, x, y, z, w in spots:
        if s is not None:
            bough(g, at(s), (x, y - w * flat * 0.25, z), thick, mat, sag=-0.08, tint=tint, snow=snow)
        g.crown((x, y, z), (w, w * flat, w * 0.62), name, max(5, int(fill * w)), tall, spread=0.32, low=-0.30)


def broad(g, at, spots, name, tall, mat='mat_barkoak', thick=0.15, fill=9, spread=0.5):
    """둥근 잎 덩이가 뭉친 넓은잎나무. spots 는 (줄기의 어디, x, y, z, 너비, 높이)."""
    for s, x, y, z, w, h in spots:
        if s is not None:
            bough(g, at(s), (x, y, z), thick, mat, sag=-0.1)
        g.crown((x, y, z), (w, h, w * 0.8), name, max(6, int(fill * w)), tall, spread=spread)


def twigs(g, a, way, length, thick, depth, mat='mat_barkdark', bend=0.55, budget=52, tint=1.0, forks=3):
    """마른 가지. 갈라질 때마다 짧고 가늘어진다. way 는 화면 안의 각도(위가 0)."""
    a = np.array(a, float)
    turn = way + g.rng.uniform(-0.25, 0.25)
    out = np.array((math.sin(turn), math.cos(turn) * 0.9 + 0.12, g.rng.uniform(-0.4, 0.4)))
    mid = a + out * length * 0.5 + (g.rng.uniform(-0.12, 0.12) * length, 0.05 * length, 0)
    b = a + out * length
    g.limb([(*a, thick), (*mid, thick * 0.74), (*b, thick * 0.38)], mat, sides=4, budget=budget, tint=tint)
    if depth <= 0:
        return
    for i in range(forks):
        s = 0.45 + 0.5 * i / max(forks - 1, 1)
        root = a + (b - a) * s
        twigs(g, root, turn + bend * (1 if i % 2 else -1) * g.rng.uniform(0.7, 1.3), length * g.rng.uniform(0.5, 0.7), thick * (1 - s * 0.55) * 0.62, depth - 1, mat, bend, max(24, budget - 14), tint, forks)


def heap(g, spots, mat, **look):
    """바위 여러 덩이. spots 는 (x, z, 너비, 높이, 깊이, 씨앗)."""
    for x, z, w, h, d, seed in spots:
        g.rock((x, 0, z), (w, h, d), mat, seed=seed, **look)


def spires(g, spots, mat, power=0.75, **look):
    """솟은 봉우리. spots 는 (x, z, 너비, 높이, 깊이, 기울기, 씨앗). 위로 갈수록 좁고, power 가 크면 치마가 넓게 퍼진다."""
    for x, z, w, h, d, lean, seed in spots:
        rng = np.random.default_rng(seed)
        p, t = organic.ball(4)
        for _ in range(16):
            way = organic.unit(rng.normal(size=3) * (1, 0.30, 1))
            deep = rng.uniform(0.60, 0.84)
            p = p - np.maximum(p @ way - deep, 0)[:, None] * way * 0.95
        p /= np.abs(p).max(0)
        up = (p[:, 1] + 1) / 2
        slim = (1 - up) ** power * 0.93 + 0.07
        q = np.stack([p[:, 0] * w / 2 * slim + lean * up, up * h, p[:, 2] * d / 2 * slim], 1)
        where = q + (x, 0, z)
        n = organic.normals_of(q, t)
        rib = np.abs(np.modf(np.sin(np.floor(np.arctan2(p[:, 2], p[:, 0]) * 3.2 + g.noise(where, 1.4) * 2) * 12.9898) * 43758.5)[0]) - 0.5
        q += n * ((g.noise(where, 0.8) - 0.5) * 0.35 + (g.noise(where, 0.28) - 0.5) * 0.14 + rib * 0.16)[:, None] * min(w, 2.4) * 0.5
        q[:, 1] = np.maximum(q[:, 1], 0)
        g.solid(q + (x, 0, z), t, mat=mat, **look)
