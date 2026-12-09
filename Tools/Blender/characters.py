import os, sys, importlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"D:/UnityProjects/Alien Farms/Tools/Blender")
import af_lib; importlib.reload(af_lib)
import humanoid_anims; importlib.reload(humanoid_anims)
from af_lib import *
from humanoid_anims import build_humanoid_anims

TEX_DIR = r"D:/UnityProjects/Alien Farms/Assets/Art/Textures/Characters"
OUT = r"D:/UnityProjects/Alien Farms/Assets/Art/Models/Characters/"

def humanoid_bones(hip, neck, head_top, sh, el, wr, hp, kn, an, extra=()):
    b = [('Root', (0, 0, 0), (0, 0, 0.2), None),
         ('Hips', (0, 0, hip), (0, 0, hip + 0.15), 'Root'),
         ('Spine', (0, 0, hip + 0.15), (0, 0, neck), 'Hips'),
         ('Head', (0, 0, neck), (0, 0, head_top), 'Spine')]
    for side, sx in (('L', 1), ('R', -1)):
        S = (sx * sh[0], sh[1], sh[2]); E = (sx * el[0], el[1], el[2]); W = (sx * wr[0], wr[1], wr[2])
        H = (sx * hp[0], hp[1], hp[2]); K = (sx * kn[0], kn[1], kn[2]); A = (sx * an[0], an[1], an[2])
        b += [('UpperArm_' + side, S, E, 'Spine'), ('ForeArm_' + side, E, W, 'UpperArm_' + side),
              ('Thigh_' + side, H, K, 'Hips'), ('Shin_' + side, K, A, 'Thigh_' + side)]
    return b + list(extra)

def finish(m, name, anim):
    obj, rig = m.build(TEX_DIR)
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    build_humanoid_anims(rig, anim)
    export_fbx(rig, obj, OUT + name + ".fbx")
    print(name, 'tris:', tri_count(obj))
    return obj, rig

# ------------------------------------------------------------------ Zambblarp (alien)
def build_alien():
    clear_scene()
    pal = {'green': '#5CCF63', 'green_dk': '#3E9F4E', 'green_lt': '#9BE59A', 'eye': '#12141C', 'shine': '#FFFFFF',
           'pink': '#F27BB8', 'blue': '#3D4FD8', 'yellow': '#F4E04D', 'mouth': '#2A5E33'}
    sh, el, wr = (0.30, 0, 0.90), (0.42, -0.02, 0.70), (0.50, -0.04, 0.50)
    hp, kn, an = (0.19, 0, 0.42), (0.20, 0, 0.24), (0.21, 0, 0.07)
    extra = [('Antenna_L', (0.20, 0.02, 1.92), (0.40, 0.02, 2.22), 'Head'),
             ('Antenna_R', (-0.20, 0.02, 1.92), (-0.40, 0.02, 2.22), 'Head')]
    m = Model('Zambblarp', pal, humanoid_bones(0.42, 0.98, 1.7, sh, el, wr, hp, kn, an, extra))
    # head (big round) + eyes
    m.sphere('green', 'Head', (0, 0, 1.44), (1.24, 1.12, 1.08), seg=16, rings=10)
    m.mirror(m.sphere, 'eye', 'Head', (0.235, -0.475, 1.40), (0.34, 0.15, 0.46), rot=(8, 0, 28), seg=12, rings=8)
    m.mirror(m.sphere, 'shine', 'Head', (0.285, -0.56, 1.50), (0.10, 0.04, 0.11), rot=(8, 0, 28), seg=6, rings=4)
    m.mirror(m.sphere, 'shine', 'Head', (0.20, -0.56, 1.30), (0.045, 0.03, 0.05), rot=(8, 0, 28), seg=5, rings=3)
    m.sphere('mouth', 'Head', (0, -0.535, 1.16), (0.10, 0.03, 0.035), seg=6, rings=3)
    for p, s in (((0.36, 0.18, 1.82), 0.13), ((-0.42, 0.25, 1.62), 0.10), ((0.12, 0.42, 1.70), 0.11), ((-0.15, 0.36, 1.92), 0.08)):
        m.sphere('green_dk', 'Head', p, (s, s, s * 0.5), rot=(0, 0, 0), seg=6, rings=4)
    # antennae
    m.seg_cyl('green', 'Antenna_L', (0.18, 0.02, 1.86), (0.40, 0.02, 2.20), 0.035, 0.03, seg=6)
    m.seg_cyl('green', 'Antenna_R', (-0.18, 0.02, 1.86), (-0.40, 0.02, 2.20), 0.035, 0.03, seg=6)
    m.sphere('blue', 'Antenna_L', (0.42, 0.02, 2.27), (0.21, 0.21, 0.21), seg=10, rings=6)
    m.sphere('pink', 'Antenna_R', (-0.42, 0.02, 2.27), (0.21, 0.21, 0.21), seg=10, rings=6)
    m.sphere('green', 'Antenna_L', (0.415, 0.02, 2.20), (0.2, 0.2, 0.13), seg=10, rings=5)
    m.sphere('green', 'Antenna_R', (-0.415, 0.02, 2.20), (0.2, 0.2, 0.13), seg=10, rings=5)
    # body
    m.sphere('green', 'Spine', (0, 0, 0.70), (0.70, 0.62, 0.72), seg=12, rings=8)
    m.sphere('green_lt', 'Spine', (0, -0.215, 0.66), (0.40, 0.22, 0.44), seg=10, rings=6)
    # arms (bendy) + hands
    for sx, s in ((1, 'L'), (-1, 'R')):
        m.seg_ellip('green', (sx * 0.27, 0, 0.94), (sx * 0.50, -0.04, 0.50), 0.10, 'UpperArm_' + s, 'ForeArm_' + s, seg=8, rings=8)
        m.sphere('green', 'ForeArm_' + s, (sx * 0.52, -0.05, 0.46), (0.17, 0.17, 0.17), seg=8, rings=6)
        m.seg_ellip('green', (sx * 0.19, 0, 0.50), (sx * 0.21, 0, 0.08), 0.14, 'Thigh_' + s, 'Shin_' + s, seg=8, rings=8)
        m.sphere('green', 'Shin_' + s, (sx * 0.22, -0.07, 0.08), (0.28, 0.38, 0.17), seg=10, rings=6)
        m.sphere('yellow', 'Shin_' + s, (sx * 0.26, -0.20, 0.12), (0.07, 0.05, 0.06), seg=6, rings=4)
    return finish(m, 'Zambblarp', dict(leg=32, arm=35, bob=0.05, antenna=True, carry_up=(0, -95), carry_fore=(0, -45)))

# ------------------------------------------------------------------ Samuel (farmer)
def build_farmer():
    clear_scene()
    pal = {'skin': '#F0B28C', 'skin_sh': '#DD9670', 'beard': '#6A3D22', 'shirt': '#F3F0E8', 'shirt_sh': '#D7D1C6',
           'pants': '#7B5333', 'pants_dk': '#5F3F26', 'susp': '#4F331F', 'belt': '#3A2616', 'buckle': '#E2B94B',
           'boot': '#4A2D1D', 'sole': '#2A1A12', 'straw': '#E9C46C', 'straw_dk': '#C9993F', 'band': '#8C3A2A',
           'eye': '#1A1A20', 'white': '#FFFFFF', 'button': '#BFAF95'}
    sh, el, wr = (0.34, 0, 1.62), (0.50, 0, 1.33), (0.60, -0.02, 1.05)
    hp, kn, an = (0.16, 0, 1.0), (0.17, 0, 0.58), (0.18, 0, 0.14)
    m = Model('Samuel', pal, humanoid_bones(1.0, 1.76, 2.3, sh, el, wr, hp, kn, an))
    # legs + boots
    for sx, s in ((1, 'L'), (-1, 'R')):
        m.seg_cyl('pants', 'Thigh_' + s, (sx * 0.16, 0, 1.04), (sx * 0.17, 0, 0.60), 0.13, 0.115, seg=8)
        m.sphere('pants', 'Shin_' + s, (sx * 0.17, 0, 0.58), (0.23, 0.23, 0.2), seg=8, rings=5)
        m.seg_cyl('pants', 'Shin_' + s, (sx * 0.17, 0, 0.58), (sx * 0.18, 0, 0.22), 0.115, 0.125, seg=8)
        m.box('boot', 'Shin_' + s, (sx * 0.18, -0.05, 0.14), (0.24, 0.36, 0.22), bevel=0.05)
        m.box('boot', 'Shin_' + s, (sx * 0.18, 0, 0.30), (0.24, 0.24, 0.16), bevel=0.04)
        m.box('sole', 'Shin_' + s, (sx * 0.18, -0.05, 0.025), (0.25, 0.37, 0.05))
    # pelvis + torso
    m.box('pants', 'Hips', (0, 0, 1.03), (0.56, 0.34, 0.24), bevel=0.06)
    m.seg_cyl('shirt', 'Spine', (0, 0, 1.12), (0, 0, 1.68), 0.27, 0.30, seg=10)
    m.sphere('shirt', 'Spine', (0, 0, 1.64), (0.66, 0.44, 0.20), seg=10, rings=5)
    m.seg_cyl('belt', 'Hips', (0, 0, 1.08), (0, 0, 1.17), 0.285, 0.285, seg=10)
    m.box('buckle', 'Hips', (0, -0.285, 1.125), (0.10, 0.03, 0.08))
    for sx in (1, -1):
        m.box('susp', 'Spine', (sx * 0.13, -0.27, 1.40), (0.07, 0.025, 0.52), rot=(-5, 0, sx * -6))
        m.box('susp', 'Spine', (sx * 0.13, 0.27, 1.40), (0.07, 0.025, 0.52), rot=(5, 0, sx * 6))
        m.box('susp', 'Spine', (sx * 0.155, 0, 1.725), (0.07, 0.42, 0.03))
        m.box('button', 'Spine', (sx * 0.13, -0.295, 1.20), (0.05, 0.02, 0.05))
    for z in (1.30, 1.42, 1.54):
        m.sphere('button', 'Spine', (0, -0.29, z), (0.03, 0.02, 0.03), seg=5, rings=3)
    # arms
    for sx, s in ((1, 'L'), (-1, 'R')):
        m.sphere('shirt', 'UpperArm_' + s, (sx * 0.34, 0, 1.62), (0.24, 0.24, 0.24), seg=8, rings=6)
        m.seg_cyl('shirt', 'UpperArm_' + s, (sx * 0.34, 0, 1.62), (sx * 0.49, 0, 1.36), 0.10, 0.095, seg=8)
        m.seg_cyl('shirt_sh', 'UpperArm_' + s, (sx * 0.475, 0, 1.39), (sx * 0.505, 0, 1.33), 0.11, 0.11, seg=8)
        m.seg_cyl('skin', 'ForeArm_' + s, (sx * 0.50, 0, 1.33), (sx * 0.60, -0.02, 1.07), 0.08, 0.07, seg=8)
        m.sphere('skin', 'ForeArm_' + s, (sx * 0.62, -0.03, 1.0), (0.16, 0.14, 0.17), seg=8, rings=6)
        m.sphere('skin', 'ForeArm_' + s, (sx * 0.58, -0.08, 1.04), (0.06, 0.06, 0.08), rot=(0, 0, 0), seg=6, rings=4)
    # neck + head
    m.seg_cyl('skin', 'Head', (0, 0, 1.70), (0, 0, 1.84), 0.085, 0.085, seg=8)
    m.sphere('skin', 'Head', (0, -0.01, 1.98), (0.42, 0.42, 0.46), seg=12, rings=8)
    m.sphere('beard', 'Head', (0, 0.045, 2.02), (0.45, 0.42, 0.42), seg=12, rings=8)
    m.sphere('beard', 'Head', (0, -0.075, 1.87), (0.40, 0.33, 0.30), seg=10, rings=6)
    m.sphere('beard', 'Head', (0, -0.205, 1.94), (0.24, 0.07, 0.07), seg=8, rings=4)
    m.sphere('skin_sh', 'Head', (0, -0.225, 2.00), (0.09, 0.08, 0.09), seg=6, rings=4)
    m.mirror(m.sphere, 'eye', 'Head', (0.08, -0.20, 2.07), (0.045, 0.03, 0.06), seg=6, rings=4)
    m.mirror(m.sphere, 'white', 'Head', (0.088, -0.214, 2.085), (0.014, 0.008, 0.016), seg=4, rings=3)
    m.mirror(m.box, 'beard', 'Head', (0.09, -0.205, 2.13), (0.10, 0.03, 0.03), rot=(0, 10, 0))
    m.mirror(m.sphere, 'skin', 'Head', (0.21, 0, 2.0), (0.07, 0.05, 0.10), seg=6, rings=4)
    # straw hat
    m.cyl('straw', 'Head', (0, 0, 2.16), (1.0, 1.0, 0.035), seg=14, r1=0.5, r2=0.48, smooth=False)
    m.cyl('straw_dk', 'Head', (0, 0, 2.135), (0.96, 0.96, 0.02), seg=14, r1=0.5, r2=0.5, smooth=False)
    m.cyl('straw', 'Head', (0, 0, 2.28), (0.46, 0.46, 0.22), seg=12, r1=0.5, r2=0.42, smooth=False)
    m.cyl('band', 'Head', (0, 0, 2.21), (0.47, 0.47, 0.07), seg=12, r1=0.5, r2=0.49, smooth=False)
    m.cyl('straw_dk', 'Head', (0, 0, 2.395), (0.38, 0.38, 0.015), seg=12, smooth=False)
    return finish(m, 'Samuel', dict(leg=30, arm=32, bob=0.06))
