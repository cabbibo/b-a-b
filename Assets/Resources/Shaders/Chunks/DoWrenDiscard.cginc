float sdCapsule( float3 p , float3 a , float3 b , float r )
{
    float3 pa = p - a, ba = b - a;
    float  h  = clamp( dot( pa , ba ) / dot( ba , ba ) , 0.0 , 1.0 );
    return length( pa - ba * h ) - r;
}

float3 _WrenPos;


void DoWrenDiscard( float3 worldPos )
{

    // Face normal from screen-space derivatives. Computed first (uniform control flow) so the
    // derivatives are valid. Its sign/handedness doesn't matter — we only compare signs below.
    float3 faceN = cross( ddx( worldPos ) , ddy( worldPos ) );

    // The surface is only "between" camera and wren if they sit on OPPOSITE sides of its plane.
    // Same side (e.g. ground the wren is standing on, wall the wren is in front of) -> keep it.
    float camSide  = dot( _WorldSpaceCameraPos - worldPos , faceN );
    float wrenSide = dot( _WrenPos            - worldPos , faceN );
    if ( camSide * wrenSide >= 0 )
    {
        return;
    }

    // Only carve geometry BETWEEN the camera and the wren (camera -> geometry -> wren).
    // If the geometry is BEHIND the wren (camera -> wren -> geometry), keep it: project the
    // fragment onto the camera->wren axis and bail when it's deeper than the wren.
    float3 toWren    = _WrenPos - _WorldSpaceCameraPos;        // camera -> wren
    float  wrenDist  = length( toWren );
    float3 viewDir   = toWren / max( wrenDist , 1e-4 );
    float  fragDepth = dot( worldPos - _WorldSpaceCameraPos , viewDir );
    if ( fragDepth >= wrenDist )
    {
        return;   // at or behind the wren — don't discard
    }


    float3 dir         = ( _WorldSpaceCameraPos - _WrenPos );
    float  capDistance = sdCapsule( worldPos , _WorldSpaceCameraPos , _WrenPos + normalize( dir ) * 2 , 1 );
    capDistance -= snoise( worldPos ) * .2;


    if ( capDistance < 0 )
    {
        discard;
    }
    else
    {
        //col *= saturate(capDistance * 10);
    }


}
