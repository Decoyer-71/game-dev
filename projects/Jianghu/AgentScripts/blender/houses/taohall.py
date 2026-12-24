"""화산파 본전 — 흰 돌 기단, 잿빛 푸른 기와에 옥빛 마루. 매화 현판이 걸렸다."""
import kit
from houses.mainhall import hall

TALL = 9.4
HUASHAN = dict(roof='slate', trim='teal', tip='gold', wall=('white', kit.coat(3.9)), post='door', collar='gold', timber='door', bracket=('door', 'gold'), stone='white', knobs='white', motif=kit.cloud(13, 34), stairs=(160, 512),
               columns=(79, 166, 252, 420, 504, 592), door='dark|door|gold', leaf=kit.grille(6, 'cross', 0.28, kit.fret(1)[:, :8], 2, 2), window='dark|door', beam=('door|gold', kit.cloud(7, 50)), wide=671,
               eaves=(6.60, 5.20, 5.62, 3.38), gable=0.55, floor=1.30)


def build(m):
    y, middle, _ = hall(m, TALL, HUASHAN)
    m.cut(kit.coarse(kit.piece('tao_crest')), 0, y + 0.12, middle - 0.16, 'gold|dark', 0.16, 0.92)
    for sign in (-1, 1):
        m.cut(kit.coarse(kit.piece('tao_curl')), sign * 3.46, y - 0.10, middle - 0.18, 'gold|dark', 0.32, 1.0, flip=sign > 0)
    m.cut(kit.piece('tao_sign'), 0, 4.26, 0.62, 'slate|gold|white|dark', 0.12, 1.0, lean=-0.12)
