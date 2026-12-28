using UnityEngine;

// What a bird does with its legs in flight.
public enum BirdLegs
{
    Back,           // laid back under the tail: geese , hawks , gulls , owls , vultures
    Trailing,       // straight out behind , past the tail: herons , cranes
    Folded,         // folded up against the belly , toes shut: songbirds , crows , swallows , hummingbirds
}

// One kind of bird: a shape , its paint , and the numbers that decide how it moves.
// Everything here can be changed while the game runs and every bird of the species follows.
//
// Lengths are in HALF WINGSPANS ( 1 = shoulder line to wing tip ) so the numbers mean the same thing on a
// hummingbird and a condor. "wingspan" is the only real size. Angles are in degrees.
//
// To make a new species: duplicate a preset , swap the shape and paint ( or drop your own mesh in
// "My Mesh" , wings spread along X , beak along +Z ) , then change the numbers.
[CreateAssetMenu( fileName = "BirdSpecies" , menuName = "Prey/Bird Species" , order = 3 )]
public class BirdSpeciesSO : ScriptableObject
{
    [System.Serializable]
    public class Wing
    {
        [Tooltip( "Lengths of upper arm , forearm and hand." )]
        public Vector3 bones = new Vector3( .24f , .26f , .16f );
        [Tooltip( "Angles of those three when the wing is spread , seen from above. Positive = swept back." )]
        public Vector3 open = new Vector3( 22 , -16 , 8 );
        [Tooltip( "... and when it is folded." )]
        public Vector3 shut = new Vector3( 72 , -52 , 96 );
        [Tooltip( "Where the shoulder is: out from the spine , up , forward." )]
        public Vector3 shoulder = new Vector3( .05f , .02f , .05f );
        [Tooltip( "How much the wing is cupped from front to back." )]
        public float cup = .35f;
        [Tooltip( "How far the wing stays raised in a glide , at the shoulder ( x ) and more towards the tip ( y )." )]
        public Vector2 glide = new Vector2( 4 , 4 );
        [Tooltip( "Trembling of the feather tips in the wind." )]
        public float flutter = 0;
    }

    [System.Serializable]
    public class Flap
    {
        [Tooltip( "How high the wings go." )]                                                   public float top = 45;
        [Tooltip( "How low they go ( negative )." )]                                            public float bottom = -35;
        [Range( .2f , .8f )]
        [Tooltip( "Share of each beat spent on the way down. Not .5 , or it stops looking alive." )] public float downShare = .55f;
        [Tooltip( "How far the tip trails behind the shoulder , as a share of a beat." )]       public float tipLag = .1f;
        [Tooltip( "The same from front edge to back edge. High on butterflies." )]              public float backLag = .05f;
        [Range( 0 , 1 )]
        [Tooltip( "How much the wing pulls in on the way up. This is most of the lift." )]      public float tuck = .35f;
        [Tooltip( "How far the hand hangs down on the way up." )]                               public float droop = 18;
        [Tooltip( "How far the tip bends up while the wing pushes down." )]                     public float flex = 14;
        [Tooltip( "Front edge dips on the way down." )]                                         public float twistDown = 16;
        [Tooltip( "... and lifts on the way up. Over 90 flips the wing , as hummingbirds do." )] public float twistUp = 14;
        [Tooltip( "Twist the wing always has." )]                                               public float restTwist = 3;
        [Tooltip( "Wings swing forward as they come down." )]                                   public float sweep = .1f;
        [Tooltip( "Tips the whole stroke forward or back. Hummingbirds beat almost level." )]   public float tilt = 0;
        [Tooltip( "How far each downstroke lifts the body." )]                                  public float lift = .08f;
        [Range( 0 , 1 )]
        [Tooltip( "Hangs at the top of the beat for a moment. Butterflies." )]                  public float holdAtTop = 0;
    }

    [System.Serializable]
    public class Tail
    {
        [Tooltip( "Where it starts: up , forward." )]       public Vector2 root = new Vector2( 0 , -.34f );
        public float pitch = 0;
        [Range( 0 , 2 )] public float spread = 1;
    }

    // Wings that come late in a turn , and a tail that follows. Only for shapes made for it ( Wes's painted birds ). BirdFlow.cs
    [System.Serializable]
    public class Follow
    {
        [Tooltip( "How long the tail is , from its root to its end. 0 = off: the bird is stiff , as the older shapes are." )] public float tailLength = 0;
        [Range( 0 , 1 )]
        [Tooltip( "0 = the tail is a stiff fan. 1 = a ribbon." )]                       public float loose = .25f;
        [Range( 0 , 1.5f )]
        [Tooltip( "How late the wing tips come when it turns quickly." )]               public float give = .8f;
    }

    [System.Serializable]
    public class Standing
    {
        [Tooltip( "Where the leg joins the body: out , up , forward." )]    public Vector3 hip = new Vector3( .045f , -.055f , -.1f );
        [Tooltip( "Hip to the ground when it stands. Matches the legs in the shape file." )] public float legLength = .2f;
        [Tooltip( "The upper and lower leg bone , in shares of legLength. The more they add up to over 1 , the more bent it stands and the further it can reach. 1.05 = straight legs like a heron's , 1.35 = a songbird." )] public Vector2 legBones = new Vector2( .66f , .60f );
        [Tooltip( "What it does with its legs in flight." )]                public BirdLegs legsInFlight = BirdLegs.Back;
        [Tooltip( "How upright it stands. 0 = level like a goose , 70 = an owl." )] public float upright = 40;
        [Tooltip( "Wings shut against the body. Off for butterflies , which hold them up." )] public bool foldWings = true;
        [Tooltip( "Angle of the shut wing at the shoulder. -86 = straight up over the back." )] public float wingAngle = 6;
        [Tooltip( "How much further it wraps round the side of the body." )] public float wingWrap = 84;
        [Tooltip( "How much the wing tips rise to meet over the tail." )]    public float wingClose = .26f;
        [Range( 0 , 1 )]
        [Tooltip( "How far a butterfly slowly opens its wings while it sits." )] public float openWings = 0;
        [Tooltip( "Neck: height , where it starts , where the head starts ( forward )." )] public Vector3 neck = new Vector3( .02f , .16f , .3f );
        [Tooltip( "How far the neck lifts when standing. Geese." )]          public float neckUp = 0;
        [Range( 0 , 1 )]
        [Tooltip( "How far the neck is pulled in while flying. Herons." )]   public float neckDrawnIn = 0;
        [Tooltip( "How far it turns its head to look about." )]              public float headTurn = 70;
        [Tooltip( "Rough seconds between looks." )]                          public float restless = 1.6f;
    }

    // The full landing. Pick a kind , then tune it. The first block matters most. BirdLanding flies the path.
    [System.Serializable]
    public class Landing
    {
        [Tooltip( "Off = the simple landing." )]                                            public bool  full = false;
        [Tooltip( "How this bird comes down." )]                                            public BirdLandingKind kind = BirdLandingKind.Swoop;
        [Tooltip( "Seconds of braking before the feet touch. Big birds take longer." )]     public float brakeSeconds = .95f;
        [Tooltip( "How far under the perch it swoops before rising to it. Negative = comes in from that far above." )] public float dip = .8f;
        [Tooltip( "How fast it still moves as the feet touch , world units per second." )]  public float touchSpeed = 1.3f;
        [Tooltip( "Seconds from touching down to wings shut." )]                            public float settleSeconds = 1.5f;
        [Tooltip( "Steps ( or hops ) it takes to run off its speed , on open ground only." )] [Range( 0 , 8 )] public int steps = 0;

        [Header( "Finer" )]
        [Tooltip( "How far before the perch the lowest point is ( or where it levels out )." )] public float dipAt = 3.6f;
        [Tooltip( "Stops this far above the perch and comes down the rest on the spot." )]  public float hang = 0;
        [Tooltip( "Seconds that takes." )]                                                  public float hangSeconds = .6f;
        [Tooltip( "How far it wanders from side to side on the way in." )]                  public float wander = 0;
        [Tooltip( "Length of a step." )]                                                    public float stride = .28f;
        [Tooltip( "How far the body rears up at the hardest braking." )]                    public float rear = 84;
        [Tooltip( "How much deeper the braking beats are than ordinary ones." )]            public float brakeBeat = 1.2f;
        [Tooltip( "How far the open wings reach forward against the air." )]                public float wingsForward = 24;
        [Tooltip( "How far they are held up as the feet touch , instead of straight back." )] public float wingsRaised = 34;
        [Tooltip( "How wide the tail opens. Long thin tails look torn when it is high." )]  public float tailFan = 1;
        [Tooltip( "How far the fanned tail is held back , towards level , while the body rears up." )]                                 public float tailBack = 24;
        [Tooltip( "How far the tail is thrown up as the weight comes onto the legs. Crows." )]      public float tailUp = 0;
        [Tooltip( "Bobs its tail a few times once it sits. Kestrels , wagtails." )]         public float tailBob = 0;
        [Tooltip( "How far out the legs reach , 90 = straight ahead." )]                    public float legReach = 76;
        [Tooltip( "How hard it tips forward over its feet as it lands." )]                  public float tip = 1;

        public BirdLandingShape Shape { get { return BirdLandingShape.Of( kind ); } }
    }

    // How it gets into the air. BirdLaunch flies the path.
    [System.Serializable]
    public class TakeOff
    {
        [Tooltip( "How this bird leaves. On a branch a running bird lets itself drop , on open ground a dropping one leaps." )] public BirdTakeOffKind kind = BirdTakeOffKind.Leap;
        [Tooltip( "Seconds from making up its mind to pushing off. Small birds hardly need any." )] public float crouchSeconds = .16f;
        [Tooltip( "How fast the legs throw it , world units per second." )] public float jump = 2.2f;
        [Tooltip( "How steeply , degrees above level." )]                   public float angle = 40;
        [Tooltip( "Running birds: how many steps until it is up." )] [Range( 1 , 16 )] public int steps = 7;
    }

    // Up to eight kinds of surface on one bird ( feathers , body , throat ... ). The shape says which part is which.
    // 6 is always beak and legs , 7 is always eyes.
    [System.Serializable]
    public class Surface
    {
        [Tooltip( "Colour that slides as the bird turns: starlings , hummingbird throats." )] public float shimmer = 0;
        [Range( 0 , 1.5f )] public float shimmerHue = 0;
        public float gloss = 0;
        [Tooltip( "Sun glowing through from behind." )] public float lightThrough = .35f;
        [Range( 0 , 1 )]
        [Tooltip( "1 = lit by the sun , 0 = flat paint." )] public float lit = 1;
        public float undersideTint = 1;
        public float rim = .5f;
        public float glow = 0;
    }

    [Header( "Shape" )]
    [Tooltip( "Made by Tools/BirdShapes ( see its README )." )]
    public TextAsset shape;
    [Tooltip( "Or your own mesh: wings spread flat along X , beak along +Z , any size. Used when Shape is empty." )]
    public Mesh myMesh;
    [Tooltip( "My Mesh only: how far from the middle the body ends and the wing starts , in half wingspans." )]
    public float bodyHalfWidth = .1f;
    public Texture2D paint;
    [Tooltip( "Birds/BirdBody , solid." )]           public Material material;
    [Tooltip( "Birds/BirdBody , blurred wings." )]   public Material blurMaterial;

    [Header( "Size and pace" )]
    [Tooltip( "Tip to tip , in world units." )]      public float wingspan = 1;
    [Tooltip( "Ordinary flying speed , world units per second. For the brain; the body doesn't use it." )] public float cruiseSpeed = 8;
    [Tooltip( "At an ordinary effort. Hard work is up to 1.6 times this." )] public float flapsPerSecond = 3;
    [Tooltip( "Flaps before a glide , least and most." )]    public Vector2 flapsInARow = new Vector2( 4 , 8 );
    [Tooltip( "Length of a glide. 0 , 0 = never glides." )]  public Vector2 glideSeconds = new Vector2( .6f , 1.4f );
    [Tooltip( "Body tips up this far to hover." )]           public float hoverPitch = 35;
    [Tooltip( "... and this far as it comes in to land." )]  public float landPitch = 42;
    [Tooltip( "How slowly it leans into turns. Big birds are slow." )] public float heaviness = .25f;

    [Header( "Movement" )]
    public Wing     wing     = new Wing();
    public Flap     flap     = new Flap();
    public Tail     tail     = new Tail();
    public Follow   follow   = new Follow();
    public Standing standing = new Standing();
    public Landing  landing  = new Landing();
    public TakeOff  takeOff  = new TakeOff();

    [Header( "Surface" )]
    public Surface[] surfaces = { new Surface() , new Surface() };
    public Color underside = Color.white;
    [Range( 0 , 1 )] public float undersideAmount = 0;

    [Header( "Wing blur ( hummingbirds )" )]
    [Range( 0 , 8 )]
    [Tooltip( "Copies of the wings drawn see-through behind the beat. 0 = off." )] public int blurCopies = 0;
    public float blurStep  = .04f;
    [Range( 0 , 1 )] public float blurAlpha = .34f;

    // World units from the feet up to the middle of the body when standing.
    public float StandHeight { get { return StandOffset( standing.upright ).y * wingspan * .5f; } }

    // From the feet to the middle of the body, in half wingspans , for a bird facing +Z.
    public Vector3 StandOffset( float pitch )
    {
        Vector3 hip = Quaternion.AngleAxis( -pitch , Vector3.right ) * new Vector3( 0 , standing.hip.y , standing.hip.z );
        return Vector3.up * standing.legLength - hip;
    }

    // The longest a leg can get: nearly straight.
    public float LegReach { get { return ( standing.legBones.x + standing.legBones.y ) * standing.legLength * .995f; } }

    // The same at the moment the feet touch: body still reared up , legs out in front. BirdLanding aims for this.
    public Vector2 TouchLeg( BirdLandingShape s ) { float a = s.legs[0] * landing.legReach * Mathf.Deg2Rad , l = LegReach * .92f; return new Vector2( -Mathf.Sin( a ) * l , Mathf.Cos( a ) * l ); }
    public Vector3 TouchOffset( BirdLandingShape s )
    {
        Vector3 hip = Quaternion.AngleAxis( -landing.rear * s.rear[0] , Vector3.right ) * new Vector3( 0 , standing.hip.y , standing.hip.z );
        Vector2 leg = TouchLeg( s );
        return new Vector3( 0 , leg.y , leg.x ) - hip;
    }

    [System.NonSerialized] public int version;      // goes up on every change so the renderer re-reads
    private void OnValidate() { version++; }

    private static readonly Vector4[] _a = new Vector4[8] , _b = new Vector4[8];

    // Hands all the numbers to the shader. The order here is the order in BirdBodyCore.cginc.
    public void Apply( Material m )
    {
        const float D = Mathf.Deg2Rad;
        m.mainTexture = paint;
        m.SetVector( "_WingL"    , new Vector4( wing.bones.x , wing.bones.y , wing.bones.z , wing.shoulder.x ) );
        m.SetVector( "_WingOpen" , new Vector4( wing.open.x * D , wing.open.y * D , wing.open.z * D , wing.shoulder.y ) );
        m.SetVector( "_WingShut" , new Vector4( wing.shut.x * D , wing.shut.y * D , wing.shut.z * D , wing.shoulder.z ) );
        m.SetVector( "_Beat0"    , new Vector4( flap.top * D , flap.bottom * D , Mathf.Clamp( flap.downShare , .05f , .95f ) , flap.tipLag ) );
        m.SetVector( "_Beat1"    , new Vector4( flap.backLag , flap.droop * D , flap.flex * D , flap.tuck ) );
        m.SetVector( "_Beat2"    , new Vector4( flap.twistDown * D , flap.twistUp * D , flap.sweep , flap.restTwist * D ) );
        m.SetVector( "_Beat3"    , new Vector4( wing.glide.x * D , wing.glide.y * D , flap.tilt * D , wing.flutter ) );
        m.SetVector( "_TailA"    , new Vector4( tail.root.y , tail.root.x , tail.pitch * D , tail.spread ) );
        m.SetVector( "_SitWing"  , new Vector4( standing.wingAngle * D , standing.wingWrap * D , standing.wingClose , wing.cup ) );
        m.SetVector( "_Neck"     , new Vector4( standing.neck.x , standing.neck.y , Mathf.Max( standing.neck.z , standing.neck.y + .01f ) , standing.neckUp * D ) );
        m.SetVector( "_Leg"      , new Vector4( standing.hip.x , standing.hip.y , standing.hip.z , (int)standing.legsInFlight ) );
        m.SetVector( "_Leg2"     , new Vector4( Mathf.Max( .01f , standing.legLength ) , Mathf.Max( .005f , standing.legBones.x * standing.legLength ) , Mathf.Max( .005f , standing.legBones.y * standing.legLength ) , 0 ) );
        m.SetVector( "_Flying"   , new Vector4( standing.neckDrawnIn , 0 , 0 , 0 ) );
        m.SetVector( "_Flow"     , follow != null && follow.tailLength > 0 ? new Vector4( 1 , follow.tailLength , 0 , 0 ) : Vector4.zero );
        Color u = underside.linear;
        m.SetVector( "_Under"    , new Vector4( u.r , u.g , u.b , undersideAmount ) );

        for ( int i = 0; i < 8; i++ ) {
            bool has = surfaces != null && i < surfaces.Length && surfaces[i] != null;
            Surface s = has ? surfaces[i] : null;
            _a[i] = has ? new Vector4( s.shimmer , s.shimmerHue , s.gloss , s.lightThrough ) : new Vector4( 0 , 0 , 0 , 0 );
            _b[i] = has ? new Vector4( s.lit , s.undersideTint , s.rim , s.glow )           : new Vector4( 1 , 0 , .4f , 0 );
            if ( i >= 6 ) _a[i].z = 1.1f;
        }
        m.SetVectorArray( "_MatA" , _a );
        m.SetVectorArray( "_MatB" , _b );
    }
}
