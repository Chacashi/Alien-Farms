import os, sys, importlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"D:/UnityProjects/Alien Farms/Tools/Blender")
import af_lib; importlib.reload(af_lib)
from af_lib import *

TEX_DIR = r"D:/UnityProjects/Alien Farms/Assets/Art/Textures/Animals"
clear_scene()
pal = {'cream': '#FFF1C9', 'cream_dk': '#F2DDA4', 'red': '#E8322E', 'orange': '#FF9A1F', 'orange_dk': '#E57A12',
       'black': '#1B1B22', 'white': '#FFFFFF', 'pink': '#FFB3A8'}
bones = [('Root', (0, 0, 0), (0, 0, 0.1), None),
         ('Body', (0, 0, 0.1), (0, 0, 0.3), 'Root'),
         ('Head', (0, 0, 0.3), (0, 0, 0.5), 'Body'),
         ('Wing_L', (0.17, 0, 0.32), (0.17, 0, 0.18), 'Body'),
         ('Wing_R', (-0.17, 0, 0.32), (-0.17, 0, 0.18), 'Body'),
         ('Leg_L', (0.07, 0, 0.09), (0.07, 0, 0.0), 'Root'),
         ('Leg_R', (-0.07, 0, 0.09), (-0.07, 0, 0.0), 'Root')]
m = Model('Chicken', pal, bones)
# body (egg-ish) + head blob
m.sphere('cream', 'Body', (0, 0.02, 0.21), (0.37, 0.38, 0.33), seg=12, rings=8)
m.sphere('cream', 'Head', (0, -0.035, 0.365), (0.30, 0.29, 0.30), seg=12, rings=8)
# comb
m.sphere('red', 'Head', (0, -0.04, 0.53), (0.06, 0.09, 0.09), seg=6, rings=4)
m.sphere('red', 'Head', (0, 0.03, 0.52), (0.05, 0.08, 0.07), rot=(-25, 0, 0), seg=6, rings=4)
m.sphere('red', 'Head', (0, -0.10, 0.50), (0.05, 0.06, 0.06), rot=(25, 0, 0), seg=6, rings=4)
# beak + wattle
m.cyl('orange', 'Head', (0, -0.175, 0.375), (0.10, 0.10, 0.09), rot=(90, 0, 0), seg=6, r1=0.5, r2=0.08)
m.sphere('red', 'Head', (0, -0.16, 0.31), (0.05, 0.04, 0.07), seg=6, rings=4)
# eyes
m.mirror(m.sphere, 'black', 'Head', (0.075, -0.135, 0.43), (0.035, 0.03, 0.045), seg=6, rings=4)
m.mirror(m.sphere, 'white', 'Head', (0.083, -0.150, 0.442), (0.012, 0.01, 0.012), seg=4, rings=3)
# cheeks
m.mirror(m.sphere, 'pink', 'Head', (0.105, -0.115, 0.37), (0.04, 0.02, 0.03), seg=6, rings=3)
# wings
m.mirror(m.sphere, 'cream_dk', 'Wing_L', (0.175, 0.03, 0.24), (0.07, 0.19, 0.15), rot=(-15, 0, 0), seg=8, rings=5)
# tail feathers
m.sphere('cream_dk', 'Body', (0, 0.20, 0.33), (0.10, 0.08, 0.16), rot=(-35, 0, 0), seg=6, rings=4)
m.mirror(m.sphere, 'cream_dk', 'Body', (0.05, 0.19, 0.30), (0.07, 0.07, 0.13), rot=(-45, 0, 20), seg=6, rings=4)
# legs + feet
m.mirror(m.cyl, 'orange', 'Leg_L', (0.07, 0, 0.05), (0.05, 0.05, 0.09), seg=6)
m.mirror(m.box, 'orange_dk', 'Leg_L', (0.07, -0.03, 0.012), (0.08, 0.11, 0.024))
obj, rig = m.build(TEX_DIR)

L = 'Leg_L'; R = 'Leg_R'
make_action(rig, 'Idle', 48, {
    'Body': [(1, (0, 0, 0), (0, 0, 0)), (24, (3, 0, 0), (0, 0.012, 0)), (48, (0, 0, 0), (0, 0, 0))],
    'Head': [(1, (0, 0, 0), None), (12, (0, 0, 8), None), (30, (5, 0, -6), None), (48, (0, 0, 0), None)],
    'Wing_R': [(1, (0, 0, 0), None), (24, (0, 0, 6), None), (48, (0, 0, 0), None)],
    'Wing_L': [(1, (0, 0, 0), None), (24, (0, 0, -6), None), (48, (0, 0, 0), None)],
})
make_action(rig, 'Walk', 16, {
    L: [(1, (28, 0, 0), None), (9, (-28, 0, 0), None), (16, (28, 0, 0), None)],
    R: [(1, (-28, 0, 0), None), (9, (28, 0, 0), None), (16, (-28, 0, 0), None)],
    'Root': [(1, None, (0, 0, 0)), (5, None, (0, 0.03, 0)), (9, None, (0, 0, 0)), (13, None, (0, 0.03, 0)), (16, None, (0, 0, 0))],
    'Body': [(1, (6, 0, 6), None), (9, (6, 0, -6), None), (16, (6, 0, 6), None)],
    'Head': [(1, (8, 0, 0), None), (5, (-6, 0, 0), None), (9, (8, 0, 0), None), (13, (-6, 0, 0), None), (16, (8, 0, 0), None)],
})
make_action(rig, 'Run', 10, {
    L: [(1, (45, 0, 0), None), (6, (-45, 0, 0), None), (10, (45, 0, 0), None)],
    R: [(1, (-45, 0, 0), None), (6, (45, 0, 0), None), (10, (-45, 0, 0), None)],
    'Root': [(1, None, (0, 0, 0)), (3, None, (0, 0.06, 0)), (6, None, (0, 0, 0)), (8, None, (0, 0.06, 0)), (10, None, (0, 0, 0))],
    'Body': [(1, (18, 0, 8), None), (6, (18, 0, -8), None), (10, (18, 0, 8), None)],
    'Wing_R': [(1, (0, 0, 10), None), (3, (0, 0, 70), None), (6, (0, 0, 10), None), (8, (0, 0, 70), None), (10, (0, 0, 10), None)],
    'Wing_L': [(1, (0, 0, -10), None), (3, (0, 0, -70), None), (6, (0, 0, -10), None), (8, (0, 0, -70), None), (10, (0, 0, -10), None)],
    'Head': [(1, (-10, 0, 0), None), (10, (-10, 0, 0), None)],
})
make_action(rig, 'Carried', 8, {
    L: [(1, (50, 0, 0), None), (5, (-30, 0, 0), None), (8, (50, 0, 0), None)],
    R: [(1, (-30, 0, 0), None), (5, (50, 0, 0), None), (8, (-30, 0, 0), None)],
    'Wing_R': [(1, (0, 0, 5), None), (3, (0, 0, 85), None), (5, (0, 0, 5), None), (7, (0, 0, 85), None), (8, (0, 0, 5), None)],
    'Wing_L': [(1, (0, 0, -5), None), (3, (0, 0, -85), None), (5, (0, 0, -5), None), (7, (0, 0, -85), None), (8, (0, 0, -5), None)],
    'Body': [(1, (0, 0, 10), None), (5, (0, 0, -10), None), (8, (0, 0, 10), None)],
    'Head': [(1, (0, 15, 0), None), (3, (0, -15, 0), None), (5, (0, 15, 0), None), (7, (0, -15, 0), None), (8, (0, 15, 0), None)],
})
make_action(rig, 'Airborne', 6, {
    'Wing_R': [(1, (0, 0, 20), None), (4, (0, 0, 95), None), (6, (0, 0, 20), None)],
    'Wing_L': [(1, (0, 0, -20), None), (4, (0, 0, -95), None), (6, (0, 0, -20), None)],
    L: [(1, (-35, 0, 0), None), (6, (-35, 0, 0), None)],
    R: [(1, (-35, 0, 0), None), (6, (-35, 0, 0), None)],
    'Body': [(1, (-8, 0, 0), None), (6, (-8, 0, 0), None)],
    'Head': [(1, (-15, 0, 0), None), (4, (-5, 0, 0), None), (6, (-15, 0, 0), None)],
})
FBX = r"D:/UnityProjects/Alien Farms/Assets/Art/Models/Animals/Chicken.fbx"
export_fbx(rig, obj, FBX)
print('Chicken tris:', tri_count(obj))
