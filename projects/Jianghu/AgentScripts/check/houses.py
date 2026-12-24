"""짓는 파일이 지금도 다 도는지 본다. 공용 부품(parts_* · stones · kit)을 고친 뒤 옛 물건이 못 짓게 되는 것을 잡는다. 굽지 않고 모양만 세운다.

  D:/Tools/blender/blender-4.5.9-windows-x64/blender.exe -b --factory-startup -P AgentScripts/check/houses.py -- [0/6]     (projects/Jianghu 에서. 여섯으로 나눈 첫 몫)
"""
import glob
import importlib
import os
import sys

BLENDER = os.path.abspath('AgentScripts/blender')
sys.path.insert(0, BLENDER)
import kit                                                      # noqa: E402
import organic                                                  # noqa: E402

part = next((a for a in sys.argv[sys.argv.index('--') + 1:]), '0/1') if '--' in sys.argv else '0/1'
mine, all_ = map(int, part.split('/'))
names = sorted(os.path.basename(p)[:-3] for p in glob.glob(BLENDER + '/houses/*.py'))
built = broken = 0
for name in names[mine::all_]:
    if not os.path.exists(f'Assets/Resources/Stage/Shapes/{name}.bytes'):
        continue                                                # 부품 모음
    try:
        design = importlib.import_module('houses.' + name)
        if hasattr(design, 'grow'):
            design.grow(organic.Grown(getattr(design, 'SEED', 7)))
        else:
            design.build(kit.Model())
        built += 1
    except Exception as error:
        broken += 1
        print(f'못 짓는다: {name} — {type(error).__name__} {error}')
print(f'몫 {part} 지음 {built} 못 지음 {broken}')
