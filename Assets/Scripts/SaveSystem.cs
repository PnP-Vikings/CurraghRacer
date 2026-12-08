using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Calendar;
using UnityEngine;
using League;
using UnityEngine.SceneManagement;

[System.Serializable]
public class SaveData
{
    [Header("Save Metadata")]
    public string saveName = "Save Slot";
    public string saveDate;
    public float playTime =0f;
    public int saveVersion = 1;

    [Header("Player Data")]
    public PlayerSaveData playerData;
    
    [Header("League Data")]
    public LeagueSaveData leagueData;
    
    [Header("Game Progress")]
    public GameProgressData gameProgress;
    
    [Header("Calendar Data")]
    public CalendarSaveData calendarData;
    
    [Header("Time Data")]
    public TimeSaveData timeData;
    
    [Header("Bill Data")]
    public BillSaveData billData;
    
    [Header("Team Manager Data")]
    public TeamManagerSaveData teamManagerData;
    
    [Header("Decision Card Data")]
    public DecisionCardSaveData decisionCardData;   
    
    

    public SaveData()
    {
        saveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        playerData = new PlayerSaveData();
        leagueData = new LeagueSaveData();
        gameProgress = new GameProgressData();
        calendarData = new CalendarSaveData();
        billData = new BillSaveData();
        teamManagerData = new TeamManagerSaveData();
        decisionCardData = new DecisionCardSaveData();
        timeData = new TimeSaveData();
    }
}

[System.Serializable]
public class PlayerSaveData
{
    public float energy = 100f;
    public float coins = 50f;
    public TeamMemberSaveData[] teamMembers;
    public string currentTeamName;
    public List<FridgeItem> playerFridgeItems = new List<FridgeItem>();
    public int fridgeLevel = 1;
}

[System.Serializable]
public class BillSaveData
{
    public List<Bill> bills;
    public List<Bill> recurringPaidBills;
}

[System.Serializable]
public class DecisionCardSaveData
{
    public List<CardHistoryEntry> cardHistory;
    
    public DecisionCardSaveData()
    {
        cardHistory = new List<CardHistoryEntry>();
    }
}

[System.Serializable]
public class CardHistoryEntry
{
    public string cardTitle;
    public int lastShownDay;
    
    public CardHistoryEntry() { }
    
    public CardHistoryEntry(string title, int day)
    {
        cardTitle = title;
        lastShownDay = day;
    }
}

[System.Serializable]
public class TeamManagerSaveData 
{
  [System.NonSerialized] public Team playerTeam;
  [System.NonSerialized] public TeamMember teamManager;
  public TeamMemberSaveData[] activeCrewMembers;
  public TeamMemberSaveData[] benchTeamMembers;
  [System.NonSerialized] public List<HireableTeamMembers> racersForHire;
  public List<string> racersForHireNames = new List<string>();
  public bool isAllActiveTeamMembersHealthy = false;

  public TeamManagerSaveData() {}
  
  public TeamManagerSaveData(TeamManager manager)
  {
      playerTeam = manager.playerTeam;
      teamManager = manager.teamManager;
      
      // Convert active crew members to save data
      if (manager.activeCrewMembers != null && manager.activeCrewMembers.Count > 0)
      {
          activeCrewMembers = new TeamMemberSaveData[manager.activeCrewMembers.Count];
          for (int i = 0; i < manager.activeCrewMembers.Count; i++)
          {
              if (manager.activeCrewMembers[i] != null)
              {
                  activeCrewMembers[i] = new TeamMemberSaveData(manager.activeCrewMembers[i]);
              }
          }
      }
      else
      {
          activeCrewMembers = new TeamMemberSaveData[0];
      }
      
      // Convert bench team members to save data
      if (manager.benchTeamMembers != null && manager.benchTeamMembers.Count > 0)
      {
          benchTeamMembers = new TeamMemberSaveData[manager.benchTeamMembers.Count];
          for (int i = 0; i < manager.benchTeamMembers.Count; i++)
          {
              if (manager.benchTeamMembers[i] != null)
              {
                  benchTeamMembers[i] = new TeamMemberSaveData(manager.benchTeamMembers[i]);
              }
          }
      }
      else
      {
          benchTeamMembers = new TeamMemberSaveData[0];
      }
      
      racersForHire = manager.racersForHire != null ? new List<HireableTeamMembers>(manager.racersForHire) : new List<HireableTeamMembers>();
      if (manager.racersForHire != null)
      {
          racersForHireNames = manager.racersForHire.Where(r => r != null).Select(r => r.memberName).ToList();
      }
      else
      {
          racersForHireNames = new List<string>();
      }
      isAllActiveTeamMembersHealthy = manager.isAllActiveTeamMembersHealthy;
  }
 
}


[System.Serializable]
public class TeamMemberSaveData
{
    public string memberName;
    public string memberDescription;
    public string memberIconName;
    public int age;
    public string attitude;
    public CharacterStatsSaveData stats;
    public int level;
    public int experience;
    public int racesAvailableFor;
    public TeamMemberFitness fitnessStatus;
    public Happiness happiness;
    
    public TeamMemberSaveData() { }
    
    public TeamMemberSaveData(TeamMember member)
    {
        memberName = member.memberName;
        memberDescription = member.memberDescription;
        memberIconName = member.memberIcon != null ? member.memberIcon.name : string.Empty;
        age = member.age;
        attitude = member.attitude.ToString();
        stats = new CharacterStatsSaveData(member.characterStats);
        level = member.level;
        experience = member.experience;
        racesAvailableFor = member.racesAvailableFor;
        
        // Deep copy fitness status
        if (member.fitness != null)
        {
            fitnessStatus = new TeamMemberFitness
            {
                currentFitness = member.fitness.currentFitness,
                maxFitness = member.fitness.maxFitness,
                recoveryRate = member.fitness.recoveryRate,
                HungerLevel = member.fitness.HungerLevel,
                maxHungerLevel = member.fitness.maxHungerLevel,
                injuryStatus = member.fitness.injuryStatus,
                currentPhysicalState = member.fitness.currentPhysicalState
            };
        }
        
        // Deep copy happiness
        if (member.happiness != null)
        {
            happiness = new Happiness
            {
                currentHappiness = member.happiness.currentHappiness,
                maxHappiness = member.happiness.maxHappiness,
                currentMood = member.happiness.currentMood
            };
        }
    }
}



[System.Serializable]
public class CharacterStatsSaveData
{
    public float strength;
    public float stamina;
    public float technique;
    public float teamWork;
    
    public CharacterStatsSaveData() { }
    
    public CharacterStatsSaveData(CharacterStats stats)
    {
        strength = stats.strength;
        stamina = stats.stamina;
        technique = stats.technique;
        teamWork = stats.teamWork;
    }
    
    public CharacterStats ToCharacterStats()
    {
        return new CharacterStats(strength, stamina, technique, teamWork);
    }
}

[System.Serializable]
public class LeagueSaveData
{
    public string currentLeagueName;
    public bool playerHasJoined;
    [System.NonSerialized] public League.League[] leagues;
    public LeagueInfoSaveData[] allLeagues;
    public TeamSaveData[] allTeams;
    public int currentRaceIndex;
}

[System.Serializable]
public class LeagueInfoSaveData
{
    public string leagueName;
    public string description;
    public bool isActive;
    public bool playerHasJoined;
    public int currentRace;
    public int currentSeason;
    public bool isFinished;
    public int maxRaceDays;
    public int leagueRaceEntryCost;
    public bool isPromotionRelegation;
    public int numberOfTeamsToPromoteRelegate;
    public int maxNumberOfBoatsPerRace;
    public int repeatCount;
    public int maxExperienceGivenPerRace;
    public string tournamentStartDate;
    public TeamStandingSaveData[] standings;
    public RaceDayFormationSaveData[] raceSchedule;
}

[System.Serializable]
public class TeamStandingSaveData
{
    public string teamName;
    public int position;
    public int points;
    public int wins;
}

[System.Serializable]
public class RaceEntrySaveData
{
    public string[] teamNames;
    public int[] positions;
    public bool processed = false;
}

[System.Serializable]
public class RaceDayFormationSaveData
{
    [System.NonSerialized] public List<Race> races;
    public List<RaceEntrySaveData> raceEntries = new List<RaceEntrySaveData>();
    public bool processed = false;

    public RaceDayFormationSaveData()
    {
        races = new List<Race>();
        raceEntries = new List<RaceEntrySaveData>();
    }
}

[System.Serializable]
public class TeamSaveData
{
    public string teamName;
    public string teamDescription;
    public string teamType;
    public int teamQuality;
    public int teamExperience;
    public float currentForm;
    public List<int> recentResults;
    public SeasonStatsSaveData currentSeasonStats;
    public SeasonStatsSaveData lifetimeStats;
    public TeamMemberManagerSaveData teamManager;
    public TeamMemberSaveData[] teamMembers;
    public TeamMemberSaveData[] bench;
    public ColorSaveData teamColor;
    
    public TeamSaveData()
    {
        recentResults = new List<int>();
        currentSeasonStats = new SeasonStatsSaveData();
        lifetimeStats = new SeasonStatsSaveData();
        teamColor = new ColorSaveData();
    }
}

[System.Serializable]
public class TeamMemberManagerSaveData : TeamMemberSaveData
{
    public TeamMemberManagerSaveData() { }

    public TeamMemberManagerSaveData(TeamMember member) : base(member) { }
}
  

[System.Serializable]
public class ColorSaveData
{
    public float r, g, b, a;
    
    public ColorSaveData() { }
    
    public ColorSaveData(Color color)
    {
        r = color.r;
        g = color.g;
        b = color.b;
        a = color.a;
    }
    
    public Color ToColor()
    {
        return new Color(r, g, b, a);
    }
}

[System.Serializable]
public class SeasonStatsSaveData
{
    public List<int> finishes;
    
    public SeasonStatsSaveData()
    {
        finishes = new List<int>();
    }
}

[System.Serializable]
public class RaceSaveData
{
    public string raceName;
    public string raceSceneName;
    public DateTime raceDate;
    public bool isCompleted;
    public TeamSaveData[] participatingTeams;
    public int[] finalPositions;
}

[System.Serializable]
public class GameProgressData
{
    public bool gameStarted;
    public float difficulty = 1f;
    public bool loadedRaceScene;
    public bool playerIsBusy;
    [System.NonSerialized] public Dictionary<string, bool> unlockedFeatures;
    public bool playerHasBeenShownIntro = false;
    public bool playerHasBeenShownWarningAboutDebt = false;
    
    public bool hasPlayerCompletedRace = false;
    
    //TUTORIAL STUFF
    public bool showTutorial = false;
    public bool isTutorialCompleted = false;
    public List<TutorialTask> tutorialTasks = new List<TutorialTask>();
    
    // Store Variables
    public bool hasSpawnedItemsToday = false;
    public List<SavedStoreItem> spawnedItemsForToday = new List<SavedStoreItem>();
    
    public GameProgressData()
    {
        unlockedFeatures = new Dictionary<string, bool>();
        tutorialTasks = new List<TutorialTask>();
        spawnedItemsForToday = new List<SavedStoreItem>();
    }
}

[System.Serializable]
public class CalendarSaveData
{
    public string currentDate;
    public CompletedRaceSaveData[] completedRaces;
    public DayEventSaveData[] scheduledEvents;
}

[System.Serializable]
public class TimeSaveData
{
    public float timeOfDay;
}
[System.Serializable]
public class CompletedRaceSaveData
{
    public string leagueName;
    public string raceName;
    public string raceDate;
    public int playerPosition;
    public int totalParticipants;
    public string trackName;
    public float raceTime;
    public int pointsEarned;
    public string[] participantNames;
}

[System.Serializable]
public class DayEventSaveData
{
    public string eventName;
    public string eventType;
    public string eventDate;
    public bool isCompleted;
}

public class SaveSystem : MonoBehaviour
{
    public static SaveSystem Instance { get; private set; }

    [Header("Save Settings")]
    public int maxSaveSlots = 5;
    public string saveFileName = "CurraghRacerSave";

    [Header("Load State")]
    [SerializeField] private bool _wasLoadedFromSave = false;
    [SerializeField] private bool _isNewGame = false;
    private string _pendingNewGameSaveName = null;
    
    /// <summary>
    /// Indicates whether the current game session was loaded from a save file
    /// </summary>
    public bool WasLoadedFromSave => _wasLoadedFromSave;
    
    public bool IsNewGame => _isNewGame;

    private string SaveDirectory => Path.Combine(Application.persistentDataPath, "Saves");
    
    private SaveData _lastSaveData; // Cache the last save to restore after scene changes

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Create save directory if it doesn't exist
            if (!Directory.Exists(SaveDirectory))
            {
                Directory.CreateDirectory(SaveDirectory);
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void OnEnable()
    {
        // Subscribe to scene loaded events to restore team stats after scene transitions
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }
    
    private void OnDisable()
    {
        // Unsubscribe from scene loaded events
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    /// <summary>
    /// Called whenever a scene is unloaded - ensures the cached save data is updated with the latest runtime state
    /// before any new scene loads and attempts to restore from cache
    /// </summary>
    private void OnSceneUnloaded(Scene scene)
    {
        if (!_isNewGame && GameManager.Instance != null && LeagueController.Instance != null)
        {
            UpdateCachedSaveData();
        }
    }
    
    /// <summary>
    /// Called whenever a scene is loaded - restores team stats from the cached save
    /// This prevents ScriptableObject data loss when scenes reload
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Check if we have a pending new game initialization (called from main menu)
        if (_isNewGame && !string.IsNullOrEmpty(_pendingNewGameSaveName))
        {
            Debug.Log($"[SaveSystem.OnSceneLoaded] Completing new game initialization after scene load");
            
            // Now that managers exist, complete the new game setup
            InitializeNewGameState();
            
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResetTotalPlayTime();
            }
            
            if(LeagueController.Instance != null)
            {
                foreach(var league in LeagueController.Instance.leagues)
                {
                    foreach(var team in league.teams)
                    {
                        team.ResetForNewGame();
                    }
                }
            }
            
            // Create and save new game data
            SaveData newGameData = CreateFreshSaveData(_pendingNewGameSaveName);
            ApplySaveData(newGameData);
            
            // Save to the first available slot
            int availableSlot = FindFirstAvailableSlot();
            if (availableSlot == -1)
            {
                availableSlot = 0;
            }
            
            // Save the new game
            bool saveSuccess = SaveGame(availableSlot, _pendingNewGameSaveName);
            
            if (saveSuccess)
            {
                Debug.Log($"New game completed successfully in slot {availableSlot}");
            }
            else
            {
                Debug.LogError("Failed to save new game data after scene load");
            }
            
            // Clear the pending flag
            _pendingNewGameSaveName = null;
            return;
        }
        
        // Only restore if we have cached save data
        if (_lastSaveData != null && LeagueController.Instance != null)
        {
            Debug.Log($"[SaveSystem.OnSceneLoaded] Scene '{scene.name}' loaded - restoring data from cache");
            
            // Restore league team data from the cached save
            if (_lastSaveData.leagueData?.allTeams != null)
            {
                RestoreTeamsData(_lastSaveData.leagueData.allTeams);
                Debug.Log($"[SaveSystem.OnSceneLoaded] Restored {_lastSaveData.leagueData.allTeams.Length} teams from cache");
            }
            
            // Restore leagues data
            if (_lastSaveData.leagueData?.allLeagues != null)
            {
                RestoreLeaguesData(_lastSaveData.leagueData.allLeagues);
            }

            // Restore current league selection
            if (!string.IsNullOrEmpty(_lastSaveData.leagueData?.currentLeagueName))
            {
                var league = LeagueController.Instance.FindLeagueByName(_lastSaveData.leagueData.currentLeagueName);
                if (league != null)
                {
                    LeagueController.Instance.SetCurrentLeague(league);
                    league.playerHasJoined = _lastSaveData.leagueData.playerHasJoined;
                    league.currentRace = _lastSaveData.leagueData.currentRaceIndex;
                }
            }

            // Restore TeamManager data (including racersForHire) from the cached save
            if (TeamManager.Instance != null && _lastSaveData.teamManagerData != null)
            {
                RestoreTeamManagerData(_lastSaveData.teamManagerData);
                Debug.Log($"[SaveSystem.OnSceneLoaded] Restored TeamManager data from cache");
            }
        }
    }

    /// <summary>
    /// Save game data to a specific slot
    /// </summary>
    public bool SaveGame(int slotIndex, string saveName = "")
    {
        if (slotIndex < 0 || slotIndex >= maxSaveSlots)
        {
            Debug.LogError($"Invalid save slot index: {slotIndex}. Must be between 0 and {maxSaveSlots - 1}");
            return false;
        }

        try
        {
            SaveData saveData = CreateSaveData();

            if (!string.IsNullOrEmpty(saveName))
            {
                saveData.saveName = saveName;
            }
            
            // CRITICAL: Cache the save data so it can be restored when scenes reload
            // This prevents team stats from being wiped when ScriptableObjects reload
            _lastSaveData = saveData;
            Debug.Log($"[SaveGame] Cached save data with {saveData.leagueData?.allTeams?.Length ?? 0} teams");

            string filePath = GetSaveFilePath(slotIndex);
            string jsonData = JsonUtility.ToJson(saveData, true);
            File.WriteAllText(filePath, jsonData);

            Debug.Log($"Game saved successfully to slot {slotIndex}: {filePath}");
            return true;
        }
        catch( Exception e )
        {
            Debug.LogError($"Failed to save game to slot {slotIndex}: {e.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Updates the cached save data with the current game state
    /// This prevents the cache from overwriting recent changes during scene loads
    /// </summary>
    public void UpdateCachedSaveData()
    {
        try
        {
            if (GameManager.Instance != null && LeagueController.Instance != null)
            {
                SaveData updatedData = CreateSaveData();
                _lastSaveData = updatedData;
                Debug.Log($"[UpdateCachedSaveData] Cached save data updated with current game state");
            }
            else if (_lastSaveData != null)
            {
                SaveData updatedData = CreateSaveData();
                _lastSaveData = updatedData;
                Debug.Log($"[UpdateCachedSaveData] Cached save data updated with current game state");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[UpdateCachedSaveData] Failed to update cached save data: {e.Message}");
        }
    }

    /// <summary>
    /// Load game data from a specific slot
    /// </summary>
    public bool LoadGame(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= maxSaveSlots)
        {
            Debug.LogError($"Invalid save slot index: {slotIndex}. Must be between 0 and {maxSaveSlots - 1}");
            return false;
        }

        string filePath = GetSaveFilePath(slotIndex);

        if (!File.Exists(filePath))
        {
            Debug.LogWarning($"No save file found at slot {slotIndex}: {filePath}");
            return false;
        }

        try
        {
            string jsonData = File.ReadAllText(filePath);
            if (string.IsNullOrWhiteSpace(jsonData))
            {
                Debug.LogError($"Save file at slot {slotIndex} is empty or unreadable: {filePath}");
                return false;
            }
            SaveData saveData = JsonUtility.FromJson<SaveData>(jsonData);
            if (saveData == null)
            {
                Debug.LogError($"Failed to deserialize save file at slot {slotIndex}: {filePath}");
                return false;
            }

            // Set the flags before applying save data
            _wasLoadedFromSave = true;
            _isNewGame = false;

            // Apply with extra safety
            try
            {
                ApplySaveData(saveData);
            }
            catch (Exception inner)
            {
                Debug.LogError($"Exception while applying save data for slot {slotIndex}: {inner}");
                return false;
            }

            Debug.Log($"Game loaded successfully from slot {slotIndex}");
            return true;
        }
        catch( Exception e )
        {
            Debug.LogError($"Failed to load game from slot {slotIndex}: {e}");
            return false;
        }
    }

    /// <summary>
    /// Get save data preview for a specific slot without loading it
    /// </summary>
    public SaveData GetSavePreview(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= maxSaveSlots)
        {
            return null;
        }

        string filePath = GetSaveFilePath(slotIndex);

        if (!File.Exists(filePath))
        {
            return null;
        }

        try
        {
            string jsonData = File.ReadAllText(filePath);
            return JsonUtility.FromJson<SaveData>(jsonData);
        }
        catch( Exception e )
        {
            Debug.LogError($"Failed to preview save slot {slotIndex}: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Delete a save slot
    /// </summary>
    public bool DeleteSave(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= maxSaveSlots)
        {
            Debug.LogError($"Invalid save slot index: {slotIndex}");
            return false;
        }

        string filePath = GetSaveFilePath(slotIndex);

        if (!File.Exists(filePath))
        {
            Debug.LogWarning($"No save file to delete at slot {slotIndex}");
            return false;
        }

        try
        {
            File.Delete(filePath);
            Debug.Log($"Save slot {slotIndex} deleted successfully");
            return true;
        }
        catch( Exception e )
        {
            Debug.LogError($"Failed to delete save slot {slotIndex}: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Check if a save slot exists
    /// </summary>
    public bool SaveSlotExists(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= maxSaveSlots)
        {
            return false;
        }

        return File.Exists(GetSaveFilePath(slotIndex));
    }

    /// <summary>
    /// Get all available save slots with their preview data
    /// </summary>
    public SaveSlotInfo[] GetAllSaveSlots()
    {
        SaveSlotInfo[] slots = new SaveSlotInfo[maxSaveSlots];

        for (int i = 0; i < maxSaveSlots; i++)
        {
            slots[i] = new SaveSlotInfo
            {
                slotIndex = i,
                exists = SaveSlotExists(i),
                saveData = GetSavePreview(i)
            };
        }

        return slots;
    }

    private string GetSaveFilePath(int slotIndex)
    {
        return Path.Combine(SaveDirectory, $"{saveFileName}_Slot{slotIndex:D2}.json");
    }

    private SaveData CreateSaveData()
    {
        SaveData saveData = new SaveData();

        // Save player data
        if (PlayerManager.Instance != null)
        {
            saveData.playerData.energy = PlayerManager.Instance.energy;
            saveData.playerData.coins = PlayerManager.Instance.coins;
            saveData.playerData.fridgeLevel = PlayerManager.Instance.GetFridgeLevel();
            saveData.playerData.playerFridgeItems = PlayerManager.Instance.GetFridgeItems() != null
                ? new List<FridgeItem>(PlayerManager.Instance.GetFridgeItems())
                : new List<FridgeItem>();

            if (PlayerManager.Instance.team != null)
            {
                saveData.playerData.teamMembers = new TeamMemberSaveData[PlayerManager.Instance.team.Count];
                for (int i = 0; i < PlayerManager.Instance.team.Count; i++)
                {
                    saveData.playerData.teamMembers[i] = new TeamMemberSaveData(PlayerManager.Instance.team[i]);
                }
            }

            if (PlayerManager.Instance.playerTeam != null)
            {
                saveData.playerData.currentTeamName = PlayerManager.Instance.playerTeam.teamName;
            }
        }

        // Save league data
        if (LeagueController.Instance != null)
        {
            // Ensure currentLeague is valid
            if (LeagueController.Instance.currentLeague == null)
            {
                if (LeagueController.Instance.leagues != null && LeagueController.Instance.leagues.Length > 0 && LeagueController.Instance.leagues[0] != null)
                {
                    LeagueController.Instance.currentLeague = LeagueController.Instance.leagues[0];
                }
                else if (LeagueController.Instance.defaultLeagues != null && LeagueController.Instance.defaultLeagues.Length > 0 && LeagueController.Instance.defaultLeagues[0] != null)
                {
                    LeagueController.Instance.currentLeague = LeagueController.Instance.defaultLeagues[0];
                }
            }

            if (LeagueController.Instance.currentLeague != null)
            {
                saveData.leagueData.currentLeagueName = LeagueController.Instance.currentLeague.leagueName;
                saveData.leagueData.currentRaceIndex = LeagueController.Instance.currentLeague.currentRace;
                saveData.leagueData.playerHasJoined = LeagueController.Instance.currentLeague.playerHasJoined;
            }

            // Save all leagues with comprehensive data
            List<League.League> leaguesToSave = LeagueController.Instance.GetAllLeagues();
            if (leaguesToSave != null && leaguesToSave.Count > 0)
            {
                List<LeagueInfoSaveData> allLeagues = new List<LeagueInfoSaveData>();
                List<TeamSaveData> allTeams = new List<TeamSaveData>();
                HashSet<string> savedTeamNames = new HashSet<string>();

                foreach (var league in leaguesToSave)
                {
                    if (league == null) continue;

                    // Save league information
                    LeagueInfoSaveData leagueInfo = new LeagueInfoSaveData
                    {
                        leagueName = league.leagueName,
                        description = league.description,
                        isActive = league.isActive,
                        playerHasJoined = league.playerHasJoined,
                        currentRace = league.currentRace,
                        currentSeason = league.currentSeason,
                        isFinished = league.isFinished,
                        maxRaceDays = league.maxRaceDays,
                        leagueRaceEntryCost = league.leagueRaceEntryCost,
                        isPromotionRelegation = league.isPromotionRelegation,
                        numberOfTeamsToPromoteRelegate = league.numberOfTeamsToPromoteRelegate,
                        maxNumberOfBoatsPerRace = league.maxNumberOfBoatsPerRace,
                        repeatCount = league.repeatCount,
                        maxExperienceGivenPerRace = league.maxExperienceGivenPerRace,
                        tournamentStartDate = league.tournamentStartDate.ToString("yyyy-MM-dd HH:mm:ss")
                    };

                    // Save league standings
                    if (league.standings != null)
                    {
                        leagueInfo.standings = new TeamStandingSaveData[league.standings.Length];
                        for (int i = 0; i < league.standings.Length; i++)
                        {
                            leagueInfo.standings[i] = new TeamStandingSaveData
                            {
                                teamName = league.standings[i].team != null ? league.standings[i].team.teamName : "",
                                position = league.standings[i].position,
                                points = league.standings[i].points,
                                wins = league.standings[i].wins
                            };
                        }
                    }
                    
                    // Save Race Schedule
                    if (league.raceDays != null)
                    {
                        leagueInfo.raceSchedule = new RaceDayFormationSaveData[league.raceDays.Length];
                        for (int i = 0; i < league.raceDays.Length; i++)
                        {
                            if (league.raceDays[i] == null) continue;
                            var formationSave = new RaceDayFormationSaveData
                            {
                                races = league.raceDays[i].races != null ? new List<Race>(league.raceDays[i].races) : new List<Race>(),
                                processed = league.raceDays[i].processed,
                                raceEntries = new List<RaceEntrySaveData>()
                            };
                            if (league.raceDays[i].races != null)
                            {
                                foreach (var race in league.raceDays[i].races)
                                {
                                    if (race != null)
                                    {
                                        formationSave.raceEntries.Add(new RaceEntrySaveData
                                        {
                                            teamNames = race.teams != null ? race.teams.Where(t => t != null).Select(t => t.teamName).ToArray() : new string[0],
                                            positions = race.positions,
                                            processed = race.processed
                                        });
                                    }
                                }
                            }
                            leagueInfo.raceSchedule[i] = formationSave;
                        }
                    }

                    allLeagues.Add(leagueInfo);

                    // Save all teams from this league
                    if (league.teams != null)
                    {
                        foreach (var team in league.teams)
                        {
                            if (team != null && savedTeamNames.Add(team.teamName))
                            {
                                allTeams.Add(CreateTeamSaveData(team));
                            }
                        }
                    }
                }
                saveData.leagueData.leagues = LeagueController.Instance.leagues;
                saveData.leagueData.allLeagues = allLeagues.ToArray();
                saveData.leagueData.allTeams = allTeams.ToArray();
            }
        }

        // Save game progress
        if (GameManager.Instance != null)
        {
            saveData.gameProgress.gameStarted = GameManager.Instance.GetGameStarted();
            saveData.gameProgress.playerIsBusy = GameManager.Instance.playerIsBusy;
            saveData.gameProgress.playerHasBeenShownIntro = GameManager.Instance.GetHasBeenShownIntro();
            saveData.gameProgress.playerHasBeenShownWarningAboutDebt =
                GameManager.Instance.GetHasBeenShownWarningAboutDebt();
            saveData.gameProgress.showTutorial = GameManager.Instance.IsTutorialModeActive();
            saveData.gameProgress.isTutorialCompleted = GameManager.Instance.IsTutorialModeCompleted();
            saveData.gameProgress.tutorialTasks = GameManager.Instance.GetTutorialTasks();
            saveData.gameProgress.hasSpawnedItemsToday = GameManager.Instance.GetHasSpawnedShopItemsToday();
            saveData.gameProgress.spawnedItemsForToday = GameManager.Instance.GetSpawnedItemsToday() != null
                ? new List<SavedStoreItem>(GameManager.Instance.GetSpawnedItemsToday())
                : new List<SavedStoreItem>();
            Debug.Log($"Show Tutorial was saved as in create save data {saveData.gameProgress.showTutorial}");
        }

        if (RaceManager.Instance != null)
        {
            saveData.gameProgress.difficulty = RaceManager.Instance.difficulty;
            saveData.gameProgress.loadedRaceScene = RaceManager.Instance.loadedRaceScene;
            saveData.gameProgress.hasPlayerCompletedRace = RaceManager.Instance.hasPlayerCompletedRace;
        }

        // Save calendar data
        if (TimeManager.Instance != null)
        {
            saveData.calendarData.currentDate = TimeManager.Instance.GetCurrentDate().ToString("yyyy-MM-dd");
        }
        
        // Save play time
        if (GameManager.Instance != null)
        {
            saveData.playTime = GameManager.Instance.GetTotalPlayTime();
        }
        
        // Save Bills 
        if (BillsController.Instance != null)
        {
            BillSaveData billData = new BillSaveData
            {
                bills = BillsController.Instance.bills != null ? new List<Bill>(BillsController.Instance.bills) : new List<Bill>(),
                recurringPaidBills = BillsController.Instance.recurringPaidBills != null ? new List<Bill>(BillsController.Instance.recurringPaidBills) : new List<Bill>()
            };
            saveData.billData = billData;
        }
        
        // Save Team Manager Data
        if (TeamManager.Instance != null)
        {
            saveData.teamManagerData = new TeamManagerSaveData(TeamManager.Instance);
        }
        
        // Save Decision Card Data
        if (DecisionCardManager.Instance != null)
        {
            saveData.decisionCardData = new DecisionCardSaveData();
            saveData.decisionCardData.cardHistory = DecisionCardManager.Instance.GetCardHistory();
        }

        // Save time data
        if (TimeManager.Instance != null)
        {
            saveData.timeData.timeOfDay = TimeManager.Instance.GetTimeOfDay();
        }
        
        return saveData;
    }

    private void ApplySaveData(SaveData saveData)
    {
        if (saveData == null)
        {
            Debug.LogError("ApplySaveData received null SaveData. Aborting.");
            return;
        }
        // CRITICAL: Cache the save data immediately so it can be restored when scenes reload
        // This prevents team stats from being wiped when ScriptableObjects reload
        _lastSaveData = saveData;
        Debug.Log($"[ApplySaveData] Cached save data with {saveData.leagueData?.allTeams?.Length ?? 0} teams");
        
        // Apply player data
        if (PlayerManager.Instance != null && saveData.playerData != null)
        {
            PlayerManager.Instance.energy = saveData.playerData.energy;
            PlayerManager.Instance.coins = saveData.playerData.coins;
            PlayerManager.Instance.SetFridgeLevel(saveData.playerData.fridgeLevel);
            PlayerManager.Instance.SetFridgeItems(saveData.playerData.playerFridgeItems != null
                ? saveData.playerData.playerFridgeItems
                : new List<FridgeItem>());

            // Restore team members
            if (saveData.playerData.teamMembers != null && PlayerManager.Instance.team != null)
            {
                for (int i = 0; i < Mathf.Min(saveData.playerData.teamMembers.Length, PlayerManager.Instance.team.Count); i++)
                {
                    RestoreTeamMember(PlayerManager.Instance.team[i], saveData.playerData.teamMembers[i]);
                }
            }
        }

        // Apply league data
        if (LeagueController.Instance != null && saveData.leagueData != null)
        {
            if (LeagueController.Instance.leagues == null || LeagueController.Instance.leagues.Length == 0)
            {
                LeagueController.Instance.leagues = LeagueController.Instance.defaultLeagues;
            }

            // Check if saved current league or any saved league is the tutorial league
            bool isTutorialLeagueSaved = (!string.IsNullOrEmpty(saveData.leagueData.currentLeagueName) &&
                LeagueController.Instance.tutorialLeague != null &&
                string.Equals(saveData.leagueData.currentLeagueName, LeagueController.Instance.tutorialLeague.leagueName, StringComparison.OrdinalIgnoreCase)) ||
                (saveData.leagueData.allLeagues != null && LeagueController.Instance.tutorialLeague != null &&
                saveData.leagueData.allLeagues.Any(l => l != null && string.Equals(l.leagueName, LeagueController.Instance.tutorialLeague.leagueName, StringComparison.OrdinalIgnoreCase)));

            if (isTutorialLeagueSaved)
            {
                LeagueController.Instance.AddTutorialLeagueToList();
            }

            // IMPORTANT: Restore teams FIRST so their stats are available when restoring league standings
            if (saveData.leagueData.allTeams != null)
            {
                RestoreTeamsData(saveData.leagueData.allTeams);
            }
            
            // Now restore leagues with their complete data (including standings)
            if (saveData.leagueData.allLeagues != null)
            {   
                RestoreLeaguesData(saveData.leagueData.allLeagues);
            }

            // Find and set current league
            if (!string.IsNullOrEmpty(saveData.leagueData.currentLeagueName))
            {
                var league = LeagueController.Instance.FindLeagueByName(saveData.leagueData.currentLeagueName);
                if (league != null)
                {
                    LeagueController.Instance.SetCurrentLeague(league);
                    league.playerHasJoined = saveData.leagueData.playerHasJoined;
                    league.currentRace = saveData.leagueData.currentRaceIndex;
                    LeagueController.Instance.currentLeague.RecalculateStandings();
                    Debug.Log($"[ApplySaveData] Restored current league '{league.leagueName}' (Joined: {league.playerHasJoined}, Race: {league.currentRace})");
                }
                else
                {
                    Debug.LogWarning($"[ApplySaveData] Could not find saved current league '{saveData.leagueData.currentLeagueName}'!");
                }
            }
            else if (LeagueController.Instance.currentLeague != null)
            {
                LeagueController.Instance.currentLeague.playerHasJoined = saveData.leagueData.playerHasJoined;
                LeagueController.Instance.currentLeague.currentRace = saveData.leagueData.currentRaceIndex;
            }
        }

        // Apply game progress
        if (saveData.gameProgress != null)
        {
            if (GameManager.Instance != null)
            {
                if (saveData.gameProgress.gameStarted)
                {
                    GameManager.Instance.SetGameStarted(saveData.gameProgress.gameStarted);
                }
                GameManager.Instance.SetHasBeenShownIntro(saveData.gameProgress.playerHasBeenShownIntro);
                GameManager.Instance.SetHasBeenShownWarningAboutDebt(saveData.gameProgress.playerHasBeenShownWarningAboutDebt);
                GameManager.Instance.SetPlayerBusy(saveData.gameProgress.playerIsBusy);
                GameManager.Instance.ActivateTutorialMode(saveData.gameProgress.showTutorial);
                GameManager.Instance.SetTutorialModeCompleted(saveData.gameProgress.isTutorialCompleted);
                GameManager.Instance.SetTutorialTasks(saveData.gameProgress.tutorialTasks);
                GameManager.Instance.SetHasSpawnedShopItemsToday(saveData.gameProgress.hasSpawnedItemsToday);
                GameManager.Instance.SetSpawnedItemsToday(saveData.gameProgress.spawnedItemsForToday != null
                    ? saveData.gameProgress.spawnedItemsForToday
                    : new List<SavedStoreItem>());
                
                Debug.Log($"Show Tutorial was Loaded as in apply save data {saveData.gameProgress.showTutorial}");
            }

            if (RaceManager.Instance != null)
            {
                RaceManager.Instance.difficulty = saveData.gameProgress.difficulty;
                RaceManager.Instance.loadedRaceScene = saveData.gameProgress.loadedRaceScene;
                RaceManager.Instance.hasPlayerCompletedRace = saveData.gameProgress.hasPlayerCompletedRace;
            }
        }

        // Apply calendar data
        if (TimeManager.Instance != null && saveData.calendarData != null)
        {
            if (!string.IsNullOrEmpty(saveData.calendarData.currentDate))
            {
                if (DateTime.TryParse(saveData.calendarData.currentDate, out DateTime savedDate))
                {
                    TimeManager.Instance.SetCurrentDate(savedDate);
                    Debug.Log($"Restored game date: {savedDate}");
                }
            }
        }

        // Update UI if needed
        if (PlayerManager.Instance?.playerStatsView != null)
        {
            PlayerManager.Instance.playerStatsView.UpdatePlayerStats();
        }
        
        // Apply Play Time
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetTotalPlayTime(saveData.playTime);
        }
        
        // Apply Bills Data
        if (BillsController.Instance != null && saveData.billData != null)
        {
            BillsController.Instance.bills = saveData.billData.bills != null ? new List<Bill>(saveData.billData.bills) : new List<Bill>();
            BillsController.Instance.recurringPaidBills = saveData.billData.recurringPaidBills != null ? new List<Bill>(saveData.billData.recurringPaidBills) : new List<Bill>();
            
            // Generate bills if this is a new game and bills are empty
            if (_isNewGame && BillsController.Instance.bills.Count == 0)
            {
                BillsController.Instance.GenerateBills();
            }
        }
        
        // Apply Team Manager Data
        if (TeamManager.Instance != null && saveData.teamManagerData != null)
        {
            if (saveData.teamManagerData.playerTeam != null)
            {
                TeamManager.Instance.playerTeam = saveData.teamManagerData.playerTeam;
            }
            else if (TeamManager.Instance.playerTeam == null)
            {
                TeamManager.Instance.playerTeam = PlayerManager.Instance?.playerTeam ?? LeagueController.Instance?.currentLeague?.GetPlayerTeam();
            }

            if (saveData.teamManagerData.teamManager != null)
            {
                TeamManager.Instance.teamManager = saveData.teamManagerData.teamManager;
            }
            
            // Restore active crew members
            if (saveData.teamManagerData.activeCrewMembers != null && saveData.teamManagerData.activeCrewMembers.Length > 0)
            {
                TeamManager.Instance.activeCrewMembers = new List<TeamMember>();
                for (int i = 0; i < saveData.teamManagerData.activeCrewMembers.Length; i++)
                {
                    if (saveData.teamManagerData.activeCrewMembers[i] != null)
                    {
                        TeamMember crewMember = ScriptableObject.CreateInstance<TeamMember>();
                        RestoreTeamMember(crewMember, saveData.teamManagerData.activeCrewMembers[i]);
                        TeamManager.Instance.activeCrewMembers.Add(crewMember);
                    }
                }
            }
            else
            {
                TeamManager.Instance.activeCrewMembers = new List<TeamMember>();
            }
            
            // Restore bench team members
            if (saveData.teamManagerData.benchTeamMembers != null && saveData.teamManagerData.benchTeamMembers.Length > 0)
            {
                TeamManager.Instance.benchTeamMembers = new List<TeamMember>();
                for (int i = 0; i < saveData.teamManagerData.benchTeamMembers.Length; i++)
                {
                    if (saveData.teamManagerData.benchTeamMembers[i] != null)
                    {
                        TeamMember benchMember = ScriptableObject.CreateInstance<TeamMember>();
                        RestoreTeamMember(benchMember, saveData.teamManagerData.benchTeamMembers[i]);
                        TeamManager.Instance.benchTeamMembers.Add(benchMember);
                    }
                }
            }
            else
            {
                TeamManager.Instance.benchTeamMembers = new List<TeamMember>();
            }
            
            if (saveData.teamManagerData.racersForHireNames != null && saveData.teamManagerData.racersForHireNames.Count > 0)
            {
                if (TeamManager.Instance.startingHireableRacers != null)
                {
                    TeamManager.Instance.racersForHire = TeamManager.Instance.startingHireableRacers
                        .Where(r => r != null && saveData.teamManagerData.racersForHireNames.Contains(r.memberName))
                        .ToList();
                }
            }
            else if (saveData.teamManagerData.racersForHire != null && saveData.teamManagerData.racersForHire.Count > 0)
            {
                TeamManager.Instance.racersForHire = new List<HireableTeamMembers>(saveData.teamManagerData.racersForHire);
            }
            TeamManager.Instance.isAllActiveTeamMembersHealthy = saveData.teamManagerData.isAllActiveTeamMembersHealthy;
            
            // Update the playerTeam lists to reference the same restored instances
            // This ensures SwapTeamMembers works correctly
            if (TeamManager.Instance.playerTeam != null)
            {
                TeamManager.Instance.playerTeam.teamMembers = TeamManager.Instance.activeCrewMembers;
                TeamManager.Instance.playerTeam.bench = TeamManager.Instance.benchTeamMembers;
                
                // Update PlayerManager's team reference to match the restored team members
                if (PlayerManager.Instance != null)
                {
                    PlayerManager.Instance.playerTeam = TeamManager.Instance.playerTeam;
                    PlayerManager.Instance.team = TeamManager.Instance.activeCrewMembers;
                }
            }
        }
        
        // Apply Decision Card Data
        if (DecisionCardManager.Instance != null && saveData.decisionCardData != null)
        {
            DecisionCardManager.Instance.RestoreCardHistory(saveData.decisionCardData.cardHistory);
            Debug.Log($"Restored {saveData.decisionCardData.cardHistory.Count} card history entries");
        }
        
        // Apply time data
        if (TimeManager.Instance != null && saveData.timeData != null)
        {
            TimeManager.Instance.SetTimeOfDay(saveData.timeData.timeOfDay);
        }

       
    }

    private TeamSaveData CreateTeamSaveData(Team team)
    {
        // CRITICAL: Do NOT call team.ResetForNewGame() here!
        // This method should CAPTURE the team's current state, not RESET it!
        // Calling ResetForNewGame() here would wipe all stats, experience, and form before saving!
        
        Debug.Log($"[CreateTeamSaveData] Saving {team.teamName}: Experience={team.teamExperience}, Form={team.currentForm}, RecentResults={team.recentResults?.Count ?? 0}, CurrentSeasonFinishes={team.currentSeasonStats?.finishes?.Count ?? 0}, LifetimeFinishes={team.lifetimeStats?.finishes?.Count ?? 0}");
        
        TeamSaveData teamSave = new TeamSaveData
        {
            teamName = team.teamName,
            teamDescription = team.teamDescription,
            teamType = team.teamType.ToString(),
            teamQuality = team.teamQuality,
            teamExperience = team.teamExperience,
            currentForm = team.currentForm,
            teamManager =  team.teamManager != null ? new TeamMemberManagerSaveData(team.teamManager) : null,
            bench =  team.bench != null ? new TeamMemberSaveData[team.bench.Count] : null,
            recentResults = new List<int>(team.recentResults),
            teamColor = new ColorSaveData(team.teamColor)
        };

        // Save season stats
        if (team.currentSeasonStats != null)
        {
            teamSave.currentSeasonStats = new SeasonStatsSaveData
            {
                finishes = team.currentSeasonStats.finishes != null ? new List<int>(team.currentSeasonStats.finishes) : new List<int>()
            };
        }

        if (team.lifetimeStats != null)
        {
            teamSave.lifetimeStats = new SeasonStatsSaveData
            {
                finishes = team.lifetimeStats.finishes != null ? new List<int>(team.lifetimeStats.finishes) : new List<int>()
            };
        }

        // Save team members
        if (team.teamMembers != null)
        {
            teamSave.teamMembers = new TeamMemberSaveData[team.teamMembers.Count];
            for (int i = 0; i < team.teamMembers.Count; i++)
            {
                teamSave.teamMembers[i] = new TeamMemberSaveData(team.teamMembers[i]);
            }
        }

        return teamSave;
    }

    private void RestoreTeamMember(TeamMember member, TeamMemberSaveData saveData)
    {
        if (member == null || saveData == null) return;

        // Skip restoring if this is empty/default data (like uninitialized bench members)
        if (string.IsNullOrEmpty(saveData.memberName) && saveData.age == 0)
        {
            Debug.Log("Skipping restoration of empty TeamMember data");
            return;
        }

        member.memberName = saveData.memberName;
        member.memberDescription = saveData.memberDescription ?? string.Empty;
        RestoreTeamMemberAssetReferences(member, saveData);
        member.age = saveData.age;

        if (!string.IsNullOrEmpty(saveData.attitude) && System.Enum.TryParse<Attitude>(saveData.attitude, out Attitude attitude))
        {
            member.attitude = attitude;
        }

        if (saveData.stats != null)
        {
            member.characterStats = saveData.stats.ToCharacterStats();
        }

        member.level = saveData.level;
        member.experience = saveData.experience;
        member.racesAvailableFor = saveData.racesAvailableFor;
        
        // Restore fitness status
        if (saveData.fitnessStatus != null)
        {
            member.fitness = new TeamMemberFitness
            {
                currentFitness = saveData.fitnessStatus.currentFitness,
                maxFitness = saveData.fitnessStatus.maxFitness,
                recoveryRate = saveData.fitnessStatus.recoveryRate,
                HungerLevel = saveData.fitnessStatus.HungerLevel,
                maxHungerLevel = saveData.fitnessStatus.maxHungerLevel,
                injuryStatus = saveData.fitnessStatus.injuryStatus,
                currentPhysicalState = saveData.fitnessStatus.currentPhysicalState
            };
        }
        
        // Restore happiness
        if (saveData.happiness != null)
        {
            member.happiness = new Happiness
            {
                currentHappiness = saveData.happiness.currentHappiness,
                maxHappiness = saveData.happiness.maxHappiness,
                currentMood = saveData.happiness.currentMood
            };
        }
    }

    private void RestoreTeamMemberAssetReferences(TeamMember member, TeamMemberSaveData saveData)
    {
        TeamMember templateMember = FindTeamMemberTemplate(saveData.memberName, saveData.memberIconName);
        if (templateMember == null)
        {
            return;
        }

        member.memberIcon = templateMember.memberIcon;

        if (member.memberPrefab == null)
        {
            member.memberPrefab = templateMember.memberPrefab;
        }

        if (string.IsNullOrEmpty(member.memberDescription))
        {
            member.memberDescription = templateMember.memberDescription;
        }
    }

    private TeamMember FindTeamMemberTemplate(string memberName, string memberIconName)
    {
        if (string.IsNullOrEmpty(memberName))
        {
            return null;
        }

        TeamMember templateMember = FindTeamMemberTemplateInManagers(memberName, memberIconName);
        if (templateMember != null)
        {
            return templateMember;
        }

        if (LeagueController.Instance != null && LeagueController.Instance.leagues != null)
        {
            foreach (var league in LeagueController.Instance.leagues)
            {
                if (league == null || league.teams == null)
                {
                    continue;
                }

                foreach (var team in league.teams)
                {
                    templateMember = FindTeamMemberTemplateInTeam(team, memberName, memberIconName);
                    if (templateMember != null)
                    {
                        return templateMember;
                    }
                }
            }
        }

        return null;
    }

    private TeamMember FindTeamMemberTemplateInManagers(string memberName, string memberIconName)
    {
        TeamMember templateMember;

        if (PlayerManager.Instance != null)
        {
            templateMember = FindMatchingTeamMember(PlayerManager.Instance.team, memberName, memberIconName);
            if (templateMember != null)
            {
                return templateMember;
            }

            templateMember = FindTeamMemberTemplateInTeam(PlayerManager.Instance.playerTeam, memberName, memberIconName);
            if (templateMember != null)
            {
                return templateMember;
            }
        }

        if (TeamManager.Instance != null)
        {
            templateMember = FindMatchingTeamMember(TeamManager.Instance.startingHireableRacers, memberName, memberIconName);
            if (templateMember != null)
            {
                return templateMember;
            }

            templateMember = FindMatchingTeamMember(TeamManager.Instance.activeCrewMembers, memberName, memberIconName);
            if (templateMember != null)
            {
                return templateMember;
            }

            templateMember = FindMatchingTeamMember(TeamManager.Instance.benchTeamMembers, memberName, memberIconName);
            if (templateMember != null)
            {
                return templateMember;
            }

            templateMember = FindTeamMemberTemplateInTeam(TeamManager.Instance.playerTeam, memberName, memberIconName);
            if (templateMember != null)
            {
                return templateMember;
            }

            templateMember = FindMatchingTeamMember(new[] { TeamManager.Instance.teamManager }, memberName, memberIconName);
            if (templateMember != null)
            {
                return templateMember;
            }
        }

        return null;
    }

    private TeamMember FindTeamMemberTemplateInTeam(Team team, string memberName, string memberIconName)
    {
        if (team == null)
        {
            return null;
        }

        TeamMember templateMember = FindMatchingTeamMember(new[] { team.teamManager }, memberName, memberIconName);
        if (templateMember != null)
        {
            return templateMember;
        }

        templateMember = FindMatchingTeamMember(team.teamMembers, memberName, memberIconName);
        if (templateMember != null)
        {
            return templateMember;
        }

        templateMember = FindMatchingTeamMember(team.bench, memberName, memberIconName);
        if (templateMember != null)
        {
            return templateMember;
        }

        templateMember = FindMatchingTeamMember(team.defaultTeamMembers, memberName, memberIconName);
        if (templateMember != null)
        {
            return templateMember;
        }

        return FindMatchingTeamMember(team.defaultBench, memberName, memberIconName);
    }

    private TeamMember FindMatchingTeamMember(IEnumerable<TeamMember> members, string memberName, string memberIconName)
    {
        if (members == null)
        {
            return null;
        }

        TeamMember fallbackMatch = null;

        foreach (var candidate in members)
        {
            if (candidate == null || !string.Equals(candidate.memberName, memberName, StringComparison.Ordinal))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(memberIconName) && candidate.memberIcon != null &&
                string.Equals(candidate.memberIcon.name, memberIconName, StringComparison.Ordinal))
            {
                return candidate;
            }

            fallbackMatch ??= candidate;
        }

        return fallbackMatch;
    }

    private void RestoreLeaguesData(LeagueInfoSaveData[] leaguesData)
    {
        if (leaguesData == null || LeagueController.Instance == null) return;

        foreach (var leagueSave in leaguesData)
        {
            if (leagueSave == null) continue;

            // Find the corresponding league across all known leagues
            var foundLeague = LeagueController.Instance.FindLeagueByName(leagueSave.leagueName);

            if (foundLeague != null)
            {
                // Restore league data
                foundLeague.isActive = leagueSave.isActive;
                foundLeague.playerHasJoined = leagueSave.playerHasJoined;
                foundLeague.currentRace = leagueSave.currentRace;
                foundLeague.currentSeason = leagueSave.currentSeason;
                foundLeague.isFinished = leagueSave.isFinished;
                foundLeague.maxRaceDays = leagueSave.maxRaceDays;
                foundLeague.leagueRaceEntryCost = leagueSave.leagueRaceEntryCost;
                foundLeague.isPromotionRelegation = leagueSave.isPromotionRelegation;
                foundLeague.numberOfTeamsToPromoteRelegate = leagueSave.numberOfTeamsToPromoteRelegate;
                foundLeague.maxNumberOfBoatsPerRace = leagueSave.maxNumberOfBoatsPerRace;
                foundLeague.repeatCount = leagueSave.repeatCount;
                foundLeague.maxExperienceGivenPerRace = leagueSave.maxExperienceGivenPerRace;

                // Restore tournament start date
                if (DateTime.TryParse(leagueSave.tournamentStartDate, out DateTime startDate))
                {
                    foundLeague.tournamentStartDate = startDate;
                }

                // Restore standings
                if (leagueSave.standings != null && leagueSave.standings.Length > 0)
                {
                    if (foundLeague.standings == null || foundLeague.standings.Length != leagueSave.standings.Length)
                    {
                        foundLeague.standings = new TeamStanding[leagueSave.standings.Length];
                    }

                    for (int i = 0; i < leagueSave.standings.Length; i++)
                    {
                        if (leagueSave.standings[i] == null) continue;

                        // Find the team reference by name
                        var team = foundLeague.teams != null ? Array.Find(foundLeague.teams, t => t != null && t.teamName == leagueSave.standings[i].teamName) : null;
                        if (team != null)
                        {
                            foundLeague.standings[i] = new TeamStanding
                            {
                                team = team,
                                position = leagueSave.standings[i].position,
                                points = leagueSave.standings[i].points,
                                wins = leagueSave.standings[i].wins
                            };
                            
                            Debug.Log($"Restored standings for {team.teamName}: Position {leagueSave.standings[i].position}, Points {leagueSave.standings[i].points}, Wins {leagueSave.standings[i].wins}");
                        }
                    }
                }

                // Restore Race Schedule
                if (leagueSave.raceSchedule != null && leagueSave.raceSchedule.Length > 0)
                {
                    if (foundLeague.raceDays == null || foundLeague.raceDays.Length != leagueSave.raceSchedule.Length)
                    {
                        foundLeague.raceDays = new RaceDayFormation[leagueSave.raceSchedule.Length];
                        for (int i = 0; i < foundLeague.raceDays.Length; i++)
                        {
                            foundLeague.raceDays[i] = new RaceDayFormation();
                        }
                    }

                    for (int i = 0; i < Mathf.Min(leagueSave.raceSchedule.Length, foundLeague.raceDays.Length); i++)
                    {
                        var scheduleSave = leagueSave.raceSchedule[i];
                        if (scheduleSave != null)
                        {
                            if (foundLeague.raceDays[i] == null)
                            {
                                foundLeague.raceDays[i] = new RaceDayFormation();
                            }

                            foundLeague.raceDays[i].processed = scheduleSave.processed;
                            if (scheduleSave.raceEntries != null && scheduleSave.raceEntries.Count > 0)
                            {
                                foundLeague.raceDays[i].races = new List<Race>();
                                foreach (var entry in scheduleSave.raceEntries)
                                {
                                    if (entry == null) continue;

                                    List<Team> matchedTeams = new List<Team>();
                                    if (entry.teamNames != null && foundLeague.teams != null)
                                    {
                                        foreach (var tName in entry.teamNames)
                                        {
                                            var matchedTeam = Array.Find(foundLeague.teams, t => t != null && t.teamName == tName);
                                            if (matchedTeam != null) matchedTeams.Add(matchedTeam);
                                        }
                                    }
                                    foundLeague.raceDays[i].races.Add(new Race
                                    {
                                        teams = matchedTeams.ToArray(),
                                        positions = entry.positions,
                                        processed = entry.processed
                                    });
                                }
                            }
                            else if (scheduleSave.races != null)
                            {
                                foundLeague.raceDays[i].races = new List<Race>(scheduleSave.races);
                            }
                        }
                    }
                }
            }
        }
    }

    private void RestoreTeamsData(TeamSaveData[] teamsData)
    {
        if (teamsData == null || LeagueController.Instance == null) return;

        Debug.Log($"Starting RestoreTeamsData with {teamsData.Length} teams");
        
        var allLeagues = LeagueController.Instance.GetAllLeagues();

        foreach (var teamSave in teamsData)
        {
            if (teamSave == null) continue;

            // Find the corresponding team across all known leagues
            Team foundTeam = null;
            foreach (var league in allLeagues)
            {
                if (league != null && league.teams != null)
                {
                    foundTeam = Array.Find(league.teams, t => t != null && t.teamName == teamSave.teamName);
                    if (foundTeam != null) break;
                }
            }

            if (foundTeam != null)
            {
                Debug.Log($"Restoring data for team: {foundTeam.teamName}");
                
                // Restore team data
                foundTeam.teamDescription = teamSave.teamDescription;
                foundTeam.teamQuality = teamSave.teamQuality;
                foundTeam.teamExperience = teamSave.teamExperience;
                foundTeam.currentForm = teamSave.currentForm;
                foundTeam.recentResults = new List<int>(teamSave.recentResults);
                
                Debug.Log($"  -> Team Experience: {teamSave.teamExperience}");
                Debug.Log($"  -> Current Form: {teamSave.currentForm}");
                Debug.Log($"  -> Recent Results Count: {teamSave.recentResults?.Count ?? 0}");
                
                // Restore team manager
                if (teamSave.teamManager != null)
                {
                    Debug.Log($"Team {foundTeam.teamName} has manager data in save: {teamSave.teamManager.memberName}");
                    
                    if (foundTeam.teamManager == null)
                    {
                        // Create a new TeamMember instance for the manager if it doesn't exist
                        foundTeam.teamManager = ScriptableObject.CreateInstance<TeamMember>();
                        Debug.Log($"Created new teamManager instance for team {foundTeam.teamName}");
                    }
                    else
                    {
                        Debug.Log($"Team {foundTeam.teamName} already has a manager instance: {foundTeam.teamManager.memberName}");
                    }
                    
                    Debug.Log($"Restoring manager for team {foundTeam.teamName}: {teamSave.teamManager.memberName}");
                    RestoreTeamMember(foundTeam.teamManager, teamSave.teamManager);
                    Debug.Log($"Manager restored. Current name: {foundTeam.teamManager.memberName}, Age: {foundTeam.teamManager.age}");
                }
                else
                {
                    Debug.LogWarning($"Team {foundTeam.teamName} has NO manager data in save file");
                }
                
                // Restore bench members
                if (teamSave.bench != null && foundTeam.bench != null)
                {
                    for (int i = 0; i < Mathf.Min(teamSave.bench.Length, foundTeam.bench.Count); i++)
                    {
                        if (foundTeam.bench[i] == null)
                        {
                            foundTeam.bench[i] = ScriptableObject.CreateInstance<TeamMember>();
                        }
                        RestoreTeamMember(foundTeam.bench[i], teamSave.bench[i]);
                    }
                }

                // Restore team color
                if (teamSave.teamColor != null)
                {
                    foundTeam.teamColor = teamSave.teamColor.ToColor();
                }

                // Restore season stats - CRITICAL: Create new objects if null!
                if (teamSave.currentSeasonStats != null)
                {
                    if (foundTeam.currentSeasonStats == null)
                    {
                        foundTeam.currentSeasonStats = new SeasonStats();
                    }
                    foundTeam.currentSeasonStats.finishes = new List<int>(teamSave.currentSeasonStats.finishes);
                    Debug.Log($"Restored currentSeasonStats for {foundTeam.teamName}: {foundTeam.currentSeasonStats.finishes.Count} finishes, {foundTeam.currentSeasonStats.Points} points");
                }
                else
                {
                    Debug.LogWarning($"No currentSeasonStats in save data for team {foundTeam.teamName}");
                }

                if (teamSave.lifetimeStats != null)
                {
                    if (foundTeam.lifetimeStats == null)
                    {
                        foundTeam.lifetimeStats = new SeasonStats();
                    }
                    foundTeam.lifetimeStats.finishes = new List<int>(teamSave.lifetimeStats.finishes);
                    Debug.Log($"Restored lifetimeStats for {foundTeam.teamName}: {foundTeam.lifetimeStats.finishes.Count} finishes");
                }
                else
                {
                    Debug.LogWarning($"No lifetimeStats in save data for team {foundTeam.teamName}");
                }

                // Restore team members
                if (teamSave.teamMembers != null && foundTeam.teamMembers != null)
                {
                    for (int i = 0; i < Mathf.Min(teamSave.teamMembers.Length, foundTeam.teamMembers.Count); i++)
                    {
                        RestoreTeamMember(foundTeam.teamMembers[i], teamSave.teamMembers[i]);
                    }
                }
                
                
            }
        }
    }
    
    /// <summary>
    /// Restores TeamManager data from cached save, including racersForHire list
    /// </summary>
    private void RestoreTeamManagerData(TeamManagerSaveData saveData)
    {
        if (TeamManager.Instance == null || saveData == null)
        {
            Debug.LogWarning("[RestoreTeamManagerData] TeamManager.Instance or saveData is null");
            return;
        }
        
        Debug.Log($"[RestoreTeamManagerData] Restoring TeamManager data");
        
        // Restore racersForHire - this is critical to prevent the list from breaking
        if (saveData.racersForHireNames != null && saveData.racersForHireNames.Count > 0)
        {
            if (TeamManager.Instance.startingHireableRacers != null)
            {
                TeamManager.Instance.racersForHire = TeamManager.Instance.startingHireableRacers
                    .Where(r => r != null && saveData.racersForHireNames.Contains(r.memberName))
                    .ToList();
                Debug.Log($"[RestoreTeamManagerData] Restored {TeamManager.Instance.racersForHire.Count} racers for hire from names");
            }
        }
        else if (saveData.racersForHire != null && saveData.racersForHire.Count > 0)
        {
            TeamManager.Instance.racersForHire = new List<HireableTeamMembers>(saveData.racersForHire);
            Debug.Log($"[RestoreTeamManagerData] Restored {TeamManager.Instance.racersForHire.Count} racers for hire");
        }
        
        // Restore isAllActiveTeamMembersHealthy flag
        TeamManager.Instance.isAllActiveTeamMembersHealthy = saveData.isAllActiveTeamMembersHealthy;
        
        // Note: We don't restore activeCrewMembers, benchTeamMembers, or teamManager here
        // because those are ScriptableObjects that persist across scene loads
        // and may have been modified during gameplay. Only restore if they're null.
        
        Debug.Log($"[RestoreTeamManagerData] TeamManager data restoration complete");
    }

    public bool CanAutoSaveGame()
    {
        if( WasLoadedFromSave || _isNewGame  || WasLoadedFromSave  && _isNewGame)
        {
           return true;
        }
        return false;
    }
    
    public bool HasAnySaves()
    {
        for (int i = 0; i < maxSaveSlots; i++)
        {
            if (SaveSlotExists(i))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Start a new game with fresh data
    /// </summary>
    public bool NewGame(string saveName = "New Game",int preferredSlot = 0)
    {
        try
        {
            // Set flag to false for fresh game
            _wasLoadedFromSave = false;
            _isNewGame = true;
            
            // Store the save name for when we do the initial save after scene loads
            _pendingNewGameSaveName = saveName;
            
            // Initialize fresh game state only if managers exist (we're already in game scene)
            // Otherwise, initialization will happen after scene loads via OnSceneLoaded
            bool managersExist = LeagueController.Instance != null && 
                                 PlayerManager.Instance != null && 
                                 GameManager.Instance != null;
            
            if (managersExist)
            {
                InitializeNewGameState();
                
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ResetTotalPlayTime();
                }
                
                if(LeagueController.Instance != null)
                {
                  foreach(var league in LeagueController.Instance.leagues)
                  {
                      foreach(var team in league.teams)
                      {
                          team.ResetForNewGame();
                      }
                  }
                }
                
                // Create and save new game data
                SaveData newGameData = CreateFreshSaveData(saveName);
                ApplySaveData(newGameData);
                
                if(preferredSlot < 0 || preferredSlot >= maxSaveSlots)
                {
                    Debug.LogWarning($"Preferred slot {preferredSlot} is invalid. Using first available slot instead.");
                    preferredSlot = -1; // Mark as invalid to find first available
                }
                
                // Save to the first available slot
                int availableSlot = 0;
                
                if(preferredSlot >= 0 && preferredSlot < maxSaveSlots)
                {
                    availableSlot = preferredSlot;
                }
                else
                {
                    availableSlot = FindFirstAvailableSlot();
                }
                if (availableSlot == -1)
                {
                    // If no slots are available, use slot 0
                    availableSlot = 0;
                }
                
                // Save the new game
                bool saveSuccess = SaveGame(availableSlot, saveName);
                
                if (saveSuccess)
                {
                    Debug.Log($"New game started successfully in slot {availableSlot}");
                    return true;
                }
                else
                {
                    Debug.LogError("Failed to save new game data");
                    return false;
                }
            }
            else
            {
                // We're in main menu, defer initialization and save until after scene loads
                Debug.Log("NewGame called from main menu - deferring save until game scene loads");
                return true;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to start new game: {e.Message}");
            return false;
        }
    }
    
    /// <summary>
    /// Find the first available save slot
    /// </summary>
    public int FindFirstAvailableSlot()
    {
        for (int i = 0; i < maxSaveSlots; i++)
        {
            if (!SaveSlotExists(i))
            {
                return i;
            }
        }
        return -1; // No available slots
    }
    
    /// <summary>
    /// Initialize fresh game state for all managers
    /// </summary>
    private void InitializeNewGameState()
    {
        // Reset PlayerManager to default values
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.energy = 100f;
            PlayerManager.Instance.coins = 50f;
            PlayerManager.Instance.SetFridgeLevel(1);
            PlayerManager.Instance.SetFridgeItems(new List<FridgeItem>());
        }
        
        // Reset GameManager to initial state
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetGameStarted(true);
            GameManager.Instance.SetPlayerBusy(false);
            GameManager.Instance.ResetHasSpawnedStoreItemsToday();
            GameManager.Instance.SetSpawnedItemsToday(new List<SavedStoreItem>());
        }
        
        // Reset RaceManager to default settings
        if (RaceManager.Instance != null)
        {
            RaceManager.Instance.difficulty = 1f;
            RaceManager.Instance.loadedRaceScene = false;
        }
        
        // Reset TimeManager to starting date
        if (TimeManager.Instance != null)
        {
            // Set to a default starting date - you may want to adjust this
            TimeManager.Instance.SetCurrentDate(TimeManager.Instance.StartDate);
            Debug.Log($"New game starting date: {TimeManager.Instance.StartDate}");
            TimeManager.Instance.ResetTimeForNewDay();
        }
        
        // Reset League data to initial state
        if (LeagueController.Instance != null)
        {
            // Reset all leagues to initial state
            foreach (var league in LeagueController.Instance.leagues)
            {
                if (league != null)
                {
                    league.playerHasJoined = false;
                    league.currentRace = 0;
                    league.currentSeason = 1;
                    league.isFinished = false;
                    league.isActive = true;
                    
                    // Reset all teams in the league
                    if (league.teams != null)
                    {
                        foreach (var team in league.teams)
                        {
                            if (team != null)
                            {
                                if(team.teamType == TeamType.Player)
                                {
                                    // Restore team to default setup (restores original team members and bench)
                                    team.RestoreDefaultTeamSetup();
                                }
                               
                                
                                team.currentForm = 50f;
                                team.recentResults.Clear();
                                
                                // Reset season stats
                                if (team.currentSeasonStats != null)
                                {
                                    team.currentSeasonStats.finishes.Clear();
                                }
                                
                                // Reset team manager
                                if (team.teamManager != null)
                                {
                                    team.teamManager.ResetAllStats(team.teamQuality);
                                }
                                
                                // Reset team members
                                if (team.teamMembers != null)
                                {
                                    foreach (var member in team.teamMembers)
                                    {
                                        if (member != null)
                                        {
                                            member.ResetAllStats(team.teamQuality);
                                        }
                                    }
                                }
                                
                                // Reset bench members
                                if (team.bench != null)
                                {
                                    foreach (var member in team.bench)
                                    {
                                        if (member != null)
                                        {
                                            member.ResetAllStats(team.teamQuality);
                                        }
                                    }
                                }
                            }
                        }
                    }
                    
                    // Reset standings
                    if (league.standings != null)
                    {
                        for (int i = 0; i < league.standings.Length; i++)
                        {
                            league.standings[i] = new TeamStanding
                            {
                                team = league.standings[i].team,
                                position = i + 1,
                                points = 0,
                                wins = 0
                            };
                        }
                    }
                }
            }
            
            // Set the first league as current if available
            if (LeagueController.Instance.leagues != null && LeagueController.Instance.leagues.Length > 0)
            {
                LeagueController.Instance.currentLeague = LeagueController.Instance.leagues[0];
            }
        }
        
        // Clear bills for new game - they will be generated after first save/load
        if (BillsController.Instance != null)
        {
            BillsController.Instance.bills.Clear();
            BillsController.Instance.recurringPaidBills.Clear();
        }
        
        // Reset DecisionCardManager for new game
        if (DecisionCardManager.Instance != null)
        {
            DecisionCardManager.Instance.ResetForNewGame();
            Debug.Log("DecisionCardManager reset for new game");
        }
    }
    
    /// <summary>
    /// Create fresh save data for a new game
    /// </summary>
    private SaveData CreateFreshSaveData(string saveName)
    {
        SaveData saveData = new SaveData();
        saveData.saveName = saveName;
        saveData.saveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        saveData.playTime = 0f;
        
        // Set fresh player data
        saveData.playerData.energy = 100f;
        saveData.playerData.coins = 50f;
        saveData.playerData.fridgeLevel = 1;
        saveData.playerData.playerFridgeItems = new List<FridgeItem>();
        
        // Capture current team member data from PlayerManager (preserves attitudes and other ScriptableObject settings)
        if (PlayerManager.Instance != null && PlayerManager.Instance.team != null && PlayerManager.Instance.team.Count > 0)
        {
            saveData.playerData.teamMembers = new TeamMemberSaveData[PlayerManager.Instance.team.Count];
            for (int i = 0; i < PlayerManager.Instance.team.Count; i++)
            {
                if (PlayerManager.Instance.team[i] != null)
                {
                    saveData.playerData.teamMembers[i] = new TeamMemberSaveData(PlayerManager.Instance.team[i]);
                }
            }
        }
        
        // Set fresh game progress
        saveData.gameProgress.gameStarted = true;
        saveData.gameProgress.difficulty = 1f;
        saveData.gameProgress.loadedRaceScene = false;
        saveData.gameProgress.hasPlayerCompletedRace = false;
        saveData.gameProgress.playerIsBusy = false;
        saveData.gameProgress.playerHasBeenShownIntro = false;
        saveData.gameProgress.playerHasBeenShownWarningAboutDebt = false;
        saveData.gameProgress.hasSpawnedItemsToday = false;
        saveData.gameProgress.spawnedItemsForToday = new List<SavedStoreItem>();
        if(GameManager.Instance != null)
        {
            saveData.gameProgress.showTutorial = GameManager.Instance.IsTutorialModeActive();
            
            if(GameManager.Instance.IsTutorialModeActive())
            {
                saveData.gameProgress.isTutorialCompleted = false;
                saveData.gameProgress.tutorialTasks = GameManager.Instance.GetTutorialTasks();
            }
            Debug.Log($"Show Tutorial was saved as in Create fresh save data {saveData.gameProgress.showTutorial}");
        }
        else
        {
            // Fallback to true if GameManager is not available
            saveData.gameProgress.showTutorial = false;
            Debug.Log($"Show Tutorial was saved as in Create fresh save data {saveData.gameProgress.showTutorial}");
        }
       
      

        
        // Set fresh calendar data to game's starting date
        if (TimeManager.Instance != null)
        {
            saveData.calendarData.currentDate = TimeManager.Instance.StartDate.ToString("yyyy-MM-dd");
            TimeManager.Instance.ResetTimeForNewDay();
            saveData.timeData.timeOfDay = TimeManager.Instance.GetTimeOfDay();
        
        }
        else
        {
            // Fallback to the default starting date if TimeManager is not available
            saveData.calendarData.currentDate = new DateTime(2008, 1, 1).ToString("yyyy-MM-dd");
        }

        //Set Fresh Bench Data - only team manager if available
        if (TeamManager.Instance != null)
        {
            // After RestoreDefaultTeamSetup has been called in InitializeNewGameState,
            // sync TeamManager lists with the playerTeam's restored default lists
            if (TeamManager.Instance.playerTeam != null)
            {
                // Use the already-restored team members and bench from the playerTeam ScriptableObject
                TeamManager.Instance.activeCrewMembers = TeamManager.Instance.playerTeam.teamMembers;
                TeamManager.Instance.benchTeamMembers = TeamManager.Instance.playerTeam.bench;
            }
            else
            {
                // Fallback: clear bench if no player team exists
                if (TeamManager.Instance.benchTeamMembers.Count > 1)
                {
                    if (TeamManager.Instance.teamManager != null)
                    {
                        TeamManager.Instance.benchTeamMembers = new List<TeamMember> { TeamManager.Instance.teamManager };
                    }
                    else
                    {
                        TeamManager.Instance.benchTeamMembers = new List<TeamMember>();
                    }
                }
            }
            
            TeamManager.Instance.ResetHireableRacersForHire();
            
            // Save the default TeamManager settings for new game
            saveData.teamManagerData = new TeamManagerSaveData(TeamManager.Instance);
        }
        
        //Clear list
        if(CompletedRacesManager.Instance != null)
        {
            CompletedRacesManager.Instance.ClearAllCompletedRaces();
        }
        
        // Ensure bill data is empty for new game
        saveData.billData = new BillSaveData
        {
            bills = new List<Bill>(),
            recurringPaidBills = new List<Bill>()
        };
        
        // Capture league data for new game
        // NOTE: Do NOT call ClearLeague() or RegenerateRaceSchedule() here!
        // This method should only CREATE save data, not modify the game state.
        // League initialization happens in InitializeNewGameState() instead.
        if (LeagueController.Instance != null)
        {
            if (LeagueController.Instance.currentLeague == null)
            {
                if (LeagueController.Instance.leagues != null && LeagueController.Instance.leagues.Length > 0 && LeagueController.Instance.leagues[0] != null)
                {
                    LeagueController.Instance.currentLeague = LeagueController.Instance.leagues[0];
                }
                else if (LeagueController.Instance.defaultLeagues != null && LeagueController.Instance.defaultLeagues.Length > 0 && LeagueController.Instance.defaultLeagues[0] != null)
                {
                    LeagueController.Instance.currentLeague = LeagueController.Instance.defaultLeagues[0];
                }
            }

            if (LeagueController.Instance.currentLeague != null)
            {
                saveData.leagueData.currentLeagueName = LeagueController.Instance.currentLeague.leagueName;
                saveData.leagueData.currentRaceIndex = 0;
                saveData.leagueData.playerHasJoined = false;
            }

            // Save all leagues with comprehensive data
            List<League.League> leaguesToSave = LeagueController.Instance.GetAllLeagues();
            if (leaguesToSave != null && leaguesToSave.Count > 0)
            {
                List<LeagueInfoSaveData> allLeagues = new List<LeagueInfoSaveData>();
                List<TeamSaveData> allTeams = new List<TeamSaveData>();
                HashSet<string> savedTeamNames = new HashSet<string>();

                foreach (var league in leaguesToSave)
                {
                    if (league == null) continue;

                    league.ResetLeagueForNewSeason();
                    league.currentSeason = 1;
                    league.currentRace = 0;
                    league.playerHasJoined = false;
                    league.isFinished = false;
                    league.RecalculateStandings();
                 
                    // Save league information
                    LeagueInfoSaveData leagueInfo = new LeagueInfoSaveData
                    {
                        leagueName = league.leagueName,
                        description = league.description,
                        isActive = league.isActive,
                        playerHasJoined = league.playerHasJoined,
                        currentRace = league.currentRace,
                        currentSeason = league.currentSeason,
                        isFinished = league.isFinished,
                        maxRaceDays = league.maxRaceDays,
                        leagueRaceEntryCost = league.leagueRaceEntryCost,
                        isPromotionRelegation = league.isPromotionRelegation,
                        numberOfTeamsToPromoteRelegate = league.numberOfTeamsToPromoteRelegate,
                        maxNumberOfBoatsPerRace = league.maxNumberOfBoatsPerRace,
                        repeatCount = league.repeatCount,
                        maxExperienceGivenPerRace = league.maxExperienceGivenPerRace,
                        tournamentStartDate = league.tournamentStartDate.ToString("yyyy-MM-dd HH:mm:ss")
                    };

                    // Save league standings
                    if (league.standings != null)
                    {
                        leagueInfo.standings = new TeamStandingSaveData[league.standings.Length];
                        for (int i = 0; i < league.standings.Length; i++)
                        {
                            leagueInfo.standings[i] = new TeamStandingSaveData
                            {
                                teamName = league.standings[i].team != null ? league.standings[i].team.teamName : "",
                                position = league.standings[i].position,
                                points = league.standings[i].points,
                                wins = league.standings[i].wins
                            };
                        }
                    }
                    
                    // Save Race Schedule
                    if (league.raceDays != null)
                    {
                        leagueInfo.raceSchedule = new RaceDayFormationSaveData[league.raceDays.Length];
                        for (int i = 0; i < league.raceDays.Length; i++)
                        {
                            if (league.raceDays[i] == null) continue;
                            var formationSave = new RaceDayFormationSaveData
                            {
                                races = league.raceDays[i].races != null ? new List<Race>(league.raceDays[i].races) : new List<Race>(),
                                processed = league.raceDays[i].processed,
                                raceEntries = new List<RaceEntrySaveData>()
                            };
                            if (league.raceDays[i].races != null)
                            {
                                foreach (var race in league.raceDays[i].races)
                                {
                                    if (race != null)
                                    {
                                        formationSave.raceEntries.Add(new RaceEntrySaveData
                                        {
                                            teamNames = race.teams != null ? race.teams.Where(t => t != null).Select(t => t.teamName).ToArray() : new string[0],
                                            positions = race.positions,
                                            processed = race.processed
                                        });
                                    }
                                }
                            }
                            leagueInfo.raceSchedule[i] = formationSave;
                        }
                    }

                    allLeagues.Add(leagueInfo);

                    // Save all teams from this league
                    if (league.teams != null)
                    {
                        foreach (var team in league.teams)
                        {
                            if (team != null && savedTeamNames.Add(team.teamName))
                            {
                                allTeams.Add(CreateTeamSaveData(team));
                            }
                        }
                    }
                }
                saveData.leagueData.leagues = LeagueController.Instance.defaultLeagues;
                saveData.leagueData.allLeagues = allLeagues.ToArray();
                saveData.leagueData.allTeams = allTeams.ToArray();
            }
        }
        
        // Initialize Decision Card data for new game
        if (DecisionCardManager.Instance != null)
        {
            // Clear existing history by restoring an empty list
            DecisionCardManager.Instance.RestoreCardHistory(new List<CardHistoryEntry>());
            saveData.decisionCardData = new DecisionCardSaveData();
            saveData.decisionCardData.cardHistory = new List<CardHistoryEntry>();
        }
        else
        {
            // Ensure decision card data is initialized even if manager doesn't exist yet
            saveData.decisionCardData = new DecisionCardSaveData();
            saveData.decisionCardData.cardHistory = new List<CardHistoryEntry>();
        }
        
      
        return saveData;
    }


  
}

[System.Serializable]
public class SaveSlotInfo
{
    public int slotIndex;
    public bool exists;
    public SaveData saveData;
}
