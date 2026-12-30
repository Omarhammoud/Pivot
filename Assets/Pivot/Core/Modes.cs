using System;
using System.Text;

namespace Pivot.Core
{
    public enum GameMode { Daily, Endless, Campaign }

    /// <summary>One puzzle a day. It depends only on the date, so everyone gets the same one.</summary>
    public static class DailyPuzzle
    {
        const ulong Salt = 0x5049564F54UL; // "PIVOT"

        public static string Key(DateTime date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        public static bool TryDate(string key, out DateTime date) => DateTime.TryParseExact(key, "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out date);

        /// <summary>The week climbs from gentle on Monday to Expert on Sunday.</summary>
        public static PuzzleSpec Spec(DateTime date)
        {
            switch (date.DayOfWeek)
            {
                case DayOfWeek.Monday: return new PuzzleSpec(5, Difficulty.Easy);
                case DayOfWeek.Tuesday: return new PuzzleSpec(5, Difficulty.Medium);
                case DayOfWeek.Wednesday: return new PuzzleSpec(6, Difficulty.Medium);
                case DayOfWeek.Thursday: return new PuzzleSpec(5, Difficulty.Hard);
                case DayOfWeek.Friday: return new PuzzleSpec(6, Difficulty.Hard);
                case DayOfWeek.Saturday: return new PuzzleSpec(5, Difficulty.Expert);
                default: return new PuzzleSpec(6, Difficulty.Expert);
            }
        }

        public static ulong Seed(DateTime date) => Rng.Mix(Salt, (ulong)(date.Year * 10000 + date.Month * 100 + date.Day));

        /// <summary>A result to share. It shows which cells were given, never any number.</summary>
        public static string Share(DateTime date, Puzzle puzzle, int seconds, int hints, int streak, System.Collections.Generic.ICollection<int> revealed)
        {
            var s = new StringBuilder();
            s.Append("PIVOT ").Append(Key(date)).Append('\n');
            s.Append(puzzle.Difficulty).Append(' ').Append(puzzle.Size).Append('×').Append(puzzle.Size).Append(" in ").Append(Clock(seconds));
            s.Append(hints == 0 ? ", no hints" : hints == 1 ? ", 1 hint" : ", " + hints + " hints");
            if (streak > 1) s.Append(", ").Append(streak).Append(" day streak");
            s.Append('\n');
            for (int i = 0; i < puzzle.Givens.Length; i++)
            {
                s.Append(puzzle.Givens[i] != 0 ? "⬜" : revealed != null && revealed.Contains(i) ? "🟨" : "🟦");
                if (i % puzzle.Size == puzzle.Size - 1 && i < puzzle.Givens.Length - 1) s.Append('\n');
            }
            return s.ToString();
        }

        public static string Clock(int seconds) => seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}" : $"{seconds / 60}:{seconds % 60:00}";
    }

    /// <summary>An endless climb. Every solve moves up one rung; the top rung repeats with new puzzles.</summary>
    public static class EndlessLadder
    {
        public static readonly PuzzleSpec[] Rungs = Build();

        static PuzzleSpec[] Build()
        {
            var rungs = new PuzzleSpec[12];
            for (int i = 0; i < 12; i++) rungs[i] = new PuzzleSpec(4 + i % 3, (Difficulty)(i / 3));
            return rungs;
        }

        public static int FirstRung(Difficulty d) => (int)d * 3;
        public static int Next(int rung) => Math.Min(rung + 1, Rungs.Length - 1);
    }

    public sealed class Chapter
    {
        public string Title, Lesson;
        public PuzzleSpec[] Levels;
    }

    /// <summary>Six chapters of ten levels. One mechanic throughout; only the reasoning gets deeper.</summary>
    public static class Campaign
    {
        public const int LevelsPerChapter = 10, NeededToUnlock = 7;
        const ulong Salt = 0x43414D50UL;

        public static readonly Chapter[] Chapters =
        {
            Make("First links", "Neighbours one apart are linked. Give every number its links.", (10, 4, Difficulty.Easy, 12)),
            Make("Neighbours", "When a number has all its links, no other neighbour may be one apart.", (6, 4, Difficulty.Easy, 0), (4, 5, Difficulty.Easy, 13)),
            Make("Edges and corners", "A corner has two neighbours, so it can never be a 3.", (4, 5, Difficulty.Easy, 0), (6, 4, Difficulty.Medium, 0)),
            Make("Shared cells", "A cell can be unknown and still tell you something.", (5, 5, Difficulty.Medium, 0), (5, 6, Difficulty.Medium, 0)),
            Make("What if", "Suppose a number. If the rule breaks, cross it out.", (3, 4, Difficulty.Hard, 0), (4, 5, Difficulty.Hard, 0), (3, 6, Difficulty.Hard, 0)),
            Make("Expert", "Follow each idea all the way to the end.", (3, 4, Difficulty.Expert, 0), (4, 5, Difficulty.Expert, 0), (3, 6, Difficulty.Expert, 0))
        };

        static Chapter Make(string title, string lesson, params (int count, int size, Difficulty d, int clues)[] parts)
        {
            var levels = new PuzzleSpec[LevelsPerChapter];
            int n = 0;
            foreach (var p in parts)
                for (int i = 0; i < p.count; i++)
                    levels[n++] = new PuzzleSpec(p.size, p.d, p.clues == 0 ? 0 : p.clues - i / 2); // clues thin out as a part goes on
            return new Chapter { Title = title, Lesson = lesson, Levels = levels };
        }

        public static int LevelCount => Chapters.Length * LevelsPerChapter;
        public static PuzzleSpec Spec(int level) => Chapters[level / LevelsPerChapter].Levels[level % LevelsPerChapter];
        public static ulong Seed(int level) => Rng.Mix(Salt, (ulong)level);
    }
}
