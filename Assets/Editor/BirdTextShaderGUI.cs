using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using TMPro.EditorUtilities;

// Material inspector for TextMeshPro/Bird Text :
// the normal TMP inspector, plus a 'Bird Text' section for the iridescence / shine / depth
public class BirdTextShaderGUI : TMP_SDFShaderGUI
{
    static readonly string[] IriProps = {
        "_IriFace" , "_IriOutline" , "_IriOutlineOffset" , "_IriBrightness" ,
        "_IriScale" , "_IriAngle" , "_IriContour" , "_IriView" , "_IriSpeed" ,
        "_IriNoise" , "_IriNoiseSize" , "_IriNoiseBands" , "_IriNoiseSpeed" ,
        "_ShineColor" , "_ShineScale" , "_ShineWidth" , "_ShineSpeed" ,
        "_Solid" , "_SolidCutoff"
    };

    public override void OnGUI( MaterialEditor editor , MaterialProperty[] props )
    {
        base.OnGUI( editor , props );

        EditorGUI.indentLevel = 0;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField( "Bird Text" , EditorStyles.boldLabel );

        // one dropdown for how it draws ( see TextQueue )
        Material mat = editor.target as Material;
        EditorGUI.BeginChangeCheck();
        TextQueue queue = (TextQueue)EditorGUILayout.EnumPopup( new GUIContent( "Render Queue" ,
            "Transparent : blended , the usual\n" +
            "On Top : over everything in the world ( ignores depth ) , still under the post processing\n" +
            "Geometry / Geometry+20 : solid ( cut out ) , writes depth , can cast shadows ( the renderer's Cast Shadows on )\n" +
            "GUI : for text on a Screen Space - Overlay canvas , which draws after the post processing , over everything" ) ,
            GetQueue( mat ) );
        if( EditorGUI.EndChangeCheck() )
        {
            foreach( Object t in editor.targets )
            {
                Undo.RecordObject( t , "Render Queue" );
                SetQueue( (Material)t , queue );
                EditorUtility.SetDirty( t );
            }
        }
        if( queue == TextQueue.GUI ) EditorGUILayout.HelpBox( "After the post processing only on a Screen Space - Overlay canvas ( a material can't draw after the post on its own ). On a world text it's the same as On Top." , MessageType.None );

        // a canvas draws every pass , the shadow pass too : on UI text it has to draw nothing
        MaterialProperty shadowMask = FindProperty( "_ShadowColorMask" , props , false );
        if( shadowMask != null )
        {
            EditorGUI.BeginChangeCheck();
            bool onCanvas = EditorGUILayout.Toggle( new GUIContent( "On A UI Canvas" ,
                "On for text on a canvas ( the menus ) : else the shadow pass draws the letters black over themselves" ) ,
                shadowMask.floatValue < .5f );
            if( EditorGUI.EndChangeCheck() ) shadowMask.floatValue = onCanvas ? 0 : 15;
        }

        foreach( string name in IriProps )
        {
            MaterialProperty p = FindProperty( name , props , false );
            if( p != null ){ editor.ShaderProperty( p , p.displayName ); }
        }

        // Bird Opal's ( everything starting _Opal , the version dropdown first ) , Temple Text's ( _Temple )
        foreach( string group in new[] { "Opal" , "Temple" } )
        {
            bool header = false;
            foreach( MaterialProperty p in props )
            {
                if( !p.name.StartsWith( "_" + group ) ) continue;
                if( !header ){ EditorGUILayout.Space(); EditorGUILayout.LabelField( group , EditorStyles.boldLabel ); header = true; }
                editor.ShaderProperty( p , p.displayName );
            }
        }
    }

    public enum TextQueue { Transparent , OnTop , Geometry , GeometryPlus20 , GUI }

    // which one it is : saved as a tag , or worked out from how it's set ( older materials )
    public static TextQueue GetQueue( Material mat )
    {
        string tag = mat.GetTag( "BirdTextQueue" , false , "" );
        if( System.Enum.TryParse( tag , out TextQueue saved ) ) return saved;

        if( mat.HasProperty( "_ZWrite" ) && mat.GetFloat( "_ZWrite" ) > .5f )
            return mat.renderQueue >= (int)RenderQueue.Geometry + 20 ? TextQueue.GeometryPlus20 : TextQueue.Geometry;
        return IsOnTop( mat ) ? TextQueue.OnTop : TextQueue.Transparent;
    }

    // transparent / on top / GUI : blended , no depth . Geometry ( +20 ) : solid , cut out ( Solid on ) , opaque
    // blend , writes depth , so it shadows . GUI : as on top ( ZTest Always , what an overlay canvas needs ) , both sides
    public static void SetQueue( Material mat , TextQueue queue )
    {
        bool solid = queue == TextQueue.Geometry || queue == TextQueue.GeometryPlus20;
        bool over  = queue == TextQueue.OnTop || queue == TextQueue.GUI;

        mat.SetOverrideTag( "BirdTextQueue" , queue.ToString() );
        if( mat.HasProperty( "_ZWrite" ) ) mat.SetFloat( "_ZWrite" , solid ? 1 : 0 );
        if( mat.HasProperty( "_DstBlend" ) ) mat.SetFloat( "_DstBlend" , (float)( solid ? BlendMode.Zero : BlendMode.OneMinusSrcAlpha ) );
        mat.SetFloat( "_ZTestMode" , (float)( over ? CompareFunction.Always : CompareFunction.LessEqual ) );
        mat.SetOverrideTag( "RenderType" , solid ? "TransparentCutout" : "" );
        if( solid ) mat.SetFloat( "_Solid" , 1 ); // ( no soft edges without blending )
        if( queue == TextQueue.GUI && mat.HasProperty( "_CullMode" ) ) mat.SetFloat( "_CullMode" , 0 );

        mat.renderQueue = solid ? (int)RenderQueue.Geometry + ( queue == TextQueue.GeometryPlus20 ? 20 : 0 )
                        : over  ? (int)RenderQueue.Overlay
                        : -1;
    }

    public static bool IsOnTop( Material mat )
    {
        return mat.GetFloat( "_ZTestMode" ) == (float)CompareFunction.Always;
    }

    // On top = ignore depth + draw after everything else ( like the old 'Distance Field On Top' shader )
    public static void SetOnTop( Material mat , bool onTop )
    {
        SetQueue( mat , onTop ? TextQueue.OnTop : TextQueue.Transparent );
    }
}
