# Alien Farms - Blender helper library (low-poly game models, palette texture, simple rigs, actions)
import bpy, bmesh, math, os
from mathutils import Matrix, Vector, Euler

GRID = 8          # palette cells per row
TEX = 256         # palette texture size

def clear_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.armatures, bpy.data.actions, bpy.data.materials, bpy.data.images,
                 bpy.data.cameras):
        for b in list(coll):
            coll.remove(b)

def hexcol(h):
    h = h.lstrip('#')
    c = [int(h[i:i+2], 16) / 255.0 for i in (0, 2, 4)]
    return c

class Model:
    def __init__(self, name, palette, bones):
        """palette: dict key->hex. bones: list of (name, head, tail, parent)."""
        self.name = name
        self.keys = list(palette.keys())
        self.palette = palette
        self.bones = bones
        self.bone_names = [b[0] for b in bones]
        self.bm = bmesh.new()
        self.dl = self.bm.verts.layers.deform.verify()
        self.uv = self.bm.loops.layers.uv.verify()

    # ---------- primitives ----------
    def _mat(self, loc, rot, scale):
        return (Matrix.Translation(Vector(loc)) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()
                @ Matrix.Diagonal(Vector(scale + (1,) if len(scale) == 3 else scale)))

    def _tag(self, verts, color, bone, smooth, weights=None):
        verts = list(verts)
        vs = set(verts)
        faces = {f for v in verts for f in v.link_faces if all(x in vs for x in f.verts)}
        ci = self.keys.index(color)
        cx, cy = ci % GRID, ci // GRID
        u, v = (cx + 0.5) / GRID, 1.0 - (cy + 0.5) / GRID
        for f in faces:
            f.smooth = smooth
            for l in f.loops:
                l[self.uv].uv = (u, v)
        for vt in verts:
            if weights:
                for b, w in weights(vt.co).items():
                    vt[self.dl][self.bone_names.index(b)] = w
            else:
                vt[self.dl][self.bone_names.index(bone)] = 1.0
        return faces

    def sphere(self, color, bone, loc, scale, rot=(0, 0, 0), seg=10, rings=6, smooth=True, weights=None):
        r = bmesh.ops.create_uvsphere(self.bm, u_segments=seg, v_segments=rings, radius=0.5,
                                      matrix=self._mat(loc, rot, scale))
        return self._tag(r['verts'], color, bone, smooth, weights)

    def ico(self, color, bone, loc, scale, rot=(0, 0, 0), sub=1, smooth=False, weights=None):
        r = bmesh.ops.create_icosphere(self.bm, subdivisions=sub, radius=0.5, matrix=self._mat(loc, rot, scale))
        return self._tag(r['verts'], color, bone, smooth, weights)

    def box(self, color, bone, loc, scale, rot=(0, 0, 0), smooth=False, weights=None, bevel=0.0):
        r = bmesh.ops.create_cube(self.bm, size=1.0, matrix=self._mat(loc, rot, scale))
        verts = r['verts']
        if bevel > 0:
            edges = list({e for v in verts for e in v.link_edges})
            res = bmesh.ops.bevel(self.bm, geom=verts + edges, offset=bevel, segments=1, affect='EDGES', profile=0.5)
            verts = list({v for f in res['faces'] for v in f.verts} | set(v for v in verts if v.is_valid))
            verts = [v for v in verts if v.is_valid]
        return self._tag(verts, color, bone, smooth, weights)

    def cyl(self, color, bone, loc, scale, rot=(0, 0, 0), seg=8, r1=0.5, r2=0.5, smooth=True, weights=None):
        r = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r1, radius2=r2,
                                  depth=1.0, matrix=self._mat(loc, rot, scale))
        return self._tag(r['verts'], color, bone, smooth, weights)

    def seg_cyl(self, color, bone, a, b, r1, r2, seg=8, smooth=True, weights=None):
        a, b = Vector(a), Vector(b)
        d = b - a
        q = d.to_track_quat('Z', 'Y')
        mat = Matrix.Translation((a + b) / 2) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((1, 1, d.length, 1))
        r = bmesh.ops.create_cone(self.bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r1, radius2=r2,
                                  depth=1.0, matrix=mat)
        return self._tag(r['verts'], color, bone, smooth, weights)

    def seg_ellip(self, color, a, b, radius, upper, lower, seg=10, rings=8, smooth=True, blend=0.18, joint=0.5):
        """Ellipsoid spanning a->b, weights blended from bone upper to lower around `joint` (0..1)."""
        a, b = Vector(a), Vector(b)
        d = b - a
        q = d.to_track_quat('Z', 'Y')
        mat = Matrix.Translation((a + b) / 2) @ q.to_matrix().to_4x4() @ Matrix.Diagonal((radius * 2, radius * 2, d.length, 1))
        r = bmesh.ops.create_uvsphere(self.bm, u_segments=seg, v_segments=rings, radius=0.5, matrix=mat)
        L2 = d.length_squared

        def w(co):
            t = max(0.0, min(1.0, (co - a).dot(d) / L2))
            x = max(0.0, min(1.0, (t - (joint - blend)) / (2 * blend)))
            x = x * x * (3 - 2 * x)
            return {upper: 1.0 - x, lower: x} if 0 < x < 1 else ({upper: 1.0} if x <= 0 else {lower: 1.0})
        return self._tag(r['verts'], color, None, smooth, w)

    def paint(self, faces, color, pred):
        """Recolor faces whose center satisfies pred(Vector)."""
        ci = self.keys.index(color)
        u, v = ((ci % GRID) + 0.5) / GRID, 1.0 - ((ci // GRID) + 0.5) / GRID
        for f in faces:
            if pred(f.calc_center_median()):
                for l in f.loops:
                    l[self.uv].uv = (u, v)

    def mirror(self, fn, color, bone_l, loc, *args, **kw):
        """Builds a part at loc (+X side, bone_l) and its mirror on -X (bone with _L->_R)."""
        fn(color, bone_l, loc, *args, **kw)
        rot = kw.pop('rot', (0, 0, 0))
        loc2 = (-loc[0], loc[1], loc[2])
        rot2 = (rot[0], -rot[1], -rot[2])
        bone_r = bone_l.replace('_L', '_R') if bone_l else bone_l
        fn(color, bone_r, loc2, *args, rot=rot2, **kw)

    # ---------- finish ----------
    def build(self, tex_dir, flat=False):
        bm = self.bm
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0001)
        me = bpy.data.meshes.new(self.name + "_Mesh")
        bm.to_mesh(me)
        bm.free()
        if flat:
            for p in me.polygons:
                p.use_smooth = False
        obj = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(obj)
        for b in self.bone_names:
            obj.vertex_groups.new(name=b)
        # palette texture
        img = bpy.data.images.new("T_" + self.name + "_Palette", TEX, TEX, alpha=False)
        px = [0.0] * (TEX * TEX * 4)
        cell = TEX // GRID
        for i, k in enumerate(self.keys):
            col = hexcol(self.palette[k])
            cx, cy = i % GRID, GRID - 1 - (i // GRID)
            for y in range(cy * cell, (cy + 1) * cell):
                for x in range(cx * cell, (cx + 1) * cell):
                    o = (y * TEX + x) * 4
                    px[o:o + 4] = [col[0], col[1], col[2], 1.0]
        img.pixels = px
        os.makedirs(tex_dir, exist_ok=True)
        img.filepath_raw = os.path.join(tex_dir, "T_" + self.name + "_Palette.png")
        img.file_format = 'PNG'
        img.save()
        mat = bpy.data.materials.new("M_" + self.name)
        mat.use_nodes = True
        nt = mat.node_tree
        bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
        bsdf.inputs['Roughness'].default_value = 0.85
        tn = nt.nodes.new('ShaderNodeTexImage')
        tn.image = img
        tn.interpolation = 'Closest'
        nt.links.new(tn.outputs['Color'], bsdf.inputs['Base Color'])
        me.materials.append(mat)
        # armature
        arm = bpy.data.armatures.new(self.name + "_Rig")
        rig = bpy.data.objects.new(self.name + "_Rig", arm)
        bpy.context.scene.collection.objects.link(rig)
        bpy.context.view_layer.objects.active = rig
        for o in bpy.context.view_layer.objects:
            o.select_set(False)
        rig.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT')
        for name, head, tail, parent in self.bones:
            eb = arm.edit_bones.new(name)
            eb.head, eb.tail = Vector(head), Vector(tail)
            if parent:
                eb.parent = arm.edit_bones[parent]
        bpy.ops.object.mode_set(mode='OBJECT')
        obj.parent = rig
        mod = obj.modifiers.new("Armature", 'ARMATURE')
        mod.object = rig
        for pb in rig.pose.bones:
            pb.rotation_mode = 'XYZ'
        self.obj, self.rig = obj, rig
        return obj, rig

# ---------- animation ----------
def make_action(rig, name, length, keys, loop=True, world=False):
    """keys: {bone: [(frame, rot_deg(x,y,z) or None, loc(x,y,z) or None, scale or None), ...]}
    world=True: rot is an armature-space XYZ euler (deg) and loc an armature-space offset, converted per bone
    (bones must use QUATERNION rotation mode)."""
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    if rig.animation_data is None:
        rig.animation_data_create()
    rig.animation_data.action = act
    for pb in rig.pose.bones:
        pb.rotation_euler = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    for bone, frames in keys.items():
        pb = rig.pose.bones[bone]
        M = rig.data.bones[bone].matrix_local.to_3x3()
        Mi = M.inverted()
        prev_q = None
        for fr in frames:
            f, rot, loc = fr[0], fr[1], fr[2]
            sc = fr[3] if len(fr) > 3 else None
            if rot is not None:
                if world:
                    R = Euler([math.radians(a) for a in rot], 'XYZ').to_matrix()
                    q = (Mi @ R @ M).to_quaternion()
                    if prev_q is not None and q.dot(prev_q) < 0:
                        q.negate()
                    prev_q = q.copy()
                    pb.rotation_quaternion = q
                    pb.keyframe_insert('rotation_quaternion', frame=f)
                else:
                    pb.rotation_euler = [math.radians(a) for a in rot]
                    pb.keyframe_insert('rotation_euler', frame=f)
            if loc is not None:
                pb.location = (Mi @ Vector(loc)) if world else loc
                pb.keyframe_insert('location', frame=f)
            if sc is not None:
                pb.scale = sc
                pb.keyframe_insert('scale', frame=f)
    act.frame_range = (1, length)
    act.use_frame_range = True
    act.use_cyclic = loop
    return act

def cyc(frames_vals, length):
    """helper: list of (frame, value) ensuring last frame == first value for seamless loop."""
    out = list(frames_vals)
    if out[-1][0] != length:
        out.append((length,) + tuple(out[0][1:]))
    return out

def export_fbx(rig, obj, path):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    rig.select_set(True); obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    rig.animation_data.action = None
    for pb in rig.pose.bones:
        pb.rotation_euler = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    # Unity takes the model's default pose from the first exported take, so a rest-pose take sorted first
    # ("0_Bind") keeps the bind pose in the imported prefab. The importer's clip list does not include it.
    bind = make_action(rig, '0_Bind', 2, {pb.name: [(1, (0, 0, 0), (0, 0, 0)), (2, (0, 0, 0), (0, 0, 0))]
                                          for pb in rig.pose.bones},
                       loop=False, world=rig.pose.bones[0].rotation_mode == 'QUATERNION')
    rig.animation_data.action = None
    for pb in rig.pose.bones:
        pb.rotation_euler = (0, 0, 0); pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.scene.frame_set(1)
    bpy.context.view_layer.update()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
                             apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0.0, path_mode='STRIP', mesh_smooth_type='FACE',
                             use_armature_deform_only=True, primary_bone_axis='Y', secondary_bone_axis='X')
    bpy.data.actions.remove(bind)

def tri_count(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)

def frame_view(obj_names=None):
    for area in bpy.context.screen.areas if bpy.context.screen else []:
        if area.type == 'VIEW_3D':
            for sp in area.spaces:
                if sp.type == 'VIEW_3D':
                    sp.shading.type = 'MATERIAL'
                    sp.overlay.show_overlays = True
