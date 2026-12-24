"""건물을 짓고, 그늘을 굽고, 게임이 읽는 두 파일로 낸다.

  D:/Tools/blender/blender-4.5.9-windows-x64/blender.exe -b --factory-startup -P AgentScripts/blender/build.py -- <이름...>     (projects/Jianghu 에서)

  → Assets/Resources/Stage/Shapes/<이름>.bytes   점과 면 (형식은 fields/give_depth.py 와 같다)
  → Assets/Resources/Stage/Models/<이름>.png     그 면들의 도트
  → ArtDrafts/models/<이름>.blend                열어 볼 수 있는 원본

같은 이름의 Fields 그림은 지우지 않는다. 길 표지와 크기의 기준이고, 모양이 없을 때 대신 선다.
"""
import importlib
import os
import sys

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kit                                                      # noqa: E402

LEVELS = 5            # 그늘을 이만큼의 단으로 나눈다


def pack(sheets):
    """물감판들을 줄지어 담는다. 가장자리 한 칸은 이웃과 섞이지 않게 비운다."""
    area = sum((h + 1) * (w + 1) for h, w, _, _ in sheets)
    side = 256
    while side * side < area * 1.12:
        side *= 2
    order = sorted(range(len(sheets)), key=lambda i: -sheets[i][0])
    spots, x, y, tall = [None] * len(sheets), 0, 0, 0
    for i in order:
        h, w = sheets[i][:2]
        if x + w + 1 > side:
            x, y, tall = 0, y + tall, 0
        spots[i] = (x, y)
        x, tall = x + w + 1, max(tall, h + 1)
    return side, y + tall, spots


def paint(model, side, high, spots):
    art = np.zeros((high, side, 3), np.float32)
    for (h, w, ramp, brush), (x, y) in zip(model.sheets, spots):
        tone = brush(model.rng, h, w)
        if ramp == 'lattice':
            color = np.where((tone < 0)[..., None], step('dark', -tone), step('paper', tone))
        elif '|' in ramp:
            names, which = ramp.split('|'), np.floor(np.maximum(tone, 0) / 10).astype(int)
            color = np.select([(which == k)[..., None] for k in range(len(names))], [step(n, tone - k * 10) for k, n in enumerate(names)])
        else:
            color = step(ramp, tone)
        art[y:y + h, x:x + w] = color
    return art


def step(ramp, tone):
    table = np.array(kit.RAMPS[ramp], np.float32)
    return table[np.clip(np.round(tone), 0, len(table) - 1).astype(int)]


def raise_mesh(name, model, side, high, spots):
    points, faces, uvs = [], [], []
    for corners, _, sheet, uv in model.faces:
        h, w = model.sheets[sheet][:2]
        x, y = spots[sheet]
        first = len(points)
        points += [(c[0], c[2], c[1]) for c in corners]
        n = np.cross(corners[1] - corners[0], corners[2] - corners[0])
        if np.linalg.norm(n) < 1e-9:                             # 두 귀가 겹친 세모
            n = np.cross(corners[2] - corners[0], corners[3] - corners[0])
        flip = np.dot(n, model.faces[len(faces)][1][0]) > 0      # 축을 바꿔 끼워 앞뒤가 뒤집힌다
        faces.append(tuple(first + k for k in ((0, 3, 2, 1) if flip else (0, 1, 2, 3))))
        at = [((x + 0.02 + u * (w - 0.04)) / side, 1 - (y + h - 0.02 - v * (h - 0.04)) / high) for u, v in uv]
        uvs.append(([at[k] for k in ((0, 3, 2, 1) if flip else (0, 1, 2, 3))], at))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    layer = mesh.uv_layers.new(name='dots')
    for poly, (turned, _) in zip(mesh.polygons, uvs):
        for loop, spot in zip(poly.loop_indices, turned):
            layer.data[loop].uv = spot
    body = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(body)
    return body, [at for _, at in uvs]


def bake_shade(body, side, high):
    """둘레가 막힌 만큼의 그늘(AO)."""
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 48
    scene.world = scene.world or bpy.data.worlds.new('World')
    scene.world.light_settings.distance = 1.1
    image = bpy.data.images.new('shade', side, high, float_buffer=True)
    material = bpy.data.materials.new('dots')
    material.use_nodes = True
    node = material.node_tree.nodes.new('ShaderNodeTexImage')
    node.image = image
    material.node_tree.nodes.active = node
    body.data.materials.append(material)
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.bake(type='AO', margin=0, use_clear=True)
    shade = np.array(image.pixels[:], np.float32).reshape(high, side, 4)[::-1, :, 0]
    return shade, material, node


def write_png(path, art):
    high, side = art.shape[:2]
    image = bpy.data.images.new(os.path.basename(path), side, high, alpha=True)
    image.colorspace_settings.name = 'sRGB'
    flat = np.ones((high, side, 4), np.float32)
    flat[..., :3] = np.clip(art, 0, 255) / 255
    image.pixels = flat[::-1].ravel()
    image.filepath_raw = path
    image.file_format = 'PNG'
    image.save()
    return image


def write_shape(path, model, spots, tall):
    points, tris = [], []
    for (corners, normals, _, _), uv in zip(model.faces, spots):
        first = len(points)
        for c, n, (u, v) in zip(corners, normals, uv):
            points.append((c[0] / tall, c[1] / tall, c[2] / tall, u, v, n[0], n[1], n[2]))
        side = np.cross(corners[1] - corners[0], corners[2] - corners[0])
        if np.linalg.norm(side) < 1e-9:
            side = np.cross(corners[2] - corners[0], corners[3] - corners[0])
        tris += [(first, first + 1, first + 2), (first, first + 2, first + 3)] if np.dot(side, normals[0] + normals[2]) >= 0 else [(first, first + 2, first + 1), (first, first + 3, first + 2)]
    points, tris = np.array(points, '<f4'), np.array(tris, '<i4')
    with open(path, 'wb') as f:
        f.write(np.array([len(points), len(tris)], '<i4').tobytes() + points.tobytes() + tris.tobytes())
    return len(points), len(tris)


def make(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    design = importlib.import_module('houses.' + name)
    model = kit.Model()
    model.thrifty = getattr(design, 'THRIFTY', True)
    design.build(model)
    if model.thrifty:
        model.part_flush()
    side, high, spots = pack(model.sheets)
    art = paint(model, side, high, spots)
    body, uvs = raise_mesh(name, model, side, high, spots)
    shade, material, node = bake_shade(body, side, high)
    level = np.clip(np.round(np.clip((shade - 0.05) / 0.62, 0, 1) * LEVELS) / LEVELS, 0, 1)[..., None]
    art = art * (np.array((0.50, 0.45, 0.52)) * (1 - level) + level)
    for folder in ('Assets/Resources/Stage/Models', 'ArtDrafts/models'):
        os.makedirs(folder, exist_ok=True)
    node.image = write_png(os.path.abspath(f'Assets/Resources/Stage/Models/{name}.png'), art)
    node.interpolation = 'Closest'
    material.node_tree.links.new(node.outputs['Color'], material.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    count = write_shape(f'Assets/Resources/Stage/Shapes/{name}.bytes', model, uvs, design.TALL)
    node.image.pack()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(f'ArtDrafts/models/{name}.blend'))
    print('지음', name, '점', count[0], '면', count[1], '물감', side, high)


for wanted in sys.argv[sys.argv.index('--') + 1:]:
    make(wanted)
