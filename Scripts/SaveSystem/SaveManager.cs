using UnityEngine;
using TurnBasedTactics.Campaign;
using System.Collections.Generic;
using System.IO;
using System;

namespace TurnBasedTactics.SaveSystem
{
    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance;

        [Header("存档设置")]
        [SerializeField] private string _saveFileName = "gameSave.json";
        [SerializeField] private bool _useEncryption = false;
        [SerializeField] private int _maxSaveSlots = 3;

        private string _saveDirectory;
        private int _currentSaveSlot = 0;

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

            // 设置存档目录
            _saveDirectory = Path.Combine(Application.persistentDataPath, "Saves");
            
            // 确保目录存在
            if (!Directory.Exists(_saveDirectory))
            {
                Directory.CreateDirectory(_saveDirectory);
            }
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

                // 收集战役进度
                if (CampaignManager.Instance != null)
                {
                    saveData.CampaignData = CampaignManager.Instance.GetSaveData();
                }

                // 收集设置
                saveData.SettingsData = GetSettingsData();

                // 序列化
                string json = JsonUtility.ToJson(saveData, true);

                // 加密（如果需要）
                if (_useEncryption)
                {
                    json = EncryptString(json);
                }

                // 写入文件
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

                // 读取文件
                string json = File.ReadAllText(filePath);

                // 解密（如果需要）
                if (_useEncryption)
                {
                    json = DecryptString(json);
                }

                // 反序列化
                GameSaveData saveData = JsonUtility.FromJson<GameSaveData>(json);

                // 应用存档数据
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
                    HasData = true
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

        private string GetSaveFilePath(int slotIndex)
        {
            string fileName = Path.GetFileNameWithoutExtension(_saveFileName);
            string extension = Path.GetExtension(_saveFileName);
            string slotFileName = $"{fileName}_slot{slotIndex}{extension}";
            return Path.Combine(_saveDirectory, slotFileName);
        }

        private void ApplySaveData(GameSaveData saveData)
        {
            // 应用战役进度
            if (CampaignManager.Instance != null && saveData.CampaignData != null)
            {
                CampaignManager.Instance.LoadSaveData(saveData.CampaignData);
            }

            // 应用设置
            ApplySettingsData(saveData.SettingsData);
        }

        private float GetPlayTime()
        {
            // TODO: 从游戏管理器获取游戏时间
            return 0f;
        }

        private SettingsSaveData GetSettingsData()
        {
            // TODO: 收集设置数据
            return new SettingsSaveData();
        }

        private void ApplySettingsData(SettingsSaveData settingsData)
        {
            // TODO: 应用设置数据
        }

        private string EncryptString(string plainText)
        {
            // TODO: 实现加密
            return plainText;
        }

        private string DecryptString(string cipherText)
        {
            // TODO: 实现解密
            return cipherText;
        }

        private void OnApplicationQuit()
        {
            // 自动保存（如果需要）
            // SaveGame(_currentSaveSlot);
        }
    }

    [System.Serializable]
    public class GameSaveData
    {
        public string SaveTime;
        public float PlayTime;
        public CampaignSaveData CampaignData;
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
    }

    public struct SaveResult
    {
        public bool Success;
        public int SlotIndex;
        public string Message;
    }
}
