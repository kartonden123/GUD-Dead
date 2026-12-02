"""Zone Zero BR - shared Blender helpers (Blender 3.6+ / 4.x).

Run from Blender's Text Editor or:
    blender --background --python lib_zz.py
"""
import bpy
import bmesh
import os
import math

TEX_DIR = os.path.join(os.path.dirname(__file__), "..", "UnityProject", "Assets", "_ZoneZero", "Art", "Textures")


# ---------------------------------------------------------------- scene utils
def clean_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scn = bpy.context.scene
    scn.unit_settings.system = 'METRIC'
    scn.unit_settings.scale_length = 1.0


def collection(name):
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    return col


def move_to(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def apply_all_transforms(obj):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def shade_smooth_30(obj):
    """Smooth shading with a 30-degree auto-smooth split (keeps hard edges)."""
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.shade_smooth()
    if hasattr(obj.data, "use_auto_smooth"):        # Blender <= 3.x
        obj.data.use_auto_smooth = True
        obj.data.auto_smooth_angle = math.radians(30)


# ---------------------------------------------------------------- modifiers
def bevel(obj, width=0.004, segments=2, angle=40):
    m = obj.modifiers.new("Bevel", 'BEVEL')
    m.width = width
    m.segments = segments
    m.limit_method = 'ANGLE'
    m.angle_limit = math.radians(angle)
    return m


def subdivision(obj, levels=2, render_levels=3):
    m = obj.modifiers.new("Subdivision", 'SUBSURF')
    m.levels = levels
    m.render_levels = render_levels
    return m


def solidify(obj, thickness=0.01):
    m = obj.modifiers.new("Solidify", 'SOLIDIFY')
    m.thickness = thickness
    return m


def mirror(obj, axis=(True, False, False)):
    m = obj.modifiers.new("Mirror", 'MIRROR')
    m.use_axis = axis
    m.merge_threshold = 0.001
    return m


def displace_noise(obj, strength=0.08, scale=3.0):
    tex = bpy.data.textures.new(obj.name + "_noise", 'CLOUDS')
    tex.noise_scale = 0.4
    m = obj.modifiers.new("Displace", 'DISPLACE')
    m.texture = tex
    m.strength = strength
    m.mid_level = 0.5
    return m


def triangulate(obj):
    m = obj.modifiers.new("Triangulate", 'TRIANGULATE')
    m.min_vertices = 4
    return m


def decimate(obj, ratio=0.5):
    m = obj.modifiers.new("Decimate", 'DECIMATE')
    m.ratio = ratio
    return m


# ---------------------------------------------------------------- materials
def pbr_material(name, tex_name, metallic=0.0, smoothness=0.5):
    """Builds a PBR material from the generated texture set in TEX_DIR."""
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes["Principled BSDF"]
    bsdf.inputs["Metallic"].default_value = metallic
    rough_in = bsdf.inputs["Roughness"]
    rough_in.default_value = 1.0 - smoothness

    def find(suffix):
        p = os.path.join(TEX_DIR, tex_name + suffix)
        return p if os.path.exists(p) else None

    def tex_node(path, colorspace):
        if not path:
            return None
        n = nt.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(path)
        n.image.colorspace_settings.name = colorspace
        return n

    albedo = tex_node(find("_albedo.png"), 'sRGB')
    normal = tex_node(find("_normal.png"), 'Non-Color')
    mask = tex_node(find("_mask.png"), 'Non-Color')

    if albedo:
        nt.links.new(albedo.outputs["Color"], bsdf.inputs["Base Color"])
    if normal:
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nt.links.new(normal.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    if mask:
        sep = nt.nodes.new("ShaderNodeSeparateColor")
        nt.links.new(mask.outputs["Color"], sep.inputs["Color"])
        nt.links.new(sep.outputs["Green"], rough_in)   # G channel = roughness
        nt.links.new(sep.outputs["Red"], bsdf.inputs["Metallic"])
    return mat


# ---------------------------------------------------------------- baking
def bake_normal(hi, lo, res=2048, name=None):
    """Selected-to-active normal map bake: hi-poly detail onto lo-poly UVs.
    Returns the saved PNG path (saved next to TEX_DIR)."""
    name = name or (lo.name + "_normal_baked")
    img = bpy.data.images.new(name, res, res, alpha=False)
    img.colorspace_settings.name = 'Non-Color'

    for o in bpy.context.selected_objects:
        o.select_set(False)
    lo.select_set(True)
    bpy.context.view_layer.objects.active = lo

    mat = lo.active_material or bpy.data.materials.new(lo.name + "_bake")
    lo.active_material = mat
    mat.use_nodes = True
    nt = mat.node_tree
    node = nt.nodes.new("ShaderNodeTexImage")
    node.image = img
    nt.nodes.active = node

    bpy.context.scene.render.engine = 'CYCLES'
    bpy.context.scene.cycles.samples = 16
    bpy.context.scene.render.bake.type = 'NORMALS'
    bpy.context.scene.render.bake.use_selected_to_active = True
    bpy.context.scene.render.bake.max_ray_distance = 0.3
    bpy.context.scene.render.bake.bake_from_multires = False
    bpy.ops.object.bake(type='NORMALS')

    out = os.path.join(TEX_DIR, name + ".png")
    img.filepath_raw = out
    img.file_format = 'PNG'
    img.save()
    return out


# ---------------------------------------------------------------- export
def export_fbx(objs, path):
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, apply_scale_options='FBX_SCALE_ALL',
        object_types={'MESH', 'ARMATURE'}, mesh_smooth_type='FACE',
        add_leaf_bones=False, bake_anim=False, axis_forward='-Z', axis_up='Y')


def export_gltf(objs, path):
    for o in bpy.context.selected_objects:
        o.select_set(False)
    for o in objs:
        o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=path, use_selection=True, export_format='GLB',
                              export_yup=True, export_apply=True)
