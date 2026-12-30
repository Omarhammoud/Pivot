using System;
using Pivot.Core;

namespace Pivot.Game
{
    /// <summary>Knows what today is, whether today is done, and how the streak stands.</summary>
    public sealed class DailyPuzzleManager
    {
        readonly Profile _profile;
        /// <summary>The player's own calendar day. Tests replace it.</summary>
        public Func<DateTime> Clock = () => DateTime.Now;
        public DailyPuzzleManager(Profile profile) { _profile = profile; }

        public DateTime Today => Clock().Date;
        public string Key => DailyPuzzle.Key(Today);
        public PuzzleSpec Spec => DailyPuzzle.Spec(Today);
        public ulong Seed => DailyPuzzle.Seed(Today);
        public DailyRecord Record => _profile.DailyFor(Today);
        public int Streak => _profile.Streak(Today);
    }
}
