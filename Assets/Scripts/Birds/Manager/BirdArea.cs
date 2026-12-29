using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace LivingBirds
{
// A painted area whose birds can be switched on and off , like an oasis. The list is on the scene's BirdManager.
// Paint it in the Terrain Painter ( Bird Areas ) , say who lives there , and when it's time:
//
//     BirdManager.Activate( "Oasis" );
[Serializable]
public class BirdArea
{
    public enum Starts { Off , On , OffUntilTheMainTaskIsDone }

    [Tooltip( "What you call it by. It's saved under this name too , so give it another name and it forgets it was on." )]
    public string name = "Oasis";
    [Tooltip( "Which of the eight Bird Areas brushes it's painted with. One each." )]
    public PaintedOn paint = PaintedOn.Area1;
    public Starts starts = Starts.Off;
    [Tooltip( "Once it's on it stays on , also after leaving the island and in the next session. Off = it starts over every time the island loads." )]
    public bool remember = true;
    [Tooltip( "Anything else that belongs here: a flock on a curve , a bat cave , a place birds come back to , an old PreyManager. Switched on and off with the area." )]
    public List<GameObject> alsoThese = new List<GameObject>();
    [Tooltip( "The moment it's switched on while you play. Not when it was on already as the island loads." )]
    public UnityEvent onActivated = new UnityEvent();

    [NonSerialized] public bool on;             // right now , while playing
    [NonSerialized] public bool byTask;         // the main task switched it on , so that's what it follows

    public bool Is( string called ) => called != null && string.Equals( name.Trim() , called.Trim() , StringComparison.OrdinalIgnoreCase );

    public static bool IsArea( PaintedOn p ) => p >= PaintedOn.Area1 && p <= PaintedOn.Area8;
}
}
