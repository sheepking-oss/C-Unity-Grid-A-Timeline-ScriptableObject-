using UnityEngine;
using TurnBasedTactics.Enums;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.ScriptableObjects;
using System.Collections.Generic;

namespace TurnBasedTactics.Grid
{
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance;

        [Header("网格配置")]
        [SerializeField] private int _width = 10;
        [SerializeField] private int _height = 10;
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private Vector3 _origin = Vector3.zero;
        
        [Header("地形数据")]
        [SerializeField] private List<TerrainDataSO> _terrainTypes;
        [SerializeField] private TerrainDataSO _defaultTerrain;
        
        [Header("可视化")]
        [SerializeField] private bool _showGridGizmos = true;
        [SerializeField] private GameObject _tilePrefab;
        [SerializeField] private Transform _tileParent;

        private GridCell[,] _grid;
        private Dictionary<TerrainType, TerrainDataSO> _terrainDictionary;
        private List<GridCell> _highlightedCells = new List<GridCell>();

        public int Width => _width;
        public int Height => _height;
        public float CellSize => _cellSize;
        public Vector3 Origin => _origin;
        public GridCell[,] Grid => _grid;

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

            InitializeTerrainDictionary();
            CreateGrid();
        }

        private void InitializeTerrainDictionary()
        {
            _terrainDictionary = new Dictionary<TerrainType, TerrainDataSO>();
            foreach (var terrain in _terrainTypes)
            {
                if (terrain != null && !_terrainDictionary.ContainsKey(terrain.TerrainType))
                {
                    _terrainDictionary.Add(terrain.TerrainType, terrain);
                }
            }
        }

        private void CreateGrid()
        {
            _grid = new GridCell[_width, _height];
            
            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    GridPosition position = new GridPosition(x, y);
                    _grid[x, y] = new GridCell(position, _defaultTerrain);
                }
            }
        }

        public void InitializeFromLevelData(LevelDataSO levelData)
        {
            _width = levelData.MapWidth;
            _height = levelData.MapHeight;
            
            CreateGrid();
            
            foreach (var terrainTile in levelData.TerrainData)
            {
                if (IsValidPosition(terrainTile.X, terrainTile.Y))
                {
                    TerrainDataSO terrainData = GetTerrainData(terrainTile.TerrainType);
                    _grid[terrainTile.X, terrainTile.Y].SetTerrain(terrainData);
                }
            }
        }

        public TerrainDataSO GetTerrainData(TerrainType terrainType)
        {
            if (_terrainDictionary.TryGetValue(terrainType, out TerrainDataSO terrainData))
            {
                return terrainData;
            }
            return _defaultTerrain;
        }

        public bool IsValidPosition(int x, int y)
        {
            return x >= 0 && x < _width && y >= 0 && y < _height;
        }

        public bool IsValidPosition(GridPosition position)
        {
            return IsValidPosition(position.X, position.Y);
        }

        public GridCell GetCell(int x, int y)
        {
            if (IsValidPosition(x, y))
            {
                return _grid[x, y];
            }
            return null;
        }

        public GridCell GetCell(GridPosition position)
        {
            return GetCell(position.X, position.Y);
        }

        public GridCell GetCellFromWorldPosition(Vector3 worldPosition)
        {
            int x = Mathf.FloorToInt((worldPosition.x - _origin.x) / _cellSize);
            int y = Mathf.FloorToInt((worldPosition.z - _origin.z) / _cellSize);
            return GetCell(x, y);
        }

        public Vector3 GetWorldPosition(GridPosition position)
        {
            return new Vector3(
                position.X * _cellSize + _origin.x + _cellSize / 2f,
                _origin.y,
                position.Y * _cellSize + _origin.z + _cellSize / 2f
            );
        }

        public List<GridCell> GetNeighbors(GridCell cell, bool includeDiagonals = false)
        {
            List<GridCell> neighbors = new List<GridCell>();
            
            // 上下左右
            GridPosition[] directions = new GridPosition[]
            {
                new GridPosition(0, 1),
                new GridPosition(0, -1),
                new GridPosition(1, 0),
                new GridPosition(-1, 0)
            };

            foreach (var dir in directions)
            {
                GridPosition neighborPos = cell.Position + dir;
                if (IsValidPosition(neighborPos))
                {
                    neighbors.Add(GetCell(neighborPos));
                }
            }

            // 对角线
            if (includeDiagonals)
            {
                GridPosition[] diagonalDirections = new GridPosition[]
                {
                    new GridPosition(1, 1),
                    new GridPosition(1, -1),
                    new GridPosition(-1, 1),
                    new GridPosition(-1, -1)
                };

                foreach (var dir in diagonalDirections)
                {
                    GridPosition neighborPos = cell.Position + dir;
                    if (IsValidPosition(neighborPos))
                    {
                        neighbors.Add(GetCell(neighborPos));
                    }
                }
            }

            return neighbors;
        }

        public List<GridCell> GetCellsInRange(GridPosition center, int range, bool includeCenter = true)
        {
            List<GridCell> cells = new List<GridCell>();
            GridCell centerCell = GetCell(center);
            
            if (centerCell == null)
            {
                return cells;
            }

            for (int x = -range; x <= range; x++)
            {
                for (int y = -range; y <= range; y++)
                {
                    GridPosition checkPos = new GridPosition(center.X + x, center.Y + y);
                    if (IsValidPosition(checkPos))
                    {
                        GridCell cell = GetCell(checkPos);
                        int distance = centerCell.Position.ManhattanDistance(cell.Position);
                        
                        if (distance <= range)
                        {
                            if (includeCenter || cell != centerCell)
                            {
                                cells.Add(cell);
                            }
                        }
                    }
                }
            }

            return cells;
        }

        public List<GridCell> GetCellsInLine(GridPosition start, GridPosition direction, int length)
        {
            List<GridCell> cells = new List<GridCell>();
            GridPosition current = start;

            for (int i = 0; i < length; i++)
            {
                current = new GridPosition(current.X + direction.X, current.Y + direction.Y);
                if (IsValidPosition(current))
                {
                    cells.Add(GetCell(current));
                }
                else
                {
                    break;
                }
            }

            return cells;
        }

        public void HighlightCells(List<GridCell> cells, Color color)
        {
            ClearHighlights();
            _highlightedCells = new List<GridCell>(cells);
            
            foreach (var cell in cells)
            {
                // 这里应该调用UI或渲染系统来高亮单元格
                // 暂时用日志表示
                Debug.Log($"Highlighting cell {cell.Position} with color {color}");
            }
        }

        public void ClearHighlights()
        {
            foreach (var cell in _highlightedCells)
            {
                // 这里应该调用UI或渲染系统来清除高亮
                Debug.Log($"Clearing highlight for cell {cell.Position}");
            }
            _highlightedCells.Clear();
        }

        private void OnDrawGizmos()
        {
            if (!_showGridGizmos || _grid == null)
            {
                return;
            }

            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    GridCell cell = _grid[x, y];
                    Vector3 worldPos = GetWorldPosition(cell.Position);
                    
                    // 根据地形类型设置颜色
                    Gizmos.color = cell.TerrainData != null ? cell.TerrainData.TileColor : Color.white;
                    
                    // 绘制单元格
                    Gizmos.DrawCube(worldPos, Vector3.one * (_cellSize - 0.1f));
                    
                    // 绘制边框
                    Gizmos.color = Color.black;
                    Gizmos.DrawWireCube(worldPos, Vector3.one * _cellSize);
                }
            }
        }
    }
}
