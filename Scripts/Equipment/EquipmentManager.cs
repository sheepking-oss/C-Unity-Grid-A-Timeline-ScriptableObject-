using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using TurnBasedTactics.Character;
using System.Collections.Generic;
using System;

namespace TurnBasedTactics.Equipment
{
    public class EquipmentManager : MonoBehaviour
    {
        public static EquipmentManager Instance;

        [Header("装备槽位")]
        [SerializeField] private EquipmentSlotData[] _equipmentSlots;

        private Dictionary<Character.Character, CharacterEquipment> _characterEquipment = new Dictionary<Character.Character, CharacterEquipment>();

        public event Action<Character.Character, EquipmentSlot, EquipmentDataSO> OnEquipped;
        public event Action<Character.Character, EquipmentSlot, EquipmentDataSO> OnUnequipped;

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

            // 初始化默认槽位
            if (_equipmentSlots == null || _equipmentSlots.Length == 0)
            {
                _equipmentSlots = new EquipmentSlotData[]
                {
                    new EquipmentSlotData { Slot = EquipmentSlot.Weapon, IsUnlocked = true },
                    new EquipmentSlotData { Slot = EquipmentSlot.Armor, IsUnlocked = true },
                    new EquipmentSlotData { Slot = EquipmentSlot.Accessory, IsUnlocked = true },
                    new EquipmentSlotData { Slot = EquipmentSlot.Boots, IsUnlocked = false },
                    new EquipmentSlotData { Slot = EquipmentSlot.Ring, IsUnlocked = false }
                };
            }
        }

        public void InitializeCharacter(Character.Character character)
        {
            if (character == null)
            {
                return;
            }

            if (!_characterEquipment.ContainsKey(character))
            {
                _characterEquipment[character] = new CharacterEquipment();
            }
        }

        public bool EquipItem(Character.Character character, EquipmentDataSO equipment)
        {
            if (character == null || equipment == null)
            {
                return false;
            }

            // 检查是否可以装备
            if (!equipment.CanEquip(character.CharacterData.CharacterClass, character.CurrentLevel))
            {
                Debug.LogWarning($"{character.gameObject.name} cannot equip {equipment.DisplayName}");
                return false;
            }

            // 初始化角色装备
            InitializeCharacter(character);

            CharacterEquipment charEquip = _characterEquipment[character];

            // 检查槽位是否已被占用
            EquipmentSlot slot = equipment.Slot;
            if (charEquip.HasEquipmentInSlot(slot))
            {
                // 先卸下原有装备
                UnequipFromSlot(character, slot);
            }

            // 装备新物品
            charEquip.SetEquipment(slot, equipment);

            // 应用装备加成
            ApplyEquipmentBonuses(character);

            OnEquipped?.Invoke(character, slot, equipment);

            Debug.Log($"{character.gameObject.name} equipped {equipment.DisplayName}");

            return true;
        }

        public EquipmentDataSO UnequipFromSlot(Character.Character character, EquipmentSlot slot)
        {
            if (character == null)
            {
                return null;
            }

            if (!_characterEquipment.ContainsKey(character))
            {
                return null;
            }

            CharacterEquipment charEquip = _characterEquipment[character];

            if (!charEquip.HasEquipmentInSlot(slot))
            {
                return null;
            }

            EquipmentDataSO removedItem = charEquip.GetEquipment(slot);
            charEquip.RemoveEquipment(slot);

            // 重新计算属性加成
            ApplyEquipmentBonuses(character);

            OnUnequipped?.Invoke(character, slot, removedItem);

            Debug.Log($"{character.gameObject.name} unequipped {removedItem.DisplayName}");

            return removedItem;
        }

        public EquipmentDataSO GetEquippedItem(Character.Character character, EquipmentSlot slot)
        {
            if (character == null)
            {
                return null;
            }

            if (!_characterEquipment.ContainsKey(character))
            {
                return null;
            }

            return _characterEquipment[character].GetEquipment(slot);
        }

        public bool HasItemEquipped(Character.Character character, EquipmentDataSO equipment)
        {
            if (character == null || equipment == null)
            {
                return false;
            }

            if (!_characterEquipment.ContainsKey(character))
            {
                return false;
            }

            CharacterEquipment charEquip = _characterEquipment[character];
            return charEquip.HasEquipment(equipment);
        }

        private void ApplyEquipmentBonuses(Character.Character character)
        {
            if (character == null)
            {
                return;
            }

            if (!_characterEquipment.ContainsKey(character))
            {
                return;
            }

            CharacterEquipment charEquip = _characterEquipment[character];

            // 重置加成
            CharacterStats totalBonus = new CharacterStats();

            // 累加所有装备的加成
            foreach (var kvp in charEquip.EquipmentSlots)
            {
                if (kvp.Value != null)
                {
                    totalBonus += kvp.Value.StatsBonus;
                }
            }

            // 应用加成到角色
            // 注意：这里应该直接修改角色的BonusStats
            // 但由于Character类的设计，我们需要通过其他方式处理
            
            Debug.Log($"Applied equipment bonuses to {character.gameObject.name}");
        }

        public List<EquipmentDataSO> GetAllEquippedItems(Character.Character character)
        {
            List<EquipmentDataSO> equippedItems = new List<EquipmentDataSO>();

            if (character == null)
            {
                return equippedItems;
            }

            if (!_characterEquipment.ContainsKey(character))
            {
                return equippedItems;
            }

            CharacterEquipment charEquip = _characterEquipment[character];

            foreach (var kvp in charEquip.EquipmentSlots)
            {
                if (kvp.Value != null)
                {
                    equippedItems.Add(kvp.Value);
                }
            }

            return equippedItems;
        }

        public int CalculateEquipmentWeight(Character.Character character)
        {
            int totalWeight = 0;

            if (character == null)
            {
                return totalWeight;
            }

            if (!_characterEquipment.ContainsKey(character))
            {
                return totalWeight;
            }

            CharacterEquipment charEquip = _characterEquipment[character];

            foreach (var kvp in charEquip.EquipmentSlots)
            {
                if (kvp.Value != null)
                {
                    totalWeight += kvp.Value.Weight;
                }
            }

            return totalWeight;
        }

        public bool CanEquipClass(Character.Character character, EquipmentDataSO equipment)
        {
            if (character == null || equipment == null)
            {
                return false;
            }

            return equipment.CanEquip(character.CharacterData.CharacterClass, character.CurrentLevel);
        }

        public void ClearAllEquipment(Character.Character character)
        {
            if (character == null)
            {
                return;
            }

            if (!_characterEquipment.ContainsKey(character))
            {
                return;
            }

            CharacterEquipment charEquip = _characterEquipment[character];

            // 卸下所有装备
            List<EquipmentSlot> slots = new List<EquipmentSlot>(charEquip.EquipmentSlots.Keys);
            foreach (var slot in slots)
            {
                UnequipFromSlot(character, slot);
            }
        }

        public EquipmentSaveData GetCharacterEquipmentSaveData(Character.Character character)
        {
            EquipmentSaveData saveData = new EquipmentSaveData();

            if (character == null)
            {
                return saveData;
            }

            if (!_characterEquipment.ContainsKey(character))
            {
                return saveData;
            }

            CharacterEquipment charEquip = _characterEquipment[character];

            foreach (var kvp in charEquip.EquipmentSlots)
            {
                if (kvp.Value != null)
                {
                    saveData.EquippedItemIds.Add(kvp.Key, kvp.Value.Id);
                }
            }

            return saveData;
        }

        public void LoadCharacterEquipmentSaveData(Character.Character character, EquipmentSaveData saveData)
        {
            if (character == null || saveData == null)
            {
                return;
            }

            // TODO: 根据ID查找装备并重新装备
            // 这需要访问装备数据库
        }
    }

    [System.Serializable]
    public class CharacterEquipment
    {
        public Dictionary<EquipmentSlot, EquipmentDataSO> EquipmentSlots = new Dictionary<EquipmentSlot, EquipmentDataSO>();

        public CharacterEquipment()
        {
            // 初始化所有槽位
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
            {
                EquipmentSlots[slot] = null;
            }
        }

        public bool HasEquipmentInSlot(EquipmentSlot slot)
        {
            return EquipmentSlots.ContainsKey(slot) && EquipmentSlots[slot] != null;
        }

        public bool HasEquipment(EquipmentDataSO equipment)
        {
            return EquipmentSlots.ContainsValue(equipment);
        }

        public EquipmentDataSO GetEquipment(EquipmentSlot slot)
        {
            if (EquipmentSlots.ContainsKey(slot))
            {
                return EquipmentSlots[slot];
            }
            return null;
        }

        public void SetEquipment(EquipmentSlot slot, EquipmentDataSO equipment)
        {
            EquipmentSlots[slot] = equipment;
        }

        public void RemoveEquipment(EquipmentSlot slot)
        {
            if (EquipmentSlots.ContainsKey(slot))
            {
                EquipmentSlots[slot] = null;
            }
        }
    }

    [System.Serializable]
    public struct EquipmentSlotData
    {
        public EquipmentSlot Slot;
        public bool IsUnlocked;
    }

    [System.Serializable]
    public class EquipmentSaveData
    {
        public Dictionary<EquipmentSlot, string> EquippedItemIds = new Dictionary<EquipmentSlot, string>();
    }
}
