#if BUILD_CAPTURE || UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using UnityEngine;

/*
 *
 * BIRDCAPTURE'S SOUND. Sits on the game's AudioListener while recording and writes what it hears ( the
 * final mix , as raw 32 bit float samples ) to a file , on its own thread so the audio thread never
 * waits on the disk. BirdCapture puts it into the video when the recording stops.
 *
 */
public class BirdCaptureAudio : MonoBehaviour
{
    public int channels   { get; private set; } = 2;
    public int sampleRate { get; private set; } = 48000;

    BlockingCollection<float[]> queue;
    Thread                      writer;


    public void Begin( string path )
    {
        End();

        sampleRate = AudioSettings.outputSampleRate;

        var q = queue = new BlockingCollection<float[]>();
        writer = new Thread( () => {
            using var file = File.Create( path );
            byte[] bytes = new byte[0];

            foreach ( var samples in q.GetConsumingEnumerable() ) {
                if ( bytes.Length != samples.Length * 4 ) bytes = new byte[samples.Length * 4];
                Buffer.BlockCopy( samples , 0 , bytes , 0 , bytes.Length );
                file.Write( bytes , 0 , bytes.Length );
            }
        } ) { IsBackground = true , Name = "BirdCapture audio" };
        writer.Start();
    }


    public void End()
    {
        var q = queue;
        queue = null;
        q?.CompleteAdding();
        writer?.Join( 3000 );
        writer = null;
    }


    // the audio thread
    void OnAudioFilterRead( float[] data , int channels )
    {
        var q = queue;
        if ( q == null || q.IsAddingCompleted ) return;

        this.channels = channels;

        try { q.Add( (float[])data.Clone() ); }
        catch ( InvalidOperationException ) { } // stopped this instant
    }


    void OnDestroy() => End();
}
#endif
