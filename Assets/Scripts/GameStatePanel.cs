using System.Text;
using TMPro;
using UnityEngine;
using WrenUtils;

/*

    The whole state of the game on one canvas : crystals per island, abilities (on / learned),
    crystals in the body, crystals collected by type, and the save's progress flags.

    Lives on its own Canvas object (made by Bird Island > State > Create Game State Panel, under the
    Menu). Switch the object on / off to show / hide it. With Only While Menu Open it also
    hides itself whenever the menu is closed.

*/
public class GameStatePanel : MonoBehaviour
{
    public TextMeshProUGUI text;

    [Tooltip( "Hide whenever the menu is closed (switching the object off always hides it)" )]
    public bool onlyWhileMenuOpen = true;

    [Tooltip( "Seconds between refreshes (unscaled, the menu pauses time)" )]
    public float refreshTime = .25f;

    Canvas canvas;
    float  nextRefresh;

    readonly StringBuilder sb = new StringBuilder();


    void OnEnable()
    {
        canvas = GetComponent<Canvas>();
        nextRefresh = 0;

        // Inside another canvas (the Menu's) this canvas is nested : it doesn't fill the screen
        // on its own, it keeps whatever box it has (100 x 100 when made), squashing the text.
        // So fill the parent, and still draw on top of the menu.
        if ( canvas != null && !canvas.isRootCanvas ) {
            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;

            canvas.overrideSorting = true;
        }
    }


    void Update()
    {
        if ( canvas != null && onlyWhileMenuOpen ) {
            canvas.enabled = God.menu != null && God.menu.menuOn;
        }

        if ( text == null || Time.unscaledTime < nextRefresh || ( canvas != null && !canvas.enabled ) ) {
            return;
        }

        nextRefresh = Time.unscaledTime + refreshTime;
        text.text = Build();
    }


    string Build()
    {
        var state = God.state;

        if ( state == null ) {
            return "no game state";
        }

        sb.Clear();

        // ---- islands
        Header( "ISLANDS" , "<pos=55%>crystals<pos=80%>done" );
        int total = 0, needed = 0;

        for ( int i = 0; i < state.numIslands; i++ ) {
            string islandName = state.islandNames != null && i < state.islandNames.Length ? state.islandNames[i] : "Island " + i;
            int    have = At( state.crystalsCollectedPerIsland , i );
            int    need = At( state.crystalsNeededForIslandCompletion , i );
            bool   done = state.islandsCompleted != null && i < state.islandsCompleted.Length && state.islandsCompleted[i];

            total += have;
            needed += need;

            sb.Append( "  " ).Append( islandName )
              .Append( "<pos=55%>" ).Append( have ).Append( " / " ).Append( need )
              .Append( "<pos=80%>" ).Append( Tick( done ) ).Append( '\n' );
        }

        sb.Append( "  <b>Total</b><pos=55%><b>" ).Append( total ).Append( " / " ).Append( needed ).Append( "</b>\n\n" );


        // ---- abilities
        var canDo = state.wrenCanDo;
        Header( "ABILITIES" , "<pos=55%>on<pos=80%>learned" );

        foreach (WrenCanDo.Ability a in System.Enum.GetValues( typeof( WrenCanDo.Ability ) )) {
            sb.Append( "  " ).Append( Nice( a.ToString() ) )
              .Append( "<pos=55%>" ).Append( Tick( canDo.Can( a ) ) )
              .Append( "<pos=80%>" ).Append( Tick( canDo.HasLearned( a ) ) ).Append( '\n' );
        }

        sb.Append( "  Flight<pos=80%>" ).Append( Tick( canDo.hasLearnedFlight ) ).Append( '\n' );
        sb.Append( "  Walk<pos=80%>" ).Append( Tick( canDo.hasLearnedWalk ) ).Append( "\n\n" );


        // ---- body
        Header( "CRYSTALS" , "" );

        if ( God.wren != null && God.wren.shards != null ) {
            var shards = God.wren.shards;
            float body = shards.numShardsInBody > 0 ? Mathf.Clamp01( (float)shards.numShards / shards.numShardsInBody ) : 0;

            sb.Append( "  Have<pos=55%>" ).Append( shards.numShards ).Append( '\n' );
            sb.Append( "  In body<pos=55%>" ).Append( Mathf.Min( shards.numShards , shards.numShardsInBody ) )
              .Append( " / " ).Append( shards.numShardsInBody )
              .Append( "<pos=80%>" ).Append( Mathf.RoundToInt( body * 100 ) ).Append( "%\n" );
            sb.Append( "  Extra (trail)<pos=55%>" ).Append( shards.numExtraShards ).Append( "\n\n" );

            Header( "COLLECTED BY TYPE" , "" );

            if ( shards.collectedByType.Count == 0 ) {
                sb.Append( "  none yet\n" );
            }

            foreach (var t in shards.collectedByType) {
                sb.Append( "  " ).Append( t.Key < 0 ? "untyped" : "type " + t.Key.ToString( "0.00" ) )
                  .Append( "<pos=55%>" ).Append( t.Value ).Append( '\n' );
            }

            sb.Append( '\n' );
        } else {
            sb.Append( "  no bird\n\n" );
        }


        // ---- save
        Header( "SAVE" , "" );
        sb.Append( "  Scene / biome / quest<pos=55%>" ).Append( state.currentSceneID ).Append( " / " )
          .Append( state.currentBiomeID ).Append( " / " ).Append( state.currentQuestID ).Append( '\n' );
        sb.Append( "  Game started<pos=55%>" ).Append( Tick( state.gameStarted ) ).Append( '\n' );
        sb.Append( "  Tutorial finished<pos=55%>" ).Append( Tick( state.tutorialFinished ) ).Append( '\n' );
        sb.Append( "  Tutorial island finished<pos=55%>" ).Append( Tick( state.tutorialIslandFinished ) ).Append( '\n' );
        sb.Append( "  Island discovered<pos=55%>" ).Append( Tick( state.islandDiscovered ) ).Append( '\n' );
        sb.Append( "  Game finished<pos=55%>" ).Append( Tick( state.gameFinished ) ).Append( '\n' );
        sb.Append( "  Time played<pos=55%>" ).Append( Mathf.FloorToInt( state.totalTimeInGame / 60 ) ).Append( " min" );

        return sb.ToString();
    }


    void Header( string title , string columns )
    {
        sb.Append( "<b>" ).Append( title ).Append( "</b><size=70%>" ).Append( columns ).Append( "</size>\n" );
    }

    static int At( int[] a , int i ) => a != null && i < a.Length ? a[i] : 0;

    static string Tick( bool b ) => b ? "<color=#7CFF8A>yes</color>" : "<color=#FF7C7C>no</color>";

    static string Nice( string s ) => System.Text.RegularExpressions.Regex.Replace( s , "(\\B[A-Z])" , " $1" );
}
