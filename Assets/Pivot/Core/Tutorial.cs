using System;

namespace Pivot.Core
{
    public sealed class TutorialStep
    {
        /// <summary>The cell to fill, or -1 for a step that is only read, or -2 for finishing the board alone.</summary>
        public int Cell = Read;
        public const int Read = -1, Alone = -2;
        /// <summary>Cells to point at.</summary>
        public int[] Look = Array.Empty<int>();
        public string Text;
        /// <summary>What to say about a wrong number. Slot 0 is for numbers without their own reply.</summary>
        public string[] Wrong = new string[6];
    }

    /// <summary>
    /// The lesson: one small board, solved together. Each step teaches one idea and lets the player try it,
    /// including the mistakes, because seeing the red dots explains them best.
    /// </summary>
    public sealed class Tutorial
    {
        public const int Size = 4;
        public static readonly int[] Solution = Puzzle.Parse("2321 3254 4523 1234");
        public static readonly int[] Start = Puzzle.Parse("23.1 ..54 45.. .234");

        public static readonly TutorialStep[] Steps =
        {
            new TutorialStep { Look = new[] { 14, 15 }, Text = "Neighbours that are one apart are linked. The green bar shows it: 3 and 4 are linked.\nDiagonals never count." },
            new TutorialStep { Look = new[] { 15 }, Text = "Every number needs an exact count of links. The dots under it keep score.\nThis 4 needs 2 links and has 1 so far." },
            new TutorialStep { Text = "The dots on the keys show what each number needs: 1 and 5 need one link, 2 and 4 need two, and 3 needs three." },
            new TutorialStep
            {
                Cell = 2, Look = new[] { 3 }, Text = "The corner 1 needs one link, and only a 2 links to a 1. The 4 below it cannot help.\nPut a 2 in the marked cell.",
                Wrong = new[] { "That does not link to the 1. Only a 2 is one apart from it.", null, null, null, null, null }
            },
            new TutorialStep
            {
                Cell = 5, Look = new[] { 1 }, Text = "This 3 is on the edge, so it has just three neighbours and must link to all of them.\nThe marked cell is 2 or 4. Try one.",
                Wrong = new[] { "That does not link to the 3. It has to be 2 or 4.", null, null, null, "Red dots: too many links. A 4 needs exactly two, but here it links to the 3 and to both 5s. Try the other one.", null }
            },
            new TutorialStep
            {
                Cell = 11, Look = new[] { 15 }, Text = "A corner has only two neighbours, so this 4 must link to both.\nThe marked cell is 3 or 5. Which one fits?",
                Wrong = new[] { "That does not link to the corner 4. It has to be 3 or 5.", null, null, null, null, "Too many again. A 5 needs exactly one link, and here it touches two 4s. Try the other one." }
            },
            new TutorialStep
            {
                Cell = 10, Look = new[] { 9, 14 }, Text = "The 3 below needs a 2 or 4 here. But the 5 on the left already has its one link.\nSo which number is left?",
                Wrong = new[] { "That does not link to the 3 below. It has to be 2 or 4.", null, null, null, "A 4 links to the 5 as well, and that 5 is already full. Try the other one.", null }
            },
            new TutorialStep { Text = "When you are stuck, Pencil keeps notes, Check finds mistakes and Hint explains the next step.\nThe ? button shows the rules at any time." },
            new TutorialStep
            {
                Cell = TutorialStep.Alone, Text = "Your turn. Two cells are left.\nTap one, then choose its number.",
                Wrong = new[] { "Not that one. Look at the dots around the cell: which neighbours still need a link?", null, null, null, null, null }
            },
            new TutorialStep { Text = "Solved! Every dot is green.\nThat is the whole game. There is always one answer, and you never have to guess." }
        };

        public int[] Cells { get; } = (int[])Start.Clone();
        public int Index { get; private set; }
        public int Selected { get; private set; } = Steps[0].Cell;
        public string Reply { get; private set; }
        public TutorialStep Step => Steps[Index];
        public bool IsLast => Index == Steps.Length - 1;
        /// <summary>Reading steps have a Next button. The others move on when the right number is in.</summary>
        public bool CanAdvance => Step.Cell == TutorialStep.Read && !IsLast;

        public void Advance() { if (CanAdvance) Go(); }

        void Go()
        {
            Index++; Reply = null;
            Selected = Step.Cell >= 0 ? Step.Cell : -1;
        }

        /// <summary>Only the last part lets the player choose a cell.</summary>
        public void Select(int cell) { if (Step.Cell == TutorialStep.Alone && Start[cell] == 0 && Cells[cell] != Solution[cell]) { Selected = cell; Reply = null; } }

        /// <summary>Writes a number. True when it was the right one.</summary>
        public bool Enter(int value)
        {
            if (Step.Cell == TutorialStep.Read) return false;
            if (Selected < 0) { Reply = "Tap one of the empty cells first."; return false; }
            Cells[Selected] = value;
            if (value != Solution[Selected]) { Reply = Step.Wrong[value] ?? Step.Wrong[0]; return false; }
            if (Step.Cell >= 0) { Go(); return true; }
            Selected = -1; Reply = "Right. One more.";
            if (Array.TrueForAll(Cells, c => c != 0) && PuzzleValidator.IsSolved(RuleSet.Standard, CellGrid.Of(Size), Cells)) Go();
            return true;
        }
    }
}
