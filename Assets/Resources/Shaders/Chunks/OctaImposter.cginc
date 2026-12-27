// OctaImposter : draws a plant as one quad , from pictures of it taken from every direction ( Tools > Octahedral Imposter bakes them ).
//
// The pictures hold what the shader READS ( colour , normal , depth ) , never a lit result ,
// so the shader that uses this runs its own fragment code on top , and the light , shadows + brush texture stay live.
//
// How a shader gets an imposter version ( see quillMainIslandShader ) :
//
//   Properties  : copy the _Imposter... block
//   pragma      : #pragma shader_feature_local _IMPOSTER   ( in every pass )
//   varyings    : IMPOSTER_VARYINGS( 17 , 18 , 19 , 20 )   ( four free TEXCOORDs ) and a float3 impRayWorld
//   vert        : float3 wPos = ImposterVert( vert.vertex.xy , o.impPos , o.impRay , o.impCell , o.impWeight , o.impRayWorld );   in place of the mesh's own position
//   frag , first: ImposterHit hit = ImposterFrag( v.impPos , v.impRay , v.impCell , v.impWeight );   ( clips )
//                 then worldPos = v.worldPos + v.impRayWorld * hit.t , nor = hit.normal , color = hit.color
//
// It all happens on a ray in object space , so any rotation / position / scale of the plant works ( stretched too ).
// The pictures fill an ellipsoid round the plant , not a sphere , so tall thin things don't waste the atlas or the quad.

#ifndef OCTA_IMPOSTER
#define OCTA_IMPOSTER

sampler2D _ImposterColor;   // rgb : colour as the mesh's vertices have it , a : is there anything here
sampler2D _ImposterNormal;  // rgb : normal ( object space ) , a : depth towards the camera that took the picture
sampler2D _ImposterExtra;   // anything else a shader needs ( leaf life , a mask .. ) , only read with _IMPOSTER_EXTRA

float4 _ImposterCenter;     // xyz : middle of the plant , object space.  w : pictures per side of the atlas
float4 _ImposterAxes;       // xyz : the ellipsoid's radii , object space.  w : the lowest it's seen from , as the y of a direction ( 0 : the horizon , -.3 : 17 degrees under it , -1 : all round )
float  _ImposterClip;       // where the edge is ( .5 )
float  _ImposterSharp;      // 1 : blend the three nearest pictures evenly , higher : lean on the nearest
float  _ImposterShadowBias; // pushes the shadow it casts back , in plant sizes

// for a shader that wants to change these per plant or per pixel ( FlowerField does )
static float _ImposterGrow    = 1;   // scales it from the plant's own zero , its foot
static float _ImposterClipNow = .5;

// how much of its cell each picture fills ( the rest is room for the mips ). The baker uses the same number
#define IMPOSTER_FILL .9375

// times each picture's depth gets re-read to land on the surface. 0 : flat cards , 1 : cheap , 2 : good
#ifndef IMPOSTER_STEPS
#define IMPOSTER_STEPS 2
#endif

#define IMPOSTER_VARYINGS( a , b , c , d ) \
    float3 impPos                      : TEXCOORD##a; /* the quad , object space , from the middle of the plant */ \
    float3 impRay                      : TEXCOORD##b; /* camera -> quad , object space */ \
    nointerpolation float4 impCell     : TEXCOORD##c; /* the three pictures : a corner of the grid + which way to the others */ \
    nointerpolation float3 impWeight   : TEXCOORD##d;


//----------------------------------------------------------------------------------------- directions <-> the square

// lowest > -1 : the whole square goes to directions above it , so the pictures sit closer together. Lower than that you get the lowest ones

float2 ImposterEncode( float3 d , float lowest )
{
    if ( lowest > -.99 )
    {
        float  y = saturate( ( d.y - lowest ) / ( 1 - lowest ) );
        float2 q = normalize( d.xz + float2( 1e-6 , 0 ) ) * sqrt( 1 - y * y );
        q       /= abs( q.x ) + abs( q.y ) + y;
        return float2( q.x + q.y , q.y - q.x );
    }

    d /= abs( d.x ) + abs( d.y ) + abs( d.z );
    float2 s = float2( d.x >= 0 ? 1 : -1 , d.z >= 0 ? 1 : -1 );
    return d.y >= 0 ? d.xz : ( 1 - abs( d.zx ) ) * s;
}

float3 ImposterDecode( float2 p , float lowest )
{
    if ( lowest > -.99 )
    {
        float2 q = float2( p.x - p.y , p.x + p.y ) * .5;
        float3 h = normalize( float3( q.x , 1 - abs( q.x ) - abs( q.y ) , q.y ) );
        float  y = h.y * ( 1 - lowest ) + lowest;
        return float3( normalize( h.xz + float2( 1e-6 , 0 ) ) * sqrt( saturate( 1 - y * y ) ) , y ).xzy;
    }

    float3 d = float3( p.x , 1 - abs( p.x ) - abs( p.y ) , p.y );
    if ( d.y < 0 )
    {
        float2 s = float2( d.x >= 0 ? 1 : -1 , d.z >= 0 ? 1 : -1 );
        d.xz     = ( 1 - abs( d.zx ) ) * s;
    }
    return normalize( d );
}

// which way is right in a picture taken from this direction. The baker does exactly this too
void ImposterBasis( float3 dir , out float3 right , out float3 up )
{
    float2 side = float2( dir.z , -dir.x );
    float  l    = length( side );
    right       = l > 1e-3 ? float3( side.x / l , 0 , side.y / l ) : float3( 1 , 0 , 0 );
    up          = cross( dir , right );
}


//----------------------------------------------------------------------------------------- vertex

// where this pass is looking from. Works in the camera's pass , the depth texture's and the shadow maps'
// xyz , w = 1 : a position.  w = 0 : a direction towards it ( the sun )
float4 ImposterEye()
{
    if ( unity_OrthoParams.w > .5 || UNITY_MATRIX_P[3][3] > .5 )
    {
        return float4( normalize( UNITY_MATRIX_V[2].xyz ) , 0 );
    }
    float3x3 r = (float3x3)UNITY_MATRIX_V;
    float3   t = float3( UNITY_MATRIX_V[0][3] , UNITY_MATRIX_V[1][3] , UNITY_MATRIX_V[2][3] );
    return float4( -mul( t , r ) , 1 );
}

// corner : the baked mesh's xy , -1 to 1. Gives back the world position , and rayWorld = the same ray as impRay , in the world
float3 ImposterVert( float2 corner , out float3 impPos , out float3 impRay , out float4 impCell , out float3 impWeight , out float3 rayWorld )
{
    float4 eye    = ImposterEye();
    float4 eyeObj = mul( unity_WorldToObject , eye );
    float3 center = _ImposterCenter.xyz;
    float3 axes   = _ImposterAxes.xyz;
    float  n      = _ImposterCenter.w;
    float  lowest = _ImposterAxes.w;

    // growing the plant is the same as shrinking everything else
    if ( eye.w > .5 ) eyeObj.xyz /= _ImposterGrow;
    float3 toEye = eye.w > .5 ? eyeObj.xyz - center : eyeObj.xyz;

    // squash the ellipsoid to a ball , face the ball , make the quad just big enough to hide it , stretch back
    float3 ball  = toEye / axes;
    float  dist  = length( ball );
    float3 face  = ball / dist;
    float  grow  = eye.w > .5 ? 1 / sqrt( max( 1 - 1 / ( dist * dist ) , .05 ) ) : 1;
    float3 right , up;
    ImposterBasis( face , right , up );
    impPos = axes * ( right * corner.x + up * corner.y ) * grow;
    impRay = eye.w > .5 ? impPos - toEye : -toEye;

    // the three pictures round this direction
    float2 grid  = saturate( ImposterEncode( normalize( toEye ) , lowest ) * .5 + .5 ) * ( n - 1 );
    float2 cell  = min( floor( grid ) , n - 2 );
    float2 f     = grid - cell;
    // cut each square along the diagonal that runs with the horizon
    float2 mid   = ( cell + .5 ) / ( n - 1 ) - .5;
    float  flip  = lowest < -.99 && mid.x * mid.y < 0 ? 1 : 0;
    if ( flip > .5 ) f.x = 1 - f.x;
    float  other = f.x + f.y > 1 ? 1 : 0;           // which of the two triangles
    float3 w     = other > .5 ? float3( f.x + f.y - 1 , 1 - f.y , 1 - f.x ) : float3( 1 - f.x - f.y , f.x , f.y );
    impCell      = float4( cell , flip , other );
    w            = pow( max( w , 0 ) , max( _ImposterSharp , 1 ) );
    impWeight    = w / ( w.x + w.y + w.z );

    float3 world = mul( unity_ObjectToWorld , float4( ( center + impPos ) * _ImposterGrow , 1 ) ).xyz;
    rayWorld     = eye.w > .5 ? world - eye.xyz : -eye.xyz;
    return world;
}


//----------------------------------------------------------------------------------------- fragment

struct ImposterHit
{
    float3 color;
    float3 normal;   // object space
    float4 extra;
    float  alpha;
    float  t;        // how far along the ray from the quad : world position = quad position + rayWorld * t
};

float2 ImposterCell( float4 cell , int i )
{
    // the corner nearest / opposite the grid corner , then its two neighbours
    float2 o = i == 0 ? float2( cell.w , cell.w ) : ( i == 1 ? float2( 1 , 0 ) : float2( 0 , 1 ) );
    if ( cell.z > .5 ) o.x = 1 - o.x;
    return cell.xy + o;
}

// moves the plant under the ray , for wind. offset : object space
void ImposterShift( inout float3 impPos , float3 offset )
{
    impPos -= offset;
}

ImposterHit ImposterLook( float3 impPos , float3 impRay , float4 impCell , float3 impWeight )
{
    float  n     = _ImposterCenter.w;
    float  lowest = _ImposterAxes.w;
    float3 axes  = _ImposterAxes.xyz;

    float4 color[3];
    float4 normal[3];
    float4 extra[3];
    float  t[3];
    float  miss[3];

    for ( int i = 0; i < 3; i++ )
    {
        float2 cell = ImposterCell( impCell , i );
        float3 dir  = ImposterDecode( cell / ( n - 1 ) * 2 - 1 , lowest );
        float3 right , up;
        ImposterBasis( dir , right , up );

        // the ray , as this picture's camera saw things : x + y across the picture , z towards that camera
        float3 p     = float3( dot( impPos , right ) , dot( impPos , up ) , dot( impPos , dir ) );
        float3 r     = float3( dot( impRay , right ) , dot( impRay , up ) , dot( impRay , dir ) );
        float3 size  = float3( length( axes * right ) , length( axes * up ) , length( axes * dir ) );
        float2 slope = r.xy / r.z;
        float2 scale = IMPOSTER_FILL * .5 / ( size.xy * n );
        float2 uv0   = ( cell + .5 ) / n + ( p.xy - slope * p.z ) * scale;   // where it crosses the middle
        float2 duv   = slope * size.z * scale;                              // and how far that slides per depth
        float2 dx    = ddx( uv0 );
        float2 dy    = ddy( uv0 );
        float  most  = max( length( dx ) , length( dy ) ) * n * 4;           // far away , stop at 4 texels a picture : smaller mips mix neighbours
        dx          /= max( most , 1 );
        dy          /= max( most , 1 );
        float2 lo    = ( cell + .5 / 64 ) / n;
        float2 hi    = ( cell + 1 - .5 / 64 ) / n;

        float  z  = 0;
        float2 uv = clamp( uv0 , lo , hi );
        for ( int s = 0; s < IMPOSTER_STEPS; s++ )
        {
            z  = tex2Dgrad( _ImposterNormal , uv , dx , dy ).a * 2 - 1;
            uv = clamp( uv0 + duv * z , lo , hi );
        }

        color[i]  = tex2Dgrad( _ImposterColor , uv , dx , dy );
        normal[i] = tex2Dgrad( _ImposterNormal , uv , dx , dy );
        #ifdef _IMPOSTER_EXTRA
            extra[i] = tex2Dgrad( _ImposterExtra , uv , dx , dy );
        #else
            extra[i] = 0;
        #endif
        t[i] = ( z * size.z - p.z ) / r.z;
        miss[i] = abs( normal[i].a * 2 - 1 - z ) * size.z;   // still moving = it slipped off an edge
    }

    // Blending the three evenly smears edges and fills in the gaps between leaves. So :
    // trust a picture less if its depth never settled ( the ray slipped past an edge in it ) ,
    // and where one sees a leaf and another sees past it , it's the leaf
    float body  = length( axes );
    float ray   = length( impRay );
    float first = 1e9;
    for ( int j = 0; j < 3; j++ )
    {
        miss[j] /= body;
        if ( color[j].a > .5 && impWeight[j] > .05 && miss[j] < .015 ) first = min( first , t[j] );
    }

    float3 c = 0 , nor = 0;
    float4 e = 0;
    float  d = 0 , solid = 0 , all = 1e-5 , sum = 1e-5;
    for ( int k = 0; k < 3; k++ )
    {
        float w    = impWeight[k] / ( 1 + 3000 * miss[k] * miss[k] );
        all       += w;
        w         *= color[k].a;
        solid     += w;

        float back = max( t[k] - first , 0 ) * ray / body;
        w         *= color[k].a / ( 1 + 3000 * back * back );
        c         += color[k].rgb * w;
        nor       += ( normal[k].rgb * 2 - 1 ) * w;
        e         += extra[k] * w;
        d         += t[k] * w;
        sum       += w;
    }

    ImposterHit hit;
    hit.alpha  = solid / all;
    hit.color  = c / sum;
    hit.normal = nor / sum;
    hit.extra  = e / sum;
    hit.t      = d / sum;
    return hit;
}

ImposterHit ImposterFrag( float3 impPos , float3 impRay , float4 impCell , float3 impWeight )
{
    ImposterHit hit = ImposterLook( impPos , impRay , impCell , impWeight );
    clip( hit.alpha - _ImposterClipNow );
    return hit;
}

// for SV_Depth : so imposters go into each other and into the ground where the real plant does
float ImposterDepth( float4 clipPos )
{
    float z = clipPos.z / clipPos.w;
    #if defined( SHADER_API_GLCORE ) || defined( SHADER_API_GLES ) || defined( SHADER_API_GLES3 )
        z = z * .5 + .5;
    #endif
    return z;
}

#endif
