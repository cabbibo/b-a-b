/*

    On Mesh ( WrenSimulationController's On Mesh ) : the feathers put on a mesh's surface instead of the bird

        going on  : they explode out round the bird, then slowly lerp onto the mesh ( each its own spot )
        going off : they explode out from the mesh along its normals, then slowly lerp back to acting normally

    Worked out after the normal sim, so the sim carries on underneath and picks them up from wherever they are.
    Everything here's 0 unless the controller sets it : 0 = off, nothing changes

*/

StructuredBuffer<float3> _OnMeshPoints;   // the mesh's surface, local : position, normal, position, normal ...
int      _OnMeshCount;                    // how many points
float4x4 _OnMeshTransform;                // the mesh's local to world
float    _OnMeshActive;                   // 0 = none of this
float    _OnMeshToMesh;                   // 1 = going on to the mesh, 0 = going off it
float    _OnMeshExplode;                  // 0 - 1 , through the explosion out
float    _OnMeshReturn;                   // 0 - 1 , through the slow lerp after
float    _OnMeshDistance;                 // how far out they explode
float    _OnMeshNoise;                    // 0 - 1 , how much each one's distance and direction is its own
float    _OnMeshScale;                    // their size while on the mesh ( 1 = normal )
float    _OnMeshScaleBoost;               // extra size ( 0 = normal , 4 = 5x )
float    _OnMeshTowardBird;               // going off : how much they explode towards the bird ( 0 = straight out the normals )

void ApplyOnMesh( float featherID , float3 lockPos , float3 birdCenter ,
                  inout float3 fPos , inout float3 fFwd , inout float3 fUp , inout float3 fScale , inout float3 vel )
{
    if ( _OnMeshActive < .5 || _OnMeshCount <= 0 ) return;

    // its spot on the mesh
    uint i = ( uint )featherID % ( uint )_OnMeshCount;
    float3 mPos = mul( _OnMeshTransform , float4( _OnMeshPoints[i * 2] , 1 ) ).xyz;
    float3 mNor = normalize( mul( _OnMeshTransform , float4( _OnMeshPoints[i * 2 + 1] , 0 ) ).xyz );

    float3 rnd = float3( hash( featherID * 1.17 ) , hash( featherID * 3.71 ) , hash( featherID * 7.13 ) ) - .5;

    // lying flat on the surface , all pointing the same way along it ( the mesh's up , flattened onto it ; its
    // forward where that's straight out )
    float3 mUp  = mul( _OnMeshTransform , float4( 0 , 1 , 0 , 0 ) ).xyz;
    float3 mFwd = mUp - mNor * dot( mUp , mNor );
    if ( length( mFwd ) < .0001 * length( mUp ) ) {
        float3 mFwd2 = mul( _OnMeshTransform , float4( 0 , 0 , 1 , 0 ) ).xyz;
        mFwd = mFwd2 - mNor * dot( mFwd2 , mNor );
    }
    mFwd = normalize( mFwd + .00001 );

    // explosion fast then easing out ( slow at the end ) , the return eased both ends
    float e = 1 - pow( 1 - saturate( _OnMeshExplode ) , 3 );
    float r = smoothstep( 0 , 1 , saturate( _OnMeshReturn ) );

    // explode noise : each its own distance ( 0 - 2x at full ) , and pushed off its straight out direction
    float  dist = _OnMeshDistance * ( 1 + ( hash( featherID * 5.39 ) - .5 ) * 2 * _OnMeshNoise );
    float3 scatter = ( float3( hash( featherID * 2.53 ) , hash( featherID * 4.19 ) , hash( featherID * 6.67 ) ) - .5 ) * 2 * _OnMeshNoise;

    float3 target;
    float w;      // how much it's taken over from the sim
    float face;   // how much it faces the mesh's way

    if ( _OnMeshToMesh > .5 ) {
        // out round the bird , then onto the mesh
        float3 outDir = normalize( normalize( lockPos - birdCenter + rnd * .5 + .0001 ) + scatter + .0001 );
        target = lerp( lockPos + outDir * dist * e , mPos , r );
        w = e;
        face = w * r;
    } else {
        // out along the mesh's normals ( bent towards the bird ) , then the sim takes them back
        float3 toBird = normalize( birdCenter - mPos + .0001 );
        float3 outDir = normalize( mNor + scatter + toBird * _OnMeshTowardBird + .0001 );
        target = mPos + outDir * dist * e;
        w = 1 - r;
        face = w * ( 1 - e );
    }

    fPos = lerp( fPos , target , w );
    fFwd = normalize( lerp( fFwd , mFwd , face ) + .00001 );
    fUp  = normalize( lerp( fUp , mNor , face ) + .00001 );
    fScale *= lerp( 1 , _OnMeshScale , face ); // ( as much as it's on the mesh )
    fScale *= 1 + _OnMeshScaleBoost;

    // ( no speed built up while it's held )
    vel *= 1 - w;
}
