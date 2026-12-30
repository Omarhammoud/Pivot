using System;

namespace Pivot.Core
{
    public struct PuzzleSpec
    {
        public int Size;
        public Difficulty Difficulty;
        /// <summary>Never remove clues below this count. 0 means remove as many as the difficulty allows.</summary>
        public int MinClues;
        public PuzzleSpec(int size, Difficulty difficulty, int minClues = 0) { Size = size; Difficulty = difficulty; MinClues = minClues; }
    }

    /// <summary>
    /// Builds a full board, then takes numbers away one at a time, keeping a removal only while the puzzle can still be
    /// solved by the reasoning its difficulty allows. The finished puzzle is checked again by the exact solver.
    /// </summary>
    public sealed class PuzzleGenerator
    {
        /// <summary>Change this when generation changes, because it changes every daily puzzle.</summary>
        public const int Version = 1;
        public const int MaxAttempts = 400;

        readonly RuleSet _rules;
        public int Attempts { get; private set; }
        public PuzzleGenerator(RuleSet rules = null) { _rules = rules ?? RuleSet.Standard; }

        /// <summary>The same spec and seed always give the same puzzle.</summary>
        public Puzzle Generate(PuzzleSpec spec, ulong seed)
        {
            CellGrid grid = CellGrid.Of(spec.Size);
            var rng = new Rng(Rng.Mix(seed, (ulong)(spec.Size * 100 + (int)spec.Difficulty * 10 + Version)));
            var logic = new LogicSolver(_rules, grid);
            for (Attempts = 1; Attempts <= MaxAttempts; Attempts++)
            {
                int[] solution = Solution(grid, rng);
                Puzzle p = Carve(spec, grid, solution, logic, rng);
                if (p == null) continue;
                p.Seed = seed;
                return p;
            }
            throw new InvalidOperationException($"No {spec.Difficulty} {spec.Size}x{spec.Size} puzzle after {MaxAttempts} attempts (seed {seed}).");
        }

        int[] Solution(CellGrid grid, Rng rng)
        {
            // A few random starting numbers spread the search over the whole space of boards.
            while (true)
            {
                var start = new int[grid.Count];
                for (int i = 0; i < 2; i++) start[rng.Range(grid.Count)] = 1 + rng.Range(_rules.MaxValue);
                int[] full = new ConstraintSolver(_rules, grid, rng).Solve(start);
                if (full != null && IsInteresting(full)) return full;
            }
        }

        /// <summary>Boards should use most of the numbers and always show the pivot.</summary>
        bool IsInteresting(int[] full)
        {
            int seen = 0; bool pivot = false;
            foreach (int v in full) { seen |= 1 << v; pivot |= _rules.Need(v) >= 3; }
            return pivot && Bits.Count(seen) >= Math.Min(4, _rules.MaxValue);
        }

        Puzzle Carve(PuzzleSpec spec, CellGrid grid, int[] solution, LogicSolver logic, Rng rng)
        {
            Technique allowed = DifficultyRater.Allowed(spec.Difficulty);
            var cells = (int[])solution.Clone();
            var order = new int[cells.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            rng.Shuffle(order);
            int clues = cells.Length;
            LogicResult last = null;
            foreach (int c in order)
            {
                if (clues <= spec.MinClues) break;
                cells[c] = 0;
                LogicResult r = logic.Solve(cells, allowed);
                if (r.Solved && DifficultyRater.TryRate(r, out Difficulty d) && d <= spec.Difficulty) { clues--; last = r; }
                else cells[c] = solution[c];
            }
            if (last == null || !DifficultyRater.TryRate(last, out Difficulty reached) || reached != spec.Difficulty) return null;
            // Independent proof: the exact solver knows nothing about techniques.
            if (new ConstraintSolver(_rules, grid).CountSolutions(cells, 2, out int[] only) != 1) return null;
            for (int i = 0; i < only.Length; i++) if (only[i] != solution[i]) return null;
            return new Puzzle
            {
                Size = spec.Size, Difficulty = spec.Difficulty, Givens = cells, Solution = solution,
                Hardest = last.Hardest, Score = DifficultyRater.Score(last)
            };
        }
    }
}
