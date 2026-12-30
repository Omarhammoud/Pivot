using System;
using Pivot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pivot.Game.UI
{
    /// <summary>The rules, over whatever is open. During a puzzle the board stays where it is and the clock stops.</summary>
    public sealed class RulesView : View
    {
        public override bool IsSheet => true;

        protected override void Build()
        {
            Shade();
            RectTransform c = Column(Root);
            RectTransform panel = Kit.Bottom(Kit.Rect(c, "Panel"), 16, 640);
            Kit.Box(panel, "Face", Kit.C.Background, 28).raycastTarget = true;
            Kit.Top(Kit.Label(panel, "Rules", 28, Kit.C.Ink, TextAnchor.MiddleLeft, true), 16, 48, 22, 70);
            Kit.At(Kit.IconButton(panel, "Close", "close", Ui.Back), 1, 0, -12, 16, 48, 48);
            RectTransform b = Kit.Rect(panel, "Content");
            b.offsetMin = new Vector2(22, 0); b.offsetMax = new Vector2(-22, 0);

            Line(b, 70, 48, "Neighbours that are one apart are linked. Diagonals never count.");
            Line(b, 126, 48, "Every number needs an exact count of links, no more and no fewer:");
            RectTransform row = Kit.Top(Kit.Rect(b, "Numbers"), 184, 72);
            NumberPad.Create(Kit, row, Game.Rules, null);

            Heading(b, 272, "What the dots mean");
            Legend(b, 304, 1, 0, "Green: a link it has");
            Legend(b, 334, 0, 1, "Empty: a link still missing");
            Legend(b, 364, 0, 0, "Red: too many, or too few possible");

            Heading(b, 402, "Good to know");
            Line(b, 432, 48, "A corner is never 3, because it has only two neighbours.");
            Line(b, 484, 48, "Numbers may repeat. Equal neighbours simply do not link.");
            Kit.Top(Kit.Button(b, "Tutorial", "Play the tutorial", Kit.C.Link, Kit.C.OnAccent, () => Ui.Show<TutorialView>()), 562, 54);
        }

        void Line(Transform b, float y, float height, string text) => Kit.Top(Kit.Label(b, text, 17, Kit.C.Ink), y, height);
        void Heading(Transform b, float y, string text) => Kit.Top(Kit.Label(b, text, 18, Kit.C.Ink, TextAnchor.MiddleLeft, true), y, 28);

        void Legend(Transform b, float y, int full, int empty, string text)
        {
            Image dot = Kit.At(Kit.Picture(b, "Dot"), 0, 0, 0, y + 6, 14 * Shapes.DotScale, 14 * Shapes.DotScale);
            dot.sprite = empty > 0 ? Shapes.Hole : Shapes.Dot; dot.raycastTarget = false;
            dot.color = full > 0 ? Kit.C.Link : empty > 0 ? Kit.C.Soft : Kit.C.Bad;
            Kit.Top(Kit.Label(b, text, 16, Kit.C.Ink), y, 28, 28);
        }
    }

    public sealed class LevelsView : View
    {
        const float ChapterHeight = 216, LockedHeight = 152;
        readonly Text[] _progress = new Text[Campaign.Chapters.Length];
        readonly RectTransform[] _grids = new RectTransform[Campaign.Chapters.Length], _chapters = new RectTransform[Campaign.Chapters.Length];
        RectTransform _body;

        protected override void Build()
        {
            _body = Page("Levels", true, Campaign.Chapters.Length * ChapterHeight + 20);
            for (int c = 0; c < Campaign.Chapters.Length; c++)
            {
                RectTransform b = _chapters[c] = Kit.Top(Kit.Rect(_body, "Chapter"), c * ChapterHeight, ChapterHeight);
                const float y = 6;
                Kit.Top(Kit.Label(b, $"{c + 1}. {Campaign.Chapters[c].Title}", 21, Kit.C.Ink, TextAnchor.MiddleLeft, true), y, 28, 0, 70);
                _progress[c] = Kit.Top(Kit.Label(b, "", 16, Kit.C.Soft, TextAnchor.MiddleRight), y, 28);
                Kit.Top(Kit.Label(b, Campaign.Chapters[c].Lesson, 15, Kit.C.Soft, TextAnchor.UpperLeft), y + 30, 40);
                _grids[c] = Kit.Top(Kit.Rect(b, "Levels"), y + 72, 118);
            }
        }

        public override void Refresh()
        {
            float top = 0;
            for (int c = 0; c < _grids.Length; c++)
            {
                foreach (Transform old in _grids[c]) Destroy(old.gameObject);
                bool open = Game.Profile.IsChapterOpen(c); int done = Game.Profile.LevelsDone(c), next = Game.Profile.NextLevel();
                // A locked chapter has no grid, so the next one moves up.
                float height = open ? ChapterHeight : LockedHeight;
                Kit.Top(_chapters[c], top, height); top += height;
                _progress[c].text = open ? $"{done} / {Campaign.LevelsPerChapter}" : "";
                if (!open)
                {
                    RectTransform shut = Kit.Top(Kit.Rect(_grids[c], "Locked"), 0, 54);
                    Kit.Box(shut, "Face", Kit.C.Given, 16);
                    Kit.At(Kit.Icon(shut, "lock", 22, Kit.C.Soft), 0, 0.5f, 16, 0, 22, 22);
                    int more = Campaign.NeededToUnlock - Game.Profile.LevelsDone(c - 1);
                    Kit.Label(shut, $"Finish {more} more in \"{Campaign.Chapters[c - 1].Title}\"", 16, Kit.C.Soft).rectTransform.offsetMin = new Vector2(50, 0);
                    continue;
                }
                for (int i = 0; i < Campaign.LevelsPerChapter; i++)
                {
                    int level = c * Campaign.LevelsPerChapter + i; bool solved = Game.Profile.Levels[level] > 0;
                    RectTransform t = Kit.Column(Kit.Card(_grids[c], "Level " + level, solved ? Kit.C.Link : level == next ? Kit.C.Ink : Kit.C.Cell, 16, out _), i % 5, 5, 9, i / 5 * 61, 52);
                    Kit.Label(t, (i + 1).ToString(), 21, solved ? Kit.C.OnAccent : level == next ? Kit.C.Background : Kit.C.Ink, TextAnchor.MiddleCenter, true);
                    Kit.Touch(t, () => Ui.Play(() => Game.PlayLevel(level)));
                }
            }
            ((RectTransform)_body.parent).sizeDelta = new Vector2(0, top + 20);
        }
    }

    public sealed class EndlessView : View
    {
        Tap _continue; Text _continueText, _best;
        readonly Text[] _times = new Text[4];

        protected override void Build()
        {
            RectTransform b = Page("Endless", false);
            Kit.Top(Kit.Label(b, "Pick where to start. Each solve leads to a harder puzzle, up to Expert 6×6.", 17, Kit.C.Soft), 2, 46);
            for (int i = 0; i < 4; i++)
            {
                var d = (Difficulty)i;
                RectTransform card = Kit.Top(Kit.Card(b, d + " card", Kit.C.Cell, 20, out _), 62 + i * 90, 78);
                Kit.Top(Kit.Label(card, Game.Config.Difficulties[d].Name, 21, Kit.C.Ink, TextAnchor.MiddleLeft, true), 13, 28, 20, 100);
                Kit.Top(Kit.Label(card, Game.Config.Difficulties[d].Description, 15, Kit.C.Soft), 41, 22, 20, 90);
                _times[i] = Kit.Label(card, "", 17, Kit.C.Ink, TextAnchor.MiddleRight); _times[i].rectTransform.offsetMax = new Vector2(-20, 0);
                Kit.Touch(card, () => Ui.Play(() => Game.StartEndless(d)));
            }
            _best = Kit.Top(Kit.Label(b, "", 16, Kit.C.Soft, TextAnchor.MiddleCenter), 432, 26);
            _continue = Kit.Bottom(Kit.Button(b, "Continue", "", Kit.C.Link, Kit.C.OnAccent, () => Ui.Play(Game.ContinueEndless)), 20, 56);
            _continueText = _continue.GetComponentInChildren<Text>();
        }

        public override void Refresh()
        {
            Profile p = Game.Profile;
            bool running = Game.Endless.HasRun && (p.EndlessCount > 0 || p.Saves[(int)GameMode.Endless].Exists);
            _continue.gameObject.SetActive(running);
            if (running) _continueText.text = $"Continue at puzzle {p.EndlessCount + 1}";
            _best.text = p.BestEndless > 0 ? $"Longest run: {p.BestEndless}" : "";
            for (int d = 0; d < 4; d++)
            {
                int best = 0;
                for (int s = 0; s < 3; s++) { int t = p.Best[d * 3 + s]; if (t > 0 && (best == 0 || t < best)) best = t; }
                _times[d].text = best > 0 ? "Best " + DailyPuzzle.Clock(best) : "";
            }
        }
    }

    public sealed class StatsView : View
    {
        RectTransform _body;
        protected override void Build() => _body = Page("Stats", true, 1000);

        public override void Refresh()
        {
            foreach (Transform old in _body) Destroy(old.gameObject);
            Profile p = Game.Profile; ThemeColors c = Kit.C;
            string[] big = { p.TotalSolved.ToString(), Game.Daily.Streak.ToString(), p.BestStreak.ToString() }, small = { "solved", "day streak", "best streak" };
            for (int i = 0; i < 3; i++)
            {
                RectTransform card = Kit.Column(Kit.Card(_body, small[i], c.Cell, 20, out _), i, 3, 10, 4, 92);
                Kit.Top(Kit.Label(card, big[i], 34, c.Ink, TextAnchor.MiddleCenter, true), 14, 40);
                Kit.Top(Kit.Label(card, small[i], 14, c.Soft, TextAnchor.MiddleCenter), 56, 22);
            }
            float y = Title("Best times without hints", 116);
            for (int s = 0; s < 3; s++) Kit.Column(Kit.Label(_body, $"{s + 4}×{s + 4}", 15, c.Soft, TextAnchor.MiddleRight), s + 1, 4, 0, y, 26);
            y += 28;
            for (int d = 0; d < 4; d++, y += 32)
            {
                Kit.Column(Kit.Label(_body, Game.Config.Difficulties[(Difficulty)d].Name, 17, c.Ink), 0, 4, 0, y, 30);
                for (int s = 0; s < 3; s++)
                {
                    int t = p.Best[d * 3 + s];
                    Kit.Column(Kit.Label(_body, t > 0 ? DailyPuzzle.Clock(t) : "–", 17, t > 0 ? c.Ink : c.Soft, TextAnchor.MiddleRight), s + 1, 4, 0, y, 30);
                }
            }
            y = Title("Achievements", y + 16);
            foreach (Achievement a in Achievement.All)
            {
                bool got = p.Achievements.Contains(a.Id);
                Image dot = Kit.Box(_body, "Mark", got ? c.Link : c.Given, 13); Kit.At(dot, 0, 0, 0, y + 9, 26, 26);
                if (got) Kit.Icon(dot.transform, "check", 16, c.OnAccent);
                Kit.Top(Kit.Label(_body, a.Title, 17, got ? c.Ink : c.Soft, TextAnchor.MiddleLeft, true), y + 1, 22, 40);
                Kit.Top(Kit.Label(_body, a.Text, 14, c.Soft), y + 22, 20, 40);
                y += 50;
            }
            y = Title("History", y + 14);
            if (p.History.Count == 0) { Kit.Top(Kit.Label(_body, "Finished puzzles appear here.", 16, c.Soft), y, 28); y += 32; }
            for (int i = 0; i < Mathf.Min(30, p.History.Count); i++, y += 44)
            {
                HistoryEntry h = p.History[i];
                Kit.Top(Kit.Label(_body, $"{h.Label}, {Game.Config.Difficulties[(Difficulty)h.Difficulty].Name} {h.Size}×{h.Size}", 16, c.Ink), y, 22, 0, 80);
                Kit.Top(Kit.Label(_body, h.Date + (h.Hints == 0 ? "" : h.Hints == 1 ? ", 1 hint" : $", {h.Hints} hints"), 13, c.Soft), y + 20, 18, 0, 80);
                Kit.Top(Kit.Label(_body, DailyPuzzle.Clock(h.Seconds), 17, c.Ink, TextAnchor.MiddleRight, true), y, 36);
            }
            var content = (RectTransform)_body.parent;
            content.sizeDelta = new Vector2(0, y + 24); content.anchoredPosition = Vector2.zero;
        }

        float Title(string text, float y) { Kit.Top(Kit.Label(_body, text, 20, Kit.C.Ink, TextAnchor.MiddleLeft, true), y, 30); return y + 36; }
    }

    /// <summary>Settings double as the pause screen: the clock stops while it is open.</summary>
    public sealed class SettingsView : View
    {
        protected override void Build()
        {
            RectTransform b = Page("Settings", false);
            SettingsData s = Game.Profile.Settings;
            Toggle(b, 0, "Sound effects", null, () => s.Sound, v => s.Sound = v);
            Toggle(b, 1, "Music", null, () => s.Music, v => s.Music = v);
            Toggle(b, 2, "Dark theme", null, () => s.Theme == 1, v => { s.Theme = v ? 1 : 0; Ui.Rebuild(); });
            Toggle(b, 3, "Show timer", null, () => s.ShowTimer, v => s.ShowTimer = v);
            Toggle(b, 4, "Mark mistakes as I play", "Off, you find them yourself or press Check", () => s.ShowMistakes, v => s.ShowMistakes = v);
            Toggle(b, 5, "Grey out finished numbers", "When a number has no spot left on the board", () => s.GreyFinished, v => s.GreyFinished = v);
            Kit.Top(Kit.Button(b, "Rules", "Rules", Kit.C.Cell, Kit.C.Ink, () => Ui.Show<RulesView>()), 428, 54);
            Kit.Top(Kit.Button(b, "Tutorial", "Play the tutorial", Kit.C.Cell, Kit.C.Ink, () => Ui.Show<TutorialView>()), 492, 54);
        }

        void Toggle(Transform parent, int i, string text, string note, Func<bool> get, Action<bool> set)
        {
            RectTransform row = Kit.Top(Kit.Rect(parent, text), i * 68, 64);
            Kit.Top(Kit.Label(row, text, 18, Kit.C.Ink), note == null ? 18 : 9, 28, 0, 70);
            if (note != null) Kit.Top(Kit.Label(row, note, 14, Kit.C.Soft), 34, 20, 0, 70);
            Image track = Kit.Box(row, "Track", get() ? Kit.C.Link : Kit.C.Line, 16); Kit.At(track, 1, 0.5f, 0, 0, 56, 32);
            Image knob = Kit.Box(track.transform, "Knob", Kit.C.Cell, 12); Kit.At(knob, 0, 0.5f, get() ? 28 : 4, 0, 24, 24);
            Kit.Touch(row, () =>
            {
                bool on = !get();
                Color from = track.color, to = on ? Kit.C.Link : Kit.C.Line; float x = knob.rectTransform.anchoredPosition.x;
                Tween.Run(track, 0, 0.14f, t => { track.color = Color.Lerp(from, to, t); knob.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(x, on ? 28 : 4, Tween.EaseOut(t)), 0); });
                set(on); Game.Save.Save(); Game.Refresh();
            });
        }
    }

    /// <summary>Shown after the board has had its moment.</summary>
    public sealed class ResultView : View
    {
        public override bool IsSheet => true;
        RectTransform _panel, _map;
        Text _title, _text, _extra, _nextText, _copyText;
        Tap _next, _copy;

        protected override void Build()
        {
            Shade();
            RectTransform c = Column(Root);
            _panel = Kit.Bottom(Kit.Rect(c, "Panel"), 20, 440);
            Kit.Box(_panel, "Face", Kit.C.Background, 28).raycastTarget = true;
            _title = Kit.Top(Kit.Label(_panel, "", 30, Kit.C.Ink, TextAnchor.MiddleLeft, true), 22, 40, 24, 24);
            _text = Kit.Top(Kit.Label(_panel, "", 17, Kit.C.Soft), 64, 26, 24, 24);
            _map = Kit.At(Kit.Rect(_panel, "Map"), 0, 0, 24, 106, 120, 120);
            _extra = Kit.Top(Kit.Label(_panel, "", 17, Kit.C.Ink, TextAnchor.UpperLeft), 104, 124, 164, 20);
            _next = Kit.Top(Kit.Button(_panel, "Next", "Next puzzle", Kit.C.Link, Kit.C.OnAccent, () => Ui.Play(() => { if (!Game.PlayNext()) Ui.Show<LevelsView>(); })), 246, 54, 24, 24);
            _nextText = _next.GetComponentInChildren<Text>();
            _copy = Kit.Top(Kit.Button(_panel, "Copy", "Copy result", Kit.C.Link, Kit.C.OnAccent, Copy), 246, 54, 24, 24);
            _copyText = _copy.GetComponentInChildren<Text>();
            Kit.Top(Kit.Button(_panel, "View board", "Look at the board", Kit.C.Given, Kit.C.Ink, Ui.Back), 310, 48, 24, 24);
            Kit.Top(Kit.Button(_panel, "Home", "Home", Kit.Clear(Kit.C.Cell), Kit.C.Ink, Ui.Home), 368, 48, 24, 24);
        }

        void Copy()
        {
            GUIUtility.systemCopyBuffer = Game.ShareText();
            _copyText.text = "Copied";
            Tween.Run(_copy, 9, 1.5f, t => { }, 0, () => _copyText.text = "Copy result");
        }

        public void Set(SolveResult result)
        {
            GameSession s = Game.Session;
            bool daily = Game.Mode == GameMode.Daily;
            _title.text = result != null && result.NewBest ? "New best time" : "Solved";
            string hints = s.HintsUsed == 0 ? "no hints" : s.HintsUsed == 1 ? "1 hint" : s.HintsUsed + " hints";
            _text.text = $"{Game.Config.Difficulties[s.Puzzle.Difficulty].Name} {s.Puzzle.Size}×{s.Puzzle.Size} in {DailyPuzzle.Clock(Mathf.RoundToInt(s.Seconds))}, {hints}";
            string extra = daily ? Game.Daily.Streak == 1 ? "1 day streak\nA new puzzle comes tomorrow." : $"{Game.Daily.Streak} day streak\nA new puzzle comes tomorrow."
                : Game.Mode == GameMode.Endless ? $"{Game.Profile.EndlessCount} solved this run" : $"{Game.Profile.LevelsDone(Game.Level / 10)} of 10 in \"{Campaign.Chapters[Game.Level / 10].Title}\"";
            if (result != null) foreach (Achievement a in result.NewAchievements) extra += $"\n{a.Title}: {a.Text.ToLowerInvariant()}";
            _extra.text = extra;
            _next.gameObject.SetActive(!daily); _copy.gameObject.SetActive(daily);

            // The same spoiler-free picture that gets shared.
            foreach (Transform old in _map) Destroy(old.gameObject);
            int n = s.Puzzle.Size; float cell = 120f / n;
            for (int i = 0; i < s.Cells.Length; i++)
                Kit.At(Kit.Box(_map, "Square", s.IsGiven(i) ? Kit.C.Line : s.Revealed.Contains(i) ? Kit.C.Hint : Kit.C.Link, cell * 0.2f), 0, 0, i % n * cell, i / n * cell, cell - 4, cell - 4);
        }
    }
}
