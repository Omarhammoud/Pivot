using Pivot.Core;

namespace Pivot.Game
{
    /// <summary>Runs the endless climb: where it starts, what comes next, and which puzzle that is.</summary>
    public sealed class DifficultyManager
    {
        readonly Profile _profile;
        public DifficultyManager(Profile profile) { _profile = profile; }

        public bool HasRun => _profile.EndlessRung >= 0;
        public PuzzleSpec Spec => EndlessLadder.Rungs[_profile.EndlessRung];
        public ulong Seed => SeedAt(_profile.EndlessCount);
        public PuzzleSpec NextSpec => EndlessLadder.Rungs[EndlessLadder.Next(_profile.EndlessRung)];
        public ulong NextSeed => SeedAt(_profile.EndlessCount + 1);

        public void StartRun(Difficulty start, ulong seed)
        {
            _profile.EndlessRung = EndlessLadder.FirstRung(start);
            _profile.EndlessCount = 0;
            _profile.EndlessSeed = seed.ToString();
        }

        ulong SeedAt(int count) => Rng.Mix(ulong.TryParse(_profile.EndlessSeed, out ulong s) ? s : 1, (ulong)count);
    }
}
