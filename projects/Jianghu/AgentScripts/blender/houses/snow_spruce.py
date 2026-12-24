"""층층이 늘어진 가문비 가지."""
from houses.pine import Tree
from houses.snow_pine import mantle

TALL = 5.4
THRIFTY = False


def build(m):
    tree = Tree(m,250,TALL)
    tree.limb([(79,250,0,17),(79,222,0,11),(82,97,1,7),(81,21,0,2)],6)
    tree.roots(79,13)
    for pad in [(78,176,0,76,51,12),(83,143,-1,66,48,12),
                (81,100,1,54,46,12),(81,65,0,40,40,10),(82,36,1,23,37,8)]:
        mantle(tree,*pad,depth=.58)
    tree.finish(157)
