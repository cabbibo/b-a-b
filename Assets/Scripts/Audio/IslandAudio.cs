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

    [Header( "Debug" )]
    public int    currentSection;
    public string state;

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

    private void Update()
    {
        if ( sections == null || sections.Length == 0 ) {
            return;
        }

        var activity = ActivityOnThisIsland();

        UpdateActivityMusic( activity );
        UpdateAmbient();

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

    // further through the activity = later section
    int TargetSection( Activity activity )
    {
        int s = Mathf.FloorToInt( activity.percentangeComplete * sections.Length );
        return Mathf.Clamp( s , 0 , sections.Length - 1 );
    }

    void UpdateActivityMusic( Activity activity )
    {
        double now = AudioSettings.dspTime;

        if ( !activityMusicOn ) {
            if ( activity == null ) {
                return;
            }

            // starting up : from the section we're at, right away
            activityMusicOn = true;
            ending = false;
            sectionFresh = true;
            currentSection = TargetSection( activity );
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

        var clip = NextActivityClip( activity );

        if ( clip == null ) {
            activityMusicOn = false;
            return;
        }

        var source = activitySources[nextSource];
        nextSource = 1 - nextSource;

        source.clip = clip;
        source.volume = activityVolume;
        source.PlayScheduled( nextStartTime );

        nextStartTime += (double)clip.samples / clip.frequency;
    }

    AudioClip NextActivityClip( Activity activity )
    {
        // activity's over : the tail of wherever we got to
        if ( activity == null ) {
            ending = true;
            return sections[currentSection].tail;
        }

        // moved on to a new section ( only switches at the end of a loop, so it stays in time )
        int target = TargetSection( activity );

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
        ambientSource.volume = Mathf.MoveTowards( ambientSource.volume , ambientTarget , speed * Time.deltaTime );

        // faded all the way out : stop, and wait a while before the next one
        if ( ambientSource.isPlaying && ambientTarget == 0 && ambientSource.volume <= 0 ) {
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
        ambientSource.time = Random.Range( 0 , section.middle.length * .5f ); // not always from the top
        ambientSource.Play();

        ambientTarget = ambientVolume;
        ambientEndTime = Time.time + ambientFadeTime + Random.Range( ambientLength.x , ambientLength.y );
    }
}
