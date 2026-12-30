using System.Collections.Generic;
using System.Text;

namespace Pivot.Core
{
    public sealed class Hint
    {
        /// <summary>The cell the hint is about.</summary>
        public int Cell;
        public int Value;
        /// <summary>Cells whose requirement gives the reason.</summary>
        public int[] Sources;
        /// <summary>Every cell worth looking at, for highlighting.</summary>
        public int[] Relevant;
        /// <summary>What each cell could still be when the reason applies, for faint helper marks.</summary>
        public int[] Possible;
        public Technique Technique;
        /// <summary>True when the hint points at a mistake instead of a next step.</summary>
        public bool IsMistake;
        public string Direction, Deduction, Placement;
    }

    /// <summary>Finds the easiest next step from the player's own board and explains it. It never changes the board.</summary>
    public sealed class HintSystem
    {
        readonly RuleSet _rules;
        readonly CellGrid _grid;
        public HintSystem(RuleSet rules, CellGrid grid) { _rules = rules; _grid = grid; }

        /// <summary>Null when the board is already full and right.</summary>
        public Hint Find(int[] givens, int[] cells, int[] solution)
        {
            for (int i = 0; i < cells.Length; i++)
                if (cells[i] != 0 && cells[i] != solution[i]) return Mistake(givens, cells, solution);

            LogicResult r = new LogicSolver(_rules, _grid).Solve(cells, Technique.LongChain, true);
            if (r.Placed < 0) return Reveal(cells, solution);
            return Explain(r, solution);
        }

        Hint Mistake(int[] givens, int[] cells, int[] solution)
        {
            // Prefer a wrong cell whose own neighbourhood visibly breaks the rule.
            int cell = -1, source = -1;
            for (int i = 0; i < cells.Length; i++)
            {
                if (givens[i] != 0 || cells[i] == 0 || cells[i] == solution[i]) continue;
                if (cell < 0) cell = i;
                if (PuzzleValidator.Check(_rules, _grid, cells, i).IsContradiction) { cell = i; source = i; break; }
                foreach (int n in _grid.Neighbours(i))
                    if (source < 0 && PuzzleValidator.Check(_rules, _grid, cells, n).IsContradiction) { cell = i; source = n; }
            }
            string why;
            if (source >= 0)
            {
                CellStatus s = PuzzleValidator.Check(_rules, _grid, cells, source);
                why = $"The {cells[source]} {Place(source)} needs {Links(s.Need)}, but " +
                      (s.State == CellState.TooMany ? $"it already has {s.Links}." : $"it can reach only {s.Links + s.Open}.") +
                      $" The {cells[cell]} {Place(cell)} does not belong.";
            }
            else why = $"The {cells[cell]} {Place(cell)} does not break anything yet, but it leads to a dead end.";
            var relevant = Around(source >= 0 ? source : cell);
            if (!relevant.Contains(cell)) relevant.Add(cell);
            return new Hint
            {
                Cell = cell, Value = solution[cell], IsMistake = true, Technique = Technique.Direct,
                Sources = new[] { source >= 0 ? source : cell }, Relevant = relevant.ToArray(), Possible = new int[cells.Length],
                Direction = "Something here does not fit. Look at the marked cells again.",
                Deduction = why,
                Placement = $"This cell is {solution[cell]}."
            };
        }

        Hint Reveal(int[] cells, int[] solution)
        {
            for (int i = 0; i < cells.Length; i++)
                if (cells[i] == 0)
                    return new Hint
                    {
                        Cell = i, Value = solution[i], Sources = new[] { i }, Relevant = Around(i).ToArray(), Possible = new int[cells.Length],
                        Technique = Technique.LongChain, Direction = "Look at this cell.",
                        Deduction = "Every other number here breaks the rule further along.", Placement = $"This cell is {solution[i]}."
                    };
            return null;
        }

        Hint Explain(LogicResult r, int[] solution)
        {
            int cell = r.Placed;
            var reasons = new List<Elimination>();
            foreach (Elimination e in r.Eliminations) if (e.Cell == cell) reasons.Add(e);

            var sources = new List<int>(); var relevant = new List<int> { cell };
            Technique hardest = Technique.None;
            foreach (Elimination e in reasons)
            {
                if (e.Technique > hardest) hardest = e.Technique;
                if (!sources.Contains(e.Source)) sources.Add(e.Source);
                foreach (int c in e.Chain ?? Around(e.Source).ToArray()) if (!relevant.Contains(c)) relevant.Add(c);
            }

            var text = new StringBuilder();
            for (int i = 0; i < reasons.Count;)
            {
                Elimination e = reasons[i]; int gone = 0, first = i;
                while (i < reasons.Count && reasons[i].Technique == e.Technique && reasons[i].Source == e.Source && reasons[i].Masks == e.Masks)
                    gone |= 1 << reasons[i++].Value;
                if (first > 0) text.Append('\n');
                text.Append(Reason(e, gone, cell));
            }
            text.Append($"\nOnly {solution[cell]} is left.");

            int start = hardest <= Technique.Shared && sources.Count > 0 ? sources[sources.Count - 1] : cell;
            int known = Bits.Single(r.Masks[start]);
            string direction = hardest >= Technique.ShortChain ? $"Try numbers in the cell {Place(cell)} and see which ones survive."
                : start != cell && known != 0 ? $"Look at the {known} {Place(start)}. What does it still need?"
                : start != cell ? $"Look at the empty cell {Place(start)}. What could it be, and what would that need?"
                : $"Look at the cell {Place(cell)}. Which numbers can its neighbours support?";

            Elimination final = reasons.Count > 0 ? reasons[reasons.Count - 1] : null;
            return new Hint
            {
                Cell = cell, Value = solution[cell], Sources = sources.ToArray(), Relevant = relevant.ToArray(),
                Possible = final != null ? final.Masks : r.Masks, Technique = hardest,
                Direction = direction, Deduction = text.ToString(), Placement = $"This cell is {solution[cell]}."
            };
        }

        string Reason(Elimination e, int gone, int cell)
        {
            string not = $"this cell is not {List(gone, "or")}";
            switch (e.Technique)
            {
                case Technique.Direct:
                {
                    int v = Bits.Single(e.Masks[e.Source]), need = _rules.Need(v);
                    string who = $"The {v} {Place(e.Source)} needs {Links(need)}";
                    return (gone & _rules.LinkMask(v)) != 0
                        ? $"{who} and already has {(need == 1 ? "it" : "them")}, so {not}."
                        : $"{who} and has no neighbours to spare, so this cell must be {List(_rules.LinkMask(v), "or")}.";
                }
                case Technique.Fit:
                {
                    var parts = new List<string>();
                    for (int v = 1; v <= _rules.MaxValue; v++)
                    {
                        if ((gone & (1 << v)) == 0) continue;
                        Star.Range(_rules, e.Masks, _grid.Neighbours(cell), v, out int must, out int can);
                        int need = _rules.Need(v);
                        parts.Add(can < need ? $"A {v} here needs {Links(need)}, but {(can == 0 ? "no neighbour" : "only " + can)} can link."
                                             : $"A {v} here needs {Links(need)}, but {must} neighbours would link.");
                    }
                    return string.Join(" ", parts);
                }
                case Technique.Shared:
                    return $"The cell {Place(e.Source)} is {List(e.Masks[e.Source], "or")}. Either way, {not}.";
                default:
                    return $"Suppose this cell is {List(gone, "or")}. Follow the forced steps and the cell {Place(e.Source)} is left with no number, so {not}.";
            }
        }

        string Place(int cell) => $"in row {cell / _grid.Size + 1}, column {cell % _grid.Size + 1}";
        static string Links(int n) => n == 1 ? "1 link" : n + " links";

        List<int> Around(int cell) { var l = new List<int> { cell }; l.AddRange(_grid.Neighbours(cell)); return l; }

        static string List(int mask, string word)
        {
            var items = new List<string>();
            for (int v = 1; v < 16; v++) if ((mask & (1 << v)) != 0) items.Add(v.ToString());
            if (items.Count < 2) return items.Count == 0 ? "anything" : items[0];
            string last = items[items.Count - 1]; items.RemoveAt(items.Count - 1);
            return string.Join(", ", items) + " " + word + " " + last;
        }
    }
}
