using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
#endif

/*
 *
 * Unity Recorder, one recorder per shot, all in one session so every file starts and stops
 * on the same frame.
 *
 * CONSTANT frame rate, on purpose. Recorder then sets Time.captureFramerate, which tells
 * the game every frame took exactly 1/60th of a second no matter how long it really took.
 * That is the whole trick that lets the replay render five huge angles at four frames a
 * second and still come out as a smooth 60 fps video.
 *
 * Editor only : Recorder is an editor tool. In a build this class does nothing.
 *
 */
public class CaptureRecorderBridge
{
    public struct Output
    {
        public RenderTexture texture;
        public string        path; // no extension
        public bool          mp4;
        public bool          png;
    }

#if UNITY_EDITOR
    RecorderController         controller;
    RecorderControllerSettings settings;
    readonly List<RecorderSettings> made = new List<RecorderSettings>();
#endif

    public bool Running { get; private set; }


    public bool Begin( List<Output> outputs , float frameRate , bool flip , float mbps , out string problem )
    {
        problem = null;

#if UNITY_EDITOR
        settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        settings.SetRecordModeToManual();
        settings.FrameRate         = frameRate;
        settings.FrameRatePlayback = FrameRatePlayback.Constant;
        settings.CapFrameRate      = false; // as fast as it can, there is no reason to wait
        settings.ExitPlayMode      = false;

        int count = 0;

        foreach ( var o in outputs ) {
            if ( o.mp4 ) {
                if ( o.texture.width > 4096 || o.texture.height > 4096 ) {
                    Debug.LogWarning( "[Capture] " + o.path + " is " + o.texture.width + "x" + o.texture.height +
                                      ", bigger than MP4 allows (4096). Skipping the MP4 for it, turn on PNG frames to get it." );
                } else {
                    var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
                    movie.name    = System.IO.Path.GetFileName( o.path );
                    movie.Enabled = true;

                    // Unity's 'High' preset is a streaming bitrate. Feathers, grass and water
                    // are fine detail that moves every frame, so give it a lot more.
                    // about 0.3 bits per pixel per frame : ~37 Mbps for 1080p60
                    float rate = mbps > 0f
                            ? mbps
                            : o.texture.width * (float)o.texture.height * frameRate * .3f / 1000000f;
                    rate = Mathf.Clamp( rate , 4f , 200f );

                    movie.EncoderSettings = new CoreEncoderSettings
                    {
                        Codec           = CoreEncoderSettings.OutputCodec.MP4,
                        EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom,
                        TargetBitRate   = rate,
                        GopSize         = (uint)Mathf.Max( 1 , Mathf.RoundToInt( frameRate ) ),
                        EncodingProfile = CoreEncoderSettings.H264EncodingProfile.High,
                    };

                    movie.ImageInputSettings = new RenderTextureInputSettings
                    {
                        RenderTexture   = o.texture,
                        FlipFinalOutput = flip,
                    };

                    movie.CaptureAlpha                     = false;
                    movie.AudioInputSettings.PreserveAudio = false; // the replay has no real audio
                    movie.OutputFile                       = o.path;

                    settings.AddRecorderSettings( movie );
                    made.Add( movie );
                    count++;
                }
            }

            if ( o.png ) {
                var image = ScriptableObject.CreateInstance<ImageRecorderSettings>();
                image.name         = System.IO.Path.GetFileName( o.path ) + " frames";
                image.Enabled      = true;
                image.OutputFormat = ImageRecorderSettings.ImageRecorderOutputFormat.PNG;
                image.CaptureAlpha = false;

                image.imageInputSettings = new RenderTextureInputSettings
                {
                    RenderTexture   = o.texture,
                    FlipFinalOutput = flip,
                };

                image.OutputFile = o.path + "/frame_" + DefaultWildcard.Frame;

                settings.AddRecorderSettings( image );
                made.Add( image );
                count++;
            }
        }

        if ( count == 0 ) {
            problem = "Nothing to record: no enabled video shots, or MP4 and PNG are both off.";
            Release();
            return false;
        }

        controller = new RecorderController( settings );
        controller.PrepareRecording();

        if ( controller.StartRecording() == false ) {
            problem = "Unity Recorder refused to start. The console says why.";
            controller = null;
            Release();
            return false;
        }

        Running = true;
        return true;
#else
        problem = "Recording files needs the editor (Unity Recorder).";
        return false;
#endif
    }


    public void End()
    {
#if UNITY_EDITOR
        if ( controller != null ) {
            // synchronous, and it is what closes the mp4. a take that never gets here is a
            // file no player will open
            controller.StopRecording();
            controller = null;
        }

        Release();
#endif
        Running = false;
    }


    void Release()
    {
#if UNITY_EDITOR
        foreach ( var m in made ) {
            if ( m != null ) Object.DestroyImmediate( m );
        }

        made.Clear();

        if ( settings != null ) {
            Object.DestroyImmediate( settings );
            settings = null;
        }
#endif
    }
}
