using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;

// The meshes of one species, near to far. Every corner carries what it is ( see BirdBodyCore.cginc ) in
// its four texture coordinates; the ordinary vertex position is only a resting shape for bounds and previews.
// Submesh 0 is the body , submesh 1 is the wings.
public class BirdShape
{
    public Mesh[] levels;       // 0 = close up

    public static BirdShape Load( BirdSpeciesSO s )
    {
        if ( s.shape  != null ) return FromFile( s.shape.bytes , s.name );
        if ( s.myMesh != null ) return FromMesh( s.myMesh , s );
        return null;
    }

    public void Destroy()
    {
        if ( levels == null ) return;
        foreach ( Mesh m in levels ) if ( m != null ) LivingBirds.CrowdDrawer.Away( m );
        levels = null;
    }

    // ─── files made by Tools/BirdShapes/export.js ───

    private static BirdShape FromFile( byte[] packed , string name )
    {
        byte[] d;
        using ( var from = new MemoryStream( packed ) )
        using ( var zip  = new DeflateStream( from , CompressionMode.Decompress ) )
        using ( var to   = new MemoryStream() ) { zip.CopyTo( to ); d = to.ToArray(); }

        if ( d.Length < 12 || d[0] != 'B' || d[1] != 'I' || d[2] != 'R' || d[3] != 'D' || System.BitConverter.ToInt32( d , 4 ) != 1 ) {
            Debug.LogError( "[BirdShape] " + name + ": this isn't a bird shape file." );
            return null;
        }

        int count = System.BitConverter.ToInt32( d , 8 ) , at = 12 + count * 12;
        var shape = new BirdShape { levels = new Mesh[count] };

        for ( int l = 0; l < count; l++ ) {
            int n    = System.BitConverter.ToInt32( d , 12 + l * 12 );
            int body = System.BitConverter.ToInt32( d , 16 + l * 12 );
            int wing = System.BitConverter.ToInt32( d , 20 + l * 12 );

            var uv = new[] { new Vector4[n] , new Vector4[n] , new Vector4[n] , new Vector4[n] };
            for ( int k = 0; k < 16; k++ ) {
                Vector4[] to = uv[k / 4];
                bool isUV = k == 12 || k == 13;
                for ( int i = 0; i < n; i++ , at += 2 ) {
                    ushort h = (ushort)( d[at] | d[at + 1] << 8 );
                    to[i][k % 4] = isUV ? h / 65535f : Mathf.HalfToFloat( h );
                }
            }
            var tint = new Color32[n];
            for ( int i = 0; i < n; i++ ) tint[i] = new Color32( d[at + i] , d[at + n + i] , d[at + n * 2 + i] , d[at + n * 3 + i] );
            at += n * 4;

            var bodyTris = Triangles( d , ref at , body );
            var wingTris = Triangles( d , ref at , wing );

            // the files go from far to near
            shape.levels[count - 1 - l] = Build( name + " " + l , uv , tint , bodyTris , wingTris );
        }
        return shape;
    }

    private static int[] Triangles( byte[] d , ref int at , int count )
    {
        var t = new int[count];
        for ( int i = 0; i < count; i++ , at += 2 ) t[i] = d[at] | d[at + 1] << 8;
        return t;
    }

    // ─── any mesh with its wings spread ───
    // Corners further out than the body become wing , the rest stay body. One level of detail.

    private static BirdShape FromMesh( Mesh src , BirdSpeciesSO s )
    {
        if ( !src.isReadable ) {
            Debug.LogError( "[BirdShape] " + src.name + ": tick Read/Write on the mesh's import settings." );
            return null;
        }
        Vector3[] p = src.vertices , nor = src.normals;
        Vector2[] uv = src.uv;
        Color[]   col = src.colors;
        Bounds b = src.bounds;
        float half = Mathf.Max( Mathf.Abs( b.min.x ) , Mathf.Abs( b.max.x ) );
        if ( half <= 0 ) return null;

        int n = p.Length;
        var o = new[] { new Vector4[n] , new Vector4[n] , new Vector4[n] , new Vector4[n] };
        var tint = new Color32[n];
        bool hasN = nor != null && nor.Length == n , hasUV = uv != null && uv.Length == n , hasC = col != null && col.Length == n;

        for ( int i = 0; i < n; i++ ) {
            Vector3 q = p[i] / half , m = hasN ? nor[i] : Vector3.up;
            float side = q.x < 0 ? -1 : 1 , out_ = Mathf.Abs( q.x ) - s.bodyHalfWidth;
            bool wing = out_ > 0;
            o[0][i] = new Vector4( wing ? 1 : 2 , wing ? side : 1 , 0 , 0 );
            o[1][i] = wing ? new Vector4( out_ , s.wing.shoulder.z - q.z , q.y - s.wing.shoulder.y , 0 )
                           : new Vector4( q.x , q.y , q.z , Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( s.standing.neck.y , s.standing.neck.z , q.z ) ) );
            o[2][i] = wing ? Vector4.zero : new Vector4( m.x , m.y , m.z , 0 );
            Vector2 t = hasUV ? uv[i] : Vector2.zero;
            o[3][i] = new Vector4( t.x , t.y , wing ? 0 : 1 , .5f );
            tint[i] = hasC ? (Color32)col[i] : new Color32( 255 , 255 , 255 , 255 );
        }

        var body = new List<int>(); var wings = new List<int>();
        for ( int sub = 0; sub < src.subMeshCount; sub++ ) {
            int[] t = src.GetTriangles( sub );
            for ( int i = 0; i + 2 < t.Length; i += 3 ) {
                bool w = o[0][t[i]].x == 1 && o[0][t[i + 1]].x == 1 && o[0][t[i + 2]].x == 1;
                ( w ? wings : body ).AddRange( new[] { t[i] , t[i + 1] , t[i + 2] } );
            }
        }
        return new BirdShape { levels = new[] { Build( src.name + " bird" , o , tint , body.ToArray() , wings.ToArray() ) } };
    }

    private static Mesh Build( string name , Vector4[][] uv , Color32[] tint , int[] body , int[] wing )
    {
        int n = tint.Length;
        var rest = new Vector3[n];
        for ( int i = 0; i < n; i++ ) {
            int kind = Mathf.RoundToInt( uv[0][i].x );
            Vector4 b = uv[1][i];
            if      ( kind == 2 ) rest[i] = b;
            else if ( kind == 1 ) rest[i] = new Vector3( b.x * uv[0][i].y , b.z , -b.y );
            else                  rest[i] = Vector3.zero;
        }
        var m = new Mesh { name = name , hideFlags = HideFlags.DontSave };
        m.indexFormat = n > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        m.vertices = rest;
        for ( int k = 0; k < 4; k++ ) m.SetUVs( k , uv[k] );
        m.colors32 = tint;
        m.subMeshCount = 2;
        m.SetTriangles( body , 0 , false );
        m.SetTriangles( wing , 1 , false );
        m.bounds = new Bounds( Vector3.zero , Vector3.one * 3f );       // wings up , wings down , either way it fits
        m.UploadMeshData( true );
        return m;
    }
}
