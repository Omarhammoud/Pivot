using System;

namespace Pivot.Core
{
    /// <summary>
    /// The rule of PIVOT. Two neighbours "link" when their values differ by exactly one.
    /// Every cell must have exactly <see cref="Need"/>(value) links.
    /// </summary>
    public sealed class RuleSet
    {
        /// <summary>1 and 5 need one link, 2 and 4 need two, 3 (the pivot) needs three.</summary>
        public static readonly RuleSet Standard = new RuleSet(1, 2, 3, 2, 1);

        readonly int[] _need;       // index = value, slot 0 unused
        readonly int[] _linkMask;   // values that link with a value, as a bit mask

        public int MaxValue { get; }
        /// <summary>Bit v is set for every value v in the game.</summary>
        public int AllMask { get; }

        /// <param name="needs">Links needed by the values 1, 2, 3 and so on.</param>
        public RuleSet(params int[] needs)
        {
            if (needs == null || needs.Length < 2 || needs.Length > 9) throw new ArgumentException("A rule needs 2 to 9 values.");
            MaxValue = needs.Length;
            _need = new int[MaxValue + 1];
            _linkMask = new int[MaxValue + 1];
            for (int v = 1; v <= MaxValue; v++)
            {
                if (needs[v - 1] < 0 || needs[v - 1] > 4) throw new ArgumentException("A cell has at most four neighbours.");
                _need[v] = needs[v - 1];
                AllMask |= 1 << v;
                if (v > 1) _linkMask[v] |= 1 << (v - 1);
                if (v < MaxValue) _linkMask[v] |= 1 << (v + 1);
            }
        }

        public int Need(int value) => _need[value];
        public int LinkMask(int value) => _linkMask[value];
        public static bool Links(int a, int b) => a > 0 && b > 0 && (a - b == 1 || b - a == 1);
    }

    public static class Bits
    {
        public static int Count(int mask) { int n = 0; while (mask != 0) { mask &= mask - 1; n++; } return n; }
        /// <summary>The value of a mask with one bit, or 0.</summary>
        public static int Single(int mask)
        {
            if (mask == 0 || (mask & (mask - 1)) != 0) return 0;
            int v = 0; while ((mask >>= 1) != 0) v++; return v;
        }
    }
}
