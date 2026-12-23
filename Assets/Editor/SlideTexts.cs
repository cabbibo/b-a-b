using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/*

    Slide texts : each slide its own TextMeshPro ( its Text Target ), made from one prefab ( Prefabs/Slide Text : font ,
    material , colour , size , width all from there ). The words stay in the slide's Text : put on it while it's up.

    Populate Slide Texts ( the Activity ) : one for every slide of it that hasn't got one . Add Slide Text ( a Slide ) : just
    that one . Pressed again : the ones made here are made again , the current way . Each goes on the Text Target it had , or out at the slide's Wiggle Look Distance ( what it looks at ) , a little
    up , sized to read the same as the shared text did up close . Centred both ways . Saved off , turned on while the slide's up ( and while it's selected , SlideEditor's preview ). Undoable

    The prefab's made the first time from the shared info text ( the TextManager's ), so they start out looking the same

*/
public static class SlideTexts
{
    const string PrefabPath = "Assets/Prefabs/Slide Text.prefab";

    // how far up from the middle of the view it goes , for each meter out ( .15 : a bit above centre )
    const float upFraction = .15f;

    public static int Populate( Activity activity )
    {
        var slides = new List<Slide>();

        foreach (var list in new[] { activity.discoverSlides , activity.firstStartSlides , activity.reenterInfoAreaSlides ,
                     activity.completeSlides , activity.failureSlides , activity.restartSlides , activity.completedCantRedoSlides ,
                     activity.completedCanRedoSlides }) {
            if ( list == null ) continue;
            foreach (var s in list) {
                if ( s != null && !slides.Contains( s ) ) slides.Add( s );
            }
        }

        Undo.SetCurrentGroupName( "Populate Slide Texts" );
        int group = Undo.GetCurrentGroup();

        int made = 0;
        foreach (var s in slides) {
            if ( Add( s ) ) made++;
        }

        Undo.CollapseUndoOperations( group );
        return made;
    }

    // ( one made here before : a copy of the prefab )
    public static bool Made( Slide slide )
    {
        var own = slide != null ? slide.OwnText : null;
        return own != null && PrefabUtility.GetCorrespondingObjectFromSource( own.gameObject ) == AssetDatabase.LoadAssetAtPath<GameObject>( PrefabPath );
    }

    // made again : one made here before goes ( its Text Target back to what it was put on , if it was ) and a new one's
    // made the current way . False : there's no prefab to make it from , or it's got a text of its own not made here
    public static bool Add( Slide slide )
    {
        if ( slide == null ) return false;

        var prefab = Prefab();
        if ( prefab == null ) return false;

        if ( Made( slide ) ) {
            var old = slide.textTarget;
            Undo.RecordObject( slide , "Add Slide Text" );
            slide.textTarget = old.parent != slide.transform ? old.parent : null; // ( the spot it was put on , else none )
            Undo.DestroyObjectImmediate( old.gameObject );
        } else if ( slide.OwnText != null ) {
            return false;
        }

        var go = (GameObject)PrefabUtility.InstantiatePrefab( prefab , slide.gameObject.scene );
        Undo.RegisterCreatedObjectUndo( go , "Add Slide Text" );
        go.name = "Slide Text";

        var t = go.transform;

        if ( slide.textTarget != null ) {
            // where it was put ( like PlaceInfoText : its rotation , sized by its scale )
            t.SetParent( slide.textTarget , false );
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
        } else {
            // out where it looks ( Wiggle Look Distance ) , a little up , as big there as the shared text was 1.5 out
            var tm = Object.FindObjectOfType<TextManager>( true );
            float distance = slide.wiggleLookDistance > 0 ? slide.wiggleLookDistance : 20;
            float size = ( tm != null ? tm.slideTextScale : 1 ) * distance / 1.5f;

            var st = slide.transform;
            t.SetParent( st , false );
            t.SetPositionAndRotation( st.position + st.forward * distance + st.up * distance * upFraction , st.rotation );
            Vector3 parentScale = st.lossyScale;
            t.localScale = new Vector3( size / parentScale.x , size / parentScale.y , size / parentScale.z );
        }

        var text = go.GetComponent<TMPro.TMP_Text>();
        text.alignment = TMPro.TextAlignmentOptions.Center; // ( centre and middle )

        // the scene's font / text material ( its ScenePostSettings ) , like every other text there gets when that's set
        foreach (var post in Object.FindObjectsOfType<ScenePostSettings>( true )) {
            if ( post.gameObject.scene == slide.gameObject.scene ) post.SetText( text );
        }
        text.text = slide.DisplayText();
        go.SetActive( false );

        Undo.RecordObject( slide , "Add Slide Text" );
        slide.textTarget = t;
        EditorUtility.SetDirty( slide );
        return true;
    }

    // Prefabs/Slide Text , made from the shared info text the first time
    static GameObject Prefab()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>( PrefabPath );
        if ( prefab != null ) return prefab;

        var tm = Object.FindObjectOfType<TextManager>( true );
        if ( tm == null || tm.textInfo == null ) {
            Debug.LogWarning( "[Slide Texts] No Slide Text prefab , and no TextManager open to make one from ( open the BaseScene )" );
            return null;
        }

        var copy = Object.Instantiate( tm.textInfo.gameObject );
        copy.name = "Slide Text";
        copy.transform.SetPositionAndRotation( Vector3.zero , Quaternion.identity );
        copy.transform.localScale = Vector3.one;
        copy.GetComponent<TMPro.TMP_Text>().text = "";
        copy.SetActive( true );

        prefab = PrefabUtility.SaveAsPrefabAsset( copy , PrefabPath );
        Object.DestroyImmediate( copy );
        Debug.Log( "[Slide Texts] Made " + PrefabPath + " from the shared info text : change it to restyle every slide's text" , prefab );
        return prefab;
    }
}
