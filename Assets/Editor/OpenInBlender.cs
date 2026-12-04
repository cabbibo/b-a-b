using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/*

    Hierarchy right click > Open In Blender

    Opens the model behind the selected object in Blender : the model file a prefab instance comes
    from, otherwise the file its mesh ( or a child's ) comes from. .blend files open as they are,
    .fbx / .obj / .gltf / .glb / .dae / .stl / .ply get imported into an empty Blender scene.

    Saving back : imported models are set up so Ctrl+S in Blender exports straight back over the
    model ( .fbx / .obj / .gltf / .glb ), and Unity reimports it. Also File > Save Back To Unity.
    Blender's own .blend for it lives in project/Temp/BlenderWork ( outside Assets ), and the model
    as it was before is copied to project/Temp/BlenderBackups each time it's opened.

    Unity can't hide a menu item per selection, so with no model behind it the item is greyed out.

    Blender : the newest one in Program Files\Blender Foundation, or pick it once with
    Tools > Blender > Set Blender Path ( remembered per machine ).

*/
public static class OpenInBlender
{
    const string BlenderPathKey = "BeABird.BlenderPath";

    static readonly string[] ModelExtensions = { ".blend" , ".fbx" , ".obj" , ".gltf" , ".glb" , ".dae" , ".stl" , ".ply" };


    // priority 10 - 49 puts it in the hierarchy's right click menu
    [MenuItem( "GameObject/Open In Blender" , false , 20 )]
    static void Open()
    {
        string model = ModelPath( Selection.activeGameObject );

        if ( model == null ) {
            return;
        }

        string blender = BlenderPath();

        if ( blender == null ) {
            Debug.LogWarning( "[Open In Blender] Couldn't find Blender. Pick it with Tools > Blender > Set Blender Path" );
            return;
        }

        string full = Path.GetFullPath( model );
        string args;

        // just the part that was picked ( the rest is hidden, still there, still saved back )
        string[] isolate = IsolateNames( Selection.activeGameObject );
        string script = Path.Combine( Path.GetTempPath() , "unity_open_in_blender.py" );

        if ( Path.GetExtension( full ).ToLower() == ".blend" ) {
            args = Quote( full );

            if ( isolate.Length > 0 ) {
                File.WriteAllText( script , "import bpy\n" + IsolateScript( isolate ) );
                args += " --python " + Quote( script );
            }
        } else {
            // project/Temp : outside Assets so Unity never imports these
            string temp = Path.GetFullPath( "Temp" );
            string relative = model.Substring( "Assets/".Length );

            // a backup of the model as it was, in case a save back goes wrong
            string backup = Path.Combine( temp , "BlenderBackups" ,
                Path.GetFileNameWithoutExtension( model ) + "_" + System.DateTime.Now.ToString( "yyyyMMdd_HHmmss" ) + Path.GetExtension( model ) );
            Directory.CreateDirectory( Path.GetDirectoryName( backup ) );
            File.Copy( full , backup , true );

            // the .blend Blender saves to, so Ctrl+S just works ( and exports back )
            string work = Path.Combine( temp , "BlenderWork" , Path.ChangeExtension( relative , ".blend" ) );

            File.WriteAllText( script , ImportScript( full , work , isolate ) );
            args = "--python " + Quote( script );
        }

        Process.Start( new ProcessStartInfo( blender , args ) { UseShellExecute = false } );
        Debug.Log( "[Open In Blender] " + model );
    }

    [MenuItem( "GameObject/Open In Blender" , true )]
    static bool CanOpen()
    {
        return ModelPath( Selection.activeGameObject ) != null;
    }


    // which object(s) in the model file this is, to show just that one. None = the whole model
    // ( picked the model's root ). Its own name first ( the file's node name ), then its mesh's name
    static string[] IsolateNames( GameObject go )
    {
        var names = new System.Collections.Generic.List<string>();

        if ( go == null ) {
            return names.ToArray();
        }

        var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource( go );

        // the model's root : everything
        if ( source != null && source.transform.parent == null ) {
            return names.ToArray();
        }

        names.Add( source != null ? source.name : go.name );

        var filter = go.GetComponent<MeshFilter>();
        var skinned = go.GetComponent<SkinnedMeshRenderer>();
        var mesh = filter != null ? filter.sharedMesh : skinned != null ? skinned.sharedMesh : null;

        if ( mesh != null && !names.Contains( mesh.name ) ) {
            names.Add( mesh.name );
        }

        return names.ToArray();
    }


    // the model file behind this object, or null
    static string ModelPath( GameObject go )
    {
        if ( go == null ) {
            return null;
        }

        // a prefab instance of a model ( how imported models usually sit in the scene )
        var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource( go );

        if ( source != null ) {
            string p = AssetDatabase.GetAssetPath( source );

            if ( IsModel( p ) ) {
                return p;
            }
        }

        // otherwise whatever its mesh ( or the first child's with one ) was imported from
        foreach (var mesh in go.GetComponentsInChildren<MeshFilter>( true ).Select( f => f.sharedMesh )
                     .Concat( go.GetComponentsInChildren<SkinnedMeshRenderer>( true ).Select( s => s.sharedMesh ) )) {
            if ( mesh == null ) {
                continue;
            }

            string p = AssetDatabase.GetAssetPath( mesh );

            if ( IsModel( p ) ) {
                return p;
            }
        }

        return null;
    }

    static bool IsModel( string path )
    {
        return !string.IsNullOrEmpty( path ) && path.StartsWith( "Assets" ) &&
               ModelExtensions.Contains( Path.GetExtension( path ).ToLower() );
    }


    // Blender side : empty scene, import the model, save as the work .blend, then every save
    // ( Ctrl+S ) exports back over the model so Unity reimports it. Also File > Save Back To Unity.
    // Blender side : hide everything but the picked object ( + its children ), select it and frame it.
    // Hidden, not deleted, so saving back still writes the whole model
    static string IsolateScript( string[] names )
    {
        string list = string.Join( ", " , names.Select( n => "r'''" + n + "'''" ) );

        return
            "def unity_isolate(names):\n" +
            "    def base(n):\n" +
            "        return n.rsplit('.', 1)[0] if n.rsplit('.', 1)[-1].isdigit() else n\n" +
            "    target = None\n" +
            "    for n in names:\n" +
            "        target = bpy.data.objects.get(n) or next((o for o in bpy.data.objects if base(o.name) == n or (o.data is not None and base(o.data.name) == n)), None)\n" +
            "        if target:\n" +
            "            break\n" +
            "    if not target:\n" +
            "        print('[Unity] Couldn\\'t find ' + str(names) + ', showing the whole model')\n" +
            "        return\n" +
            "    keep = {target} | set(target.children_recursive)\n" +
            "    for o in bpy.context.view_layer.objects:\n" +
            "        o.hide_set(o not in keep)\n" +
            "        o.select_set(o in keep)\n" +
            "    bpy.context.view_layer.objects.active = target\n" +
            "    print('[Unity] Showing just ' + target.name)\n" +
            "    def frame():\n" +
            "        for win in bpy.context.window_manager.windows:\n" +
            "            for area in win.screen.areas:\n" +
            "                if area.type == 'VIEW_3D':\n" +
            "                    region = next((r for r in area.regions if r.type == 'WINDOW'), None)\n" +
            "                    if region:\n" +
            "                        with bpy.context.temp_override(window=win, area=area, region=region):\n" +
            "                            bpy.ops.view3d.view_selected()\n" +
            "        return None\n" +
            "    bpy.app.timers.register(frame, first_interval=0.5)\n" +
            "\n" +
            "unity_isolate([" + list + "])\n";
    }

    static string ImportScript( string file , string work , string[] isolate )
    {
        // raw strings in python, so windows backslashes are fine
        return
            "import bpy, os\n" +
            "from bpy.app.handlers import persistent\n" +
            "path = r'''" + file + "'''\n" +
            "work = r'''" + work + "'''\n" +
            "ext = os.path.splitext(path)[1].lower()\n" +
            "\n" +
            "for o in list(bpy.data.objects):\n" +
            "    bpy.data.objects.remove(o, do_unlink=True)\n" +
            "if ext == '.fbx':\n" +
            "    bpy.ops.import_scene.fbx(filepath=path)\n" +
            "elif ext == '.obj':\n" +
            "    bpy.ops.wm.obj_import(filepath=path)\n" +
            "elif ext in ('.gltf', '.glb'):\n" +
            "    bpy.ops.import_scene.gltf(filepath=path)\n" +
            "elif ext == '.dae':\n" +
            "    bpy.ops.wm.collada_import(filepath=path)\n" +
            "elif ext == '.stl':\n" +
            "    bpy.ops.wm.stl_import(filepath=path)\n" +
            "elif ext == '.ply':\n" +
            "    bpy.ops.wm.ply_import(filepath=path)\n" +
            "bpy.context.scene['unity_export_path'] = path\n" +
            "\n" +
            ( isolate.Length > 0 ? IsolateScript( isolate ) + "\n" : "" ) +
            "# back over the model, settings that round trip cleanly into Unity\n" +
            "def export_back(p):\n" +
            "    e = os.path.splitext(p)[1].lower()\n" +
            "    if e == '.fbx':\n" +
            "        bpy.ops.export_scene.fbx(filepath=p, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',\n" +
            "                                 add_leaf_bones=False, mesh_smooth_type='FACE', colors_type='SRGB', use_custom_props=True)\n" +
            "    elif e == '.obj':\n" +
            "        bpy.ops.wm.obj_export(filepath=p, export_colors=True)\n" +
            "    elif e in ('.gltf', '.glb'):\n" +
            "        bpy.ops.export_scene.gltf(filepath=p, export_format='GLB' if e == '.glb' else 'GLTF_SEPARATE')\n" +
            "    else:\n" +
            "        print('[Unity] Can only save back to .fbx / .obj / .gltf / .glb, not ' + e)\n" +
            "        return False\n" +
            "    print('[Unity] Saved back to ' + p)\n" +
            "    return True\n" +
            "\n" +
            "class UNITY_OT_save_back(bpy.types.Operator):\n" +
            "    bl_idname = 'unity.save_back'\n" +
            "    bl_label = 'Save Back To Unity'\n" +
            "    def execute(self, context):\n" +
            "        p = context.scene.get('unity_export_path')\n" +
            "        if not p:\n" +
            "            self.report({'WARNING'}, 'Not opened from Unity')\n" +
            "            return {'CANCELLED'}\n" +
            "        export_back(p)\n" +
            "        self.report({'INFO'}, 'Saved back to ' + p)\n" +
            "        return {'FINISHED'}\n" +
            "\n" +
            "def file_menu(self, context):\n" +
            "    self.layout.operator('unity.save_back', icon='EXPORT')\n" +
            "\n" +
            "bpy.utils.register_class(UNITY_OT_save_back)\n" +
            "bpy.types.TOPBAR_MT_file.append(file_menu)\n" +
            "\n" +
            "os.makedirs(os.path.dirname(work), exist_ok=True)\n" +
            "bpy.ops.wm.save_as_mainfile(filepath=work)\n" +
            "\n" +
            "@persistent\n" +
            "def on_save(_):\n" +
            "    p = bpy.context.scene.get('unity_export_path')\n" +
            "    if p:\n" +
            "        try:\n" +
            "            export_back(p)\n" +
            "        except Exception as ex:\n" +
            "            print('[Unity] Save back failed : ' + str(ex))\n" +
            "\n" +
            "bpy.app.handlers.save_post.append(on_save)\n";
    }


    static string BlenderPath()
    {
        string saved = EditorPrefs.GetString( BlenderPathKey , "" );

        if ( File.Exists( saved ) ) {
            return saved;
        }

        // the newest install under Program Files\Blender Foundation
        string root = Path.Combine( System.Environment.GetFolderPath( System.Environment.SpecialFolder.ProgramFiles ) , "Blender Foundation" );

        if ( !Directory.Exists( root ) ) {
            return null;
        }

        return Directory.GetDirectories( root )
            .Select( d => Path.Combine( d , "blender.exe" ) )
            .Where( File.Exists )
            .OrderByDescending( p => ParseVersion( Path.GetFileName( Path.GetDirectoryName( p ) ) ) )
            .FirstOrDefault();
    }

    // "Blender 5.0" -> 5.0 , so 4.10 doesn't sort below 4.9
    static System.Version ParseVersion( string folder )
    {
        string digits = new string( folder.Where( c => char.IsDigit( c ) || c == '.' ).ToArray() ).Trim( '.' );
        return System.Version.TryParse( digits.Contains( '.' ) ? digits : digits + ".0" , out var v ) ? v : new System.Version( 0 , 0 );
    }

    [MenuItem( "Tools/Blender/Set Blender Path" )]
    static void SetBlenderPath()
    {
        string current = BlenderPath();
        string picked = EditorUtility.OpenFilePanel( "Blender", current != null ? Path.GetDirectoryName( current ) : "" , "exe" );

        if ( !string.IsNullOrEmpty( picked ) ) {
            EditorPrefs.SetString( BlenderPathKey , picked );
            Debug.Log( "[Open In Blender] Using " + picked );
        }
    }

    static string Quote( string s ) => "\"" + s + "\"";
}
