using Pivot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pivot.Game.UI
{
    /// <summary>Three ways to play, one tap each.</summary>
    public sealed class HomeView : View
    {
        Text _dailyTitle, _dailyText, _levelsText, _endlessText, _streak;
        GridManager _logo;
        static readonly int[] LogoValues = { 2, 1, 5, 3, 4, 4, 2, 1, 5 };

        protected override void Build()
        {
            RectTransform c = Column(Root);
            RectTransform head = Kit.Top(Kit.Rect(c, "Head"), 0, 0);
            head.anchorMin = new Vector2(0, 1); head.offsetMin = new Vector2(0, -(Ui.Height - 470));
            RectTransform mark = Kit.At(Kit.Rect(head, "Logo"), 0.5f, 0.5f, 0, -34, 150, 150);
            // The real board, showing a 3 with its three links.
            _logo = GridManager.Create(Kit, mark, 3, 150, 5, null);
            _logo.Show(i => new CellLook { Value = LogoValues[i], Given = i != 3, Need = 0, Links = 0 }, LogoValues, false);
            Kit.At(Kit.Label(head, "PIVOT", 46, Kit.C.Ink, TextAnchor.MiddleCenter, true), 0.5f, 0.5f, 0, 82, 300, 60);

            RectTransform list = Kit.Bottom(Kit.Rect(c, "Modes"), 92, 370);
            Card(list, 0, 134, "Daily", Kit.C.Link, Kit.C.OnAccent, () => Ui.Play(Game.PlayDaily), out _dailyTitle, out _dailyText);
            _streak = Kit.Label(list, "", 17, Kit.C.OnAccent, TextAnchor.MiddleLeft, true);
            Kit.Top(_streak, 90, 26, 22, 22);
            Card(list, 146, 100, "Levels", Kit.C.Cell, Kit.C.Ink, () => Ui.Show<LevelsView>(), out _, out _levelsText);
            Card(list, 258, 100, "Endless", Kit.C.Cell, Kit.C.Ink, () => Ui.Show<EndlessView>(), out _, out _endlessText);

            RectTransform foot = Kit.Bottom(Kit.Rect(c, "Foot"), 14, 64);
            Foot(foot, 0, "help", "Rules", () => Ui.Show<RulesView>());
            Foot(foot, 1, "learn", "Tutorial", () => Ui.Show<TutorialView>());
            Foot(foot, 2, "stats", "Stats", () => Ui.Show<StatsView>());
            Foot(foot, 3, "settings", "Settings", () => Ui.Show<SettingsView>());
        }

        void Card(Transform parent, float y, float height, string title, Color back, Color ink, System.Action tap, out Text heading, out Text text)
        {
            RectTransform card = Kit.Top(Kit.Card(parent, title + " card", back, 24, out _), y, height);
            heading = Kit.Top(Kit.Label(card, title, 25, ink, TextAnchor.MiddleLeft, true), 18, 34, 22, 60);
            text = Kit.Top(Kit.Label(card, "", 17, ink), 53, 26, 22, 50);
            Kit.At(Kit.Icon(card, "next", 24, ink), 1, 0.5f, -20, 0, 24, 24);
            Kit.Touch(card, tap);
        }

        void Foot(Transform parent, int i, string icon, string text, System.Action tap)
        {
            RectTransform b = Kit.Column(Kit.Rect(parent, text), i, 4, 8, 0, 64);
            Kit.At(Kit.Icon(b, icon, 24, Kit.C.Ink), 0.5f, 0, 0, 8, 24, 24);
            Kit.Bottom(Kit.Label(b, text, 14, Kit.C.Ink, TextAnchor.MiddleCenter), 6, 20);
            Kit.Touch(b, tap);
        }

        public override void Refresh()
        {
            Profile p = Game.Profile;
            PuzzleSpec spec = Game.Daily.Spec;
            DailyRecord done = Game.Daily.Record;
            string name = $"{Game.Config.Difficulties[spec.Difficulty].Name} {spec.Size}×{spec.Size}";
            _dailyTitle.text = "Today";
            SavedGame saved = p.Saves[(int)GameMode.Daily];
            _dailyText.text = done != null ? $"Solved in {DailyPuzzle.Clock(done.Seconds)}" : saved.Exists && saved.DailyKey == Game.Daily.Key ? $"{name}, in progress" : name;
            int streak = Game.Daily.Streak;
            _streak.text = streak == 0 ? "Start a streak" : streak == 1 ? "1 day streak" : $"{streak} day streak";

            int next = p.NextLevel(), finished = 0;
            foreach (int l in p.Levels) if (l > 0) finished++;
            _levelsText.text = next < 0 ? "All 60 finished" : finished == 0 ? Campaign.Chapters[0].Title : $"{finished} of {Campaign.LevelCount}, next {next / 10 + 1}.{next % 10 + 1}";
            _endlessText.text = Game.Endless.HasRun && (p.EndlessCount > 0 || p.Saves[(int)GameMode.Endless].Exists) ? $"{p.EndlessCount} solved this run" : "It gets harder as you go";
        }
    }
}
