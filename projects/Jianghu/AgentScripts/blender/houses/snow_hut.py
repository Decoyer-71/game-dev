"""산골의 작은 초가 — 짚지붕에 눈이 앉은 한 칸 집."""
from houses.parts_cabin import cabin

TALL, SEED = 4.2, 9
RATIO, FIT = 1.05, False


def grow(g):
    cabin(g, half=1.75, top=3.55, door=(.30, 1.12), pane=(-1.05, -.32), wood=5.0, bare=((.10, 0), (.38, 2)), chimney=-1.2, seed=5, cover='straw')
