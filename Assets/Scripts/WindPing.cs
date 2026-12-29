using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WrenUtils;

/*

    Pinging shows you the wind : a ring goes out from you , and as it passes , arrows pop up on a grid
    and swing round to the way the wind's blowing there

    It's the box grid from Wind.cs / windGrid.compute , but the wind it looks up is all of it :
    painted wind ( the ground's and the layers' ) + wind zones + wind tunnels + the lift off the ground

    WrenInterfaceUtils.OnPing starts it . Costs nothing when there's no ping going .

*/
public class WindPing : MonoBehaviour
{

    [Header( "The ring" )]
    public float ringSpeed = 190;
    [Tooltip( "How far it goes" )]
    public float range = 300;
    public bool showRing = true;

    [Header( "The grid" )]
    [Tooltip( "Space between arrows . Half of it is 8 x the arrows" )]
    public float cellSize = 30;
    [Tooltip( "Layers of arrows above you , and below you" )]
    public int layers = 3;

    [Header( "The arrows" )]
    [Tooltip( "Seconds each one stays up after the ring gets to it" )]
    public float life = 1.15f;
    [Tooltip( "Seconds to swing round from the ring's direction to the wind's" )]
    public float swing = .32f;
    [Tooltip( "How fast they float along with the wind" )]
    public float drift = 9;
    [Tooltip( "Size next to you" )]
    public float nearSize = 7;
    [Tooltip( "Size at the edge of the range ( bigger , so you can still read them )" )]
    public float farSize = 21;
    [Tooltip( "No arrows for anything weaker than this ( 1 = a push of 10 )" )]
    public float minWind = .04f;
    [Range( 0 , 1 )] public float darkEdge = .62f;

    [Header( "Which wind" )]
    public bool paintedWind = true;
    public bool windZones = true;
    public bool windTunnels = true;
    public bool groundLift = true;


    // painted wind is in units of 10 : what paintedWindForceMultiplier is meant to be
    const float forceToWind = .1f;

    const int maxPings = 3; // at once
    const int tunnelPoints = 64;
    const int tunnelForces = 17;
    const int ringSegments = 160;

    struct Pulse
    {
        public Vector3 pos;
        public Vector3 vel;
        public float   time;
    }

    struct TunnelPoint
    {
        public Vector3 pos;
        public Vector3 dir;
        public float   width;
        public float   spacing;
    }

    readonly List<Pulse> pulses = new List<Pulse>();

    ComputeShader compute;
    Material      arrowMaterial;
    Material      ringMaterial;

    ComputeBuffer arrows;
    ComputeBuffer args;
    ComputeBuffer zones;
    ComputeBuffer tunnelPointBuffer;
    ComputeBuffer tunnelForceBuffer;
    int           tunnelCount;

    WrenUtils.WindZone.GPUData[] zoneData = new WrenUtils.WindZone.GPUData[1];
    MaterialPropertyBlock        mpb;
    MaterialPropertyBlock        ring;


    public void Ping()
    {
        if ( !isActiveAndEnabled || God.wren == null || !SystemInfo.supportsComputeShaders ) return;

        // the ring has to be able to outrun you
        var vel = Vector3.ClampMagnitude( God.wren.physics.rb.velocity , ringSpeed * .8f );

        if ( pulses.Count == maxPings ) pulses.RemoveAt( 0 );
        pulses.Add( new Pulse { pos = God.wren.transform.position , vel = vel , time = 0 } );

        FindTunnels();
    }


    void LateUpdate()
    {
        if ( pulses.Count == 0 ) return;

        for ( int i = pulses.Count - 1; i >= 0; i-- ) {
            var p = pulses[i];
            p.time += Time.deltaTime;
            pulses[i] = p;
            if ( p.time > range / ringSpeed + life ) pulses.RemoveAt( i );
        }

        if ( pulses.Count == 0 || God.wren == null ) return;

        int cellsXZ = Mathf.CeilToInt( range * 1.15f / cellSize ) * 2 + 1;
        int cellsY  = Mathf.Max( layers , 0 ) * 2 + 1;

        MakeBuffers( cellsXZ * cellsXZ * cellsY );
        FillGrid( cellsXZ , cellsY );
        Draw();
    }


    void FillGrid( int cellsXZ , int cellsY )
    {
        bool onIsland = God.hasIslandData && God.islandData != null && God.terrainData != null;

        // ( a texture always has to be there , even if it isn't used )
        compute.SetInt( "_OnIsland" , onIsland ? 1 : 0 );
        compute.SetTexture( 0 , "_WindMap" , onIsland && God.islandData.windMap != null ? God.islandData.windMap : Texture2D.blackTexture );
        compute.SetTexture( 0 , "_HeightMap" , onIsland ? (Texture)God.terrainData.heightmapTexture : Texture2D.blackTexture );
        compute.SetVector( "_MapSize" , onIsland ? God.terrainData.size : Vector3.one );
        compute.SetVector( "_MapOffset" , God.terrainOffset );

        compute.SetFloat( "_Painted" , paintedWind && onIsland && God.islandData.windMap != null ? 1 : 0 );
        compute.SetFloat( "_GroundLift" , groundLift ? God.wren.physics.closestForce * forceToWind : 0 );
        compute.SetFloat( "_FurthestHeight" , God.wren.physics.furthestHeight );

        WindLayers.Bind( compute , 0 , paintedWind && onIsland ? God.islandData.windLayers : null );

        FillZones();
        compute.SetBuffer( 0 , "_TunnelPoints" , tunnelPointBuffer );
        compute.SetBuffer( 0 , "_TunnelForces" , tunnelForceBuffer );
        compute.SetInt( "_TunnelCount" , windTunnels ? tunnelCount : 0 );
        compute.SetInt( "_TunnelPointCount" , tunnelPoints );
        compute.SetInt( "_TunnelForceCount" , tunnelForces );

        compute.SetInt( "_CellsXZ" , cellsXZ );
        compute.SetInt( "_CellsY" , cellsY );
        compute.SetFloat( "_CellSize" , cellSize );
        compute.SetFloat( "_RingSpeed" , ringSpeed );
        compute.SetFloat( "_Range" , range );
        compute.SetFloat( "_Life" , life );
        compute.SetFloat( "_Swing" , Mathf.Max( swing , .001f ) );
        compute.SetFloat( "_Drift" , drift );
        compute.SetFloat( "_MinWind" , minWind );

        arrows.SetCounterValue( 0 );
        compute.SetBuffer( 0 , "_Arrows" , arrows );

        int groups = Mathf.CeilToInt( cellsXZ * cellsXZ * cellsY / 64f );

        foreach ( var p in pulses ) {
            compute.SetVector( "_PingPos" , p.pos );
            compute.SetVector( "_PingVel" , p.vel );
            compute.SetFloat( "_PingTime" , p.time );
            compute.Dispatch( 0 , groups , 1 , 1 );
        }

        // only draw the ones that are up
        ComputeBuffer.CopyCount( arrows , args , sizeof( uint ) );
    }


    void Draw()
    {
        var bounds = new Bounds( God.wren.transform.position , Vector3.one * range * 4 );
        int layer  = LayerMask.NameToLayer( "Debug" ); // ( same as the ping's pointers )

        mpb.SetBuffer( "_Arrows" , arrows );
        mpb.SetFloat( "_NearSize" , nearSize );
        mpb.SetFloat( "_FarSize" , farSize );
        mpb.SetFloat( "_Range" , range );
        mpb.SetFloat( "_DarkEdge" , darkEdge );

        Graphics.DrawProceduralIndirect( arrowMaterial , bounds , MeshTopology.Triangles , args , 0 , null , mpb , ShadowCastingMode.Off , false , layer );

        if ( !showRing ) return;

        foreach ( var p in pulses ) {
            float radius = p.time * ringSpeed;
            if ( radius > range ) continue;

            ring.SetVector( "_Centre" , p.pos + p.vel * p.time );
            ring.SetFloat( "_Radius" , radius );
            ring.SetFloat( "_Fade" , 1 - Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( .55f , 1 , radius / range ) ) );
            ring.SetInt( "_Segments" , ringSegments );

            Graphics.DrawProcedural( ringMaterial , bounds , MeshTopology.Triangles , ringSegments * 6 , 1 , null , ring , ShadowCastingMode.Off , false , layer );
        }
    }


    void MakeBuffers( int cells )
    {
        if ( compute == null ) {
            compute       = Instantiate( Resources.Load<ComputeShader>( "Shaders/Compute/windPing" ) );
            arrowMaterial = new Material( Resources.Load<Shader>( "Shaders/Special/windPingArrow" ) );
            ringMaterial  = new Material( Resources.Load<Shader>( "Shaders/Special/windPingRing" ) );
            mpb           = new MaterialPropertyBlock();
            ring          = new MaterialPropertyBlock();
        }

        if ( arrows == null || arrows.count != cells * maxPings ) {
            arrows?.Release();
            arrows = new ComputeBuffer( cells * maxPings , 10 * sizeof( float ) , ComputeBufferType.Append );
        }

        if ( args == null ) {
            args = new ComputeBuffer( 1 , 4 * sizeof( uint ) , ComputeBufferType.IndirectArguments );
            args.SetData( new uint[] { 6 , 0 , 0 , 0 } );
        }
    }


    // same as BindWindPaintInfo , but in how hard they push you and not how fast they blow the particles
    void FillZones()
    {
        var all = WrenUtils.WindZone.all;
        int n   = Mathf.Max( all.Count , 1 );

        if ( zones == null || zones.count != n ) {
            zones?.Release();
            zones    = new ComputeBuffer( n , 20 * sizeof( float ) );
            zoneData = new WrenUtils.WindZone.GPUData[n];
        }

        for ( int i = 0; i < all.Count; i++ ) {
            var     data = all[i].GetGPUData();
            Vector3 wind = all[i].WindDirection * all[i].windPower * forceToWind;
            data.wind   = new Vector4( wind.x , wind.y , wind.z , data.wind.w );
            zoneData[i] = data;
        }

        zones.SetData( zoneData );
        compute.SetBuffer( 0 , "_Zones" , zones );
        compute.SetInt( "_ZoneCount" , windZones ? all.Count : 0 );
    }


    // every tunnel's curve as a line of points , and its forces from outside edge to centre
    void FindTunnels()
    {
        var found = new List<WindTunnel>();
        foreach ( var t in FindObjectsByType<WindTunnel>( FindObjectsSortMode.None ) ) {
            var c = t.curve != null ? t.curve : t.GetComponent<MagicCurve.Curve>();
            if ( c != null && c.bakedPoints != null && c.bakedPoints.Length > 1 ) found.Add( t );
        }

        tunnelCount = found.Count;

        var points = new TunnelPoint[Mathf.Max( tunnelCount , 1 ) * tunnelPoints];
        var forces = new Vector4[Mathf.Max( tunnelCount , 1 ) * tunnelForces];

        for ( int i = 0; i < tunnelCount; i++ ) {
            var t = found[i];
            var c = t.curve != null ? t.curve : t.GetComponent<MagicCurve.Curve>();

            for ( int j = 0; j < tunnelPoints; j++ ) {
                int id   = Mathf.RoundToInt( j / ( tunnelPoints - 1f ) * ( c.bakedPoints.Length - 1 ) );
                int next = Mathf.RoundToInt( ( j == tunnelPoints - 1 ? j - 1 : j + 1 ) / ( tunnelPoints - 1f ) * ( c.bakedPoints.Length - 1 ) );
                points[i * tunnelPoints + j] = new TunnelPoint {
                    pos     = c.bakedPoints[id] ,
                    dir     = c.bakedDirections[id].normalized ,
                    width   = Mathf.Max( c.bakedWidths[id] , .001f ) ,
                    spacing = Vector3.Distance( c.bakedPoints[id] , c.bakedPoints[next] ) + .001f
                };
            }

            for ( int j = 0; j < tunnelForces; j++ ) {
                float v = j / ( tunnelForces - 1f ) * 2 - 1;
                Vector3 wind = t.WindAcross( v );
                forces[i * tunnelForces + j] = new Vector4(
                    wind.x * forceToWind ,
                    wind.y * forceToWind ,
                    Mathf.Max( wind.z , .001f ) , 0 );
            }
        }

        if ( tunnelPointBuffer == null || tunnelPointBuffer.count != points.Length ) {
            tunnelPointBuffer?.Release();
            tunnelForceBuffer?.Release();
            tunnelPointBuffer = new ComputeBuffer( points.Length , 8 * sizeof( float ) );
            tunnelForceBuffer = new ComputeBuffer( forces.Length , 4 * sizeof( float ) );
        }

        tunnelPointBuffer.SetData( points );
        tunnelForceBuffer.SetData( forces );
    }


    void OnDisable()
    {
        pulses.Clear();

        arrows?.Release();
        args?.Release();
        zones?.Release();
        tunnelPointBuffer?.Release();
        tunnelForceBuffer?.Release();
        arrows = args = zones = tunnelPointBuffer = tunnelForceBuffer = null;
    }

    void OnDestroy()
    {
        if ( compute != null ) Destroy( compute );
        if ( arrowMaterial != null ) Destroy( arrowMaterial );
        if ( ringMaterial != null ) Destroy( ringMaterial );
    }

}
