using System.Reflection;
using UnityEngine;

/*
    A preset for a component : a ScriptableObject whose public fields match ( by name + type ) some of the component's.
    Drop it on the component ( its Preset slot ) and those fields come from it, live : edit the preset and every
    component using it follows. Anything the preset doesn't have ( scene references, saved state ) stays on the component.

    CrystalDropPreset, CrystalDropGeneratorPreset ( both in a CrystalDrop's slots )
*/
public abstract class ComponentPreset<T> : ScriptableObject where T : Component
{
    const BindingFlags Fields = BindingFlags.Public | BindingFlags.Instance;

    // the preset's values onto target. True if anything was different
    public bool ApplyTo( T target ) => ApplyToComponent( target );

    // onto any component with fields of the same names + types ( one preset for a component and its neighbours )
    public bool ApplyToComponent( Component target )
    {
        if ( target == null ) return false;

        bool changed = false;
        var type = target.GetType();

        foreach (var f in GetType().GetFields( Fields )) {
            var tf = type.GetField( f.Name , Fields );
            if ( tf == null || tf.FieldType != f.FieldType ) continue;

            object value = f.GetValue( this );
            if ( Same( tf.GetValue( target ) , value ) ) continue;

            tf.SetValue( target , Copy( value ) );
            changed = true;
        }

        return changed;
    }

    // source's values into the preset ( Save To Preset )
    public void CaptureFrom( T source ) => CaptureFromComponent( source );

    public void CaptureFromComponent( Component source )
    {
        if ( source == null ) return;

        var type = source.GetType();

        foreach (var f in GetType().GetFields( Fields )) {
            var sf = type.GetField( f.Name , Fields );
            if ( sf == null || sf.FieldType != f.FieldType ) continue;
            f.SetValue( this , Copy( sf.GetValue( source ) ) );
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty( this );
#endif
    }

    // ( curves are their own copy on each, so editing one doesn't quietly edit the other )
    static object Copy( object v ) => v is AnimationCurve c ? new AnimationCurve( c.keys ) { preWrapMode = c.preWrapMode , postWrapMode = c.postWrapMode } : v;

    static bool Same( object a , object b )
    {
        if ( a is AnimationCurve ca && b is AnimationCurve cb ) {
            var ka = ca.keys;
            var kb = cb.keys;
            if ( ka.Length != kb.Length ) return false;

            for ( int i = 0; i < ka.Length; i++ ) {
                if ( ka[i].time != kb[i].time || ka[i].value != kb[i].value ||
                     ka[i].inTangent != kb[i].inTangent || ka[i].outTangent != kb[i].outTangent ) return false;
            }

            return true;
        }

        return Equals( a , b );
    }

    // what it was when last seen : Unity calls OnValidate when it loads it too ( opening a scene / the project ), and that
    // mustn't push it over the changes made on the components using it - only a real edit to it does
    [System.NonSerialized] string lastSeen;

    // edited in the inspector : everything using it in the open scenes follows straight away
    protected virtual void OnValidate()
    {
#if UNITY_EDITOR
        string now = JsonUtility.ToJson( this );
        bool edited = lastSeen != null && now != lastSeen;
        lastSeen = now;
        if ( !edited ) return;

        UnityEditor.EditorApplication.delayCall -= ApplyToUsers;
        UnityEditor.EditorApplication.delayCall += ApplyToUsers;
#endif
    }

    void ApplyToUsers()
    {
        if ( this == null ) return;

        foreach (var mb in FindObjectsOfType<MonoBehaviour>( true )) {
            if ( mb is IUsesPreset u && u.UsesPreset( this ) ) u.ApplyPreset();
        }
    }
}

// a component with preset slots ( so a preset can tell it it's changed )
public interface IUsesPreset
{
    bool UsesPreset( ScriptableObject preset );
    void ApplyPreset();
}
