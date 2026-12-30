using Pivot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pivot.Game.UI
{
    public struct CellLook
    {
        public int Value, Notes, Need, Links;
        public bool Given, Selected, Near, Hinted, Wrong, Contradiction, FaintNotes;
    }

    /// <summary>Draws one cell: its number, the dots for the links it needs, and pencil marks.</summary>
    public sealed class CellController : MonoBehaviour
    {
        Kit _kit;
        Image _face, _ring;
        Text _number;
        Text[] _notes;
        Image[] _pips;
        RectTransform _pipRow;
        CellLook _look;
        bool _drawn;
        float _pip;
        Color _rest; // the face without animations

        public static CellController Create(Kit kit, Transform parent, string name, float size, int maxValue)
        {
            RectTransform holder = kit.Card(parent, name, kit.C.Cell, size * 0.23f, out Image face);
            var c = holder.gameObject.AddComponent<CellController>();
            c._kit = kit; c._face = face;
            c._ring = Kit.Rect(holder, "Ring").gameObject.AddComponent<Image>();
            c._ring.sprite = Shapes.Ring; c._ring.type = Image.Type.Sliced; c._ring.raycastTarget = false; c._ring.color = Kit.Clear(kit.C.Ink);
            c._ring.pixelsPerUnitMultiplier = 63f / (size * 0.23f + 2);
            Kit.Fill(c._ring.rectTransform, -2);

            c._number = kit.Label(holder, "", size * 0.52f, kit.C.Ink, TextAnchor.MiddleCenter, true);
            c._number.rectTransform.offsetMin = new Vector2(0, size * 0.12f);
            c._number.horizontalOverflow = HorizontalWrapMode.Overflow;

            c._pip = Mathf.Max(5f, size * 0.085f);
            c._pipRow = Kit.At(Kit.Rect(holder, "Dots"), 0.5f, 1, 0, -size * 0.13f, size, c._pip);
            c._pips = new Image[4];
            for (int i = 0; i < 4; i++) { c._pips[i] = Kit.Rect(c._pipRow, "Dot").gameObject.AddComponent<Image>(); c._pips[i].raycastTarget = false; }

            c._notes = new Text[maxValue];
            for (int i = 0; i < maxValue; i++)
            {
                Text t = c._notes[i] = kit.Label(holder, (i + 1).ToString(), size * 0.23f, kit.C.Soft, TextAnchor.MiddleCenter);
                // One row of three, one row of two.
                float x = i < 3 ? 0.22f + 0.28f * i : 0.36f + 0.28f * (i - 3), y = i < 3 ? 0.68f : 0.32f;
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(x, y); t.rectTransform.sizeDelta = Vector2.one * size * 0.3f;
            }
            return c;
        }

        public void Show(CellLook look)
        {
            CellLook old = _look; _look = look;
            ThemeColors c = _kit.C;
            GameConfig config = _kit.Config;
            Color face = look.Hinted ? c.Hint : look.Near ? c.Near : look.Given ? c.Given : c.Cell;
            Color ring = look.Selected ? c.Ink : look.Wrong ? c.Bad : Kit.Clear(_ring.color);
            _rest = face;
            if (!_drawn) { _face.color = face; _ring.color = ring; }
            else
            {
                Color f = _face.color, r = _ring.color;
                if (f != face) Tween.Run(this, 1, config.Select, t => _face.color = Color.Lerp(f, face, t)); else Tween.Stop(this, 1);
                if (r != ring) Tween.Run(this, 2, config.Select, t => _ring.color = Color.Lerp(r, ring, t)); else Tween.Stop(this, 2);
            }

            _number.text = look.Value > 0 ? look.Value.ToString() : "";
            _number.color = look.Wrong ? c.Bad : look.Given ? c.Ink : c.Player;
            if (_drawn && look.Value != old.Value && look.Value > 0)
                Tween.Run(this, 3, config.Place, t => _number.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1, Tween.Spring(t)));

            int dots = look.Value > 0 ? Mathf.Max(look.Need, look.Links) : 0;
            float step = _pip * 1.6f;
            for (int i = 0; i < _pips.Length; i++)
            {
                Image p = _pips[i];
                p.enabled = i < dots;
                if (i >= dots) continue;
                bool full = i < look.Links;
                p.sprite = full ? Shapes.Dot : Shapes.Hole;
                p.color = look.Contradiction ? c.Bad : full ? c.Link : c.Soft;
                Kit.At(p, 0.5f, 0.5f, (i - (dots - 1) / 2f) * step, 0, _pip * Shapes.DotScale, _pip * Shapes.DotScale);
            }
            // The row of dots gives a small nod when the last link arrives.
            bool complete = look.Value > 0 && look.Links == look.Need;
            if (_drawn && complete && !(old.Value > 0 && old.Links == old.Need))
                Tween.Run(this, 4, 0.32f, t => _pipRow.localScale = Vector3.one * (1 + 0.55f * Mathf.Sin(Mathf.PI * t)));

            for (int i = 0; i < _notes.Length; i++)
            {
                _notes[i].enabled = look.Value == 0 && (look.Notes & (1 << (i + 1))) != 0;
                _notes[i].color = look.FaintNotes ? Color.Lerp(c.Soft, c.Hint, 0.25f) : c.Soft;
            }
            _drawn = true;
        }

        public void Wave(float delay)
        {
            ThemeColors c = _kit.C;
            Tween.Stop(this, 1); // a highlight may still be fading
            Tween.Run(this, 5, _kit.Config.Wave, t =>
            {
                float s = Mathf.Sin(Mathf.PI * t);
                transform.localScale = Vector3.one * (1 + 0.09f * s);
                _face.color = Color.Lerp(_rest, c.Near, s);
            }, delay);
        }
    }
}
