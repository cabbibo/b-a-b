using MagicCurve;
using UnityEngine;

/*
    CrystalDrop, building itself ( it used to be CrystalDropGenerator ) : with a Generator Preset, Generate Objects builds
    the whole thing from its seed under a "Generated" child -

      - a central crystal, cut by CrystalCutters ( or use your own : Central Crystal Override, the portal's logo )
      - the crystal points round the ring : a tiny sphere, a little cut crystal, an arm line each
      - from each point, a Connect With Magic Curves curve to the Focus Point
      - with a Drop Parent, one meta curve up to it ( Regenerate On Change keeps one that's there : only its start moves )
      - all drawn by CurveOptimizedRenderers, and plugged into itself

    How it builds is its Generator settings ( its own copy : tune them, then Save To Preset ). No Generator Preset, no
    building ( one put together by hand ). The cut crystals re-cut themselves from their seeds when loaded, so nothing
    needs saving as an asset. Rebuilds only when you press Generate Objects ( or , with Regenerate On Change ticked ,
    when you let go of a change in edit mode )
*/
public partial class CrystalDrop
{
    [Section( "Generator" )]
    public int seed = 1;
    [Tooltip( "Edit mode : build again whenever something it's built from changes ( once it's been generated ) , meta curve too. Off = only when you press Generate Objects" )]
    public bool regenerateOnChange = false;
    [Tooltip( "Use this as the central crystal ( the portal's logo ) instead of cutting one" )]
    public Transform centralCrystalOverride;
    [Tooltip( "How it builds ( its own copy : the Generator Preset's lands here when it's put in the slot )" )]
    public CrystalDropGeneratorSettings generator = new();

    // it's been built by its generating ( so a CrystalDrop under it aims its meta curve at it, not its crystal, which
    // gets rebuilt )
    public bool IsGenerated => generatorPreset != null || generated != null;

    // ( an old CrystalDropGenerator handing over what it built )
    public void AdoptGenerated( GameObject built )
    {
        if ( built != null ) generated = built;
    }

    // a generator preset made from our own settings : it's ours already, nothing to take from it
    public void UseGeneratorPresetAsIs( CrystalDropGeneratorPreset p )
    {
        generatorPreset = p;
        appliedGeneratorPreset = p;
    }

    // the materials come from its look ( its own, or the default one )
    Material CutCrystalMaterial => Look != null ? Look.cutCrystalMaterial : null;

    Material ArmLineMaterial
    {
        get
        {
            if ( Look != null && Look.armLineMaterial != null ) return Look.armLineMaterial;
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.GetBuiltinExtraResource<Material>( "Sprites-Default.mat" ); // ( a saved asset : stays on the line )
#else
            return null;
#endif
        }
    }

    [SerializeField, HideInInspector] GameObject generated; // the "Generated" child it built




    [EasyButtons.Button( "Generate Objects" )]
    public void Generate()
    {
        var drop = this;

        // no generator preset, no generating ( one put together by hand )
        if ( generatorPreset == null ) {
            Debug.LogWarning( "[CrystalDrop] " + name + " has no Generator Preset : nothing to build from" , this );
            return;
        }

        if ( drop.focusPoint == null ) {
            Debug.LogWarning( "[CrystalDrop] Set the CrystalDrop's Focus Point ( the portal ) : the point curves go to it" , this );
        }

        // rebuilding on a change : a meta curve made already is kept ( maybe shaped by hand ) , only its start follows
        Transform keptMeta = keepMetaNextBuild && generated != null ? generated.transform.Find( "MetaCurve" ) : null;
        keepMetaNextBuild = false;
        if ( keptMeta != null && metaBuiltFor == drop.dropParent ) keptMeta.SetParent( transform , true );
        else keptMeta = null;

        Clear();

        generated = new GameObject( "Generated" );
        generated.transform.SetParent( transform , false );

        // ( not on the undo history : undoing a whole generated build, procedural meshes and all, crashed Unity.
        // Regenerating is the undo )

        var rand = new System.Random( seed );
        float Rand() => (float)rand.NextDouble();

        // where the points go round the ring ( its x / y )
        var angles = new float[generator.pointCount];
        var radii = new float[generator.pointCount];

        for ( int k = 0; k < generator.pointCount; k++ ) {
            angles[k] = ( k + ( Rand() - .5f ) * generator.pointAngleRandomness ) / generator.pointCount * Mathf.PI * 2;
            radii[k] = drop.RingRadius + ( Rand() - .5f ) * 2 * generator.pointRadiusRandomness * DropScale;
        }

        // the middle : a crystal pointing out toward each point, and two flat ones forward + back hiding where they meet
        Transform central = centralCrystalOverride;

        if ( central == null ) {
            central = new GameObject( "CentralCrystal" ).transform;
            central.SetParent( generated.transform , false );

            // ( its own random numbers, so changing the variance doesn't move the points )
            var armRand = new System.Random( seed * 7 + 3 );

            for ( int k = 0; k < generator.pointCount; k++ ) {
                float length = generator.centralRadialHeight * ( 1 + ( (float)armRand.NextDouble() - .5f ) * 2 * generator.centralArmLengthVariance );
                var radial = MakeCrystal( "Radial " + k , central , Mathf.Max( .05f , length ) , generator.centralRadialRadius , generator.centralCrystalCutAngle , seed * 7 + k * 13 + 1 );
                Vector3 outLocal = new Vector3( Mathf.Cos( angles[k] ) , Mathf.Sin( angles[k] ) , 0 );
                radial.localRotation = Quaternion.FromToRotation( Vector3.up , outLocal ); // ( a cut crystal grows up its y )
            }

            MakeCover( central , angles );
        }

        // the points, each facing out
        var points = new GameObject[generator.pointCount];

        for ( int k = 0; k < generator.pointCount; k++ ) {
            float angle = angles[k];
            float radius = radii[k];

            Vector3 outward = Mathf.Cos( angle ) * central.right + Mathf.Sin( angle ) * central.up;

            var point = new GameObject( "CrystalPoint " + k ).transform;
            point.SetParent( generated.transform , false );
            point.SetPositionAndRotation( central.position + outward * radius , Quaternion.LookRotation( outward , central.forward ) );
            points[k] = point.gameObject;

            // the tiny sphere ( lights with the point )
            var sphere = GameObject.CreatePrimitive( PrimitiveType.Sphere );
            DestroyNow( sphere.GetComponent<Collider>() );
            sphere.name = "Sphere";
            sphere.transform.SetParent( point , false );
            sphere.transform.localScale = Vector3.one * generator.pointSphereSize;
            var sphereMat = Look != null && Look.pointSphereMaterial != null ? Look.pointSphereMaterial : CutCrystalMaterial;
            if ( sphereMat != null ) sphere.GetComponent<MeshRenderer>().sharedMaterial = sphereMat;

            // a line from the middle, down the middle of its crystal arm, out to it ( lights with it too )
            // ( one quad : its y stretched from the middle to the point, lying flat in the ring, facing the way the ring does )
            if ( generator.armLines ) {
                var quad = GameObject.CreatePrimitive( PrimitiveType.Quad );
                DestroyNow( quad.GetComponent<Collider>() );
                quad.name = "Arm Line";
                quad.transform.SetParent( point , false );

                Vector3 along = point.position - central.position;
                quad.transform.SetPositionAndRotation( central.position + along * .5f , Quaternion.LookRotation( central.forward , along ) );
                // ( its length is the real distance : undo whatever scale it's sitting in, the dropper's own included. Its
                // width scales with the dropper )
                float parentScale = Mathf.Max( 1e-5f , point.lossyScale.x );
                quad.transform.localScale = new Vector3( generator.armLineWidth * DropScale , along.magnitude , 1 ) / parentScale;

                var quadRenderer = quad.GetComponent<MeshRenderer>();
                quadRenderer.sharedMaterial = ArmLineMaterial;
                quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // its little crystal ( lights with it too )
            if ( generator.pointCrystals ) {
                var crystal = MakeCrystal( "Crystal" , point , generator.pointCrystalHeight , generator.pointCrystalRadius , generator.centralCrystalCutAngle , seed * 131 + k * 17 + 3 );
                crystal.localRotation = Quaternion.Euler( 90 , 0 , 0 ); // pointing out along the point's forward
            }

            // its curves to the focus point
            if ( generator.curvePrefab != null && drop.focusPoint != null ) {
                var connect = MakeConnection( "Connection" , point , point , drop.focusPoint , generator.curvePrefab , 1 , seed * 977 + k , // one curve : point to focus
                    generator.curveSpread , generator.curveTwist , generator.curveNoise , generator.curveNoiseSize , generator.curveWidth , generator.curveForwardStart , generator.curveForwardEnd ,
                    Look != null ? Look.pointCurveMaterial : null , generator.curveRadius );
                connect.widthShape = generator.curveWidthShape;
                connect.GenerateNow();
            }
        }

        drop.centralCrystal = central;
        drop.crystalPoints = points;

#if UNITY_EDITOR
        builtRingRadius = drop.ringRadius;
        builtScale = DropScale;
        builtFocus = drop.focusPoint;
#endif

        // up to the parent : one curve of its own ( or the one kept , its start moved )
        if ( keptMeta != null ) KeepMeta( keptMeta );
        else GenerateMeta();

        drop.Refresh();

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty( this );
        if ( !Application.isPlaying && gameObject.scene.IsValid() ) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty( gameObject.scene );
#endif
    }

    // the meta curve on its own : from our focus point ( where the point curves meet ) up to the parent's middle.
    // Built again ( or taken away ) whenever the Drop Parent changes, or there should be one and there isn't
    [EasyButtons.Button( "Generate Meta Curve" )]
    public void GenerateMeta()
    {
        var drop = this;
        if ( generated == null ) return;

        var old = generated.transform.Find( "MetaCurve" );
        if ( old != null ) DestroyNow( old.gameObject );

        drop.metaCurve = null;
        metaBuiltFor = drop.dropParent;

        var metaPrefab = generator.metaCurvePrefab != null ? generator.metaCurvePrefab : generator.curvePrefab;

        // a generated parent's crystal gets thrown away when it regenerates, so aim at the parent itself then
        // ( its crystal sits right on it )
        Transform parentTarget = drop.dropParent != null && drop.dropParent.IsGenerated && drop.dropParent.centralCrystalOverride == null
            ? drop.dropParent.transform
            : drop.dropParent != null ? drop.dropParent.centralCrystal : null;
        Transform metaStart = drop.focusPoint != null ? drop.focusPoint : drop.centralCrystal;

        if ( drop.dropParent == null ) return; // the root : none
        if ( parentTarget == null || metaStart == null || metaPrefab == null ) {
            Debug.LogWarning( "[CrystalDrop] Can't make the meta curve : " +
                              ( metaPrefab == null ? "no curve prefab" : parentTarget == null ? "the Drop Parent has no central crystal" : "no focus point" ) , this );
            return;
        }

        var meta = MakeConnection( "MetaCurve" , generated.transform , metaStart , parentTarget , metaPrefab , 1 , seed * 389 + 5 ,
            generator.metaSpread , 0 , generator.metaNoise , generator.metaNoiseSize , generator.metaWidth , generator.metaForwardStart , generator.metaForwardEnd , Look != null ? Look.metaCurveMaterial : null , generator.metaCurveRadius );
        meta.pointsPerCurve = generator.metaPointsPerCurve;
        meta.spreadShape = generator.metaSpreadShape;
        meta.widthShape = generator.metaWidthShape;
        meta.endTaperLength = generator.metaEndTaper * DropScale;
        meta.endResolutionWeight = generator.metaEndResolutionWeight;
        meta.endsFollow = true; // ( moving the dropper / its parent : only its ends go with it , not shaped again )
        meta.GenerateNow();

        if ( meta.curves.Count > 0 ) drop.metaCurve = meta.curves[0];

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty( this );
#endif
    }

    [System.NonSerialized] bool keepMetaNextBuild; // ( Regenerate On Change : keep the meta curve there is )

    // the meta curve there was , back under the new build : not shaped again , just its first point onto where it
    // starts now
    void KeepMeta( Transform kept )
    {
        kept.SetParent( generated.transform , true );

        var meta = kept.GetComponent<ConnectWithMagicCurves>();
        Transform metaStart = focusPoint != null ? focusPoint : centralCrystal;
        metaCurve = null;
        if ( meta == null ) return;

        meta.endsFollow = true;
        meta.pointA = metaStart;

        foreach (var curve in meta.curves) {
            if ( curve == null || curve.positions.Count == 0 || metaStart == null ) continue;
            curve.positions[0] = metaStart.position;
            curve.FullBake();
        }

        if ( meta.curves.Count > 0 ) metaCurve = meta.curves[0];
    }

    [SerializeField, HideInInspector] CrystalDrop metaBuiltFor;

    // ones made before the meta curve could be tight at its ends ( 0 ) get set up for it once ( Update )
    [SerializeField, HideInInspector] int setupVersion = 1;
    [SerializeField, HideInInspector] float       builtRingRadius; // what it was built from ( edit mode builds again when they change )
    [SerializeField, HideInInspector] Transform   builtFocus;
    [SerializeField, HideInInspector] float       builtScale;

#if UNITY_EDITOR
    // edit mode : the Drop Parent changed ( it's on the CrystalDrop, so our OnValidate doesn't hear it ), or there's
    // a parent and no meta curve : make it
    void GenerationEditorTick()
    {
        if ( Application.isPlaying || generated == null ) return;

        var drop = this;

        // made before meta curves could be small + precise at their ends : set this one up for it, and rebuild its meta curve
        if ( setupVersion < 1 ) {
            setupVersion = 1;
            generator.metaWidthShape = AnimationCurve.Constant( 0 , 1 , 1 ); // ( the old one ramped up over 15% of the whole curve )
            generator.metaEndTaper = 6;
            generator.metaEndResolutionWeight = .9f;
            generator.metaPointsPerCurve = Mathf.Max( generator.metaPointsPerCurve , 20 );
            UnityEditor.EditorUtility.SetDirty( this );

            GenerateMeta();
            drop.Refresh();
            Debug.Log( "[CrystalDrop] " + name + " : meta curve set up to be tight at its ends" , this );
            return;
        }

        // what we build from that lives on the CrystalDrop ( the ring's size, its scale, where the curves go ) changed :
        // build again ( scale : past a little rounding. Built before it knew its scale = built at 1 )
        float built        = builtScale > 0 ? builtScale : 1;
        bool  scaleChanged = Mathf.Abs( DropScale - built ) > built * .001f;
        if ( regenerateOnChange && ( drop.ringRadius != builtRingRadius || scaleChanged || drop.focusPoint != builtFocus ) ) {
            RequestRegenerate();
            return;
        }

        if ( regenerateOnChange && ( drop.dropParent != metaBuiltFor || ( drop.dropParent != null && drop.metaCurve == null && !triedMeta ) ) ) {
            triedMeta = true; // ( once, if it can't : not every frame )
            GenerateMeta();
            drop.Refresh();
        }

        if ( drop.metaCurve != null ) triedMeta = false; // ( got one : free to make it again if it goes missing )
    }

    [System.NonSerialized] bool triedMeta;
#endif

    [EasyButtons.Button( "Clear Generated" )]
    public void Clear()
    {
        if ( generated != null ) DestroyNow( generated );
        generated = null;

        // ( found by name too, in case the reference got lost )
        var stale = transform.Find( "Generated" );
        if ( stale != null ) DestroyNow( stale.gameObject );
    }

    // a crystal cut from a seed ( the same every time it loads )
    Transform MakeCrystal( string name , Transform parent , float height , float radius , float cutAngle , int crystalSeed )
    {
        var go = new GameObject( name );
        go.transform.SetParent( parent , false );

        var filter = go.AddComponent<MeshFilter>();
        var renderer = go.AddComponent<MeshRenderer>();
        if ( CutCrystalMaterial != null ) renderer.sharedMaterial = CutCrystalMaterial;

        // ( set up before it's turned on, so its own enable doesn't cut with nothing )
        go.SetActive( false );

        var cutter = go.AddComponent<CrystalCutter>();
        cutter.crystalHeight = height;
        cutter.crystalRadius = radius;
        cutter.cutAngle = cutAngle;
        cutter.doAllCutsOnStart = true; // ( its mesh isn't saved : it's cut again on load )

        var seeded = go.AddComponent<SeededCrystalCutter>();
        seeded.seed = crystalSeed;

        // ( the crystal shader's settings - hue, noise, the orb in the middle - are the CrystalDrop's look's : it puts them on )

        go.SetActive( true );
        seeded.Cut();

        if ( filter.sharedMesh == null ) Debug.LogWarning( "[CrystalDrop] " + name + " didn't cut" , go );
        return go.transform;
    }

    // everything that changes what gets built : the same = nothing to rebuild
    [System.NonSerialized] string lastBuildKey;

    string BuildKey() => JsonUtility.ToJson( generator ) + seed + ( centralCrystalOverride != null ? centralCrystalOverride.GetInstanceID() : 0 );

    // the cover over the middle : a prism with a corner along each arm, a point in the middle front + back
    void MakeCover( Transform central , float[] armAngles )
    {
        var go = new GameObject( "Cover" );
        go.transform.SetParent( central , false );
        go.SetActive( false ); // ( set up before it builds )

        go.AddComponent<MeshFilter>();
        var renderer = go.AddComponent<MeshRenderer>();
        if ( CutCrystalMaterial != null ) renderer.sharedMaterial = CutCrystalMaterial;

        var cover = go.AddComponent<CrystalCover>();
        cover.angles = (float[])armAngles.Clone();
        cover.radius = generator.centerCoverRadius;
        cover.height = generator.centerCoverHeight;
        cover.depth = generator.centerCoverDepth;
        cover.randomness = generator.centerCoverRandomness;
        cover.seed = seed * 31 + 5;

        go.SetActive( true );
    }

    ConnectWithMagicCurves MakeConnection( string name , Transform parent , Transform a , Transform b , GameObject prefab , int count , int connectSeed ,
        float spread , float twist , float noise , float noiseSize , float width , float forwardStart , float forwardEnd , Material material , float radius )
    {
        var go = new GameObject( name );
        go.transform.SetParent( parent , false );

        // ( the curves are in meters, wherever they sit : the dropper's scale goes on them here )
        float s = DropScale;

        var c = go.AddComponent<ConnectWithMagicCurves>();
        c.pointA = a;
        c.pointB = b;
        c.curvePrefab = prefab;
        c.count = count;
        c.seed = connectSeed;
        c.spread = spread * s;
        c.twist = twist;
        c.noiseAmount = noise * s;
        c.noiseSize = noiseSize * s;
        c.width = width * s;
        c.forwardOffsetStart = forwardStart * s;
        c.forwardOffsetEnd = forwardEnd * s;
        c.optimizedRenderer = generator.optimizedRenderer;
        c.optimizedMaterial = material;
        c.optimizedRadius = radius * s;
        return c;
    }

    void DestroyNow( Object o )
    {
        if ( o == null ) return;

        if ( Application.isPlaying ) {
            Destroy( o );
            return;
        }

        DestroyImmediate( o );
    }


#if UNITY_EDITOR
    // its generator settings ( or seed ... ) changed : build it again, once there's something built ( from OnValidate )
    void GenerationOnValidate()
    {
        string key = BuildKey();
        if ( key == lastBuildKey ) return; // nothing that changes what's built

        bool justLoaded = lastBuildKey == null; // ( Unity calls this loading too : nothing's actually changed then )
        lastBuildKey = key;
        if ( justLoaded ) return;

        if ( !regenerateOnChange || Application.isPlaying || generated == null ) return;
        if ( UnityEditor.EditorUtility.IsPersistent( gameObject ) ) return; // the prefab asset itself : not there

        RequestRegenerate();
    }

    /*
        Rebuilding waits till you let go : not while you're dragging a value / a handle ( something's held : the GUI's
        hot control ), and not till the changes have stopped coming for a moment
    */

    double regenerateAfter;
    bool   regenerateQueued;

    void RequestRegenerate()
    {
        regenerateAfter = UnityEditor.EditorApplication.timeSinceStartup + .4;

        if ( !regenerateQueued ) {
            regenerateQueued = true;
            UnityEditor.EditorApplication.update += RegenerateWhenReleased;
        }
    }

    void RegenerateWhenReleased()
    {
        if ( this == null ) {
            UnityEditor.EditorApplication.update -= RegenerateWhenReleased;
            return;
        }

        if ( GUIUtility.hotControl != 0 ) return;                                               // still dragging
        if ( UnityEditor.EditorApplication.timeSinceStartup < regenerateAfter ) return;           // still changing

        UnityEditor.EditorApplication.update -= RegenerateWhenReleased;
        regenerateQueued = false;

        if ( isActiveAndEnabled && generated != null && !Application.isPlaying ) {
            keepMetaNextBuild = true;
            Generate();
        }
    }
#endif
}
