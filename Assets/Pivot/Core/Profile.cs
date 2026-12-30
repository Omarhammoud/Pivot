using System;
using System.Collections.Generic;

namespace Pivot.Core
{
    [Serializable] public sealed class DailyRecord { public string Date; public int Seconds, Hints; }

    [Serializable] public sealed class HistoryEntry
    {
        public string Date; public int Mode, Size, Difficulty, Seconds, Hints; public string Label;
    }

    [Serializable] public sealed class SettingsData
    {
        public bool Sound = true, Music = true, ShowMistakes, GreyFinished, ShowTimer = true;
        /// <summary>0 light, 1 dark.</summary>
        public int Theme;
    }

    /// <summary>A half-finished puzzle. The puzzle itself is rebuilt from its seed.</summary>
    [Serializable] public sealed class SavedGame
    {
        public bool Exists; public int Mode, Level, Size, Difficulty, MinClues, GeneratorVersion; public string Seed, DailyKey;
        public int[] Cells, Notes, Revealed; public float Seconds; public int Hints;
    }

    /// <summary>Everything the game remembers. Plain fields, so Unity's JsonUtility can store it.</summary>
    [Serializable] public sealed class Profile
    {
        public const int HistoryLimit = 200;

        public int Version = 1;
        public bool TutorialDone;
        public SettingsData Settings = new SettingsData();
        public List<DailyRecord> Daily = new List<DailyRecord>();
        public List<HistoryEntry> History = new List<HistoryEntry>();
        /// <summary>Best seconds per campaign level, 0 when not finished.</summary>
        public int[] Levels = new int[Campaign.LevelCount];
        /// <summary>One slot per size and difficulty, see <see cref="Slot"/>.</summary>
        public int[] Solved = new int[12], Best = new int[12], TotalSeconds = new int[12];
        public int NoHintSolves, NoHintExperts, BestStreak;
        public int EndlessRung = -1, EndlessCount, BestEndless;
        public string EndlessSeed = "1";
        public List<string> Achievements = new List<string>();
        /// <summary>One saved game per mode.</summary>
        public SavedGame[] Saves = { new SavedGame(), new SavedGame(), new SavedGame() };

        /// <summary>Makes a profile from an older or damaged file safe to use.</summary>
        public void Repair()
        {
            if (Settings == null) Settings = new SettingsData();
            if (Daily == null) Daily = new List<DailyRecord>();
            Daily.RemoveAll(d => d == null || !DailyPuzzle.TryDate(d.Date, out _));
            if (History == null) History = new List<HistoryEntry>();
            if (Achievements == null) Achievements = new List<string>();
            Levels = Fit(Levels, Campaign.LevelCount); Solved = Fit(Solved, 12); Best = Fit(Best, 12); TotalSeconds = Fit(TotalSeconds, 12);
            if (EndlessRung >= EndlessLadder.Rungs.Length) EndlessRung = -1;
            var saves = new SavedGame[3];
            for (int i = 0; i < 3; i++) saves[i] = Saves != null && i < Saves.Length && Saves[i] != null ? Saves[i] : new SavedGame();
            Saves = saves;
        }

        static int[] Fit(int[] a, int n) { var b = new int[n]; if (a != null) Array.Copy(a, b, Math.Min(n, a.Length)); return b; }

        public static int Slot(int size, Difficulty d) => (int)d * 3 + size - 4;
        public int TotalSolved { get { int n = 0; foreach (int s in Solved) n += s; return n; } }

        public DailyRecord DailyFor(DateTime date) { string k = DailyPuzzle.Key(date); return Daily.Find(d => d.Date == k); }

        /// <summary>Days in a row up to today. A day not played yet does not break the streak until it is over.</summary>
        public int Streak(DateTime today)
        {
            var done = new HashSet<string>();
            foreach (DailyRecord d in Daily) done.Add(d.Date);
            DateTime day = done.Contains(DailyPuzzle.Key(today)) ? today : today.AddDays(-1);
            int n = 0;
            while (done.Contains(DailyPuzzle.Key(day))) { n++; day = day.AddDays(-1); }
            return n;
        }

        public int LevelsDone(int chapter)
        {
            int n = 0;
            for (int i = 0; i < Campaign.LevelsPerChapter; i++) if (Levels[chapter * Campaign.LevelsPerChapter + i] > 0) n++;
            return n;
        }

        public bool IsChapterOpen(int chapter) => chapter == 0 || LevelsDone(chapter - 1) >= Campaign.NeededToUnlock;

        /// <summary>The first unfinished level in an open chapter, or -1 when everything open is done.</summary>
        public int NextLevel()
        {
            for (int i = 0; i < Levels.Length; i++) if (Levels[i] == 0 && IsChapterOpen(i / Campaign.LevelsPerChapter)) return i;
            return -1;
        }

        /// <summary>Records a finished puzzle once. Returns what was new.</summary>
        public SolveResult Record(GameMode mode, Puzzle puzzle, int seconds, int hints, DateTime today, string dailyKey = null, int level = -1)
        {
            seconds = Math.Max(1, seconds);
            var result = new SolveResult();
            string label = mode == GameMode.Daily ? "Daily" : mode == GameMode.Campaign ? $"Level {level / 10 + 1}.{level % 10 + 1}" : "Endless";

            if (mode == GameMode.Daily)
            {
                if (Daily.Exists(d => d.Date == dailyKey)) return result; // a day counts once
                Daily.Add(new DailyRecord { Date = dailyKey, Seconds = seconds, Hints = hints });
                BestStreak = Math.Max(BestStreak, Streak(today));
            }
            if (mode == GameMode.Campaign && (Levels[level] == 0 || seconds < Levels[level])) Levels[level] = seconds;
            if (mode == GameMode.Endless)
            {
                EndlessCount++;
                BestEndless = Math.Max(BestEndless, EndlessCount);
                EndlessRung = EndlessLadder.Next(EndlessRung);
            }

            int slot = Slot(puzzle.Size, puzzle.Difficulty);
            Solved[slot]++; TotalSeconds[slot] += seconds;
            if (hints == 0)
            {
                // Only unaided solves set a best time.
                if (Best[slot] == 0 || seconds < Best[slot]) { result.NewBest = Best[slot] != 0; Best[slot] = seconds; }
                NoHintSolves++;
                if (puzzle.Difficulty == Difficulty.Expert) NoHintExperts++;
            }
            History.Insert(0, new HistoryEntry
            {
                Date = DailyPuzzle.Key(today), Mode = (int)mode, Size = puzzle.Size, Difficulty = (int)puzzle.Difficulty,
                Seconds = seconds, Hints = hints, Label = label
            });
            if (History.Count > HistoryLimit) History.RemoveRange(HistoryLimit, History.Count - HistoryLimit);
            foreach (Achievement a in Achievement.All)
                if (!Achievements.Contains(a.Id) && a.Earned(this)) { Achievements.Add(a.Id); result.NewAchievements.Add(a); }
            result.Counted = true;
            return result;
        }
    }

    public sealed class SolveResult
    {
        public bool Counted, NewBest;
        public readonly List<Achievement> NewAchievements = new List<Achievement>();
    }

    public sealed class Achievement
    {
        public string Id, Title, Text;
        public Func<Profile, bool> Earned;
        Achievement(string id, string title, string text, Func<Profile, bool> earned) { Id = id; Title = title; Text = text; Earned = earned; }

        public static readonly Achievement[] All =
        {
            new Achievement("first", "First link", "Solve a puzzle", p => p.TotalSolved >= 1),
            new Achievement("own", "Own work", "Solve 10 puzzles without hints", p => p.NoHintSolves >= 10),
            new Achievement("week", "Full week", "Play 7 dailies in a row", p => p.BestStreak >= 7),
            new Achievement("month", "Full month", "Play 30 dailies in a row", p => p.BestStreak >= 30),
            new Achievement("chapter", "Chapter closed", "Finish every level in a chapter", p => { for (int c = 0; c < Campaign.Chapters.Length; c++) if (p.LevelsDone(c) == Campaign.LevelsPerChapter) return true; return false; }),
            new Achievement("expert", "Clear head", "Solve an Expert without hints", p => p.NoHintExperts >= 1),
            new Achievement("climb", "Long climb", "Solve 12 in one endless run", p => p.BestEndless >= 12),
            new Achievement("hundred", "One hundred", "Solve 100 puzzles", p => p.TotalSolved >= 100),
            new Achievement("campaign", "The whole road", "Finish all 60 levels", p => Array.TrueForAll(p.Levels, l => l > 0))
        };
    }
}
