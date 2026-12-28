using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

/*

    Lightning , on top of whatever the weather is : each kind in the book says how many strikes a minute it has , and any of
    them can have some .

        God.weatherManager.Strike();               somewhere round about
        God.weatherManager.Strike( position );     right there

    It grows down as a branch of crystal , lights the clouds , the land and the sea from where it hit , then cracks up and the
    pieces fall . It likes high places . Some never come out of the clouds , they only light them up .

    One flash for each , that comes up and dies away , never a flicker , and they're kept apart . Soft Flashes in the book makes
    them slow and dim . The thunder comes later the further away it was , and duller ( it's made here , there's no file ) .

*/
public class LightningManager : MonoBehaviour
{
    [Tooltip( "Your own thunder , instead of the one made here" )]
    public AudioClip       thunder;
    public AudioMixerGroup mixer;

    // the most there can be at once : one still falling to bits while the next one comes
    const int Most = 3;
    // never two flashes closer than this , whoever asks
    const float Apart = 1.2f;

    class Bolt
    {
        public Vector3 top , spot;
        public float   age = 100 , seed , much;
        public bool    hidden;    // stays in the clouds
        public bool    lights;    // gets a flash
        public float   thunderIn = -1 , far;
    }

    readonly Bolt[] bolts = { new Bolt() , new Bolt() , new Bolt() };
    readonly MaterialPropertyBlock[] blocks = new MaterialPropertyBlock[Most];

    float       next = -1;
    float       sinceFlash = 100;
    Material    material;
    AudioSource source;
    AudioLowPassFilter filter;
    AudioClip   made;

    // how bright it is right now , and where from
    public float   Flash   { get; private set; }
    public Vector3 FlashAt { get; private set; }
    public bool    Any     { get; private set; }

    // something was hit : where , and how far that is from the camera
    public event System.Action<Vector3 , float> Struck;

    static readonly int FlashId = Shader.PropertyToID( "_WeatherFlash" ) , FlashAtId = Shader.PropertyToID( "_WeatherFlashAt" ) ,
        TopId = Shader.PropertyToID( "_WeatherBoltTop" ) , SpotId = Shader.PropertyToID( "_WeatherBoltSpot" ) , NowId = Shader.PropertyToID( "_WeatherBoltNow" );


    public void Strike( Vector3 spot , float top , Vector3 cam , bool hidden = false )
    {
        // the oldest one makes way
        Bolt b = bolts[0];
        foreach (var o in bolts) if ( o.age > b.age ) b = o;

        float high = Mathf.Max( top - spot.y , 60 );
        b.spot      = spot;
        b.top       = spot + new Vector3( ( Random.value - .5f ) * high * .5f , high , ( Random.value - .5f ) * high * .5f );
        b.age       = 0;
        b.seed      = Mathf.Floor( Random.value * 997 );
        b.hidden    = hidden;
        b.lights    = sinceFlash > Apart;
        b.far       = Vector3.Distance( hidden ? b.top : spot , cam );
        b.much      = hidden ? .55f : 1;
        b.thunderIn = b.far / 343;
        if ( b.lights ) sinceFlash = 0;
        Any = true;
        if ( !hidden ) Struck?.Invoke( spot , b.far );
    }

    // perMinute : how many here , now
    public void Step( WeatherBook book , float perMinute , float seeFor , WeatherManager.World world , bool quiet , float dt )
    {
        sinceFlash += dt;
        var cam = world.camera;

        if ( perMinute <= .01f || cam == null || quiet ) next = -1;
        else {
            if ( next < 0 ) next = Wait( perMinute ) * Random.value;
            next -= dt;
            if ( next <= 0 ) {
                next = Wait( perMinute );
                Somewhere( book , seeFor , world );
            }
        }

        Any = false;
        float flash = 0;
        foreach (var b in bolts) {
            if ( b.age > 90 ) continue;
            b.age += dt;
            if ( b.age < 3 ) Any = true;
            if ( b.lights ) {
                float f = Shape( b.age , book.softFlashes ) * b.much * book.lightningBright;
                if ( f > flash ) {
                    flash   = f;
                    FlashAt = b.hidden ? b.top : Vector3.Lerp( b.spot , b.top , .35f );
                }
            }
            if ( b.thunderIn >= 0 && ( b.thunderIn -= dt ) < 0 ) Thunder( book , b , cam );
            if ( b.age > 3 && b.thunderIn < 0 ) b.age = 100;
        }

        // however many there are , it never comes up faster than one does
        Flash = flash > Flash ? Mathf.MoveTowards( Flash , flash , dt / ( book.softFlashes ? .5f : .06f ) ) : flash;
    }

    static float Wait( float perMinute ) => Mathf.Max( 60 / perMinute * ( .45f + 1.1f * Random.value ) , 4 );

    // up once , and away
    public static float Shape( float age , bool soft )
    {
        if ( soft ) return .3f * Mathf.Clamp01( age / .5f ) * Mathf.Exp( -Mathf.Max( age - .5f , 0 ) * 1.6f );
        return Mathf.Clamp01( age / .06f ) * Mathf.Exp( -Mathf.Max( age - .1f , 0 ) * 3.4f );
    }

    void Somewhere( WeatherBook book , float seeFor , WeatherManager.World world )
    {
        Transform cam = world.camera.transform;
        float     top = world.ceiling;

        // no further than you'd see it
        float near = book.lightningNear;
        float far  = Mathf.Max( near + 50 , seeFor > 0 ? Mathf.Min( book.lightningFar , seeFor * 1.7f ) : book.lightningFar );
        if ( seeFor > 0 ) near = Mathf.Min( near , seeFor * .7f );

        // a few places , mostly where you're looking , and the highest one gets it
        Vector3 best = Vector3.zero;
        float   how  = float.MinValue;
        float   face = Mathf.Atan2( cam.forward.x , cam.forward.z );
        for ( int i = 0; i < 5; i++ ) {
            float   turn = ( Random.value - .5f ) * ( Random.value < .75f ? 1.4f : 6.28f );
            float   away = Mathf.Lerp( near , far , Random.value );
            Vector3 p    = cam.position + new Vector3( Mathf.Sin( face + turn ) , 0 , Mathf.Cos( face + turn ) ) * away;
            p.y = Ground( p , top , world );

            // not where the storm's already gone from
            float score = p.y - 4000 * MainTask.At( p ) + Random.value * 30;
            if ( score > how ) {
                how  = score;
                best = p;
            }
        }

        Strike( best , top , cam.position , Random.value < book.lightningInClouds );
    }

    public static float Ground( Vector3 p , float top , WeatherManager.World world )
    {
        p.y = top + 10;
        float land = Physics.Raycast( p , Vector3.down , out var hit , 12000 , WeatherRoof.layers , QueryTriggerInteraction.Ignore ) ? hit.point.y : -100000;
        float sea  = world.sea > WeatherManager.NoSea ? world.sea : world.ground;
        return Mathf.Max( land , sea );
    }


    /*
        Drawing it
    */

    // for everything that lights up
    public void Tell()
    {
        Shader.SetGlobalFloat( FlashId , Flash );
        Shader.SetGlobalVector( FlashAtId , FlashAt );
    }

    // land and sea , before the air goes over them
    public void DrawLight( CommandBuffer cmd , Material air )
    {
        if ( Flash > .003f ) cmd.DrawProcedural( Matrix4x4.identity , air , 2 , MeshTopology.Triangles , 3 );
    }

    public void DrawBolts( CommandBuffer cmd , bool soft )
    {
        if ( !Any ) return;

        if ( material == null ) {
            var shader = Shader.Find( "Hidden/WeatherLightning" );
            if ( shader == null || !shader.isSupported ) return;
            material = new Material( shader ) { hideFlags = HideFlags.HideAndDontSave };
        }

        for ( int i = 0; i < Most; i++ ) {
            var b = bolts[i];
            if ( b.age > 3 || b.hidden ) continue;
            blocks[i] ??= new MaterialPropertyBlock();
            blocks[i].SetVector( TopId , b.top );
            blocks[i].SetVector( SpotId , b.spot );
            blocks[i].SetVector( NowId , new Vector4( b.age , b.seed , 1 , soft ? 1 : 0 ) );
            cmd.DrawProcedural( Matrix4x4.identity , material , 0 , MeshTopology.Triangles , 148 * 6 , 1 , blocks[i] ); // ( WeatherBoltPieces )
        }
    }

    public void Release()
    {
        if ( material != null ) Destroy( material );
        if ( made != null ) Destroy( made );
    }


    /*
        Hearing it
    */

    void Thunder( WeatherBook book , Bolt b , Camera cam )
    {
        float loud = book.thunder * Mathf.Lerp( 1 , .22f , Mathf.InverseLerp( 150 , 3000 , b.far ) ) * ( b.hidden ? .6f : 1 );
        if ( loud <= .01f ) return;

        if ( source == null ) {
            var go = new GameObject( "Thunder" );
            go.transform.SetParent( transform , false );
            source              = go.AddComponent<AudioSource>();
            source.playOnAwake  = false;
            source.dopplerLevel = 0;
            source.spatialBlend = .6f;
            source.minDistance  = 100;
            filter              = go.AddComponent<AudioLowPassFilter>();
        }

        // from that way . The further off , the less of the crack is left
        source.outputAudioMixerGroup = mixer;
        source.transform.position    = cam.transform.position + ( b.spot - cam.transform.position ).normalized * 30;
        filter.cutoffFrequency       = Mathf.Lerp( 7000 , 380 , Mathf.Sqrt( Mathf.InverseLerp( 100 , 2600 , b.far ) ) );
        source.pitch                 = .82f + .3f * Random.value;

        var clip = thunder;
        if ( clip == null ) clip = made != null ? made : made = Make();
        source.clip   = clip;
        source.volume = Mathf.Clamp01( loud );
        source.Play();
    }

    static AudioClip Make()
    {
        const int rate = 22050;
        float[]   d    = ThunderSound( rate , 5.5f );
        var       clip = AudioClip.Create( "Thunder" , d.Length , 1 , rate , false );
        clip.SetData( d , 0 );
        return clip;
    }

    // a tearing crack , then it rolls : low noise that keeps coming back in lumps , each from a bit further along the bolt
    public static float[] ThunderSound( int rate , float seconds )
    {
        var   d    = new float[(int)( rate * seconds )];
        var   r    = new System.Random( 7 );
        float low = 0 , lower = 0 , mid = 0 , most = 0;

        var   at   = new float[14];
        var   size = new float[14];
        for ( int i = 0; i < at.Length; i++ ) {
            at[i]   = i == 0 ? 0 : at[i - 1] + .06f + .5f * (float)r.NextDouble();
            size[i] = ( .35f + .65f * (float)r.NextDouble() ) * Mathf.Exp( -at[i] * .55f );
        }

        for ( int i = 0; i < d.Length; i++ ) {
            float t = i / (float)rate;
            float n = (float)r.NextDouble() * 2 - 1;
            low   += ( n - low ) * .035f;
            lower += ( low - lower ) * .02f;
            mid   += ( n - mid ) * .3f;

            float roll = 0;
            for ( int k = 0; k < at.Length; k++ ) {
                float x = t - at[k];
                if ( x > 0 ) roll += size[k] * Mathf.Clamp01( x * 25 ) * Mathf.Exp( -x * 3.2f );
            }
            float crack = Mathf.Exp( -t * 9 ) * Mathf.Clamp01( t * 90 ) * ( r.NextDouble() < .012 + .2 * System.Math.Exp( -t * 14 ) ? 2.2f : .5f );

            float v = lower * 26 * roll + low * 3.2f * roll + ( n - mid ) * .5f * crack + mid * .7f * crack;
            v   *= Mathf.Clamp01( ( seconds - t ) * 1.2f );
            d[i] = v / ( 1 + Mathf.Abs( v ) ); // ( never clips )
            most = Mathf.Max( most , Mathf.Abs( d[i] ) );
        }

        for ( int i = 0; i < d.Length; i++ ) d[i] *= .95f / most;
        return d;
    }
}
