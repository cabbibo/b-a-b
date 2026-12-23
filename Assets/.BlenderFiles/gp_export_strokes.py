# Export Grease Pencil objects' strokes ( with the Quill orientation gp_to_mesh_lod.py stamped on them )
# as .gpstrokes files for Unity's GPStrokesImporter -> QuillStrokes -> QuillGPURenderer.
#
# Read only : never saves the .blend. Run headless :
#   blender -b Canyon1.blend --python gp_export_strokes.py -- <out dir> <name> <name> ...
# ( no names = every GP object under the "Temple" empty )
#
# Points are in the GP object's LOCAL space ( layer transforms applied ), the same space as its
# <name>_LOD0 mesh in the FBX export , so in Unity they line up with that mesh's transform.
#
# Format ( little endian ) :
#   'GPS1' , int strokes , int points
#   per stroke : int count , int brush ( Quill numbers : 1 ribbon 2 cylinder 3 ellipse 4 cube )
#   per point  : 11 floats : position 3 , quill normal 3 , rgb 3 , opacity , radius
#   then the LOD0 mesh's local bounds : 6 floats min xyz , max xyz ( all 0 if none ) , for checking

import bpy, struct, sys, os
import numpy as np

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
out_dir = argv[0] if argv else os.path.join(os.path.dirname(bpy.data.filepath), 'GPStrokesExport')
names = argv[1:]

if not names:
    t = bpy.data.objects.get('Temple')
    names = [c.name for c in t.children if c.type == 'GREASEPENCIL'] if t else []

os.makedirs(out_dir, exist_ok=True)


def bulk(attrs, name, n, width, fill):
    a = attrs.get(name)
    if a is None or n == 0:
        return np.full((n, width), fill, dtype=np.float32) if width > 1 else np.full(n, fill, dtype=np.float32)
    key = 'vector' if a.data_type == 'FLOAT_VECTOR' else 'color' if a.data_type == 'FLOAT_COLOR' else 'value'
    arr = np.empty(n * width, dtype=np.float32 if a.data_type.startswith('FLOAT') else np.int32)
    a.data.foreach_get(key, arr)
    return arr.reshape(n, width) if width > 1 else arr


for name in names:
    ob = bpy.data.objects.get(name)
    if ob is None or ob.type != 'GREASEPENCIL':
        print('GPEXPORT skip', name, 'not a GP object')
        continue

    counts, brushes, chunks = [], [], []
    for L in ob.data.layers:
        if L.hide or len(L.frames) == 0:
            continue
        dr = L.frames[0].drawing
        attrs = dr.attributes
        npts = len(attrs['position'].data) if 'position' in attrs else 0
        if npts == 0:
            continue

        offsets = np.empty(len(dr.strokes) + 1, dtype=np.int32)
        dr.curve_offsets.foreach_get('value', offsets)
        ncurves = len(offsets) - 1

        pos = bulk(attrs, 'position', npts, 3, 0)
        nrm = bulk(attrs, 'quill_normal', npts, 3, 0)
        col = bulk(attrs, 'vertex_color', npts, 4, 1)
        opa = bulk(attrs, 'opacity', npts, 1, 1)
        rad = bulk(attrs, 'radius', npts, 1, .01)
        brush = bulk(attrs, 'quill_brush', ncurves, 1, 2).astype(np.int32) if 'quill_brush' in attrs else np.full(ncurves, 2, np.int32)

        # layer transform into object space
        m = np.array(L.matrix_local, dtype=np.float64)
        if not np.allclose(m, np.eye(4)):
            pos = (pos @ m[:3, :3].T + m[:3, 3]).astype(np.float32)
            nrm = (nrm @ m[:3, :3].T).astype(np.float32)
            rad = rad * float(np.cbrt(abs(np.linalg.det(m[:3, :3]))))

        pts = np.concatenate([pos, nrm, col[:, :3], opa[:, None], rad[:, None]], axis=1).astype(np.float32)
        for c in range(ncurves):
            a, b = offsets[c], offsets[c + 1]
            if b - a < 2:
                continue
            counts.append(b - a)
            brushes.append(int(brush[c]) if 1 <= brush[c] <= 4 else 2)
            chunks.append(pts[a:b])

    lod0 = bpy.data.objects.get(name + '_LOD0')
    if lod0 is not None and lod0.type == 'MESH' and len(lod0.data.vertices):
        v = np.empty(len(lod0.data.vertices) * 3, dtype=np.float32)
        lod0.data.vertices.foreach_get('co', v)
        v = v.reshape(-1, 3)
        bounds = np.concatenate([v.min(0), v.max(0)])
    else:
        bounds = np.zeros(6, dtype=np.float32)

    path = os.path.join(out_dir, name + '.gpstrokes')
    total = int(sum(counts))
    with open(path, 'wb') as f:
        f.write(b'GPS1')
        f.write(struct.pack('<ii', len(counts), total))
        f.write(np.array([v for cb in zip(counts, brushes) for v in cb], dtype='<i4').tobytes())
        for ch in chunks:
            f.write(ch.astype('<f4').tobytes())
        f.write(bounds.astype('<f4').tobytes())

    allp = np.concatenate(chunks)[:, :3] if chunks else np.zeros((1, 3))
    print('GPEXPORT', name, 'strokes', len(counts), 'points', total,
          'gp bounds', np.round(allp.min(0), 3).tolist(), np.round(allp.max(0), 3).tolist(),
          'lod0 bounds', np.round(bounds, 3).tolist())
