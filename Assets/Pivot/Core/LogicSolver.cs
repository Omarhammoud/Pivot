using System;
using System.Collections.Generic;

namespace Pivot.Core
{
    /// <summary>The ways a person can rule a number out, easiest first.</summary>
    public enum Technique
    {
        None = 0,
        /// <summary>A known number forces its neighbours: its links are full, or it needs every one it can get.</summary>
        Direct = 1,
        /// <summary>A number cannot sit here because the neighbours cannot give it the right count (includes corners and edges).</summary>
        Fit = 2,
        /// <summary>A cell is still unknown, but none of the numbers it could be would allow this neighbour.</summary>
        Shared = 3,
        /// <summary>Supposing a number breaks the rule within a few steps.</summary>
        ShortChain = 4,
        /// <summary>Supposing a number breaks the rule after a longer run of forced steps. Never needs a second guess.</summary>
        LongChain = 5
    }

    /// <summary>One number ruled out of one cell, and why.</summary>
    public sealed class Elimination
    {
        public int Cell, Value;
        public Technique Technique;
        /// <summary>The cell whose requirement gave the reason. For chains, the cell that breaks.</summary>
        public int Source;
        /// <summary>For chains: every cell touched on the way, in order. Otherwise null.</summary>
        public int[] Chain;
        /// <summary>Known masks when the deduction was made, so it can be explained.</summary>
        public int[] Masks;
    }

    public sealed class LogicResult
    {
        public bool Solved, Contradiction;
        public int[] Masks;
        public Technique Hardest;
        /// <summary>How many separate deductions used each technique.</summary>
        public readonly int[] Uses = new int[6];
        public int LongestChain;
        public readonly List<Elimination> Eliminations = new List<Elimination>();
        /// <summary>When asked to stop at the first placement: that cell, or -1.</summary>
        public int Placed = -1;
    }

    /// <summary>
    /// Solves the way a person does, always with the easiest deduction available. It never guesses: a puzzle it
    /// finishes has one solution and a full written reason for every cell. This is what grades difficulty and gives hints.
    /// </summary>
    public sealed class LogicSolver
    {
        /// <summary>A chain that looks at no more than this many forced cells counts as short.</summary>
        public const int ShortChainLength = 4;
        /// <summary>Longer chains exist, but nobody should have to hold more than this in their head.</summary>
        public const int MaxChainLength = 10;

        readonly RuleSet _rules;
        readonly CellGrid _grid;
        public LogicSolver(RuleSet rules, CellGrid grid) { _rules = rules; _grid = grid; }

        public LogicResult Solve(int[] cells, Technique allowed = Technique.LongChain, bool stopAtFirstPlacement = false)
        {
            var r = new LogicResult { Masks = ConstraintSolver.StartMasks(_rules, cells) };
            while (true)
            {
                if (stopAtFirstPlacement)
                    for (int i = 0; i < cells.Length; i++)
                        if (cells[i] == 0 && Bits.Single(r.Masks[i]) != 0) { r.Placed = i; return r; }
                foreach (int m in r.Masks) if (m == 0) { r.Contradiction = true; return r; }

                if (DirectOrShared(r, true) || allowed >= Technique.Fit && Fit(r)
                    || allowed >= Technique.Shared && DirectOrShared(r, false)
                    || allowed >= Technique.ShortChain && Chain(r, allowed)) continue;
                break;
            }
            r.Solved = true;
            foreach (int m in r.Masks) if (Bits.Single(m) == 0) r.Solved = false;
            if (r.Solved) // every number known; the rule still has to hold everywhere
            {
                var full = new int[cells.Length];
                for (int i = 0; i < full.Length; i++) full[i] = Bits.Single(r.Masks[i]);
                if (!PuzzleValidator.IsSolved(_rules, _grid, full)) { r.Solved = false; r.Contradiction = true; }
            }
            return r;
        }

        void Remove(LogicResult r, int cell, int gone, Technique t, int source, int[] chain)
        {
            var snapshot = (int[])r.Masks.Clone();
            for (int v = 1; v <= _rules.MaxValue; v++)
                if ((gone & (1 << v)) != 0)
                    r.Eliminations.Add(new Elimination { Cell = cell, Value = v, Technique = t, Source = source, Chain = chain, Masks = snapshot });
            r.Masks[cell] &= ~gone;
            r.Uses[(int)t]++;
            if (t > r.Hardest) r.Hardest = t;
            if (chain != null && chain.Length > r.LongestChain) r.LongestChain = chain.Length;
        }

        bool DirectOrShared(LogicResult r, bool known)
        {
            for (int c = 0; c < _grid.Count; c++)
            {
                if (Bits.Single(r.Masks[c]) != 0 != known) continue;
                int[] around = _grid.Neighbours(c);
                foreach (int n in around)
                {
                    int keep = Star.Neighbour(_rules, r.Masks, around, c, n);
                    if (keep == r.Masks[n]) continue;
                    Remove(r, n, r.Masks[n] & ~keep, known ? Technique.Direct : Technique.Shared, c, null);
                    return true;
                }
            }
            return false;
        }

        bool Fit(LogicResult r)
        {
            for (int c = 0; c < _grid.Count; c++)
            {
                int keep = Star.Centre(_rules, r.Masks, _grid.Neighbours(c), c);
                if (keep == r.Masks[c]) continue;
                Remove(r, c, r.Masks[c] & ~keep, Technique.Fit, c, null);
                return true;
            }
            return false;
        }

        bool Chain(LogicResult r, Technique allowed)
        {
            int limit = allowed >= Technique.LongChain ? MaxChainLength : ShortChainLength;
            int bestCell = -1, bestValue = 0, bestSource = 0;
            int[] best = null;
            for (int c = 0; c < _grid.Count; c++)
            {
                if (Bits.Single(r.Masks[c]) != 0) continue;
                for (int v = 1; v <= _rules.MaxValue; v++)
                {
                    if ((r.Masks[c] & (1 << v)) == 0) continue;
                    int cap = best == null ? limit : best.Length - 1;
                    int[] chain = Refute(r.Masks, c, v, cap, out int source);
                    if (chain == null) continue;
                    best = chain; bestCell = c; bestValue = v; bestSource = source;
                }
            }
            if (best == null) return false;
            Remove(r, bestCell, 1 << bestValue, best.Length <= ShortChainLength ? Technique.ShortChain : Technique.LongChain, bestSource, best);
            return true;
        }

        /// <summary>
        /// Supposes a value and follows forced steps, nearest first. Returns the cells narrowed on the way if the rule breaks
        /// within the cap, otherwise null.
        /// </summary>
        int[] Refute(int[] start, int cell, int value, int cap, out int source)
        {
            source = cell;
            if (cap < 1) return null;
            var masks = (int[])start.Clone();
            masks[cell] = 1 << value;
            var trail = new List<int>();
            var queue = new Queue<int>();
            var waiting = new bool[masks.Length];
            void Look(int c) { if (!waiting[c]) { waiting[c] = true; queue.Enqueue(c); } }
            void Touch(int c) { if (!trail.Contains(c)) trail.Add(c); }
            Look(cell);
            foreach (int n in _grid.Neighbours(cell)) Look(n);
            while (queue.Count > 0)
            {
                int c = queue.Dequeue(); waiting[c] = false;
                int[] around = _grid.Neighbours(c);
                int centre = Star.Centre(_rules, masks, around, c);
                if (centre == 0) { source = c; Touch(c); return trail.Count <= cap ? trail.ToArray() : null; }
                if (centre != masks[c]) { masks[c] = centre; Touch(c); foreach (int n in around) Look(n); }
                foreach (int n in around)
                {
                    int keep = Star.Neighbour(_rules, masks, around, c, n);
                    if (keep == masks[n]) continue;
                    Touch(n);
                    if (keep == 0) { source = n; return trail.Count <= cap ? trail.ToArray() : null; }
                    masks[n] = keep;
                    Look(n);
                    foreach (int m in _grid.Neighbours(n)) Look(m);
                }
                if (trail.Count > cap) return null;
            }
            return null;
        }
    }
}
