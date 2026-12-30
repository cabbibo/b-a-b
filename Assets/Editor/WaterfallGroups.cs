using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    One object with lots of waterfalls on it ( GameObject > Waterfalls ( Many ) )

    The main one has all of the points and settings. Each group of points gets made as a whole waterfall of its own , in an
    object under it at the group's center : its own mesh , trigger collider , LODs and mist. The points that aren't in a group
    share one more of those , without a collider ( it'd be one big one around all of them ).

    Nothing's edited on those , they get everything from the main one each time , and only the ones that something
    changed on get made again.

*/
public static class WaterfallGroups
{
    // per point , or made for each one , or what makes it the main one. Everything else gets copied
    static readonly HashSet<string> notCopied = new HashSet<string> {
        "waterfallTopPoints" , "topAngles" , "topPushes" , "startWidths" , "endWidths" , "bounceLifts" , "topGroups" ,
        "joins" , "joinedWidths" , "maxTopPoint" , "countWidth" , "waterLevel" , "velocity" , "numberBounces" , "inWaterfall" , "recreating" ,
        "bouncePoints" , "bounceVels" , "bounceAcross" , "bounceSplash" , "finalTopPoints" , "finalTopVels" , "finalTopAcross" , "finalTopSplash" ,
        "finalBottomPoints" , "finalBottomVels" , "finalBottomAcross" , "finalBottomSplash" ,
        "bouncePointEmitter" , "waterfallTopEmitter" , "waterfallBottomEmitter" , "mistSettingsTaken" , "lodRenderers" ,
        "many" , "groups" , "ungrouped" , "manager"
    };

    // the waterfalls it's made of
    public static IEnumerable<Waterfall> Parts( Waterfall fall )
    {
        if ( !fall.many ) yield break;

        foreach (var g in fall.groups) {
            if ( g != null ) yield return g;
        }

        if ( fall.ungrouped != null ) yield return fall.ungrouped;
    }


    public static void Group( Waterfall fall , List<int> points )
    {
        SetGroup( fall , points , fall.groups.Count + 1 , "Group Waterfall Points" );
    }

    public static void Ungroup( Waterfall fall , List<int> points )
    {
        SetGroup( fall , points , 0 , "Ungroup Waterfall Points" );
    }

    static void SetGroup( Waterfall fall , List<int> points , int group , string undoName )
    {
        Undo.RecordObject( fall , undoName );
        fall.MatchTopSettings();

        foreach (int i in points) {
            fall.topGroups[i] = group;
        }

        Regenerate( fall , undoName );
    }

    public static void EvenTops( Waterfall fall , List<int> groups )
    {
        const string undoName = "Even Group Tops";
        Undo.RecordObject( fall , undoName );

        foreach (int g in groups) {
            var points = PointsIn( fall , g );
            float highest = points.Max( i => fall.waterfallTopPoints[i].y );

            foreach (int i in points) {
                var p = fall.waterfallTopPoints[i];
                fall.waterfallTopPoints[i] = new Vector3( p.x , highest , p.z );
            }
        }

        Regenerate( fall , undoName );
    }

    static List<int> PointsIn( Waterfall fall , int group )
    {
        return Enumerable.Range( 0 , fall.waterfallTopPoints.Count ).Where( i => fall.TopGroup( i ) == group ).ToList();
    }


    public static void Regenerate( Waterfall fall , string undoName , bool everything = false )
    {
        // all of it , after what's already been changed : making and removing objects in between would end a normal record early
        Undo.FlushUndoRecordObjects();
        Undo.RegisterCompleteObjectUndo( fall , undoName );
        fall.MatchTopSettings();
        DropEmpty( fall , undoName );

        bool baked = WaterfallLODBaker.IsBaked( fall );
        int count = fall.waterfallTopPoints.Count;
        fall.joins = Enumerable.Repeat( -1 , count ).ToList();
        fall.joinedWidths = Enumerable.Repeat( 0f , count ).ToList();

        for ( int g = 0; g <= fall.groups.Count; g++ ) {
            var points = PointsIn( fall , g );

            if ( points.Count == 0 ) {
                // ( only the ungrouped ones can be , the rest are gone already )
                if ( fall.ungrouped != null ) {
                    Undo.DestroyObjectImmediate( fall.ungrouped.gameObject );
                    fall.ungrouped = null;
                }
                continue;
            }

            var part = g > 0 ? fall.groups[g - 1] : fall.ungrouped;
            bool made = part == null;

            if ( made ) {
                part = Make( fall , g , undoName );
                if ( g > 0 ) fall.groups[g - 1] = part;
                else fall.ungrouped = part;
            }

            if ( Push( fall , part , points , undoName ) || made || everything ) {
                // ( before the mesh , so new ones get its points )
                if ( !part.bouncePointEmitter || !part.waterfallTopEmitter || !part.waterfallBottomEmitter ) {
                    WaterfallEditor.AddMist( part );
                }

                WaterfallEditor.Regenerate( part , undoName );

                if ( baked && !WaterfallLODBaker.IsBaked( part ) ) {
                    WaterfallLODBaker.Bake( part );
                }
            }

            // which ones joined , back by the main one's points
            for ( int n = 0; n < points.Count && n < part.joins.Count; n++ ) {
                fall.joins[points[n]] = part.joins[n] < 0 ? -1 : points[part.joins[n]];
                fall.joinedWidths[points[n]] = part.joinedWidths[n];
            }
        }

        EditorUtility.SetDirty( fall );
    }

    // Groups that don't have any points left go away , and the ones after them move down
    static void DropEmpty( Waterfall fall , string undoName )
    {
        // ( a group that was just made doesn't have its object yet )
        int highest = fall.topGroups.Count > 0 ? Mathf.RoundToInt( fall.topGroups.Max() ) : 0;
        while ( fall.groups.Count < highest ) fall.groups.Add( null );

        for ( int g = fall.groups.Count; g >= 1; g-- ) {
            if ( PointsIn( fall , g ).Count > 0 ) continue;

            if ( fall.groups[g - 1] != null ) {
                Undo.DestroyObjectImmediate( fall.groups[g - 1].gameObject );
            }

            fall.groups.RemoveAt( g - 1 );

            for ( int i = 0; i < fall.topGroups.Count; i++ ) {
                if ( fall.TopGroup( i ) > g ) fall.topGroups[i]--;
            }
        }
    }

    static Waterfall Make( Waterfall fall , int group , string undoName )
    {
        var part = WaterfallEditor.CreateObject( group > 0 ? "waterfall group" : "ungrouped" );
        part.gameObject.layer = fall.gameObject.layer;
        part.transform.SetParent( fall.transform , false );
        part.manager = fall;
        part.GetComponent<MeshCollider>().enabled = group > 0;
        Undo.RegisterCreatedObjectUndo( part.gameObject , undoName );
        return part;
    }

    // Puts the points and settings onto a group. True if that changed anything
    static bool Push( Waterfall fall , Waterfall part , List<int> points , string undoName )
    {
        string before = EditorJsonUtility.ToJson( part );
        Undo.RecordObject( part , undoName );

        var from = new SerializedObject( fall );
        var to = new SerializedObject( part );
        var p = from.GetIterator();

        for ( bool more = p.Next( true ); more; more = p.Next( false ) ) {
            if ( !p.name.StartsWith( "m_" ) && !notCopied.Contains( p.name ) ) {
                to.CopyFromSerializedProperty( p );
            }
        }

        // its mist settings are the main one's , not what a new emitter starts with
        to.FindProperty( "mistSettingsTaken" ).boolValue = true;
        to.ApplyModifiedPropertiesWithoutUndo();

        part.manager = fall;
        part.waterfallTopPoints = points.Select( i => fall.waterfallTopPoints[i] ).ToList();
        part.topAngles = points.Select( i => fall.topAngles[i] ).ToList();
        part.topPushes = points.Select( i => fall.topPushes[i] ).ToList();
        part.startWidths = points.Select( i => fall.startWidths[i] ).ToList();
        part.endWidths = points.Select( i => fall.endWidths[i] ).ToList();
        part.bounceLifts = points.Select( i => fall.bounceLifts[i] ).ToList();
        part.topGroups = new List<float>( new float[points.Count] );
        part.ApplyMistSettings();
        EditorUtility.SetDirty( part );

        // the middle of its points
        var center = part.waterfallTopPoints.Aggregate( Vector3.zero , ( sum , q ) => sum + q ) / points.Count;
        bool movedIt = ( part.transform.position - center ).sqrMagnitude > .0001f || part.transform.rotation != fall.transform.rotation;

        if ( movedIt ) {
            Undo.RecordObject( part.transform , undoName );
            part.transform.SetPositionAndRotation( center , fall.transform.rotation );
        }

        return movedIt || EditorJsonUtility.ToJson( part ) != before;
    }
}
