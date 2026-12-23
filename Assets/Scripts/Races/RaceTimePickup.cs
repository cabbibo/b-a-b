using UnityEngine;

/*

    Race Time Pickup : under a Timed race's Extras ( Race Builder > Add Time Pickup ) . Shown while racing ,
    flying within Radius adds Seconds to the meter , then it's gone till the next race . Put what it looks
    like under it

*/
public class RaceTimePickup : MonoBehaviour
{
    [Tooltip("Seconds it adds to the meter")]
    public float seconds = 2;

    [Tooltip("How close counts as flying through it ( world units )")]
    public float radius = 15;

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1, .8f, .2f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
#endif
}
