using UnityEngine;

/*

    Go into something , come out faster

    Going in fills it up : the longer and deeper you're in , the more you get when you leave .
    A quick skim is worth nearly nothing , and it takes a moment to come back after each pop ,
    so lots of tiny dips don't beat one good one .

    The sea uses it ( OceanSurf ) . Anything else you go in and out of can too :

        pop.Enter();                                  // once , going in
        pop.Inside( howDeep , Time.fixedDeltaTime );  // every step you're in
        pop.Leave( 1 , speed , topSpeed );            // once , coming out
        force = direction * pop.Push( Time.fixedDeltaTime );  // every step , in or out

    ( Push is in metres a second a second , the same as a force on the bird , because it weighs 1 .
      It comes out the same at any frame rate )

*/
[System.Serializable]
public class PopBoost
{

    [Tooltip( "Speed you gain from a full pop , metres a second" )]
    public float speed = 20;

    [Tooltip( "Seconds inside for a full one" )]
    public float fullTime = .7f;

    [Tooltip( "How deep for a full one , metres" )]
    public float fullDepth = 3;

    [Tooltip( "Seconds to be ready for another full one . A skim that barely counted barely tires you" )]
    public float rest = 3;

    [Tooltip( "The push is spread over this many seconds , so it's a whoosh and not a snap" )]
    public float over = .35f;


    [System.NonSerialized] public bool  inside;
    [System.NonSerialized] public float timeInside;
    [System.NonSerialized] public float deepest;
    [System.NonSerialized] public float sinceLeft = 1000;
    [System.NonSerialized] public float lastGain; // what the last pop was worth , metres a second


    float tired; // 1 = just had a full pop


    // 0 - 1 : what you'd get if you left now
    public float Charge => Fill * ( 1 - tired );

    float Fill => Mathf.Clamp01( timeInside / Mathf.Max( fullTime , .001f ) ) * Mathf.Clamp01( deepest / Mathf.Max( fullDepth , .001f ) );


    public void Enter()
    {
        inside     = true;
        timeInside = 0;
        deepest    = 0;
    }

    public void Inside( float depth , float dt )
    {
        timeInside += dt;
        deepest     = Mathf.Max( deepest , depth );
    }

    // more = 1.3 makes this one 30% better . topSpeed : it never takes you past this
    public float Leave( float more , float speedNow , float topSpeed )
    {
        if ( !inside ) return 0;

        lastGain  = Mathf.Clamp( Charge * more * speed , 0 , Mathf.Max( topSpeed - speedNow , 0 ) );
        tired     = Mathf.Clamp01( tired + Fill );
        inside    = false;
        sinceLeft = 0;
        return lastGain;
    }

    public float Push( float dt )
    {
        if ( !inside ) tired = Mathf.MoveTowards( tired , 0 , dt / Mathf.Max( rest , .001f ) );

        // only the part of this step that's inside the push , so it adds up to exactly lastGain
        float length = Mathf.Max( over , dt );
        float part   = Mathf.Clamp( length - sinceLeft , 0 , dt );
        sinceLeft   += dt;

        return part <= 0 ? 0 : lastGain / length * part / dt;
    }

    public void Clear()
    {
        inside    = false;
        lastGain  = 0;
        tired     = 0;
        sinceLeft = 1000;
    }

}
