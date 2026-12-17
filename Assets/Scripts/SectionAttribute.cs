using System;

// Starts a section in the inspector, shown as a foldout ( SectionFoldoutEditor ) : like [Header], but it can be folded
// away. On CrystalDrop, CrystalDropGenerator, their presets, CrystalDropLook, PostParameters
//
// toggle : the name of a bool field that switches the section on and off. It's drawn as a checkbox in the
// section's header ( instead of on its own up top ) , and the header goes bold and capitals
//
// effect : the post effect the section sets ( PostParameters ) , so its order can be the render order
[AttributeUsage( AttributeTargets.Field )]
public class SectionAttribute : Attribute
{
    public readonly string name;
    public readonly string toggle;
    public readonly Type   effect;

    public SectionAttribute( string name , string toggle = null , Type effect = null )
    {
        this.name = name;
        this.toggle = toggle;
        this.effect = effect;
    }
}
