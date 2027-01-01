using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/*

    A field of thousands of the same flower ( or any little plant ), without a GameObject for each.

    Close : the real mesh. Far : its imposter, one quad. With distance each flower grows a bit and fewer are drawn,
    so a field still reads as pink from across the island. The rules are in Chunks/FlowerField.cginc, the shader is still quillMainIslandShader.

    Where the flowers stand comes from one of :
        - From           : the flowers already placed under this Transform. They're hidden while this is on, and come back when it's off
        - nothing there  : Scatter , random clumps on whatever collider is under this object

*/
[ExecuteAlways]
public class FlowerField : MonoBehaviour
{
    [Header( "What" )]
    public Mesh     mesh;
    public Mesh     imposterQuad;
    public Material meshMaterial;       // the same material the flower has , with Drawn by a FlowerField ticked
    public Material imposterMaterial;   // its imposter's , with that ticked too

    [Header( "Where" )]
    public Transform from;
    public int       scatterCount  = 20000;
    public float     scatterRadius = 700;
    public Vector2   scatterSize   = new Vector2( 1 , 4 );   // scale of the mesh
    public float     meshScale     = 100;                    // the scale of the mesh inside the flower's prefab. Both need their zero at the foot

    [Header( "Far away" )]
    [Range( 0 , 1 )]    public float grow       = .25f;  // 0 : never. 1 : keeps its size on screen
    [Range( 0 , 3 )]    public float thinOut    = 2;     // 2 : covers the ground as much as before it grew
    [Range( .1f , .5f )] public float farCutoff = .25f;  // lower : thicker, unbroken stems
    public float growFrom  = 60;
    public float biggest   = 4;
    public float swapAt    = 45;                         // mesh -> imposter
    public float fieldEnds = 1500;
    public float shadowsTo = 200;

    [Header( "A bird flying by" )]
    [Range( 0 , 2 )] public float bends = 1;            // how far they lean , while you play. 0 : they don't

    [Header( "Compare" )]
    public bool  everyFlower = false;                    // all of them, as meshes, no trick

    public int drawn     { get; private set; }
    public int triangles { get; private set; }

    const int CellMax = 450;    // one instanced draw

    class Cell
    {
        public Matrix4x4[]           place;     // the flowers , as their prefab's root would be
        public Matrix4x4[]           meshPlace; // and its mesh inside that
        public float[]               rank;      // sorted , so drawing fewer is just drawing the first few
        public Bounds                bounds;
        public MaterialPropertyBlock props;
    }

    readonly List<Cell>     cells  = new List<Cell>();
    readonly List<Renderer> hidden = new List<Renderer>();
    readonly Plane[]        planes = new Plane[6];

    static readonly int Rank   = Shader.PropertyToID( "_FieldRank" );
    static readonly int Grow   = Shader.PropertyToID( "_FieldGrow" );
    static readonly int Switch = Shader.PropertyToID( "_FieldSwitch" );
    static readonly int Eye    = Shader.PropertyToID( "_FieldEye" );
    static readonly int Bend   = Shader.PropertyToID( "_FieldBend" );

    void OnEnable()
    {
        Rebuild();
        Camera.onPreCull += Draw;
    }

    void OnDisable()
    {
        Camera.onPreCull -= Draw;
        foreach (var r in hidden) {
            if ( r != null ) {
                r.forceRenderingOff = false;
            }
        }
        hidden.Clear();
        cells.Clear();
    }

    [ContextMenu( "Rebuild" )]
    public void Rebuild()
    {
        cells.Clear();
        if ( mesh == null ) {
            return;
        }

        var all = new List<Matrix4x4>();
        if ( from != null ) {
            foreach (var mf in from.GetComponentsInChildren<MeshFilter>()) {
                // each LODGroup's children all have to hide , but only its first mesh is a flower
                var r = mf.GetComponent<Renderer>();
                if ( mf.sharedMesh == mesh && r != null ) {
                    all.Add( mf.transform.localToWorldMatrix * Matrix4x4.Scale( Vector3.one / meshScale ) );
                    var group = mf.GetComponentInParent<LODGroup>();
                    foreach (var x in group != null ? group.GetComponentsInChildren<Renderer>() : new[] { r }) {
                        x.forceRenderingOff = true;
                        hidden.Add( x );
                    }
                }
            }
        } else {
            Scatter( all );
        }

        Split( all , new System.Random( 1 ) );
    }

    void Scatter( List<Matrix4x4> all )
    {
        var random = new System.Random( 7 );
        Func<float> R = () => (float)random.NextDouble();
        for ( int tries = 0; tries < scatterCount * 40 && all.Count < scatterCount; tries++ ) {
            var p = new Vector2( R() * 2 - 1 , R() * 2 - 1 );
            if ( p.sqrMagnitude > 1 ) {
                continue;
            }
            p *= scatterRadius;
            var at = transform.position + new Vector3( p.x , 0 , p.y );
            if ( Mathf.PerlinNoise( at.x * .012f + 100 , at.z * .012f + 100 ) < .6f + R() * .15f ) {
                continue;
            }
            if ( Physics.Raycast( at + Vector3.up * 1000 , Vector3.down , out var hit , 2000 , ~0 , QueryTriggerInteraction.Ignore ) ) {
                all.Add( Matrix4x4.TRS( hit.point , Quaternion.Euler( 0 , R() * 360 , 0 ) , Vector3.one * Mathf.Lerp( scatterSize.x , scatterSize.y , ( R() + R() ) / 2 ) ) );
            }
        }
    }

    // cut the longest way in half until each piece fits in one draw
    void Split( List<Matrix4x4> all , System.Random random )
    {
        if ( all.Count == 0 ) {
            return;
        }

        var b = new Bounds( all[0].GetColumn( 3 ) , Vector3.zero );
        foreach (var m in all) {
            b.Encapsulate( (Vector3)m.GetColumn( 3 ) );
        }

        if ( all.Count > CellMax || Mathf.Max( b.size.x , b.size.z ) > 120 && all.Count > 1 ) {
            int axis = b.size.x > b.size.z ? 0 : 2;
            all.Sort( ( p , q ) => p[axis , 3].CompareTo( q[axis , 3] ) );
            Split( all.GetRange( 0 , all.Count / 2 ) , random );
            Split( all.GetRange( all.Count / 2 , all.Count - all.Count / 2 ) , random );
            return;
        }

        var cell = new Cell { place = all.ToArray() , rank = new float[all.Count] , props = new MaterialPropertyBlock() };
        float tall = 0;
        for ( int i = 0; i < all.Count; i++ ) {
            cell.rank[i] = (float)random.NextDouble();
            tall = Mathf.Max( tall , all[i].lossyScale.y * mesh.bounds.size.magnitude * meshScale );
        }
        Array.Sort( cell.rank , cell.place );
        cell.meshPlace = Array.ConvertAll( cell.place , m => m * Matrix4x4.Scale( Vector3.one * meshScale ) );
        b.Expand( tall * 2 );
        cell.bounds = b;
        cell.props.SetFloatArray( Rank , cell.rank );
        cells.Add( cell );
    }

    void Draw( Camera cam )
    {
        if ( mesh == null || meshMaterial == null || ( cam.cullingMask & ( 1 << gameObject.layer ) ) == 0 || cam.cameraType == CameraType.Preview ) {
            return;
        }

        if ( bends > 0 ) {
            Plants.PlantPush.Wanted();
        }

        var   eye  = cam.transform.position;
        float band = Mathf.Max( 6 , swapAt * .25f );
        bool  far  = !everyFlower && imposterQuad != null && imposterMaterial != null;
        var   g    = new Vector4( growFrom , everyFlower ? 0 : grow , biggest , thinOut );
        var   s    = new Vector4( far ? swapAt : 1e7f , band , farCutoff , everyFlower ? 1e8f : fieldEnds );
        GeometryUtility.CalculateFrustumPlanes( cam , planes );

        int count = 0 , tris = 0;
        foreach (var c in cells) {
            float near = Mathf.Sqrt( c.bounds.SqrDistance( eye ) );
            float away = Vector3.Distance( c.bounds.center , eye ) + c.bounds.extents.magnitude;
            if ( near > s.w ) {
                continue;
            }

            // grown ones stick out further. Close ones out of view can still throw a shadow into it
            float size   = Mathf.Clamp( Mathf.Pow( Mathf.Max( near / g.x , 1 ) , g.y ) , 1 , g.z );
            var   bounds = c.bounds;
            bounds.Expand( bounds.size.y * ( Mathf.Min( g.z , size * 1.5f ) - 1 ) );
            bool shadow = near < shadowsTo;
            if ( !shadow && !GeometryUtility.TestPlanesAABB( planes , bounds ) ) {
                continue;
            }

            // the same sum as FieldSize in the shader
            float keep = Mathf.Pow( size , -g.w ) * 1.3f;
            int   n    = keep >= 1 ? c.rank.Length : Array.BinarySearch( c.rank , keep );
            n = Mathf.Min( n < 0 ? ~n : n , c.rank.Length );
            if ( n == 0 ) {
                continue;
            }

            c.props.SetVector( Grow , g );
            c.props.SetVector( Switch , s );
            c.props.SetVector( Eye , eye );
            c.props.SetFloat( Bend , bends );
            var shadows = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;

            if ( near < s.x + band * .5f ) {
                Send( cam , c , c.meshPlace , n , bounds , mesh , meshMaterial , shadows );
                tris += n * (int)mesh.GetIndexCount( 0 ) / 3;
            }
            if ( far && away > s.x - band * .5f ) {
                Send( cam , c , c.place , n , bounds , imposterQuad , imposterMaterial , shadows );
                tris += n * 6;
            }
            count += n;
        }

        if ( cam.CompareTag( "MainCamera" ) ) {
            drawn     = count;
            triangles = tris;
        }
    }

    void Send( Camera cam , Cell c , Matrix4x4[] place , int n , Bounds bounds , Mesh m , Material material , ShadowCastingMode shadows )
    {
        var p = new RenderParams( material ) {
            camera            = cam ,
            layer             = gameObject.layer ,
            matProps          = c.props ,
            worldBounds       = bounds ,
            shadowCastingMode = shadows ,
            receiveShadows    = true ,
            lightProbeUsage   = LightProbeUsage.Off ,
        };
        Graphics.RenderMeshInstanced( p , m , 0 , place , n );
    }
}
