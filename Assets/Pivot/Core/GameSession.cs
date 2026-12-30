using System;
using System.Collections.Generic;

namespace Pivot.Core
{
    /// <summary>One puzzle being played: the board, pencil marks, undo and redo, time and help used.</summary>
    public sealed class GameSession
    {
        struct Move { public int Cell, OldValue, NewValue, OldNotes, NewNotes; }

        public Puzzle Puzzle { get; }
        public RuleSet Rules { get; }
        public CellGrid Grid { get; }
        public int[] Cells { get; }
        /// <summary>Pencil marks: bit v set means the player marked v.</summary>
        public int[] Notes { get; }
        public float Seconds { get; set; }
        /// <summary>How many hints were opened, and which cells were revealed.</summary>
        public int HintsUsed { get; set; }
        public HashSet<int> Revealed { get; } = new HashSet<int>();
        public bool IsComplete { get; private set; }
        public bool CanUndo => _undo.Count > 0 && !IsComplete;
        public bool CanRedo => _redo.Count > 0 && !IsComplete;

        readonly Stack<Move> _undo = new Stack<Move>(), _redo = new Stack<Move>();

        public GameSession(Puzzle puzzle, RuleSet rules = null)
        {
            Puzzle = puzzle; Rules = rules ?? RuleSet.Standard; Grid = CellGrid.Of(puzzle.Size);
            Cells = (int[])puzzle.Givens.Clone();
            Notes = new int[Cells.Length];
        }

        public bool IsGiven(int cell) => Puzzle.Givens[cell] != 0;
        public int EmptyCount { get { int n = 0; foreach (int c in Cells) if (c == 0) n++; return n; } }
        public CellStatus Status(int cell) => PuzzleValidator.Check(Rules, Grid, Cells, cell);
        /// <summary>
        /// The numbers that at least one empty cell can still take, judged by the rule and the board only, as bits (1 &lt;&lt; number).
        /// It says nothing about where. A full board has no spots to judge, so every number counts.
        /// </summary>
        public int NumbersWithASpot()
        {
            int mask = 0; bool empty = false;
            for (int i = 0; i < Cells.Length; i++) if (Cells[i] == 0) { empty = true; mask |= PuzzleValidator.StillPossible(Rules, Grid, Cells, i); }
            return empty ? mask : ~0;
        }

        /// <summary>Writes a number, replacing any old one. Writing the same number again erases it.</summary>
        public bool Place(int cell, int value)
        {
            if (!Editable(cell) || value < 1 || value > Rules.MaxValue) return false;
            return Apply(new Move { Cell = cell, OldValue = Cells[cell], NewValue = Cells[cell] == value ? 0 : value, OldNotes = Notes[cell] });
        }

        public bool ToggleNote(int cell, int value)
        {
            if (!Editable(cell) || Cells[cell] != 0 || value < 1 || value > Rules.MaxValue) return false;
            return Apply(new Move { Cell = cell, OldNotes = Notes[cell], NewNotes = Notes[cell] ^ (1 << value) });
        }

        /// <summary>Clears the number, or the pencil marks when there is no number.</summary>
        public bool Erase(int cell)
        {
            if (!Editable(cell) || Cells[cell] == 0 && Notes[cell] == 0) return false;
            return Apply(new Move { Cell = cell, OldValue = Cells[cell], OldNotes = Notes[cell] });
        }

        /// <summary>The cell that changed, or -1.</summary>
        public int Undo()
        {
            if (!CanUndo) return -1;
            Move m = _undo.Pop(); _redo.Push(m);
            Cells[m.Cell] = m.OldValue; Notes[m.Cell] = m.OldNotes;
            return m.Cell;
        }

        public int Redo()
        {
            if (!CanRedo) return -1;
            Move m = _redo.Pop(); _undo.Push(m);
            Cells[m.Cell] = m.NewValue; Notes[m.Cell] = m.NewNotes;
            IsComplete = PuzzleValidator.IsSolved(Rules, Grid, Cells);
            return m.Cell;
        }

        /// <summary>Filled cells that differ from the solution. Only used when the player asks.</summary>
        public List<int> Mistakes()
        {
            var list = new List<int>();
            for (int i = 0; i < Cells.Length; i++) if (Cells[i] != 0 && Cells[i] != Puzzle.Solution[i]) list.Add(i);
            return list;
        }

        public Hint FindHint() => new HintSystem(Rules, Grid).Find(Puzzle.Givens, Cells, Puzzle.Solution);

        /// <summary>Restores a saved board. False when it does not belong to this puzzle.</summary>
        public bool Restore(int[] cells, int[] notes, float seconds, int hints, int[] revealed)
        {
            if (cells == null || notes == null || cells.Length != Cells.Length || notes.Length != Cells.Length) return false;
            for (int i = 0; i < cells.Length; i++)
                if (IsGiven(i) && cells[i] != Puzzle.Givens[i] || cells[i] < 0 || cells[i] > Rules.MaxValue) return false;
            Array.Copy(cells, Cells, cells.Length);
            Array.Copy(notes, Notes, notes.Length);
            Seconds = Math.Max(0, seconds); HintsUsed = Math.Max(0, hints);
            if (revealed != null) foreach (int c in revealed) Revealed.Add(c);
            IsComplete = PuzzleValidator.IsSolved(Rules, Grid, Cells);
            return true;
        }

        bool Editable(int cell) => !IsComplete && cell >= 0 && cell < Cells.Length && !IsGiven(cell);

        bool Apply(Move m)
        {
            _undo.Push(m); _redo.Clear();
            Cells[m.Cell] = m.NewValue; Notes[m.Cell] = m.NewNotes;
            IsComplete = PuzzleValidator.IsSolved(Rules, Grid, Cells);
            return true;
        }
    }
}
