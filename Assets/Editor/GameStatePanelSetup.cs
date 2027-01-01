using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/*

    Bird Island > State > Create Game State Panel

    Builds the GameStatePanel canvas under the Menu (open BaseScene first) : a dark panel down
    the right side of the screen with one text block. Undo-able; save the scene afterwards.
    Restyle / move it like any UI.

*/
public static class GameStatePanelSetup
{
    [MenuItem( "Bird Island/State/Create Game State Panel" )]
    static void Create()
    {
        var menu = Object.FindObjectOfType<MenuController>( true );

        if ( menu == null ) {
            EditorUtility.DisplayDialog( "Game State Panel" , "No Menu (MenuController) in the open scenes. Open BaseScene first." , "OK" );
            return;
        }

        var existing = menu.GetComponentInChildren<GameStatePanel>( true );

        if ( existing != null ) {
            Selection.activeGameObject = existing.gameObject;
            Debug.Log( "[GameStatePanel] The Menu already has one, selected it." , existing );
            return;
        }

        // canvas, just above the menu's own
        var root = new GameObject( "Game State Panel" , typeof( Canvas ) , typeof( CanvasScaler ) , typeof( GraphicRaycaster ) );
        Undo.RegisterCreatedObjectUndo( root , "Create Game State Panel" );
        root.transform.SetParent( menu.transform , false );
        root.layer = LayerMask.NameToLayer( "UI" );

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ( menu.canvas != null ? menu.canvas.sortingOrder : 0 ) + 1;

        // the Menu is inside a canvas, so this one is nested : fill the parent instead of
        // keeping the default 100 x 100 box (which squashed the text to one letter wide)
        var rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        canvas.overrideSorting = true;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2( 1920 , 1080 );
        scaler.matchWidthOrHeight = .5f;

        // background : right side, full height with a margin
        var back = new GameObject( "Background" , typeof( RectTransform ) , typeof( Image ) );
        back.transform.SetParent( root.transform , false );
        back.layer = root.layer;

        var backRect = back.GetComponent<RectTransform>();
        backRect.anchorMin = new Vector2( .62f , .04f );
        backRect.anchorMax = new Vector2( .98f , .96f );
        backRect.offsetMin = backRect.offsetMax = Vector2.zero;

        var backImage = back.GetComponent<Image>();
        backImage.color = new Color( 0 , 0 , 0 , .7f );
        backImage.raycastTarget = false;

        // the text
        var textGO = new GameObject( "Text" , typeof( RectTransform ) , typeof( TextMeshProUGUI ) );
        textGO.transform.SetParent( back.transform , false );
        textGO.layer = root.layer;

        var textRect = textGO.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2( 24 , 20 );
        textRect.offsetMax = new Vector2( -24 , -20 );

        var text = textGO.GetComponent<TextMeshProUGUI>();
        text.fontSize = 20;
        text.enableAutoSizing = true;
        text.fontSizeMin = 10;
        text.fontSizeMax = 20;
        text.richText = true;
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.text = "GAME STATE (fills in while playing)";

        var panel = root.AddComponent<GameStatePanel>();
        panel.text = text;

        EditorSceneManager.MarkSceneDirty( root.scene );
        Selection.activeGameObject = root;
        Debug.Log( "[GameStatePanel] Created under the Menu. Save the scene." , root );
    }
}
