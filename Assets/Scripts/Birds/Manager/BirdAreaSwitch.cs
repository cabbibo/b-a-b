using UnityEngine;

namespace LivingBirds
{
// Put this at an oasis: fly up to it and its painted area is on for good. Or leave Within at 0 and call Switch() from an event.
public class BirdAreaSwitch : MonoBehaviour
{
    [Tooltip( "The area's name on the bird manager." )]
    public string area = "Oasis";
    [Tooltip( "How close you have to come. 0 = only when something calls Switch()." )]
    public float within = 40f;

    float wait;

    public void Switch() => BirdManager.Activate( area );

    private void Update()
    {
        if ( within <= 0f || ( wait -= Time.deltaTime ) > 0f ) return;
        wait = .2f;
        if ( !BirdManager.You( out Vector3 you ) || ( you - transform.position ).sqrMagnitude > within * within ) return;
        if ( !BirdManager.IsActive( area ) ) Switch();
        enabled = false;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color( .3f , .9f , 1f );
        Gizmos.DrawSphere( transform.position , .8f );
        if ( within > 0f ) Gizmos.DrawWireSphere( transform.position , within );
    }
}
}
