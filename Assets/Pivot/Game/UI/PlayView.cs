using Pivot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pivot.Game.UI
{
    /// <summary>The board, one line of guidance, the number pad and the tools.</summary>
    public sealed class PlayView : View
    {
        Text _title, _subtitle, _info, _count;
        RectTransform _boardArea, _hintButtons, _infoArea, _pad;
        Tap _undo, _redo, _erase, _pencil, _check, _hint, _advance;
        Text _advanceText;
        Image _pencilBack;
        Image[] _padFaces;
        GridManager _grid;
        Puzzle _shown;
        float _width;

        protected override void Build()
        {
            _width = Mathf.Min(440, Ui.Width - 36);
            RectTransform c = Column(Root);
            Kit.At(Kit.IconButton(c, "Home", "back", Ui.Back), 0, 0, -12, 8, 48, 48);
            Kit.At(Kit.IconButton(c, "Settings", "settings", () => Ui.Show<SettingsView>()), 1, 0, 12, 8, 48, 48);
            Kit.At(Kit.IconButton(c, "Rules", "help", () => Ui.Show<RulesView>()), 1, 0, -36, 8, 48, 48);
            _title = Kit.Top(Kit.Label(c, "", 19, Kit.C.Ink, TextAnchor.MiddleCenter, true), 8, 26, 86, 86);
            _subtitle = Kit.Top(Kit.Label(c, "", 15, Kit.C.Soft, TextAnchor.MiddleCenter), 33, 22, 86, 86);

            const float below = 290;
            _boardArea = Kit.Rect(c, "Board area");
            _boardArea.offsetMin = new Vector2(0, below); _boardArea.offsetMax = new Vector2(0, -64);

            RectTransform info = _infoArea = Kit.Bottom(Kit.Rect(c, "Info"), 164, 122);
            _info = Kit.Label(info, "", 17, Kit.C.Ink);
            _count = Kit.Label(info, "", 27, Kit.C.Ink, TextAnchor.MiddleRight, true);
            _hintButtons = Kit.Bottom(Kit.Rect(info, "Hint buttons"), 0, 44);
            _advance = Kit.At(Kit.Button(_hintButtons, "Advance", "", Kit.C.Ink, Kit.C.Background, Game.AdvanceHint, 16), 0, 0, 0, 0, 170, 44);
            _advanceText = _advance.GetComponentInChildren<Text>();
            Kit.At(Kit.Button(_hintButtons, "Close hint", "Close", Kit.Clear(Kit.C.Cell), Kit.C.Soft, Game.CloseHint, 16), 0, 0, 178, 0, 84, 44);

            _pad = Kit.Bottom(Kit.Rect(c, "Pad"), 84, 72);
            _padFaces = NumberPad.Create(Kit, _pad, Game.Rules, Game.Enter);

            RectTransform tools = Kit.Bottom(Kit.Rect(c, "Tools"), 10, 64);
            _undo = Tool(tools, 0, "undo", "Undo", Game.Undo);
            _redo = Tool(tools, 1, "redo", "Redo", Game.Redo);
            _erase = Tool(tools, 2, "erase", "Erase", Game.Erase);
            _pencil = Tool(tools, 3, "pencil", "Pencil", Game.TogglePencil);
            _pencilBack = _pencil.transform.GetChild(0).GetComponent<Image>();
            _check = Tool(tools, 4, "check", "Check", Game.Check);
            _hint = Tool(tools, 5, "hint", "Hint", Game.AskHint);
        }

        Tap Tool(Transform parent, int i, string icon, string text, System.Action tap)
        {
            RectTransform b = Kit.Column(Kit.Rect(parent, text), i, 6, 2, 0, 64);
            Kit.Box(b, "Back", Kit.Clear(Kit.C.Near), 16);
            Kit.At(Kit.Icon(b, icon, 25, Kit.C.Ink), 0.5f, 0, 0, 9, 25, 25);
            Kit.Bottom(Kit.Label(b, text, 13, Kit.C.Ink, TextAnchor.MiddleCenter), 7, 18);
            return Kit.Touch(b, tap);
        }

        public override void Refresh()
        {
            GameSession s = Game.Session;
            if (s == null) return;
            bool fresh = _shown != s.Puzzle;
            if (fresh)
            {
                if (_grid != null) Destroy(_grid.gameObject);
                float room = Ui.Height - 64 - 290 - 14;
                _grid = GridManager.Create(Kit, _boardArea, s.Puzzle.Size, Mathf.Min(_width, room), Game.Rules.MaxValue, Tapped);
                _shown = s.Puzzle;
            }
            string kind = Game.Mode == GameMode.Daily ? "Daily" : Game.Mode == GameMode.Endless ? "Endless " + (Game.Level + 1) : $"Level {Game.Level / 10 + 1}.{Game.Level % 10 + 1}";
            _title.text = kind;
            ShowClock();

            int[] near = Game.Selected >= 0 ? s.Grid.Neighbours(Game.Selected) : System.Array.Empty<int>();
            _grid.Show(i => Look(s, i, near), s.Cells, !fresh);
            ShowInfo(s);

            bool playing = !s.IsComplete;
            _undo.Enabled = s.CanUndo; _redo.Enabled = s.CanRedo;
            int sel = Game.Selected;
            _erase.Enabled = playing && sel >= 0 && !s.IsGiven(sel) && (s.Cells[sel] != 0 || s.Notes[sel] != 0);
            _pencil.Enabled = _check.Enabled = _hint.Enabled = playing;
            _pencilBack.color = Game.Pencil ? Kit.C.Near : Kit.Clear(Kit.C.Near);
            // This is about the whole board, never about the chosen cell, so it does not give an answer away.
            int spots = playing && Game.Profile.Settings.GreyFinished ? s.NumbersWithASpot() : ~0;
            for (int v = 1; v <= _padFaces.Length; v++)
            {
                _padFaces[v - 1].color = Game.Pencil ? Kit.C.Near : Kit.C.Cell;
                NumberPad.Fade(_padFaces[v - 1], (spots & 1 << v) == 0);
            }
        }

        void Tapped(int cell)
        {
            if (Game.Session.IsComplete) Ui.ShowResult(null); else Game.Select(cell);
        }

        CellLook Look(GameSession s, int i, int[] near)
        {
            CellStatus status = s.Status(i);
            bool isNear = System.Array.IndexOf(near, i) >= 0, live = Game.Profile.Settings.ShowMistakes;
            Hint h = Game.Hint;
            bool hinted = h != null && (Game.HintLevel > 1 ? System.Array.IndexOf(h.Relevant, i) >= 0 : i == h.Cell || System.Array.IndexOf(h.Sources, i) >= 0);
            // While a hint explains itself, faint marks show what the cells involved could still be.
            bool faint = h != null && Game.HintLevel > 1 && hinted && s.Notes[i] == 0;
            return new CellLook
            {
                Value = s.Cells[i], Notes = faint ? h.Possible[i] : s.Notes[i], FaintNotes = faint, Need = status.Need, Links = status.Links,
                Given = s.IsGiven(i), Selected = i == Game.Selected, Near = isNear, Hinted = hinted,
                Wrong = Game.Checked.Contains(i) || live && s.Cells[i] != 0 && s.Cells[i] != s.Puzzle.Solution[i],
                // A broken count shows where the player is looking, everywhere only when they asked for that.
                Contradiction = status.IsContradiction && (live || isNear || i == Game.Selected)
            };
        }

        void ShowInfo(GameSession s)
        {
            Hint h = Game.Hint;
            _hintButtons.gameObject.SetActive(h != null);
            // Reasons need room and the pad is not needed while reading, so a hint takes its place.
            _pad.gameObject.SetActive(h == null);
            _infoArea.offsetMin = new Vector2(0, h == null ? 164 : 86);
            _count.text = "";
            RectTransform r = _info.rectTransform;
            r.offsetMin = new Vector2(0, h != null ? 48 : 0); r.offsetMax = Vector2.zero;
            _info.resizeTextForBestFit = h != null; _info.resizeTextMinSize = 12; _info.resizeTextMaxSize = 17;
            _info.verticalOverflow = h != null ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
            if (h != null)
            {
                _info.text = Game.HintLevel == 1 ? h.Direction : Game.HintLevel == 2 ? h.Deduction : h.Placement;
                _advanceText.text = Game.HintLevel == 1 ? "Explain" : Game.HintLevel == 2 ? "Show the number" : "Place it";
                return;
            }
            if (Game.Message != null) { _info.text = Game.Message; return; }
            if (s.IsComplete) { _info.text = "Solved. Tap the board for your result."; return; }
            int sel = Game.Selected;
            if (sel < 0) { _info.text = "Tap a cell. Link neighbours that are one apart until every dot is filled."; return; }
            if (s.Cells[sel] == 0)
            {
                int n = s.Grid.Neighbours(sel).Length;
                _info.text = n == 2 ? "This corner has 2 neighbours, so it can never be a 3." : $"This cell has {n} neighbours.";
                return;
            }
            int v = s.Cells[sel]; CellStatus st = s.Status(sel);
            string links = st.Need == 1 ? "1 link" : st.Need + " links";
            string partners = v == 1 ? "2" : v == Game.Rules.MaxValue ? (v - 1).ToString() : $"{v - 1} or {v + 1}";
            _info.text = st.State == CellState.TooMany ? $"Too many links. A {v} needs exactly {st.Need}."
                : st.State == CellState.TooFew ? $"There is no room left for {links}."
                : st.Need == 1 ? $"{v} needs exactly 1 neighbour that is {partners}." : $"{v} needs exactly {st.Need} neighbours that are {partners}.";
            _count.text = $"{st.Links} / {st.Need}";
            _count.color = st.State == CellState.Satisfied ? Kit.C.Link : st.IsContradiction ? Kit.C.Bad : Kit.C.Ink;
            r.offsetMax = new Vector2(-76, 0);
        }

        void ShowClock()
        {
            GameSession s = Game.Session;
            string what = $"{Game.Config.Difficulties[s.Puzzle.Difficulty].Name} {s.Puzzle.Size}×{s.Puzzle.Size}";
            string text = Game.Profile.Settings.ShowTimer ? $"{what}   {DailyPuzzle.Clock((int)s.Seconds)}" : what;
            if (_subtitle.text != text) _subtitle.text = text;
        }

        void Update() { if (Game.Session != null && _shown != null) ShowClock(); }

        public void Celebrate() => _grid.Celebrate();
    }
}
