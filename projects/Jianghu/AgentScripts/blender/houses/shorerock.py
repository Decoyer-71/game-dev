"""물가에 흩어진 황록빛 이끼돌."""
from houses.rock import finish
from houses.stones import block

TALL = .9
THRIFTY = False


def build(m):
    for x,z,w,d,h,lean in [(0,.54,1.06,.78,.68,.09),(-.53,.21,.52,.5,.29,.05),
                           (.56,.24,.78,.54,.37,-.04),(-.25,.015,.49,.3,.17,.03),
                           (.79,.27,.29,.3,.21,-.05)]:
        block(m,x,z,w,d,h,'tomb|stones_olive',.43,lean,light=-.48)
    finish(m,TALL,75/43)
