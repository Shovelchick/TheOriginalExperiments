"""Renders the Fancy-mode fighter sprites with Blender and the MPFB add-on.

Usage:
  Blender -b --addons bl_ext.user_default.mpfb --python render_sprites.py -- <poses.json> <out-dir> [ids] [limit]

poses.json comes from `dotnet run --project SuperFightingFight -- --export-poses poses.json`.
Needs the MakeHuman system assets, system clothes materials and system hair materials packs (CC0).
"""

import json
import math
import os
import sys

import importlib

import bmesh
import bpy
from mathutils import Matrix, Vector


def _find_mpfb():
    for candidate in ("bl_ext.blender_org.mpfb", "bl_ext.user_default.mpfb", "mpfb"):
        try:
            importlib.import_module(candidate)
            return candidate
        except ModuleNotFoundError:
            continue
    raise ModuleNotFoundError(
        "MPFB is not installed or enabled. Expected one of: bl_ext.blender_org.mpfb, bl_ext.user_default.mpfb, mpfb."
    )


MPFB_MODULE = _find_mpfb()
HumanService = importlib.import_module(f"{MPFB_MODULE}.services.humanservice").HumanService
LocationService = importlib.import_module(f"{MPFB_MODULE}.services.locationservice").LocationService
TargetService = importlib.import_module(f"{MPFB_MODULE}.services.targetservice").TargetService

# Picture window in pose units, and its size in pixels.
WINDOW_MIN_X, WINDOW_MIN_Y, WINDOW_SIZE, PIXELS = -160.0, -40.0, 320.0, 560
YAW = math.radians(28)

DATA = LocationService.get_user_data()


def rgb(r, g, b):
    def linear(c):
        c /= 255
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (linear(r), linear(g), linear(b), 1.0)


def fighter(gender, muscle, weight, height, race, skin, hair=None, hair_tint=None, clothes=(), brows="eyebrow001",
            age=0.5, skin_tint=None, body=None, extras=(), bare=False, plain=False):
    return dict(gender=gender, muscle=muscle, weight=weight, height=height, race=race, skin=skin, hair=hair,
                hair_tint=hair_tint, clothes=clothes, brows=brows, age=age, skin_tint=skin_tint, body=body, extras=extras, bare=bare, plain=plain)


# Clothes entries are (asset, tint); a None tint keeps the asset's own colours.
FIGHTERS = {
    "kaito": fighter(1, 0.8, 0.5, 0.55, "asian", "young_asian_male", "short02", rgb(48, 32, 28),
                     [("male_casualsuit06", [rgb(238, 238, 244), rgb(40, 52, 110)])], extras=("headband", "belt_black")),
    "marisol": fighter(0, 0.75, 0.45, 0.55, "african", "young_african_female", "ponytail01", rgb(36, 24, 22),
                       [("female_sportsuit01", [rgb(255, 196, 30), rgb(20, 150, 100)])], extras=("belt_pink",)),
    "bruno": fighter(1, 1.0, 1.0, 0.85, "caucasian", "middleage_caucasian_male", None, None,
                     [("male_casualsuit05", rgb(190, 32, 40)), ("shoes04", rgb(220, 180, 60))], "eyebrow003", age=0.65, extras=("beard", "belt_gold"), bare=True),
    "meilin": fighter(0, 0.6, 0.45, 0.45, "asian", "young_asian_female", "bob02", rgb(24, 20, 30),
                      [("female_elegantsuit01", [rgb(30, 130, 220), rgb(240, 240, 246)]), ("shoes01", rgb(40, 40, 48))], extras=("buns", "belt_red"), plain=True),
    "dmitri": fighter(1, 0.95, 0.65, 0.7, "caucasian", "young_caucasian_male", "short04", rgb(214, 190, 120),
                      [("male_worksuit01", [rgb(92, 122, 70), rgb(84, 92, 58)]), ("shoes03", rgb(40, 34, 30))], "eyebrow002", extras=("belt_black",)),
    "nyx": fighter(0, 0.55, 0.4, 0.62, "caucasian", "young_caucasian_female2", "long01", rgb(200, 204, 236),
                   [("female_casualsuit01", [rgb(130, 24, 70), rgb(36, 22, 46)]), ("shoes05", rgb(40, 28, 40))], "eyebrow006",
                   skin_tint=rgb(238, 232, 250), extras=("wings",)),
    "fenris": fighter(1, 1.0, 0.7, 0.75, "caucasian", "young_caucasian_male2", None, None,
                      [("male_casualsuit03", rgb(120, 92, 66))], body="fur", extras=("wolf", "belt_gold"), bare=True),
    "khepri": fighter(1, 0.7, 0.35, 0.75, "african", "old_african_male", None, None, [], body="wraps", extras=("headdress", "collar", "belt_gold", "loincloth")),
    "volt": fighter(1, 0.85, 0.55, 0.62, "caucasian", "young_caucasian_male", None, None, [], body="metal", extras=("visor",)),
    "shira": fighter(0, 0.4, 0.4, 0.5, "asian", "young_asian_female", "long01", rgb(34, 44, 80),
                     [("female_elegantsuit01", rgb(236, 244, 255))], "eyebrow008", skin_tint=rgb(232, 240, 255), extras=("kimono",), plain=True),
}


def find(kind, name, extension):
    folder = os.path.join(DATA, kind, name)
    files = sorted(f for f in os.listdir(folder) if f.endswith(extension))
    exact = [f for f in files if f == name + extension]
    return os.path.join(folder, (exact or files)[0])


def set_input(shader, name, value):
    if name in shader.inputs:
        shader.inputs[name].default_value = value


def material(name, color, roughness=0.6, metallic=0.0, emission=0.0, subsurface=0.0, sheen=0.0, coat=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    shader = mat.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = color
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    set_input(shader, "Subsurface Weight", subsurface)
    set_input(shader, "Subsurface Scale", 0.015)
    set_input(shader, "Sheen Weight", sheen)
    set_input(shader, "Coat Weight", coat)
    if emission:
        set_input(shader, "Emission Color", color)
        set_input(shader, "Emission Strength", emission)
    return mat


def enhance_skin(obj):
    """Adds subtle subsurface scattering and realistic oil sheen to human skin materials."""
    for slot in obj.material_slots:
        if not slot.material or not slot.material.use_nodes:
            continue
        for node in slot.material.node_tree.nodes:
            if node.type == "BSDF_PRINCIPLED":
                set_input(node, "Subsurface Weight", 0.18)
                set_input(node, "Subsurface Scale", 0.012)
                if not node.inputs["Roughness"].is_linked:
                    node.inputs["Roughness"].default_value = 0.42
                set_input(node, "Coat Weight", 0.08)
                set_input(node, "Coat Roughness", 0.35)


def enhance_cloth(obj):
    """Gives fabric realistic matte roughness and micro-sheen."""
    for slot in obj.material_slots:
        if not slot.material or not slot.material.use_nodes:
            continue
        for node in slot.material.node_tree.nodes:
            if node.type == "BSDF_PRINCIPLED":
                set_input(node, "Sheen Weight", 0.25)
                if not node.inputs["Roughness"].is_linked:
                    node.inputs["Roughness"].default_value = 0.84


def patterned(name, dark, light, scale, stripes, roughness=0.8, metallic=0.0, bump_strength=0.45,
              low_pos=0.32, high_pos=0.68, sheen=0.0):
    """Two-tone procedural surface: bands for bandages and plating, noise for fur."""
    mat = material(name, light, roughness, metallic, sheen=sheen)
    tree = mat.node_tree
    coords = tree.nodes.new("ShaderNodeTexCoord")
    mapping = tree.nodes.new("ShaderNodeMapping")
    tree.links.new(coords.outputs["Object"], mapping.inputs["Vector"])
    if stripes:
        texture = tree.nodes.new("ShaderNodeTexWave")
        texture.bands_direction = "Z"
        texture.inputs["Distortion"].default_value = 2.6 if metallic else 3.2
        texture.inputs["Detail"].default_value = 4.0
    else:
        texture = tree.nodes.new("ShaderNodeTexNoise")
        mapping.inputs["Scale"].default_value = (1.0, 1.0, 0.35)
        texture.inputs["Detail"].default_value = 10.0
        texture.inputs["Roughness"].default_value = 0.65
    texture.inputs["Scale"].default_value = scale
    tree.links.new(mapping.outputs["Vector"], texture.inputs["Vector"])
    ramp = tree.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position, ramp.color_ramp.elements[0].color = low_pos, dark
    ramp.color_ramp.elements[1].position, ramp.color_ramp.elements[1].color = high_pos, light
    tree.links.new(texture.outputs["Fac"], ramp.inputs["Fac"])
    shader = tree.nodes["Principled BSDF"]
    tree.links.new(ramp.outputs["Color"], shader.inputs["Base Color"])
    bump = tree.nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = bump_strength
    bump.inputs["Distance"].default_value = 0.008
    tree.links.new(texture.outputs["Fac"], bump.inputs["Height"])
    tree.links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat


def recolor(obj, color, keep_shading=True, lower=None, plain=False):
    """Multiplies a desaturated copy of each material's texture by a colour, preserving folds and seams.

    With `lower`, vertices tagged "lower" (below the waist at rest) get that colour instead.
    """
    for slot in obj.material_slots:
        if not slot.material or not slot.material.use_nodes:
            continue
        tree = slot.material.node_tree
        targets = [(link.from_socket, link.to_socket) for link in list(tree.links)
                   if link.from_node.type == "TEX_IMAGE" and link.from_socket.name == "Color" and link.to_node.type != "NORMAL_MAP"
                   and link.from_node.image and "normal" not in link.from_node.image.name.lower()
                   and "bump" not in link.from_node.image.name.lower()]
        for source, target in targets:
            grey = tree.nodes.new("ShaderNodeHueSaturation")
            grey.inputs["Saturation"].default_value = 0.0 if keep_shading else 1.0
            # Keep shading natural so white fabrics hold crisp folds instead of clipping flat.
            grey.inputs["Value"].default_value = 1.18 if keep_shading else 1.0
            mix = tree.nodes.new("ShaderNodeMix")
            mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
            mix.inputs[0].default_value = 1.0
            mix.inputs[7].default_value = color
            if lower:
                tag = tree.nodes.new("ShaderNodeAttribute")
                tag.attribute_name = "lower"
                pick = tree.nodes.new("ShaderNodeMix")
                pick.data_type = "RGBA"
                pick.inputs[6].default_value, pick.inputs[7].default_value = color, lower
                tree.links.new(tag.outputs["Fac"], pick.inputs[0])
                tree.links.new(pick.outputs[2], mix.inputs[7])
            tree.links.new(source, grey.inputs["Color"])
            if plain:
                mix.inputs[6].default_value = (1.0, 1.0, 1.0, 1.0)
            else:
                tree.links.new(grey.outputs["Color"], mix.inputs[6])
            tree.links.new(mix.outputs[2], target)
        if not targets:
            for node in tree.nodes:
                if node.type == "BSDF_PRINCIPLED" and not node.inputs["Base Color"].is_linked:
                    node.inputs["Base Color"].default_value = color


def tag_lower(obj, waist):
    attribute = obj.data.attributes.new("lower", "FLOAT", "POINT")
    for vertex in obj.data.vertices:
        attribute.data[vertex.index].value = 1.0 if (obj.matrix_world @ vertex.co).z < waist else 0.0


def strip_above(obj, waist):
    """Removes a garment's upper half, leaving trousers."""
    mesh = bmesh.new()
    mesh.from_mesh(obj.data)
    bmesh.ops.delete(mesh, geom=[v for v in mesh.verts if (obj.matrix_world @ v.co).z > waist], context="VERTS")
    mesh.to_mesh(obj.data)
    mesh.free()


def asset(base, kind, name, asset_type, tint=None, waist=None, bare=False, plain=False):
    before = set(bpy.data.objects)
    HumanService.add_mhclo_asset(find(kind, name, ".mhclo"), base, asset_type=asset_type, subdiv_levels=1,
                                 material_type="GAMEENGINE" if asset_type == "Clothes" else "MAKESKIN")
    added = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    for obj in added:
        top, bottom = tint if isinstance(tint, list) else (tint, None)
        if bare and waist:
            strip_above(obj, waist)
        if bottom and waist:
            tag_lower(obj, waist)
        if top:
            recolor(obj, top, lower=bottom, plain=plain)
        if asset_type == "Clothes" and not name.startswith("shoes"):
            enhance_cloth(obj)
    return added


def build(spec):
    macros = TargetService.get_default_macro_info_dict()
    macros.update(gender=spec["gender"], muscle=spec["muscle"], weight=spec["weight"], height=spec["height"], age=spec["age"],
                  proportions=1.0)
    macros["race"] = {key: 1.0 if key == spec["race"] else 0.0 for key in ("asian", "caucasian", "african")}
    base = HumanService.create_human(macro_detail_dict=macros)
    rig = HumanService.add_builtin_rig(base, "game_engine")
    HumanService.set_character_skin(find("skins", spec["skin"], ".mhmat"), base, skin_type="GAMEENGINE")
    if spec["skin_tint"]:
        recolor(base, spec["skin_tint"], keep_shading=False)
    if spec["body"]:
        surface = {
            "fur": lambda: patterned("fur", rgb(76, 70, 74), rgb(156, 148, 150), 55, False,
                                     roughness=0.95, bump_strength=0.55, low_pos=0.25, high_pos=0.78, sheen=0.35),
            "wraps": lambda: patterned("wraps", rgb(176, 158, 126), rgb(228, 218, 192), 18, True,
                                       roughness=0.92, bump_strength=0.50, low_pos=0.28, high_pos=0.58, sheen=0.30),
            "metal": lambda: patterned("metal", rgb(110, 122, 138), rgb(196, 204, 214), 4.2, True,
                                       roughness=0.28, metallic=0.88, bump_strength=0.22, low_pos=0.06, high_pos=0.14),
        }[spec["body"]]()
        base.data.materials.clear()
        base.data.materials.append(surface)
    else:
        enhance_skin(base)

    asset(base, "eyes", "low-poly", "Eyes") if os.path.exists(os.path.join(DATA, "eyes", "low-poly")) else None
    if spec["body"] not in ("fur", "metal"):
        asset(base, "eyebrows", spec["brows"], "Eyebrows", spec["hair_tint"])
    if spec["hair"]:
        asset(base, "hair", spec["hair"], "Hair", spec["hair_tint"])
    waist = rig.data.bones["pelvis"].head_local.z + 0.09
    for name, tint in spec["clothes"]:
        asset(base, "clothes", name, "Clothes", tint, None if name.startswith("shoes") else waist, spec["bare"], spec["plain"] and not name.startswith("shoes"))
    if spec["bare"]:
        # Show the chest again, but keep skin hidden under the trousers so it cannot poke through.
        above = [i for i, co in enumerate(shaped(base)) if co.z > waist - 0.02]
        for modifier in base.modifiers:
            if modifier.type == "MASK" and modifier.name != "Hide helpers":
                base.vertex_groups[modifier.vertex_group].remove(above)
    return base, rig


def shaped(base):
    """The body's rest vertices with the build sliders applied (they are stored as shape keys)."""
    key = base.shape_key_add(name="probe", from_mix=True)
    coords = [point.co.copy() for point in key.data]
    base.shape_key_remove(key)
    return coords


def add_mesh(name, verts, faces, mat, smooth=True, subdiv=0):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(mat)
    for polygon in mesh.polygons:
        polygon.use_smooth = smooth
    if subdiv > 0:
        mod = obj.modifiers.new("subdiv", "SUBSURF")
        mod.levels = mod.render_levels = subdiv
    return obj


def attach(obj, rig, bone):
    """Fixes an object, built in rest-pose armature space, to a bone."""
    world = obj.matrix_world.copy()
    pose_bone = rig.pose.bones[bone]
    obj.parent, obj.parent_type, obj.parent_bone = rig, "BONE", bone
    obj.matrix_parent_inverse = (rig.matrix_world @ pose_bone.matrix @ Matrix.Translation((0, pose_bone.length, 0))).inverted()
    obj.matrix_world = world


def ball(center, scale, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, location=center)
    obj = bpy.context.object
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return obj


def cone(start, end, r0, r1, mat, flat=1.0):
    direction = Vector(end) - Vector(start)
    bpy.ops.mesh.primitive_cone_add(vertices=28, radius1=r0, radius2=r1, depth=direction.length, location=(Vector(start) + Vector(end)) / 2)
    obj = bpy.context.object
    obj.scale.x = flat
    obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    obj.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return obj


def extras(spec, base, rig):
    bones = rig.data.bones
    skull = bones["head"].head_local
    group = base.vertex_groups["body"].index
    coords = shaped(base)
    surface = [coords[v.index] for v in base.data.vertices if any(g.group == group for g in v.groups)]
    top = max((co.z for co in surface if co.z > skull.z and abs(co.x) < 0.15), default=skull.z + 0.2)
    size = (top - skull.z) / 0.2
    center = Vector((0, skull.y - 0.02 * size, top - 0.11 * size))

    def at(x, forward, up):
        return center + Vector((x, -forward, up)) * size

    def put(obj, bone="head"):
        bpy.context.view_layer.update()
        attach(obj, rig, bone)

    for extra in spec["extras"]:
        if extra == "headband":
            red = material("band", rgb(206, 36, 36), 0.85, sheen=0.35)
            bpy.ops.mesh.primitive_torus_add(major_radius=0.106 * size, minor_radius=0.012 * size, location=at(0, 0, 0.036))
            band = bpy.context.object
            band.scale = (0.91, 1.10, 1.45)
            band.data.materials.append(red)
            bpy.ops.object.shade_smooth()
            put(band)
            put(cone(at(0, -0.1, 0.036), at(0.04, -0.25, -0.03), 0.016 * size, 0.007 * size, red, 0.45))
            put(cone(at(0, -0.1, 0.036), at(-0.03, -0.22, -0.10), 0.016 * size, 0.007 * size, red, 0.45))
        elif extra.startswith("belt_"):
            colour = {"black": rgb(26, 22, 26), "pink": rgb(230, 68, 126), "gold": rgb(218, 174, 52), "red": rgb(206, 42, 50)}[extra[5:]]
            is_gold = extra == "belt_gold"
            cloth = material(extra, colour, 0.30 if is_gold else 0.84, 0.86 if is_gold else 0.0, sheen=0.0 if is_gold else 0.28)
            hip = bones["pelvis"].head_local
            waist = hip.z + 0.09
            ring = [co for co in surface if abs(co.z - waist) < 0.02 and abs(co.x) < 0.24]
            width = max(abs(co.x) for co in ring)
            depth = [co.y for co in ring]
            bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=1, depth=0.058, location=(0, (max(depth) + min(depth)) / 2, waist), end_fill_type="NOTHING")
            belt = bpy.context.object
            belt.scale = (width + 0.012, (max(depth) - min(depth)) / 2 + 0.014, 1)
            belt.data.materials.append(cloth)
            bpy.ops.object.shade_smooth()
            put(belt, "pelvis")
            front = min(depth) - 0.018
            for side in (-1, 1):
                put(cone(Vector((0.018 * side, front, waist)), Vector((0.062 * side, front - 0.018, waist - 0.22)), 0.026, 0.018, cloth, 0.35), "pelvis")
        elif extra == "buns":
            black = material("bunhair", rgb(20, 16, 26), 0.42, sheen=0.2)
            gold = material("pin", rgb(224, 178, 52), 0.26, 0.92)
            for side in (-1, 1):
                put(ball(at(0.08 * side, -0.03, 0.1), (0.05 * size,) * 3, black))
                put(cone(at(0.08 * side, -0.03, 0.1), at(0.17 * side, -0.07, 0.14), 0.006, 0.004, gold))
        elif extra == "collar":
            gold = material("collar", rgb(218, 174, 52), 0.26, 0.92)
            neck = bones["neck_01"].head_local
            put(cone(neck + Vector((0, 0, -0.095)), neck + Vector((0, 0, 0.015)), 0.185, 0.065, gold, 1.0), "spine_03")
        elif extra == "loincloth":
            blue = material("cloth", rgb(28, 88, 124), 0.88, sheen=0.32)
            hip = bones["pelvis"].head_local
            for y in (-0.115, 0.115):
                sign = -1 if y < 0 else 1
                verts = [
                    Vector((-0.075, y, hip.z + 0.075)),
                    Vector((0.075, y, hip.z + 0.075)),
                    Vector((0.088, y + (0.015 * sign), hip.z - 0.16)),
                    Vector((-0.088, y + (0.015 * sign), hip.z - 0.16)),
                    Vector((0.098, y + (0.025 * sign), hip.z - 0.40)),
                    Vector((-0.098, y + (0.025 * sign), hip.z - 0.40)),
                ]
                faces = [(0, 1, 2, 3), (3, 2, 4, 5)]
                put(add_mesh("loincloth", verts, faces, blue, smooth=True, subdiv=2), "pelvis")
        elif extra == "beard":
            hair = patterned("beard", rgb(48, 28, 16), rgb(118, 74, 42), 75, False, roughness=0.92, bump_strength=0.4, sheen=0.25)
            # Seat the beard snugly under the chin/jawline and keep the mustache subtle above the upper lip.
            put(ball(at(0, 0.062, -0.118), (0.066 * size, 0.056 * size, 0.048 * size), hair))
            put(ball(at(0, 0.092, -0.074), (0.046 * size, 0.014 * size, 0.012 * size), hair))
        elif extra == "wolf":
            fur = patterned("wolffur", rgb(74, 68, 72), rgb(162, 154, 158), 55, False, roughness=0.95, bump_strength=0.55, sheen=0.35)
            dark = material("nose", rgb(20, 16, 20), 0.18, coat=0.45)
            eye = material("wolfeye", rgb(255, 196, 30), 0.2, emission=1.2)
            fang = material("fang", rgb(238, 232, 214), 0.22, coat=0.25)
            put(ball(at(0, 0.005, 0), (0.118 * size, 0.132 * size, 0.122 * size), fur))
            put(cone(at(0, 0.075, -0.025), at(0, 0.235, -0.055), 0.072 * size, 0.030 * size, fur))
            put(cone(at(0, 0.055, -0.085), at(0, 0.195, -0.108), 0.048 * size, 0.020 * size, fur))
            put(ball(at(0, 0.240, -0.046), (0.026 * size,) * 3, dark))
            for side in (-1, 1):
                put(cone(at(0.072 * side, -0.01, 0.072), at(0.110 * side, -0.045, 0.240), 0.048 * size, 0.004, fur, 0.48))
                put(ball(at(0.052 * side, 0.108, 0.024), (0.015 * size, 0.011 * size, 0.011 * size), eye))
                put(cone(at(0.026 * side, 0.18, -0.074), at(0.026 * side, 0.185, -0.110), 0.009 * size, 0.001, fang))
                put(cone(at(0.082 * side, 0.02, -0.04), at(0.155 * side, -0.048, -0.112), 0.048 * size, 0.004, fur, 0.48))
        elif extra == "headdress":
            gold = material("gold", rgb(218, 174, 52), 0.26, 0.92)
            blue = material("blue", rgb(28, 88, 124), 0.42, 0.25)
            eye = material("glow", rgb(255, 210, 80), 0.25, emission=3.0)
            bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=16, location=at(0, -0.015, 0.025))
            crown = bpy.context.object
            crown.scale = (0.122 * size, 0.132 * size, 0.115 * size)
            bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
            bpy.ops.object.mode_set(mode="EDIT")
            bpy.ops.mesh.select_all(action="SELECT")
            bpy.ops.mesh.bisect(plane_co=at(0, 0, 0.03), plane_no=(0, -0.3, 1), clear_inner=True)
            bpy.ops.object.mode_set(mode="OBJECT")
            crown.data.materials.append(gold)
            bpy.ops.object.shade_smooth()
            put(crown)
            for side in (-1, 1):
                put(cone(at(0.1 * side, -0.02, 0.05), at(0.13 * side, 0.0, -0.22), 0.035 * size, 0.07 * size, blue, 0.35))
                put(ball(at(0.033 * side, 0.095, 0.0), (0.012 * size, 0.008 * size, 0.007 * size), eye))
            put(cone(at(0, -0.09, 0.05), at(0, -0.14, -0.2), 0.08 * size, 0.04 * size, gold))
            put(cone(at(0, 0.11, 0.07), at(0, 0.14, 0.15), 0.014 * size, 0.004, blue))
        elif extra == "visor":
            glass = material("visor", rgb(60, 232, 240), 0.08, emission=2.6, coat=0.8)
            shell = material("shell", rgb(216, 222, 230), 0.22, 0.82, coat=0.25)
            orange = material("orange", rgb(236, 102, 32), 0.32, 0.55)
            put(ball(at(0, -0.005, 0.015), (0.112 * size, 0.127 * size, 0.12 * size), shell))
            put(ball(at(0, 0.108, 0.012), (0.085 * size, 0.038 * size, 0.022 * size), glass))
            for side in (-1, 1):
                put(ball(at(0.108 * side, 0, 0), (0.02 * size, 0.042 * size, 0.042 * size), orange))
            put(cone(at(0.06, -0.03, 0.1), at(0.09, -0.08, 0.24), 0.008 * size, 0.005 * size, shell))
            put(ball(at(0.09, -0.08, 0.245), (0.02 * size,) * 3, orange))
        elif extra == "wings":
            skin = material("wing", rgb(92, 22, 58), 0.45, subsurface=0.25, sheen=0.15)
            bone = material("wingbone", rgb(46, 14, 34), 0.42, coat=0.2)
            root = bones["spine_03"].head_local + Vector((0, 0.1, 0.05))
            for side, height in ((-1, 1.0), (1, 0.8)):
                def w(x, back, up):
                    return root + Vector((x * side, back * 0.72, up * height * 0.8))

                points = [w(0.04, 0, 0), w(0.22, 0.34, 0.36), w(0.34, 0.95, 0.5), w(0.3, 0.72, 0.16), w(0.33, 0.8, -0.1),
                          w(0.24, 0.52, -0.08), w(0.2, 0.55, -0.44), w(0.12, 0.3, -0.26), w(0.08, 0.2, -0.46)]
                put(add_mesh("membrane", points, [(0, i, i + 1) for i in range(1, len(points) - 1)], skin, smooth=True, subdiv=2), "spine_03")
                for a, b in ((0, 1), (1, 2), (1, 4), (1, 6), (1, 8)):
                    put(cone(points[a], points[b], 0.020 if a == 0 else 0.012, 0.005, bone), "spine_03")
        elif extra == "kimono":
            sash = material("sash", rgb(82, 122, 212), 0.80, sheen=0.35)
            white = material("robe", rgb(230, 236, 248), 0.88, sheen=0.30)
            trim = material("trim", rgb(110, 158, 224), 0.78, sheen=0.30)
            hip = bones["pelvis"].head_local
            waist = hip.z + 0.1

            def tube(top, bottom, r0, r1, mat, bone):
                bpy.ops.mesh.primitive_cone_add(vertices=48, radius1=r1, radius2=r0, depth=top - bottom, location=(0, hip.y, (top + bottom) / 2), end_fill_type="NOTHING")
                part = bpy.context.object
                part.scale.y = 0.85
                part.data.materials.append(mat)
                bpy.ops.object.shade_smooth()
                put(part, bone)

            tube(waist, hip.z - 0.66, 0.155, 0.27, white, "pelvis")
            tube(hip.z - 0.66, hip.z - 0.76, 0.27, 0.285, trim, "pelvis")
            tube(waist + 0.08, waist - 0.05, 0.14, 0.155, sash, "spine_01")
            put(ball(Vector((0, hip.y + 0.15, waist)), (0.11, 0.06, 0.09), sash), "spine_01")
            for side in ("l", "r"):
                elbow, wrist = bones[f"lowerarm_{side}"].head_local, bones[f"hand_{side}"].head_local
                middle = elbow.lerp(wrist, 0.55)
                put(cone(elbow, elbow.lerp(wrist, 0.9), 0.05, 0.085, white), f"lowerarm_{side}")
                put(cone(middle, middle + Vector((0, 0.04, -0.26)), 0.06, 0.1, white, 0.35), f"lowerarm_{side}")


# The rig faces -Y with its left side toward +X. Work in (forward, left, up) and convert.
def v(forward, left, up):
    return Vector((left, -forward, up))


def aim(rig, name, direction):
    """Swings a bone about its head so that it points along an armature-space direction."""
    bpy.context.view_layer.update()
    bone = rig.pose.bones[name]
    current = (bone.tail - bone.head).normalized()
    turn = current.rotation_difference(direction.normalized()).to_matrix().to_4x4()
    pivot = Matrix.Translation(bone.head)
    bone.matrix = pivot @ turn @ pivot.inverted() @ bone.matrix


def reach(rig, upper, lower, target, pole):
    """Two-bone inverse kinematics toward a point, bending toward the pole direction."""
    bpy.context.view_layer.update()
    a, b = rig.pose.bones[upper], rig.pose.bones[lower]
    root = a.head.copy()
    la, lb = (b.head - a.head).length, (b.tail - b.head).length
    delta = target - root
    distance = max(abs(la - lb) + 0.001, min(delta.length, la + lb - 0.001))
    along = delta.normalized()
    side = (pole - along * pole.dot(along)).normalized()
    cos = max(-1.0, min(1.0, (la * la + distance * distance - lb * lb) / (2 * la * distance)))
    joint = root + along * (la * cos) + side * (la * math.sqrt(1 - cos * cos))
    aim(rig, upper, joint - root)
    aim(rig, lower, root + along * distance - joint)


def curl(rig, side):
    """Closes a hand into a natural fighting fist."""
    bpy.context.view_layer.update()
    bones = rig.pose.bones
    knuckles = (bones[f"pinky_01_{side}"].head - bones[f"index_01_{side}"].head).normalized()
    thumb = bones[f"thumb_02_{side}"].head.copy()
    tip = bones[f"middle_03_{side}"].tail - bones[f"middle_01_{side}"].head
    base = bones[f"middle_01_{side}"].head
    sign = min((1, -1), key=lambda s: (base + Matrix.Rotation(s * 1.4, 3, knuckles) @ tip - thumb).length)
    for finger in ("index", "middle", "ring", "pinky"):
        for joint, angle in ((1, 1.35), (2, 1.55), (3, 1.05)):
            bpy.context.view_layer.update()
            bone = bones[f"{finger}_0{joint}_{side}"]
            pivot = Matrix.Translation(bone.head)
            bone.matrix = pivot @ Matrix.Rotation(sign * angle, 4, knuckles) @ pivot.inverted() @ bone.matrix


def apply_pose(rig, values):
    hx, hy, lean, afx, afy, abx, aby, ffx, ffy, fbx, fby, spin = values
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    rig.location = (0, 0, 0)
    rig.rotation_euler = (0, 0, math.radians(90) - YAW)
    bpy.context.view_layer.update()

    pose = rig.pose.bones
    leg = pose["thigh_r"].length + pose["calf_r"].length
    arm = pose["upperarm_r"].length + pose["lowerarm_r"].length
    ankle = pose["foot_r"].head.z
    leg_unit, arm_unit = leg / 93.0, arm / 70.0

    pelvis = pose["pelvis"]
    rest_hip = (pose["thigh_r"].head + pose["thigh_l"].head) / 2
    wanted_hip = v(hx * leg_unit, rest_hip.x, ankle + max(hy - 7, 8) * leg_unit)
    pelvis.matrix = Matrix.Translation(wanted_hip - rest_hip) @ pelvis.matrix

    angle = math.radians(lean)
    up = v(math.sin(angle), 0, math.cos(angle))
    for name, share in (("spine_01", 0.7), ("spine_02", 1.0), ("spine_03", 1.1)):
        a = angle * share
        aim(rig, name, v(math.sin(a), 0, math.cos(a)))
    aim(rig, "neck_01", v(math.sin(angle * 0.5) + 0.25, 0, math.cos(angle * 0.5)))
    aim(rig, "head", v(math.sin(angle * 0.25) + 0.05, 0, math.cos(angle * 0.25)))

    # Game joint positions, so limb targets keep their offset from the shoulder they hang from.
    across = (math.cos(angle), -math.sin(angle))
    spine = (up.dot(v(1, 0, 0)), up.z)

    def shoulder_2d(a, b):
        return (hx + across[0] * a + spine[0] * b, hy + across[1] * a + spine[1] * b)

    for side, hand, shoulder, left in (("r", (afx, afy), shoulder_2d(11, 52), -1), ("l", (abx, aby), shoulder_2d(-15, 55), 1)):
        bpy.context.view_layer.update()
        root = pose[f"upperarm_{side}"].head.copy()
        offset = v((hand[0] - shoulder[0]) * arm_unit, -left * 0.07, (hand[1] - shoulder[1]) * arm_unit)
        reach(rig, f"upperarm_{side}", f"lowerarm_{side}", root + offset, v(-0.45, left * 0.6, -0.75))
        forearm_dir = (pose[f"lowerarm_{side}"].tail - pose[f"lowerarm_{side}"].head).normalized()
        aim(rig, f"hand_{side}", forearm_dir.lerp(v(0.5, 0, 0.35).normalized(), 0.25))
        curl(rig, side)

    for side, foot, left in (("r", (ffx, ffy), -1), ("l", (fbx, fby), 1)):
        bpy.context.view_layer.update()
        root = pose[f"thigh_{side}"].head.copy()
        rest_foot = (pose[f"foot_{side}"].tail - pose[f"foot_{side}"].head).copy()
        target = v(foot[0] * leg_unit, root.x + left * 0.02, ankle + max(foot[1], 0) * leg_unit)
        reach(rig, f"thigh_{side}", f"calf_{side}", target, v(1, left * 0.25, 0.1))
        lifted = max(0.0, min(1.0, foot[1] / 50))
        shin = (pose[f"calf_{side}"].tail - pose[f"calf_{side}"].head).normalized()
        flat = v(1, left * 0.2, -0.5).normalized()
        pointed = (shin + v(0.6, 0, 0)).normalized()
        aim(rig, f"foot_{side}", flat.lerp(pointed, lifted) if rest_foot.length else flat)

    # Whole-body tumbling, about the hips and in the picture plane.
    if spin:
        bpy.context.view_layer.update()
        pivot = rig.matrix_world @ ((pose["thigh_r"].head + pose["thigh_l"].head) / 2)
        turn = Matrix.Translation(pivot) @ Matrix.Rotation(-math.radians(spin), 4, "Y") @ Matrix.Translation(-pivot)
        rig.matrix_world = turn @ rig.matrix_world

    bpy.context.view_layer.update()
    return leg_unit


def area_light(scene, name, location, target, energy, color, size):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.color = color
    data.shape = "RECTANGLE"
    data.size = size
    data.size_y = size * 1.4
    obj = bpy.data.objects.new(name, data)
    obj.location = location
    direction = Vector(target) - Vector(location)
    obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(obj)


def studio():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 64
    scene.cycles.use_adaptive_sampling = True
    scene.cycles.use_denoising = True
    scene.cycles.max_bounces = 6
    scene.cycles.diffuse_bounces = 3
    scene.cycles.glossy_bounces = 3
    scene.cycles.transmission_bounces = 2
    scene.cycles.transparent_max_bounces = 4
    try:
        prefs = bpy.context.preferences.addons["cycles"].preferences
        for device_type in ("METAL", "OPTIX", "CUDA"):
            try:
                prefs.compute_device_type = device_type
                prefs.get_devices()
                if any(d.type == device_type for d in prefs.devices):
                    scene.cycles.device = "GPU"
                    for d in prefs.devices:
                        d.use = (d.type == device_type)
                    break
            except Exception:
                continue
    except Exception:
        scene.cycles.device = "CPU"

    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = PIXELS
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.compression = 90
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "AgX - Medium High Contrast"
    scene.view_settings.exposure = 0.15

    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    background = scene.world.node_tree.nodes["Background"]
    background.inputs["Color"].default_value = (0.38, 0.42, 0.50, 1)
    background.inputs["Strength"].default_value = 0.45

    # Three-point softbox lighting for natural skin falloff, cloth depth, and clean separation.
    area_light(scene, "key", (2.6, -3.2, 2.8), (0.0, 0.0, 1.0), 420.0, (1.0, 0.94, 0.86), 2.2)
    area_light(scene, "fill", (-3.2, -2.4, 1.9), (0.0, 0.0, 1.0), 160.0, (0.76, 0.84, 1.0), 3.0)
    area_light(scene, "rim", (-1.4, 2.8, 2.5), (0.0, 0.0, 1.1), 360.0, (0.74, 0.84, 1.0), 1.8)

    camera = bpy.data.cameras.new("camera")
    camera.type = "ORTHO"
    obj = bpy.data.objects.new("camera", camera)
    obj.rotation_euler = (math.radians(90), 0, 0)
    scene.collection.objects.link(obj)
    scene.camera = obj
    return obj


def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    poses = json.load(open(args[0]))
    out = args[1]
    ids = args[2].split(",") if len(args) > 2 and args[2] != "all" else list(FIGHTERS)
    limit = int(args[3]) if len(args) > 3 else len(poses)

    for ident in ids:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.preferences.addon_enable(module=MPFB_MODULE)
        camera = studio()
        base, rig = build(FIGHTERS[ident])
        extras(FIGHTERS[ident], base, rig)
        folder = os.path.join(out, ident)
        os.makedirs(folder, exist_ok=True)
        for index, values in enumerate(poses[:limit]):
            unit = apply_pose(rig, values)
            camera.data.ortho_scale = WINDOW_SIZE * unit
            camera.location = ((WINDOW_MIN_X + WINDOW_SIZE / 2) * unit, -10, (WINDOW_MIN_Y + WINDOW_SIZE / 2) * unit)
            bpy.context.scene.render.filepath = os.path.join(folder, f"{index:03}.png")
            bpy.ops.render.render(write_still=True)
        with open(os.path.join(folder, "poses.json"), "w") as handle:
            json.dump({"minX": WINDOW_MIN_X, "minY": WINDOW_MIN_Y, "size": WINDOW_SIZE, "poses": poses[:limit]}, handle)
        print("rendered", ident, flush=True)


main()
