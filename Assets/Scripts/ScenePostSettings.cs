using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;
using EasyButtons;


[ExecuteAlways]
public class ScenePostSettings : MonoBehaviour
{
    public Material skyboxMaterial;

    public Material mainModelMaterial;
    public Material birdMaterial;
    public Material terrainMaterial;
    public Material shardTrail;
    public Material forcesMaterial;
    [Tooltip( "The bird's bones here ( empty = its own )" )]
    public Material bonesMaterial;
    [Tooltip( "This island's own font asset ( Make Island Font copies the shared one in next to the scene ) : the large / small / " +
              "info text and every text in this scene in the same typeface ( slide texts , signs ... ) take it each time it's set , " +
              "drawn with its default material ( style that one ) . Empty = fonts left as they are" )]
    public TMPro.TMP_FontAsset textFont;
    [Tooltip( "Optional. With a Text Font : a material made from that font instead of its default ( empty = its default ) . " +
              "Without one : the old way , this material on the large / small / info text and every text in this scene in " +
              "the same font ( empty = their own )" )]
    public Material textMaterial;


    public PostParameters postParameters;

    public bool setOnEnable;

    // skyboxMaterial's _Fade ( its shader multiplies the sky by it ) : animate this from a cut scene to fade the sky
    [Range( 0 , 1 )] public float skyboxFade = 1;
    private                 float lastSkyboxFade = -1;


    public void OnEnable()
    {
        // switched on behind the loading area : not yet, the island's arrival sets us at the
        // top of the wormhole (Scene.SceneLoaded)
        if ( Application.isPlaying && God.instance != null && God.sceneController != null && God.sceneController.inLoadingTransition ) {
            return;
        }

        if ( setOnEnable ) {
            Set();
        }
    }


    // Update is called once per frame
    private void Update()
    {
        // ( only when it changes : it's the material asset )
        if ( skyboxFade != lastSkyboxFade && skyboxMaterial != null && skyboxMaterial.HasProperty( "_Fade" ) ) {
            skyboxMaterial.SetFloat( "_Fade" , skyboxFade );
            lastSkyboxFade = skyboxFade;
        }
    }

    [Button( "Assign Material To Scene Objects" )]
    public void AssignMaterialToSceneObjects()
    {
        // find all objects by tag SceneObjects
        var objs = GameObject.FindGameObjectsWithTag( "SceneObject" );

        for ( int i = 0; i < objs.Length; i++ ) {

            // if weve got an LOD group assign it to everyrenderer underneath
            if ( objs[i].GetComponent<LODGroup>() != null ) {
                foreach (var renderer in objs[i].GetComponentsInChildren<MeshRenderer>()) renderer.material = mainModelMaterial;
            }


            // if weve got a renderer ourselves assign it

            if ( objs[i].GetComponent<MeshRenderer>() != null ) {
                objs[i].GetComponent<MeshRenderer>().material = mainModelMaterial;
            }


        }

    }


    // every text in this scene ( on or off ) in a font the text material draws : the one it's made from , or the shared
    // texts' ( the TextManager's : they already take it ) . That material ( other fonts' texts left : it'd garble them )
    void SetSceneTextMaterial()
    {
        if ( textMaterial == null ) return;

        var atlases = new HashSet<Texture> { textMaterial.mainTexture };
        var tm = God.instance != null ? God.text : null;
        if ( tm != null ) {
            foreach (var shared in new TMPro.TMP_Text[] { tm.textInfo , tm.textLarge , tm.textSmall }) {
                if ( shared != null && shared.font != null ) atlases.Add( shared.font.atlasTexture );
            }
        }

        foreach (var t in FindObjectsOfType<TMPro.TMP_Text>( true )) {
            if ( t.gameObject.scene != gameObject.scene || t.font == null || !atlases.Contains( t.font.atlasTexture ) ) continue;
            if ( t.fontSharedMaterial != textMaterial ) t.fontSharedMaterial = textMaterial;
        }
    }

    // what Text Font draws with : Text Material if it's made from that font ( it'd garble otherwise ) , else its default
    public Material TextFontMaterial
    {
        get {
            if ( textFont == null ) return null;
            if ( textMaterial != null && textMaterial.mainTexture == textFont.atlasTexture ) return textMaterial;
            return textFont.material;
        }
    }

    // one text onto this island's font ( new slide texts )
    public void SetText( TMPro.TMP_Text t )
    {
        if ( textFont == null ) {
            if ( textMaterial != null ) t.fontSharedMaterial = textMaterial;
            return;
        }
        if ( t.font != textFont ) t.font = textFont;
        if ( t.fontSharedMaterial != TextFontMaterial ) t.fontSharedMaterial = TextFontMaterial;
    }

    // every text in this scene ( on or off ) in Text Font's typeface ( any copy of it : same family name ) , or in the
    // shared texts' own fonts : onto Text Font . Other typefaces left
    void SetSceneTextFont()
    {
        var family = textFont.faceInfo.familyName;
        var fonts = new HashSet<TMPro.TMP_FontAsset> { textFont };
        var tm = God.instance != null ? God.text : null;
        if ( tm != null && tm.OwnInfoFont != null ) fonts.Add( tm.OwnInfoFont );

        foreach (var t in FindObjectsOfType<TMPro.TMP_Text>( true )) {
            if ( t.gameObject.scene != gameObject.scene || t.font == null ) continue;
            if ( !fonts.Contains( t.font ) && t.font.faceInfo.familyName != family ) continue;
            SetText( t );
        }
    }

#if UNITY_EDITOR
    // copies the shared text's font ( or Text Font ) in next to this scene as "<scene> Font" , with Text Material's look
    // ( if any ) baked into its default material , and makes it this island's Text Font
    [Button( "Make Island Font" )]
    public void MakeIslandFont()
    {
        var source = textFont != null ? textFont : ( God.instance != null && God.text != null ? God.text.OwnInfoFont : null );
        if ( source == null ) { Debug.LogWarning( "Make Island Font : no font to copy ( open BaseScene , or set a Text Font )" ); return; }

        var scenePath = gameObject.scene.path;
        if ( string.IsNullOrEmpty( scenePath ) ) { Debug.LogWarning( "Make Island Font : save the scene first" ); return; }
        var path = UnityEditor.AssetDatabase.GenerateUniqueAssetPath(
            System.IO.Path.GetDirectoryName( scenePath ).Replace( '\\' , '/' ) + "/" + gameObject.scene.name + " Font.asset" );
        if ( !UnityEditor.AssetDatabase.CopyAsset( UnityEditor.AssetDatabase.GetAssetPath( source ) , path ) ) {
            Debug.LogWarning( "Make Island Font : couldn't copy " + source.name ); return;
        }

        var font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>( path );
        var mat = font.material;
        mat.name = font.name + " Material";
        if ( font.atlasTexture != null ) font.atlasTexture.name = font.name + " Atlas";

        // the old Text Material's shader and settings , but the font's own atlas sizes kept
        if ( textMaterial != null ) {
            string[] own = { "_TextureWidth" , "_TextureHeight" , "_GradientScale" , "_WeightNormal" , "_WeightBold" };
            var keep = new float[own.Length];
            for ( int i = 0; i < own.Length; i++ ) keep[i] = mat.HasProperty( own[i] ) ? mat.GetFloat( own[i] ) : 0;
            var atlas = mat.mainTexture;
            mat.shader = textMaterial.shader;
            mat.CopyPropertiesFromMaterial( textMaterial );
            mat.shaderKeywords = textMaterial.shaderKeywords;
            mat.mainTexture = atlas;
            for ( int i = 0; i < own.Length; i++ ) if ( mat.HasProperty( own[i] ) ) mat.SetFloat( own[i] , keep[i] );
        }
        UnityEditor.EditorUtility.SetDirty( mat );
        UnityEditor.EditorUtility.SetDirty( font );
        UnityEditor.AssetDatabase.SaveAssets();

        UnityEditor.Undo.RecordObject( this , "Make Island Font" );
        textFont = font;
        textMaterial = null;
        UnityEditor.EditorUtility.SetDirty( this );
        Set();
        Debug.Log( "Make Island Font : " + path , font );
    }
#endif

    public void Set()
    {

#if UNITY_EDITOR
        if ( UnityEditor.BuildPipeline.isBuildingPlayer ) {
            return;
        }
#endif

        God.skyboxUpdater.UpdateSkybox( skyboxMaterial );

        if ( God.wren != null ) {
            // God.wren.bird.SetMaterial(birdMaterial);
            God.wren.bird.featherMaterial = birdMaterial;
            God.wren.shards.shardTrail.debugMaterial = shardTrail;
            God.wren.physics.forceDebugMaterial = forcesMaterial;
            if ( God.wren.bird.skeleton != null ) God.wren.bird.skeleton.SetMaterial( bonesMaterial );
        }

        if ( textFont != null ) {
            if ( God.text != null ) God.text.SetFont( textFont , TextFontMaterial );
            SetSceneTextFont();
        } else {
            if ( God.text != null ) God.text.SetMaterial( textMaterial );
            SetSceneTextMaterial();
        }

        God.postController.SetPostParameters( postParameters );

        // Sun/moon settings are now applied via PostParameters in PostController.SetPostParameters()

    }
}