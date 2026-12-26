"""길에서 치운 눈을 길가에 퍼 올린 둑."""

TALL, SEED = .7, 7
RATIO, FIT = 3.6, False


def grow(g):
    for i, (x, w, h, d) in enumerate(((-.92, 1.0, .46, .72), (-.25, 1.05, .62, .82), (.48, 1.0, .52, .78), (1.02, .7, .36, .6))):
        g.rock((x, 0, .5), (w, h, d), 'mat_snow', cuts=9, rough=.05, budget=210, seed=81 + i, sink=.45)
    for i, (x, z, w) in enumerate(((-1.25, .22, .34), (-.6, .06, .30), (.1, .08, .38), (.78, .10, .28), (1.34, .30, .26))):
        g.rock((x, 0, z), (w, w * .5, w * .8), 'mat_snow', cuts=8, rough=.03, budget=70, seed=91 + i, sink=.4)
