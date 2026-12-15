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
    }


    Cubemap OtherWorldCubemap()
    {
        if ( Application.isPlaying == false ) {
            // no God in edit mode, the material's own cubemap shows instead
            return null;
        }

        SceneController sc = God.sceneController;

        if ( sc == null || sc.cubemaps == null || sceneID < 0 || sceneID >= sc.cubemaps.Length ) {
            return null;
        }

        return sc.cubemaps[sceneID];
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
        if ( God.sceneController.IsDemoEndPortal( this ) ) {
            God.sceneController.FadeToBlackDemoEnd( this );
            collider.enabled = false;
            return;
        }

        if ( demo ) {
            print( "Testing" );
            God.sceneController.EndDemo( this );
        } else {
            God.sceneController.LoadSceneFromPortal( this );
        }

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