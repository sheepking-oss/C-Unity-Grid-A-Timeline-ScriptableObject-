using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;

namespace TurnBasedTactics.ScriptableObjects
{
    [CreateAssetMenu(fileName = "NewEquipment", menuName = "TurnBasedTactics/Equipment Data")]
    public class EquipmentDataSO : BaseSO
    {
        [Header("装备类型")]
        [SerializeField] private EquipmentSlot _slot;
        [SerializeField] private CharacterClass _requiredClass;
        
        [Header("装备属性")]
        [SerializeField] private CharacterStats _statsBonus;
        [SerializeField] private int _weight = 0;
        
        [Header("等级需求")]
        [SerializeField] private int _requiredLevel = 1;
        
        [Header("特殊效果")]
        [SerializeField] private string _specialEffect;
        
        [Header("视觉效果")]
        [SerializeField] private Sprite _equipmentSprite;
        [SerializeField] private GameObject _equipmentModel;

        public EquipmentSlot Slot => _slot;
        public CharacterClass RequiredClass => _requiredClass;
        public CharacterStats StatsBonus => _statsBonus;
        public int Weight => _weight;
        public int RequiredLevel => _requiredLevel;
        public string SpecialEffect => _specialEffect;
        public Sprite EquipmentSprite => _equipmentSprite;
        public GameObject EquipmentModel => _equipmentModel;

        public bool CanEquip(CharacterClass characterClass, int level)
        {
            if (_requiredClass != CharacterClass.Warrior && _requiredClass != characterClass)
            {
                return false;
            }
            if (level < _requiredLevel)
            {
                return false;
            }
            return true;
        }
    }
}
