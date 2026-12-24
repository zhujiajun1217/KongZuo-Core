"""Run with Blender in background, with UIAligned_PropLibrary.blend open."""
from pathlib import Path
import bpy, json, re
from mathutils import Vector

project = Path(bpy.data.filepath).parents[2]
src = project / "Assets/KongZuo"
stage = project / "Logs/PropsExport"
stage.mkdir(exist_ok=True, parents=True)
items = []
for file in src.glob("*/Items/*.asset"):
    if file.stem == "MaintenanceKeyTemplate":
        continue
    fields = dict(re.findall(r'^  (\w+): (.*)', file.read_text('utf8'), re.M))
    name = fields["title"]
    if name.startswith('"'):
        name = json.loads(name)
    col, = [c for c in bpy.data.collections if c.name.endswith(" · " + name)]
    id = fields["id"]
    meshes = [o.evaluated_get(bpy.context.evaluated_depsgraph_get()) for o in col.objects if o.type == "MESH"]
    pts = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
    low, high = [Vector([func(v[k] for v in pts) for k in range(3)]) for func in (min,max)]
    center = (low + high) / 2
    size = high - low
    groups = {}
    front, back = "", ""
    atlas = fields.get("imageIsAtlas") == "1"
    for o in meshes:
        me = o.data
        me.calc_loop_triangles()
        surfaces = []
        for i, mat in enumerate(me.materials):
            image = next((t.image for t in mat.node_tree.nodes if t.type == 'TEX_IMAGE'), None)
            if image:
                key = id + ("_map" if o.name.endswith("地图杂志封面") else "_front" if i == 0 else "_back")
                assert image.packed_file
                (stage / (key + ".src")).write_bytes(image.packed_file.data)
                if key.endswith("_front"): front = key
                if key.endswith("_back"): back = key
            else:
                key = "metal" if "黄铜" in mat.name else "binding" if "封面" in mat.name else "leather" if "皮革" in mat.name else "paper"
            surfaces.append(key)
        groups[o.name] = surfaces
    assert front or id == "c2.maintenance", id
    parts = {}
    for o in meshes:
        me = o.data
        for tri in me.loop_triangles:
            key = groups[o.name][tri.material_index]
            # Print the reverse on the outermost leaf. The Blender page core
            # otherwise hides the print on the underside of the top leaf.
            if back and tri.normal.z < -.99:
                key = back
            if key not in parts:
                parts[key] = dict(material=key, vertices=[], normals=[], uv=[])
            part = parts[key]
            for li in reversed(tri.loops):
                q = o.matrix_world @ me.vertices[me.loops[li].vertex_index].co - center
                n = o.matrix_world.to_3x3() @ me.corner_normals[li].vector
                n.normalize()
                u,v = q.x/size.x+.5, q.y/size.y+.5
                if key == back:
                    u = 1-u
                elif key == front or key.endswith("_map"):
                    u,v = me.uv_layers.active.data[li].uv
                    if atlas: v = 2*v-1
                part["vertices"].append(dict(x=q.x,y=q.y,z=-q.z))
                part["normals"].append(dict(x=n.x,y=n.y,z=-n.z))
                part["uv"].append(dict(x=u,y=v))
    items.append(dict(id=id, asset=file.relative_to(project).as_posix(), front=front, back=back,
                      atlas=atlas, parts=list(parts.values())))
    print(id, len(pts), list(parts))
assert len(items) == 19
(stage/"props.json").write_text(json.dumps(dict(items=items)), encoding='utf8')

