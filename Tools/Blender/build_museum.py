import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(ROOT, "..", ".."))
EXPORT = os.path.join(PROJECT, "Assets", "Models", "Museum", "Museum.fbx")
BLEND = os.path.join(ROOT, "Museum.blend")

WALL_HEIGHT = 4.2
WALL = 0.24
ARCH_TOP = 3.0
DOOR_TOP = 2.35
FLOOR_TOP = 0.02

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.unit_settings.scale_length = 1.0

materials = {}


def srgb(value):
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


def material(name, color, roughness=0.85, metallic=0.0, alpha=1.0, glow=0.0):
    key = "Museum-" + name
    if key in materials:
        return materials[key]
    linear = tuple(srgb(c) for c in color)
    made = bpy.data.materials.new(key)
    made.use_nodes = True
    shader = made.node_tree.nodes["Principled BSDF"]
    shader.inputs["Base Color"].default_value = (*linear, 1.0)
    shader.inputs["Roughness"].default_value = roughness
    shader.inputs["Metallic"].default_value = metallic
    if alpha < 1.0:
        shader.inputs["Alpha"].default_value = alpha
        made.blend_method = "BLEND"
    if glow > 0.0:
        shader.inputs["Emission Color"].default_value = (*linear, 1.0)
        shader.inputs["Emission Strength"].default_value = glow
    made.diffuse_color = (*linear, alpha)
    materials[key] = made
    return made


PALETTE = {
    "wall": material("wall", (0.86, 0.82, 0.74)),
    "panel": material("panel", (0.42, 0.30, 0.22)),
    "trim": material("trim", (0.30, 0.22, 0.16)),
    "marble": material("marble", (0.80, 0.80, 0.78), 0.5),
    "sandstone": material("sandstone", (0.76, 0.66, 0.50)),
    "wood": material("wood", (0.55, 0.38, 0.24)),
    "darkwood": material("darkwood", (0.32, 0.21, 0.14)),
    "carpet": material("carpet", (0.52, 0.14, 0.14)),
    "tile": material("tile", (0.88, 0.90, 0.92), 0.4),
    "concrete": material("concrete", (0.55, 0.55, 0.53)),
    "steel": material("steel", (0.42, 0.44, 0.47), 0.45, 0.6),
    "darksteel": material("darksteel", (0.20, 0.21, 0.23), 0.5, 0.5),
    "grass": material("grass", (0.36, 0.55, 0.28)),
    "plaza": material("plaza", (0.66, 0.64, 0.60)),
    "glass": material("glass", (0.70, 0.88, 0.95), 0.05, 0.0, 0.25),
    "bone": material("bone", (0.86, 0.80, 0.64)),
    "boneshade": material("boneshade", (0.62, 0.55, 0.42)),
    "black": material("black", (0.08, 0.08, 0.09)),
    "gold": material("gold", (0.95, 0.74, 0.22), 0.3, 0.9),
    "brass": material("brass", (0.78, 0.58, 0.26), 0.35, 0.8),
    "red": material("red", (0.75, 0.13, 0.12)),
    "rope": material("rope", (0.62, 0.08, 0.10)),
    "blue": material("blue", (0.16, 0.34, 0.70)),
    "screen": material("screen", (0.30, 0.65, 0.95), 0.2, 0.0, 1.0, 1.5),
    "green": material("green", (0.27, 0.52, 0.25)),
    "leaf": material("leaf", (0.22, 0.45, 0.20)),
    "terracotta": material("terracotta", (0.72, 0.38, 0.22)),
    "stone": material("stone", (0.58, 0.56, 0.52)),
    "fabric": material("fabric", (0.20, 0.25, 0.32)),
    "duffel": material("duffel", (0.13, 0.14, 0.16)),
    "white": material("white", (0.94, 0.94, 0.94), 0.4),
    "mirror": material("mirror", (0.55, 0.65, 0.70), 0.05, 0.9),
    "reader": material("reader", (0.15, 0.16, 0.18)),
    "readerlight": material("readerlight", (1.0, 0.55, 0.1), 0.3, 0.0, 1.0, 2.0),
    "paintingA": material("paintingA", (0.25, 0.42, 0.60)),
    "paintingB": material("paintingB", (0.70, 0.52, 0.25)),
    "paintingC": material("paintingC", (0.35, 0.50, 0.30)),
    "rock": material("rock", (0.30, 0.27, 0.25)),
    "gem": material("gem", (0.30, 0.85, 0.70), 0.1, 0.2),
    "ruby": material("ruby", (0.85, 0.10, 0.25), 0.1, 0.2),
    "card": material("card", (0.93, 0.93, 0.90), 0.5),
    "sign": material("sign", (0.15, 0.55, 0.30), 0.4, 0.0, 1.0, 1.0),
    "ceiling": material("ceiling", (0.93, 0.91, 0.86)),
    "roof": material("roof", (0.34, 0.33, 0.32)),
    "lamp": material("lamp", (1.0, 0.95, 0.82), 0.3, 0.0, 1.0, 3.0),
    "skylight": material("skylight", (0.75, 0.9, 1.0), 0.05, 0.0, 0.35),
}

collections = {}


def group(name):
    if name not in collections:
        made = bpy.data.collections.new(name)
        scene.collection.children.link(made)
        collections[name] = made
    return collections[name]


parents = {}


def holder(name):
    if name in parents:
        return parents[name]
    empty = bpy.data.objects.new(name, None)
    group("Museum").objects.link(empty)
    empty.parent = parents.get("Museum")
    parents[name] = empty
    return empty


ROTATIONS = {
    "Z": Matrix.Identity(4),
    "X": Matrix.Rotation(math.radians(90), 4, "Y"),
    "Y": Matrix.Rotation(math.radians(-90), 4, "X"),
}


class Shape:
    def __init__(self):
        self.points = []
        self.faces = []
        self.slots = []
        self.indices = []

    def slot(self, made):
        if made not in self.slots:
            self.slots.append(made)
        return self.slots.index(made)

    def polygon(self, points, faces, made, matrix=None):
        matrix = matrix or Matrix.Identity(4)
        base = len(self.points)
        self.points.extend(matrix @ Vector(point) for point in points)
        index = self.slot(made)
        for face in faces:
            self.faces.append([base + i for i in face])
            self.indices.append(index)

    def box(self, center, size, made, matrix=None, taper=(1.0, 1.0)):
        hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
        tx, ty = taper
        corners = [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
                   (-hx * tx, -hy * ty, hz), (hx * tx, -hy * ty, hz), (hx * tx, hy * ty, hz), (-hx * tx, hy * ty, hz)]
        corners = [(x + center[0], y + center[1], z + center[2]) for x, y, z in corners]
        faces = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
        self.polygon(corners, faces, made, matrix)

    def span(self, low, high, made, matrix=None):
        center = [(low[i] + high[i]) / 2 for i in range(3)]
        size = [abs(high[i] - low[i]) for i in range(3)]
        self.box(center, size, made, matrix)

    def cylinder(self, base, radius, height, made, segments=8, top=None, axis="Z", matrix=None):
        top = radius if top is None else top
        ring = []
        for i in range(segments):
            angle = 2 * math.pi * i / segments
            ring.append((math.cos(angle) * radius, math.sin(angle) * radius, 0.0))
        for i in range(segments):
            angle = 2 * math.pi * i / segments
            ring.append((math.cos(angle) * top, math.sin(angle) * top, height))
        faces = [tuple(reversed(range(segments))), tuple(range(segments, 2 * segments))]
        for i in range(segments):
            j = (i + 1) % segments
            faces.append((i, j, segments + j, segments + i))
        place = Matrix.Translation(Vector(base)) @ ROTATIONS[axis]
        self.polygon(ring, faces, made, (matrix or Matrix.Identity(4)) @ place)

    def ball(self, center, radius, made, segments=8, rings=5, scale=(1.0, 1.0, 1.0), matrix=None):
        points = [(0.0, 0.0, -radius)]
        for r in range(1, rings):
            phi = math.pi * r / rings - math.pi / 2
            for s in range(segments):
                theta = 2 * math.pi * s / segments
                points.append((math.cos(phi) * math.cos(theta) * radius, math.cos(phi) * math.sin(theta) * radius,
                               math.sin(phi) * radius))
        points.append((0.0, 0.0, radius))
        top = len(points) - 1
        faces = []
        for s in range(segments):
            faces.append((0, 1 + (s + 1) % segments, 1 + s))
        for r in range(rings - 2):
            for s in range(segments):
                a = 1 + r * segments + s
                b = 1 + r * segments + (s + 1) % segments
                faces.append((a, b, b + segments, a + segments))
        last = 1 + (rings - 2) * segments
        for s in range(segments):
            faces.append((last + s, last + (s + 1) % segments, top))
        points = [(x * scale[0] + center[0], y * scale[1] + center[1], z * scale[2] + center[2]) for x, y, z in points]
        self.polygon(points, faces, made, matrix)

    def build(self, name, location=(0.0, 0.0, 0.0), parent=None, rotation=0.0):
        mesh = bpy.data.meshes.new(name)
        offset = Vector(location)
        mesh.from_pydata([tuple(point - offset) for point in self.points], [], self.faces)
        for slot in self.slots:
            mesh.materials.append(slot)
        for polygon, index in zip(mesh.polygons, self.indices):
            polygon.material_index = index
        work = bmesh.new()
        work.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(work, faces=work.faces)
        work.to_mesh(mesh)
        work.free()
        mesh.update()
        made = bpy.data.objects.new(name, mesh)
        made.location = offset
        made.rotation_euler = (0.0, 0.0, math.radians(rotation))
        group("Museum").objects.link(made)
        if parent:
            made.parent = parent
        return made


def place(name, builder, position, rotation=0.0, parent="Props"):
    shape = Shape()
    builder(shape)
    made = shape.build(name, (0.0, 0.0, 0.0), holder(parent))
    made.location = (position[0], position[1], position[2] if len(position) > 2 else FLOOR_TOP)
    made.rotation_euler = (0.0, 0.0, math.radians(rotation))
    return made


def marker(name, x, y, z=FLOOR_TOP, rotation=0.0):
    empty = bpy.data.objects.new(name, None)
    empty.empty_display_size = 0.4
    empty.location = (x, y, z)
    empty.rotation_euler = (0.0, 0.0, math.radians(rotation))
    group("Museum").objects.link(empty)
    empty.parent = holder("Markers")
    return empty


root = bpy.data.objects.new("Museum", None)
group("Museum").objects.link(root)
parents["Museum"] = root
for name in ("Shell", "Props", "Doors", "Markers"):
    holder(name)

ROOMS = [
    ("West History Gallery", 0.0, 14.3, 0.0, 21.2, "wood"),
    ("Lobby", 14.3, 25.6, 0.0, 8.0, "marble"),
    ("Fossil Hall", 14.3, 25.6, 8.0, 21.2, "sandstone"),
    ("Fossil Hall East", 25.6, 28.9, 11.0, 21.2, "sandstone"),
    ("History Exhibit", 25.6, 32.7, 6.6, 11.0, "darkwood"),
    ("Bag Storage", 25.6, 32.7, 4.4, 6.6, "concrete"),
    ("Washroom", 25.6, 32.7, 0.0, 4.4, "tile"),
    ("East Gallery A", 32.7, 39.1, 4.4, 11.0, "carpet"),
    ("East Gallery B", 39.1, 45.1, 4.4, 11.0, "carpet"),
    ("Vault", 39.1, 45.1, 0.0, 4.4, "darksteel"),
    ("Service Corridor", 32.7, 39.1, 0.0, 4.4, "concrete"),
    ("North East Hall", 28.9, 45.1, 11.0, 21.2, "sandstone"),
]

WALLS = [
    ("South", (0.0, 0.0), (45.1, 0.0), [(21.4, 23.4, "double")]),
    ("North", (0.0, 21.2), (45.1, 21.2), [(5.0, 8.0, "arch"), (22.0, 25.0, "arch"), (32.0, 35.0, "arch")]),
    ("West", (0.0, 0.0), (0.0, 21.2), []),
    ("East", (45.1, 0.0), (45.1, 21.2), []),
    ("West Gallery", (14.3, 0.0), (14.3, 21.2), [(2.0, 4.0, "arch"), (13.0, 15.5, "arch")]),
    ("Lobby North", (14.3, 8.0), (25.6, 8.0), [(16.6, 18.4, "arch"), (22.6, 24.6, "arch")]),
    ("Lobby East", (25.6, 0.0), (25.6, 11.0), [(1.5, 2.7, "door:Washroom"), (9.0, 10.6, "arch")]),
    ("Hall Divider", (25.6, 11.0), (45.1, 11.0), [(29.8, 31.4, "arch"), (35.0, 36.6, "arch"), (41.5, 43.1, "arch")]),
    ("Fossil East", (28.9, 11.0), (28.9, 21.2), [(13.0, 15.0, "arch")]),
    ("Bag Storage North", (25.6, 6.6), (32.7, 6.6), [(28.4, 29.6, "door:Bag Storage")]),
    ("Service North", (25.6, 4.4), (45.1, 4.4), [(35.0, 36.6, "arch")]),
    ("Gallery A West", (32.7, 0.0), (32.7, 11.0), [(8.6, 10.0, "arch")]),
    ("Gallery B West", (39.1, 0.0), (39.1, 11.0), [(1.4, 2.9, "key:Vault"), (7.0, 8.6, "arch")]),
    ("Security West", (38.2, 16.0), (38.2, 21.2), []),
    ("Security South", (38.2, 16.0), (45.1, 16.0), [(41.0, 42.6, "key:Security")]),
]

ROOMS.extend([
    ("Print Room", -12, 9, 21.2, 47, "wood"),
    ("Meridian Court", 9, 36, 21.2, 47, "marble"),
    ("Navigation Gallery", 36, 57, 21.2, 36, "sandstone"),
    ("Conservation Studio", 36, 57, 36, 47, "tile"),
])
WALLS.extend([
    ("Annex West", (-12, 21.2), (-12, 47), []),
    ("Annex North", (-12, 47), (57, 47), []),
    ("Annex East", (57, 21.2), (57, 47), [(27, 29, "key:Staff Entry")]),
    ("West Return", (-12, 21.2), (0, 21.2), []),
    ("East Return", (45.1, 21.2), (57, 21.2), []),
    ("Print Colonnade", (9, 21.2), (9, 47), [(25, 29, "arch"), (39, 43, "arch")]),
    ("East Colonnade", (36, 21.2), (36, 47), [(25, 29, "arch"), (39, 43, "arch")]),
    ("Studio", (36, 36), (57, 36), [(47, 50, "arch")]),
])

shell = Shape()
for name, x0, x1, y0, y1, finish in ROOMS:
    shell.span((x0, y0, -0.12), (x1, y1, FLOOR_TOP), PALETTE[finish])
shell.span((-6.0, -12.0, -0.2), (51.0, 0.0, FLOOR_TOP - 0.03), PALETTE["plaza"])
shell.span((-6.0, 21.2, -0.2), (51.0, 27.0, FLOOR_TOP - 0.03), PALETTE["grass"])
shell.span((-6.0, 0.0, -0.2), (0.0, 21.2, FLOOR_TOP - 0.03), PALETTE["grass"])
shell.span((45.1, 0.0, -0.2), (51.0, 21.2, FLOOR_TOP - 0.03), PALETTE["grass"])
shell.span((19.6, -6.0, FLOOR_TOP - 0.03), (25.2, 0.0, FLOOR_TOP + 0.01), PALETTE["marble"])

doors = []


def wall_piece(start, end, axis, fixed, bottom, top):
    half = WALL / 2
    if axis == "x":
        low, high = (start, fixed - half, bottom), (end, fixed + half, top)
    else:
        low, high = (fixed - half, start, bottom), (fixed + half, end, top)
    shell.span(low, high, PALETTE["wall"])
    if bottom < 1.1:
        grow = 0.03
        panel_top = min(1.1, top)
        if axis == "x":
            shell.span((start, fixed - half - grow, bottom), (end, fixed + half + grow, panel_top), PALETTE["panel"])
        else:
            shell.span((fixed - half - grow, start, bottom), (fixed + half + grow, end, panel_top), PALETTE["panel"])
    if top >= WALL_HEIGHT:
        cap = 0.05
        if axis == "x":
            shell.span((start, fixed - half - cap, top - 0.18), (end, fixed + half + cap, top), PALETTE["trim"])
        else:
            shell.span((fixed - half - cap, start, top - 0.18), (fixed + half + cap, end, top), PALETTE["trim"])


for name, first, last, gaps in WALLS:
    axis = "x" if first[1] == last[1] else "y"
    fixed = first[1] if axis == "x" else first[0]
    start = first[0] if axis == "x" else first[1]
    finish = last[0] if axis == "x" else last[1]
    cursor = start - (WALL / 2 if start in (0.0,) else 0.0)
    stop = finish + (WALL / 2 if finish in (45.1, 21.2) else 0.0)
    for low, high, kind in sorted(gaps):
        if low > cursor:
            wall_piece(cursor, low, axis, fixed, 0.0, WALL_HEIGHT)
        top = ARCH_TOP if kind == "arch" else DOOR_TOP
        wall_piece(low, high, axis, fixed, top, WALL_HEIGHT)
        if kind != "arch":
            doors.append((name, axis, fixed, low, high, kind))
        cursor = high
    if stop > cursor:
        wall_piece(cursor, stop, axis, fixed, 0.0, WALL_HEIGHT)

shell.build("Museum Shell", (0.0, 0.0, 0.0), holder("Shell"))

SKYLIGHT = (17.6, 22.4, 12.6, 16.6)
ceiling = Shape()
edge = WALL / 2
for low, high in (((-edge, -edge), (45.1 + edge, SKYLIGHT[2])),
                  ((-edge, SKYLIGHT[3]), (45.1 + edge, 21.2 + edge)),
                  ((-edge, SKYLIGHT[2]), (SKYLIGHT[0], SKYLIGHT[3])),
                  ((SKYLIGHT[1], SKYLIGHT[2]), (45.1 + edge, SKYLIGHT[3]))):
    ceiling.span((low[0], low[1], WALL_HEIGHT), (high[0], high[1], WALL_HEIGHT + 0.05), PALETTE["ceiling"])
    ceiling.span((low[0], low[1], WALL_HEIGHT + 0.05), (high[0], high[1], WALL_HEIGHT + 0.2), PALETTE["roof"])
for x0, x1, y0, y1 in ((SKYLIGHT[0], SKYLIGHT[1], SKYLIGHT[2] - 0.2, SKYLIGHT[2]),
                       (SKYLIGHT[0], SKYLIGHT[1], SKYLIGHT[3], SKYLIGHT[3] + 0.2),
                       (SKYLIGHT[0] - 0.2, SKYLIGHT[0], SKYLIGHT[2] - 0.2, SKYLIGHT[3] + 0.2),
                       (SKYLIGHT[1], SKYLIGHT[1] + 0.2, SKYLIGHT[2] - 0.2, SKYLIGHT[3] + 0.2)):
    ceiling.span((x0, y0, WALL_HEIGHT + 0.2), (x1, y1, WALL_HEIGHT + 0.75), PALETTE["trim"])
for i in range(1, 4):
    x = SKYLIGHT[0] + (SKYLIGHT[1] - SKYLIGHT[0]) * i / 4
    ceiling.span((x - 0.05, SKYLIGHT[2], WALL_HEIGHT + 0.6), (x + 0.05, SKYLIGHT[3], WALL_HEIGHT + 0.7), PALETTE["trim"])
ceiling.span((-12.12, 21.2, WALL_HEIGHT), (57.12, 47.12, WALL_HEIGHT + 0.22), PALETTE["ceiling"])
ceiling.build("Museum Ceiling", (0.0, 0.0, 0.0), holder("Shell"))

glass_roof = Shape()
glass_roof.span((SKYLIGHT[0], SKYLIGHT[2], WALL_HEIGHT + 0.68), (SKYLIGHT[1], SKYLIGHT[3], WALL_HEIGHT + 0.72), PALETTE["glass"])
glass_roof.build("Museum Skylight", (0.0, 0.0, 0.0), holder("Shell"))

LIGHT_ZONES = [
    (0.0, 14.3, 0.0, 21.2), (14.3, 25.6, 0.0, 8.0), (14.3, 25.6, 8.0, 21.2), (25.6, 28.9, 11.0, 21.2),
    (25.6, 32.7, 6.6, 11.0), (25.6, 32.7, 4.4, 6.6), (25.6, 32.7, 0.0, 4.4), (32.7, 39.1, 4.4, 11.0),
    (39.1, 45.1, 4.4, 11.0), (39.1, 45.1, 0.0, 4.4), (32.7, 39.1, 0.0, 4.4), (28.9, 38.2, 11.0, 21.2),
    (38.2, 45.1, 11.0, 16.0), (38.2, 45.1, 16.0, 21.2),
]
LIGHT_ZONES.extend([(-12, 9, 21.2, 47), (9, 36, 21.2, 47), (36, 57, 21.2, 47)])
lamps = Shape()
count = 0
for x0, x1, y0, y1 in LIGHT_ZONES:
    across = max(1, round((x1 - x0) / 5.0))
    deep = max(1, round((y1 - y0) / 5.0))
    for i in range(across):
        for j in range(deep):
            x = x0 + (x1 - x0) * (i + 0.5) / across
            y = y0 + (y1 - y0) * (j + 0.5) / deep
            if SKYLIGHT[0] - 0.6 < x < SKYLIGHT[1] + 0.6 and SKYLIGHT[2] - 0.6 < y < SKYLIGHT[3] + 0.6:
                continue
            lamps.span((x - 0.5, y - 0.5, WALL_HEIGHT - 0.06), (x + 0.5, y + 0.5, WALL_HEIGHT), PALETTE["trim"])
            lamps.span((x - 0.42, y - 0.42, WALL_HEIGHT - 0.075), (x + 0.42, y + 0.42, WALL_HEIGHT - 0.06), PALETTE["lamp"])
            count += 1
            marker("Light_%02d" % count, x, y, WALL_HEIGHT - 0.35)
lamps.build("Ceiling Lamps", (0.0, 0.0, 0.0), holder("Props"))
marker("Spot_Skull", 20.0, 14.6, WALL_HEIGHT - 0.1)


def door_leaf(name, axis, fixed, hinge, width, locked, flip=False):
    shape = Shape()
    direction = -1.0 if flip else 1.0
    thick = 0.07
    length = width - 0.04
    along = (min(0.0, direction * length), max(0.0, direction * length))
    color = PALETTE["darksteel"] if locked else PALETTE["darkwood"]
    shape.span((along[0], -thick / 2, 0.0), (along[1], thick / 2, DOOR_TOP - 0.03), color)
    shape.span((along[0] + 0.06, -thick / 2 - 0.01, 1.3), (along[1] - 0.06, thick / 2 + 0.01, 2.0),
               PALETTE["glass"] if not locked else PALETTE["steel"])
    knob = direction * (length - 0.1)
    shape.cylinder((knob, -thick / 2 - 0.06, 1.0), 0.025, 0.12 + thick, PALETTE["brass"], 6, axis="Y")
    rotation = 0.0 if axis == "x" else 90.0
    location = (hinge, fixed, FLOOR_TOP) if axis == "x" else (fixed, hinge, FLOOR_TOP)
    made = shape.build(name, (0.0, 0.0, 0.0), holder("Doors"))
    made.location = location
    made.rotation_euler = (0.0, 0.0, math.radians(rotation))
    return made


def frame(name, axis, fixed, low, high):
    shape = Shape()
    depth = WALL + 0.06
    for edge in (low, high):
        shape.span((edge - 0.06, -depth / 2, 0.0), (edge + 0.06, depth / 2, DOOR_TOP + 0.08), PALETTE["trim"])
    shape.span((low - 0.06, -depth / 2, DOOR_TOP), (high + 0.06, depth / 2, DOOR_TOP + 0.12), PALETTE["trim"])
    made = shape.build(name, (0.0, 0.0, 0.0), holder("Doors"))
    made.location = (0.0, fixed, FLOOR_TOP) if axis == "x" else (fixed, 0.0, FLOOR_TOP)
    if axis == "y":
        made.rotation_euler = (0.0, 0.0, math.radians(90.0))
    return made


def reader(name, x, y, facing):
    shape = Shape()
    shape.span((-0.07, -0.03, 1.05), (0.07, 0.03, 1.35), PALETTE["reader"])
    shape.span((-0.05, -0.04, 1.12), (0.05, -0.03, 1.2), PALETTE["black"])
    body = shape.build("Reader_" + name, (0.0, 0.0, 0.0), holder("Doors"))
    body.location = (x, y, FLOOR_TOP)
    body.rotation_euler = (0.0, 0.0, math.radians(facing))
    lamp = Shape()
    lamp.span((-0.04, -0.045, 1.27), (0.04, -0.03, 1.31), PALETTE["readerlight"])
    light = lamp.build("ReaderLight_" + name, (0.0, 0.0, 0.0), body)
    light.location = (0.0, 0.0, 0.0)
    return body


for wall_name, axis, fixed, low, high, kind in doors:
    width = high - low
    frame("DoorFrame_" + wall_name, axis, fixed, low, high)
    if kind == "double":
        door_leaf("DoorLeaf_Open_Entrance Left", axis, fixed, low, width / 2, False)
        door_leaf("DoorLeaf_Open_Entrance Right", axis, fixed, high, width / 2, False, True)
        continue
    style, label = kind.split(":")
    locked = style == "key"
    door_leaf(("DoorLeaf_Key_" if locked else "DoorLeaf_Open_") + label, axis, fixed, low, width, locked)
    if locked:
        if axis == "x":
            reader(label, high + 0.4, fixed - WALL / 2 - 0.01, 0.0)
        else:
            reader(label, fixed - WALL / 2 - 0.01, high + 0.4, -90.0)


def pedestal(shape, width, depth, height, made="wood"):
    shape.span((-width / 2, -depth / 2, 0.0), (width / 2, depth / 2, 0.08), PALETTE["trim"])
    shape.span((-width / 2 + 0.04, -depth / 2 + 0.04, 0.08), (width / 2 - 0.04, depth / 2 - 0.04, height - 0.05),
               PALETTE[made])
    shape.span((-width / 2, -depth / 2, height - 0.05), (width / 2, depth / 2, height), PALETTE["trim"])


def case(shape, width, depth, base, glass):
    pedestal(shape, width, depth, base, "darkwood")
    shape.span((-width / 2 + 0.03, -depth / 2 + 0.03, base), (width / 2 - 0.03, depth / 2 - 0.03, base + glass),
               PALETTE["glass"])
    for x in (-width / 2 + 0.03, width / 2 - 0.03):
        for y in (-depth / 2 + 0.03, depth / 2 - 0.03):
            shape.span((x - 0.02, y - 0.02, base), (x + 0.02, y + 0.02, base + glass), PALETTE["brass"])
    shape.span((-width / 2, -depth / 2, base + glass), (width / 2, depth / 2, base + glass + 0.05), PALETTE["trim"])


def loft(shape, sections, made, matrix=None, sides=8):
    rings = []
    for y, half, bottom, top in sections:
        ring = []
        middle = (bottom + top) / 2
        tall = (top - bottom) / 2
        for k in range(sides):
            angle = 2 * math.pi * k / sides + math.pi / sides
            ring.append((math.cos(angle) * half / math.cos(math.pi / sides), y,
                         middle + math.sin(angle) * tall / math.cos(math.pi / sides)))
        rings.append(ring)
    points = [point for ring in rings for point in ring]
    faces = [tuple(range(sides)), tuple(reversed(range((len(rings) - 1) * sides, len(rings) * sides)))]
    for r in range(len(rings) - 1):
        for k in range(sides):
            a = r * sides + k
            b = r * sides + (k + 1) % sides
            faces.append((a, b, b + sides, a + sides))
    shape.polygon(points, faces, made, matrix)


def skull_width(sections, y):
    for (y0, w0, _, _), (y1, w1, _, _) in zip(sections, sections[1:]):
        if y0 <= y <= y1:
            return w0 + (w1 - w0) * (y - y0) / (y1 - y0)
    return sections[-1][1]


def hole(shape, sections, y, z, length, height, matrix):
    half = skull_width(sections, y) + 0.012
    shape.span((-half, y - length / 2, z - height / 2), (half, y + length / 2, z + height / 2), PALETTE["black"], matrix)


def trex_skull(shape, matrix):
    upper = [(-0.62, 0.24, 0.30, 0.6), (-0.52, 0.33, 0.2, 0.72), (-0.32, 0.37, 0.16, 0.76),
             (-0.08, 0.33, 0.15, 0.71), (0.16, 0.26, 0.15, 0.62), (0.40, 0.21, 0.15, 0.53),
             (0.62, 0.18, 0.16, 0.45), (0.80, 0.15, 0.17, 0.39), (0.90, 0.09, 0.21, 0.33)]
    loft(shape, upper, PALETTE["bone"], matrix)
    hole(shape, upper, -0.14, 0.55, 0.16, 0.16, matrix)
    hole(shape, upper, 0.2, 0.4, 0.3, 0.13, matrix)
    hole(shape, upper, -0.44, 0.52, 0.13, 0.22, matrix)
    hole(shape, upper, 0.84, 0.31, 0.06, 0.05, matrix)
    for side in (-1, 1):
        shape.box((side * 0.2, -0.17, 0.74), (0.12, 0.2, 0.08), PALETTE["boneshade"], matrix, (0.5, 0.6))
        shape.box((side * 0.25, -0.43, 0.74), (0.1, 0.18, 0.1), PALETTE["boneshade"], matrix, (0.6, 0.6))
    shape.box((0.0, 0.25, 0.56), (0.1, 0.75, 0.03), PALETTE["boneshade"], matrix)

    jaw = matrix @ Matrix.Translation((0.0, -0.5, 0.22)) @ Matrix.Rotation(math.radians(-9), 4, "X") \
        @ Matrix.Translation((0.0, 0.5, -0.22))
    lower = [(-0.58, 0.28, 0.08, 0.27), (-0.34, 0.27, 0.02, 0.2), (-0.05, 0.24, 0.0, 0.16),
             (0.25, 0.20, 0.02, 0.14), (0.55, 0.16, 0.04, 0.14), (0.80, 0.11, 0.06, 0.14)]
    loft(shape, lower, PALETTE["boneshade"], jaw)
    hole(shape, lower, -0.36, 0.13, 0.16, 0.06, jaw)

    for side in (-1, 1):
        for i in range(8):
            y = -0.02 + i * 0.11
            length = 0.13 - abs(i - 2.5) * 0.012
            x = side * (skull_width(upper, y) - 0.035)
            shape.cylinder((x, y, 0.17), 0.026, -length, PALETTE["white"], 5, 0.0, matrix=matrix)
        for i in range(7):
            y = 0.02 + i * 0.11
            x = side * (skull_width(lower, y) - 0.03)
            shape.cylinder((x, y, 0.13), 0.022, 0.09, PALETTE["white"], 5, 0.0, matrix=jaw)


def skull_mount(shape, matrix):
    shape.cylinder((0.0, -0.25, 0.0), 0.025, 0.36, PALETTE["darksteel"], 6, matrix=matrix)
    shape.span((-0.06, -0.31, 0.32), (0.06, -0.19, 0.37), PALETTE["darksteel"], matrix)


def skull_display(shape):
    pedestal(shape, 2.4, 1.8, 0.9, "darkwood")
    shape.span((-1.15, -0.85, 0.9), (1.15, 0.85, 2.45), PALETTE["glass"])
    for x in (-1.15, 1.15):
        for y in (-0.85, 0.85):
            shape.span((x - 0.03, y - 0.03, 0.9), (x + 0.03, y + 0.03, 2.45), PALETTE["brass"])
    shape.span((-1.2, -0.9, 2.45), (1.2, 0.9, 2.52), PALETTE["trim"])
    shape.span((-0.45, -0.45, 0.9), (0.45, 0.45, 1.05), PALETTE["stone"])
    pose = Matrix.Translation((0.0, 0.0, 1.05)) @ Matrix.Rotation(math.radians(125), 4, "Z") \
        @ Matrix.Translation((0.0, -0.14, 0.0))
    skull_mount(shape, pose)
    trex_skull(shape, pose @ Matrix.Translation((0.0, 0.0, 0.28)))
    shape.span((-0.3, -0.92, 0.35), (0.3, -0.9, 0.6), PALETTE["brass"])


def raptor(shape):
    shape.span((-1.5, -0.5, 0.0), (1.5, 0.5, 0.25), PALETTE["stone"])
    spine = [(-1.3, 0.0, 1.2), (-0.8, 0.0, 1.15), (-0.3, 0.0, 1.1), (0.2, 0.0, 1.12), (0.6, 0.0, 1.3), (0.9, 0.0, 1.55)]
    for x, y, z in spine:
        shape.box((x, y, z), (0.18, 0.1, 0.1), PALETTE["bone"])
    for i in range(4):
        x = -0.3 + i * 0.18
        for side in (-1, 1):
            shape.box((x, side * 0.12, 0.95), (0.04, 0.04, 0.32), PALETTE["bone"])
    for side in (-1, 1):
        shape.box((-0.1, side * 0.15, 0.85), (0.08, 0.08, 0.5), PALETTE["bone"])
        shape.box((0.0, side * 0.15, 0.45), (0.07, 0.07, 0.45), PALETTE["bone"])
        shape.box((0.08, side * 0.15, 0.28), (0.22, 0.08, 0.05), PALETTE["bone"])
        shape.box((0.7, side * 0.1, 1.15), (0.05, 0.05, 0.25), PALETTE["bone"])
    shape.box((1.15, 0.0, 1.62), (0.4, 0.16, 0.16), PALETTE["bone"], taper=(0.8, 0.7))
    shape.span((1.1, -0.05, 1.5), (1.35, 0.05, 1.55), PALETTE["boneshade"])
    shape.box((-1.8, 0.0, 1.25), (0.5, 0.06, 0.06), PALETTE["bone"])
    shape.box((-2.25, 0.0, 1.3), (0.4, 0.05, 0.05), PALETTE["bone"])
    shape.box((0.0, 0.0, 0.6), (0.05, 0.05, 0.7), PALETTE["steel"])


def wall_case(shape):
    shape.span((-0.8, -0.25, 0.0), (0.8, 0.25, 0.9), PALETTE["darkwood"])
    shape.span((-0.78, -0.23, 0.9), (0.78, 0.23, 1.6), PALETTE["glass"])
    shape.span((-0.8, -0.25, 1.6), (0.8, 0.25, 1.66), PALETTE["trim"])
    for i, x in enumerate((-0.45, 0.0, 0.45)):
        shape.cylinder((x, 0.0, 0.9), 0.06, 0.04, PALETTE["stone"], 8)
        shape.cylinder((x, 0.0, 0.94), 0.13 - i * 0.02, 0.05, PALETTE["boneshade"], 10, 0.09 - i * 0.02)
        shape.cylinder((x, 0.0, 0.99), 0.06, 0.03, PALETTE["bone"], 10, 0.02)


def stanchion(shape, length):
    for x in (0.0, length):
        shape.cylinder((x, 0.0, 0.0), 0.16, 0.04, PALETTE["brass"], 10)
        shape.cylinder((x, 0.0, 0.04), 0.03, 0.9, PALETTE["brass"], 8)
        shape.ball((x, 0.0, 0.97), 0.05, PALETTE["brass"], 8, 4)
    shape.cylinder((0.0, 0.0, 0.85), 0.025, length, PALETTE["rope"], 6, axis="X")


def metal_detector(shape):
    for x in (-0.55, 0.55):
        shape.span((x - 0.1, -0.25, 0.0), (x + 0.1, 0.25, 2.2), PALETTE["concrete"])
        shape.span((x - 0.11, -0.12, 1.4), (x + 0.11, 0.12, 1.5), PALETTE["readerlight"])
    shape.span((-0.65, -0.25, 2.2), (0.65, 0.25, 2.45), PALETTE["concrete"])
    shape.span((-0.2, -0.26, 2.27), (0.2, -0.25, 2.38), PALETTE["sign"])


def checkpoint_desk(shape):
    shape.span((-1.2, -0.4, 0.0), (1.2, 0.4, 1.0), PALETTE["wood"])
    shape.span((-1.25, -0.45, 1.0), (1.25, 0.45, 1.06), PALETTE["trim"])
    shape.span((-0.35, 0.0, 1.06), (0.35, 0.05, 1.5), PALETTE["black"])
    shape.span((-0.31, -0.005, 1.1), (0.31, 0.0, 1.46), PALETTE["screen"])
    shape.span((0.5, -0.6, 0.0), (1.9, 0.0, 0.75), PALETTE["steel"])
    shape.span((0.6, -0.55, 0.75), (1.8, -0.05, 1.15), PALETTE["darksteel"])


def camera(shape):
    shape.span((-0.08, 0.0, -0.08), (0.08, 0.04, 0.08), PALETTE["darksteel"])
    shape.box((0.0, -0.2, -0.12), (0.04, 0.4, 0.04), PALETTE["darksteel"])
    shape.box((0.0, -0.45, -0.22), (0.16, 0.32, 0.14), PALETTE["white"])
    shape.cylinder((0.0, -0.61, -0.22), 0.05, 0.03, PALETTE["black"], 8, axis="Y")
    shape.span((0.05, -0.32, -0.15), (0.07, -0.3, -0.13), PALETTE["readerlight"])


def telescope(shape):
    for angle in (0, 120, 240):
        rad = math.radians(angle)
        leg = Matrix.Translation((0.0, 0.0, 1.1)) @ Matrix.Rotation(rad, 4, "Z") @ Matrix.Rotation(math.radians(160), 4, "X")
        shape.cylinder((0.0, 0.0, 0.0), 0.025, 1.18, PALETTE["darkwood"], 6, matrix=leg)
    tube = Matrix.Translation((0.0, 0.0, 1.15)) @ Matrix.Rotation(math.radians(-60), 4, "X")
    shape.cylinder((0.0, -0.5, 0.0), 0.07, 1.3, PALETTE["brass"], 10, 0.1, matrix=tube)
    shape.cylinder((0.0, -0.55, 0.0), 0.04, 0.1, PALETTE["black"], 8, matrix=tube)


def binoculars_case(shape):
    case(shape, 0.9, 0.7, 0.95, 0.5)
    for side in (-0.06, 0.06):
        shape.cylinder((side, -0.1, 1.05), 0.045, 0.2, PALETTE["black"], 8, axis="Y")
    shape.span((-0.03, -0.02, 1.05), (0.03, 0.04, 1.11), PALETTE["brass"])


def golden_rose_case(shape):
    case(shape, 0.8, 0.8, 1.0, 0.6)
    shape.cylinder((0.0, 0.0, 1.0), 0.015, 0.3, PALETTE["gold"], 6)
    shape.ball((0.0, 0.0, 1.36), 0.07, PALETTE["gold"], 8, 5, (1.0, 1.0, 0.8))
    for angle in range(0, 360, 72):
        rad = math.radians(angle)
        shape.ball((math.cos(rad) * 0.06, math.sin(rad) * 0.06, 1.33), 0.04, PALETTE["gold"], 6, 4)
    shape.box((0.06, 0.0, 1.18), (0.1, 0.02, 0.04), PALETTE["gold"])


def duffel_stack(shape):
    for i, (x, y, z) in enumerate(((0.0, 0.0, 0.0), (0.7, 0.05, 0.0), (0.35, 0.0, 0.32))):
        shape.box((x, y, z + 0.16), (0.65, 0.32, 0.32), PALETTE["duffel"], taper=(0.9, 0.8))
        shape.span((x - 0.15, y - 0.02, z + 0.32), (x + 0.15, y + 0.02, z + 0.4), PALETTE["black"])
        shape.span((x - 0.33, y - 0.165, z + 0.12), (x + 0.33, y - 0.155, z + 0.16), PALETTE["red"])


def shelf(shape):
    for x in (-0.9, 0.9):
        shape.span((x - 0.03, -0.25, 0.0), (x + 0.03, 0.25, 1.9), PALETTE["steel"])
    for z in (0.1, 0.6, 1.1, 1.6):
        shape.span((-0.9, -0.25, z), (0.9, 0.25, z + 0.04), PALETTE["steel"])
    shape.span((-0.7, -0.15, 0.64), (-0.3, 0.15, 0.9), PALETTE["terracotta"])
    shape.span((0.2, -0.18, 1.14), (0.75, 0.18, 1.4), PALETTE["concrete"])
    shape.span((-0.5, -0.15, 1.64), (0.1, 0.15, 1.8), PALETTE["blue"])


def stall_row(shape):
    for i in range(3):
        x = i * 1.1
        shape.span((x - 0.02, -0.75, 0.15), (x + 0.02, 0.75, 2.0), PALETTE["blue"])
        shape.span((x + 0.35, -0.2, 0.0), (x + 0.75, 0.25, 0.42), PALETTE["white"])
        shape.span((x + 0.4, 0.25, 0.42), (x + 0.7, 0.4, 0.8), PALETTE["white"])
    shape.span((3.28, -0.75, 0.15), (3.32, 0.75, 2.0), PALETTE["blue"])


def sinks(shape):
    shape.span((-1.2, -0.3, 0.0), (1.2, 0.3, 0.85), PALETTE["darkwood"])
    shape.span((-1.25, -0.32, 0.85), (1.25, 0.32, 0.9), PALETTE["marble"])
    for x in (-0.6, 0.6):
        shape.span((x - 0.22, -0.18, 0.86), (x + 0.22, 0.18, 0.91), PALETTE["white"])
        shape.cylinder((x, 0.22, 0.9), 0.02, 0.2, PALETTE["steel"], 6)
        shape.cylinder((x, 0.22, 1.1), 0.015, 0.14, PALETTE["steel"], 6, axis="Y", matrix=Matrix.Translation((0, -0.14, 0)))
    shape.span((-1.2, 0.28, 1.2), (1.2, 0.3, 2.1), PALETTE["mirror"])


def security_desk(shape):
    shape.span((-1.6, -0.45, 0.0), (1.6, 0.45, 0.78), PALETTE["darksteel"])
    shape.span((-1.65, -0.5, 0.78), (1.65, 0.5, 0.82), PALETTE["black"])
    for i, x in enumerate((-1.1, -0.37, 0.37, 1.1)):
        shape.span((x - 0.33, 0.2, 0.82), (x + 0.33, 0.27, 1.25), PALETTE["black"])
        shape.span((x - 0.3, 0.195, 0.85), (x + 0.3, 0.2, 1.22), PALETTE["screen"])
        shape.span((x - 0.33, 0.2, 1.27), (x + 0.33, 0.27, 1.7), PALETTE["black"])
        shape.span((x - 0.3, 0.195, 1.3), (x + 0.3, 0.2, 1.67), PALETTE["screen"])
    shape.span((-0.3, -0.2, 0.82), (0.3, 0.05, 0.84), PALETTE["black"])


def chair(shape):
    shape.cylinder((0.0, 0.0, 0.0), 0.28, 0.05, PALETTE["black"], 5)
    shape.cylinder((0.0, 0.0, 0.05), 0.03, 0.4, PALETTE["steel"], 6)
    shape.span((-0.25, -0.25, 0.45), (0.25, 0.25, 0.55), PALETTE["fabric"])
    shape.span((-0.25, 0.2, 0.55), (0.25, 0.28, 1.1), PALETTE["fabric"])


def server_rack(shape):
    shape.span((-0.35, -0.4, 0.0), (0.35, 0.4, 2.0), PALETTE["black"])
    for z in (0.3, 0.6, 0.9, 1.2, 1.5, 1.8):
        shape.span((-0.3, -0.41, z), (0.3, -0.4, z + 0.18), PALETTE["darksteel"])
        shape.span((0.18, -0.415, z + 0.06), (0.22, -0.41, z + 0.1), PALETTE["screen"])


def gun_table(shape):
    shape.span((-0.9, -0.4, 0.0), (0.9, 0.4, 0.82), PALETTE["steel"])
    shape.span((-0.95, -0.45, 0.82), (0.95, 0.45, 0.86), PALETTE["darksteel"])


def gold_stack(shape):
    pedestal(shape, 1.2, 0.8, 0.5, "darkwood")
    for layer in range(3):
        for i in range(4 - layer):
            x = -0.36 + i * 0.24 + layer * 0.12
            shape.box((x, 0.0, 0.55 + layer * 0.09), (0.2, 0.42, 0.09), PALETTE["gold"], taper=(0.75, 0.85))


def safe(shape):
    shape.span((-0.5, -0.45, 0.0), (0.5, 0.45, 1.3), PALETTE["darksteel"])
    shape.cylinder((0.0, -0.46, 0.8), 0.12, 0.04, PALETTE["steel"], 12, axis="Y", matrix=Matrix.Translation((0, 0, 0)))
    shape.span((0.25, -0.5, 0.55), (0.32, -0.45, 0.95), PALETTE["steel"])


def crown_case(shape):
    case(shape, 0.9, 0.9, 1.05, 0.6)
    shape.cylinder((0.0, 0.0, 1.05), 0.16, 0.1, PALETTE["gold"], 10, 0.17)
    for angle in range(0, 360, 45):
        rad = math.radians(angle)
        shape.cylinder((math.cos(rad) * 0.15, math.sin(rad) * 0.15, 1.15), 0.035, 0.1, PALETTE["gold"], 4, 0.0)
    shape.ball((0.0, -0.17, 1.1), 0.03, PALETTE["ruby"], 6, 4)


def vase(shape, color="terracotta"):
    pedestal(shape, 0.6, 0.6, 0.9, "stone")
    profile = [(0.08, 0.0), (0.17, 0.12), (0.2, 0.3), (0.12, 0.48), (0.09, 0.58), (0.13, 0.64)]
    for (r0, z0), (r1, z1) in zip(profile, profile[1:]):
        shape.cylinder((0.0, 0.0, 0.9 + z0), r0, z1 - z0, PALETTE[color], 10, r1)


def sarcophagus(shape):
    shape.span((-1.2, -0.6, 0.0), (1.2, 0.6, 0.3), PALETTE["stone"])
    shape.box((0.0, 0.0, 0.62), (2.0, 0.7, 0.64), PALETTE["gold"], taper=(0.95, 0.8))
    shape.box((0.72, 0.0, 1.0), (0.5, 0.56, 0.16), PALETTE["gold"], taper=(0.8, 0.8))
    shape.span((0.62, -0.36, 0.5), (0.98, 0.36, 0.95), PALETTE["blue"])
    shape.span((-0.6, -0.36, 0.5), (0.4, 0.36, 0.92), PALETTE["blue"])


def statue(shape):
    shape.span((-0.4, -0.4, 0.0), (0.4, 0.4, 0.6), PALETTE["stone"])
    shape.span((-0.18, -0.12, 0.6), (0.18, 0.12, 1.4), PALETTE["marble"])
    shape.span((-0.22, -0.14, 1.4), (0.22, 0.14, 1.95), PALETTE["marble"])
    shape.span((-0.32, -0.08, 1.4), (-0.22, 0.08, 1.9), PALETTE["marble"])
    shape.span((0.22, -0.08, 1.55), (0.32, 0.08, 2.15), PALETTE["marble"])
    shape.ball((0.0, 0.0, 2.12), 0.14, PALETTE["marble"], 8, 5)


def painting(shape, art):
    shape.span((-0.75, 0.0, 1.3), (0.75, 0.06, 2.4), PALETTE["brass"])
    shape.span((-0.65, -0.02, 1.4), (0.65, 0.0, 2.3), PALETTE[art])
    colors = {"paintingA": ("brass", "paintingC", "blue"), "paintingB": ("gold", "terracotta", "paintingA"), "paintingC": ("marble", "blue", "green")}
    sun, ridge, shadow = colors[art]
    shape.cylinder((0.27, -0.036, 2.06), 0.13, 0.012, PALETTE[sun], 32, axis="Y")
    for row, color in enumerate((ridge, shadow)):
        y = -0.048 - row * 0.014
        line = [(-0.64, 1.58), (-0.41, 1.90), (-0.23, 1.78), (0.03, 2.03), (0.34, 1.77), (0.64, 1.90)]
        points = [(x, y, z - row * (0.12 + 0.06 * math.sin(i))) for i, (x, z) in enumerate(line)]
        for a, b in zip(points, points[1:]):
            shape.polygon([a, b, (b[0], y, 1.41), (a[0], y, 1.41)], [(0, 1, 2, 3), (3, 2, 1, 0)], PALETTE[color])


def bench(shape):
    for x in (-0.7, 0.7):
        shape.span((x - 0.05, -0.2, 0.0), (x + 0.05, 0.2, 0.42), PALETTE["black"])
    shape.span((-0.85, -0.22, 0.42), (0.85, 0.22, 0.48), PALETTE["wood"])


def plant(shape):
    shape.cylinder((0.0, 0.0, 0.0), 0.22, 0.45, PALETTE["terracotta"], 8, 0.27)
    shape.ball((0.0, 0.0, 0.8), 0.38, PALETTE["leaf"], 7, 4, (1.0, 1.0, 1.2))
    shape.ball((0.15, 0.1, 1.1), 0.22, PALETTE["green"], 6, 4)


def meteorite(shape):
    pedestal(shape, 1.4, 1.4, 0.6, "stone")
    shape.ball((0.0, 0.0, 1.05), 0.5, PALETTE["rock"], 7, 5, (1.2, 0.9, 0.85))
    shape.ball((0.25, 0.2, 1.3), 0.25, PALETTE["rock"], 6, 4)


def gem_case(shape, gem):
    case(shape, 0.8, 0.8, 1.0, 0.55)
    shape.cylinder((0.0, 0.0, 1.0), 0.03, 0.12, PALETTE[gem], 6, 0.1)
    shape.cylinder((0.0, 0.0, 1.12), 0.1, 0.1, PALETTE[gem], 6, 0.0)


def mammoth_tusks(shape):
    shape.span((-1.4, -0.5, 0.0), (1.4, 0.5, 0.35), PALETTE["stone"])
    for side in (-1, 1):
        for i in range(6):
            angle = math.radians(i * 22)
            x = side * (0.25 + math.sin(angle) * 0.8)
            z = 0.4 + (1.0 - math.cos(angle)) * 0.9 + i * 0.05
            shape.box((x, 0.0, z), (0.18, 0.18 - i * 0.015, 0.28), PALETTE["bone"])
    shape.box((0.0, 0.0, 0.55), (0.6, 0.45, 0.4), PALETTE["boneshade"])


def sign(shape, color="sign"):
    shape.span((-0.35, -0.02, 2.55), (0.35, 0.02, 2.8), PALETTE[color])


def trash(shape):
    shape.cylinder((0.0, 0.0, 0.0), 0.22, 0.7, PALETTE["darksteel"], 8, 0.24)


def keycard(shape):
    shape.span((-0.043, -0.027, 0.0), (0.043, 0.027, 0.004), PALETTE["card"])
    shape.span((-0.043, 0.004, 0.0035), (0.043, 0.02, 0.0045), PALETTE["blue"])
    shape.span((-0.032, -0.018, 0.0035), (-0.02, -0.006, 0.0045), PALETTE["gold"])
    shape.span((0.0, -0.02, 0.0035), (0.034, -0.014, 0.0042), PALETTE["black"])


place("Skull Display", skull_display, (20.0, 14.6))
place("Raptor Skeleton", raptor, (19.8, 18.3))
place("Raptor Skeleton East", raptor, (24.6, 16.6), 180.0)
for i, x in enumerate((17.3, 20.7, 24.2, 27.4)):
    place("Fossil Wall Case %d" % (i + 1), wall_case, (x, 20.75))
place("Fossil Wall Case West", wall_case, (14.75, 10.8), -90.0)
place("Fossil Wall Case East", wall_case, (28.45, 17.5), 90.0)
place("Fossil Bench", bench, (20.0, 11.2))
place("Fossil Plant", plant, (15.0, 9.0))
place("Fossil Plant North", plant, (15.0, 20.6))

place("Rope IN", lambda s: stanchion(s, 1.8), (22.7, 7.4))
place("Rope OUT", lambda s: stanchion(s, 1.6), (16.7, 7.4))
place("Queue Rope A", lambda s: stanchion(s, 2.4), (20.0, 2.4))
place("Queue Rope B", lambda s: stanchion(s, 2.4), (20.0, 4.0))
place("Metal Detector Left", metal_detector, (21.0, 5.6))
place("Metal Detector Right", metal_detector, (24.2, 5.6))
place("Checkpoint Desk", checkpoint_desk, (17.4, 5.2), 180.0)
place("Lobby Bench", bench, (16.0, 1.2))
place("Lobby Plant West", plant, (14.9, 0.6))
place("Lobby Plant East", plant, (25.0, 0.6))
place("Lobby Trash", trash, (19.2, 0.5))
place("Exit Sign", sign, (17.5, 7.86))
place("Entrance Sign", lambda s: sign(s, "blue"), (23.6, 7.86))

place("Telescope", telescope, (26.4, 10.3), 30.0)
place("Binoculars Case", binoculars_case, (29.4, 10.2))
place("Golden Rose Case", golden_rose_case, (31.4, 7.5))
place("History Painting", lambda s: painting(s, "paintingB"), (29.2, 6.74), 180.0)
place("History Bench", bench, (29.2, 7.4))

place("Duffel Bags", duffel_stack, (26.3, 5.4))
place("Storage Shelf", shelf, (31.0, 6.25), 180.0)

place("Washroom Stalls", stall_row, (28.6, 3.55))
place("Washroom Sinks", sinks, (26.0, 2.0), 90.0)
place("Washroom Plant", plant, (32.3, 0.5))

place("Gem Case Emerald", lambda s: gem_case(s, "gem"), (34.6, 6.6))
place("Gem Case Ruby", lambda s: gem_case(s, "ruby"), (37.2, 6.6))
place("Gallery A Painting", lambda s: painting(s, "paintingA"), (33.9, 10.86))
place("Gallery A Bench", bench, (38.2, 9.6), 90.0)
place("Gallery B Painting North", lambda s: painting(s, "paintingC"), (40.2, 10.86))
place("Gallery B Painting East", lambda s: painting(s, "paintingB"), (44.94, 7.8), -90.0)
place("Statue East", statue, (41.0, 9.8))
place("Gem Case Sapphire", lambda s: gem_case(s, "gem"), (43.6, 9.8))

place("Crown Case", crown_case, (42.1, 2.2))
place("Gold Stack West", gold_stack, (40.2, 0.8))
place("Gold Stack East", gold_stack, (44.1, 1.5), 90.0)
place("Vault Safe", safe, (44.3, 3.6), 180.0)

place("Corridor Shelf", shelf, (34.2, 0.35))
place("Corridor Trash", trash, (38.6, 4.0))

place("Meteorite", meteorite, (33.0, 16.8))
place("Mammoth Tusks", mammoth_tusks, (34.2, 19.0))
place("Hall Bench", bench, (32.0, 15.0), 90.0)
place("Hall Plant", plant, (29.4, 20.6))
place("Hall Plant East", plant, (44.6, 11.6))

place("Security Desk", security_desk, (41.6, 20.4), 180.0)
place("Security Chair", chair, (41.6, 19.3))
place("Server Rack", server_rack, (44.6, 18.8), 90.0)
place("Gun Table", gun_table, (39.3, 18.4), 90.0)

for i, (x, z) in enumerate(((2.5, 4.0), (2.5, 10.0), (2.5, 16.0), (6.5, 7.0), (6.5, 13.0))):
    place("Vase %d" % (i + 1), lambda s, c=("terracotta", "stone", "terracotta", "gold", "blue")[i]: vase(s, c), (x, z))
place("Sarcophagus", sarcophagus, (9.8, 10.6), 90.0)
place("Statue West", statue, (11.8, 18.6))
place("Statue West South", statue, (11.8, 2.6))
for i, (y, art) in enumerate(((4.0, "paintingA"), (10.0, "paintingB"), (16.0, "paintingC"))):
    place("West Painting %d" % (i + 1), lambda s, a=art: painting(s, a), (0.16, y), 90.0)
place("West Bench", bench, (6.5, 10.0), 90.0)
place("West Plant", plant, (13.7, 20.6))

cameras = [
    ("Camera Fossil NW", 14.45, 21.05, 45.0),
    ("Camera Fossil NE", 28.75, 21.05, 315.0),
    ("Camera Fossil SW", 14.45, 8.15, 135.0),
    ("Camera Fossil S", 25.45, 8.15, 225.0),
    ("Camera Hall", 33.0, 21.05, 20.0),
    ("Camera Security", 38.05, 15.85, 315.0),
    ("Camera Lobby", 25.45, 0.15, 225.0),
    ("Camera Vault", 39.25, 4.25, 45.0),
]
for name, x, y, facing in cameras:
    place(name, camera, (x, y, 3.6), facing)

card = Shape()
keycard(card)
template = card.build("Keycard", (0.0, 0.0, 0.0), holder("Props"))
template.location = (22.4, -4.0, -1.0)

spawns = {
    "The Thief": (22.4, -3.0, 0.0),
    "Patrol Officer": (17.0, 10.0, 0.0),
    "Traffic Officer": (27.0, 8.8, 0.0),
    "Tactical Officer": (30.6, 12.5, 0.0),
}
for name, (x, y, facing) in spawns.items():
    marker("Spawn_" + name, x, y, FLOOR_TOP, facing)

routes = {
    "Patrol Officer": [(17.0, 10.0), (16.6, 19.8), (27.6, 19.8), (27.6, 12.3), (23.6, 11.6), (23.6, 9.4)],
    "Traffic Officer": [(27.0, 8.8), (36.0, 9.3), (36.0, 8.0), (43.4, 8.0), (43.4, 5.6), (35.0, 5.6), (35.0, 9.3)],
    "Tactical Officer": [(30.6, 12.5), (37.0, 12.5), (44.0, 12.5), (44.0, 14.9), (37.0, 14.9), (37.0, 20.2), (30.6, 20.2)],
}
for name, points in routes.items():
    for i, (x, y) in enumerate(points):
        marker("Route_%s_%02d" % (name, i), x, y)

props = {
    "AR Rifle": (39.3, 18.0, 0.9),
    "Pistol": (39.3, 18.8, 0.9),
    "Lockpick": (30.4, 6.25, 0.68),
    "Flashlight": (30.9, 6.25, 0.68),
    "Broom": (32.2, 2.2, 0.05),
    "Fire Extinguisher": (14.75, 1.6, 0.05),
    "Throwable Bottle": (19.6, 0.5, 0.05),
}
for name, (x, y, z) in props.items():
    marker("Place_" + name, x, y, z)

district = os.path.join(ROOT, "museum_district.py")
with open(district, encoding="utf-8") as source:
    exec(compile(source.read(), district, "exec"))
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=BLEND)
os.makedirs(os.path.dirname(EXPORT), exist_ok=True)
for item in bpy.context.view_layer.objects:
    item.select_set(item.name in group("Museum").all_objects)
bpy.ops.export_scene.fbx(
    filepath=EXPORT,
    use_selection=True,
    object_types={"MESH", "EMPTY"},
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z",
    axis_up="Y",
    bake_space_transform=False,
    mesh_smooth_type="FACE",
    use_mesh_modifiers=True,
    add_leaf_bones=False,
    path_mode="COPY",
)
print("EXPORTED", EXPORT, len(group("Museum").all_objects), "objects")
