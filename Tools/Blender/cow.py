import os, sys, importlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"D:/UnityProjects/Alien Farms/Tools/Blender")
import af_lib; importlib.reload(af_lib)
from af_lib import *
from mathutils import Vector

TEX_DIR = r"D:/UnityProjects/Alien Farms/Assets/Art/Textures/Animals"
clear_scene()
pal = {'white': '#F4F4F2', 'black': '#26262C', 'pink': '#F29AA0', 'pink_dk': '#D9707A', 'horn': '#EDE3C4',
       'hoof': '#3A3236', 'eye': '#111114', 'shine': '#FFFFFF', 'grey': '#C9CCD2'}
bones = [('Root', (0, 0, 0.45), (0, 0, 0.6), None),
         ('Body', (0, 0.05, 0.6), (0, 0.05, 0.95), 'Root'),
         ('Head', (0, -0.62, 0.95), (0, -0.95, 1.02), 'Body'),
         ('Tail', (0, 0.74, 0.98), (0, 0.80, 0.55), 'Body'),
         ('Leg_FL', (0.22, -0.45, 0.56), (0.22, -0.45, 0.0), 'Root'),
         ('Leg_FR', (-0.22, -0.45, 0.56), (-0.22, -0.45, 0.0), 'Root'),
         ('Leg_BL', (0.22, 0.45, 0.56), (0.22, 0.45, 0.0), 'Root'),
         ('Leg_BR', (-0.22, 0.45, 0.56), (-0.22, 0.45, 0.0), 'Root')]
m = Model('Cow', pal, bones)
F = False
# body (faceted)
body = m.sphere('white', 'Body', (0, 0.05, 0.76), (0.74, 1.45, 0.62), seg=10, rings=7, smooth=F)
spots = [(Vector((0.1, 0.05, 1.07)), 0.42), (Vector((-0.38, -0.35, 0.85)), 0.26), (Vector((0.38, 0.35, 0.80)), 0.24),
         (Vector((-0.30, 0.55, 0.95)), 0.22), (Vector((0.36, -0.45, 0.72)), 0.16)]
m.paint(body, 'black', lambda c: any((c - p).length < r for p, r in spots))
# neck
m.sphere('white', 'Body', (0, -0.55, 0.92), (0.42, 0.45, 0.42), seg=8, rings=5, smooth=F)
# head
head = m.sphere('white', 'Head', (0, -0.84, 1.02), (0.40, 0.46, 0.40), rot=(15, 0, 0), seg=8, rings=5, smooth=F)
m.paint(head, 'black', lambda c: c.x > 0.08 and c.z > 1.0 and c.y > -0.95)
m.box('pink', 'Head', (0, -1.07, 0.93), (0.34, 0.22, 0.26), rot=(10, 0, 0), bevel=0.05)
m.mirror(m.sphere, 'pink_dk', 'Head', (0.07, -1.18, 0.95), (0.05, 0.03, 0.05), seg=5, rings=3, smooth=F)
m.mirror(m.sphere, 'eye', 'Head', (0.165, -0.97, 1.10), (0.06, 0.05, 0.07), seg=6, rings=4, smooth=F)
m.mirror(m.sphere, 'shine', 'Head', (0.18, -1.0, 1.12), (0.02, 0.015, 0.02), seg=4, rings=3, smooth=F)
m.mirror(m.cyl, 'horn', 'Head', (0.14, -0.78, 1.27), (0.08, 0.08, 0.16), rot=(0, 25, 0), seg=5, r1=0.5, r2=0.12, smooth=F)
m.mirror(m.sphere, 'white', 'Head', (0.27, -0.76, 1.12), (0.20, 0.08, 0.10), rot=(0, -20, 0), seg=6, rings=4, smooth=F)
m.mirror(m.sphere, 'pink', 'Head', (0.28, -0.79, 1.12), (0.14, 0.03, 0.06), rot=(0, -20, 0), seg=5, rings=3, smooth=F)
# udder
m.sphere('pink', 'Body', (0, 0.32, 0.46), (0.30, 0.30, 0.20), seg=8, rings=4, smooth=F)
for x, y in ((0.07, 0.26), (-0.07, 0.26), (0.07, 0.38), (-0.07, 0.38)):
    m.cyl('pink_dk', 'Body', (x, y, 0.35), (0.04, 0.04, 0.08), seg=5, smooth=F)
# tail
m.cyl('white', 'Tail', (0, 0.77, 0.78), (0.05, 0.05, 0.42), rot=(-8, 0, 0), seg=5, smooth=F)
m.ico('black', 'Tail', (0, 0.80, 0.55), (0.10, 0.10, 0.14), sub=1)
# legs
for b, x, y in (('Leg_FL', 0.22, -0.45), ('Leg_FR', -0.22, -0.45), ('Leg_BL', 0.22, 0.45), ('Leg_BR', -0.22, 0.45)):
    leg = m.cyl('white', b, (x, y, 0.32), (0.16, 0.16, 0.52), seg=6, r1=0.42, r2=0.55, smooth=F)
    if b in ('Leg_FR', 'Leg_BL'):
        m.paint(leg, 'black', lambda c: c.z > 0.38)
    m.cyl('hoof', b, (x, y, 0.045), (0.17, 0.17, 0.09), seg=6, r1=0.5, r2=0.45, smooth=F)
obj, rig = m.build(TEX_DIR, flat=True)

FL, FR, BL, BR = 'Leg_FL', 'Leg_FR', 'Leg_BL', 'Leg_BR'
def legs(a, n, half):
    return {FL: [(1, (a, 0, 0), None), (half, (-a, 0, 0), None), (n, (a, 0, 0), None)],
            BR: [(1, (a, 0, 0), None), (half, (-a, 0, 0), None), (n, (a, 0, 0), None)],
            FR: [(1, (-a, 0, 0), None), (half, (a, 0, 0), None), (n, (-a, 0, 0), None)],
            BL: [(1, (-a, 0, 0), None), (half, (a, 0, 0), None), (n, (-a, 0, 0), None)]}
k = {'Head': [(1, (0, 0, 0), None), (20, (35, 0, 0), None), (30, (38, 0, 4), None), (40, (35, 0, -4), None),
              (55, (0, 0, 0), None), (72, (0, 0, 0), None)],
     'Tail': [(1, (0, 0, 15), None), (18, (0, 0, -15), None), (36, (0, 0, 15), None), (54, (0, 0, -15), None), (72, (0, 0, 15), None)],
     'Body': [(1, (0, 0, 0), (0, 0, 0)), (36, (0, 0, 0), (0, 0.015, 0)), (72, (0, 0, 0), (0, 0, 0))]}
make_action(rig, 'Idle', 72, k)
k = legs(22, 24, 13)
k['Root'] = [(1, None, (0, 0, 0)), (7, None, (0, 0.03, 0)), (13, None, (0, 0, 0)), (19, None, (0, 0.03, 0)), (24, None, (0, 0, 0))]
k['Body'] = [(1, (0, 0, 3), None), (13, (0, 0, -3), None), (24, (0, 0, 3), None)]
k['Head'] = [(1, (5, 0, 0), None), (7, (-3, 0, 0), None), (13, (5, 0, 0), None), (19, (-3, 0, 0), None), (24, (5, 0, 0), None)]
k['Tail'] = [(1, (0, 0, 10), None), (13, (0, 0, -10), None), (24, (0, 0, 10), None)]
make_action(rig, 'Walk', 24, k)
# gallop: front pair and back pair alternate
k = {FL: [(1, (40, 0, 0), None), (7, (-40, 0, 0), None), (12, (40, 0, 0), None)],
     FR: [(1, (30, 0, 0), None), (7, (-45, 0, 0), None), (12, (30, 0, 0), None)],
     BL: [(1, (-40, 0, 0), None), (7, (40, 0, 0), None), (12, (-40, 0, 0), None)],
     BR: [(1, (-30, 0, 0), None), (7, (45, 0, 0), None), (12, (-30, 0, 0), None)],
     'Body': [(1, (-6, 0, 0), None), (7, (6, 0, 0), None), (12, (-6, 0, 0), None)],
     'Root': [(1, None, (0, 0, 0)), (4, None, (0, 0.10, 0)), (7, None, (0, 0, 0)), (10, None, (0, 0.06, 0)), (12, None, (0, 0, 0))],
     'Head': [(1, (-8, 0, 0), None), (7, (8, 0, 0), None), (12, (-8, 0, 0), None)],
     'Tail': [(1, (35, 0, 0), None), (7, (22, 0, 0), None), (12, (35, 0, 0), None)]}
make_action(rig, 'Run', 12, k)
k = legs(35, 10, 6)
k['Head'] = [(1, (0, 0, 20), None), (4, (-15, 0, -20), None), (7, (0, 0, 20), None), (10, (0, 0, 20), None)]
k['Tail'] = [(1, (0, 0, 40), None), (6, (0, 0, -40), None), (10, (0, 0, 40), None)]
k['Body'] = [(1, (0, 0, 6), None), (6, (0, 0, -6), None), (10, (0, 0, 6), None)]
make_action(rig, 'Carried', 10, k)
k = {FL: [(1, (-45, 0, 0), None), (8, (-45, 0, 0), None)], FR: [(1, (-45, 0, 0), None), (8, (-45, 0, 0), None)],
     BL: [(1, (45, 0, 0), None), (8, (45, 0, 0), None)], BR: [(1, (45, 0, 0), None), (8, (45, 0, 0), None)],
     'Head': [(1, (-25, 0, 0), None), (4, (-30, 0, 0), None), (8, (-25, 0, 0), None)],
     'Tail': [(1, (55, 0, 0), None), (4, (45, 0, 10), None), (8, (55, 0, 0), None)]}
make_action(rig, 'Airborne', 8, k)
FBX = r"D:/UnityProjects/Alien Farms/Assets/Art/Models/Animals/Cow.fbx"
export_fbx(rig, obj, FBX)
print('Cow tris:', tri_count(obj))
