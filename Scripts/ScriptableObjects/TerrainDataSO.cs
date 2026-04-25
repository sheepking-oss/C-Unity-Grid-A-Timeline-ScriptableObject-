using UnityEngine;
using TurnBasedTactics.Enums;

namespace TurnBasedTactics.ScriptableObjects
{
    [CreateAssetMenu(fileName = "NewTerrain", menuName = "TurnBasedTactics/Terrain Data")]
    public class TerrainDataSO : BaseSO
    {
        [Header("地形类型")]
        [SerializeField] private TerrainType _terrainType;
        
        [Header("移动花费")]
        [SerializeField] private int _moveCost = 1;
        [SerializeField] private bool _isBlocked = false;
        
        [Header("属性加成")]
        [SerializeField] private int _defenseBonus = 0;
        [SerializeField] private int _avoidanceBonus = 0;
        [SerializeField] private int _attackBonus = 0;
        
        [Header("视觉效果")]
        [SerializeField] private Color _tileColor = Color.white;
        [SerializeField] private GameObject _terrainPrefab;
        [SerializeField] private Sprite _terrainSprite;

        public TerrainType TerrainType => _terrainType;
        public int MoveCost => _moveCost;
        public bool IsBlocked => _isBlocked;
        public int DefenseBonus => _defenseBonus;
        public int AvoidanceBonus => _avoidanceBonus;
        public int AttackBonus => _attackBonus;
        public Color TileColor => _tileColor;
        public GameObject TerrainPrefab => _terrainPrefab;
        public Sprite TerrainSprite => _terrainSprite;
    }
}
