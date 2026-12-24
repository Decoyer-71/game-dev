"""회상의 비석. 먹빛 속에 푸른 잎맥이 남았다."""
from houses.stele import monument

TALL = 1.9


def build(m):
    monument(m, 'echostele', TALL, 'stele_sand|onyx|teal|old')
