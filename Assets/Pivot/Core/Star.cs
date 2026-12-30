namespace Pivot.Core
{
    /// <summary>
    /// The basic inference, on one cell and its neighbours ("a star"). Works on candidate masks.
    /// For a centre value v, "must" neighbours can only be linking values, "can" neighbours still might be.
    /// v survives exactly when must &lt;= need(v) &lt;= can.
    /// </summary>
    internal static class Star
    {
        public static void Range(RuleSet rules, int[] masks, int[] neighbours, int value, out int must, out int can)
        {
            must = can = 0;
            int link = rules.LinkMask(value);
            foreach (int n in neighbours)
            {
                int m = masks[n];
                if ((m & link) == 0) continue;
                can++;
                if ((m & ~link) == 0) must++;
            }
        }

        /// <summary>The values the centre can still take.</summary>
        public static int Centre(RuleSet rules, int[] masks, int[] neighbours, int cell)
        {
            int mask = masks[cell], keep = 0;
            for (int v = 1; v <= rules.MaxValue; v++)
            {
                if ((mask & (1 << v)) == 0) continue;
                Range(rules, masks, neighbours, v, out int must, out int can);
                if (must <= rules.Need(v) && rules.Need(v) <= can) keep |= 1 << v;
            }
            return keep;
        }

        /// <summary>The values a neighbour can still take as far as this centre is concerned.</summary>
        public static int Neighbour(RuleSet rules, int[] masks, int[] neighbours, int cell, int neighbour)
        {
            int mask = masks[cell], own = masks[neighbour], keep = 0;
            for (int v = 1; v <= rules.MaxValue; v++)
            {
                if ((mask & (1 << v)) == 0) continue;
                Range(rules, masks, neighbours, v, out int must, out int can);
                int link = rules.LinkMask(v), need = rules.Need(v);
                if ((own & link) != 0) { can--; if ((own & ~link) == 0) must--; } // now counts the other neighbours only
                if (must + 1 <= need && need <= can + 1) keep |= own & link;
                if (must <= need && need <= can) keep |= own & ~link;
            }
            return keep;
        }
    }
}
