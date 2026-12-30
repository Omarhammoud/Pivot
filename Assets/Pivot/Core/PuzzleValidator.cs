namespace Pivot.Core
{
    public enum CellState
    {
        Empty,
        /// <summary>Not enough links yet, but still reachable.</summary>
        Incomplete,
        /// <summary>Exactly the links it needs.</summary>
        Satisfied,
        /// <summary>Too many links.</summary>
        TooMany,
        /// <summary>Not enough open neighbours left to reach the target.</summary>
        TooFew
    }

    public readonly struct CellStatus
    {
        public readonly int Links, Need, Open;
        public readonly CellState State;
        public CellStatus(int links, int need, int open, CellState state) { Links = links; Need = need; Open = open; State = state; }
        public bool IsContradiction => State == CellState.TooMany || State == CellState.TooFew;
    }

    /// <summary>Judges boards against the rule only. It never looks at a solution.</summary>
    public static class PuzzleValidator
    {
        public static CellStatus Check(RuleSet rules, CellGrid grid, int[] cells, int cell)
        {
            int value = cells[cell];
            if (value == 0) return new CellStatus(0, 0, 0, CellState.Empty);
            int links = 0, open = 0, need = rules.Need(value);
            foreach (int n in grid.Neighbours(cell))
            {
                if (cells[n] == 0) open++;
                else if (RuleSet.Links(value, cells[n])) links++;
            }
            CellState state = links > need ? CellState.TooMany
                : links + open < need ? CellState.TooFew
                : links == need ? CellState.Satisfied : CellState.Incomplete;
            return new CellStatus(links, need, open, state);
        }

        /// <summary>
        /// The numbers that could go in a cell judging only by what is on the board around it, as bits (1 &lt;&lt; number).
        /// A neighbour that is already broken says nothing. Zero means that something nearby is wrong.
        /// </summary>
        public static int StillPossible(RuleSet rules, CellGrid grid, int[] cells, int cell)
        {
            var board = (int[])cells.Clone(); board[cell] = 0;
            int[] around = grid.Neighbours(cell);
            var broken = new bool[around.Length];
            for (int i = 0; i < around.Length; i++) broken[i] = Check(rules, grid, board, around[i]).IsContradiction;
            int mask = 0;
            for (int v = 1; v <= rules.MaxValue; v++)
            {
                board[cell] = v;
                bool fits = !Check(rules, grid, board, cell).IsContradiction;
                for (int i = 0; i < around.Length && fits; i++) fits = broken[i] || !Check(rules, grid, board, around[i]).IsContradiction;
                if (fits) mask |= 1 << v;
            }
            return mask;
        }

        /// <summary>True when every cell is filled and has exactly the links it needs.</summary>
        public static bool IsSolved(RuleSet rules, CellGrid grid, int[] cells)
        {
            if (cells.Length != grid.Count) return false;
            for (int i = 0; i < cells.Length; i++)
                if (cells[i] < 1 || cells[i] > rules.MaxValue) return false;
            for (int i = 0; i < cells.Length; i++)
                if (Check(rules, grid, cells, i).State != CellState.Satisfied) return false;
            return true;
        }

        /// <summary>True when any filled cell already breaks the rule.</summary>
        public static bool HasContradiction(RuleSet rules, CellGrid grid, int[] cells)
        {
            for (int i = 0; i < cells.Length; i++)
                if (Check(rules, grid, cells, i).IsContradiction) return true;
            return false;
        }
    }
}
