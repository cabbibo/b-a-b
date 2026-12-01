using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

public class WrenReverser : MonoBehaviour
{

    public Wren wren;

    public List<Vector3> previousPositions;
    public int maxNumPositions = 100;

    public float spaceBetweenPositions = 3;

    public Vector3 lastPosition;


    [Tooltip( "How many recorded positions one tap of rewind jumps back (each is Space Between Positions apart)" )]
    public int positionsPerTap = 5;


    // Todo:
    // Can move forward, but only until you overwrite the position with enough movement

    // one tap of rewind (Wren, D-Left) : jump back along the path you flew, tap again to go further
    public void Rewind()
    {
        // skip the in-between positions, land on the last one
        for (int i = 1; i < positionsPerTap && previousPositions.Count > 1; i++)
        {
            previousPositions.RemoveAt(0);
        }

        MoveToPrevious();
    }

    public void MoveToPrevious()
    {
        if (previousPositions.Count > 0)
        {
            Vector3 previousPosition = previousPositions[0];
            previousPositions.RemoveAt(0);
            //previousPositions.Clear();
            // previousPositions.Insert(0, previousPosition);

            wren.shards.DoReverse(wren.transform.position - previousPosition);
            wren.PhaseShift(previousPosition);
            wren.physics.vel = Vector3.zero;
            lastPosition = previousPosition;
        }

    }
    // Update is called once per frame
    void Update()
    {
        if (Vector3.Distance(lastPosition, wren.transform.position) > spaceBetweenPositions)
        {
            previousPositions.Insert(0, wren.transform.position);
            lastPosition = wren.transform.position;

            // full : forget the oldest, so it keeps recording where you've just been
            if (previousPositions.Count > maxNumPositions)
            {
                previousPositions.RemoveAt(previousPositions.Count - 1);
            }
        }

    }
}
