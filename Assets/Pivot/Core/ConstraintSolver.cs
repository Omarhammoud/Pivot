using System;

namespace Pivot.Core
{
    /// <summary>
    /// Exact solver: constraint propagation with forward checking, then backtracking on the cell with the
    /// fewest remaining values. Used to build solutions and to prove that a puzzle has exactly one.
    /// </summary>
    public sealed class ConstraintSolver
    {
        readonly RuleSet _rules;
        readonly CellGrid _grid;
        readonly Rng _rng;
        int _limit, _found;
        int[] _first;

        /// <summary>Search nodes used by the last call.</summary>
        public int Nodes { get; private set; }

        /// <param name="rng">Tries values in random order when given, otherwise lowest first.</param>
        public ConstraintSolver(RuleSet rules, CellGrid grid, Rng rng = null) { _rules = rules; _grid = grid; _rng = rng; }

        /// <summary>Counts solutions, stopping at the limit. Use 2 to test uniqueness.</summary>
        public int CountSolutions(int[] cells, int limit, out int[] firstSolution)
        {
            _limit = limit; _found = 0; _first = null; Nodes = 0;
            var masks = StartMasks(_rules, cells);
            if (Propagate(masks, null)) Search(masks);
            firstSolution = _first;
            return _found;
        }

        public int[] Solve(int[] cells) { CountSolutions(cells, 1, out int[] solution); return solution; }
        public bool HasUniqueSolution(int[] cells) => CountSolutions(cells, 2, out _) == 1;

        public static int[] StartMasks(RuleSet rules, int[] cells)
        {
            var masks = new int[cells.Length];
            for (int i = 0; i < cells.Length; i++) masks[i] = cells[i] == 0 ? rules.AllMask : 1 << cells[i];
            return masks;
        }

        void Search(int[] masks)
        {
            Nodes++;
            int best = -1, bestCount = int.MaxValue;
            for (int i = 0; i < masks.Length; i++)
            {
                int c = Bits.Count(masks[i]);
                if (c > 1 && c < bestCount) { best = i; bestCount = c; if (c == 2) break; }
            }
            if (best < 0)
            {
                _found++;
                if (_first == null) { _first = new int[masks.Length]; for (int i = 0; i < masks.Length; i++) _first[i] = Bits.Single(masks[i]); }
                return;
            }
            var values = new int[bestCount];
            for (int v = 1, n = 0; v <= _rules.MaxValue; v++) if ((masks[best] & (1 << v)) != 0) values[n++] = v;
            _rng?.Shuffle(values);
            foreach (int v in values)
            {
                var next = (int[])masks.Clone();
                next[best] = 1 << v;
                if (Propagate(next, new[] { best })) Search(next);
                if (_found >= _limit) return;
            }
        }

        /// <summary>Narrows masks until nothing changes. False when a cell has no value left.</summary>
        bool Propagate(int[] masks, int[] changed)
        {
            var queue = new Queue(_grid.Count);
            if (changed == null) for (int i = 0; i < _grid.Count; i++) queue.Add(i);
            else foreach (int c in changed) { queue.Add(c); foreach (int n in _grid.Neighbours(c)) queue.Add(n); }
            while (queue.Take(out int cell))
            {
                int[] around = _grid.Neighbours(cell);
                int centre = Star.Centre(_rules, masks, around, cell);
                if (centre == 0) return false;
                if (centre != masks[cell]) { masks[cell] = centre; foreach (int n in around) queue.Add(n); }
                foreach (int n in around)
                {
                    int keep = Star.Neighbour(_rules, masks, around, cell, n);
                    if (keep == 0) return false;
                    if (keep == masks[n]) continue;
                    masks[n] = keep;
                    queue.Add(n);
                    foreach (int m in _grid.Neighbours(n)) queue.Add(m);
                }
            }
            return true;
        }

        /// <summary>Cells waiting to be looked at, each at most once.</summary>
        sealed class Queue
        {
            readonly int[] _items; readonly bool[] _in; int _head, _count;
            public Queue(int size) { _items = new int[size]; _in = new bool[size]; }
            public void Add(int c) { if (_in[c]) return; _in[c] = true; _items[(_head + _count++) % _items.Length] = c; }
            public bool Take(out int c)
            {
                c = 0; if (_count == 0) return false;
                c = _items[_head]; _head = (_head + 1) % _items.Length; _count--; _in[c] = false; return true;
            }
        }
    }
}
