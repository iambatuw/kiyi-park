"""Create the original parked Anadol A1 model with Blender 4.3 or newer.

blender -b --python Tools/MakeAnadol.py -- Assets/Kiyi/Resources/AnadolA1.fbx [preview.png]
"""

import math
from pathlib import Path
import sys

import bpy
from mathutils import Vector


def position(x, z, y):
    return (x, -z, y)


def finish(name, rgb, gloss, metallic=0):
    material = bpy.data.materials.new(name)
    material.diffuse_color = (*rgb, 1)
    material.use_nodes = True
    shader = material.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value = (*rgb, 1)
    shader.inputs['Roughness'].default_value = 1 - gloss * .78
    shader.inputs['Metallic'].default_value = metallic
    material['gloss'] = gloss
    return material


def mesh(name, vertices, faces, material):
    data = bpy.data.meshes.new(name)
    data.from_pydata(vertices, [], faces)
    data.update()
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material)
    return obj


def solid(name, dimensions, center, material, bevel=.025):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position(*center))
    obj = bpy.context.object
    obj.name = name
    obj.scale = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    if bevel:
        modifier = obj.modifiers.new('Kenar yumuşatma', 'BEVEL')
        modifier.width = bevel
        modifier.segments = 2
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    return obj


def cylinder(name, center, radius, depth, material=None, axle=False, vertices=24):
    rotation = (0, math.pi / 2, 0) if axle else (math.pi / 2, 0, 0)
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth,
                                       location=position(*center), rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    if material is not None:
        obj.data.materials.append(material)
        for polygon in obj.data.polygons:
            polygon.use_smooth = len(polygon.vertices) == 4
    return obj


def bodywork(paint, stations=None):
    # Each station specifies longitudinal position, half-width and deck height.
    if stations is None:
        stations = [(-2.02, .725, .77), (-1.93, .774, .82), (-1.24, .788, .85),
                    (-.61, .788, .875), (.28, .786, .865), (.76, .77, .835),
                    (1.24, .767, .812), (1.93, .75, .759), (2.01, .716, .712)]
    vertices = []
    for z, width, deck in stations:
        profile = [(-.84, .255), (-.97, .39), (-1, deck - .12), (-.92, deck - .032),
                   (-.47, deck), (.47, deck), (.92, deck - .032), (1, deck - .12),
                   (.97, .39), (.84, .255)]
        vertices.extend(position(x * width, z, height) for x, height in profile)
    n = len(profile)
    faces = [tuple(reversed(range(n)))]
    for offset in range(0, len(vertices) - n, n):
        for i in range(n):
            a, b = offset + i, offset + (i + 1) % n
            faces.append((a, b, b + n, a + n))
    faces.append(tuple(range(len(vertices) - n, len(vertices))))
    obj = mesh('Cam elyafı gövde', vertices, faces, paint)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    for z in (-1.25, 1.25):
        cutter = cylinder('Tekerlek yuvası', (0, z, .291), .346, 2, axle=True, vertices=32)
        bpy.context.view_layer.objects.active = obj
        modifier = obj.modifiers.new('Davlumbaz', 'BOOLEAN')
        modifier.operation = 'DIFFERENCE'
        modifier.object = cutter
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        bpy.data.objects.remove(cutter, do_unlink=True)


def cabin(paint, glass, trim, lower=None, upper=None, roof_height=1.375):
    vent_windows = lower is None
    if lower is None:
        lower = [(-.69, -.99, .84), (.69, -.99, .84), (.69, .69, .85), (-.69, .69, .85)]
    if upper is None:
        upper = [(-.59, -.65, 1.31), (.59, -.65, 1.31), (.58, .31, 1.31), (-.58, .31, 1.31)]
    vertices = [position(*point) for point in lower + upper]
    mesh('Camlar', vertices, [(0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], glass)
    mesh('Tavan', [position(*p) for p in upper] + [position(x * .98, z * .96, roof_height)
                                                 for x, z, _ in upper],
         [(0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0), (7, 6, 5, 4)], paint)
    for low, high in zip(lower, upper):
        a, b = Vector(position(*low)), Vector(position(*high))
        bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=.034, depth=(a-b).length,
                                           location=(a+b)*.5)
        obj = bpy.context.object
        obj.name = 'Cam direği'
        obj.rotation_euler = (b-a).to_track_quat('Z', 'Y').to_euler()
        obj.data.materials.append(paint)
    if vent_windows:
        for side in (-1, 1):
            solid('Kelebek camı çıtası', (.03, .022, .42), (side*.649, .17, 1.074), trim, .005)


def make_car():
    paint = finish('Körfez mavisi', (.08, .39, .48), .54)
    glass = finish('Füme cam', (.038, .087, .125), .8)
    chrome = finish('Krom', (.64, .70, .72), .82, .65)
    black = finish('Kauçuk', (.028, .031, .035), .12)
    ivory = finish('Far camı', (.87, .81, .61), .5)
    red = finish('Stop lambası', (.62, .044, .031), .46)
    orange = finish('Sinyal', (.92, .29, .035), .47)
    bodywork(paint)
    cabin(paint, glass, black)
    solid('Şasi', (1.25, 2.55, .12), (0, 0, .27), black)
    for end in (-1, 1):
        solid('İnce krom tampon', (1.52, .15, .12), (0, end*2.007, .391), chrome, .033)
        solid('Plaka', (.38, .024, .095), (0, end*2.092, .402), ivory, .01)
    solid('Ön ızgara çerçevesi', (1.39, .065, .183), (0, 1.995, .618), chrome)
    solid('Ön ızgara', (1.31, .034, .131), (0, 2.031, .618), black)
    for height in (.573, .598, .623, .648):
        solid('Izgara çıtası', (1.05, .012, .009), (0, 2.054, height), chrome, .002)
    for side in (-1, 1):
        x = side*.596
        cylinder('Yuvarlak far çemberi', (x, 2.039, .619), .1, .047, chrome)
        cylinder('Yuvarlak far', (x, 2.068, .619), .081, .017, ivory)
        solid('Arka lamba çerçevesi', (.20, .048, .125), (x, -2.02, .649), chrome, .01)
        solid('Arka stop', (.125, .018, .074), (x-side*.024, -2.048, .649), red, .008)
        solid('Arka sinyal', (.046, .019, .074), (x+side*.063, -2.048, .649), orange, .007)
        solid('Ön sinyal', (.135, .023, .042), (x, 2.022, .463), orange, .009)
        solid('Kapı arka birleşimi', (.014, .013, .359), (side*.778, -.502, .558), black, .004)
        solid('Kapı ön birleşimi', (.014, .013, .344), (side*.771, .444, .554), black, .004)
        solid('Kapı alt birleşimi', (.016, .924, .013), (side*.758, -.029, .379), black, .005)
        solid('Kapı kolu', (.028, .13, .035), (side*.784, -.34, .76), chrome, .009)
        solid('Ayna', (.118, .081, .067), (side*.802, .50, .941), chrome, .014)
        wiper = solid('Ön cam sileceği', (.32, .021, .02), (side*.258, .627, .922), black, .006)
        wiper.rotation_euler[1] = -.17
        for z in (-1.25, 1.25):
            cylinder('Lastik', (side*.689, z, .291), .291, .163, black, axle=True, vertices=32)
            cylinder('Pres jant', (side*.776, z, .291), .151, .025, chrome, axle=True)
            cylinder('Jant göbeği', (side*.795, z, .291), .076, .018, chrome, axle=True)
    return [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']


def render_preview(path):
    ground = finish('Zemin', (.25, .26, .28), .14)
    solid('Zemin', (200, 200, .02), (0, 0, -.022), ground, 0)
    scene = bpy.context.scene
    camera = bpy.data.objects.new('Kamera', bpy.data.cameras.new('Kamera'))
    scene.collection.objects.link(camera)
    camera.location = (5.6, -7.2, 3.25)
    camera.rotation_euler = (Vector((0, 0, .58))-camera.location).to_track_quat('-Z', 'Y').to_euler()
    camera.data.type = 'ORTHO'
    camera.data.ortho_scale = 5.9
    scene.camera = camera
    for where, power, size in [((2, -4, 6), 1100, 5), ((-3, -2, 4), 575, 4), ((0, 5, 5), 950, 4)]:
        light = bpy.data.objects.new('Stüdyo ışığı', bpy.data.lights.new('Stüdyo ışığı', 'AREA'))
        scene.collection.objects.link(light)
        light.location = where
        light.rotation_euler = (-light.location).to_track_quat('-Z', 'Y').to_euler()
        light.data.energy, light.data.size = power, size
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 48
    scene.cycles.use_denoising = False
    scene.render.resolution_x, scene.render.resolution_y = 720, 480
    scene.render.resolution_percentage = 100
    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def export_car(objects, path, name='Anadol A1'):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        layer = obj.data.color_attributes.new(name='Color', type='BYTE_COLOR', domain='CORNER')
        material = obj.data.materials[0]
        color = (*material.diffuse_color[:3], material['gloss'])
        for entry in layer.data:
            entry.color_srgb = color
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    car = bpy.context.object
    car.name = name
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    car.data.materials.clear()
    car.data.materials.append(bpy.data.materials.new('Kıyı Park köşe renkleri'))
    for polygon in car.data.polygons:
        polygon.material_index = 0
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, add_leaf_bones=False,
                             axis_forward='-Z', axis_up='Y', colors_type='SRGB')


if __name__ == '__main__':
    output, *preview = map(Path, sys.argv[sys.argv.index('--') + 1:])
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    car_objects = make_car()
    if preview:
        render_preview(preview[0])
    export_car(car_objects, output)
