// Uniform spatial hash over the lane so neighbour checks are close to O(n)
// instead of O(n²). Built from scratch each step with linked lists stored in
// int arrays: no allocations after the first build.
using System;
using System.Collections.Generic;

namespace PewPewSquad.Simulation
{
    public sealed class SpatialGrid
    {
        public readonly float CellSize;
        private readonly float originX, originY;
        public readonly int Cols, Rows;
        private readonly int[] head;
        private int[] next = new int[1024];
        private List<Unit> units;

        // Covers x in [minX, maxX], y in [minY, maxY]; anything outside is clamped to the border cells
        public SpatialGrid(float cellSize, float minX, float minY, float maxX, float maxY)
        {
            CellSize = cellSize;
            originX = minX;
            originY = minY;
            Cols = Math.Max(1, (int)Math.Ceiling((maxX - minX) / cellSize));
            Rows = Math.Max(1, (int)Math.Ceiling((maxY - minY) / cellSize));
            head = new int[Cols * Rows];
        }

        public int CellX(float x) => Clamp((int)((x - originX) / CellSize), Cols);
        public int CellY(float y) => Clamp((int)((y - originY) / CellSize), Rows);

        private static int Clamp(int v, int n) => v < 0 ? 0 : v >= n ? n - 1 : v;

        public void Build(List<Unit> list)
        {
            units = list;
            if (next.Length < list.Count) next = new int[Math.Max(list.Count, next.Length * 2)];
            for (int i = 0; i < head.Length; i++) head[i] = -1;
            for (int i = 0; i < list.Count; i++)
            {
                var u = list[i];
                if (u.Dead) { next[i] = -1; continue; }
                int c = CellY(u.Y) * Cols + CellX(u.X);
                next[i] = head[c];
                head[c] = i;
            }
        }

        // First index in a cell's chain, or -1; follow with Next
        public int First(int cx, int cy) => head[cy * Cols + cx];
        public int Next(int i) => next[i];
        public Unit this[int i] => units[i];
    }
}
