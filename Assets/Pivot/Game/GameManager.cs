using System;
using System.Collections.Generic;
using Pivot.Core;
using UnityEngine;

namespace Pivot.Game
{
    /// <summary>The state of the game and everything a player can do. It knows nothing about how things look.</summary>
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] GameConfig _config;

        public GameConfig Config => _config;
        public SaveManager Save { get; private set; }
        public Profile Profile => Save.Profile;
        public DailyPuzzleManager Daily { get; private set; }
        public DifficultyManager Endless { get; private set; }
        public PuzzleSource Source { get; private set; }
        public RuleSet Rules { get; private set; }

        public GameSession Session { get; private set; }
        public GameMode Mode { get; private set; }
        public int Level { get; private set; }
        public string PuzzleDay { get; private set; }
        public int Selected { get; private set; } = -1;
        public bool Pencil { get; private set; }
        public Hint Hint { get; private set; }
        /// <summary>1 direction, 2 deduction, 3 placement.</summary>
        public int HintLevel { get; private set; }
        public List<int> Checked { get; private set; } = new List<int>();
        /// <summary>A short reply to the last action, or null.</summary>
        public string Message { get; private set; }
        /// <summary>The clock runs only while the board is open and nothing covers it.</summary>
        public bool ClockRuns { get; set; }

        public event Action PuzzleStarted, Changed;
        public event Action<int> Placed, Erased, Marked;
        public event Action<int> Satisfied;
        public event Action<SolveResult> Solved;

        float _sinceSave;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Save = new SaveManager();
            Rules = _config.Rules.Build();
            Daily = new DailyPuzzleManager(Profile);
            Endless = new DifficultyManager(Profile);
            Source = new PuzzleSource(Rules);
            if (Daily.Record == null) Source.Prepare(Daily.Spec, Daily.Seed);
        }

        void Update()
        {
            Source.Poll();
            if (Session == null || Session.IsComplete || !ClockRuns) return;
            Session.Seconds += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            if ((_sinceSave += Time.unscaledDeltaTime) > 15f) Store();
        }

        void OnApplicationPause(bool paused) { if (paused) Store(); }
        void OnApplicationFocus(bool focused) { if (!focused) Store(); }
        void OnApplicationQuit() => Store();

        // ---- starting puzzles

        public void PlayDaily()
        {
            string day = Daily.Key;
            Open(GameMode.Daily, Daily.Spec, Daily.Seed, 0, day);
        }

        public void PlayLevel(int level)
        {
            Open(GameMode.Campaign, Campaign.Spec(level), Campaign.Seed(level), level, null);
            if (level + 1 < Campaign.LevelCount) Source.Prepare(Campaign.Spec(level + 1), Campaign.Seed(level + 1));
        }

        public void StartEndless(Difficulty start)
        {
            Endless.StartRun(start, BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0));
            ContinueEndless();
        }

        public void ContinueEndless()
        {
            if (!Endless.HasRun) Endless.StartRun(Difficulty.Easy, 1);
            Open(GameMode.Endless, Endless.Spec, Endless.Seed, Profile.EndlessCount, null);
            Source.Prepare(Endless.NextSpec, Endless.NextSeed);
        }

        /// <summary>The puzzle after a finished one. False when there is nothing next.</summary>
        public bool PlayNext()
        {
            if (Mode == GameMode.Endless) { ContinueEndless(); return true; }
            if (Mode != GameMode.Campaign) return false;
            int next = Level + 1 < Campaign.LevelCount && Profile.IsChapterOpen((Level + 1) / Campaign.LevelsPerChapter) ? Level + 1 : Profile.NextLevel();
            if (next < 0) return false;
            PlayLevel(next);
            return true;
        }

        void Open(GameMode mode, PuzzleSpec spec, ulong seed, int level, string day)
        {
            Store();
            Source.Get(spec, seed, puzzle =>
            {
                Mode = mode; Level = level; PuzzleDay = day;
                Session = new GameSession(puzzle, Rules);
                SavedGame s = Profile.Saves[(int)mode];
                if (s.Exists && s.GeneratorVersion == PuzzleGenerator.Version && s.Level == level && s.Seed == seed.ToString() && (s.DailyKey ?? "") == (day ?? ""))
                    Session.Restore(s.Cells, s.Notes, s.Seconds, s.Hints, s.Revealed);
                // A daily that is already done opens finished, to look at or share.
                if (mode == GameMode.Daily && Profile.Daily.Find(d => d.Date == day) is DailyRecord record)
                    Session.Restore(puzzle.Solution, new int[puzzle.Solution.Length], record.Seconds, record.Hints, null);
                Selected = -1; Pencil = false; ClearHelp();
                PuzzleStarted?.Invoke();
                Changed?.Invoke();
            });
        }

        /// <summary>Writes the board being played, and everything else, to disk.</summary>
        public void Store()
        {
            _sinceSave = 0;
            if (Save == null) return;
            if (Session != null)
            {
                var revealed = new int[Session.Revealed.Count]; Session.Revealed.CopyTo(revealed);
                Profile.Saves[(int)Mode] = Session.IsComplete ? new SavedGame() : new SavedGame
                {
                    Exists = true, Mode = (int)Mode, Level = Level, Size = Session.Puzzle.Size, Difficulty = (int)Session.Puzzle.Difficulty,
                    GeneratorVersion = PuzzleGenerator.Version, Seed = Session.Puzzle.Seed.ToString(), DailyKey = PuzzleDay,
                    Cells = (int[])Session.Cells.Clone(), Notes = (int[])Session.Notes.Clone(), Revealed = revealed,
                    Seconds = Session.Seconds, Hints = Session.HintsUsed
                };
            }
            Save.Save();
        }

        // ---- playing

        public void Select(int cell)
        {
            if (Session == null || Session.IsComplete) return;
            Selected = cell == Selected ? -1 : cell;
            ClearHelp();
            Changed?.Invoke();
        }

        /// <summary>Moves the selection with the arrow keys.</summary>
        public void Move(int dx, int dy)
        {
            if (Session == null || Session.IsComplete) return;
            int n = Session.Puzzle.Size;
            if (Selected < 0) { Select(0); return; }
            int x = Selected % n + dx, y = Selected / n + dy;
            if (x >= 0 && x < n && y >= 0 && y < n) Select(y * n + x);
        }

        public void Enter(int value)
        {
            if (Session == null || Session.IsComplete) return;
            if (Selected < 0) { ClearHelp(); Message = "Tap an empty cell first."; Changed?.Invoke(); return; }
            int cell = Selected;
            if (Pencil && Session.Cells[cell] == 0)
            {
                if (!Session.ToggleNote(cell, value)) return;
                ClearHelp(); Marked?.Invoke(cell); Changed?.Invoke();
                return;
            }
            Write(cell, value);
        }

        void Write(int cell, int value)
        {
            int[] around = Session.Grid.Neighbours(cell);
            var before = new CellState[around.Length];
            for (int i = 0; i < around.Length; i++) before[i] = Session.Status(around[i]).State;
            if (!Session.Place(cell, value)) return;
            ClearHelp();
            if (Session.Cells[cell] == 0) Erased?.Invoke(cell);
            else
            {
                Placed?.Invoke(cell);
                if (Session.Status(cell).State == CellState.Satisfied) Satisfied?.Invoke(cell);
                for (int i = 0; i < around.Length; i++)
                    if (before[i] != CellState.Satisfied && Session.Status(around[i]).State == CellState.Satisfied) Satisfied?.Invoke(around[i]);
            }
            AfterMove();
        }

        public void Erase()
        {
            if (Session == null || Selected < 0 || !Session.Erase(Selected)) return;
            ClearHelp(); Erased?.Invoke(Selected); Changed?.Invoke();
        }

        public void TogglePencil()
        {
            if (Session == null || Session.IsComplete) return;
            Pencil = !Pencil; Message = null; Changed?.Invoke();
        }

        public void Undo() => Step(Session?.Undo() ?? -1);
        public void Redo() => Step(Session?.Redo() ?? -1);

        void Step(int cell)
        {
            if (cell < 0) return;
            Selected = cell; ClearHelp(); Erased?.Invoke(cell); AfterMove();
        }

        public void Check()
        {
            if (Session == null || Session.IsComplete) return;
            ClearHelp();
            Checked = Session.Mistakes();
            int left = Session.EmptyCount;
            Message = Checked.Count == 1 ? "1 number does not belong." : Checked.Count > 1 ? $"{Checked.Count} numbers do not belong."
                : $"Everything is right so far. {left} to go.";
            Changed?.Invoke();
        }

        public void AskHint()
        {
            if (Session == null || Session.IsComplete) return;
            ClearHelp();
            Hint = Session.FindHint();
            if (Hint == null) return;
            HintLevel = 1; Selected = -1; Session.HintsUsed++;
            Changed?.Invoke();
        }

        /// <summary>Goes one level deeper, or writes the number when the player asks for that after level 3.</summary>
        public void AdvanceHint()
        {
            if (Hint == null) return;
            if (HintLevel < 3)
            {
                if (++HintLevel == 3) Session.Revealed.Add(Hint.Cell);
                Changed?.Invoke();
                return;
            }
            int cell = Hint.Cell, value = Hint.Value;
            Selected = cell;
            Write(cell, value);
        }

        public void CloseHint() { ClearHelp(); Changed?.Invoke(); }

        /// <summary>Redraws, for example after a setting changed.</summary>
        public void Refresh() => Changed?.Invoke();

        void ClearHelp() { Hint = null; HintLevel = 0; Message = null; if (Checked.Count > 0) Checked = new List<int>(); }

        void AfterMove()
        {
            if (!Session.IsComplete) { Changed?.Invoke(); return; }
            Selected = -1; Pencil = false;
            SolveResult result = Profile.Record(Mode, Session.Puzzle, Mathf.RoundToInt(Session.Seconds), Session.HintsUsed, Daily.Today, PuzzleDay, Level);
            Store();
            Changed?.Invoke();
            Solved?.Invoke(result);
        }

        public string ShareText()
        {
            DailyPuzzle.TryDate(PuzzleDay, out DateTime date);
            return DailyPuzzle.Share(date, Session.Puzzle, Mathf.RoundToInt(Session.Seconds), Session.HintsUsed, Daily.Streak, Session.Revealed);
        }
    }
}
