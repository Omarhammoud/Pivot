namespace Pivot.Core
{
    /// <summary>Difficulty comes from the reasoning a puzzle demands, never from how many cells are empty.</summary>
    public static class DifficultyRater
    {
        /// <summary>This many separate short chains make a puzzle Expert even without a long one.</summary>
        public const int ManyChains = 6;

        /// <summary>More long chains than this stops being fun, so such puzzles are thrown away.</summary>
        public const int MaxLongChains = 8;

        /// <summary>False when the puzzle cannot be finished by fair reasoning.</summary>
        public static bool TryRate(LogicResult r, out Difficulty difficulty)
        {
            difficulty = Difficulty.Easy;
            if (!r.Solved || r.Uses[(int)Technique.LongChain] > MaxLongChains) return false;
            int chains = r.Uses[(int)Technique.ShortChain];
            if (r.Hardest == Technique.LongChain || chains >= ManyChains) difficulty = Difficulty.Expert;
            else if (r.Hardest == Technique.ShortChain) difficulty = Difficulty.Hard;
            else if (r.Hardest == Technique.Shared || r.Uses[(int)Technique.Fit] > r.Masks.Length / 4) difficulty = Difficulty.Medium;
            return true;
        }

        public static int Score(LogicResult r) =>
            r.Uses[1] + 2 * r.Uses[2] + 4 * r.Uses[3] + 10 * r.Uses[4] + 20 * r.Uses[5] + 2 * r.LongestChain;

        public static Technique Allowed(Difficulty d) =>
            d == Difficulty.Easy ? Technique.Fit : d == Difficulty.Medium ? Technique.Shared
            : d == Difficulty.Hard ? Technique.ShortChain : Technique.LongChain;
    }
}
