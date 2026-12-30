using System;
using Pivot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pivot.Game.UI
{
    /// <summary>The first board, solved together. It is separate from real puzzles, so it never touches saved games or statistics.</summary>
    public sealed class TutorialView : View
    {
        Tutorial _lesson;
        GridManager _grid;
        RectTransform _pad;
        Text _text, _step, _nextText;
        Tap _next, _skip;
        public Tutorial Lesson => _lesson;

        protected override void Build()
        {
            RectTransform c = Column(Root);
            Kit.Top(Kit.Label(c, "Tutorial", 19, Kit.C.Ink, TextAnchor.MiddleCenter, true), 8, 26, 70, 70);
            _step = Kit.Top(Kit.Label(c, "", 15, Kit.C.Soft, TextAnchor.MiddleCenter), 33, 22, 70, 70);
            _skip = Kit.At(Kit.Button(c, "Skip", "Skip", Kit.Clear(Kit.C.Cell), Kit.C.Soft, Ui.FinishTutorial, 16), 1, 0, 12, 8, 64, 48);

            RectTransform area = Kit.Rect(c, "Board area");
            area.offsetMin = new Vector2(0, 290); area.offsetMax = new Vector2(0, -64);
            _grid = GridManager.Create(Kit, area, Tutorial.Size, Mathf.Min(Mathf.Min(440, Ui.Width - 36), Ui.Height - 64 - 290 - 14), Game.Rules.MaxValue, Tapped);

            RectTransform info = Kit.Bottom(Kit.Rect(c, "Info"), 162, 128);
            _text = Kit.Label(info, "", 18, Kit.C.Ink);
            _pad = Kit.Bottom(Kit.Rect(c, "Pad"), 84, 72);
            NumberPad.Create(Kit, _pad, Game.Rules, Enter);
            _next = Kit.Bottom(Kit.Button(c, "Next step", "", Kit.C.Link, Kit.C.OnAccent, Next), 14, 54);
            _nextText = _next.GetComponentInChildren<Text>();
        }

        /// <summary>Starts over each time it opens.</summary>
        public override void Refresh() { _lesson = new Tutorial(); Draw(false); }

        void Tapped(int cell) { _lesson.Select(cell); Draw(true); }

        void Enter(int value)
        {
            int at = _lesson.Index;
            bool right = _lesson.Enter(value);
            Ui.Sound.Feedback(right);
            Draw(true);
            if (at != _lesson.Index && _lesson.IsLast) { _grid.Celebrate(); Ui.Sound.Finish(); }
        }

        void Next()
        {
            if (_lesson.IsLast) { Ui.FinishTutorial(); return; }
            _lesson.Advance(); Draw(true);
        }

        void Draw(bool animate)
        {
            CellGrid grid = CellGrid.Of(Tutorial.Size);
            TutorialStep step = _lesson.Step;
            _grid.Show(i =>
            {
                CellStatus s = PuzzleValidator.Check(Game.Rules, grid, _lesson.Cells, i);
                return new CellLook
                {
                    Value = _lesson.Cells[i], Need = s.Need, Links = s.Links, Given = Tutorial.Start[i] != 0,
                    Selected = i == _lesson.Selected, Contradiction = s.IsContradiction, Hinted = Array.IndexOf(step.Look, i) >= 0,
                    // The cells left to the player stand out until they are right.
                    Near = step.Cell == TutorialStep.Alone && Tutorial.Start[i] == 0 && _lesson.Cells[i] != Tutorial.Solution[i]
                };
            }, _lesson.Cells, animate);
            _text.text = _lesson.Reply ?? step.Text;
            _step.text = $"{_lesson.Index + 1} of {Tutorial.Steps.Length}";
            _next.gameObject.SetActive(_lesson.CanAdvance || _lesson.IsLast);
            _nextText.text = !_lesson.IsLast ? "Next" : Game.Profile.TutorialDone ? "Done" : "Play the first level";
            _skip.gameObject.SetActive(!_lesson.IsLast);
        }
    }
}
