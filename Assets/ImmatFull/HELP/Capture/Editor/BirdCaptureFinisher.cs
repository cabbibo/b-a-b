using UnityEditor;

/*

    Recordings left part way ( play stopped , or the scripts reloaded , while it was still adding the sound or
    compressing ) : finished a moment after the editor's back in edit mode. BirdCapture.FinishLeftovers does it ,
    skipping any a writer's still holding.

*/
[InitializeOnLoad]
static class BirdCaptureFinisher
{
    static BirdCaptureFinisher()
    {
        EditorApplication.playModeStateChanged += s => {
            if ( s == PlayModeStateChange.EnteredEditMode ) Later();
        };

        if ( !EditorApplication.isPlayingOrWillChangePlaymode ) Later();
    }

    // a few seconds after : a writer still going from play gets to keep its own
    static void Later()
    {
        double at = EditorApplication.timeSinceStartup + 3;

        EditorApplication.CallbackFunction tick = null;
        tick = () => {
            if ( EditorApplication.timeSinceStartup < at ) return;
            EditorApplication.update -= tick;
            if ( !EditorApplication.isPlayingOrWillChangePlaymode ) BirdCapture.FinishLeftovers();
        };
        EditorApplication.update += tick;
    }
}
