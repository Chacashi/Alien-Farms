# Shared player animations (armature-space rotations). Character faces -Y; +X is its left.
# Thigh/Shin/UpperArm/ForeArm X+: limb end swings back. UpperArm_L Y-: raise left arm sideways.
from af_lib import make_action

def _loop(frames):
    return frames

def build_humanoid_anims(rig, s):
    """s: dict(leg=deg, arm=deg, bob=m, antenna=bool)"""
    leg, arm, bob = s['leg'], s['arm'], s['bob']
    ant = s.get('antenna', False)
    W = dict(world=True)

    def antenna(k, n, amp):
        if not ant:
            return
        h = n // 2 + 1
        k['Antenna_L'] = [(1, (amp, -amp * 0.5, 0), None), (h, (-amp, amp * 0.5, 0), None), (n, (amp, -amp * 0.5, 0), None)]
        k['Antenna_R'] = [(1, (amp, amp * 0.5, 0), None), (h, (-amp, -amp * 0.5, 0), None), (n, (amp, amp * 0.5, 0), None)]

    def run_legs(k, n, a, knee, lean=0.0, bobh=0.0):
        h = n // 2 + 1
        q1, q3 = n // 4 + 1, (3 * n) // 4 + 1
        k['Thigh_L'] = [(1, (-a, 0, 0), None), (h, (a, 0, 0), None), (n, (-a, 0, 0), None)]
        k['Thigh_R'] = [(1, (a, 0, 0), None), (h, (-a, 0, 0), None), (n, (a, 0, 0), None)]
        k['Shin_L'] = [(1, (knee * 0.3, 0, 0), None), (q1, (knee * 0.2, 0, 0), None), (h, (knee, 0, 0), None), (q3, (knee * 0.9, 0, 0), None), (n, (knee * 0.3, 0, 0), None)]
        k['Shin_R'] = [(1, (knee, 0, 0), None), (q1, (knee * 0.9, 0, 0), None), (h, (knee * 0.3, 0, 0), None), (q3, (knee * 0.2, 0, 0), None), (n, (knee, 0, 0), None)]
        k['Hips'] = [(1, (0, 0, 6), (0, 0, 0)), (q1, (0, 0, 0), (0, 0, bobh)), (h, (0, 0, -6), (0, 0, 0)), (q3, (0, 0, 0), (0, 0, bobh)), (n, (0, 0, 6), (0, 0, 0))]
        k['Spine'] = [(1, (lean, 0, -8), None), (h, (lean, 0, 8), None), (n, (lean, 0, -8), None)]

    def swing_arms(k, n, a, bend=25):
        h = n // 2 + 1
        k['UpperArm_L'] = [(1, (a, 0, 0), None), (h, (-a, 0, 0), None), (n, (a, 0, 0), None)]
        k['UpperArm_R'] = [(1, (-a, 0, 0), None), (h, (a, 0, 0), None), (n, (-a, 0, 0), None)]
        k['ForeArm_L'] = [(1, (a * 0.3 - bend, 0, 0), None), (h, (-a * 0.6 - bend, 0, 0), None), (n, (a * 0.3 - bend, 0, 0), None)]
        k['ForeArm_R'] = [(1, (-a * 0.6 - bend, 0, 0), None), (h, (a * 0.3 - bend, 0, 0), None), (n, (-a * 0.6 - bend, 0, 0), None)]

    cx, cy = s.get('carry_up', (-165, -12))
    fx, fy = s.get('carry_fore', (-18, 12))

    def carry_arms(k, n, wob=4):
        h = n // 2 + 1
        k['UpperArm_L'] = [(1, (cx, cy, 0), None), (h, (cx + wob, cy, 0), None), (n, (cx, cy, 0), None)]
        k['UpperArm_R'] = [(1, (cx, -cy, 0), None), (h, (cx + wob, -cy, 0), None), (n, (cx, -cy, 0), None)]
        k['ForeArm_L'] = [(1, (fx, fy, 0), None), (n, (fx, fy, 0), None)]
        k['ForeArm_R'] = [(1, (fx, -fy, 0), None), (n, (fx, -fy, 0), None)]

    # Idle
    k = {'Spine': [(1, (0, 0, 0), None), (24, (-2, 0, 0), None), (48, (0, 0, 0), None)],
         'Head': [(1, (0, 0, 0), None), (16, (3, 0, 4), None), (34, (-2, 0, -4), None), (48, (0, 0, 0), None)],
         'Hips': [(1, None, (0, 0, 0)), (24, None, (0, 0, -bob * 0.4)), (48, None, (0, 0, 0))],
         'UpperArm_L': [(1, (0, 0, 0), None), (24, (0, -4, 0), None), (48, (0, 0, 0), None)],
         'UpperArm_R': [(1, (0, 0, 0), None), (24, (0, 4, 0), None), (48, (0, 0, 0), None)],
         'ForeArm_L': [(1, (-10, 0, 0), None), (48, (-10, 0, 0), None)],
         'ForeArm_R': [(1, (-10, 0, 0), None), (48, (-10, 0, 0), None)]}
    antenna(k, 48, 6)
    make_action(rig, 'Idle', 48, k, **W)
    # Run
    k = {}
    run_legs(k, 16, leg, leg * 1.4, lean=6, bobh=bob)
    swing_arms(k, 16, arm)
    k['Head'] = [(1, (-4, 0, 0), None), (16, (-4, 0, 0), None)]
    antenna(k, 16, 14)
    make_action(rig, 'Run', 16, k, **W)
    # Sprint
    k = {}
    run_legs(k, 12, leg * 1.35, leg * 1.9, lean=16, bobh=bob * 1.5)
    swing_arms(k, 12, arm * 1.5, bend=60)
    k['Head'] = [(1, (-12, 0, 0), None), (12, (-12, 0, 0), None)]
    antenna(k, 12, 25)
    make_action(rig, 'Sprint', 12, k, **W)
    # Carry idle
    k = {'Spine': [(1, (-3, 0, 0), None), (24, (-5, 0, 0), None), (48, (-3, 0, 0), None)],
         'Hips': [(1, None, (0, 0, 0)), (24, None, (0, 0, -bob * 0.6)), (48, None, (0, 0, 0))],
         'Head': [(1, (-6, 0, 0), None), (48, (-6, 0, 0), None)]}
    carry_arms(k, 48)
    antenna(k, 48, 6)
    make_action(rig, 'CarryIdle', 48, k, **W)
    # Carry run
    k = {}
    run_legs(k, 16, leg * 0.85, leg * 1.2, lean=2, bobh=bob)
    carry_arms(k, 16, wob=8)
    k['Head'] = [(1, (-6, 0, 0), None), (16, (-6, 0, 0), None)]
    antenna(k, 16, 14)
    make_action(rig, 'CarryRun', 16, k, **W)
    # Throw (one shot): wind up overhead -> release forward -> recover
    k = {'UpperArm_L': [(1, (cx, cy, 0), None), (5, (cx - 30, cy, 0), None), (8, (-70, -10, 0), None), (14, (-40, -5, 0), None), (20, (0, 0, 0), None)],
         'UpperArm_R': [(1, (cx, -cy, 0), None), (5, (cx - 30, -cy, 0), None), (8, (-70, 10, 0), None), (14, (-40, 5, 0), None), (20, (0, 0, 0), None)],
         'ForeArm_L': [(1, (fx, fy, 0), None), (5, (fx - 27, fy, 0), None), (8, (-5, 0, 0), None), (20, (-10, 0, 0), None)],
         'ForeArm_R': [(1, (fx, -fy, 0), None), (5, (fx - 27, -fy, 0), None), (8, (-5, 0, 0), None), (20, (-10, 0, 0), None)],
         'Spine': [(1, (-3, 0, 0), None), (5, (-16, 0, 0), None), (8, (22, 0, 0), None), (14, (10, 0, 0), None), (20, (0, 0, 0), None)],
         'Thigh_L': [(1, (0, 0, 0), None), (5, (-10, 0, 0), None), (8, (-25, 0, 0), None), (20, (0, 0, 0), None)],
         'Thigh_R': [(1, (0, 0, 0), None), (5, (8, 0, 0), None), (8, (15, 0, 0), None), (20, (0, 0, 0), None)],
         'Shin_R': [(1, (0, 0, 0), None), (8, (20, 0, 0), None), (20, (0, 0, 0), None)],
         'Head': [(1, (-6, 0, 0), None), (5, (-12, 0, 0), None), (8, (8, 0, 0), None), (20, (0, 0, 0), None)]}
    antenna(k, 20, 20)
    make_action(rig, 'Throw', 20, k, loop=False, **W)
    # Tackle (one shot): lunge forward with arms out
    k = {'Spine': [(1, (0, 0, 0), None), (4, (38, 0, 0), None), (12, (34, 0, 0), None), (18, (0, 0, 0), None)],
         'Hips': [(1, None, (0, 0, 0)), (4, None, (0, 0, -bob * 2)), (12, None, (0, 0, -bob * 2)), (18, None, (0, 0, 0))],
         'UpperArm_L': [(1, (0, 0, 0), None), (4, (-95, -20, 0), None), (12, (-90, -20, 0), None), (18, (0, 0, 0), None)],
         'UpperArm_R': [(1, (0, 0, 0), None), (4, (-95, 20, 0), None), (12, (-90, 20, 0), None), (18, (0, 0, 0), None)],
         'ForeArm_L': [(1, (-10, 0, 0), None), (4, (-15, 0, 0), None), (12, (-15, 0, 0), None), (18, (-10, 0, 0), None)],
         'ForeArm_R': [(1, (-10, 0, 0), None), (4, (-15, 0, 0), None), (12, (-15, 0, 0), None), (18, (-10, 0, 0), None)],
         'Thigh_L': [(1, (0, 0, 0), None), (4, (-45, 0, 0), None), (12, (-40, 0, 0), None), (18, (0, 0, 0), None)],
         'Shin_L': [(1, (0, 0, 0), None), (4, (10, 0, 0), None), (18, (0, 0, 0), None)],
         'Thigh_R': [(1, (0, 0, 0), None), (4, (35, 0, 0), None), (12, (30, 0, 0), None), (18, (0, 0, 0), None)],
         'Shin_R': [(1, (0, 0, 0), None), (4, (40, 0, 0), None), (18, (0, 0, 0), None)],
         'Head': [(1, (0, 0, 0), None), (4, (-25, 0, 0), None), (18, (0, 0, 0), None)]}
    antenna(k, 18, 25)
    make_action(rig, 'Tackle', 18, k, loop=False, **W)
    # Stunned (dizzy)
    k = {'Spine': [(1, (0, 10, 0), None), (12, (8, 0, 0), None), (24, (0, -10, 0), None), (36, (-4, 0, 0), None), (48, (0, 10, 0), None)],
         'Head': [(1, (10, 0, 12), None), (12, (0, 14, 0), None), (24, (10, 0, -12), None), (36, (0, -14, 0), None), (48, (10, 0, 12), None)],
         'Hips': [(1, None, (0, 0, -bob * 2)), (24, None, (0, 0, -bob * 2.5)), (48, None, (0, 0, -bob * 2))],
         'Thigh_L': [(1, (-20, -8, 0), None), (48, (-20, -8, 0), None)],
         'Thigh_R': [(1, (-20, 8, 0), None), (48, (-20, 8, 0), None)],
         'Shin_L': [(1, (35, 0, 0), None), (48, (35, 0, 0), None)],
         'Shin_R': [(1, (35, 0, 0), None), (48, (35, 0, 0), None)],
         'UpperArm_L': [(1, (5, -25, 0), None), (24, (-5, -15, 0), None), (48, (5, -25, 0), None)],
         'UpperArm_R': [(1, (-5, 15, 0), None), (24, (5, 25, 0), None), (48, (-5, 15, 0), None)],
         'ForeArm_L': [(1, (0, 0, 0), None), (48, (0, 0, 0), None)],
         'ForeArm_R': [(1, (0, 0, 0), None), (48, (0, 0, 0), None)]}
    antenna(k, 48, 18)
    make_action(rig, 'Stunned', 48, k, **W)
