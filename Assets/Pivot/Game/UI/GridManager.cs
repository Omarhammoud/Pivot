using System;
using Pivot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pivot.Game.UI
{
    /// <summary>Lays out the cells and draws a bridge between every two linked neighbours.</summary>
    public sealed class GridManager : MonoBehaviour
    {
        struct Bridge { public int A, B; public Image Bar; public bool On; }

        Kit _kit;
        CellController[] _cells;
        Bridge[] _bridges;
        int _size;

        public static GridManager Create(Kit kit, Transform parent, int size, float width, int maxValue, Action<int> tapped)
        {
            RectTransform holder = Kit.At(Kit.Rect(parent, "Board"), 0.5f, 0.5f, 0, 0, width, width);
            var g = holder.gameObject.AddComponent<GridManager>();
            g._kit = kit; g._size = size;
            float gap = size >= 6 ? 7 : 9, cell = (width - gap * (size - 1)) / size;
            g._cells = new CellController[size * size];
            for (int i = 0; i < g._cells.Length; i++)
            {
                int index = i, x = i % size, y = i / size;
                g._cells[i] = Kit.At(CellController.Create(kit, holder, $"Cell {i}", cell, maxValue), 0, 0, x * (cell + gap), y * (cell + gap), cell, cell);
                // Scale around the middle.
                var r = (RectTransform)g._cells[i].transform; r.pivot = Vector2.one * 0.5f; r.anchoredPosition += new Vector2(cell, -cell) / 2;
                if (tapped != null) Kit.Touch(r, () => tapped(index), gap / 2).Silent = true;
            }
            var list = new System.Collections.Generic.List<Bridge>();
            for (int i = 0; i < g._cells.Length; i++)
                foreach (int n in CellGrid.Of(size).Neighbours(i))
                {
                    if (n < i) continue;
                    bool across = n == i + 1;
                    float thick = Mathf.Max(8, cell * 0.13f), length = gap + Mathf.Max(8, cell * 0.12f);
                    Image bar = kit.Box(holder, $"Bridge {i}-{n}", kit.C.Link, thick / 2);
                    Vector2 middle = (((RectTransform)g._cells[i].transform).anchoredPosition + ((RectTransform)g._cells[n].transform).anchoredPosition) / 2;
                    RectTransform r = bar.rectTransform;
                    r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = Vector2.one * 0.5f; r.anchoredPosition = middle;
                    r.sizeDelta = across ? new Vector2(length, thick) : new Vector2(thick, length);
                    bar.enabled = false;
                    list.Add(new Bridge { A = i, B = n, Bar = bar });
                }
            g._bridges = list.ToArray();
            return g;
        }

        public void Show(Func<int, CellLook> look, int[] values, bool animate)
        {
            for (int i = 0; i < _cells.Length; i++) _cells[i].Show(look(i));
            for (int i = 0; i < _bridges.Length; i++)
            {
                bool on = RuleSet.Links(values[_bridges[i].A], values[_bridges[i].B]);
                if (on == _bridges[i].On) continue;
                _bridges[i].On = on;
                Image bar = _bridges[i].Bar;
                if (!animate) { bar.enabled = on; bar.transform.localScale = Vector3.one; continue; }
                bar.enabled = true;
                if (on) Tween.Run(bar, 0, _kit.Config.Link, t => bar.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1, Tween.Spring(t)));
                else Tween.Run(bar, 0, _kit.Config.Link * 0.6f, t => bar.transform.localScale = Vector3.one * (1 - t), 0, () => bar.enabled = false);
            }
        }

        public void Celebrate()
        {
            for (int i = 0; i < _cells.Length; i++) _cells[i].Wave((i % _size + i / _size) * _kit.Config.WaveStep);
        }
    }
}
