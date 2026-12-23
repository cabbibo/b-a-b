using System.Collections.Generic;
using System.Linq;
using EasyButtons;
using MagicCurve;
using UnityEngine;
using UnityEngine.Rendering;

/*

    Put on a mesh : Generate covers it in crystals ( up to 8 crystal meshes ), each one a saved
    transform on the surface ( local to the mesh ) with the mesh's color there ( vertex colors,
    or its texture if that's readable ). They live in compute buffers and get drawn instanced.

    Simulation ( all forces, set up like the other compute sims : Flow, DoForce, DoDampening ... ) :
        Lock         - a spring home, snapping exactly onto each transform once there ( the mesh, made of crystals )
        Shatter      - a kick off the surface + spin, then curl noise and gravity
        Follow Curve - pulled onto their own spot along the curve ( staggered, spread across its
                       width ) and pushed along it
        Dissolve     - Follow Curve, but they let go from the top of the mesh down ( over dissolveTime ),
                       the rest staying on the mesh until their turn

    Works in edit mode too : it simulates + draws right before each camera renders.

    Compute : Resources/Shaders/Compute/MakeMeshOutOfCrystals.compute
    Drawing : Resources/Shaders/Special/CrystalInstanced.shader ( Resources/Materials/CrystalInstanced )

*/
[ExecuteAlways]
public class MakeMeshOutOfCrystals : MonoBehaviour
{
    public const int MaxCrystalMeshes = 8;

    [Header( "Source" )]
    public MeshFilter source;          // empty = the one on this object
    public bool       hideSourceMesh = true;

    [Header( "Crystals" )]
    [Tooltip( "Up to 8, each crystal is one of these at random" )]
    public Mesh[] crystalMeshes = new Mesh[1];
    public Material      material;
    public ComputeShader shader;

    [Tooltip( "The Ether crystals' ShardShaderValues : its values go onto the crystals ( found on this object if empty )" )]
    public ShardShaderValues shaderValues;

    public int count = 2000;

    // size from the mesh itself : its surface area shared out between the crystals, so they cover it
    // the same at any scale. sizeMultiplier 1 = about touching. Off = crystalSize in world units
    [Tooltip( "Size the crystals from the mesh's own surface area / count ( covers it at any scale )" )]
    public bool  autoSize       = true;
    public float sizeMultiplier = 1.2f;
    public float crystalSize    = .1f;  // world size, when autoSize is off
    [Range( 0 , 1 )]
    public float sizeRandom = .5f;      // 0 all the same size, 1 anywhere from 0 to full

    // laid along the mesh : which of the crystal's axes runs along the mesh's U ( its tangents / uvs ),
    // which along V, and the one left over points out of the surface ( its base sits on the surface )
    public enum CrystalAxis { X , Y , Z }

    public bool        alignToUV = true;
    public CrystalAxis uAxis     = CrystalAxis.Z;
    public CrystalAxis vAxis     = CrystalAxis.X;
    [Tooltip( "Flip the U direction : if the crystals come out pointing into the surface, this turns them round" )]
    public bool        flipU;

    [Range( 0 , 1 )]
    public float twistRandom = 0;   // random spin around the normal ( 1 = any way round )
    [Range( 0 , 1 )]
    public float tiltRandom  = .2f; // how far they lean off the surface

    // the crystal's own Z : all of them times zStretch, each one times a random pick from zStretchRandom
    [UnityEngine.Serialization.FormerlySerializedAs( "alongStretch" )]
    public float   zStretch       = 1;
    [Tooltip( "Each crystal's Z length is also times a random value between these ( 1 , 1 = all the same )" )]
    public Vector2 zStretchRandom = new( 1 , 1 );

    public int seed = 1;

    public enum Mode { Locked , Shattered , FollowCurve , Rebuild }

    // the cut : set by ID ( SetState ), from an event, the inspector or animated on a Timeline.
    // Going into a state does the thing that gets there from where it was :
    //   -> Locked                : lock onto their transforms
    //   -> Shattered             : shatter
    //   Shattered -> Dissolving  : dissolve from right where they are ( no reset, just start pulling to the curve )
    //   Locked    -> Dissolving  : dissolve off the mesh
    //   -> Rebuilding            : a sphere of shards round the mesh grows in, they slide home bottom to top, then Locked
    // Jumped to on load ( an Activity setting its timelines to how far along it is ) : just taken as it is, nothing kicked
    // off and nothing given to the Crystal Drop
    public enum CrystalState { Locked = 0 , Shattered = 1 , Dissolving = 2 , Rebuilding = 4 } // ( 3 was Flowing )

    [Header( "State" )]
    public CrystalState state;

    CrystalState appliedState;
    bool         stateApplied;
    bool         takeStateQuietly; // the next state change is a jump ( Activity.SlideTimelinesJumped ), not played

    [Header( "Rebuild" )]
    [Tooltip( "The sphere of shards they start on, times the mesh's size" )]
    public float rebuildSphereSize = 1.5f;
    [Tooltip( "Seconds on the sphere ( growing in, Grow Time ) before the bottom ones start sliding home" )]
    public float rebuildHoldTime   = 2;
    [Tooltip( "Seconds from the bottom ones setting off for home to the top ones" )]
    public float rebuildTime       = 3;

    float rebuildDoneAt; // ( realtime ) all home by then : Locked

    [Tooltip( "Optional : its Activity. Whenever that can be done ( never done yet, or done and ready to redo ) and the crystals " +
              "are gone, they Rebuild back onto the mesh ( once its slides are over and it isn't being done )" )]
    public Activity activity;

    [Tooltip( "With an Activity , once it's been done : rebuild when it's started again ( the redo ) , not before . Off : gone for " +
              "good once it's done ( redoing it doesn't give them again )" )]
    public bool rebuildForRedo = true;

    float canBeDoneSince;
    bool  activityWasDoing; // ( a redo starting : it just started doing it )
    bool  sawActivityLoaded;
    float quietUntil = -1;  // ( realtime ) state changes till then are jumps : the activity just loaded

    // dissolved ( played, or already when it loaded ) : with an Activity, only a Rebuild brings them back ( playing ). A
    // timeline reverting its values when a slide's done ( Dissolving -> Locked -> Dissolving ) can't respawn + dissolve them again
    bool dissolved;

    [Header( "Simulation" )]
    public Mode mode;

    // all forces, per frame like the other sims ( scaled to the real frame time, so edit mode matches )
    [Header( "Lock" )]
    public float lockForce     = .05f;  // spring back home
    public float lockDampening = .8f;
    public float snapDistance  = .01f;  // this close : exactly on its transform

    [Header( "Shatter" )]
    public float shatterForce     = .3f;  // the kick out along the surface normal
    public float shatterRandom    = .25f; // how far off the normal the kick can go ( 0 = straight out )
    public float shatterSpin      = .2f;
    public float shatterPush      = .02f; // keeps pushing out along the normal after the kick
    public float shatterPushTime  = 30;   // frames that push lasts, fading ( curl noise fades in as it goes )

    [Header( "Forces" )]
    public float curlForce = .002f;
    public float curlSize  = .5f;
    public float gravity   = 0;
    public float dampening = .92f;

    [Header( "Curve" )]
    public Curve curve;
    // no clock : each crystal is pushed along the curve from wherever it is on it ( curveFlowForce )
    public float curveStagger   = 1;     // seconds between the first and last setting off ( Follow Curve )
    [UnityEngine.Serialization.FormerlySerializedAs( "curveSpread" )]
    public float curveThickness = 1;     // how much of the curve's width ( its thickness ) they fill, as a round tube
    public float curveSwirl     = 0;     // times they swirl round the tube over the length of the curve
    public float curveForce     = .02f;  // spring onto its spot on the curve
    public float curveFlowForce = .01f;  // push along the curve
    public float curveSuck      = .05f;  // pull in from far away ( Follow Curve after a Shatter sucks them in )
    public float catchDistance  = 2;     // within this many thicknesses of its spot it's caught, and moves along

    // shattered -> dissolving : each crystal chases a target that runs along the curve from its nearest
    // point, so it curves in and joins the curve going its way ( instead of straight at the nearest point )
    public float joinSpeed      = .15f;  // curve lengths per second its target runs along
    public float joinForce      = .01f;  // how hard it chases it
    [Range( 0 , 1 ) , Tooltip( "They join at their nearest point in just the first this much of the curve ( 1 = anywhere on it )" )]
    public float joinEntryMax   = .25f;
    [Header( "Dissolve / Rebuild" )]
    public float dissolveTime     = 5;    // seconds from the top crystals letting go to the bottom ones
    [UnityEngine.Serialization.FormerlySerializedAs( "remitGrowTime" )]
    public float growTime         = 1.5f; // rebuild : seconds to grow in on the sphere
    [Range( 0 , .9f )]
    [UnityEngine.Serialization.FormerlySerializedAs( "remitGrowRandom" )]
    public float growRandom       = .6f;  // each one's grow time is growTime x ( 1 +- this ), so they don't all pop in together

    // letting go of the mesh ( Dissolve, and again after growing back in ) : out along the normal and up,
    // then the curve takes over
    public float dissolveKick     = .05f; // the kick out
    public float dissolvePush     = .01f; // keeps pushing out
    public float dissolvePushTime = 120;  // frames of pushing out ( fading )
    [Range( .01f , 1 )]
    public float dissolvePullIn   = .3f;  // the curve's pull is at full this far into the push : they overlap
    public float dissolveUp       = .5f;  // how much up goes with the out

    [Header( "Crystal Drop" )]
    [Tooltip( "Optional : each crystal that gets to the end of the curve goes into this Crystal Drop's ring right then ( from the " +
              "curve's end ) and is gone from here. Playing only, and only after it's " +
              "set dissolving / following ( not starting that way on load )" )]
    public CrystalDrop crystalDrop;


    // one crystal's home : what Generate saves. Same layout as Home in the compute shader
    [System.Serializable]
    public struct CrystalHome
    {
        public Vector3    position; // local to the mesh
        public float      scale;
        public Quaternion rotation; // local
        public Color      color;
        public Vector3    normal;   // local
        public float      meshType;
        public float      zStretch; // this one's own length along its Z
        public Vector3    extra;    // ( spare, keeps it 20 floats )
    }

    const int HomeStride    = 20 * sizeof(float);
    const int CrystalStride = 20 * sizeof(float); // Vert in the compute shader

    [HideInInspector] public List<CrystalHome> crystals = new();
    [HideInInspector] public int[] meshStarts = new int[MaxCrystalMeshes];
    [HideInInspector] public int[] meshCounts = new int[MaxCrystalMeshes];

    public int crystalCount; // ( debug ) how many were generated

    [Tooltip( "Generate again by itself when the count / size / seed / crystal meshes change" )]
    public bool autoGenerate = true;

    [TextArea( 2 , 4 )]
    public string status; // ( debug ) what it's doing, or why nothing's showing

    [Header( "Debug" )]
    public bool  drawCrystals = true;
    [Tooltip( "A flat colored quad per crystal, from the simulation ( GPU ). Shows up = generating + the compute work" )]
    public bool  debugQuads = true;
    public float debugQuadScale = 1;
    [Tooltip( "A little cube per crystal, straight from the saved transforms ( CPU, when selected ). Shows up = generating works" )]
    public bool  debugGizmos = true;

    Material debugMaterial;


    ComputeBuffer           homeBuffer;
    ComputeBuffer           crystalBuffer;
    ComputeBuffer           transformBuffer;
    ComputeBuffer           curveBuffer;
    ComputeBuffer           arrivedBuffer; // [0] : how many have got to the end ( for the Crystal Drop )
    ComputeBuffer[]         argsBuffers;

    bool delivering;      // counting arrivals for the Crystal Drop ( set off since load, not already going )
    bool readingArrived;
    int  givenToDrop;     // crystals handed to it so far ( one for each that's arrived )
    MaterialPropertyBlock[] blocks;

    bool  shatterNow;
    bool  followNow;
    bool  dissolveNow;
    bool  dissolveInPlace;
    bool  lockNow;
    bool  rebuildNow;
    bool  hideNow;     // already dissolved ( jumped to ) : all gone, straight away
    float lastTime;

    Renderer sourceRenderer;


    MeshFilter Source => source != null ? source : GetComponent<MeshFilter>();


    /*
        Buttons
    */

    [Button]
    public void Generate()
    {
        var mf = Source;

        if ( mf == null || mf.sharedMesh == null ) {
            Debug.LogWarning( "[MakeMeshOutOfCrystals] No mesh to cover" , this );
            return;
        }

        var types = Enumerable.Range( 0 , Mathf.Min( crystalMeshes.Length , MaxCrystalMeshes ) )
            .Where( i => crystalMeshes[i] != null ).ToList();

        if ( types.Count == 0 ) {
            Debug.LogWarning( "[MakeMeshOutOfCrystals] Add at least one crystal mesh" , this );
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject( this , "Generate Crystals" );
#endif

        var mesh = mf.sharedMesh;
        var verts = mesh.vertices;
        var normals = mesh.normals;
        var colors = mesh.colors;
        var uvs = mesh.uv;
        var tangents = mesh.tangents;
        var tris = mesh.triangles;

        // color from the texture, if there are no vertex colors and it's readable
        Texture2D tex = null;
        var r = mf.GetComponent<Renderer>();

        if ( colors.Length == 0 && r != null && r.sharedMaterial != null && r.sharedMaterial.mainTexture is Texture2D t && t.isReadable ) {
            tex = t;
        }

        // pick triangles by area, so the crystals spread evenly
        int triCount = tris.Length / 3;
        var areaSum = new float[triCount];
        float total = 0;

        for ( int i = 0; i < triCount; i++ ) {
            Vector3 a = verts[tris[i * 3]], b = verts[tris[i * 3 + 1]], c = verts[tris[i * 3 + 2]];
            total += Vector3.Cross( b - a , c - a ).magnitude * .5f;
            areaSum[i] = total;
        }

        var rng = new System.Random( seed );
        float Rand() => (float)rng.NextDouble();

        float worldScale = Mathf.Max( .0001f , mf.transform.lossyScale.x );

        // auto size : the surface each crystal gets ( local units, so it scales with the mesh )
        float spacing = Mathf.Sqrt( total / Mathf.Max( 1 , count ) );
        float baseSize = autoSize ? spacing * sizeMultiplier : crystalSize / worldScale;

        var made = new List<CrystalHome>( count );

        for ( int n = 0; n < count; n++ ) {
            int tri = System.Array.BinarySearch( areaSum , Rand() * total );
            if ( tri < 0 ) tri = ~tri;
            tri = Mathf.Clamp( tri , 0 , triCount - 1 );

            int i0 = tris[tri * 3], i1 = tris[tri * 3 + 1], i2 = tris[tri * 3 + 2];

            // a random point in the triangle
            float s = Mathf.Sqrt( Rand() ), u = Rand();
            float w0 = 1 - s, w1 = s * ( 1 - u ), w2 = s * u;

            Vector3 pos = verts[i0] * w0 + verts[i1] * w1 + verts[i2] * w2;

            Vector3 nor = normals.Length > 0
                ? ( normals[i0] * w0 + normals[i1] * w1 + normals[i2] * w2 ).normalized
                : Vector3.Cross( verts[i1] - verts[i0] , verts[i2] - verts[i0] ).normalized;

            Color col = Color.white;

            if ( colors.Length > 0 ) {
                col = colors[i0] * w0 + colors[i1] * w1 + colors[i2] * w2;
            } else if ( tex != null && uvs.Length > 0 ) {
                Vector2 uv = uvs[i0] * w0 + uvs[i1] * w1 + uvs[i2] * w2;
                col = tex.GetPixelBilinear( uv.x , uv.y );
            }

            // laid along the mesh : the chosen crystal axes along U and V, the last one out of the surface
            Vector3 along = alignToUV ? UDirection( tangents , uvs , verts , i0 , i1 , i2 , w0 , w1 , w2 , nor ) : AnyPerpendicular( nor );

            if ( flipU ) {
                along = -along;
            }

            Vector3 acrossV = Vector3.Cross( nor , along );

            Quaternion rot = Quaternion.AngleAxis( ( Rand() * 2 - 1 ) * twistRandom * 180 , nor ) *
                             Quaternion.AngleAxis( ( Rand() * 2 - 1 ) * tiltRandom * 45 , along ) *
                             Quaternion.AngleAxis( ( Rand() * 2 - 1 ) * tiltRandom * 45 , acrossV ) *
                             AxesOnto( along , acrossV );

            made.Add( new CrystalHome {
                position = pos ,
                normal = nor ,
                rotation = rot ,
                color = col ,
                scale = baseSize * Mathf.Lerp( 1 - sizeRandom , 1 , Rand() ) ,
                meshType = types[rng.Next( types.Count )] ,
                zStretch = Mathf.Lerp( zStretchRandom.x , zStretchRandom.y , Rand() ) ,
            } );
        }

        // grouped by crystal mesh, so each mesh draws one run of them
        crystals = made.OrderBy( c => c.meshType ).ToList();

        meshStarts = new int[MaxCrystalMeshes];
        meshCounts = new int[MaxCrystalMeshes];

        for ( int i = crystals.Count - 1; i >= 0; i-- ) {
            int type = (int)crystals[i].meshType;
            meshStarts[type] = i;
            meshCounts[type]++;
        }

        crystalCount = crystals.Count;
        generatedFrom = GenerationKey();

        // sizes, in world units, so it's easy to see if something's way off
        float meshSize = mesh.bounds.size.magnitude * worldScale;
        string crystalSizes = string.Join( " , " , types.Select( i => $"{crystalMeshes[i].name} {crystalMeshes[i].bounds.size.magnitude:0.###}" ) );
        Debug.Log( $"[MakeMeshOutOfCrystals] {crystals.Count} crystals about {baseSize * worldScale:0.###} big ( world ) on a mesh {meshSize:0.##} across. " +
                   $"Crystal meshes as modelled : {crystalSizes} ( fitted to 1 when drawn )" , this );

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty( this );
#endif

        mode = Mode.Locked;
        Build();
        RepaintEditor();
    }


    // the mesh's U direction here, flat along the surface : its tangents if it has them, else worked
    // out from the triangle's uvs ( which way u grows across it ), else any direction along the surface
    static Vector3 UDirection( Vector4[] tangents , Vector2[] uvs , Vector3[] verts , int i0 , int i1 , int i2 ,
        float w0 , float w1 , float w2 , Vector3 nor )
    {
        Vector3 t = Vector3.zero;

        if ( tangents.Length > 0 ) {
            Vector4 tt = tangents[i0] * w0 + tangents[i1] * w1 + tangents[i2] * w2;
            t = new Vector3( tt.x , tt.y , tt.z );
        } else if ( uvs.Length > 0 ) {
            Vector3 e1 = verts[i1] - verts[i0], e2 = verts[i2] - verts[i0];
            Vector2 d1 = uvs[i1] - uvs[i0], d2 = uvs[i2] - uvs[i0];
            float det = d1.x * d2.y - d2.x * d1.y;

            if ( Mathf.Abs( det ) > 1e-8f ) {
                t = ( e1 * d2.y - e2 * d1.y ) / det;
            }
        }

        t = Vector3.ProjectOnPlane( t , nor );
        return t.sqrMagnitude > 1e-10f ? t.normalized : AnyPerpendicular( nor );
    }

    // which crystal axis ends up on U and on V ( vAxis the same as uAxis = the next one round )
    int UIndex => (int)uAxis;
    int VIndex => (int)vAxis != (int)uAxis ? (int)vAxis : ( (int)uAxis + 1 ) % 3;
    int NormalIndex => 3 - UIndex - VIndex; // the one left over, out of the surface

    // the rotation that puts the crystal's uAxis along u and its vAxis along v ( the third is their
    // cross product, so it stays a proper rotation : out of the surface, or into it, flipU turns it round )
    Quaternion AxesOnto( Vector3 u , Vector3 v )
    {
        var axes = new Vector3[3];
        axes[UIndex] = u;
        axes[VIndex] = v;

        int n = NormalIndex;
        axes[n] = Vector3.Cross( axes[( n + 1 ) % 3] , axes[( n + 2 ) % 3] );

        return Quaternion.LookRotation( axes[2] , axes[1] );
    }

    static Vector3 AnyPerpendicular( Vector3 n )
    {
        return Vector3.Cross( n , Mathf.Abs( n.y ) < .9f ? Vector3.up : Vector3.right ).normalized;
    }


    /*
        Auto generate : again whenever what it's generated from changes ( not the forces )
    */

    [SerializeField , HideInInspector] string generatedFrom;

    string GenerationKey()
    {
        var mf = Source;
        string meshes = string.Join( "," , crystalMeshes.Select( m => m != null ? m.GetInstanceID().ToString() : "-" ) );
        return $"{( mf != null && mf.sharedMesh != null ? mf.sharedMesh.GetInstanceID() : 0 )}|{meshes}|{count}|{autoSize}|{sizeMultiplier}|{crystalSize}|" +
               $"{sizeRandom}|{alignToUV}|{uAxis}|{vAxis}|{flipU}|{twistRandom}|{tiltRandom}|{zStretchRandom}|{seed}";
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if ( !autoGenerate || Application.isPlaying ) {
            return;
        }

        // after the inspector change has landed ( Generate does more than OnValidate is allowed to )
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if ( this == null || !autoGenerate || !isActiveAndEnabled ) {
                return;
            }

            bool hasCrystals = crystalMeshes != null && crystalMeshes.Any( m => m != null );

            if ( hasCrystals && Source != null && Source.sharedMesh != null &&
                 ( crystals == null || crystals.Count == 0 || generatedFrom != GenerationKey() ) ) {
                Generate();
            }
        };
    }
#endif

    /*
        States
    */

    // the state by ID : 0 Locked, 1 Shattered, 2 Dissolving, 4 Rebuilding ( 3, what was Flowing, is Dissolving )
    public void SetState( int id )
    {
        state = (CrystalState)( id == 3 ? 2 : Mathf.Clamp( id , 0 , 4 ) );
        ApplyState();
    }

    [Button] public void StateLocked() => SetState( 0 );
    [Button] public void StateShattered() => SetState( 1 );
    [Button] public void StateDissolving() => SetState( 2 );
    [Button] public void StateRebuilding() => SetState( 4 );

    // an Activity's just set its timelines to how far along it is ( loading, reset, completed from the menu ) : whatever
    // state that leaves us in is a jump, not something happening now
    void OnSlideTimelinesJumped()
    {
        if ( stateApplied ) takeStateQuietly = true;
    }

    // runs the transition when state has changed ( set here, in the inspector, or by an animation )
    void ApplyState()
    {

        // first time ( or jumped to ) : take the state as it is, nothing kicked off
        if ( !stateApplied || takeStateQuietly || Time.realtimeSinceStartup < quietUntil ) {
            bool changed = !stateApplied || state != appliedState;
            takeStateQuietly = false;
            stateApplied = true;
            appliedState = state;

            if ( changed ) TakeStateQuietly();
            return;
        }

        if ( state == appliedState ) {
            return;
        }

        // gone : stays gone till it can be done again ( Rebuild ), whatever the state's set to
        if ( dissolved && activity != null && Application.isPlaying && state != CrystalState.Rebuilding ) {
            appliedState = state;
            return;
        }

        var from = appliedState;
        appliedState = state;

        switch (state) {
            case CrystalState.Locked:
                Lock();
                break;

            case CrystalState.Shattered:
                Shatter();
                break;

            case CrystalState.Dissolving:
                if ( from == CrystalState.Locked ) Dissolve();
                else DissolveInPlace();
                break;

            case CrystalState.Rebuilding:
                Rebuild();
                break;
        }

        RepaintEditor();
    }

    // there already, without playing the way there ( and nothing to the Crystal Drop : given before, not again every load )
    void TakeStateQuietly()
    {
        // ( rebuilding when it loads : it's built )
        if ( state == CrystalState.Rebuilding ) SetStateQuietly( CrystalState.Locked );

        mode = state == CrystalState.Locked ? Mode.Locked : state == CrystalState.Shattered ? Mode.Shattered : Mode.FollowCurve;

        // locked : straight onto the mesh ( even if they'd gone )
        if ( mode == Mode.Locked ) lockNow = true;

        // dissolved already ( a completed activity's timeline set it, say ) : gone, not dissolving again
        if ( mode == Mode.FollowCurve ) hideNow = true;
        dissolved = mode == Mode.FollowCurve;

        delivering = false;
    }

    // a sphere of shards round the mesh grows in, then they slide into their spots from the bottom up, and it's Locked
    [Button]
    public void Rebuild()
    {
        dissolved = false;
        mode = Mode.Rebuild;
        rebuildNow = true;
        delivering = false;
        rebuildDoneAt = Time.realtimeSinceStartup + rebuildHoldTime + rebuildTime + 2; // ( + settling in )
        SetStateQuietly( CrystalState.Rebuilding );
        RepaintEditor();
    }

    // keep the state in step when a button sets things directly
    void SetStateQuietly( CrystalState s )
    {
        state = s;
        appliedState = s;
        stateApplied = true;
    }

    [Button]
    public void Lock()
    {
        dissolved = false;
        mode = Mode.Locked;
        lockNow = true; // straight onto their transforms, not pulled back
        SetStateQuietly( CrystalState.Locked );
        RepaintEditor();
    }

    [Button]
    public void Shatter()
    {
        mode = Mode.Shattered;
        shatterNow = true;
        SetStateQuietly( CrystalState.Shattered );
        RepaintEditor();
    }

    // dissolve from right where they are now ( after a shatter ) : the same top to bottom release, but no
    // going back to the mesh and no kick off it, they just start being pulled to the curve
    public void DissolveInPlace()
    {
        dissolved = true;
        if ( curve == null ) {
            Debug.LogWarning( "[MakeMeshOutOfCrystals] No curve to dissolve along" , this );
            return;
        }

        mode = Mode.FollowCurve;
        dissolveNow = true;
        dissolveInPlace = true;
        delivering = true;
        SetStateQuietly( CrystalState.Dissolving );
        LogCurve();
        RepaintEditor();
    }

    [Button]
    public void FollowCurve()
    {
        if ( curve == null ) {
            Debug.LogWarning( "[MakeMeshOutOfCrystals] No curve to follow" , this );
            return;
        }

        mode = Mode.FollowCurve;
        followNow = true;
        delivering = true;
        LogCurve();
        RepaintEditor();
    }

    // where the curve is and how thick, next to where the crystals are : if they fly off somewhere odd, this says why
    void LogCurve()
    {
        var m = curve != null ? curve.bakedMatrices : null;

        if ( m == null || m.Length < 2 ) {
            Debug.LogWarning( "[MakeMeshOutOfCrystals] The curve has no baked points yet ( move it a little so it bakes )" , this );
            return;
        }

        float minW = m.Min( x => x.GetColumn( 0 ).magnitude );
        float maxW = m.Max( x => x.GetColumn( 0 ).magnitude );

        Debug.Log( $"[MakeMeshOutOfCrystals] Curve : {m.Length} points from {(Vector3)m[0].GetColumn( 3 )} to {(Vector3)m[m.Length - 1].GetColumn( 3 )}, " +
                   $"width {minW:0.###} - {maxW:0.###}. Crystals are around {Source.transform.position}" , this );
    }

    // let go from the top of the mesh down to the bottom over dissolveTime, each one following the curve
    [Button]
    public void Dissolve()
    {
        dissolved = true;
        if ( curve == null ) {
            Debug.LogWarning( "[MakeMeshOutOfCrystals] No curve to dissolve along" , this );
            return;
        }

        mode = Mode.FollowCurve;
        dissolveNow = true;
        dissolveInPlace = false;
        delivering = true;
        SetStateQuietly( CrystalState.Dissolving );
        LogCurve();
        RepaintEditor();
    }



    /*
        Buffers
    */

    private void OnEnable()
    {
        lastTime = Time.realtimeSinceStartup;
        Build();

        // turned off and on again once they'd gone ( the Activity's In Activity Area Objects , leaving and coming back :
        // the new buffer would put them all back home , then down the curve into the Crystal Drop again ) : still gone
        if ( Application.isPlaying && dissolved ) {
            hideNow = true;
            delivering = false;
        }

        // simulate + draw right before each camera renders : edit mode doesn't run Update every
        // repaint, so this is what keeps them there ( and moving ) in the Scene view
        Camera.onPreCull += OnCameraPreCull;
        Activity.SlideTimelinesJumped += OnSlideTimelinesJumped;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.update += EditorTick;
#endif
    }

    // debug : a cube per crystal, straight from what Generate saved ( no GPU at all )
    private void OnDrawGizmosSelected()
    {
        var mf = Source;

        if ( !debugGizmos || mf == null || crystals == null || crystals.Count == 0 ) {
            return;
        }

        Gizmos.matrix = mf.transform.localToWorldMatrix;

        // every crystal up to a couple thousand, so selecting stays snappy
        int step = Mathf.Max( 1 , crystals.Count / 2000 );

        for ( int i = 0; i < crystals.Count; i += step ) {
            var c = crystals[i];
            Gizmos.color = c.color;
            Gizmos.DrawCube( c.position , Vector3.one * c.scale );
        }

        Gizmos.matrix = Matrix4x4.identity;
    }

    private void OnDisable()
    {
        Camera.onPreCull -= OnCameraPreCull;
        Activity.SlideTimelinesJumped -= OnSlideTimelinesJumped;

        if ( debugMaterial != null ) {
            DestroyImmediate( debugMaterial );
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= EditorTick;
#endif

        Release();

        if ( sourceRenderer != null ) {
            sourceRenderer.enabled = true;
        }
    }

    void Build()
    {
        Release();

        if ( crystals == null || crystals.Count == 0 ) {
            return;
        }

        int n = crystals.Count;

        homeBuffer = new ComputeBuffer( n , HomeStride );
        homeBuffer.SetData( crystals );

        // all zero : the compute puts each one at home on its first frame
        crystalBuffer = new ComputeBuffer( n , CrystalStride );
        crystalBuffer.SetData( new float[n * 20] );

        transformBuffer = new ComputeBuffer( n , 16 * sizeof(float) );

        arrivedBuffer = new ComputeBuffer( 1 , sizeof(uint) );
        arrivedBuffer.SetData( new uint[1] );
        givenToDrop = 0;

        argsBuffers = new ComputeBuffer[MaxCrystalMeshes];
        blocks = new MaterialPropertyBlock[MaxCrystalMeshes];

        for ( int i = 0; i < MaxCrystalMeshes; i++ ) {
            if ( i >= crystalMeshes.Length || crystalMeshes[i] == null || meshCounts == null || i >= meshCounts.Length || meshCounts[i] == 0 ) {
                continue;
            }

            var m = crystalMeshes[i];

            argsBuffers[i] = new ComputeBuffer( 1 , 5 * sizeof(uint) , ComputeBufferType.IndirectArguments );
            argsBuffers[i].SetData( new uint[] { m.GetIndexCount( 0 ) , (uint)meshCounts[i] , m.GetIndexStart( 0 ) , m.GetBaseVertex( 0 ) , 0 } );

            blocks[i] = new MaterialPropertyBlock();
        }
    }

    void Release()
    {
        homeBuffer?.Release();
        crystalBuffer?.Release();
        transformBuffer?.Release();
        curveBuffer?.Release();
        arrivedBuffer?.Release();

        homeBuffer = crystalBuffer = transformBuffer = curveBuffer = arrivedBuffer = null;

        if ( argsBuffers != null ) {
            foreach (var a in argsBuffers) {
                a?.Release();
            }
        }

        argsBuffers = null;
    }


    /*
        Simulate + draw
    */

    void OnCameraPreCull( Camera cam )
    {
        if ( homeBuffer == null || shader == null || material == null || Source == null ) {
            status = Source == null ? "No mesh : put this on a MeshFilter, or set Source"
                   : shader == null ? "No compute shader : Resources/Shaders/Compute/MakeMeshOutOfCrystals"
                   : material == null ? "No material : Resources/Materials/CrystalInstanced"
                   : crystalMeshes == null || !crystalMeshes.Any( m => m != null ) ? "No crystal meshes : add at least one"
                   : "Not generated yet : press Generate";
            return;
        }

        status = $"{crystals.Count} crystals , {mode}";

        // not the little inspector previews
        if ( cam.cameraType == CameraType.Preview ) {
            return;
        }

        Simulate();
        Draw( cam );
    }

#if UNITY_EDITOR
    // edit mode : keep the views repainting while they're on the move, so you can watch it
    void EditorTick()
    {
        if ( !Application.isPlaying && homeBuffer != null && mode != Mode.Locked ) {
            RepaintEditor();
        }
    }
#endif

    static void RepaintEditor()
    {
#if UNITY_EDITOR
        if ( !Application.isPlaying ) {
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
#endif
    }

    void Simulate()
    {
        // the activity's just loaded its save : whatever it sets us to now ( its timelines jumping to how far along it is )
        // is a jump , even when it doesn't say so ( Slide Timelines Jumped ) . For a second
        if ( activity != null && activity.loaded && !sawActivityLoaded ) {
            sawActivityLoaded = true;
            quietUntil = Time.realtimeSinceStartup + 1;
        }

        // state changed from outside ( inspector, an animation / Timeline ) : run its transition
        ApplyState();

        // rebuilt : all home, Locked
        if ( mode == Mode.Rebuild && Time.realtimeSinceStartup > rebuildDoneAt ) {
            mode = Mode.Locked;
            SetStateQuietly( CrystalState.Locked );
        }

        // gone , but the activity's never been done : back onto the mesh . For a second , not just between two of its slides
        // ( not till the activity's loaded its save : before that it looks never done , even when it has been )
        bool gone = Application.isPlaying && activity != null && activity.loaded && ( mode == Mode.FollowCurve || mode == Mode.Shattered );
        bool canBeDone = gone && !activity.inSlide && !activity.doingActivity && activity.numTimesCompleted == 0;
        if ( !canBeDone ) canBeDoneSince = Time.realtimeSinceStartup;
        else if ( Time.realtimeSinceStartup - canBeDoneSince > 1 ) Rebuild();

        // done before : only when it's actually started again ( the redo ) , not just able to be
        bool doing = activity != null && activity.doingActivity;
        if ( gone && rebuildForRedo && doing && !activityWasDoing && activity.numTimesCompleted > 0 ) Rebuild();
        activityWasDoing = doing;

        // real time, so it runs the same in edit mode. Several cameras in one frame only step it once
        // ( clamped too, so a hitch doesn't fling everything )
        float now = Time.realtimeSinceStartup;
        float elapsed = now - lastTime;

        if ( elapsed < .001f && !shatterNow && !followNow && !dissolveNow && !lockNow && !rebuildNow && !hideNow ) {
            return;
        }

        float dt = Mathf.Clamp( elapsed , 0 , 1 / 20f );
        lastTime = now;

        var mf = Source;
        sourceRenderer = mf.GetComponent<Renderer>();

        if ( sourceRenderer != null ) {
            sourceRenderer.enabled = !hideSourceMesh;
        }

        int curveCount = UploadCurve();

        // a compute that didn't compile has no usable kernel : say so, instead of throwing every frame
        if ( !shader.HasKernel( "Flow" ) || !shader.IsSupported( shader.FindKernel( "Flow" ) ) ) {
            status = "The compute shader didn't compile : see the Console for MakeMeshOutOfCrystals.compute";
            return;
        }

        int kernel = shader.FindKernel( "Flow" );

        shader.SetBuffer( kernel , "_VertBuffer" , crystalBuffer );
        shader.SetBuffer( kernel , "_HomeBuffer" , homeBuffer );
        shader.SetBuffer( kernel , "_TransformBuffer" , transformBuffer );
        shader.SetBuffer( kernel , "_CurveBuffer" , curveBuffer ?? transformBuffer ); // something has to be bound
        shader.SetBuffer( kernel , "_ArrivedBuffer" , arrivedBuffer );

        bool deliver = delivering && crystalDrop != null && Application.isPlaying;
        shader.SetInt( "_Deliver" , deliver ? 1 : 0 );

        var tf = mf.transform;
        var q = tf.rotation;

        shader.SetInt( "_VertBuffer_COUNT" , crystals.Count );
        shader.SetInt( "_CurveBuffer_COUNT" , curveCount );
        shader.SetInt( "_Mode" , (int)mode );
        shader.SetInt( "_Shatter" , shatterNow ? 1 : 0 );
        shader.SetInt( "_Follow" , followNow ? 1 : 0 );
        shader.SetInt( "_Dissolve" , dissolveNow ? 1 : 0 );
        shader.SetInt( "_LockNow" , lockNow ? 1 : 0 );
        shader.SetInt( "_DissolveInPlace" , dissolveInPlace ? 1 : 0 );
        shader.SetInt( "_Rebuild" , rebuildNow ? 1 : 0 );
        shader.SetInt( "_HideAll" , hideNow ? 1 : 0 );

        if ( rebuildNow ) {
            // the sphere round the mesh they start on
            var b = mf.sharedMesh.bounds;
            shader.SetVector( "_RebuildCenter" , tf.TransformPoint( b.center ) );
            shader.SetFloat( "_RebuildRadius" , b.extents.magnitude * tf.lossyScale.x * rebuildSphereSize );
            shader.SetFloat( "_RebuildHold" , rebuildHoldTime );
            shader.SetFloat( "_RebuildSpread" , rebuildTime );
        }

        if ( dissolveNow || rebuildNow ) {
            // top and bottom of the crystals as they sit on the mesh now
            float top = float.MinValue, bottom = float.MaxValue;

            foreach (var c in crystals) {
                float y = mf.transform.TransformPoint( c.position ).y;
                top = Mathf.Max( top , y );
                bottom = Mathf.Min( bottom , y );
            }

            shader.SetFloat( "_DissolveTop" , top );
            shader.SetFloat( "_DissolveBottom" , bottom );
            shader.SetFloat( "_DissolveSpread" , dissolveTime ); // seconds, top to bottom
        }

        // forces are per frame like the other sims : this step is worth this many 60fps frames
        shader.SetFloat( "_Delta" , dt * 60 );
        shader.SetFloat( "_Time" , now );
        shader.SetMatrix( "_Transform" , tf.localToWorldMatrix );
        shader.SetVector( "_MeshRotation" , new Vector4( q.x , q.y , q.z , q.w ) );
        shader.SetFloat( "_MeshScale" , tf.lossyScale.x );

        shader.SetFloat( "_LockForce" , lockForce );
        shader.SetFloat( "_LockDampening" , lockDampening );
        shader.SetFloat( "_SnapDistance" , snapDistance );

        shader.SetFloat( "_ShatterForce" , shatterForce );
        shader.SetFloat( "_ShatterRandom" , shatterRandom );
        shader.SetFloat( "_ShatterSpin" , shatterSpin );
        shader.SetFloat( "_ShatterPush" , shatterPush );
        shader.SetFloat( "_ShatterPushTime" , shatterPushTime );

        shader.SetFloat( "_CurlForce" , curlForce );
        shader.SetFloat( "_CurlSize" , curlSize );
        shader.SetFloat( "_Gravity" , gravity );
        shader.SetFloat( "_Dampening" , dampening );

        shader.SetFloat( "_CurveStagger" , curveStagger );
        shader.SetFloat( "_CurveThickness" , curveThickness );
        shader.SetFloat( "_CurveSwirl" , curveSwirl );
        shader.SetFloat( "_CurveSuck" , curveSuck );
        shader.SetFloat( "_CatchDistance" , catchDistance );
        shader.SetFloat( "_CurveMeanWidth" , curveMeanWidth );
        shader.SetFloat( "_JoinSpeed" , joinSpeed / 60 ); // per frame
        shader.SetFloat( "_JoinEntryMax" , joinEntryMax );
        shader.SetFloat( "_JoinForce" , joinForce );
        shader.SetFloat( "_CurveForce" , curveForce );
        shader.SetFloat( "_CurveFlowForce" , curveFlowForce );
        shader.SetFloat( "_Grow" , 1f / Mathf.Max( .01f , growTime * 60 ) ); // per frame
        shader.SetFloat( "_GrowRandom" , growRandom );
        shader.SetFloat( "_DissolveKick" , dissolveKick );
        shader.SetFloat( "_DissolvePush" , dissolvePush );
        shader.SetFloat( "_DissolvePushTime" , dissolvePushTime );
        shader.SetFloat( "_DissolvePullIn" , dissolvePullIn );
        shader.SetFloat( "_DissolveUp" , dissolveUp );

        shader.GetKernelThreadGroupSizes( kernel , out uint threads , out _ , out _ );
        shader.Dispatch( kernel , ( crystals.Count + (int)threads - 1 ) / (int)threads , 1 , 1 );

        if ( deliver ) ReadArrived();

        shatterNow = false;
        followNow = false;
        dissolveNow = false;
        dissolveInPlace = false;
        lockNow = false;
        rebuildNow = false;
        hideNow = false;
    }

    // how many have got to the end ( off the GPU, a frame or two behind ) : each new one goes into the Crystal Drop's
    // ring as it arrives, from the end of the curve
    void ReadArrived()
    {
        if ( readingArrived ) return;
        readingArrived = true;

        var buffer = arrivedBuffer;

        AsyncGPUReadback.Request( buffer , request => {
            readingArrived = false;
            if ( this == null || request.hasError || buffer != arrivedBuffer || crystalDrop == null ) return; // ( rebuilt since )

            uint arrived = request.GetData<uint>()[0];
            int owed = (int)arrived;

            var m = curve != null ? curve.bakedMatrices : null;
            Vector3 end = m != null && m.Length > 0 ? (Vector3)m[m.Length - 1].GetColumn( 3 ) : transform.position;

            for ( ; givenToDrop < owed; givenToDrop++ ) crystalDrop.ReceiveFrom( end );
        } );
    }

    // the curve's baked points ( position, rotation, width ) on the GPU. Returns how many
    int UploadCurve()
    {
        if ( curve == null || curve.bakedMatrices == null || curve.bakedMatrices.Length < 2 ) {
            return 0;
        }

        int n = curve.bakedMatrices.Length;

        if ( curveBuffer == null || curveBuffer.count != n ) {
            curveBuffer?.Release();
            curveBuffer = new ComputeBuffer( n , 16 * sizeof(float) );
        }

        curveBuffer.SetData( curve.bakedMatrices ); // every frame, so a curve being edited is followed

        // its average width ( the baked matrices are scaled by it ) : how close counts as caught never
        // drops below half of this, even where the curve's thin
        float total = 0;

        foreach (var m in curve.bakedMatrices) {
            total += m.GetColumn( 0 ).magnitude;
        }

        curveMeanWidth = total / n;
        return n;
    }

    float curveMeanWidth;

    // a ShardShaderValues ( like the Ether crystals have ) drives the crystal look, the same values it sets
    void ApplyShaderValues( MaterialPropertyBlock block )
    {
        var v = shaderValues != null ? shaderValues : shaderValues = GetComponent<ShardShaderValues>();

        if ( v == null ) {
            return;
        }

        block.SetFloat( "_HueStart" , v.hueStart );
        block.SetFloat( "_HueSize" , v.hueSize );
        block.SetFloat( "_NoiseSpeed" , v.noiseSpeed );
        block.SetFloat( "_NoiseSize" , v.noiseSize );
        block.SetFloat( "_Saturation" , v.saturation );
        block.SetFloat( "_Lightness" , v.lightness );
        block.SetFloat( "_Contrast" , v.contrast );
        block.SetFloat( "_ColorMultiplier" , v._ColorMultiplier );
        block.SetFloat( "_CenterOrbFalloff" , v._CenterOrbFalloff );
        block.SetFloat( "_CenterOrbFalloffSharpness" , v._CenterOrbFalloffSharpness );
        block.SetFloat( "_CenterOrbImportance" , v._CenterOrbImportance );
        block.SetFloat( "_DeltaStepSize" , v._DeltaStepSize );
    }

    // just for this camera ( the Scene view, the Game view, ... )
    void Draw( Camera cam )
    {
        var bounds = new Bounds( Source.transform.position , Vector3.one * 10000 );

        // debug : plain quads from the simulation, no crystal meshes / instancing involved
        if ( debugQuads ) {
            if ( debugMaterial == null ) {
                var s = Shader.Find( "Custom/CrystalDebugQuads" );
                debugMaterial = s != null ? new Material( s ) { hideFlags = HideFlags.DontSave } : null;
            }

            if ( debugMaterial != null ) {
                debugMaterial.SetBuffer( "_Transforms" , transformBuffer );
                debugMaterial.SetBuffer( "_Homes" , homeBuffer );
                debugMaterial.SetFloat( "_QuadScale" , debugQuadScale );

                Graphics.DrawProcedural( debugMaterial , bounds , MeshTopology.Triangles , crystals.Count * 6 , 1 , cam ,
                    null , ShadowCastingMode.Off , false , gameObject.layer );
            }
        }

        if ( !drawCrystals ) {
            return;
        }

        for ( int i = 0; i < MaxCrystalMeshes; i++ ) {
            if ( argsBuffers[i] == null || blocks[i] == null || i >= crystalMeshes.Length || crystalMeshes[i] == null ) {
                continue;
            }

            // whatever size the crystal was modelled at : fitted to 1 across, its base ( the bottom of
            // the axis that points out of the surface ) on the surface, so its scale is its actual size
            var b = crystalMeshes[i].bounds;
            float biggest = Mathf.Max( b.size.x , b.size.y , b.size.z , 1e-6f );

            Vector3 basePoint = b.center;
            basePoint[NormalIndex] = b.min[NormalIndex];

            blocks[i].SetBuffer( "_Transforms" , transformBuffer );
            blocks[i].SetBuffer( "_Homes" , homeBuffer );
            blocks[i].SetInteger( "_Offset" , meshStarts[i] ); // a real int ( SetInt sends a float )
            blocks[i].SetVector( "_CrystalMeshFit" , new Vector4( basePoint.x , basePoint.y , basePoint.z , 1 / biggest ) );
            blocks[i].SetFloat( "_ZStretch" , zStretch );

            ApplyShaderValues( blocks[i] );

            Graphics.DrawMeshInstancedIndirect( crystalMeshes[i] , 0 , material , bounds , argsBuffers[i] , 0 , blocks[i] ,
                ShadowCastingMode.On , true , gameObject.layer , cam );
        }
    }
}
