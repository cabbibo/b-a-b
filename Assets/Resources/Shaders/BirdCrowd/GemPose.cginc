#ifndef GEM_POSE
#define GEM_POSE

// Where each crystal of a crystal bird is , written down by CrystalCrowdShape: 24 times through a beat , then gliding , then sitting.
// Three numbers each: its root , which way it points , which way is its top. The corners of a crystal never move against each other.
StructuredBuffer<float4> _GemPose;
int _GemMany;

struct GemHeld { float3 o , d , u; };

GemHeld GemAt( int frame , int which )
{
    int i = ( frame * _GemMany + which ) * 3;
    GemHeld g; g.o = _GemPose[i].xyz; g.d = _GemPose[i + 1].xyz; g.u = _GemPose[i + 2].xyz;
    return g;
}
GemHeld GemMix( GemHeld a , GemHeld b , float k )
{
    a.o = lerp( a.o , b.o , k ); a.d = lerp( a.d , b.d , k ); a.u = lerp( a.u , b.u , k );
    return a;
}
float3 GemCorner( GemHeld g , float3 v )
{
    float3 z = normalize( g.d + float3( 0 , 0 , 1e-6 ) ) , y = normalize( g.u - z * dot( g.u , z ) + float3( 0 , 1e-6 , 0 ) ) , x = cross( y , z );
    return g.o + x * v.x + y * v.y + z * v.z;
}
#endif
