using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;


namespace IMMATERIA
{
    public class God : Cycle
    {
        public         bool AllInEditMode;
        public         bool PhysicsInEditMode;
        private static God  _instance;

        public bool started;

        public bool godPause;

        public List<Form>   forms;
        public List<Life>   lifes;
        public List<Binder> binders;

        public override void Create()
        {

            if ( forms == null ) {
                forms = new List<Form>();
            }

            if ( lifes == null ) {
                lifes = new List<Life>();
            }

            if ( binders == null ) {
                binders = new List<Binder>();
            }

            lifes.Clear();
            forms.Clear();
            binders.Clear();


            //    print( data);
            if ( data != null ) {
                SafePrepend( data );
            } else {
                print( "DUDE WHERE'S MY DATA" );
            }

            //Application.targetFrameRate = 60;


        }

        public override void OnBirthed()
        {
            GetCycleInfo( this );
        }

        public void GetCycleInfo( Cycle cycle )
        {

            if ( cycle is Form ) {
                forms.Add( (Form)cycle );
            }

            if ( cycle is Life ) {
                lifes.Add( (Life)cycle );
            }

            if ( cycle is Binder ) {
                binders.Add( (Binder)cycle );
            }

            foreach (var c in cycle.Cycles) GetCycleInfo( c );

        }

        public void SaveAllForms()
        {
            foreach (var f in forms)
                if ( Saveable.Check( f.saveName ) ) {
                    Saveable.Delete( f.saveName );
                }

            Saveable.ClearNames();

            foreach (var f in forms) {
                f.saveName = Saveable.GetSafeName();
                Saveable.Save( f );
            }
        }


        public void FullRebuild()
        {

            foreach (var f in forms) {
                if ( Saveable.Check( f.saveName ) ) {
                    Saveable.Delete( f.saveName );
                }

                new WaitForSeconds( 5 );

                f.alwaysRemake = true;
            }

            Saveable.DeleteAll();
            Reset();
            OnDisable();
            OnEnable();


            Saveable.ClearNames();

            foreach (var f in forms) {
                f.saveName = Saveable.GetSafeName();
                Saveable.Save( f );
                f.alwaysRemake = false;

            }

            DebugThis( "" + Saveable.CheckIfAllNamesSafe() );


        }


        /*
         * INCREMENTAL STARTUP
         *
         * Normally OnEnable runs Create -> Gestate -> Gestated -> Birth -> Birthed over every
         * cycle in one go, which is a huge single frame when an island switches on. While
         * `incrementalStartup` is set (the game's loader sets it behind the loading screen) the
         * same phases run in the same order, but between top level cycles we stop and carry on
         * next frame once `frameBudgetMs` is used up. Every cycle still finishes a phase before
         * any cycle starts the next one, so nothing sees a half-built neighbour.
         */
        public static bool  incrementalStartup;
        public static float frameBudgetMs = 6f;

        // Gods still starting up, and how far through they are (0-1), for a loading bar
        public static int   startingUp;
        public static float StartupProgress => startingUp == 0 ? 1f : _startupDone / Mathf.Max( 1f , _startupTotal );
        static float        _startupDone , _startupTotal;

        [System.NonSerialized] public bool startupDone = true;

        IEnumerator IncrementalStartup()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();

            Reset();
            _Destroy();

            // ---- create
            destroyed = false;
            created = true;
            Create();

            for ( int i = Cycles.Count - 1; i >= 0; i-- ) {
                if ( Cycles[i] == null ) {
                    Cycles.RemoveAt( i );
                }
            }

            var list = new List<Cycle>( Cycles );
            _startupTotal += list.Count * 5;

            foreach (var c in list) {
                CheckSelfCycle( c );

                if ( c.data == null ) {
                    c.data = data;
                }

                c._Create();
                _startupDone++;

                if ( watch.Elapsed.TotalMilliseconds > frameBudgetMs ) { yield return null; watch.Restart(); }
            }

            // ---- gestate
            begunGestation = true;
            _Bind();
            OnGestate();

            foreach (var c in list) {
                c._OnGestate();
                _startupDone++;

                if ( watch.Elapsed.TotalMilliseconds > frameBudgetMs ) { yield return null; watch.Restart(); }
            }

            gestating = true;

            // ---- gestated
            gestating = false;
            OnGestated();

            foreach (var c in list) {
                c._OnGestated();
                _startupDone++;

                if ( watch.Elapsed.TotalMilliseconds > frameBudgetMs ) { yield return null; watch.Restart(); }
            }

            gestated = true;

            // ---- birth
            begunBirth = true;
            OnBirth();

            foreach (var c in list) {
                c._OnBirth();
                _startupDone++;

                if ( watch.Elapsed.TotalMilliseconds > frameBudgetMs ) { yield return null; watch.Restart(); }
            }

            birthing = true;

            // ---- birthed
            birthing = false;
            OnBirthed();

            foreach (var c in list) {
                c._OnBirthed();
                _startupDone++;

                if ( watch.Elapsed.TotalMilliseconds > frameBudgetMs ) { yield return null; watch.Restart(); }
            }

            birthed = true;

            FinishStartup();
        }

        void FinishStartup()
        {
            if ( startupDone ) {
                return;
            }

            startupDone = true;
            startingUp = Mathf.Max( 0 , startingUp - 1 );

            if ( startingUp == 0 ) {
                _startupDone = 0;
                _startupTotal = 0;
            }
        }


        public void LateUpdate()
        {

            // still building, don't start living on a half built world
            if ( !startupDone ) {
                return;
            }

            if ( !godPause ) {

                if ( started == false ) {
                    _OnLive();
                    started = true;
                }

                if ( gestating ) {
                    _WhileGestating( 1 );
                }

                if ( birthing ) {
                    _WhileBirthing( 1 );
                }

                if ( living ) {
                    _WhileLiving( 1 );
                }

                if ( dying ) {
                    _WhileDying( 1 );
                }

                if ( created ) {
                    _WhileDebug();
                }
            }

        }


        public void OnEnable()
        {


            started = false;


            if ( _instance == null ) {
                _instance = this;
            }

#if UNITY_EDITOR

            if ( BuildPipeline.isBuildingPlayer ) {
                return;
            }

            EditorApplication.update += Always;

            if ( Application.isPlaying && incrementalStartup ) {
                startupDone = false;
                startingUp++;
                StartCoroutine( IncrementalStartup() );
                return;
            }

            Reset();
            _Destroy();
            _Create();
            _OnGestate();
            _OnGestated();
            _OnBirth();
            _OnBirthed();

#else
            print("god enambles");


            if (Application.isPlaying && incrementalStartup)
            {
                startupDone = false;
                startingUp++;
                StartCoroutine( IncrementalStartup() );
            }
            else if (Application.isPlaying)
            {

                Reset();
                _Destroy();
                _Create();
                _OnGestate();
                _OnGestated();
                _OnBirth();
                _OnBirthed();

            }

#endif


        }


        public void OnDisable()
        {


            //print("god disabblee");

            // switched off mid startup (the coroutine stops with us)
            FinishStartup();

#if UNITY_EDITOR
            EditorApplication.update -= Always;
            _OnLived();
            _OnDie();
            _OnDied();
            _Destroy();

#else
            if (Application.isPlaying)
            {
                _OnLived();
                _OnDie();
                _OnDied();
                _Destroy();
            }
#endif
        }


        private void Always()
        {
#if UNITY_EDITOR
            if ( AllInEditMode || (PhysicsInEditMode && !BuildPipeline.isBuildingPlayer) ) {
                if ( !godPause ) {
                    EditorApplication.QueuePlayerLoopUpdate();
                }
            }

            if ( PhysicsInEditMode ) {
                if ( !godPause ) {
                    if ( !Application.isPlaying ) {
                        Physics.autoSimulation = false;
                        Physics.Simulate( Time.fixedDeltaTime );
                        Physics.autoSimulation = true;
                    }
                }
            }

#endif
        }


        public void Rebuild()
        {
            Reset();
            OnDisable();
            OnEnable();
        }
    }
}