using System.Collections.Generic;
using System.IO;
using System.Linq;
using CrystalBirds;
using Plants;
using UnityEditor;
using UnityEngine;

namespace Biomes
{
// A few biomes to begin with , out of what's already in the project. Made once , when there are none. Change or delete any of them.
public static class BiomeExamples
{
    [MenuItem( "Bird Island/Biomes/Make the example biomes" , false , 40 )]
    static void Again() { Make(); }

    public static void MakeIfNone() { if ( BiomesGUI.All().Count == 0 ) Make(); }

    // ( the ones that are there already stay as they are )
    public static void Make()
    {
        BiomeCreatorWindow.Folder();
        List<PlantSO> plants = PlantsGUI.All(); List<CrystalBirdSO> birds = CrystalBirdMenu.All().ToList();

        BiomeSO One( string name , Color c , BeforeLook before , float thick , ( string , float )[] grows , float many , ( string , float )[] lives , float gems , ( float , float )[] types , string[] loops , string[] singles )
        {
            string path = BiomeCreatorWindow.FOLDER + "/" + name + ".asset";
            if ( File.Exists( path ) ) return null;
            var b = ScriptableObject.CreateInstance<BiomeSO>();
            b.color = c; b.before = before; b.plantDensity = thick; b.birdsPer = many; b.crystalsPer = gems;
            foreach ( var ( n , s ) in grows ) if ( plants.Find( p => p.name == n ) is PlantSO p ) b.plants.Add( new BiomeSO.Grows { plant = p , share = s , feeds = p.feeds == PlantFood.Nectar } );
            foreach ( var ( n , s ) in lives ) if ( birds.Find( q => q.name == n ) is CrystalBirdSO q ) b.birds.Add( new BiomeSO.Lives { bird = q , share = s } );
            foreach ( var ( t , s ) in types ) b.crystals.Add( new BiomeSO.Gems { type = t , share = s } );
            b.activities.Add( new BiomeSO.ToDo { share = 100f } );
            foreach ( string s in loops )   if ( Clip( s ) is AudioClip a ) b.loops.Add( new BiomeSO.Sound { clip = a , volume = .35f } );
            foreach ( string s in singles ) if ( Clip( s ) is AudioClip a ) b.singles.Add( new BiomeSO.Sound { clip = a , volume = .3f , heard = BiomeSO.Heard.OnceItsAlive } );
            AssetDatabase.CreateAsset( b , path );
            return b;
        }

        One( "Deep forest" , new Color( .22f , .5f , .26f ) , BeforeLook.Grey , 2.6f ,
            new[] { ( "Birch" , 24f ) , ( "Oak" , 22f ) , ( "Shrub" , 16f ) , ( "Green grass" , 28f ) , ( "Purple flower" , 7f ) , ( "Yellow flower" , 3f ) } , 70f ,
            new[] { ( "Pinecone" , 30f ) , ( "Hugs the trunk" , 25f ) , ( "Flycatcher" , 30f ) , ( "Fern" , 15f ) } , 1.5f , new[] { ( 3f , 80f ) , ( 5f , 20f ) } ,
            new[] { "457318__stek59__autumn-wind-and-dry-leaves" } , new[] { "19_01 Synth Bird Call 01" , "19_03 Synth Bird Call 03" , "19_05 Synth Bird Call 05" } );

        One( "Flower meadow" , new Color( .95f , .55f , .7f ) , BeforeLook.Bare , 2.4f ,
            new[] { ( "Green grass" , 38f ) , ( "Pink flower" , 20f ) , ( "Yellow flower" , 18f ) , ( "Purple flower" , 13f ) , ( "Red flower" , 6f ) , ( "Orange flower" , 5f ) } , 90f ,
            new[] { ( "Petals" , 35f ) , ( "Needle and jewel" , 40f ) , ( "Amber bee" , 25f ) } , 1.5f , new[] { ( 0f , 50f ) , ( 6f , 50f ) } ,
            new[] { "20_01 Treated windchimes atmos 01" } , new[] { "19_02 Synth Bird Call 02" , "19_04 Synth Bird Call 04" , "19_06 Synth Bird Call 06" } );

        One( "Golden steppe" , new Color( .9f , .72f , .3f ) , BeforeLook.Grey , 1.8f ,
            new[] { ( "Straw" , 36f ) , ( "Loose straw" , 32f ) , ( "Gold thatch" , 24f ) , ( "Orange flower" , 8f ) } , 40f ,
            new[] { ( "Raven" , 25f ) , ( "Kite string" , 35f ) , ( "Bounding" , 40f ) } , 2f , new[] { ( 1f , 100f ) } ,
            new[] { "376415__inspectorj__wind-synthesized-a" } , new[] { "14_01 Sandy Swipes Windchimes 01" , "14_02 Sandy Swipes Windchimes 02" , "14_03 Sandy Swipes Windchimes 03" } );

        One( "Frozen crystals" , new Color( .6f , .85f , 1f ) , BeforeLook.Frozen , 1.1f ,
            new[] { ( "Pale brush" , 62f ) , ( "Cypress" , 18f ) , ( "Purple flower" , 20f ) } , 45f ,
            new[] { ( "Snow goose" , 40f ) , ( "Far stars" , 35f ) , ( "Lands as a crystal" , 25f ) } , 12f , new[] { ( 4f , 60f ) , ( 7f , 30f ) , ( 5f , 10f ) } ,
            new[] { "20_02 Treated windchimes atmos 02" } , new[] { "353194__inspectorj__wind-chimes-a" } );

        One( "Cypress shore" , new Color( .35f , .7f , .68f ) , BeforeLook.Grey , 1.6f ,
            new[] { ( "Cypress" , 34f ) , ( "Pale brush" , 40f ) , ( "Shrub" , 18f ) , ( "Yellow flower" , 8f ) } , 60f ,
            new[] { ( "Settles on the water" , 35f ) , ( "Long neck" , 25f ) , ( "Sail" , 40f ) } , 1.5f , new[] { ( 3.5f , 100f ) } ,
            new[] { "cranes background ambience Audio Extracted" } , new string[0] );

        AssetDatabase.SaveAssets();
    }

    static AudioClip Clip( string name )
    {
        foreach ( string g in AssetDatabase.FindAssets( name + " t:AudioClip" ) ) { string p = AssetDatabase.GUIDToAssetPath( g ); if ( Path.GetFileNameWithoutExtension( p ) == name ) return AssetDatabase.LoadAssetAtPath<AudioClip>( p ); }
        return null;
    }
}
}
