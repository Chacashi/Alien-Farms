import os, sys, importlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"D:/UnityProjects/Alien Farms/Tools/Blender")
import af_lib; importlib.reload(af_lib)
from af_lib import *

TEX_DIR = r"D:/UnityProjects/Alien Farms/Assets/Art/Textures/Animals"
clear_scene()
pal = {'wool': '#FBF7F0', 'wool_sh': '#E9E1D6', 'face': '#4A3F4F', 'face_dk': '#2E2733', 'pink': '#F4A1AE',
       'eye_w': '#FFFFFF', 'eye_b': '#141218', 'hoof': '#231E27'}
bones = [('Root', (0, 0, 0.3), (0, 0, 0.4), None),
         ('Body', (0, 0, 0.4), (0, 0, 0.8), 'Root'),
         ('Head', (0, -0.36, 0.68), (0, -0.72, 0.74), 'Body'),
         ('Ear_L', (0.17, -0.44, 0.78), (0.36, -0.44, 0.74), 'Head'),
         ('Ear_R', (-0.17, -0.44, 0.78), (-0.36, -0.44, 0.74), 'Head'),
         ('Tail', (0, 0.46, 0.62), (0, 0.58, 0.62), 'Body'),
         ('Leg_FL', (0.17, -0.25, 0.32), (0.17, -0.25, 0.0), 'Root'),
         ('Leg_FR', (-0.17, -0.25, 0.32), (-0.17, -0.25, 0.0), 'Root'),
         ('Leg_BL', (0.17, 0.25, 0.32), (0.17, 0.25, 0.0), 'Root'),
         ('Leg_BR', (-0.17, 0.25, 0.32), (-0.17, 0.25, 0.0), 'Root')]
m = Model('Sheep', pal, bones)
S = True
# wool: core + puffs
m.ico('wool', 'Body', (0, 0.04, 0.55), (0.72, 0.92, 0.56), sub=2, smooth=S)
puffs = [((0, -0.05, 0.84), 0.36), ((0.2, 0.22, 0.80), 0.34), ((-0.2, 0.22, 0.80), 0.34), ((0.0, 0.36, 0.70), 0.34),
         ((0.3, -0.18, 0.66), 0.32), ((-0.3, -0.18, 0.66), 0.32), ((0.33, 0.16, 0.56), 0.34), ((-0.33, 0.16, 0.56), 0.34),
         ((0.2, -0.3, 0.80), 0.28), ((-0.2, -0.3, 0.80), 0.28), ((0.0, 0.2, 0.90), 0.30)]
for (p, s) in puffs:
    m.ico('wool', 'Body', p, (s, s, s * 0.9), sub=1, smooth=S)
m.ico('wool_sh', 'Body', (0, 0.05, 0.36), (0.6, 0.78, 0.26), sub=1, smooth=S)
# head
m.sphere('face', 'Head', (0, -0.50, 0.67), (0.30, 0.34, 0.34), rot=(25, 0, 0), seg=10, rings=6, smooth=S)
m.sphere('face_dk', 'Head', (0, -0.64, 0.60), (0.20, 0.14, 0.15), seg=8, rings=5, smooth=S)
m.mirror(m.sphere, 'pink', 'Head', (0.035, -0.71, 0.62), (0.03, 0.02, 0.025), seg=5, rings=3)
m.ico('wool', 'Head', (0, -0.44, 0.86), (0.26, 0.26, 0.18), sub=1, smooth=S)
m.ico('wool', 'Head', (0.08, -0.50, 0.84), (0.16, 0.16, 0.12), sub=1, smooth=S)
m.ico('wool', 'Head', (-0.08, -0.50, 0.84), (0.16, 0.16, 0.12), sub=1, smooth=S)
m.mirror(m.sphere, 'eye_w', 'Head', (0.085, -0.62, 0.74), (0.085, 0.06, 0.095), seg=8, rings=5)
m.mirror(m.sphere, 'eye_b', 'Head', (0.09, -0.655, 0.735), (0.045, 0.03, 0.055), seg=6, rings=4)
m.mirror(m.sphere, 'eye_w', 'Head', (0.10, -0.675, 0.755), (0.015, 0.008, 0.015), seg=4, rings=3)
m.mirror(m.sphere, 'face', 'Ear_L', (0.26, -0.44, 0.76), (0.2, 0.09, 0.07), rot=(0, -12, 0), seg=6, rings=4)
m.mirror(m.sphere, 'pink', 'Ear_L', (0.27, -0.475, 0.76), (0.14, 0.03, 0.04), rot=(0, -12, 0), seg=5, rings=3)
# tail
m.ico('wool', 'Tail', (0, 0.52, 0.64), (0.16, 0.16, 0.16), sub=1, smooth=S)
# legs
for b, x, y in (('Leg_FL', 0.17, -0.25), ('Leg_FR', -0.17, -0.25), ('Leg_BL', 0.17, 0.25), ('Leg_BR', -0.17, 0.25)):
    m.cyl('face', b, (x, y, 0.19), (0.11, 0.11, 0.32), seg=6)
    m.cyl('hoof', b, (x, y, 0.035), (0.125, 0.125, 0.07), seg=6, smooth=False)
obj, rig = m.build(TEX_DIR)

FL, FR, BL, BR = 'Leg_FL', 'Leg_FR', 'Leg_BL', 'Leg_BR'
def legs(a, n, half):
    return {FL: [(1, (a, 0, 0), None), (half, (-a, 0, 0), None), (n, (a, 0, 0), None)],
            BR: [(1, (a, 0, 0), None), (half, (-a, 0, 0), None), (n, (a, 0, 0), None)],
            FR: [(1, (-a, 0, 0), None), (half, (a, 0, 0), None), (n, (-a, 0, 0), None)],
            BL: [(1, (-a, 0, 0), None), (half, (a, 0, 0), None), (n, (-a, 0, 0), None)]}
make_action(rig, 'Idle', 60, {
    'Body': [(1, None, None, (1, 1, 1)), (30, None, None, (1.03, 1.03, 1.0)), (60, None, None, (1, 1, 1))],
    'Head': [(1, (0, 0, 0), None), (20, (8, 0, 10), None), (40, (-4, 0, -6), None), (60, (0, 0, 0), None)],
    'Ear_L': [(1, (0, 0, 0), None), (44, (0, 0, 0), None), (47, (25, 0, 0), None), (50, (0, 0, 0), None), (60, (0, 0, 0), None)],
    'Ear_R': [(1, (0, 0, 0), None), (14, (0, 0, 0), None), (17, (25, 0, 0), None), (20, (0, 0, 0), None), (60, (0, 0, 0), None)],
    'Tail': [(1, (0, 0, 0), None), (30, (0, 0, 15), None), (60, (0, 0, 0), None)],
})
k = legs(28, 16, 9)
k['Root'] = [(1, None, (0, 0, 0)), (5, None, (0, 0.04, 0)), (9, None, (0, 0, 0)), (13, None, (0, 0.04, 0)), (16, None, (0, 0, 0))]
k['Body'] = [(1, (0, 0, 4), None), (9, (0, 0, -4), None), (16, (0, 0, 4), None)]
k['Head'] = [(1, (4, 0, 0), None), (5, (-4, 0, 0), None), (9, (4, 0, 0), None), (13, (-4, 0, 0), None), (16, (4, 0, 0), None)]
k['Ear_L'] = [(1, (-10, 0, 0), None), (9, (10, 0, 0), None), (16, (-10, 0, 0), None)]
k['Ear_R'] = [(1, (10, 0, 0), None), (9, (-10, 0, 0), None), (16, (10, 0, 0), None)]
k['Tail'] = [(1, (0, 0, 20), None), (9, (0, 0, -20), None), (16, (0, 0, 20), None)]
make_action(rig, 'Walk', 16, k)
# pronk / hop run
k = {b: [(1, (30 if b.startswith('Leg_F') else -30, 0, 0), None), (5, (-25 if b.startswith('Leg_F') else 25, 0, 0), None),
         (10, (30 if b.startswith('Leg_F') else -30, 0, 0), None)] for b in (FL, FR, BL, BR)}
k['Root'] = [(1, None, (0, 0, 0)), (5, None, (0, 0.14, 0)), (10, None, (0, 0, 0))]
k['Body'] = [(1, (8, 0, 0), None, (1.04, 1.04, 0.95)), (5, (-6, 0, 0), None, (0.97, 0.97, 1.05)), (10, (8, 0, 0), None, (1.04, 1.04, 0.95))]
k['Ear_L'] = [(1, (-25, 0, 0), None), (5, (35, 0, 0), None), (10, (-25, 0, 0), None)]
k['Ear_R'] = [(1, (-25, 0, 0), None), (5, (35, 0, 0), None), (10, (-25, 0, 0), None)]
k['Head'] = [(1, (-6, 0, 0), None), (5, (6, 0, 0), None), (10, (-6, 0, 0), None)]
make_action(rig, 'Run', 10, k)
k = legs(40, 8, 5)
k['Ear_L'] = [(1, (-30, 0, 0), None), (5, (45, 0, 0), None), (8, (-30, 0, 0), None)]
k['Ear_R'] = [(1, (45, 0, 0), None), (5, (-30, 0, 0), None), (8, (45, 0, 0), None)]
k['Head'] = [(1, (0, 0, 18), None), (5, (0, 0, -18), None), (8, (0, 0, 18), None)]
k['Body'] = [(1, (0, 0, 8), None), (5, (0, 0, -8), None), (8, (0, 0, 8), None)]
make_action(rig, 'Carried', 8, k)
make_action(rig, 'Airborne', 8, {
    FL: [(1, (-50, 0, 0), None), (8, (-50, 0, 0), None)], FR: [(1, (-50, 0, 0), None), (8, (-50, 0, 0), None)],
    BL: [(1, (50, 0, 0), None), (8, (50, 0, 0), None)], BR: [(1, (50, 0, 0), None), (8, (50, 0, 0), None)],
    'Ear_L': [(1, (50, 0, 0), None), (4, (35, 0, 0), None), (8, (50, 0, 0), None)],
    'Ear_R': [(1, (50, 0, 0), None), (4, (35, 0, 0), None), (8, (50, 0, 0), None)],
    'Head': [(1, (-15, 0, 0), None), (8, (-15, 0, 0), None)],
    'Body': [(1, None, None, (1.05, 1.05, 1.05)), (8, None, None, (1.05, 1.05, 1.05))],
})
FBX = r"D:/UnityProjects/Alien Farms/Assets/Art/Models/Animals/Sheep.fbx"
export_fbx(rig, obj, FBX)
print('Sheep tris:', tri_count(obj))
