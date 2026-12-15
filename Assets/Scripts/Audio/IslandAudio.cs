using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using WrenUtils;

// Put one on each island.
//
// Doing an activity on this island : the island's music plays in sections. Each section is
// beginning ( once ) -> middle ( looped ) -> tail ( when the activity ends ), stitched together
// sample accurate with PlayScheduled. Later sections come in as the activity gets more complete.
//
// The rest of the time : every so often a random section's middle fades in ambiently,
// hangs around for a bit, then fades back out.
//
// Slides + activities can pick a section by name ( audioSection ) instead.
// Everything fades out while a cutscene / animated slide plays, or other audio does ( duckFor, Duck() ).
public class IslandAudio : MonoBehaviour
{
    [System.Serializable]
    public class Section
    {
        public string    name;
        public AudioClip beginning; // optional, plays once going into the section
        public AudioClip middle;    // the loop ( the "2nd cycle" files )
        public AudioClip tail;      // optional, plays when the activity ends in this section
    }

    public Section[] sections;

    public AudioMixerGroup mixerGroup; // optional

    [Header( "Activity" )]
    public float activityVolume = 1;

    [Header( "Ambient" )]
    public bool    ambient         = true;
    public float   ambientVolume   = .4f;
    public float   ambientFadeTime = 6;
    public Vector2 ambientGap      = new( 20 , 60 ); // seconds of quiet between ambient bits
    public Vector2 ambientLength   = new( 30 , 60 ); // seconds an ambient bit stays before fading out

    [Header( "Fade Out For" )]
    public bool          duckForAnimations = true; // cutscenes + animated slides ( unless the slide picked a section )
    public AudioSource[] duckFor;                  // other audio : fade out while any of these is playing
    public float         duckFadeTime = 1.5f;
    public float         duckedVolume = 0;

    // anything else can ask us to fade out : IslandAudio.Duck( this , true ) ... IslandAudio.Duck( this , false )
    static readonly HashSet<Object> duckers = new();

    public static void Duck( Object who , bool on )
    {
        if ( on ) duckers.Add( who ); else duckers.Remove( who );
    }

    [Header( "Debug" )]
    public int    currentSection;
    public string state;
    public float  loudness = 1; // 1 = normal, duckedVolume = faded out

    // activity music : two sources taking turns so the next clip can be scheduled while one plays
    AudioSource[] activitySources;
    int           nextSource;
    double        nextStartTime;
    bool          activityMusicOn;
    bool          ending;      // the tail is scheduled, we're done once it's over
    bool          sectionFresh; // next clip is the start of a section ( its beginning, if it has one )

    const double LookAhead = .5; // schedule the next clip this long before it's needed

    // ambient
    AudioSource ambientSource;
    float       ambientTarget;
    float       nextAmbientTime;
    float       ambientEndTime;
    float       ambientLevel; // the ambient fade ( before ducking )

    private void OnEnable()
    {
        activitySources = new[] { MakeSource() , MakeSource() };
        ambientSource = MakeSource();
        ambientSource.loop = true;

        activityMusicOn = false;
        nextAmbientTime = Time.time + Random.Range( ambientGap.x , ambientGap.y ) * .25f; // first one comes a bit sooner
    }

    private void OnDisable()
    {
        foreach (var s in activitySources) {
            if ( s != null ) Destroy( s );
        }

        if ( ambientSource != null ) Destroy( ambientSource );
    }

    AudioSource MakeSource()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0;
        s.outputAudioMixerGroup = mixerGroup;
        return s;
    }

    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "IslandAudio.Update" , "Audio" );
    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();
        if ( sections == null || sections.Length == 0 ) {
            return;
        }

        var activity = ActivityOnThisIsland();

        UpdateDuck();
        UpdateActivityMusic( TargetSection( activity ) );
        UpdateAmbient();

        foreach (var s in activitySources) {
            s.volume = activityVolume * loudness * GameAudio.Music;
        }

        state = activityMusicOn ? ( ending ? "activity tail" : "activity" ) : ( ambientSource.isPlaying ? "ambient" : "quiet" );
    }


    /*
        Activity music
    */

    // the activity we're doing, if it's one on this island
    Activity ActivityOnThisIsland()
    {
        var a = God.state.currentlyActiveActivity;

        if ( a != null && a.doingActivity && a.gameObject.scene == gameObject.scene ) {
            return a;
        }

        return null;
    }

    // the slide that's up, if it's one on this island
    Slide CurrentSlide()
    {
        var slides = God.cameraManager.slideManager;

        if ( slides != null && slides.inSlide && slides.currentSlide != null && slides.currentSlide.gameObject.scene == gameObject.scene ) {
            return slides.currentSlide;
        }

        return null;
    }

    // the section we want playing ( -1 = none ) :
    // a slide that picked one, else the activity's pick, else further through the activity = later section
    int TargetSection( Activity activity )
    {
        var slide = CurrentSlide();

        if ( slide != null && !string.IsNullOrEmpty( slide.audioSection ) ) {
            return SectionByName( slide.audioSection );
        }

        if ( activity == null ) {
            return -1;
        }

        if ( !string.IsNullOrEmpty( activity.audioSection ) ) {
            return SectionByName( activity.audioSection );
        }

        int s = Mathf.FloorToInt( activity.percentangeComplete * sections.Length );
        return Mathf.Clamp( s , 0 , sections.Length - 1 );
    }

    string missingName; // so we only warn once

    int SectionByName( string sectionName )
    {
        for ( int i = 0; i < sections.Length; i++ ) {
            if ( sections[i].name == sectionName ) return i;
        }

        if ( missingName != sectionName ) {
            missingName = sectionName;
            Debug.LogWarning( "[IslandAudio] no section called " + sectionName + " on " + name , this );
        }

        return -1;
    }

    void UpdateActivityMusic( int target )
    {
        double now = AudioSettings.dspTime;

        if ( !activityMusicOn ) {
            if ( target < 0 ) {
                return;
            }

            // starting up : from the section we're at, right away
            activityMusicOn = true;
            ending = false;
            sectionFresh = true;
            currentSection = target;
            nextStartTime = now + .1;
        }

        if ( now < nextStartTime - LookAhead ) {
            return;
        }

        // the tail has finished : back to ambient
        if ( ending ) {
            activityMusicOn = false;
            nextAmbientTime = Time.time + Random.Range( ambientGap.x , ambientGap.y );
            return;
        }

        var clip = NextActivityClip( target );

        if ( clip == null ) {
            activityMusicOn = false;
            return;
        }

        var source = activitySources[nextSource];
        nextSource = 1 - nextSource;

        source.clip = clip;
        source.volume = activityVolume * loudness * GameAudio.Music;
        source.PlayScheduled( nextStartTime );

        nextStartTime += (double)clip.samples / clip.frequency;
    }

    AudioClip NextActivityClip( int target )
    {
        // activity's over ( and no slide wants music ) : the tail of wherever we got to
        if ( target < 0 ) {
            ending = true;
            return sections[currentSection].tail;
        }

        // moved on to a new section ( only switches at the end of a loop, so it stays in time )
        if ( target != currentSection ) {
            currentSection = target;
            sectionFresh = true;
        }

        var section = sections[currentSection];

        if ( sectionFresh ) {
            sectionFresh = false;

            if ( section.beginning != null ) {
                return section.beginning;
            }
        }

        return section.middle;
    }


    /*
        Ambient
    */

    void UpdateAmbient()
    {
        // activity music has the floor
        if ( activityMusicOn || !ambient ) {
            ambientTarget = 0;
        } else if ( !ambientSource.isPlaying ) {
            if ( Time.time > nextAmbientTime ) {
                StartAmbient();
            }
        } else if ( Time.time > ambientEndTime ) {
            ambientTarget = 0;
        }

        float speed = Mathf.Max( ambientVolume , .01f ) / Mathf.Max( ambientFadeTime , .01f );
        ambientLevel = Mathf.MoveTowards( ambientLevel , ambientTarget , speed * Time.deltaTime );
        ambientSource.volume = ambientLevel * loudness * GameAudio.Music;

        // faded all the way out : stop, and wait a while before the next one
        if ( ambientSource.isPlaying && ambientTarget == 0 && ambientLevel <= 0 ) {
            ambientSource.Stop();
            nextAmbientTime = Time.time + Random.Range( ambientGap.x , ambientGap.y );
        }
    }

    void StartAmbient()
    {
        var section = sections[Random.Range( 0 , sections.Length )];

        if ( section.middle == null ) {
            nextAmbientTime = Time.time + 1; // try another one in a sec
            return;
        }

        ambientSource.clip = section.middle;
        ambientSource.volume = 0;
        ambientLevel = 0;
        ambientSource.time = Random.Range( 0 , section.middle.length * .5f ); // not always from the top
        ambientSource.Play();

        ambientTarget = ambientVolume;
        ambientEndTime = Time.time + ambientFadeTime + Random.Range( ambientLength.x , ambientLength.y );
    }


    /*
        Fading out for other things
    */

    void UpdateDuck()
    {
        duckers.RemoveWhere( d => d == null );

        bool duck = duckers.Count > 0 || ( duckForAnimations && AnimationPlaying() );

        if ( !duck && duckFor != null ) {
            foreach (var s in duckFor) {
                if ( s != null && s.isPlaying ) {
                    duck = true;
                    break;
                }
            }
        }

        loudness = Mathf.MoveTowards( loudness , duck ? duckedVolume : 1 , Time.deltaTime / Mathf.Max( .01f , duckFadeTime ) );
    }

    // a cutscene, or an animated slide's timeline playing ( a slide that picked a section keeps our music on )
    bool AnimationPlaying()
    {
        if ( God.instance.inCutScene ) {
            return true;
        }

        var slides = God.cameraManager.slideManager;

        return slides != null && slides.inSlide && slides.transitioning && slides.currentSlide != null &&
               slides.currentSlide.transitionType == Slide.TransitionType.animated &&
               string.IsNullOrEmpty( slides.currentSlide.audioSection );
    }
}
