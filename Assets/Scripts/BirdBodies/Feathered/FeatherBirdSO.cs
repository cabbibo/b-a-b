using System;
using UnityEngine;

// A bird made the way your bird is made: hundreds of separate feathers , each finding its own place on the bones.
// Give it the same name as a species preset and put it in Resources/DesignConfigs/BirdBodies/Feathered , and every
// bird of that species wears it.
//
// To make another kind: duplicate this one and the species preset , give both the new name , change the numbers.
// Everything can be changed while the game runs. Lengths are in your bird's own units ( FullBird ).
[CreateAssetMenu( fileName = "FeatherBird" , menuName = "Prey/Feather Bird" , order = 5 )]
public class FeatherBirdSO : ScriptableObject
{
    // one patch of the bird: its colour , rows of bars across it , a tip , and a shimmer
    [Serializable]
    public class Coat
    {
        public Color colour = Color.white;
        [Range( 0 , 4 )]
        [Tooltip( "How many bars across each feather. They line up from feather to feather." )] public int bars = 0;
        public Color bar = Color.white;
        [Range( 0 , 1 )]
        [Tooltip( "Where the outermost one is: 0 = quill , 1 = tip." )]     public float barAt = .8f;
        [Range( 0 , .5f )] public float barWidth = .1f;
        [Range( 0 , .5f )]
        [Tooltip( "How far apart they are." )]                              public float barGap = .2f;
        public Color tip = Color.white;
        [Range( 0 , 1.5f )]
        [Tooltip( "Where the tip colour starts. Over 1 = no tip." )]        public float tipFrom = 1.5f;
        [Range( 0 , 1 )]
        [Tooltip( "Shimmer when you see it from the side." )]               public float shimmer = 0;
        [Range( 0 , 1 )] public float shimmerHue = 0;

        internal void Read( Vector4[] into , int i )
        {
            into[i]     = Four( colour , bars ); into[i + 1] = Four( bar , barAt ); into[i + 2] = Four( tip , tipFrom );
            into[i + 3] = new Vector4( barWidth , shimmer , shimmerHue , barGap );
        }
    }
    internal static Vector4 Four( Color c , float w ) { if ( QualitySettings.activeColorSpace == ColorSpace.Linear ) c = c.linear; return new Vector4( c.r , c.g , c.b , w ); }

    [Header( "Bones" )]
    public float shoulderWidth = .72f;
    public float hipToTail = .95f , hipToSpine = 1.15f , spineToShoulder = 1.15f , shoulderToNeck = 1.25f , neckToHead = 1.15f;
    [Tooltip( "Shoulder , upper arm , forearm , hand. Longer = longer wings." )]
    public Vector4 arm = new Vector4( -.05f , 1.75f , 2.25f , 1.75f );

    [Header( "Wing feathers" )]
    [Range( 4 , 40 )] public int primaries = 21;
    [Range( 4 , 50 )] public int coverts = 26;
    [Tooltip( "The sheet of little ones over the arm: along the wing , across it." )]
    public Vector2Int lesser = new Vector2Int( 13 , 11 );
    [Tooltip( "Size , and how much bigger the middle ones are." )]
    public Vector2 primarySize = new Vector2( 7.6f , 4.6f ) , covertSize = new Vector2( 4.6f , 1.6f ) , lesserSize = new Vector2( 1.9f , 1.7f );
    [Tooltip( "Length of the long ones at the body , elbow , wrist and tip. This is the outline of the wing: 1 , 1 , 1 , 1 is your bird's." )]
    public Vector4 outline = new Vector4( .72f , .80f , 1 , .92f );
    public Vector4 covertOutline = new Vector4( .9f , 1 , 1.05f , .95f );
    [Range( .2f , 2 )]
    [Tooltip( "How deep the little ones reach , front to back." )]
    public float breadth = .95f;

    [Header( "Body feathers" )]
    [Tooltip( "Beak to tail , and round the body." )]
    public Vector2Int body = new Vector2Int( 20 , 22 );
    public Vector2 bodySize = new Vector2( 1.7f , 2.9f );
    public float bodyLength = 1.25f;
    [Range( 0 , .5f )]
    [Tooltip( "How far their tips stand off the skin." )]
    public float bodyLift = .1f;
    [Tooltip( "How fat it is: head ( across , up , forward )." )]
    public Vector3 head = new Vector3( .96f , .96f , 1 );
    public float neck = .86f , chest = 1 , belly = .94f , rump = .86f;

    [Header( "Tail" )]
    [Range( 0 , 30 )] public int tail = 10;
    public Vector2 tailSize = new Vector2( 10.2f , .6f );
    [Tooltip( "Length of the outside ones. Under 1 = round tail , over 1 = forked." )]
    public float tailEdge = .97f;
    [Range( .2f , 5 )]
    [Tooltip( "1 = even. Over 1 = only the outermost ones are different ( two ribbons ). Under 1 = only the middle ones are ( a needle )." )]
    public float tailCurve = 1;
    public float tailFan = 1 , tailShut = 4 , tailOpen = 34;

    [Header( "Crest" )]
    [Tooltip( "Your bird's tail fan , moved to the head. 0 = none. It goes up when the bird lands , is startled , or sees something." )]
    [Range( 0 , 40 )] public int crest = 28;
    public float crestLength = 6.4f , crestWidth = .9f;
    [Tooltip( "Front and back feather when it is shut , in degrees. 180 = flat along the neck." )]
    public Vector2 crestShut = new Vector2( 140 , 163 );
    [Tooltip( "... and open." )]
    public Vector2 crestOpen = new Vector2( 38 , 172 );

    [Header( "Feathers" )]
    [Tooltip( "How wide they are: primaries , coverts , little ones , body." )]
    public Vector4 widths = new Vector4( 1.45f , 1.5f , 1.35f , 1.45f );
    public float tailWidth = 1.05f;
    [Range( 0 , 1 )]
    [Tooltip( "How late a feather is for where its quill points." )]
    public float loose = .35f;
    [Tooltip( "How uneven they are: size , sideways , up." )]
    public Vector3 uneven = new Vector3( .25f , .10f , .06f );
    [Range( 0 , 1 )]
    [Tooltip( "How much of your feather drawing shows through the colour." )]
    public float ink = .62f;

    [Header( "Standing" )]
    [Tooltip( "How far the neck reaches up , and how round the back is." )]
    public float neckUp = 26;
    public float hunch = 10;
    [Tooltip( "Shut wings: how long , how high and how far out they lie along the body." )]
    public Vector3 shut = new Vector3( 1.15f , -.05f , 1.06f );

    [Header( "Beak , eyes , legs" )]
    [Tooltip( "Your bird's beak , stretched: long , high , wide." )]
    public Vector3 beak = new Vector3( 1.3f , .42f , .42f );
    [Tooltip( "How much it curves down." )]
    public float beakBend = .034f;
    public Vector3 beakAt = new Vector3( 0 , -.030f , .074f ) , eyeAt = new Vector3( .0545f , .006f , .052f );
    public float eyeSize = .62f , legThick = .13f , toes = .62f;
    public Color beakColour = new Color( .29f , .25f , .30f ) , eyeColour = new Color( .08f , .05f , .07f ) , legColour = new Color( .54f , .45f , .41f );

    [Header( "Colours" )]
    [Tooltip( "The drawing on every feather: your bird's." )]
    public Texture2D drawing;
    [Range( .3f , 3 )] public float brightness = 1;
    public Coat primaryCoat = new Coat() , secondaryCoat = new Coat() , covertCoat = new Coat() , shoulderCoat = new Coat() , headCoat = new Coat() , backCoat = new Coat() ,
                breastCoat = new Coat() , bellyCoat = new Coat() , rumpCoat = new Coat() , tailCoat = new Coat() , crestCoat = new Coat();

    [NonSerialized] public int version;
    private void OnValidate() { version++; }

    internal void Read( Vector4[] paint , Vector4[] bare )
    {
        Coat[] all = { primaryCoat , secondaryCoat , covertCoat , shoulderCoat , headCoat , backCoat , breastCoat , bellyCoat , rumpCoat , tailCoat , crestCoat };
        for ( int i = 0; i < all.Length; i++ ) all[i].Read( paint , i * 4 );
        bare[0] = Four( beakColour , 0 ); bare[1] = Four( eyeColour , 0 ); bare[2] = Four( legColour , 0 );
    }

    // half the wingspan in these units , wings straight out
    internal float Span { get { return SCALE * ( shoulderWidth + arm.x + arm.y + arm.z + arm.w + .4f * ( primarySize.x * outline.w ) * .92f ); } }
    internal const float SCALE = .1f;      // your bird's
}
