using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WrenUtils;

[ExecuteAlways]
public class Portal : MonoBehaviour
{
    public int sceneID;

    public bool demo;

    public bool isOn;

    public int       biome;
    public int       questID;
    public Transform startPoint;

    [Tooltip( "Optional : the path back in from this portal ( Ether ). Brought crystals fly along it to the truth " +
              "instead of the default arch. Either end can be the truth's" )]
    public MagicCurve.Curve returnPath;

    public Transform portalBase;

    public PortalCollision portalCollision;

    public new Collider collider;

    public Collision collision;

    public Transform collisionPointFront;
    public Transform collisionPointBack;

    public MeshRenderer gateRenderer;
    public MeshRenderer portalRenderer;

    public float portalShownAmount;


    public Transform      collisionPoint;
    public ParticleSystem successParticles;

    [Tooltip( "Shut, whatever else says : shows closed and can't be flown into (tutorials lock portals until they're done)." )]
    public bool locked;


    public void OnEnable()
    {
        portalCollision.portal = this;

        // ( an empty Collider broke the portal : opening it and flying in both switch it ) the portal mesh's own
        if ( collider == null ) {
            collider = portalCollision.GetComponent<Collider>();
            if ( collider == null ) Debug.LogWarning( name + " : no Collider set on the portal , or on its portal mesh" , this );
        }
    }


    private MaterialPropertyBlock portalMPB;

    public void Update()
    {

        if ( portalMPB == null ) {
            portalMPB = new MaterialPropertyBlock();
        }


        if ( portalRenderer == null ) {
            return;
        }

        portalRenderer.GetPropertyBlock( portalMPB );
        portalMPB.SetFloat( "_PortalOpen" , isOn && !locked ? 1 : 0 );

        if ( portalBase != null ) {
            portalMPB.SetVector( "_BasePosition" , portalBase.position );
        }

        SetRevealSpace();

        portalMPB.SetFloat( "_PortalAmountShown" , portalShownAmount );
        portalMPB.SetFloat( "_OpenAmount" , portalShownAmount );

        /*
         * The cubemap is a nice-to-have, the rest is not. This used to come first-ish and throw
         * whenever there was no SceneController (edit mode, Timeline preview, the demo scene)
         * or no cubemap for this sceneID, and a throw here means SetPropertyBlock never runs :
         * _BasePosition stays at the world origin and _PortalAmountShown never arrives, so the
         * reveal in the shader discards the whole portal.
         */
        Cubemap cubemap = OtherWorldCubemap();

        if ( cubemap != null ) {
            portalMPB.SetTexture( "_OtherWorldCubemap" , cubemap );
        }

        portalRenderer.SetPropertyBlock( portalMPB );
    }


    // after animation / cutscenes have had their say this frame, so nothing re-opens a locked portal
    public void LateUpdate()
    {
        if ( Application.isPlaying && locked && collider != null && collider.enabled ) {
            collider.enabled = false;
        }
    }


    public void SetLocked( bool value )
    {
        locked = value;

        // unlocking : give back the collider if the portal is meant to be open
        if ( !locked && collider != null && isOn ) {
            collider.enabled = true;
        }
    }


    /*
     * The reveal works in the portal mesh's own (local) space, measured against the mesh's
     * size : _BaseLocal is where it grows from, _RevealRadius is the distance from there to
     * the furthest corner of the mesh bounds. So portalShownAmount 0 = hidden, 1 = fully
     * shown, whatever the portal's size, scale or rotation.
     */
    MeshFilter portalFilter;

    void SetRevealSpace()
    {
        if ( portalFilter == null ) {
            portalFilter = portalRenderer.GetComponent<MeshFilter>();
        }

        if ( portalFilter == null || portalFilter.sharedMesh == null ) {
            return;
        }

        Bounds b = portalFilter.sharedMesh.bounds;

        Vector3 baseLocal = portalBase != null
            ? portalRenderer.transform.InverseTransformPoint( portalBase.position )
            : b.center;

        float radius = 0;

        for ( int i = 0; i < 8; i++ ) {
            Vector3 corner = new Vector3(
                ( i & 1 ) == 0 ? b.min.x : b.max.x ,
                ( i & 2 ) == 0 ? b.min.y : b.max.y ,
                ( i & 4 ) == 0 ? b.min.z : b.max.z );

            radius = Mathf.Max( radius , Vector3.Distance( baseLocal , corner ) );
        }

        portalMPB.SetVector( "_BaseLocal" , baseLocal );
        portalMPB.SetFloat( "_RevealRadius" , Mathf.Max( radius , .0001f ) );

        SetRippleSpace( portalFilter.sharedMesh , b );
    }


    /*
     * The ripples go out from the middle of the portal's geometry ( its area weighted center, worked
     * out once from the triangles ). _RippleU / _RippleV are the portal's two flat local axes ( its
     * two biggest sides ) , w = how far the geometry reaches from the center along that axis, so the
     * shader can measure in portal sizes : 0 at the center , 1 at the furthest edge.
     */
    Mesh    rippleMesh;
    Vector3 rippleCenter;

    void SetRippleSpace( Mesh mesh , Bounds b )
    {
        if ( mesh != rippleMesh ) {
            rippleMesh = mesh;
            rippleCenter = GeometryCenter( mesh , b );
        }

        // the thinnest side is the way the portal faces , the other two are flat across it
        Vector3 e = b.extents;
        int thin = e.x <= e.y && e.x <= e.z ? 0 : ( e.y <= e.z ? 1 : 2 );
        int u = thin == 0 ? 1 : 0;
        int v = thin == 2 ? 1 : 2;

        portalMPB.SetVector( "_RippleCenter" , rippleCenter );
        portalMPB.SetVector( "_RippleU" , RippleAxis( u , b ) );
        portalMPB.SetVector( "_RippleV" , RippleAxis( v , b ) );
    }

    // that local axis , w = the furthest the bounds go from the center along it
    Vector4 RippleAxis( int axis , Bounds b )
    {
        Vector4 a = Vector4.zero;
        a[axis] = 1;
        a.w = Mathf.Max( b.max[axis] - rippleCenter[axis] , rippleCenter[axis] - b.min[axis] , .0001f );
        return a;
    }

    // the middle of the geometry : each triangle's center , weighted by its area ( bounds center if we can't read it )
    static Vector3 GeometryCenter( Mesh mesh , Bounds b )
    {
        if ( !mesh.isReadable ) return b.center;

        var verts = mesh.vertices;
        var tris = mesh.triangles;
        Vector3 sum = Vector3.zero;
        float total = 0;

        for ( int i = 0; i + 2 < tris.Length; i += 3 ) {
            Vector3 p0 = verts[tris[i]] , p1 = verts[tris[i + 1]] , p2 = verts[tris[i + 2]];
            float area = Vector3.Cross( p1 - p0 , p2 - p0 ).magnitude;
            sum += ( p0 + p1 + p2 ) / 3 * area;
            total += area;
        }

        return total > 0 ? sum / total : b.center;
    }


    Cubemap OtherWorldCubemap()
    {
        // no God in edit mode : read the list off the God prefab instead , so you see where it goes
        SceneController sc = Application.isPlaying ? God.sceneController : EditModeSceneController();

        if ( sc == null || sc.cubemaps == null || sceneID < 0 || sceneID >= sc.cubemaps.Length ) {
            return null;
        }

        return sc.cubemaps[sceneID];
    }

    static SceneController editModeSceneController;

    static SceneController EditModeSceneController()
    {
        if ( editModeSceneController == null ) {
            var god = Resources.Load<GameObject>( "Prefabs/God" );
            editModeSceneController = god != null ? god.GetComponentInChildren<SceneController>( true ) : null;
        }

        return editModeSceneController;
    }


    public void OnCollision( Collision c )
    {

        // locked, or already taking us somewhere ( several of the bird's colliders hit in the same step )
        if ( locked || God.sceneController.inLoadingTransition ) {
            return;
        }

        float l1 = Vector3.Distance( God.camera.transform.position , collisionPointFront.position );
        float l2 = Vector3.Distance( God.camera.transform.position , collisionPointBack.position );

        if ( l1 < l2 ) {
            collisionPoint = collisionPointFront;
        } else {
            collisionPoint = collisionPointBack;
        }

        collision = c;


        // the Steam demo ends here : fade to black instead of going to the island
        // ( demo portals too : the old DemoEnder screen is retired ). Only in the demo build :
        // everywhere else ( editor , full game ) every portal just goes where it goes
#if BUILD_DEMO
        if ( God.sceneController.IsDemoEndPortal( this ) || demo ) {
            God.sceneController.FadeToBlackDemoEnd( this );
            collider.enabled = false;
            return;
        }
#endif

        God.sceneController.LoadSceneFromPortal( this );

        collider.enabled = false;

    }


    public void OpenPortal()
    {
        isOn = true;
        collider.enabled = true;
        portalRenderer.enabled = true;
        portalShownAmount = 0;
    }

    public void SetPortalFull()
    {

        isOn = true;
        print( gameObject.name + " SETTING FULL" );
        collider.enabled = true;
        if ( portalRenderer != null ) portalRenderer.enabled = true;
        portalShownAmount = 1;
    }


    public void SetPortalOff()
    {
        isOn = false;
        collider.enabled = false;
        if ( portalRenderer != null ) portalRenderer.enabled = false;
        portalShownAmount = 0;

    }
}