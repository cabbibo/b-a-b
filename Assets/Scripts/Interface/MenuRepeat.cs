using UnityEngine;

// d-pad held in a menu : act on the press , then again every so often while it stays held ( like a keyboard ).
// Unscaled time , the menu pauses the game.
public class MenuRepeat
{
    public float delay    = .35f;
    public float interval = .08f;

    float next;

    // call every frame the button is held ( OptionsMenu does ) , pressed = it went down this frame
    public bool Step( bool pressed )
    {
        float now = Time.unscaledTime;

        if ( pressed ) {
            next = now + delay;
            return true;
        }

        if ( now >= next ) {
            next = now + interval;
            return true;
        }

        return false;
    }
}
