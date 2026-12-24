"""길손이 한 장씩 얹은 여섯 단 돌탑."""
import kit
from houses.rock import chip, finish

TALL = 1.2
THRIFTY = False

kit.RAMPS['cairn_silt'] = [(37, 29, 28), (63, 58, 62), (87, 83, 88),
                           (115, 109, 113), (146, 138, 142), (174, 164, 161)]


def build(m):
    for x, y, width, height, lean in [
            (0, 0, 1.08, .265, -.025), (-.01, .205, .82, .213, .075),
            (.025, .378, .706, .215, -.075), (-.02, .55, .55, .185, .024),
            (.025, .70, .405, .152, -.018), (.01, .833, .27, .146, .013)]:
        chip(m, x, .32, y, height, width, width * .54, 'cairn_silt|rock_moss',
             .32 if y < .3 else .21, lean, -.02, slab=True)
    finish(m, TALL, 70 / 78)

