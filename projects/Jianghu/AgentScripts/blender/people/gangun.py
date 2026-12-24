"""Blender 4.5 background bake. One scene unit per texel."""
import bpy
import numpy as np
from math import sin, cos, radians, pi, sqrt, atan2
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from pathlib import Path
import struct, zlib

root = Path(__file__).resolve().parents[3]
out = root / 'ArtDrafts/raw/people'
out.mkdir(exist_ok=True, parents=True)
source = bpy.data.images.load(str(root/'Assets/Resources/Dots/주인공.png'))
pixels = np.empty(4*3072*2112, np.float32)
source.pixels.foreach_get(pixels)
old = np.rint(pixels.reshape(2112,3072,4)[::-1]*255).astype('u1')
colors = np.unique(old[old[:,:,3]==255,:3].astype(int), axis=0)

def png(name, data):
    def chunk(tag, body):
        return struct.pack('>I', len(body))+tag+body+struct.pack('>I',zlib.crc32(tag+body))
    h,w,_ = data.shape
    raw = b''.join(b'\0'+row.tobytes() for row in data)
    (out/(name+'.png')).write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(raw,9))+chunk(b'IEND',b''))

def ramp(s):
    for code in s.split():
        target = list(bytes.fromhex(code))
        yield (*colors[((colors-target)**2).sum(1).argmin()],255)

palette = np.array([list(ramp(s)) for s in [
    '16101a 16101a 16101a', # ink
    '28233f 484568 706b92', # cloth
    '181525 2b2942 46415c', # pants
    '734b42 cb8053 f4ae88', # skin
    '19121b 38272c 584145', # hair
    '866970 b79b96 ebd0c2', # band
    '21151e 493336 805447', # leather
    '834b32 d48b50 ffc780', # brass
    '756580 cdbbbb fff7e3', # steel
    '3c304c 5a547b 8e829a',
    'bc7650 f4ae88 ffd2a2',
    '211820 483537 644744',
    'e1a061 e1a061 e1a061',
    'eeeeeb eeeeeb eeeeeb'
]],'u1')
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
cam = bpy.data.cameras.new('Side')
cam.type='ORTHO'
cam.ortho_scale=256
cam.clip_end=500
scene.camera=bpy.data.objects.new('Camera',cam)
scene.collection.objects.link(scene.camera)
scene.camera.location=(0,-200,76)
scene.camera.rotation_euler=(pi/2,0,0)
scene.render.resolution_x,scene.render.resolution_y=256,176
scene.render.film_transparent=True

verts,faces,paints,groups=[],[],[],{}
parents={}
def part(name,parent='Hip'):
    global current
    current=name
    parents[name]=parent
    groups[name]=[]

# 각 단의 중심과 반지름으로 옷주름과 머리카락을 빚는다.
def loft(c, rings, n=12):
    start=len(verts)
    for j,(x,y,z,w,d) in enumerate(rings):
        for i in range(n):
            t=2*pi*i/n
            groups[current].append(len(verts))
            verts.append((x+w*cos(t),y+d*sin(t),z))
            if j:
                k=start+(j-1)*n
                a,b=k+i,k+(i+1)%n
                faces.append((a,b,b+n,a+n))
                paints.append(c)
    faces.extend([tuple(range(start,start+n))[::-1],tuple(range(len(verts)-n,len(verts)))])
    paints.extend([c,c])

def oval(c,x,y,z,w,d,h):
    loft(c,[(x,y,z+h*sin(t),w*cos(t),d*cos(t)) for t in (-1.52,-.85,-.35,.35,.85,1.52)])

def strip(c,y,*path):
    loft(c,[(x,y,z,w,d) for x,z,w,d in path],8)

part('Hip',None)
oval(2,0,0,0,7,8,6)
part('Chest')
strip(1,0,(-1,-2,6,7),(0,7,6,7),(0,17,8,10),(-1,22,7,10),(0,25,4,5))
oval(3,1,0,26,4,4,6)
strip(5,-3,(5,10,1,2),(7,17,1.6,4),(1,24,1.8,4),(-1,26,1,2))
strip(9,-4,(3,10,1,2),(5,17,1.4,4),(-2,24,1.5,4),(-3,25,1,2))
strip(6,0,(0,-1,7.6,8),(0,5,7,8))
strip(7,0,(0,3,7.7,8.4),(0,4,7.7,8.4))
oval(7,6,-5,1,2,2,2)
part('Head','Chest')
oval(4,-2,0,38,11,10,11)
loft(10,[(6,0,27,2,3),(4,0,29,5,6),(3,0,33,7,8),(2,0,40,8,9),(1,0,44,6,7)])
oval(10,9.5,0,32,1,2,1)
oval(3,-1,-8,33,2.4,1.6,2.8)
oval(6,-1,-9.4,33,1,.5,1.5)
# 눈썹과 흰자도 머리뼈를 따라가는 작은 면이다.
oval(0,6,-8,35,3,.65,1.6)
oval(13,6,-8.7,34.6,2,.4,.86)
oval(0,7,-9,35,1,.4,1.45)
strip(0,-8.6,(8,36,.6,.5),(5,37,2.4,.5),(3,38,.4,.4))
oval(6,8,-5.5,30,1.1,.7,.51)
strip(5,0,(-1,37,11,10.7),(-1,40,12,11),(-1,42,11,10))
strip(4,0,(-1,41,11.6,10.6),(-1,45,10,9),(-2,49,6,5),(-4,50,1,1))
for x,y,z,w in [(1,-10,33,2.2),(4,-10,37,2),(10,-6,35,2),(12,-3,38,1.7),(-7,-7,29,3),(-10,-4,27,2.5)]:
    strip(4,y,(x-1,z,.15,.2),(x+1,z+5,w,1.5),(x,45,w,2),(x-5,49,.3,.3))
strip(12,-4,(12,41,.35,.5),(10,46,.75,.7),(5,49,.6,.6),(1,50,.3,.3))
oval(7,-9,0,47,3,5,3)
oval(4,-13,0,51,6,6,5)
for i in range(3):
    strip(4,-3+i,(-24+i*2,42+i*3,.3,.3),(-18,47+i*2,3,2),(-14,53+i,3,2),(-12,55,.5,.5))
strip(12,-3,(-10,53,.6,.6),(-12,55,.8,1),(-15,56,.4,.4))
strip(12,-8,(12,43,.45,.6),(10,47,.8,.6),(6,49,.7,.5),(3,50,.7,.5))
strip(11,-9,(0,42,.4,.5),(2,46,2,1),(-3,49,.6,.5))
strip(11,-7,(-21,46,.3,.4),(-15,51,2,1),(-11,53,.5,.4))
strip(5,-11,(-4,38,5,.7),(-3,40,6,1),(-4,42,5,.6))
part('Ribbon','Head')
for i in range(2):
    strip(5,-2+i*3,(-26-6*i,-22+6*i,.3,.5),(-22-5*i,-14+5*i,2.5,1.2),(-14-4*i,-5+i,3,1.5),(-9,0,2,2),(-5,2,1,1))
part('Coat')
strip(1,0,(-13,-23,6,6),(-9,-19,10,9),(-4,-9,10,10),(0,0,7,7))
for i in range(3):
    strip([2,9,1][i],-7,(-22+i*6,-23-i%2*2,.3,.4),(-14+i*5,-17,4,2),(-5+i*3,-7,3,3),(-3+i*2,0,1,1))
strip(5,-10,(7,-22,5,2),(6,-16,5,3),(4,-3,3,2),(4,0,1,1))
part('Sheath')
strip(6,0,(0,-39,1,1),(0,-38,2,2),(0,0,2,2))
for z in (-38,-33,-2):
    strip(7,0,(0,z,2.2,2.2),(0,z+1.5,2.2,2.2))
part('Sword')
strip(6,0,(0,-8,1.4,1.4),(0,5,1.4,1.4))
oval(7,0,0,-8,2,2,1.6)
oval(7,0,0,5,5,2,1.6)
strip(8,0,(0,6,1.9,1),(0,40,1.45,.8),(0,45,.1,.1))
strip(13,-.6,(-1,6,.7,.6),(-.8,40,.6,.6),(0,45,.1,.1))
for s in ('Near','Far'):
    part(s+'Thigh')
    strip(2,0,(0,-21,4,4),(0,-16,6,5),(0,-5,6,5),(0,1,4,4))
    part(s+'Shin',s+'Thigh')
    strip(2,0,(0,-14,3,3),(0,-10,5,4),(0,-4,5,5),(0,2,4,4))
    strip(6,0,(0,-21,3,3),(0,-10,3.8,3.8))
    strip(11,0,(0,-12,4,4),(0,-10,4,4))
    part(s+'Foot',s+'Shin')
    strip(6,0,(2,-3,6,4),(2,-1,6,4),(1,1,4,3),(0,3,3,3))
    strip(0,0,(2,-3,6,4),(2,-2,6,4))
    part(s+'Sleeve','Chest')
    strip(1,0,(0,-16,4,4),(0,-13,6,6),(0,-9,5,5),(0,-2,6,6),(0,2,5,5),(0,4,2,2))
    strip(9,0,(0,-14,6.2,6.2),(0,-12,6.2,6.2))
    strip(2,0,(0,-16,5,5),(0,-15,5,5))
    part(s+'Wrist',s+'Sleeve')
    strip(5,0,(0,-12,2.7,3),(0,-2,4,4),(0,1,3,3))
    for z in (-10,-7,-4):
        r=4.5+z*.13
        strip(6,0,(0,z,r+.1,r-.6),(0,z+.8,r+.15,r+.15))
    oval(3,0,0,-14,3.7,3.5,4)
    oval(10,2,-2,-13,1.9,1.7,2.5)

mesh=bpy.data.meshes.new('Gangun')
mesh.from_pydata(verts,[],faces)
model=bpy.data.objects.new('Gangun',mesh)
scene.collection.objects.link(model)
rig=bpy.data.objects.new('Rig',bpy.data.armatures.new('Rig'))
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
for name,parent in parents.items():
    bone=rig.data.edit_bones.new(name)
    bone.tail=(0,1,0)
    if parent:
        bone.parent=rig.data.edit_bones[parent]
bpy.ops.object.mode_set(mode='OBJECT')
for name,ids in groups.items():
    model.vertex_groups.new(name=name).add(ids,1,'REPLACE')
model.modifiers.new('Rig','ARMATURE').object=rig
T=Matrix.Translation
def R(angle):
    return Matrix.Rotation(radians(angle),4,'Y')
def point(m,z):
    return m @ Vector((0,0,z))

def pose(action,i):
    run=action=='run'
    cut=action=='slash'
    t=i*pi/4
    lean=([2,-7,-12,-5,16,32,27,15][i] if cut else 23 if run else 5)
    x=[0,-3,-6,-3,5,12,11,7][i] if cut else 0
    z=[38,37,36,36,34,31,32,35][i] if cut else (37+cos(2*t) if run else 42)
    hip=T((x,0,z))
    torso=hip@R(lean)
    m={'Hip':hip,'Chest':torso,'Head':T(point(torso,25))@R(lean*.24)@T((0,0,-25)),
       'Coat':hip@R((20 if run else 5)+5*sin(2*t))}
    m['Ribbon']=m['Head']@T((-4,0,38))@R((26 if run else 0)+8*sin(2*t+.4))
    sheath=hip@T((6,-13,3))@R((68 if run else 56)+3*sin(2*t))
    m['Sheath']=sheath
    m['Sword']=sheath@R(180)@T((0,0,-5))
    for j,s in enumerate(('Near','Far')):
        a=t+j*pi
        side=1-2*j
        dx=(side*(16+min(i,5)*1.5)-x*.69 if cut else (18 if run else 14)*cos(a))
        rise=0 if cut else (17 if run else 6)*max(0,-sin(a))**1.6
        if run:
            phase=(i+4*j)%8
            dx=[22,14,0,-15,-24,-25,-8,12][phase]
            rise=[1,0,0,0,1,18,17,12][phase]
        dz=z-4-rise
        # 두 길이의 교점 중 앞쪽을 무릎으로 고른다.
        length=sqrt(dx*dx+dz*dz)
        bend=np.degrees(np.arccos(min(1,length/41)))
        line=np.degrees(atan2(-dx,dz))
        thigh=hip@T((0,-side*5,0))@R(line-bend)
        shin=T(point(thigh,-20.5))@R(line+bend)
        m[s+'Thigh'],m[s+'Shin']=thigh,shin
        m[s+'Foot']=T(point(shin,-20.5))@R(min(65,rise*4) if dx<0 else -rise*.8)
        upper=(52 if run else 29)*cos(a)+(24 if run else 4)
        lower=upper-(75 if run else 24)
        if cut:
            upper=([2,-49,-111,-104,-87,-41,-27,-19] if not j else [-40,-32,-20,1,40,68,61,40])[i]
            lower=([-62,-113,-170,-156,-103,-69,-52,-59] if not j else [-82,-71,-59,-43,3,31,24,-7])[i]
        arm=torso@T((0,-side*16,20))@R(upper-lean)
        wrist=T(point(arm,-15))@R(lower)
        m[s+'Sleeve'],m[s+'Wrist']=arm,wrist
        if cut and not j:
            m['Sword']=T(point(wrist,-14))@R([45,-20,-54,-37,20,102,124,98][i])
    for name,parent in parents.items():
        rig.pose.bones[name].matrix_basis=m[parent].inverted()@m[name] if parent else m[name]
    bpy.context.view_layer.update()

# 정사영 광선을 화소 중앙에서 딱 한 번 쏴서 색 관리와 필터를 거치지 않는다.
light=Vector((.6,-.52,.74)).normalized()
face_groups=np.empty(len(verts),int)
for index,ids in enumerate(groups.values()):
    face_groups[ids]=index
tags=face_groups[[f[0] for f in faces]]
blade=np.isin(paints,[8,13]) & (tags==list(groups).index('Sword'))
def render(action,i):
    pose(action,i)
    evaluated=model.evaluated_get(bpy.context.evaluated_depsgraph_get())
    z_waist=rig.pose.bones["Hip"].head.z
    points=[v.co.copy() for v in evaluated.data.vertices]
    visible=np.flatnonzero(~blade if action!='slash' else np.ones(len(faces),bool))
    tree=BVHTree.FromPolygons(points,[faces[k] for k in visible])
    result=np.zeros((176,256,4),'u1')
    depth=np.full((176,256),999.)
    for y in range(176):
        for x in range(40,248):
            hit,n,k,d=tree.ray_cast((x-127.5,-200,163.5-y),(0,1,0))
            if k is None:
                continue
            f=visible[k]
            lum=n.dot(light)
            if paints[f]==5:
                lum+=.36
            if paints[f]==4:
                lum+=.16
            if paints[f]==1:
                lum+=.09
            if paints[f]==5 and hit.y< -8 and hit.z<z_waist:
                lum+=.13
            if hit.y>6:
                lum-=.34
            result[y,x]=palette[paints[f],int(lum>.15)+int(lum>.75)]
            depth[y,x]=d
    for axis in (0,1):
        for sign in (-1,1):
            diff=depth-np.roll(depth,sign,axis)
            result[diff>8]=palette[0,0]
    return result

for action in ('walk','run','slash'):
    sheet=np.hstack([render(action,i) for i in range(8)])
    png('gangun_'+action,sheet)
    if action=='walk':
        compare=np.vstack([old[1056:1232,:2048],sheet])
        png('compare',compare.repeat(3,0).repeat(3,1))
