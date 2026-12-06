using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActivityArea : MonoBehaviour
{

    public Activity activity;

    // disintegrating ( or a rewind ) puts the wren on another layer, so the trigger "loses" it and gets it back when it
    // pulls together : not a real leave. Only counts if it's still outside once it's whole again
    bool exitedWhileApart;

    bool Apart()
    {
        var w = WrenUtils.God.wren;
        return w != null && w.disintegration != null &&
               w.gameObject.layer == LayerMask.NameToLayer(w.disintegration.layerDisintegrated);
    }

    bool WrenInside()
    {
        Vector3 p = WrenUtils.God.wren.transform.position;
        foreach (var c in GetComponents<Collider>())
        {
            if (!c.enabled) continue;
            bool closestWorks = !(c is MeshCollider mc) || mc.convex;
            if (closestWorks ? c.ClosestPoint(p) == p : c.bounds.Contains(p)) return true;
        }
        return false;
    }

    void Update()
    {
        // whole again outside it : that was a real leave ( inside, the trigger finds us again : OnTriggerEnter clears it )
        if (exitedWhileApart && !Apart() && !WrenInside())
        {
            exitedWhileApart = false;

            if (activity.inSlide == false)
            {
                activity.OnActivityAreaExited();
            }
        }
    }

    public void OnTriggerEnter(Collider other)
    {

        if (WrenUtils.God.IsOurWren(other))
        {
            // back together inside : we never left
            if (exitedWhileApart) { exitedWhileApart = false; return; }

            if (activity.inSlide == false)
            {
                activity.OnActivityAreaEntered();
            }
        }
    }

    public void OnTriggerExit(Collider other)
    {
        if (WrenUtils.God.IsOurWren(other))
        {
            if (Apart()) { exitedWhileApart = true; return; }

            if (activity.inSlide == false)
            {
                activity.OnActivityAreaExited();
            }
        }
    }

}
