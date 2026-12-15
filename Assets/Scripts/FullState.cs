using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

public class FullState : MonoBehaviour

{
    public bool gameStarted;
    public bool tutorialFinished;
    public bool tutorialIslandFinished;
    public bool islandDiscovered;

    public bool gameFinished;

    public int currentSceneID;
    public int currentBiomeID;
    public int currentQuestID;

    public int      numIslands = 7;
    public string[] islandNames;
    public int[]    crystalsNeededForIslandCompletion;
    public int[]    crystalsCollectedPerIsland;
    public int[]    tmpCrystalsCollectedPerIsland;

    public int TotalCrystals
    {
        get
        {
            int total = 0;

            for ( int i = 0; i < crystalsCollectedPerIsland.Length; i++ ) {
                total += crystalsCollectedPerIsland[i];
            }

            return total;
        }
    }

    public bool[] islandsCompleted;


    public Vector3 lastPosition;

    [Tooltip( "Editor only: on a hard load (play / preset / restart) the bird spawns where the Scene view camera is. Portal trips are unaffected." )]
    public bool spawnAtSceneCamera;

    public float totalTimeInGame;

    public WrenCanDo wrenCanDo;


    public int newIslandCompleted;
    public int newIslandDiscovered;

    public void OnEnable()
    {
        //   print("full state enabled");
        LoadState();
    }

    public int framesBetweenSaves = 2000;

    public Activity currentlyActiveActivity;


    public void OnDestroy()
    {

        // Dont call it while building
#if UNITY_EDITOR
        if ( UnityEditor.BuildPipeline.isBuildingPlayer ) {
            return;
        }
#endif
        UpdateLastPosition();
        UpdateState();


    }

    public void Update()
    {

        totalTimeInGame += Time.deltaTime;
        PlayerPrefs.SetInt( "_TotalSecondsInGame" , (int)totalTimeInGame );

        if ( Time.frameCount % framesBetweenSaves == framesBetweenSaves - 1 ) {
            UpdateLastPosition();
        }

    }

    public void UpdateState()
    {

//        print( "Updating State" );
        //      print( currentSceneID );
        //    print( "THE SCENE ID" );
        // TODO save all this to player prefs

        PlayerPrefsX.SetBool( "_GameStarted" , gameStarted );
        PlayerPrefsX.SetBool( "_TutorialFinished" , tutorialFinished );
        PlayerPrefsX.SetBool( "_TutorialIslandFinished" , tutorialIslandFinished );
        PlayerPrefsX.SetBool( "_IslandDiscovered" , islandDiscovered );

        PlayerPrefsX.SetBool( "_GameFinished" , gameFinished );

        /*  PlayerPrefsX.SetBoolArray( "_BiomesStarted" , biomesStarted );
          PlayerPrefsX.SetBoolArray( "_BiomesCompleted" , biomesCompleted );
          PlayerPrefsX.SetBoolArray( "_BiomesDiscovered" , biomesDiscovered );


          PlayerPrefsX.SetBoolArray( "_QuestsStarted" , questsStarted );
          PlayerPrefsX.SetBoolArray( "_QuestsCompleted" , questsCompleted );
          PlayerPrefsX.SetBoolArray( "_QuestsDiscovered" , questsDiscovered );*/


        PlayerPrefs.SetInt( "_CurrentScene" , currentSceneID );
        PlayerPrefs.SetInt( "_CurrentBiome" , currentBiomeID );
        PlayerPrefs.SetInt( "_CurrentQuest" , currentQuestID );

        PlayerPrefs.SetInt( "_TotalSecondsInGame" , (int)totalTimeInGame );

        PlayerPrefs.SetInt( "_NewIslandDiscovered" , newIslandDiscovered );
        PlayerPrefs.SetInt( "_NewIslandCompleted" , newIslandCompleted );

        PlayerPrefsX.SetIntArray( "_CrystalsCollectedPerIsland" , crystalsCollectedPerIsland );
        PlayerPrefsX.SetIntArray( "_TMPCrystalsCollectedPerIsland" , tmpCrystalsCollectedPerIsland );
        PlayerPrefsX.SetBoolArray( "_IslandsCompleted" , islandsCompleted );

        wrenCanDo.SaveState();


    }

    public void UpdateLastPosition()
    {

        if ( God.wren != null ) {
            lastPosition = God.wren.transform.position;
            // saving the position of the bird!
            PlayerPrefsX.SetVector3( "_LastPosition" , lastPosition );
        }
    }

    public void SetLastPosition( Vector3 v )
    {
        lastPosition = v;
        PlayerPrefsX.SetVector3( "_LastPosition" , lastPosition );
    }


    public void LoadState()
    {


//        print( "loading state" );

        // TODO load all this from player prefs

        tutorialFinished = PlayerPrefsX.GetBool( "_TutorialFinished" , false );
        tutorialIslandFinished = PlayerPrefsX.GetBool( "_TutorialIslandFinished" , false );

        gameStarted = PlayerPrefsX.GetBool( "_GameStarted" , false );
        gameFinished = PlayerPrefsX.GetBool( "_GameFinished" , false );
        islandDiscovered = PlayerPrefsX.GetBool( "_IslandDiscovered" , false );

        currentSceneID = PlayerPrefs.GetInt( "_CurrentScene" , 1 );
        currentBiomeID = PlayerPrefs.GetInt( "_CurrentBiome" , -1 );
        currentQuestID = PlayerPrefs.GetInt( "_CurrentQuest" , -1 );

        ///        print("Loading last Position");
        lastPosition = PlayerPrefsX.GetVector3( "_LastPosition" , Vector3.zero );

/*
        biomesStarted = PlayerPrefsX.GetBoolArray( "_BiomesStarted" );
        biomesCompleted = PlayerPrefsX.GetBoolArray( "_BiomesCompleted" );
        biomesDiscovered = PlayerPrefsX.GetBoolArray( "_BiomesDiscovered" );

        if ( biomesStarted.Length != numBiomes ) {
            biomesStarted = new bool[numBiomes];
        }

        if ( biomesCompleted.Length != numBiomes ) {
            biomesCompleted = new bool[numBiomes];
        }

        if ( biomesDiscovered.Length != numBiomes ) {
            biomesDiscovered = new bool[numBiomes];
        }


        questsStarted = PlayerPrefsX.GetBoolArray( "_QuestsStarted" );
        questsCompleted = PlayerPrefsX.GetBoolArray( "_QuestsCompleted" );
        questsDiscovered = PlayerPrefsX.GetBoolArray( "_QuestsDiscovered" );

        if ( questsStarted.Length != numQuests ) {
            questsStarted = new bool[numQuests];
        }

        if ( questsCompleted.Length != numQuests ) {
            questsCompleted = new bool[numQuests];
        }

        if ( questsDiscovered.Length != numQuests ) {
            questsDiscovered = new bool[numQuests];
        }


        activitiesStarted = PlayerPrefsX.GetBoolArray( "_ActivitiesStarted" );
        activitiesCompleted = PlayerPrefsX.GetBoolArray( "_ActivitiesCompleted" );
        activitiesDiscovered = PlayerPrefsX.GetBoolArray( "_ActivitiesDiscovered" );

        if ( activitiesStarted.Length != numActivities ) {
            activitiesStarted = new bool[numActivities];
        }

        if ( activitiesCompleted.Length != numActivities ) {
            activitiesCompleted = new bool[numActivities];
        }

        if ( activitiesDiscovered.Length != numActivities ) {
            activitiesDiscovered = new bool[numActivities];
        }
        */


        newIslandDiscovered = PlayerPrefs.GetInt( "_NewIslandDiscovered" , -1 );
        newIslandCompleted = PlayerPrefs.GetInt( "_NewIslandCompleted" , -1 );

        totalTimeInGame = (float)PlayerPrefs.GetInt( "_TotalSecondsInGame" , 0 );


        crystalsCollectedPerIsland = PlayerPrefsX.GetIntArray( "_CrystalsCollectedPerIsland" );
        tmpCrystalsCollectedPerIsland = PlayerPrefsX.GetIntArray( "_TMPCrystalsCollectedPerIsland" );
        islandsCompleted = PlayerPrefsX.GetBoolArray( "_IslandsCompleted" );

        // no save yet ( or one from an older layout ) : one per island , or every island lookup is out of range
        crystalsCollectedPerIsland    = SizedArray( crystalsCollectedPerIsland , numIslands );
        tmpCrystalsCollectedPerIsland = SizedArray( tmpCrystalsCollectedPerIsland , numIslands );
        islandsCompleted              = SizedArray( islandsCompleted , numIslands );

        // how many each island needs : as its portal Crystal Drop says ( where it's said )
        var needed = IslandCrystalsNeeded.Load();
        if ( needed != null ) needed.ApplyTo( crystalsNeededForIslandCompletion );

/*        print( "currentSCeneID" );
        print( currentSceneID );
        print( "currentBiomeID" );
        print( currentBiomeID );
        print( "currentQuestID" );
        print( currentQuestID );
        print( "Tutorial finished" );
        print( tutorialFinished );
*/

        wrenCanDo.LoadState();


    }


    public void ResetAll()
    {


        print( "Reseting all" );
        SaveReset.DeleteSave(); // the save , not the settings ( volume , quality , screen )


        currentSceneID = 1;
        currentBiomeID = -1;

        gameStarted = false;
        tutorialFinished = false;
        tutorialIslandFinished = false;
        gameFinished = false;
        islandDiscovered = false;
        lastPosition = Vector3.zero;

        if ( God.wren != null ) {
            God.wren.shards.ClearCollectedByType();
        }


        /*
        biomesDiscovered = new bool[numBiomes];
        biomesStarted = new bool[numBiomes];
        biomesCompleted = new bool[numBiomes];


        questsDiscovered = new bool[numQuests];
        questsStarted = new bool[numQuests];
        questsCompleted = new bool[numQuests];

        activitiesDiscovered = new bool[numQuests];
        activitiesStarted = new bool[numQuests];
        activitiesCompleted = new bool[numQuests];
*/

        islandsCompleted = new bool[numIslands];
        crystalsCollectedPerIsland = new int[numIslands];
        tmpCrystalsCollectedPerIsland = new int[numIslands];

        totalTimeInGame = 0;


        wrenCanDo.ResetState();
        UpdateState();


    }

    static T[] SizedArray<T>( T[] a , int n )
    {
        if ( a != null && a.Length >= n ) { return a; }
        var sized = new T[n];
        if ( a != null ) { System.Array.Copy( a , sized , a.Length ); }
        return sized;
    }

    public void SetCurrentScene( int i )
    {
        currentSceneID = i;
        UpdateState();
    }

    public void SetCurrentBiome( int i )
    {
        currentBiomeID = i;
        UpdateState();
    }

    public void SetCurrentQuest( int i )
    {
        currentQuestID = i;
        UpdateState();
    }

    /*  public void OnBiomeDiscovered( int i )
      {
          biomesDiscovered[i] = true;
          UpdateState();
      }

      public void OnBiomeStarted( int i )
      {
          biomesStarted[i] = true;
          UpdateState();
      }


      public void OnBiomeCompleted( int i )
      {
          biomesCompleted[i] = true;


          bool allCompleted = true;

          for ( int j = 0; j < biomesCompleted.Length; j++ ) {
              if ( !biomesCompleted[j] ) {
                  allCompleted = false;
              }
          }

          if ( allCompleted ) {
              OnGameFinish();
          }

          UpdateState();
      }


      public void OnQuestDiscovered( int i )
      {
          questsDiscovered[i] = true;
          UpdateState();
      }

      public void OnQuestStarted( int i )
      {
          questsStarted[i] = true;
          UpdateState();
      }

      public void OnQuestCompleted( int i )
      {
          questsCompleted[i] = true;


          bool allCompleted = true;

          for ( int j = 0; j < questsCompleted.Length; j++ ) {
              if ( !questsCompleted[j] ) {
                  allCompleted = false;
              }
          }

          if ( allCompleted ) {
              OnGameFinish();
          }

          UpdateState();
      }


      public void ResetQuest( int i )
      {
          questsDiscovered[i] = false;
          questsStarted[i] = false;
          questsCompleted[i] = false;
          UpdateState();
      }


      public void SetQuestState( int i , bool discovered , bool started , bool completed )
      {
          questsDiscovered[i] = discovered;
          questsStarted[i] = started;
          questsCompleted[i] = completed;
          UpdateState();
      }


      public void OnActivityDiscovered( int i )
      {
          activitiesDiscovered[i] = true;
          UpdateState();
      }

      public void OnActivityStarted( int i )
      {
          activitiesStarted[i] = true;
          UpdateState();
      }

      public void OnActivityCompleted( int i )
      {
          activitiesCompleted[i] = true;


          bool allCompleted = true;

          for ( int j = 0; j < activitiesCompleted.Length; j++ ) {
              if ( !activitiesCompleted[j] ) {
                  allCompleted = false;
              }
          }

          if ( allCompleted ) {
              OnGameFinish();
          }

          UpdateState();
      }
  */

    /*
public void ResetActivity( int i )
{
    activitiesDiscovered[i] = false;
    activitiesStarted[i] = false;
    activitiesCompleted[i] = false;
    UpdateState();
}
*/

    public void OnIslandDiscovered( int islandID )
    {
        newIslandDiscovered = islandID;
        UpdateState();
    }

    public void OnIslandCompleted( int islandID )
    {
        newIslandCompleted = islandID;

        UpdateState();
    }

    public void ResetIslandDiscovered()
    {
        newIslandDiscovered = -1;
        UpdateState();
    }

    public void ResetIslandCompleted()
    {
        newIslandCompleted = -1;
        UpdateState();
    }


    public void OnGameStart()
    {
        gameStarted = true;
        UpdateState();
    }


    public void OnTutorialFinish()
    {
        tutorialFinished = true;
        wrenCanDo.ping = true;
        UpdateState();
    }


    public void OnTutorialIslandFinish()
    {
        tutorialIslandFinished = true;
        UpdateState();
    }

    public void OnGameFinish()
    {
        gameFinished = true;
        UpdateState();
    }


    public void OnIslandDiscovered()
    {
        islandDiscovered = true;
        UpdateState();
    }

    public void LoadLocalState()
    {
        LoadState();
    }

    public void AddToTMPCrystalCount( int islandIndex , int amount )
    {

        tmpCrystalsCollectedPerIsland[islandIndex] += amount;
        UpdateState();

    }

    public void AddToCrystalCount( int islandIndex , int amount )
    {

        crystalsCollectedPerIsland[islandIndex] += amount;
        UpdateState();

    }

    public void ConsumeCrystals()
    {
        print( "Consuming" );

        for ( int i = 0; i < crystalsCollectedPerIsland.Length; i++ ) {
            crystalsCollectedPerIsland[i] += tmpCrystalsCollectedPerIsland[i];
            tmpCrystalsCollectedPerIsland[i] = 0;
        }

        UpdateState();
    }


    public void CompleteIsland( int islandIndex )
    {
        islandsCompleted[islandIndex] = true;
        UpdateState();
    }


    public void FinishGame()
    {
        gameFinished = true;
        UpdateState();
    }


    /*


        //stores if the intro has started
        public bool started;

        // stores
        public bool completed;

        public PlayCutScene startAnimation;
        public PlayCutScene completeAnimation;


        public CollectableController collectableController;

        //TODO:
        //public RaceController  raceController;
        //public SpeedTrapController speedTrapController;
        //public PlantableController plantableController;


        // Narrative collectables
        public List<collectable> collectables;



        // UGC
        public List<race> races;
        public List<plantable> plantables;



        public struct plantable
        {


            public Transform location;
            public float waterAmount;
            public int seedType;

            public string[] peopleWatered;

        }


        public struct race
        {
            public string name;
            public bool unlocked;
            public Color color;
            public string[] highScoreIDs;
            public float[] highScores;

            public Transform[] gates;
            public Transform startGate;
            public Transform endGate;


        }


        public struct speedTrap
        {
            public string name;
            public bool unlocked;
            public Color color;
            public string[] highScoreIDs;
            public float[] highScores;

            public Transform location;

        }



        // Overall Narrative
        public struct collectable
        {
            public string name;
            public Color color;
            public bool started;
            public bool completed;
            public bool[] pointsCollected;
        }



        public void LoadLocalState()
        {

            started = PlayerPrefsX.GetBool("Started", false);
            completed = PlayerPrefsX.GetBool("Completed", false);

            print("statreted" + started);

            if (!started)
            {
                startAnimation.Play();
            }
            else
            {
                startAnimation.SetEndValues();
            }



        }


        public void SetInitialState()
        {

        }

        public void SetStarted()
        {
            started = true;
            PlayerPrefsX.SetBool("Started", started);
        }


        public void SetCompleted()
        {
            completed = true;
            PlayerPrefsX.SetBool("Completed", completed);
        }



        public void UpdateState()
        {

        }

        public void SaveState()
        {

        }

        public void LoadState()
        {

        }



        public void CollectableCollected(Collectable c)
        {

        }
    */
}