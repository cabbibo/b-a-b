using UnityEngine;

// Which thing in this level is its main task . Put one in a level once its main task is built :
//
//     either drop its Activity in ( done once that's been completed ; the Activity saves itself )
//     or leave that empty and call Finish() from an event when it's done ( saved here , needs Save Id )
//
// The Temple ( every torch lit ) and the Cave ( every crystal ) already know theirs and don't need one ,
// though one in there wins . Without one , a level counts as done once its crystals finish it in the Ether .
public class MainTaskSource : MonoBehaviour , IPersistentState
{
    [Tooltip( "The main task . Empty : call Finish() yourself" )]
    public Activity activity;

    [Tooltip( "No Activity : what it's saved under . Change it and it forgets" )]
    public string saveId;

    [Tooltip( "Where the change spreads out from . Empty : from the bird" )]
    public Transform spreadFrom;

    bool finished;

    string SaveKey => "MainTask_" + saveId;

    // an Activity isn't sure of itself until it's loaded its save
    public bool Ready => activity == null || activity.loaded;
    public bool Done  => activity != null ? activity.completed : finished;

    void Awake()
    {
        if ( activity == null && !string.IsNullOrEmpty( saveId ) ) finished = PlayerPrefs.GetInt( SaveKey , 0 ) == 1;
    }

    [EasyButtons.Button( "Finish" )]
    public void Finish() => SetFinished( true );

    [EasyButtons.Button( "Start Over" )]
    public void StartOver() => SetFinished( false );

    // ( the State Presets window . With an Activity , that saves itself )
    public void ResetSavedState()    { if ( activity == null ) SetFinished( false ); }
    public void CompleteSavedState() { if ( activity == null ) SetFinished( true ); }

    void SetFinished( bool on )
    {
        finished = on;
        if ( string.IsNullOrEmpty( saveId ) ) return;
        PlayerPrefs.SetInt( SaveKey , on ? 1 : 0 );
        PlayerPrefs.Save();
    }
}
