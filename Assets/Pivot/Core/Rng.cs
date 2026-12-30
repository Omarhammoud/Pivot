namespace Pivot.Core
{
    /// <summary>SplitMix64. Our own generator, so that a seed gives the same puzzle on every device, forever.</summary>
    public sealed class Rng
    {
        ulong _state;
        public Rng(ulong seed) { _state = seed; }

        public ulong Next()
        {
            unchecked
            {
                ulong z = _state += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        public int Range(int count) => (int)(Next() % (ulong)count);

        public void Shuffle(int[] items)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = Range(i + 1);
                int t = items[i]; items[i] = items[j]; items[j] = t;
            }
        }

        public static ulong Mix(ulong a, ulong b) => new Rng(unchecked(a * 0x9E3779B97F4A7C15UL ^ b)).Next();
    }
}
