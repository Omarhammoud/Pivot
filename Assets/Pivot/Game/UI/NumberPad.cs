using System;
using Pivot.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Pivot.Game.UI
{
    /// <summary>The number keys, with dots that show how many links each number needs.</summary>
    public static class NumberPad
    {
        public static Image[] Create(Kit kit, Transform pad, RuleSet rules, Action<int> pressed)
        {
            var faces = new Image[rules.MaxValue];
            for (int v = 1; v <= rules.MaxValue; v++)
            {
                int value = v;
                RectTransform key = Kit.Column(kit.Card(pad, "Key " + v, kit.C.Cell, 18, out faces[v - 1]), v - 1, rules.MaxValue, 9, 0, 72);
                kit.Label(key, v.ToString(), 31, kit.C.Ink, TextAnchor.MiddleCenter, true).rectTransform.offsetMin = new Vector2(0, 13);
                Dots(kit, key, rules.Need(v), rules.Need(v), kit.C.Soft, false);
                if (pressed != null) Kit.Touch(key, () => pressed(value), 4).Silent = true;
            }
            return faces;
        }

        /// <summary>A grey key still works. It only says that no empty cell can take the number as the board is now.</summary>
        public static void Fade(Image face, bool faded)
        {
            GameObject key = face.transform.parent.gameObject;
            if (!key.TryGetComponent(out CanvasGroup group)) { if (!faded) return; group = key.AddComponent<CanvasGroup>(); }
            group.alpha = faded ? 0.4f : 1;
        }

        /// <summary>A row of link dots at the bottom of a card.</summary>
        public static void Dots(Kit kit, RectTransform parent, int count, int slots, Color color, bool full)
        {
            for (int d = 0; d < count; d++)
            {
                var dot = Kit.Picture(parent, "Dot");
                dot.sprite = full ? Shapes.Dot : Shapes.Hole; dot.color = color; dot.raycastTarget = false;
                Kit.At(dot, 0.5f, 1, (d - (slots - 1) / 2f) * 10.5f, -11 + 3.5f * (Shapes.DotScale - 1), 7 * Shapes.DotScale, 7 * Shapes.DotScale);
            }
        }
    }
}
