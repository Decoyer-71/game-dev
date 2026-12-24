"""지은 건물을 게임과 같은 각도에서 찍는다.  blender.exe -b ArtDrafts/models/<이름>.blend -P AgentScripts/blender/look.py -- <결과.png> [좌우 각도] [결과.png 각도 ...]"""
import math
import sys

import bpy

words = sys.argv[sys.argv.index('--') + 1:]
scene = bpy.context.scene
body = next(o for o in scene.objects if o.type == 'MESH')
high = max(v.co.z for v in body.data.vertices)
wide = max(abs(v.co.x) for v in body.data.vertices) * 2
deep = max(v.co.y for v in body.data.vertices)
size = max(wide / 7.8, high / 6.9)        # 객잔이 1. 크거나 작으면 그만큼 물러서거나 다가선다
eye = bpy.data.objects.new('eye', bpy.data.cameras.new('eye'))
scene.collection.objects.link(eye)
eye.data.lens = 90
scene.camera = eye
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
sun.data.energy, sun.data.angle = 3.6, 0.01
sun.rotation_euler = (math.radians(48), 0, math.radians(-38))
scene.collection.objects.link(sun)
if scene.world is None:
    scene.world = bpy.data.worlds.new('sky')
scene.world.use_nodes = True
scene.world.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.44, 0.46, 1)
scene.view_settings.view_transform = 'Standard'
scene.cycles.samples = 24
import os
scene.render.resolution_x, scene.render.resolution_y = (480, 450) if os.environ.get('SMALL') else (960, 900)
for target, turn in zip(words[::2], words[1::2] or ['0']):
    pitch, a, far = math.radians(31), math.radians(float(turn)), 24 * size
    eye.location = (math.sin(a) * far * math.cos(pitch), deep / 2 - math.cos(a) * far * math.cos(pitch), high * 0.46 + far * math.sin(pitch))
    eye.rotation_euler = (math.pi / 2 - pitch, 0, a)
    scene.render.filepath = target
    bpy.ops.render.render(write_still=True)
