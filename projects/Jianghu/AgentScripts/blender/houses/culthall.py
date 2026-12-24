"""천마신교 본전 — 검은 돌 기단과 벽, 그을린 기와에 핏빛 마루. 대웅보전의 뼈대를 쓴다."""
import numpy as np

import kit
from houses.mainhall import hall

TALL = 10.0
CULT = dict(roof='soot', trim='door', tip='gold', wall=('onyx', kit.bricks(18, 40, 2.6)), post='door', collar='gold', timber='door', bracket=('door', 'gold'), stone='onyx', knobs='gold', motif=kit.cloud(13, 34), stairs=(220, 475),
            columns=(75, 175, 269, 427, 520, 620), door='fire|night|gold', leaf=kit.grille(6, 'maze', 0.30, kit.cloud(9, 24), 3, 2), window='fire|night', beam=('door|gold', kit.cloud(9, 46)), wide=694,
            eaves=(6.72, 5.10, 6.15, 3.42), gable=0.62, floor=1.30)


def build(m):
    y, middle, wall = hall(m, 9.6, CULT)
    for sign in (-1, 1):                                    # 마루 끝에서 뻗은 뿔
        for k, (dx, dy, r) in enumerate(((0.0, 0.0, 0.17), (0.34, 0.30, 0.13), (0.54, 0.72, 0.09), (0.56, 1.10, 0.05))):
            if k:
                m.log(last, (sign * (3.3 + dx), y + dy, middle), r, 'gold', kit.pole)
            last = (sign * (3.3 + dx), y + dy, middle)
    m.lathe(0, middle, [(y - 0.05, .30), (y + 0.16, .36), (y + 0.24, .20), (y + 0.42, .34), (y + 0.66, .30), (y + 0.80, .10), (y + 1.10, .004)], 'gold', kit.lacquer, 10)
    m.cut(kit.piece('sign_cult'), 0, 4.72, 0.26, 'night|gold', 0.12, 1.0, lean=-0.1)
    for sign in (-1, 1):                                    # 기둥 사이에 늘어진 붉은 깃발
        def flag(u, v, s=sign):
            return s * 2.55 + (u - 0.5) * 0.62, 3.92 - (1 - v) * 1.9 * (1 - 0.12 * abs(u - 0.5) * 2), 1.32 - 0.05 * np.sin(u * 6)
        m.drape(flag, 6, 5, 0.62, 1.9, 'red|gold', kit.folds(2, 2.8, 0.8, (0.12, 1)))
