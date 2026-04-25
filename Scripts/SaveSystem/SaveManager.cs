using UnityEngine;
using TurnBasedTactics.Campaign;
using TurnBasedTactics.Character;
using TurnBasedTactics.TurnSystem;
using TurnBasedTactics.AI;
using TurnBasedTactics.Grid;
using System.Collections.Generic;
using System.IO;
using System;
using System.Linq;

namespace TurnBasedTactics.SaveSystem
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance;

        [Header("存档设置")]
        [SerializeField] private string _saveFileName = "gameSave.json";
        [SerializeField] private string _combatSaveFileName = "combatSave.json";
        [SerializeField] private bool _useEncryption = false;
        [SerializeField] private int _maxSaveSlots = 3;

        private string _saveDirectory;
        private int _currentSaveSlot = 0;

        private Dictionary<string, ScriptableObjects.CharacterDataSO> _characterDataCache;
        private Dictionary<string, ScriptableObjects.SkillDataSO> _skillDataCache;

        public event Action<int> OnSaveCreated;
        public event Action<int> OnSaveLoaded;
        public event Action<int> OnSaveDeleted;
        public event Action<SaveResult> OnSaveOperationComplete;

        public string SaveFileName => _saveFileName;
        public int MaxSaveSlots => _maxSaveSlots;
        public int CurrentSaveSlot => _currentSaveSlot;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }

            _saveDirectory = Path.Combine(Application.persistentDataPath, "Saves");
            
            if (!Directory.Exists(_saveDirectory))
            {
                Directory.CreateDirectory(_saveDirectory);
            }

            _characterDataCache = new Dictionary<string, ScriptableObjects.CharacterDataSO>();
            _skillDataCache = new Dictionary<string, ScriptableObjects.SkillDataSO>();
        }

        public bool SaveGame(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _maxSaveSlots)
            {
                Debug.LogError($"Invalid save slot: {slotIndex}");
                return false;
            }

            try
            {
                GameSaveData saveData = new GameSaveData
                {
                    SaveTime = DateTime.Now.ToString(),
                    PlayTime = GetPlayTime()
                };

                if (CampaignManager.Instance != null)
                {
                    saveData.CampaignData = CampaignManager.Instance.GetSaveData();
                }

                if (TurnManager.Instance != null && TurnManager.Instance.IsBattleActive)
                {
                    saveData.CombatData = TurnManager.Instance.GetCombatSaveData(
                        saveData.CampaignData?.CurrentLevelIndex ?? 0,
                        "Combat");
                }

                saveData.SettingsData = GetSettingsData();

                string json = JsonUtility.ToJson(saveData, true);

                if (_useEncryption)
                {
                    json = EncryptString(json);
                }

                string filePath = GetSaveFilePath(slotIndex);
                File.WriteAllText(filePath, json);

                _currentSaveSlot = slotIndex;

                OnSaveCreated?.Invoke(slotIndex);
                OnSaveOperationComplete?.Invoke(new SaveResult { Success = true, SlotIndex = slotIndex, Message = "Save successful" });

                Debug.Log($"Game saved to slot {slotIndex}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save game: {ex.Message}");
                OnSaveOperationComplete?.Invoke(new SaveResult { Success = false, SlotIndex = slotIndex, Message = ex.Message });
                return false;
            }
        }

        public bool SaveCombat(int slotIndex)
        {
            if (TurnManager.Instance == null || !TurnManager.Instance.IsBattleActive)
            {
                Debug.LogWarning("No active combat to save");
                return false;
            }

            try
            {
                CombatSaveData combatData = TurnManager.Instance.GetCombatSaveData(
                    CampaignManager.Instance?.CurrentLevelIndex ?? 0,
                    "Combat_Save");

                combatData.SaveTime = DateTime.Now.ToString();

                string json = JsonUtility.ToJson(combatData, true);

                if (_useEncryption)
                {
                    json = EncryptString(json);
                }

                string filePath = GetCombatSaveFilePath(slotIndex);
                File.WriteAllText(filePath, json);

                Debug.Log($"Combat saved to slot {slotIndex}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to save combat: {ex.Message}");
                return false;
            }
        }

        public bool LoadGame(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _maxSaveSlots)
            {
                Debug.LogError($"Invalid save slot: {slotIndex}");
                return false;
            }

            try
            {
                string filePath = GetSaveFilePath(slotIndex);

                if (!File.Exists(filePath))
                {
                    Debug.LogWarning($"Save file not found at slot {slotIndex}");
                    return false;
                }

                string json = File.ReadAllText(filePath);

                if (_useEncryption)
                {
                    json = DecryptString(json);
                }

                GameSaveData saveData = JsonUtility.FromJson<GameSaveData>(json);

                ApplySaveData(saveData);

                _currentSaveSlot = slotIndex;

                OnSaveLoaded?.Invoke(slotIndex);
                OnSaveOperationComplete?.Invoke(new SaveResult { Success = true, SlotIndex = slotIndex, Message = "Load successful" });

                Debug.Log($"Game loaded from slot {slotIndex}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to load game: {ex.Message}");
                OnSaveOperationComplete?.Invoke(new SaveResult { Success = false, SlotIndex = slotIndex, Message = ex.Message });
                return false;
            }
        }

        public bool LoadCombat(int slotIndex)
        {
            try
            {
                string filePath = GetCombatSaveFilePath(slotIndex);

                if (!File.Exists(filePath))
                {
                    Debug.LogWarning($"Combat save file not found at slot {slotIndex}");
                    return false;
                }

                string json = File.ReadAllText(filePath);

                if (_useEncryption)
                {
                    json = DecryptString(json);
                }

                CombatSaveData combatData = JsonUtility.FromJson<CombatSaveData>(json);

                ApplyCombatSaveData(combatData);

                Debug.Log($"Combat loaded from slot {slotIndex}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to load combat: {ex.Message}");
                return false;
            }
        }

        public bool DeleteSave(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _maxSaveSlots)
            {
                Debug.LogError($"Invalid save slot: {slotIndex}");
                return false;
            }

            try
            {
                string filePath = GetSaveFilePath(slotIndex);

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }

                string combatPath = GetCombatSaveFilePath(slotIndex);
                if (File.Exists(combatPath))
                {
                    File.Delete(combatPath);
                }

                if (_currentSaveSlot == slotIndex)
                {
                    _currentSaveSlot = -1;
                }

                OnSaveDeleted?.Invoke(slotIndex);
                OnSaveOperationComplete?.Invoke(new SaveResult { Success = true, SlotIndex = slotIndex, Message = "Delete successful" });

                Debug.Log($"Save deleted from slot {slotIndex}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to delete save: {ex.Message}");
                OnSaveOperationComplete?.Invoke(new SaveResult { Success = false, SlotIndex = slotIndex, Message = ex.Message });
                return false;
            }
        }

        public SaveInfo GetSaveInfo(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _maxSaveSlots)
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
                string json = File.ReadAllText(filePath);

                if (_useEncryption)
                {
                    json = DecryptString(json);
                }

                GameSaveData saveData = JsonUtility.FromJson<GameSaveData>(json);

                return new SaveInfo
                {
                    SlotIndex = slotIndex,
                    SaveTime = saveData.SaveTime,
                    PlayTime = saveData.PlayTime,
                    Level = saveData.CampaignData?.CurrentLevelIndex ?? 0,
                    HasData = true,
                    HasCombatData = saveData.CombatData != null
                };
            }
            catch
            {
                return null;
            }
        }

        public List<SaveInfo> GetAllSaveInfos()
        {
            List<SaveInfo> saveInfos = new List<SaveInfo>();

            for (int i = 0; i < _maxSaveSlots; i++)
            {
                SaveInfo info = GetSaveInfo(i);
                if (info == null)
                {
                    info = new SaveInfo
                    {
                        SlotIndex = i,
                        HasData = false
                    };
                }
                saveInfos.Add(info);
            }

            return saveInfos;
        }

        public bool HasSaveData(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _maxSaveSlots)
            {
                return false;
            }

            string filePath = GetSaveFilePath(slotIndex);
            return File.Exists(filePath);
        }

        public bool HasCombatSaveData(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _maxSaveSlots)
            {
                return false;
            }

            string filePath = GetCombatSaveFilePath(slotIndex);
            return File.Exists(filePath);
        }

        private string GetSaveFilePath(int slotIndex)
        {
            string fileName = Path.GetFileNameWithoutExtension(_saveFileName);
            string extension = Path.GetExtension(_saveFileName);
            string slotFileName = $"{fileName}_slot{slotIndex}{extension}";
            return Path.Combine(_saveDirectory, slotFileName);
        }

        private string GetCombatSaveFilePath(int slotIndex)
        {
            string fileName = Path.GetFileNameWithoutExtension(_combatSaveFileName);
            string extension = Path.GetExtension(_combatSaveFileName);
            string slotFileName = $"{fileName}_slot{slotIndex}{extension}";
            return Path.Combine(_saveDirectory, slotFileName);
        }

        private void ApplySaveData(GameSaveData saveData)
        {
            if (CampaignManager.Instance != null && saveData.CampaignData != null)
            {
                CampaignManager.Instance.LoadSaveData(saveData.CampaignData);
            }

            if (saveData.CombatData != null)
            {
                ApplyCombatSaveData(saveData.CombatData);
            }

            ApplySettingsData(saveData.SettingsData);
        }

        private void ApplyCombatSaveData(CombatSaveData combatData)
        {
            if (combatData == null)
            {
                return;
            }

            Debug.Log("Applying combat save data...");

            if (TurnManager.Instance != null)
            {
                TurnSystemSaveData turnData = new TurnSystemSaveData
                {
                    CurrentTurnNumber = combatData.CurrentTurnNumber,
                    CurrentPhase = combatData.CurrentPhase,
                    CurrentTurnPhase = combatData.CurrentTurnPhase,
                    CurrentCharacterIndex = combatData.CurrentCharacterIndex,
                    IsPlayerTurn = combatData.IsPlayerTurn,
                    IsInCombat = combatData.IsInCombat,
                    TurnCount = combatData.TurnCount,
                    UnitsThatMovedThisTurn = combatData.UnitsThatMovedThisTurn,
                    UnitsThatActedThisTurn = combatData.UnitsThatActedThisTurn
                };

                TurnManager.Instance.LoadSaveData(turnData);
            }

            if (AIManager.Instance != null && combatData.AIManagerData != null)
            {
                Dictionary<int, Character.Character> unitLookup = new Dictionary<int, Character.Character>();
                
                List<Character.Character> allUnits = new List<Character.Character>();
                if (TurnManager.Instance != null)
                {
                    allUnits.AddRange(TurnManager.Instance.PlayerUnits);
                    allUnits.AddRange(TurnManager.Instance.EnemyUnits);
                }

                foreach (var unit in allUnits)
                {
                    if (unit != null)
                    {
                        unitLookup[unit.GetInstanceID()] = unit;
                    }
                }

                AIManager.Instance.LoadSaveData(combatData.AIManagerData, unitLookup);
            }

            RestoreUnitStates(combatData);

            Debug.Log("Combat save data applied successfully");
        }

        private void RestoreUnitStates(CombatSaveData combatData)
        {
            Dictionary<string, ScriptableObjects.CharacterDataSO> characterDataLookup = LoadCharacterDataCache();
            Dictionary<string, ScriptableObjects.SkillDataSO> skillDataLookup = LoadSkillDataCache();

            if (TurnManager.Instance != null)
            {
                if (combatData.PlayerUnits != null)
                {
                    List<Character.Character> playerUnits = TurnManager.Instance.PlayerUnits;
                    for (int i = 0; i < combatData.PlayerUnits.Count && i < playerUnits.Count; i++)
                    {
                        var saveData = combatData.PlayerUnits[i];
                        var unit = playerUnits[i];
                        
                        if (unit != null)
                        {
                            unit.LoadSaveData(saveData, characterDataLookup, skillDataLookup);
                        }
                    }
                }

                if (combatData.EnemyUnits != null)
                {
                    List<Character.Character> enemyUnits = TurnManager.Instance.EnemyUnits;
                    for (int i = 0; i < combatData.EnemyUnits.Count && i < enemyUnits.Count; i++)
                    {
                        var saveData = combatData.EnemyUnits[i];
                        var unit = enemyUnits[i];
                        
                        if (unit != null)
                        {
                            unit.LoadSaveData(saveData, characterDataLookup, skillDataLookup);
                        }
                    }
                }
            }

            RestoreGridUnitOccupancy();
        }

        private void RestoreGridUnitOccupancy()
        {
            if (GridManager.Instance == null || TurnManager.Instance == null)
            {
                return;
            }

            for (int x = 0; x < GridManager.Instance.Width; x++)
            {
                for (int y = 0; y < GridManager.Instance.Height; y++)
                {
                    GridCell cell = GridManager.Instance.Grid[x, y];
                    if (cell != null)
                    {
                        cell.SetUnit(null);
                    }
                }
            }

            foreach (var unit in TurnManager.Instance.AllUnits)
            {
                if (unit != null && unit.IsAlive)
                {
                    GridCell cell = GridManager.Instance.GetCell(unit.GridPosition);
                    if (cell != null)
                    {
                        cell.SetUnit(unit);
                    }
                }
            }

            Debug.Log("Grid unit occupancy restored");
        }

        private Dictionary<string, ScriptableObjects.CharacterDataSO> LoadCharacterDataCache()
        {
            if (_characterDataCache == null || _characterDataCache.Count == 0)
            {
                _characterDataCache = new Dictionary<string, ScriptableObjects.CharacterDataSO>();
                
                ScriptableObjects.CharacterDataSO[] allData = Resources.LoadAll<ScriptableObjects.CharacterDataSO>("");
                foreach (var data in allData)
                {
                    if (data != null && !string.IsNullOrEmpty(data.Id))
                    {
                        _characterDataCache[data.Id] = data;
                    }
                }
            }

            return _characterDataCache;
        }

        private Dictionary<string, ScriptableObjects.SkillDataSO> LoadSkillDataCache()
        {
            if (_skillDataCache == null || _skillDataCache.Count == 0)
            {
                _skillDataCache = new Dictionary<string, ScriptableObjects.SkillDataSO>();
                
                ScriptableObjects.SkillDataSO[] allData = Resources.LoadAll<ScriptableObjects.SkillDataSO>("");
                foreach (var data in allData)
                {
                    if (data != null && !string.IsNullOrEmpty(data.Id))
                    {
                        _skillDataCache[data.Id] = data;
                    }
                }
            }

            return _skillDataCache;
        }

        private float GetPlayTime()
        {
            return 0f;
        }

        private SettingsSaveData GetSettingsData()
        {
            return new SettingsSaveData();
        }

        private void ApplySettingsData(SettingsSaveData settingsData)
        {
        }

        private string EncryptString(string plainText)
        {
            return plainText;
        }

        private string DecryptString(string cipherText)
        {
            return cipherText;
        }

        private void OnApplicationQuit()
        {
        }
    }

    [System.Serializable]
    public class GameSaveData
    {
        public string SaveTime;
        public float PlayTime;
        public CampaignSaveData CampaignData;
        public CombatSaveData CombatData;
        public SettingsSaveData SettingsData;
    }

    [System.Serializable]
    public class SettingsSaveData
    {
        public float MusicVolume = 1f;
        public float SFXVolume = 1f;
        public int Language = 0;
        public bool FullScreen = true;
        public int ResolutionWidth = 1920;
        public int ResolutionHeight = 1080;
    }

    public class SaveInfo
    {
        public int SlotIndex;
        public string SaveTime;
        public float PlayTime;
        public int Level;
        public bool HasData;
        public bool HasCombatData;
    }

    public struct SaveResult
    {
        public bool Success;
        public int SlotIndex;
        public string Message;
    }
}
