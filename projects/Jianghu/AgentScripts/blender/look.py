"""지은 건물을 게임과 같은 각도에서 찍는다.  blender.exe -b ArtDrafts/models/<이름>.blend -P AgentScripts/blender/look.py -- <결과.png> [좌우 각도]"""
import math
import sys

import bpy

target, turn = sys.argv[sys.argv.index('--') + 1], float((sys.argv[sys.argv.index('--') + 2:] or ['0'])[0])
scene = bpy.context.scene
eye = bpy.data.objects.new('eye', bpy.data.cameras.new('eye'))
scene.collection.objects.link(eye)
pitch, a, far = math.radians(31), math.radians(turn), 24
eye.location = (math.sin(a) * far * math.cos(pitch), 1.5 - math.cos(a) * far * math.cos(pitch), 2.6 + far * math.sin(pitch))
eye.rotation_euler = (math.pi / 2 - pitch, 0, a)
eye.data.lens = 90
scene.camera = eye
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
sun.data.energy, sun.data.angle = 3.6, 0.01
sun.rotation_euler = (math.radians(48), 0, math.radians(-38))
scene.collection.objects.link(sun)
scene.world.use_nodes = True
scene.world.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.44, 0.46, 1)
scene.view_settings.view_transform = 'Standard'
scene.cycles.samples = 24
scene.render.resolution_x, scene.render.resolution_y = 960, 900
scene.render.filepath = target
bpy.ops.render.render(write_still=True)
