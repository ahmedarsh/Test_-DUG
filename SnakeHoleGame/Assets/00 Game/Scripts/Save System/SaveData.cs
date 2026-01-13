using System.Collections.Generic;
using ShadyInspector;
using UnityEngine;
using Utilities;


public sealed class SaveData
{
    //===================================================
    // PRIVATE FIELDS
    //===================================================
    private static SaveData _instance = null;

    //===================================================
    // PROPERTIES
    //===================================================
    public static SaveData Instance
    {
        get
        {
            if (_instance is null)
            {
                _instance = new SaveData();
                SaveSystem.LoadProgress();
            } //if end

            return _instance;
        } //get end
    } //Property end

    //===================================================
    // FIELDS
    //===================================================
   // [Title("Game Settings")] [DisplayAsString]
   // public Money Coins = new Money(0);

    [DisplayAsString] public bool Music = true;
    [DisplayAsString] public bool SFX = true;
    [DisplayAsString] public bool Haptic = true;

    [Space] [Title("Game Values")] [DisplayAsString]
    public int CurrentMajorLevel = 1;
   
    public bool RemoveAds;
 
    public int LastCompletedLevel = 1;
  
    public bool RateClicked=false;
    

    // ========== NEW FIELDS FOR SNAKE HOLE GAME ==========
    [Space] [Title("Snake Hole Game Fields")]
    [DisplayAsString] public Money Coins ; // Player coins/currency
    [DisplayAsString] public int DisplayLevelNumber = 1; // Displayed level number (increments forever in infinite)
    [DisplayAsString] public int CurrentLevelFileId = 1; // Actual level file ID to load
    public string InfiniteLast3History = ""; // JSON array of last 3 selected level file IDs in infinite mode
    public string LevelStartCountsJson = "{}"; // Dictionary<int, int> serialized as JSON: levelFileId -> total starts
    public string LevelFailCountsJson = "{}"; // Dictionary<int, int> serialized as JSON: levelFileId -> total fails
    public string LevelDesignSentFlagsJson = "{}"; // Dictionary<int, bool> serialized as JSON: levelFileId -> design event sent flag
    public int UnlockedStorageSlotsCount = 3; // Number of unlocked storage slots (default 3, max 5)
    public long LastAdShownUnix = 0; // Unix timestamp of last ad shown (for resume interstitial rule)

    public SaveData()
     {
// #if UNITY_ANDROID
//         StreamingLevels = "MidLevels";  // For Android
// #elif UNITY_IOS
//             StreamingLevels = "EasyLevels"; // For iOS
// #else
//             StreamingLevels = "EasyLevels"; // Default (either iOS or fallback)
// #endif
        // Initialize Snake Hole Game fields
        if (DisplayLevelNumber == 0) DisplayLevelNumber = CurrentMajorLevel;
        if (CurrentLevelFileId == 0) CurrentLevelFileId = 1;
        if (UnlockedStorageSlotsCount == 0) UnlockedStorageSlotsCount = 3;
     }

    private SaveData(SaveData data)
    {
        Music  = data.Music;
        SFX    = data.SFX;
        Haptic = data.Haptic;

       // Coins      = data.Coins;
        CurrentMajorLevel      = data.CurrentMajorLevel;
       
        RemoveAds = data.RemoveAds;
       
        LastCompletedLevel = data.LastCompletedLevel;
        RateClicked = data.RateClicked;
        
        // Snake Hole Game fields
        Coins = data.Coins;
        DisplayLevelNumber = data.DisplayLevelNumber;
        CurrentLevelFileId = data.CurrentLevelFileId;
        InfiniteLast3History = data.InfiniteLast3History;
        LevelStartCountsJson = data.LevelStartCountsJson;
        LevelFailCountsJson = data.LevelFailCountsJson;
        LevelDesignSentFlagsJson = data.LevelDesignSentFlagsJson;
        UnlockedStorageSlotsCount = data.UnlockedStorageSlotsCount;
        LastAdShownUnix = data.LastAdShownUnix;

    }//CopyConstructor() end
    

    public SaveData CreateSaveObject() => new SaveData(_instance);

    public void Reset() => _instance = new SaveData();

}//class end