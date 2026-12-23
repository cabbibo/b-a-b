using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActivityArea : MonoBehaviour
{

    public Activity activity;

    // the bird's away : disintegrating ( or a rewind ) puts it on another layer , a cut scene moves it ( Wren Target ,
    // Crash Position ) , a slide has it . The trigger losing it / finding it then isn't the bird leaving / coming : once
    // it's back , wherever it actually is counts ( checked every frame it's not away : only a change is told )
    bool wrenIn;   // what the activity's been told

    // ( doing another activity , or racing : not watched till it's done , then wherever it is counts )
    bool Away()
    {
        return Apart() || activity.inSlide || (WrenUtils.God.instance != null && WrenUtils.God.instance.inCutScene) ||
               (activity.BusyElsewhere && !activity.doingActivity);
    }

    void SetIn(bool inside)
    {
        if (inside == wrenIn) return;
        wrenIn = inside;

        if (inside) activity.OnActivityAreaEntered();
        else activity.OnActivityAreaExited();
    }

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
        // where it actually is ( not the trigger : that loses / finds it with every layer or collider change ) ,
        // whenever it's here to count ( through the portal : as soon as it's in and the loading / slide's done )
        if (WrenUtils.God.wren != null && activity != null && !Away()) SetIn(WrenInside());
    }

}
