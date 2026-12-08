using UnityEngine;

/*
    Put on the new truth adder ( NewTruth/NewTruthAdder ) : its position's a global shader value ( _NewTruthAdderPos ),
    and the Quill shaders ( newTruthGlow.cginc ) get brighter and more chromatic near it, and pushed out from it. Key Strength on a cut scene's
    timeline to bring it in and out ( 0 = off : everything as it was )
*/
[ExecuteAlways]
public class NewTruthAdderGlobals : MonoBehaviour
{
    static readonly int PosID        = Shader.PropertyToID( "_NewTruthAdderPos" );
    static readonly int RadiusID     = Shader.PropertyToID( "_NewTruthGlowRadius" );
    static readonly int StrengthID   = Shader.PropertyToID( "_NewTruthGlowStrength" );
    static readonly int BrightnessID = Shader.PropertyToID( "_NewTruthGlowBrightness" );
    static readonly int ChromaID     = Shader.PropertyToID( "_NewTruthGlowChroma" );
    static readonly int PushID       = Shader.PropertyToID( "_NewTruthGlowPush" );

    [Tooltip( "0 = off. Key this on the cut scene" )]
    [Range( 0 , 1 )] public float strength = 1;

    [Tooltip( "How far out the glow reaches ( world units )" )]
    public float radius = 40;

    [Tooltip( "How much brighter, right at it ( 3 = 4x )" )]
    public float brightness = 3;

    [Tooltip( "How much more chromatic : rainbow bands rolling out, colours pushed away from grey" )]
    public float chroma = 1.5f;

    [Tooltip( "How far meshes are pushed out from it ( world units ), right by it : less further out, none at the radius" )]
    public float push = 2;

    void OnEnable() => Push();
    void LateUpdate() => Push();
    void OnValidate() => Push();
    void OnDidApplyAnimationProperties() => Push();

    void OnDisable() => Shader.SetGlobalFloat( StrengthID , 0 );

    public void Push()
    {
        Shader.SetGlobalVector( PosID , transform.position );
        Shader.SetGlobalFloat( RadiusID , radius );
        Shader.SetGlobalFloat( StrengthID , isActiveAndEnabled ? strength : 0 );
        Shader.SetGlobalFloat( BrightnessID , brightness );
        Shader.SetGlobalFloat( ChromaID , chroma );
        Shader.SetGlobalFloat( PushID , push );
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color( 1 , .8f , .3f , .5f );
        Gizmos.DrawWireSphere( transform.position , radius );
    }
}
