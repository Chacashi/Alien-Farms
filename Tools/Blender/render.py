import bpy, math
from mathutils import Vector
def af_render(path, target=(0, 0, 0.25), dist=1.5, yaw=-35, pitch=15, res=(640, 480), frame=None, action=None, rig=None):
    sc = bpy.context.scene
    cam = bpy.data.objects.get('AF_Cam')
    if cam is None:
        cam = bpy.data.objects.new('AF_Cam', bpy.data.cameras.new('AF_Cam'))
        sc.collection.objects.link(cam)
    t = Vector(target)
    y, p = math.radians(yaw), math.radians(pitch)
    off = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p))) * dist
    cam.location = t + off
    cam.rotation_euler = (t - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.lens = 50
    sc.camera = cam
    sc.render.engine = 'BLENDER_WORKBENCH'
    sh = sc.display.shading
    sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = True; sh.show_cavity = False
    sh.background_type = 'VIEWPORT' if hasattr(sh, 'background_type') else None
    sc.render.film_transparent = False
    sc.world.color = (0.18, 0.32, 0.42) if sc.world else None
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'
    if rig is not None:
        rig.animation_data.action = bpy.data.actions[action] if action else None
        if action is None:
            for pb in rig.pose.bones:
                pb.rotation_euler = (0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    if frame:
        sc.frame_set(frame)
    sc.view_settings.view_transform = 'Standard'
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path
