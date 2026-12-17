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

        Material mat = editor.target as Material;
        bool onTop = IsOnTop( mat );

        EditorGUI.BeginChangeCheck();
        onTop = EditorGUILayout.Toggle( "Draw On Top" , onTop );
        if( EditorGUI.EndChangeCheck() )
        {
            foreach( Object t in editor.targets )
            {
                Undo.RecordObject( t , "Draw On Top" );
                SetOnTop( (Material)t , onTop );
                EditorUtility.SetDirty( t );
            }
        }

        foreach( string name in IriProps )
        {
            MaterialProperty p = FindProperty( name , props , false );
            if( p != null ){ editor.ShaderProperty( p , p.displayName ); }
        }
    }

    public static bool IsOnTop( Material mat )
    {
        return mat.GetFloat( "_ZTestMode" ) == (float)CompareFunction.Always;
    }

    // On top = ignore depth + draw after everything else ( like the old 'Distance Field On Top' shader )
    public static void SetOnTop( Material mat , bool onTop )
    {
        mat.SetFloat( "_ZTestMode" , (float)( onTop ? CompareFunction.Always : CompareFunction.LessEqual ) );
        mat.renderQueue = onTop ? (int)RenderQueue.Overlay : -1;
    }
}
