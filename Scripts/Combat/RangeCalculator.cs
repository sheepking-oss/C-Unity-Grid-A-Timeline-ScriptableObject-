using UnityEngine;
using TurnBasedTactics.DataStructures;
using TurnBasedTactics.Grid;
using System.Collections.Generic;

namespace TurnBasedTactics.Combat
{
    public static class RangeCalculator
    {
        public static List<GridCell> GetCellsInRange(
            GridPosition center,
            int range,
            RangeShape shape,
            bool includeCenter = true,
            bool checkMapBounds = true)
        {
            List<GridCell> cells = new List<GridCell>();

            if (GridManager.Instance == null)
                return cells;

            GridCell centerCell = GridManager.Instance.GetCell(center);
            if (centerCell == null)
                return cells;

            switch (shape)
            {
                case RangeShape.Diamond:
                    GetDiamondRange(center, range, ref cells, includeCenter, checkMapBounds);
                    break;
                case RangeShape.Square:
                    GetSquareRange(center, range, ref cells, includeCenter, checkMapBounds);
                    break;
                case RangeShape.Circle:
                    GetCircleRange(center, range, ref cells, includeCenter, checkMapBounds);
                    break;
                case RangeShape.Cross:
                    GetCrossRange(center, range, ref cells, includeCenter, checkMapBounds);
                    break;
                case RangeShape.XShape:
                    GetXShapeRange(center, range, ref cells, includeCenter, checkMapBounds);
                    break;
            }

            return cells;
        }

        public static List<GridCell> GetCellsInLine(
            GridPosition start,
            GridPosition direction,
            int length,
            LineShape shape,
            bool includeStart = false,
            bool checkMapBounds = true)
        {
            List<GridCell> cells = new List<GridCell>();

            if (GridManager.Instance == null)
                return cells;

            switch (shape)
            {
                case LineShape.Straight:
                    GetStraightLine(start, direction, length, ref cells, includeStart, checkMapBounds);
                    break;
                case LineShape.Diagonal:
                    GetDiagonalLine(start, direction, length, ref cells, includeStart, checkMapBounds);
                    break;
                case LineShape.AnyDirection:
                    GetBresenhamLine(start, direction, length, ref cells, includeStart, checkMapBounds);
                    break;
                case LineShape.Wide:
                    GetWideLine(start, direction, length, ref cells, includeStart, checkMapBounds);
                    break;
            }

            return cells;
        }

        public static List<GridCell> GetLineBetween(
            GridPosition start,
            GridPosition end,
            LineShape shape = LineShape.AnyDirection,
            bool includeStart = true,
            bool includeEnd = true)
        {
            List<GridCell> cells = new List<GridCell>();

            if (GridManager.Instance == null)
                return cells;

            switch (shape)
            {
                case LineShape.AnyDirection:
                    GetBresenhamLineBetween(start, end, ref cells, includeStart, includeEnd);
                    break;
                case LineShape.Straight:
                    GetStraightLineBetween(start, end, ref cells, includeStart, includeEnd);
                    break;
                default:
                    GetBresenhamLineBetween(start, end, ref cells, includeStart, includeEnd);
                    break;
            }

            return cells;
        }

        public static List<GridCell> GetAreaEffectCells(
            GridPosition source,
            GridPosition target,
            int areaRadius,
            AreaEffectShape shape,
            GridPosition casterPosition = default)
        {
            List<GridCell> cells = new List<GridCell>();

            if (GridManager.Instance == null)
                return cells;

            switch (shape)
            {
                case AreaEffectShape.Diamond:
                    GetDiamondRange(target, areaRadius, ref cells, true, true);
                    break;
                case AreaEffectShape.Square:
                    GetSquareRange(target, areaRadius, ref cells, true, true);
                    break;
                case AreaEffectShape.Circle:
                    GetCircleRange(target, areaRadius, ref cells, true, true);
                    break;
                case AreaEffectShape.Cross:
                    GetCrossRange(target, areaRadius, ref cells, true, true);
                    break;
                case AreaEffectShape.Line:
                    GetBresenhamLineBetween(casterPosition, target, ref cells, false, true);
                    break;
                case AreaEffectShape.SelfOnly:
                    GridCell selfCell = GridManager.Instance.GetCell(source);
                    if (selfCell != null)
                        cells.Add(selfCell);
                    break;
            }

            return cells;
        }

        public static bool HasLineOfSight(
            GridPosition start,
            GridPosition end,
            bool checkTerrain = true,
            bool checkUnits = true,
            bool checkWalls = true)
        {
            if (GridManager.Instance == null)
                return false;

            if (start == end)
                return true;

            List<GridCell> line = GetLineBetween(start, end, LineShape.AnyDirection, false, false);

            foreach (var cell in line)
            {
                if (checkTerrain && cell.TerrainData != null)
                {
                    if (cell.TerrainData.IsBlocked)
                        return false;
                }

                if (checkUnits && cell.IsOccupied)
                {
                    GridCell startCell = GridManager.Instance.GetCell(start);
                    GridCell endCell = GridManager.Instance.GetCell(end);
                    
                    if (startCell != null && endCell != null)
                    {
                        if (cell.Unit != startCell.Unit && cell.Unit != endCell.Unit)
                            return false;
                    }
                }
            }

            return true;
        }

        public static List<GridCell> FilterByLineOfSight(
            GridPosition observer,
            List<GridCell> cells,
            bool checkTerrain = true,
            bool checkUnits = true)
        {
            List<GridCell> visibleCells = new List<GridCell>();

            foreach (var cell in cells)
            {
                if (HasLineOfSight(observer, cell.Position, checkTerrain, checkUnits))
                {
                    visibleCells.Add(cell);
                }
            }

            return visibleCells;
        }

        private static void GetDiamondRange(
            GridPosition center,
            int range,
            ref List<GridCell> cells,
            bool includeCenter,
            bool checkMapBounds)
        {
            for (int x = -range; x <= range; x++)
            {
                for (int y = -range; y <= range; y++)
                {
                    int manhattanDistance = Mathf.Abs(x) + Mathf.Abs(y);
                    
                    if (manhattanDistance > range)
                        continue;

                    if (!includeCenter && manhattanDistance == 0)
                        continue;

                    GridPosition pos = new GridPosition(center.X + x, center.Y + y);
                    
                    if (checkMapBounds && !GridManager.Instance.IsValidPosition(pos))
                        continue;

                    GridCell cell = GridManager.Instance.GetCell(pos);
                    if (cell != null && !cells.Contains(cell))
                        cells.Add(cell);
                }
            }
        }

        private static void GetSquareRange(
            GridPosition center,
            int range,
            ref List<GridCell> cells,
            bool includeCenter,
            bool checkMapBounds)
        {
            for (int x = -range; x <= range; x++)
            {
                for (int y = -range; y <= range; y++)
                {
                    int chebyshevDistance = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
                    
                    if (!includeCenter && chebyshevDistance == 0)
                        continue;

                    GridPosition pos = new GridPosition(center.X + x, center.Y + y);
                    
                    if (checkMapBounds && !GridManager.Instance.IsValidPosition(pos))
                        continue;

                    GridCell cell = GridManager.Instance.GetCell(pos);
                    if (cell != null && !cells.Contains(cell))
                        cells.Add(cell);
                }
            }
        }

        private static void GetCircleRange(
            GridPosition center,
            int range,
            ref List<GridCell> cells,
            bool includeCenter,
            bool checkMapBounds)
        {
            float rangeSquared = range * range;

            for (int x = -range; x <= range; x++)
            {
                for (int y = -range; y <= range; y++)
                {
                    float euclideanDistanceSquared = x * x + y * y;
                    
                    if (euclideanDistanceSquared > rangeSquared)
                        continue;

                    if (!includeCenter && euclideanDistanceSquared == 0)
                        continue;

                    GridPosition pos = new GridPosition(center.X + x, center.Y + y);
                    
                    if (checkMapBounds && !GridManager.Instance.IsValidPosition(pos))
                        continue;

                    GridCell cell = GridManager.Instance.GetCell(pos);
                    if (cell != null && !cells.Contains(cell))
                        cells.Add(cell);
                }
            }
        }

        private static void GetCrossRange(
            GridPosition center,
            int range,
            ref List<GridCell> cells,
            bool includeCenter,
            bool checkMapBounds)
        {
            GridPosition[] directions = new GridPosition[]
            {
                new GridPosition(0, 1),
                new GridPosition(0, -1),
                new GridPosition(1, 0),
                new GridPosition(-1, 0)
            };

            if (includeCenter)
            {
                GridCell centerCell = GridManager.Instance.GetCell(center);
                if (centerCell != null)
                    cells.Add(centerCell);
            }

            foreach (var dir in directions)
            {
                for (int i = 1; i <= range; i++)
                {
                    GridPosition pos = new GridPosition(
                        center.X + dir.X * i,
                        center.Y + dir.Y * i);

                    if (checkMapBounds && !GridManager.Instance.IsValidPosition(pos))
                        continue;

                    GridCell cell = GridManager.Instance.GetCell(pos);
                    if (cell != null && !cells.Contains(cell))
                        cells.Add(cell);
                }
            }
        }

        private static void GetXShapeRange(
            GridPosition center,
            int range,
            ref List<GridCell> cells,
            bool includeCenter,
            bool checkMapBounds)
        {
            GridPosition[] diagonalDirections = new GridPosition[]
            {
                new GridPosition(1, 1),
                new GridPosition(1, -1),
                new GridPosition(-1, 1),
                new GridPosition(-1, -1)
            };

            if (includeCenter)
            {
                GridCell centerCell = GridManager.Instance.GetCell(center);
                if (centerCell != null)
                    cells.Add(centerCell);
            }

            foreach (var dir in diagonalDirections)
            {
                for (int i = 1; i <= range; i++)
                {
                    GridPosition pos = new GridPosition(
                        center.X + dir.X * i,
                        center.Y + dir.Y * i);

                    if (checkMapBounds && !GridManager.Instance.IsValidPosition(pos))
                        continue;

                    GridCell cell = GridManager.Instance.GetCell(pos);
                    if (cell != null && !cells.Contains(cell))
                        cells.Add(cell);
                }
            }
        }

        private static void GetStraightLine(
            GridPosition start,
            GridPosition direction,
            int length,
            ref List<GridCell> cells,
            bool includeStart,
            bool checkMapBounds)
        {
            int dx = direction.X != 0 ? (direction.X > 0 ? 1 : -1) : 0;
            int dy = direction.Y != 0 ? (direction.Y > 0 ? 1 : -1) : 0;

            if (dx != 0 && dy != 0)
            {
                if (Mathf.Abs(direction.X) >= Mathf.Abs(direction.Y))
                    dy = 0;
                else
                    dx = 0;
            }

            if (includeStart)
            {
                GridCell startCell = GridManager.Instance.GetCell(start);
                if (startCell != null)
                    cells.Add(startCell);
            }

            GridPosition current = start;
            for (int i = 0; i < length; i++)
            {
                current = new GridPosition(current.X + dx, current.Y + dy);

                if (checkMapBounds && !GridManager.Instance.IsValidPosition(current))
                    break;

                GridCell cell = GridManager.Instance.GetCell(current);
                if (cell != null && !cells.Contains(cell))
                    cells.Add(cell);
            }
        }

        private static void GetDiagonalLine(
            GridPosition start,
            GridPosition direction,
            int length,
            ref List<GridCell> cells,
            bool includeStart,
            bool checkMapBounds)
        {
            int dx = direction.X != 0 ? (direction.X > 0 ? 1 : -1) : 0;
            int dy = direction.Y != 0 ? (direction.Y > 0 ? 1 : -1) : 0;

            if (dx == 0) dx = 1;
            if (dy == 0) dy = 1;

            if (includeStart)
            {
                GridCell startCell = GridManager.Instance.GetCell(start);
                if (startCell != null)
                    cells.Add(startCell);
            }

            GridPosition current = start;
            for (int i = 0; i < length; i++)
            {
                current = new GridPosition(current.X + dx, current.Y + dy);

                if (checkMapBounds && !GridManager.Instance.IsValidPosition(current))
                    break;

                GridCell cell = GridManager.Instance.GetCell(current);
                if (cell != null && !cells.Contains(cell))
                    cells.Add(cell);
            }
        }

        private static void GetBresenhamLine(
            GridPosition start,
            GridPosition direction,
            int length,
            ref List<GridCell> cells,
            bool includeStart,
            bool checkMapBounds)
        {
            if (direction.X == 0 && direction.Y == 0)
                return;

            GridPosition end = new GridPosition(
                start.X + direction.X * length,
                start.Y + direction.Y * length);

            GetBresenhamLineBetween(start, end, ref cells, includeStart, true);
        }

        private static void GetWideLine(
            GridPosition start,
            GridPosition direction,
            int length,
            ref List<GridCell> cells,
            bool includeStart,
            bool checkMapBounds)
        {
            int dx = direction.X != 0 ? (direction.X > 0 ? 1 : -1) : 0;
            int dy = direction.Y != 0 ? (direction.Y > 0 ? 1 : -1) : 0;

            if (includeStart)
            {
                GridCell startCell = GridManager.Instance.GetCell(start);
                if (startCell != null)
                    cells.Add(startCell);
            }

            GridPosition current = start;
            for (int i = 0; i < length; i++)
            {
                current = new GridPosition(current.X + dx, current.Y + dy);

                if (checkMapBounds && !GridManager.Instance.IsValidPosition(current))
                    break;

                GridCell cell = GridManager.Instance.GetCell(current);
                if (cell != null && !cells.Contains(cell))
                    cells.Add(cell);

                if (dx != 0)
                {
                    GridPosition upPos = new GridPosition(current.X, current.Y + 1);
                    GridPosition downPos = new GridPosition(current.X, current.Y - 1);
                    
                    if (checkMapBounds)
                    {
                        if (GridManager.Instance.IsValidPosition(upPos))
                        {
                            GridCell upCell = GridManager.Instance.GetCell(upPos);
                            if (upCell != null && !cells.Contains(upCell))
                                cells.Add(upCell);
                        }
                        if (GridManager.Instance.IsValidPosition(downPos))
                        {
                            GridCell downCell = GridManager.Instance.GetCell(downPos);
                            if (downCell != null && !cells.Contains(downCell))
                                cells.Add(downCell);
                        }
                    }
                }
                else if (dy != 0)
                {
                    GridPosition leftPos = new GridPosition(current.X - 1, current.Y);
                    GridPosition rightPos = new GridPosition(current.X + 1, current.Y);
                    
                    if (checkMapBounds)
                    {
                        if (GridManager.Instance.IsValidPosition(leftPos))
                        {
                            GridCell leftCell = GridManager.Instance.GetCell(leftPos);
                            if (leftCell != null && !cells.Contains(leftCell))
                                cells.Add(leftCell);
                        }
                        if (GridManager.Instance.IsValidPosition(rightPos))
                        {
                            GridCell rightCell = GridManager.Instance.GetCell(rightPos);
                            if (rightCell != null && !cells.Contains(rightCell))
                                cells.Add(rightCell);
                        }
                    }
                }
            }
        }

        private static void GetBresenhamLineBetween(
            GridPosition start,
            GridPosition end,
            ref List<GridCell> cells,
            bool includeStart,
            bool includeEnd)
        {
            int x0 = start.X;
            int y0 = start.Y;
            int x1 = end.X;
            int y1 = end.Y;

            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);

            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;

            int err = dx - dy;
            int e2;

            GridPosition current = new GridPosition(x0, y0);

            while (true)
            {
                bool isStart = current.X == x0 && current.Y == y0;
                bool isEnd = current.X == x1 && current.Y == y1;

                if ((!isStart || includeStart) && (!isEnd || includeEnd))
                {
                    if (GridManager.Instance.IsValidPosition(current))
                    {
                        GridCell cell = GridManager.Instance.GetCell(current);
                        if (cell != null && !cells.Contains(cell))
                            cells.Add(cell);
                    }
                }

                if (isEnd)
                    break;

                e2 = 2 * err;

                if (e2 > -dy)
                {
                    err -= dy;
                    current.X += sx;
                }

                if (e2 < dx)
                {
                    err += dx;
                    current.Y += sy;
                }
            }
        }

        private static void GetStraightLineBetween(
            GridPosition start,
            GridPosition end,
            ref List<GridCell> cells,
            bool includeStart,
            bool includeEnd)
        {
            int dx = end.X - start.X;
            int dy = end.Y - start.Y;

            if (dx != 0 && dy != 0)
            {
                GetBresenhamLineBetween(start, end, ref cells, includeStart, includeEnd);
                return;
            }

            int stepX = dx != 0 ? (dx > 0 ? 1 : -1) : 0;
            int stepY = dy != 0 ? (dy > 0 ? 1 : -1) : 0;
            int steps = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));

            GridPosition current = start;

            for (int i = 0; i <= steps; i++)
            {
                bool isStart = i == 0;
                bool isEnd = i == steps;

                if ((!isStart || includeStart) && (!isEnd || includeEnd))
                {
                    if (GridManager.Instance.IsValidPosition(current))
                    {
                        GridCell cell = GridManager.Instance.GetCell(current);
                        if (cell != null && !cells.Contains(cell))
                            cells.Add(cell);
                    }
                }

                current = new GridPosition(current.X + stepX, current.Y + stepY);
            }
        }
    }
}
