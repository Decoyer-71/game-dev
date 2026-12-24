"""소림사 대웅보전 — 돌 기단 위의 이중 지붕. 초록 기와, 붉은 벽, 연꽃."""
import numpy as np

import kit

TALL = 9.6
SHAOLIN = dict(roof='jade', trim='jade', tip='gold', wall=('red', kit.coat(2.8)), post='red', collar='gold', timber='red', bracket=('jade', 'gold'), stone='stone', knobs='stone', motif=kit.lotus(), stairs=(220, 475),
               columns=(75, 175, 269, 427, 520, 620), door='night|door|gold', leaf=kit.grille(6, 'maze', 0.30, kit.lotus(14, 24), 3, 2), window='night|door', beam=('jade|gold', kit.cloud(9, 46)), wide=694,
               eaves=(6.72, 5.10, 6.15, 3.42), gable=0.62, floor=1.30)


def hall(m, tall, s):
    """돌 기단에 난간과 큰 계단, 여섯 기둥, 이중 지붕. 화산 본전도 이 뼈대를 쓴다."""
    X, _ = kit.draft(s['wide'], tall)
    floor, wall, column, middle = s['floor'], 1.85, 1.52, 2.85
    back = 5.2
    half, rock = X(s['wide']) - 0.38, s['stone']
    a, b = X(s['stairs'][0]), X(s['stairs'][1])

    # 기단 — 계단은 기단 안으로 파고든다
    for x0, x1 in ((-half, a), (b, half)):
        m.box(x0, x1, 0.0, 0.34, 0.0, back, rock, kit.bricks(16, 52, 3.4), 'bd')
        m.box(x0 + 0.06, x1 - 0.06, 0.34, floor - 0.22, 0.06, back, rock, kit.bricks(13, 36, 2.6), 'bdt')
        m.box(x0, x1, floor - 0.22, floor, 0.0, back, rock, kit.bricks(24, 48, 3.5), 'bd')
    m.quad([(a, floor, 1.25), (a, floor, back), (b, floor, back), (b, floor, 1.25)], (0, 1, 0), rock, kit.bricks(24, 48, 3.5))
    m.stairs(a + 0.12, b - 0.12, 0.02, 1.28, floor, 8, rock, rock, kit.smoothstone(3.4))
    for x0, x1, inner in ((-half + 0.12, a - 0.05, 1), (b + 0.05, half - 0.12, -1)):
        m.balustrade(x0, x1, floor, 0.16, 4, 0.60, rock, s['motif'], knobs=s['knobs'])
    for sign in (-1, 1):
        m.balustrade(0.18, 3.0, floor, sign * (half - 0.105), 4, 0.60, rock, s['motif'], False, knobs=s['knobs'])
        x = (a, b)[sign > 0] + sign * 0.02                                              # 계단 옆의 난간
        for t in (0.04, 0.96):
            y, z = floor * t * 0.92, 1.28 * t
            m.box(x - 0.09, x + 0.09, y, y + 0.72, z - 0.09, z + 0.09, rock, kit.smoothstone(3.2))
            m.lathe(x, z, [(y + 0.72, 0.06), (y + 0.77, 0.10), (y + 0.86, 0.10), (y + 0.92, 0.05), (y + 0.97, 0.004)], s['knobs'], kit.flat(3.4), 7)
        for low, high, wide in ((0.10, 0.44, 0.04), (0.44, 0.56, 0.07)):
            p, q = (0.06 + low, 0.1), (floor * 0.90 + low, 1.2)
            m.quad([(x - wide, p[0], p[1]), (x - wide, p[0] + high - low, p[1]), (x - wide, q[0] + high - low, q[1]), (x - wide, q[0], q[1])], (-1, 0, 0), rock, kit.smoothstone(2.8))
            m.quad([(x + wide, p[0], p[1]), (x + wide, p[0] + high - low, p[1]), (x + wide, q[0] + high - low, q[1]), (x + wide, q[0], q[1])], (1, 0, 0), rock, kit.smoothstone(2.8))
            m.quad([(x - wide, p[0] + high - low, p[1]), (x - wide, q[0] + high - low, q[1]), (x + wide, q[0] + high - low, q[1]), (x + wide, p[0] + high - low, p[1])], (0, 1, -1), rock, kit.smoothstone(3.8))

    # 아래층 벽 — 가운데와 그 양옆은 문, 끝은 창
    posts, head = [X(p) for p in s['columns']], 5.35
    ramp, paint = s['wall']
    top = 3.62
    for k, (p, q) in enumerate(zip(posts, posts[1:])):
        c, reach = (p + q) / 2, (q - p) / 2 - 0.26
        m.wall(p, q, top, head, wall, None, ramp, paint)
        if k in (0, 4):
            hole = (c - min(reach, 0.72), c + min(reach, 0.72), floor + 0.92, top - 0.10)
            m.wall(p, q, floor, top, wall, hole, ramp, paint)
            m.window(*hole, wall, 2, 'door', 'gold' if rock == 'stone' else 'door', s['window'], kit.grille(6, 'maze', thick=2))
        else:
            for x0, x1 in ((p, c - reach), (c + reach, q)):
                m.wall(x0, x1, floor, top, wall, None, ramp, paint)
            m.door(c - reach + 0.06, c + reach - 0.06, floor + 0.02, top - 0.08, wall, (6 if rock == 'white' else 4) if k == 2 else 2, s['door'], s['leaf'], 'door')
        m.box(p, q, 3.98, 4.26, column - 0.09, column + 0.09, s['beam'][0], lambda r, h, w: band(r, h, w, s['beam'][1]))
        for sign, x in ((1, p), (-1, q)):
            m.brace(x + sign * 0.18, 3.98, column, sign, 0.42, 0.30, s['bracket'][1], 0.05, 5)
    for x in posts:
        m.pillar(x, column, floor, 4.30, 0.19, s['post'], s['collar'], rock, 0.24, 12)
        m.bracket(x, 4.28, column + 0.04, s['bracket'][0], s['bracket'][1], 1.75)
    for p, q in zip(posts, posts[1:]):
        m.bracket((p + q) / 2, 4.28, column + 0.04, s['bracket'][0], s['bracket'][1], 1.45)
    m.box(posts[0] - 0.4, posts[5] + 0.4, 5.02, 5.20, column - 0.25, column, s['timber'], kit.beam, 'b')
    m.flanks(posts[5], wall, back, floor, head, ramp, paint, posts=(wall, 3.4, back - 0.1), post=s['timber'], beams=(2.2, top), thick=0.12)

    e0, t0, e1, t1 = s['eaves']
    m.roof(e0, t0, 0.42, 1.62, middle, 5.16, 0.66, 0.46, s['roof'], 0.38, 0.46, trim=s['trim'], wood=s['timber'], tip=s['tip'], hip=(0.12, 0.20), horn=1.0)
    m.box(-t0, t0, 5.76, 5.94, 1.56, middle * 2 - 1.62, s['trim'], lambda r, h, w: kit.beam(r, h, w, 3.4), 'bd')

    # 위층
    wall2, y0, y1 = 1.92, 5.7, 7.35
    side = t0 - 0.42
    m.quad([(-side, y0, wall2), (-side, y1, wall2), (side, y1, wall2), (side, y0, wall2)], (0, 0, -1), ramp, paint)
    m.flanks(side, wall2, back - 0.3, y0, y1, ramp, paint, posts=(3.2,), post=s['timber'], beams=(6.0,))
    cells = [p * side / posts[5] for p in posts]
    for k, (p, q) in enumerate(zip(cells, cells[1:])):
        if k != 2 or rock == 'white':
            c, reach = (p + q) / 2, min((q - p) / 2 - 0.30, 0.95)
            m.window(c - reach, c + reach, 6.02, 6.74, wall2 - 0.12, 2 if k != 2 else 3, 'door', 'door', s['window'], kit.grille(6, 'maze', thick=2))
    for x in cells:
        m.pillar(x, wall2 - 0.04, y0, 6.72, 0.15, s['post'], s['collar'], None)
        m.bracket(x, 6.62, wall2 - 0.05, s['bracket'][0], s['bracket'][1], 1.5)
    for p, q in zip(cells, cells[1:]):
        m.bracket((p + q) / 2, 6.74, wall2 - 0.05, s['bracket'][0], s['bracket'][1], 1.2, 3)
    m.box(-side - 0.3, side + 0.3, 7.14, 7.30, wall2 - 0.4, wall2, s['timber'], kit.beam, 'b')
    front2 = 1.02
    y = m.roof(e1, t1, front2, middle, middle, 7.22, 1.28, 0.50, s['roof'], 0.38, 0.46, trim=s['trim'], wood=s['timber'], tip=s['tip'], gable=s['gable'], hip=(0.12, 0.20), horn=1.0)
    m.ridge(t1, y, middle, s['trim'], ends=None, size=1.0)
    return y, middle, wall2


def band(rng, h, w, mask):
    """무늬를 그린 창방."""
    tone = kit.smoothstone(2.6)(rng, h, w)
    kit.put(tone, mask, 1, h - 1, 2, w - 2, 10)
    return tone


def build(m):
    y, middle, wall = hall(m, TALL, SHAOLIN)
    m.cut(kit.coarse(kit.piece('lotus_crest')), 0, y + 0.10, middle - 0.18, 'gold|dark', 0.22, 1.0)
    for sign in (-1, 1):
        m.cut(kit.coarse(kit.piece('owl_gold')), sign * 3.42, y - 0.12, middle - 0.18, 'jade|gold', 0.34, 1.0, flip=sign > 0)
    m.box(-0.95, 0.95, 6.02, 6.78, wall - 0.16, wall, 'gold', kit.beam, 'b')
    lotus = kit.piece('lotus_panel')
    m.cut(np.where(lotus < 0, 22.2, lotus), 0, 6.10, wall - 0.20, 'gold|dark|door', 0.0, 1.0)
    m.cut(kit.piece('sign_hall'), 0, 4.72, 0.26, 'azure|gold', 0.12, 1.0, lean=-0.1)
