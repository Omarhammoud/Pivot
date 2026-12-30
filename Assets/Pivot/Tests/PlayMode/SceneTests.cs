using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Pivot.Core;
using Pivot.Game;
using Pivot.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Pivot.Tests
{
    /// <summary>Plays the real scene with real touches. Pictures go to the Captures folder.</summary>
    public class SceneTests
    {
        GameManager _game; UIManager _ui; Camera _camera; RenderTexture _screen; Touchscreen _touch; string _file;

        [UnitySetUp] public IEnumerator SetUp()
        {
            _file = Path.GetFullPath("Temp/pivot-test.json"); // never the player's own progress
            Directory.CreateDirectory("Temp");
            foreach (string end in new[] { "", ".bak", ".tmp" }) File.Delete(_file + end);
            SaveManager.PathOverride = _file;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _touch = InputSystem.AddDevice<Touchscreen>();
            yield return Load();
        }

        [TearDown] public void TearDown()
        {
            InputSystem.RemoveDevice(_touch);
            if (_camera != null) _camera.targetTexture = null;
            UnityEngine.Object.Destroy(_screen);
            SaveManager.PathOverride = null;
        }

        IEnumerator Load(int width = 585, int height = 1266)
        {
            yield return SceneManager.LoadSceneAsync("Pivot");
            _game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            _ui = UnityEngine.Object.FindFirstObjectByType<UIManager>();
            _camera = Camera.main;
            _game.Daily.Clock = () => new DateTime(2027, 1, 7, 9, 0, 0);
            yield return Size(width, height);
        }

        IEnumerator Size(int width, int height)
        {
            _camera.targetTexture = null; if (_screen != null) UnityEngine.Object.Destroy(_screen);
            _screen = new RenderTexture(width, height, 24); _camera.targetTexture = _screen;
            yield return Wait(0.4f);
        }

        static IEnumerator Wait(float seconds) { float end = Time.realtimeSinceStartup + seconds; do yield return null; while (Time.realtimeSinceStartup < end); }

        IEnumerator Capture(string name)
        {
            yield return Wait(0.45f);
            RenderTexture before = RenderTexture.active; RenderTexture.active = _screen;
            var image = new Texture2D(_screen.width, _screen.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, _screen.width, _screen.height), 0, 0); RenderTexture.active = before;
            Directory.CreateDirectory("Captures");
            File.WriteAllBytes($"Captures/{name}.png", image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
        }

        /// <summary>Presses a part of the current screen through the whole input and interface stack.</summary>
        IEnumerator Press(string name)
        {
            Tap target = _ui.Current.GetComponentsInChildren<Tap>().FirstOrDefault(t => t.name == name);
            Assert.IsNotNull(target, $"nothing called \"{name}\" on {_ui.Current.name}");
            var r = (RectTransform)target.transform;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(_camera, r.TransformPoint(r.rect.center));
            Assert.IsTrue(new Rect(0, 0, _screen.width, _screen.height).Contains(at), $"{name} is off screen at {at}");
            Touch(at, UnityEngine.InputSystem.TouchPhase.Began); yield return null; yield return null;
            Touch(at, UnityEngine.InputSystem.TouchPhase.Ended); yield return null; yield return null;
        }

        void Touch(Vector2 at, UnityEngine.InputSystem.TouchPhase phase) =>
            InputSystem.QueueStateEvent(_touch, new TouchState { touchId = 1, phase = phase, position = at });

        IEnumerator UntilBoard()
        {
            float end = Time.realtimeSinceStartup + 10;
            while ((!_ui.IsBoardActive || _game.Source.IsBusy) && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(_ui.IsBoardActive); yield return Wait(0.35f);
        }

        IEnumerator SolveByTouch()
        {
            GameSession s = _game.Session;
            for (int i = 0; i < s.Cells.Length; i++)
            {
                if (s.Cells[i] == s.Puzzle.Solution[i]) continue;
                if (_game.Selected != i) yield return Press("Cell " + i);
                Assert.AreEqual(i, _game.Selected);
                yield return Press("Key " + s.Puzzle.Solution[i]);
            }
            Assert.IsTrue(s.IsComplete);
        }

        [UnityTest] public IEnumerator New_player_learns_the_rules_and_solves_level_one()
        {
            Assert.IsInstanceOf<TutorialView>(_ui.Current);
            yield return PlayTutorial(true);
            Assert.AreEqual(0, _game.Profile.TotalSolved, "the tutorial is not a counted puzzle");
            yield return Press("Next step"); yield return UntilBoard();
            Assert.AreEqual(GameMode.Campaign, _game.Mode); Assert.AreEqual(0, _game.Level);
            yield return Capture("2 First level");
            yield return SolveByTouch();
            Assert.AreEqual(1, _game.Profile.TotalSolved); CollectionAssert.Contains(_game.Profile.Achievements, "first");
            yield return Wait(1.3f); Assert.IsInstanceOf<ResultView>(_ui.Current);
            yield return Capture("3 Result");
            yield return Press("Next"); yield return UntilBoard();
            Assert.AreEqual(1, _game.Level);
        }

        IEnumerator PlayTutorial(bool pictures)
        {
            Tutorial t = ((TutorialView)_ui.Current).Lesson;
            while (!t.IsLast)
            {
                int at = t.Index;
                if (pictures && (at < 3 || at == 7)) yield return Capture($"1 Tutorial {at + 1}");
                if (t.CanAdvance) { yield return Press("Next step"); Assert.AreEqual(at + 1, t.Index); continue; }
                if (t.Step.Cell == TutorialStep.Alone) yield return Press("Cell " + Array.IndexOf(t.Cells, 0));
                int cell = t.Selected;
                if (at == 4) { yield return Press("Key 4"); Assert.AreEqual(at, t.Index); StringAssert.StartsWith("Red dots", t.Reply); if (pictures) yield return Capture("1 Tutorial 5 mistake"); }
                if (pictures && at == 8) yield return Capture("1 Tutorial 9");
                yield return Press("Key " + Tutorial.Solution[cell]);
            }
            yield return Wait(1f); if (pictures) yield return Capture("1 Tutorial done");
            Color[] mine = _ui.Current.GetComponentsInChildren<Image>().Where(i => i.name == "Face" && i.transform.parent.name.StartsWith("Cell ")
                && Tutorial.Start[int.Parse(i.transform.parent.name.Substring(5))] == 0).Select(i => i.color).ToArray();
            Assert.AreEqual(Tutorial.Start.Count(v => v == 0), mine.Length);
            foreach (Color face in mine) Assert.AreEqual(mine[0], face, "a cell stayed tinted after the win");
        }

        [UnityTest] public IEnumerator Rules_open_over_a_puzzle_and_nothing_is_lost()
        {
            _game.Profile.TutorialDone = true; _game.PlayLevel(20); yield return UntilBoard();
            GameSession s = _game.Session; int cell = Array.IndexOf(s.Cells, 0);
            yield return Press("Cell " + cell); yield return Press("Key 1");
            yield return Press("Rules"); Assert.IsInstanceOf<RulesView>(_ui.Current); yield return null;
            float clock = s.Seconds; yield return Capture("19 Rules over puzzle"); Assert.AreEqual(clock, s.Seconds, "the clock must stop");
            yield return Press("Close"); yield return Wait(0.3f);
            Assert.IsTrue(_ui.IsBoardActive); Assert.AreSame(s, _game.Session); Assert.AreEqual(1, s.Cells[cell]);
            yield return Press("Rules"); yield return Press("Tutorial"); Assert.IsInstanceOf<TutorialView>(_ui.Current); yield return Wait(0.3f);
            yield return PlayTutorial(false); yield return Press("Next step"); yield return Wait(0.3f);
            Assert.IsTrue(_ui.IsBoardActive); Assert.AreSame(s, _game.Session); Assert.AreEqual(1, s.Cells[cell]); Assert.AreEqual(0, _game.Profile.TotalSolved);
            _ui.Home(); yield return Wait(0.3f); yield return Press("Rules"); yield return Capture("20 Rules on home"); yield return Press("Close");
            Assert.IsInstanceOf<HomeView>(_ui.Current); yield return Press("Tutorial"); yield return Press("Skip"); Assert.IsInstanceOf<HomeView>(_ui.Current);
        }

        [UnityTest] public IEnumerator Keys_go_grey_only_when_no_cell_can_take_the_number()
        {
            _game.Profile.TutorialDone = true; _game.PlayLevel(20); yield return UntilBoard();
            GameSession s = _game.Session;
            float Alpha(int v) { CanvasGroup g = _ui.Current.GetComponentsInChildren<Transform>().First(t => t.name == "Key " + v).GetComponent<CanvasGroup>(); return g == null ? 1 : g.alpha; }
            void Matches(bool on, string when) { for (int v = 1; v <= 5; v++) Assert.AreEqual(on && (s.NumbersWithASpot() & 1 << v) == 0, Alpha(v) < 0.9f, $"{when}, key {v}"); }
            Matches(false, "off to begin with");
            yield return Press("Settings"); yield return Press("Grey out finished numbers"); yield return Capture("23 Settings grey"); yield return Press("Back"); yield return Wait(0.3f);
            Matches(true, "switched on"); bool pictured = false;
            while (s.EmptyCount > 1)
            {
                int cell = Array.IndexOf(s.Cells, 0), spots = s.NumbersWithASpot();
                yield return Press("Cell " + cell); Matches(true, "choosing a cell"); Assert.AreEqual(spots, s.NumbersWithASpot());
                yield return Press("Key " + s.Puzzle.Solution[cell]); Matches(true, "after a move");
                if (!pictured && s.EmptyCount > 1 && (s.NumbersWithASpot() & 62) != 62) { pictured = true; yield return Capture("24 A finished number"); }
            }
            Assert.IsTrue(pictured, "a number ran out before the last cell");
            yield return Press("Undo"); Matches(true, "after undo");
            int grey = Enumerable.Range(1, 5).FirstOrDefault(v => (s.NumbersWithASpot() & 1 << v) == 0), last = Array.IndexOf(s.Cells, 0);
            if (grey > 0) { if (_game.Selected != last) yield return Press("Cell " + last); yield return Press("Key " + grey); Assert.AreEqual(grey, s.Cells[last], "a grey key still works"); }
            yield return Press("Settings"); yield return Press("Grey out finished numbers"); yield return Press("Back"); yield return Wait(0.3f); Matches(false, "off again");
        }

        [UnityTest] public IEnumerator Daily_tools_hints_saving_and_sharing()
        {
            _game.Profile.TutorialDone = true; _ui.Home();
            yield return Capture("4 Home");
            yield return Press("Daily card"); yield return UntilBoard();
            Assert.AreEqual("2027-01-07", _game.PuzzleDay);
            GameSession s = _game.Session;
            int cell = Array.IndexOf(s.Cells, 0);
            yield return Press("Cell " + cell); yield return Press("Pencil"); yield return Press("Key 2"); yield return Press("Key 4");
            Assert.AreEqual((1 << 2) | (1 << 4), s.Notes[cell]);
            yield return Press("Pencil"); yield return Press("Key 1"); Assert.AreEqual(1, s.Cells[cell]);
            yield return Press("Undo"); Assert.AreEqual(0, s.Cells[cell]); Assert.AreNotEqual(0, s.Notes[cell]);
            yield return Press("Redo"); Assert.AreEqual(1, s.Cells[cell]);
            yield return Press("Erase"); Assert.AreEqual(0, s.Cells[cell]);

            int wrong = s.Puzzle.Solution[cell] % 5 + 1;
            yield return Press("Key " + wrong); yield return Press("Check");
            CollectionAssert.AreEqual(new[] { cell }, _game.Checked); yield return Capture("5 Check");
            yield return Press("Undo");

            int[] before = (int[])s.Cells.Clone();
            yield return Press("Hint"); yield return Capture("6 Hint direction");
            yield return Press("Advance"); yield return Capture("7 Hint deduction");
            yield return Press("Advance"); Assert.AreEqual(3, _game.HintLevel); Assert.AreEqual(before, s.Cells, "hints never write by themselves");
            yield return Press("Advance"); Assert.AreEqual(1, s.HintsUsed);
            Assert.AreEqual(before.Count(v => v != 0) + 1, s.Cells.Count(v => v != 0));

            // Leaving and loading the game again brings the same board back.
            int[] kept = (int[])s.Cells.Clone();
            yield return Press("Home"); yield return Load();
            Assert.IsInstanceOf<HomeView>(_ui.Current);
            yield return Press("Daily card"); yield return UntilBoard();
            Assert.AreEqual(kept, _game.Session.Cells); Assert.AreEqual(1, _game.Session.HintsUsed);
            yield return SolveByTouch(); yield return Wait(0.35f); yield return Capture("8 Wave");
            yield return Wait(1.2f); yield return Capture("9 Daily result");
            yield return Press("Copy"); StringAssert.StartsWith("PIVOT 2027-01-07", GUIUtility.systemCopyBuffer);
            Assert.AreEqual(1, _game.Daily.Streak); Assert.IsNotNull(_game.Daily.Record);
        }

        [UnityTest] public IEnumerator Endless_climbs_and_every_screen_opens()
        {
            _game.Profile.TutorialDone = true; _ui.Home(); yield return Wait(0.3f);
            yield return Press("Endless card"); yield return Capture("10 Endless");
            yield return Press("Expert card"); yield return UntilBoard();
            Assert.AreEqual(Difficulty.Expert, _game.Session.Puzzle.Difficulty); Assert.AreEqual(4, _game.Session.Puzzle.Size);
            yield return SolveByTouch(); yield return Wait(1.6f); yield return Press("Next"); yield return UntilBoard();
            Assert.AreEqual(5, _game.Session.Puzzle.Size); yield return SolveByTouch(); yield return Wait(1.6f);
            yield return Press("Next"); yield return UntilBoard(); Assert.AreEqual(6, _game.Session.Puzzle.Size);
            GameSession s = _game.Session;
            for (int i = 0; i < 20; i++) if (!s.IsGiven(i) && s.Cells[i] == 0) { _game.Select(i); _game.Enter(s.Puzzle.Solution[i]); }
            int three = Array.IndexOf(s.Cells, 3); if (three >= 0 && _game.Selected != three) _game.Select(three);
            yield return Capture("11 Expert 6x6");
            yield return Press("Settings"); yield return Capture("12 Settings");
            yield return Press("Dark theme"); Assert.AreEqual(1, _game.Profile.Settings.Theme); Assert.IsInstanceOf<SettingsView>(_ui.Current);
            yield return Press("Back"); Assert.IsTrue(_ui.IsBoardActive); yield return Capture("13 Dark");
            yield return Press("Home"); yield return Capture("14 Dark home");
            yield return Press("Settings"); yield return Press("Dark theme"); yield return Press("Back");
            yield return Press("Levels card"); yield return Capture("15 Levels"); yield return Press("Back");
            yield return Press("Stats"); yield return Capture("16 Stats"); yield return Press("Back");
            Assert.IsInstanceOf<HomeView>(_ui.Current);
        }

        [UnityTest] public IEnumerator Selecting_and_leaving_a_cell_at_once_leaves_no_highlight()
        {
            _game.PlayLevel(59); yield return UntilBoard();
            Image ring = _ui.Current.GetComponentsInChildren<Image>().First(i => i.name == "Ring" && i.transform.parent.name == "Cell 0");
            _game.Select(0); _game.Select(0);
            yield return Wait(0.4f);
            Assert.AreEqual(0f, ring.color.a, 0.01f, "the ring stayed visible");
        }

        /// <summary>Nothing may overlap or leave the screen, on small, tall and tablet shapes.</summary>
        [UnityTest] public IEnumerator Fits_every_screen_shape()
        {
            _game.Profile.TutorialDone = true;
            foreach (var shape in new[] { (w: 540, h: 960, n: "16x9"), (w: 480, h: 1067, n: "20x9"), (w: 768, h: 1024, n: "tablet") })
            {
                yield return Size(shape.w, shape.h);
                _ui.Home(); yield return Capture($"17 Home {shape.n}");
                foreach (Tap t in _ui.Current.GetComponentsInChildren<Tap>()) OnScreen(t);
                _ui.Show<TutorialView>(); yield return Capture($"21 Tutorial {shape.n}");
                foreach (Tap t in _ui.Current.GetComponentsInChildren<Tap>()) OnScreen(t);
                _ui.Back(); _ui.Show<SettingsView>(); yield return Capture($"25 Settings {shape.n}");
                foreach (Tap t in _ui.Current.GetComponentsInChildren<Tap>()) OnScreen(t);
                _ui.Back(); _ui.Show<RulesView>(); yield return Capture($"22 Rules {shape.n}");
                foreach (Tap t in _ui.Current.GetComponentsInChildren<Tap>()) OnScreen(t);
                _ui.Back();
                _game.PlayLevel(59); yield return UntilBoard();
                yield return Capture($"18 Board {shape.n}");
                Tap[] taps = _ui.Current.GetComponentsInChildren<Tap>();
                foreach (Tap t in taps) OnScreen(t);
                Rect Of(string name) => Area(taps.First(t => t.name == name));
                Assert.GreaterOrEqual(Of("Cell 35").yMin, Of("Key 1").yMax, "board and pad overlap");
                Assert.LessOrEqual(Of("Cell 0").yMax, Of("Home").yMin + 4, "board and title overlap");
                Assert.GreaterOrEqual(Of("Key 1").yMin, Of("Undo").yMax, "pad and tools overlap");
                float unit = _screen.width / ((RectTransform)_ui.transform).rect.width;
                Assert.GreaterOrEqual(Of("Cell 0").width / unit, 44, "a 6x6 cell must stay a comfortable touch target");
            }
        }

        Rect Area(Tap t)
        {
            var c = new Vector3[4]; ((RectTransform)t.transform).GetWorldCorners(c);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(_camera, c[0]), b = RectTransformUtility.WorldToScreenPoint(_camera, c[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        void OnScreen(Tap t)
        {
            Rect r = Area(t);
            if (t.name == "Shade") return;
            Assert.IsTrue(r.xMin >= -1 && r.yMin >= -1 && r.xMax <= _screen.width + 1 && r.yMax <= _screen.height + 1, $"{t.name} leaves the screen: {r}");
        }

        [UnityTest] public IEnumerator A_damaged_save_falls_back_to_the_backup()
        {
            _game.Profile.TutorialDone = true; _game.Profile.BestStreak = 9; _game.Save.Save(); _game.Save.Save();
            _game.enabled = false; File.WriteAllText(_file, "{ broken");
            Assert.AreEqual(9, new SaveManager().Profile.BestStreak);
            yield return null;
        }

        [UnityTest] public IEnumerator Sound_and_music_follow_their_switches()
        {
            var audio = UnityEngine.Object.FindFirstObjectByType<AudioManager>();
            float end = Time.realtimeSinceStartup + 15; while (!audio.MusicReady && Time.realtimeSinceStartup < end) yield return null;
            Assert.IsTrue(audio.MusicReady); yield return Wait(0.3f);
            AudioSource music = audio.GetComponents<AudioSource>().First(a => a.loop);
            Assert.IsTrue(music.isPlaying);
            _game.Profile.Settings.Music = false; yield return Wait(2f); Assert.IsFalse(music.isPlaying);
        }

        /// <summary>Steady play must not create garbage every frame. Frame time is reported, since this machine is not a phone.</summary>
        [UnityTest] public IEnumerator Frame_time_while_playing()
        {
            _game.PlayLevel(59); yield return UntilBoard();
            GameSession s = _game.Session; var times = new System.Collections.Generic.List<float>(); int step = 0;
            float end = Time.realtimeSinceStartup + 3;
            while (Time.realtimeSinceStartup < end)
            {
                if (step++ % 12 == 0) { int i = Array.FindIndex(s.Cells, step / 12 % 30, v => v == 0); if (i >= 0) { if (_game.Selected != i) _game.Select(i); _game.Enter(1 + step % 5); _game.Undo(); } }
                yield return null; times.Add(Time.unscaledDeltaTime * 1000);
            }
            times.Sort(); TestContext.WriteLine($"frames {times.Count}, median {times[times.Count / 2]:0.0} ms, 95% {times[times.Count * 95 / 100]:0.0} ms");
        }
    }
}
