#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System;
using System.Collections.Generic;
using UnityEngine;

#if !DISABLESTEAMWORKS
using Steamworks;
#endif

/*

    Steam Leaderboards

    Post a time to a Steam leaderboard and get the top of it back , with Steam names.

        SteamLeaderboards.Init()                          -> is Steam there ( starts it the first time )
        SteamLeaderboards.PostAndFetch( board , seconds , count , done )
                                                          -> finds ( or makes ) the board , keeps your best ,
                                                             then done( the top count , and you if you're not in it )
        SteamLeaderboards.Fetch( board , count , done )   -> just the top count , nothing posted ( a race not finished )

    Boards are fastest first , shown as times. In the editor and Debug builds they're "dev_" ones , so testing
    doesn't go on the real boards.

    Testing in the editor : the Steam client running , logged in to an account with the game.
    steam_appid.txt ( next to Assets ) says which game it is. No Steam : Init is false , nothing happens.

*/
public class SteamLeaderboards : MonoBehaviour
{
    public class Entry
    {
        public int rank;
        public string name;
        public float time;
        public bool you;
    }

    public static bool Ready { get; private set; }

    static bool tried;


    // ( play mode without a domain reload : start again )
    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void ResetStatics()
    {
        tried = false;
        Ready = false;
    }


    public static string BoardName( string name )
    {
#if UNITY_EDITOR || BUILD_DEBUG
        return "dev_" + name;
#else
        return name;
#endif
    }


#if DISABLESTEAMWORKS

    public static bool Init() => false;

    public static void PostAndFetch( string board , float seconds , int count , Action<List<Entry>> done ) { }

    public static void Fetch( string board , int count , Action<List<Entry>> done ) { }

#else

    public static bool Init()
    {
        if ( tried ) return Ready;
        tried = true;

        try {
            Ready = SteamAPI.Init();
        } catch ( DllNotFoundException e ) {
            Debug.LogWarning( "[Steam] No steam_api dll : " + e.Message );
            Ready = false;
        }

        if ( !Ready ) {
            Debug.LogWarning( "[Steam] Not running ( is the Steam client open , logged in to an account with the game? )" );
            return false;
        }

        var go = new GameObject( "Steam Leaderboards" );
        DontDestroyOnLoad( go );
        go.AddComponent<SteamLeaderboards>();

        Debug.Log( "[Steam] Running as " + SteamFriends.GetPersonaName() );
        return true;
    }


    void Update()
    {
        if ( Ready ) SteamAPI.RunCallbacks();
    }


    void OnApplicationQuit()
    {
        if ( Ready ) SteamAPI.Shutdown();
        Ready = false;
    }


    // the call results waiting on Steam ( held , or they're collected before they come back )
    static readonly List<object> waiting = new List<object>();

    static void Call<T>( SteamAPICall_t call , Action<T> then )
    {
        CallResult<T> result = null;
        result = CallResult<T>.Create( ( r , failed ) => {
            waiting.Remove( result );
            if ( failed ) {
                Debug.LogWarning( "[Steam] " + typeof( T ).Name + " failed" );
                return;
            }
            then( r );
        } );
        result.Set( call );
        waiting.Add( result );
    }


    public static void PostAndFetch( string board , float seconds , int count , Action<List<Entry>> done )
    {
        if ( !Init() ) return;

        string boardName = BoardName( board );
        int ms = Mathf.RoundToInt( seconds * 1000 );

        Call<LeaderboardFindResult_t>( SteamUserStats.FindOrCreateLeaderboard( boardName ,
            ELeaderboardSortMethod.k_ELeaderboardSortMethodAscending ,
            ELeaderboardDisplayType.k_ELeaderboardDisplayTypeTimeMilliSeconds ) , found => {

            if ( found.m_bLeaderboardFound == 0 ) {
                Debug.LogWarning( "[Steam] Couldn't find or make leaderboard " + boardName );
                return;
            }

            var handle = found.m_hSteamLeaderboard;

            Call<LeaderboardScoreUploaded_t>( SteamUserStats.UploadLeaderboardScore( handle ,
                ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodKeepBest , ms , null , 0 ) , uploaded => {

                Debug.Log( $"[Steam] {boardName} : posted {seconds:0.00}s , rank {uploaded.m_nGlobalRankNew}" +
                           ( uploaded.m_bScoreChanged != 0 ? " ( a new best )" : "" ) );

                Call<LeaderboardScoresDownloaded_t>( SteamUserStats.DownloadLeaderboardEntries( handle ,
                    ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobal , 1 , count ) , downloaded => {

                    done( Entries( downloaded , uploaded.m_nGlobalRankNew , seconds ) );
                } );
            } );
        } );
    }


    public static void Fetch( string board , int count , Action<List<Entry>> done )
    {
        if ( !Init() ) return;

        string boardName = BoardName( board );

        Call<LeaderboardFindResult_t>( SteamUserStats.FindLeaderboard( boardName ) , found => {

            if ( found.m_bLeaderboardFound == 0 ) {
                done( new List<Entry>() ); // ( nobody's finished it yet )
                return;
            }

            Call<LeaderboardScoresDownloaded_t>( SteamUserStats.DownloadLeaderboardEntries( found.m_hSteamLeaderboard ,
                ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobal , 1 , count ) , downloaded => {

                done( Entries( downloaded , 0 , 0 ) );
            } );
        } );
    }


    // yourRank 0 : you're only in it if you're in the top
    static List<Entry> Entries( LeaderboardScoresDownloaded_t downloaded , int yourRank , float seconds )
    {
        var entries = new List<Entry>();
        CSteamID me = SteamUser.GetSteamID();
        bool youIn = false;

        for ( int i = 0; i < downloaded.m_cEntryCount; i++ ) {
            SteamUserStats.GetDownloadedLeaderboardEntry( downloaded.m_hSteamLeaderboardEntries , i , out LeaderboardEntry_t e , null , 0 );
            bool you = e.m_steamIDUser == me;
            youIn |= you;
            entries.Add( new Entry {
                rank = e.m_nGlobalRank ,
                name = SteamFriends.GetFriendPersonaName( e.m_steamIDUser ) ,
                time = e.m_nScore / 1000f ,
                you = you
            } );
        }

        // not in the top : you on the end , where you are
        if ( !youIn && yourRank > 0 ) {
            entries.Add( new Entry {
                rank = yourRank ,
                name = SteamFriends.GetPersonaName() ,
                time = seconds ,
                you = true
            } );
        }

        return entries;
    }

#endif
}
