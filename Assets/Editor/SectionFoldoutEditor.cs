using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EasyButtons.Editor;
using UnityEditor;
using UnityEngine;

/*
    Draws a component's fields in foldouts, one per [Section( "..." )] ( so you only see the parts you're working on ),
    each remembering if it's open. Fields before the first section are always shown. Its EasyButtons buttons underneath.

    A section with a toggle ( [Section( "Bloom" , nameof( bloom ) )] ) gets its bool as a checkbox right in the header :
    BLOOM [x]. The checkbox switches it , the name opens it.

    Reorderable editors ( OrderProperty , PostParameters ) : drag a section by its handle ( = ) to move it. The order
    is saved into the asset , in that string list. Sections can be put in groups ( GroupOf ) : they're drawn
    group by group under the group's label , only move within their group , and a locked group doesn't move at all.
*/
public abstract class SectionFoldoutEditor : Editor
{
    ButtonsDrawer buttons;

    // a string list field to keep the sections' order in. null = not reorderable
    protected virtual string OrderProperty => null;

    protected virtual int    GroupOf( string section ) => 0;
    protected virtual string GroupLabel( int group )   => null;
    protected virtual bool   GroupLocked( int group )  => false;
    protected virtual int    GroupCount                => 1;

    // can a section from one group be dragged into another
    protected virtual bool CanDrop( int fromGroup , int toGroup ) => fromGroup == toGroup;

    // the sections , top to bottom , into the order list
    protected virtual void WriteOrder( SerializedProperty order , List<( string name , int group )> sections )
    {
        order.arraySize = sections.Count;
        for ( int k = 0; k < sections.Count; k++ ) order.GetArrayElementAtIndex( k ).stringValue = sections[k].name;
    }

    class Block
    {
        public string                   name;
        public int                      group;
        public SerializedProperty       toggle;
        public List<SerializedProperty> props = new();
    }

    static GUIStyle headerStyle;
    static GUIStyle handleStyle;

    const float HandleWidth = 16;
    const float HandleGap   = 12; // between the handle and the foldout's arrow

    int dragging = -1;

    protected virtual void OnEnable()
    {
        buttons = new ButtonsDrawer( target );
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        headerStyle ??= new GUIStyle( EditorStyles.foldout ) { fontStyle = FontStyle.Bold };
        handleStyle ??= new GUIStyle( EditorStyles.label ) { alignment = TextAnchor.MiddleCenter };

        var type = target.GetType();
        var it = serializedObject.GetIterator();
        it.NextVisible( true );

        // its script ( greyed out, like Unity's own )
        using ( new EditorGUI.DisabledScope( true ) ) EditorGUILayout.PropertyField( it );

        // gather the sections first , so they can be drawn in any order
        var loose = new List<SerializedProperty>();
        var blocks = new List<Block>();
        var toggles = new HashSet<string>();
        Block current = null;

        while ( it.NextVisible( false ) ) {
            var section = FieldOf( type , it.name )?.GetCustomAttribute<SectionAttribute>();

            if ( section != null ) {
                current = new Block { name = section.name , group = GroupOf( section.name ) };
                if ( section.toggle != null ) {
                    current.toggle = serializedObject.FindProperty( section.toggle );
                    toggles.Add( section.toggle );
                }

                blocks.Add( current );
            }

            ( current == null ? loose : current.props ).Add( it.Copy() );
        }

        foreach (var p in loose)
            if ( !toggles.Contains( p.name ) ) EditorGUILayout.PropertyField( p , true );

        var order = OrderProperty != null ? serializedObject.FindProperty( OrderProperty ) : null;
        bool reorderable = order != null && order.isArray;
        if ( reorderable ) blocks = Ordered( blocks , order );

        var slots = new List<Slot>();
        int i = 0;

        for ( int group = 0; group < GroupCount; group++ ) {
            string groupLabel = GroupLabel( group );
            bool any = i < blocks.Count && blocks[i].group == group;
            if ( !any && groupLabel == null ) continue;

            if ( groupLabel != null ) {
                EditorGUILayout.Space( 6 );
                EditorGUILayout.LabelField( groupLabel , EditorStyles.miniBoldLabel );
            }

            for ( ; i < blocks.Count && blocks[i].group == group; i++ ) {
                Rect r = DrawBlock( blocks[i] , i , reorderable , toggles , type );
                slots.Add( new Slot { y = r.y - 2 , group = group , ahead = blocks[i] } );
            }

            // the end of the group ( under its last one , open or not , or under its label when it's empty )
            slots.Add( new Slot { y = GUILayoutUtility.GetLastRect().yMax + 1 , group = group } );
        }

        if ( reorderable && dragging >= 0 && dragging < blocks.Count ) Drag( blocks , slots , order );

        serializedObject.ApplyModifiedProperties();

        buttons?.DrawButtons( targets );
    }

    // a place a dragged section can go : in front of ahead , or the end of the group
    struct Slot
    {
        public float y;
        public int   group;
        public Block ahead;
    }

    Rect DrawBlock( Block block , int i , bool reorderable , HashSet<string> toggles , System.Type type )
    {
        EditorGUILayout.Space( 2 );
        Rect r = EditorGUILayout.GetControlRect( false , 20 );

        if ( Event.current.type == EventType.Repaint ) {
            EditorGUI.DrawRect( r , i == dragging ? new Color( .3f , .5f , 1 , .25f ) : EditorGUIUtility.isProSkin ? new Color( 1 , 1 , 1 , .05f ) : new Color( 0 , 0 , 0 , .07f ) );
        }

        float x = r.x;

        if ( reorderable ) {
            if ( !GroupLocked( block.group ) ) {
                var handle = new Rect( x , r.y , HandleWidth , r.height );
                GUI.Label( handle , "=" , handleStyle );
                EditorGUIUtility.AddCursorRect( handle , MouseCursor.Pan );

                if ( Event.current.type == EventType.MouseDown && Event.current.button == 0 && handle.Contains( Event.current.mousePosition ) ) {
                    dragging = i;
                    Event.current.Use();
                }
            }

            x += HandleWidth + HandleGap; // ( locked ones too , so the names line up )
        }

        string label = block.toggle != null ? block.name.ToUpperInvariant() : block.name;
        float labelWidth = block.toggle != null ? headerStyle.CalcSize( new GUIContent( label ) ).x : r.xMax - x;

        string openKey = "SectionFoldout." + type.Name + "." + block.name;
        bool was = EditorPrefs.GetBool( openKey , false );
        bool open = EditorGUI.Foldout( new Rect( x , r.y , labelWidth , r.height ) , was , label , true , headerStyle );
        if ( open != was ) EditorPrefs.SetBool( openKey , open );

        if ( block.toggle != null ) {
            EditorGUI.PropertyField( new Rect( x + labelWidth + 6 , r.y + 1 , 18 , r.height - 2 ) , block.toggle , GUIContent.none );
        }

        if ( open ) {
            foreach (var p in block.props)
                if ( !toggles.Contains( p.name ) ) EditorGUILayout.PropertyField( p , true );
        }

        return r;
    }

    void Drag( List<Block> blocks , List<Slot> slots , SerializedProperty order )
    {
        var e = Event.current;
        int from = blocks[dragging].group;

        // the nearest place it's allowed to go
        Slot best = default;
        float bestDistance = float.MaxValue;
        foreach (var slot in slots) {
            if ( !CanDrop( from , slot.group ) ) continue;
            float d = Mathf.Abs( slot.y - e.mousePosition.y );
            if ( d < bestDistance ) {
                bestDistance = d;
                best = slot;
            }
        }

        if ( bestDistance == float.MaxValue ) return;

        if ( e.type == EventType.MouseDrag ) {
            Repaint();
            e.Use();
        }
        else if ( e.type == EventType.Repaint ) {
            var width = EditorGUIUtility.currentViewWidth;
            EditorGUI.DrawRect( new Rect( 0 , best.y , width , 2 ) , new Color( .3f , .6f , 1 ) );
        }
        else if ( e.type == EventType.MouseUp ) {
            var moved = blocks[dragging];
            blocks.RemoveAt( dragging );
            moved.group = best.group;

            int at;
            if ( best.ahead != null && best.ahead != moved ) at = blocks.IndexOf( best.ahead );
            else if ( best.ahead == moved ) at = dragging;
            else {
                // the end of its group : after its last , or where the group would start
                int last = blocks.FindLastIndex( b => b.group == best.group );
                at = last >= 0 ? last + 1 : blocks.FindIndex( b => b.group > best.group ) is int next && next >= 0 ? next : blocks.Count;
            }

            blocks.Insert( at , moved );
            WriteOrder( order , blocks.Select( b => ( b.name , b.group ) ).ToList() );

            dragging = -1;
            e.Use();
            Repaint();
        }
    }

    // group by group , and within a group the saved order first , then any section it doesn't know yet where it's declared
    List<Block> Ordered( List<Block> blocks , SerializedProperty order )
    {
        var saved = new List<string>();
        for ( int k = 0; k < order.arraySize; k++ ) saved.Add( order.GetArrayElementAtIndex( k ).stringValue );

        return blocks
               .Select( ( b , declared ) => ( b , declared ) )
               .OrderBy( x => x.b.group )
               .ThenBy( x => saved.IndexOf( x.b.name ) is int s && s >= 0 ? s : int.MaxValue )
               .ThenBy( x => x.declared )
               .Select( x => x.b )
               .ToList();
    }

    // the field, wherever it's declared up the class tree
    static FieldInfo FieldOf( System.Type type , string name )
    {
        for ( var t = type; t != null; t = t.BaseType ) {
            var f = t.GetField( name , BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly );
            if ( f != null ) return f;
        }

        return null;
    }
}

[CustomEditor( typeof(CrystalDrop) ), CanEditMultipleObjects]
public class CrystalDropEditor : SectionFoldoutEditor { }

[CustomEditor( typeof(CrystalDropPreset) ), CanEditMultipleObjects]
public class CrystalDropPresetEditor : SectionFoldoutEditor { }

[CustomEditor( typeof(CrystalDropGeneratorPreset) ), CanEditMultipleObjects]
public class CrystalDropGeneratorPresetEditor : SectionFoldoutEditor { }

[CustomEditor( typeof(CrystalDropLook) ), CanEditMultipleObjects]
public class CrystalDropLookEditor : SectionFoldoutEditor { }

// grouped by the post stack's stages , in the order they render. The order is the render order
// ( PostParameters.ApplyEffectOrder ) : the custom effects can go before the transparents , or before or after the
// stack , the stack's own effects always go in Unity's order
[CustomEditor( typeof(PostParameters) ), CanEditMultipleObjects]
public class PostParametersEditor : SectionFoldoutEditor
{
    protected override string OrderProperty => nameof( PostParameters.sectionOrder );

    protected override int GroupCount => 5;

    protected override int GroupOf( string section ) => (int)( (PostParameters)target ).StageIn( section );

    protected override string GroupLabel( int group ) => (PostParameters.Stage)group switch {
        PostParameters.Stage.BeforeTransparent => "BEFORE TRANSPARENTS  ( drag to reorder , or down past them )" ,
        PostParameters.Stage.BeforeStack => "BEFORE THE STACK  ( drag to reorder , up past the transparents or down past the stack )" ,
        PostParameters.Stage.BuiltIn     => "THE STACK  ( Unity's fixed order )" ,
        PostParameters.Stage.AfterStack  => "AFTER THE STACK  ( drag to reorder , or up past the stack )" ,
        _                                => "OTHER" ,
    };

    protected override bool GroupLocked( int group ) => (PostParameters.Stage)group is PostParameters.Stage.BuiltIn or PostParameters.Stage.NotAnEffect;

    static bool Custom( int group ) => PostParameters.IsCustom( (PostParameters.Stage)group );

    protected override bool CanDrop( int fromGroup , int toGroup ) => Custom( fromGroup ) && Custom( toGroup );

    // before the transparents , their marker , before the stack , its marker , then the rest
    protected override void WriteOrder( SerializedProperty order , List<( string name , int group )> sections )
    {
        var names = sections.Where( x => x.group == (int)PostParameters.Stage.BeforeTransparent ).Select( x => x.name )
                            .Append( PostParameters.TransparentMarker )
                            .Concat( sections.Where( x => x.group == (int)PostParameters.Stage.BeforeStack ).Select( x => x.name ) )
                            .Append( PostParameters.StackMarker )
                            .Concat( sections.Where( x => x.group > (int)PostParameters.Stage.BeforeStack ).Select( x => x.name ) )
                            .ToList();

        order.arraySize = names.Count;
        for ( int k = 0; k < names.Count; k++ ) order.GetArrayElementAtIndex( k ).stringValue = names[k];
    }
}
