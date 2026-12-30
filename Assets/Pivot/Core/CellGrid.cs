using System;

namespace Pivot.Core
{
    /// <summary>Which cells touch which. Cells are numbered row by row from the top left. Diagonals never count.</summary>
    public sealed class CellGrid
    {
        public const int MinSize = 3, MaxSize = 8;
        static readonly CellGrid[] Cache = new CellGrid[MaxSize + 1];

        public int Size { get; }
        public int Count => Size * Size;
        readonly int[][] _neighbours;

        CellGrid(int size)
        {
            Size = size;
            _neighbours = new int[size * size][];
            var found = new int[4];
            for (int i = 0; i < _neighbours.Length; i++)
            {
                int x = i % size, y = i / size, n = 0;
                if (y > 0) found[n++] = i - size;
                if (x < size - 1) found[n++] = i + 1;
                if (y < size - 1) found[n++] = i + size;
                if (x > 0) found[n++] = i - 1;
                _neighbours[i] = new int[n];
                Array.Copy(found, _neighbours[i], n);
            }
        }

        public static CellGrid Of(int size)
        {
            if (size < MinSize || size > MaxSize) throw new ArgumentOutOfRangeException(nameof(size));
            return Cache[size] ?? (Cache[size] = new CellGrid(size));
        }

        public int[] Neighbours(int cell) => _neighbours[cell];
    }
}
