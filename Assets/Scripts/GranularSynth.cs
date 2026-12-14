using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GranularSynth : MonoBehaviour
{
    public AudioClip[] clips;
    public bool        testPlay;

    private int[]     sampleLengths;
    private float[][] samples;


    private double sampleRate = 0.0F;
    private bool   running    = false;


    // made here, not just in OnEnable : the audio thread can call OnAudioFilterRead before OnEnable has run
    private List<Grain> grains = new List<Grain>();

    private void OnEnable()
    {

//        print( "hi" );
        samples = new float[clips.Length][];
        sampleLengths = new int[clips.Length];

        for ( int i = 0; i < clips.Length; i++ ) {
            // GetData only works on loaded clips ( "Preload Audio Data" off = silent grains otherwise )
            clips[i].LoadAudioData();

            sampleLengths[i] = clips[i].samples;
            samples[i] = new float[clips[i].samples * clips[i].channels];
            clips[i].GetData( samples[i] , 0 );

        }

        GetComponent<AudioSource>().Play();

        sampleRate = AudioSettings.outputSampleRate;

        running = true;
        // positionInGrain = 0;

        grains = new List<Grain>();
        tmpGrains = new List<Grain>();


        lastGrainTime = Time.time;

    }


    // Start is called before the first frame update
    private void Start()
    {

    }


    public float lastGrainTime;

    public float timeBetweenGrains = 1;

    public int numGrains;

    public int maxGrains = 30;

    public bool newGrains = false;

    // Update is called once per frame
    private void Update()
    {

        if ( grains != null ) {
            numGrains = grains.Count;


            if ( testPlay ) {
                if ( Time.time - lastGrainTime > timeBetweenGrains ) {
                    lastGrainTime = Time.time;
                    NewGrain();
                }
            }


            lock (grains) {
                for ( int i = 0; i < tmpGrains.Count; i++ ) {
                    for ( int j = 0; j < grains.Count; j++ ) {
                        if ( tmpGrains[i].id == grains[j].id ) {
                            grains[j] = tmpGrains[i];
                        }
                    }
                }
            }

            newGrains = true;


            for ( int i = grains.Count - 1; i >= 0; i-- ) {
                if ( grains[i].active == 0 ) {
                    //                    print("REMOVING");
                    grains.RemoveAt( i );
                }
            }


            tmpGrains = new List<Grain>( grains );
        }

    }


    public struct Grain
    {
        public int   startPositionInSample;
        public float currentPositionInSample;

        public int   fPositionInSample;
        public float playbackSpeed;
        public float loudness;

        public int totalNumberOfSamples;
        public int active;
        public int id;

        public int   clipID;
        public float leftRightBlend;


        private Grain( int startPositionInSample , int currentPositionInSample , int fPositionInSample , float playbackSpeed ,
            int totalNumberOfSamples , float loudness , float leftRightBlend )
        {
            this.startPositionInSample = startPositionInSample;
            this.currentPositionInSample = 0;
            this.fPositionInSample = fPositionInSample;
            this.playbackSpeed = playbackSpeed;
            this.totalNumberOfSamples = totalNumberOfSamples;
            active = 1;
            id = Random.Range( 0 , 100000000 );
            this.loudness = loudness;
            clipID = 0;
            this.leftRightBlend = leftRightBlend;
        }
    }


    public void NewGrain()
    {
        if ( grains.Count >= maxGrains ) {
            return;
        }

        var g = new Grain();
        g.clipID = 0;
        g.startPositionInSample = 0;
        g.currentPositionInSample = 0;
        g.playbackSpeed = 1;
        ; //.Range(.4f, 2.1f);
        g.totalNumberOfSamples = sampleLengths[g.clipID] / 2;
        g.active = 1;
        g.loudness = 1;
        g.id = Random.Range( 0 , 100000000 );
        g.leftRightBlend = .5f;
        grains.Add( g );

    }

    public void NewGrain( float length , float speed , float loudness , int clipID )
    {

        if ( grains.Count >= maxGrains ) {
            return;
        }

        var g = new Grain();
        g.clipID = clipID;
        g.startPositionInSample = Random.Range( 0 , sampleLengths[g.clipID] );
        g.currentPositionInSample = 0;
        g.playbackSpeed = speed;
        g.totalNumberOfSamples = (int)((float)sampleLengths[g.clipID] * length);
        g.active = 1;
        g.loudness = loudness;
        g.id = Random.Range( 0 , 100000000 );
        g.leftRightBlend = .5f;
        grains.Add( g );


    }


    public void NewGrain( float length , float speed , float loudness , float positionInSample , int clipID )
    {

        if ( grains.Count >= maxGrains ) {
            return;
        }


        var g = new Grain();
        g.clipID = clipID;
        g.totalNumberOfSamples = (int)((float)sampleRate * length);
        g.startPositionInSample = (int)(positionInSample * (float)(sampleLengths[g.clipID] - g.totalNumberOfSamples));
        g.currentPositionInSample = 0;
        g.playbackSpeed = speed;
        g.active = 1;
        g.loudness = loudness;
        g.id = Random.Range( 0 , 100000000 );
        g.leftRightBlend = .5f;
        grains.Add( g );

    }


    public void NewGrain( float length , float speed , float loudness , float positionInSample , int clipID , float leftRightBlend )
    {

        //        print( grains );

        if ( grains.Count >= maxGrains ) {
            return;
        }


        var g = new Grain();
        g.clipID = clipID;
        g.totalNumberOfSamples = (int)((float)sampleRate * length);
        g.startPositionInSample = (int)(positionInSample * (float)(sampleLengths[g.clipID] - g.totalNumberOfSamples));
        //        print(g.startPositionInSample);
        g.currentPositionInSample = 0;
        g.playbackSpeed = speed;
        g.active = 1;
        g.loudness = loudness;
        g.id = Random.Range( 0 , 100000000 );
        g.leftRightBlend = leftRightBlend;
        grains.Add( g );

    }


    // private int         positionInGrain;
    private List<Grain> tmpGrains = new List<Grain>();


    private float sample1;
    private float sample2;
    private float fSample;
    private int   fPositionInSampleCeil;
    private int   fPositionInSampleFloor;

    private float fPositionInSample;
    private float nInSample;
    private float env;
    private float lerpVal;
    private Grain g;

    public double sample;
    public int    dataLen;

    private void OnAudioFilterRead( float[] data , int channels )
    {
        // not set up yet ( or OnEnable failed loading the clips )
        if ( !running || tmpGrains == null || grains == null ) {
            return;
        }

        lock (tmpGrains) {
            lock (grains) {

                // copy in our new grains
                if ( newGrains == true ) {
                    tmpGrains = new List<Grain>( grains );
                    newGrains = false;
                }

                if ( !running ) {
                    return;
                }

                sample = AudioSettings.dspTime * sampleRate;
                dataLen = data.Length / channels;

                int n = 0;

                while (n < dataLen) {
                    for ( int i = 0; i < tmpGrains.Count; i++ ) {

                        g = tmpGrains[i];

                        // finished : Update takes it out, but not while the main thread's stuck ( loading ) . else it
                        // keeps going past its end, wrapping round the clip, its envelope growing
                        if ( g.active == 0 ) {
                            continue;
                        }

                        fPositionInSample = ((float)g.startPositionInSample + g.currentPositionInSample) %
                                            ((float)sampleLengths[g.clipID] / 2);
                        nInSample = (float)g.currentPositionInSample * 2 / (float)g.totalNumberOfSamples;


                        // quick in long fadeOut
                        env = Mathf.Min( nInSample * 10 , Mathf.Pow( 1 - nInSample , 2 ) );
                        env *= g.loudness;


                        //  if (i == 0) { print(nInSample); }
                        //env = Mathf.Clamp(1 - Mathf.Abs(nInSample - .5f) * 2, 0, g.loudness); ;


                        fPositionInSampleCeil = (int)Mathf.Ceil( fPositionInSample );
                        fPositionInSampleFloor = (int)Mathf.Ceil( fPositionInSample );

                        if ( fPositionInSampleCeil * 2 + 1 >= sampleLengths[g.clipID] ) {
                            fPositionInSampleCeil -= sampleLengths[g.clipID] / 2;
                            fPositionInSampleFloor -= sampleLengths[g.clipID] / 2;
                        }


                        lerpVal = fPositionInSample - (float)fPositionInSampleFloor;

                        sample1 = samples[g.clipID][2 * fPositionInSampleFloor];
                        sample2 = samples[g.clipID][2 * fPositionInSampleCeil];
                        fSample = sample1 + (sample2 - sample1) * lerpVal;

                        data[n * 2] += fSample * env * (1 - g.leftRightBlend) * 2;


                        sample1 = samples[g.clipID][2 * fPositionInSampleFloor + 1];
                        sample2 = samples[g.clipID][2 * fPositionInSampleCeil + 1];
                        fSample = sample1 + (sample2 - sample1) * lerpVal;

                        data[n * 2 + 1] += fSample * env * (g.leftRightBlend * 2);

                        g.currentPositionInSample += g.playbackSpeed;

                        if ( g.currentPositionInSample >= g.totalNumberOfSamples / 2 ) {
                            g.active = 0;
                        }

                        tmpGrains[i] = g;


                    }


                    data[n * 2] = Mathf.Clamp( data[n * 2] , -1 , 1 );
                    data[n * 2 + 1] = Mathf.Clamp( data[n * 2 + 1] , -1 , 1 );

                    n++;

                }
            }
        }

    }
}