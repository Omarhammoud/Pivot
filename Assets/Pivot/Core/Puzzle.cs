using System.Text;

namespace Pivot.Core
{
    public enum Difficulty { Easy, Medium, Hard, Expert }

    public sealed class Puzzle
    {
        public int Size;
        public Difficulty Difficulty;
        public ulong Seed;
        /// <summary>0 for a cell the player fills in.</summary>
        public int[] Givens;
        public int[] Solution;
        public Technique Hardest;
        /// <summary>Weighted effort of all the deductions; orders puzzles inside one difficulty.</summary>
        public int Score;

        public int ClueCount { get { int n = 0; foreach (int g in Givens) if (g != 0) n++; return n; } }

        public static string Text(int[] cells, int size)
        {
            var s = new StringBuilder();
            for (int i = 0; i < cells.Length; i++)
                s.Append(cells[i] == 0 ? "." : cells[i].ToString()).Append(i % size == size - 1 ? "\n" : " ");
            return s.ToString();
        }

        public static int[] Parse(string text)
        {
            var list = new System.Collections.Generic.List<int>();
            foreach (char c in text)
                if (c == '.') list.Add(0); else if (c >= '0' && c <= '9') list.Add(c - '0');
            return list.ToArray();
        }
    }
}
