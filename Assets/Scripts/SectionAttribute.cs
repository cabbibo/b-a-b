using System;

// Starts a section in the inspector, shown as a foldout ( SectionFoldoutEditor ) : like [Header], but it can be folded
// away. On CrystalDrop, CrystalDropGenerator, their presets, CrystalDropLook
[AttributeUsage( AttributeTargets.Field )]
public class SectionAttribute : Attribute
{
    public readonly string name;
    public SectionAttribute( string name ) => this.name = name;
}
