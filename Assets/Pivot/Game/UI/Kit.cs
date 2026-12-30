using System;
using UnityEngine;
using UnityEngine.UI;

namespace Pivot.Game.UI
{
    /// <summary>Builds interface parts from code. Positions are measured from the top of the parent, y down.</summary>
    public sealed class Kit
    {
        public readonly ThemeColors C;
        public readonly GameConfig Config;
        public Kit(GameConfig config, bool dark) { Config = config; C = (dark ? config.DarkTheme : config.LightTheme).Colors; }

        public static RectTransform Rect(Transform parent, string name)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.gameObject.layer = parent.gameObject.layer;
            return Fill(r);
        }

        public static Image Picture(Transform parent, string name) => (Image)Rect(parent, name).gameObject.AddComponent(typeof(Image));

        public static RectTransform Fill(RectTransform r, float margin = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.one * margin; r.offsetMax = Vector2.one * -margin;
            return r;
        }

        /// <summary>Full width, at a distance from the top.</summary>
        public static T Top<T>(T c, float y, float height, float left = 0, float right = 0) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = new Vector2(0, 1); r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 1);
            r.offsetMin = new Vector2(left, -y - height); r.offsetMax = new Vector2(-right, -y);
            return c;
        }

        public static T Bottom<T>(T c, float y, float height) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1, 0); r.pivot = new Vector2(0.5f, 0);
            r.offsetMin = new Vector2(0, y); r.offsetMax = new Vector2(0, y + height);
            return c;
        }

        /// <summary>One of several equal columns with gaps, at a distance from the top.</summary>
        public static T Column<T>(T c, int index, int count, float gap, float y, float height) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = new Vector2(index / (float)count, 1); r.anchorMax = new Vector2((index + 1) / (float)count, 1); r.pivot = new Vector2(0.5f, 1);
            float left = gap * index / count, right = gap * (count - 1 - index) / count;
            r.offsetMin = new Vector2(left, -y - height); r.offsetMax = new Vector2(-right, -y);
            return c;
        }

        /// <summary>A fixed size around a point of the parent: 0,0 is the top left and 1,1 the bottom right.</summary>
        public static T At<T>(T c, float ax, float ay, float x, float y, float w, float h) where T : Component
        {
            var r = (RectTransform)c.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, 1 - ay);
            r.sizeDelta = new Vector2(w, h); r.anchoredPosition = new Vector2(x, -y);
            return c;
        }

        public Image Box(Transform parent, string name, Color color, float radius)
        {
            var i = Rect(parent, name).gameObject.AddComponent<Image>();
            i.sprite = Shapes.Solid; i.type = Image.Type.Sliced; i.color = color; i.raycastTarget = false;
            i.pixelsPerUnitMultiplier = 63f / radius;
            return i;
        }

        /// <summary>A raised rounded panel with a soft shadow. Returns the holder; put content inside it.</summary>
        public RectTransform Card(Transform parent, string name, Color color, float radius, out Image face)
        {
            RectTransform holder = Rect(parent, name);
            var s = Rect(holder, "Shadow").gameObject.AddComponent<Image>();
            s.sprite = Shapes.Shadow; s.type = Image.Type.Sliced; s.color = C.Shadow; s.raycastTarget = false; s.pixelsPerUnitMultiplier = 63f / (radius + 8);
            s.rectTransform.offsetMin = new Vector2(-4, -7); s.rectTransform.offsetMax = new Vector2(4, 2);
            face = Box(holder, "Face", color, radius);
            return holder;
        }

        public Image Icon(Transform parent, string icon, float size, Color color)
        {
            var i = Rect(parent, "Icon").gameObject.AddComponent<Image>();
            i.sprite = Shapes.Icon(icon); i.color = color; i.raycastTarget = false;
            return At(i, 0.5f, 0.5f, 0, 0, size, size);
        }

        public Text Label(Transform parent, string text, float size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            var t = Rect(parent, "Text").gameObject.AddComponent<Text>();
            t.font = bold ? Config.SemiBold : Config.Regular; t.fontSize = Mathf.RoundToInt(size); t.color = color; t.alignment = anchor;
            t.text = text; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 0.98f;
            return t;
        }

        /// <summary>Makes any part tappable, with an invisible area so the target can be larger than what is drawn.</summary>
        public static Tap Touch(RectTransform holder, Action clicked, float extra = 0)
        {
            var area = Rect(holder, "Touch area").gameObject.AddComponent<Image>();
            area.color = Color.clear; area.rectTransform.offsetMin = Vector2.one * -extra; area.rectTransform.offsetMax = Vector2.one * extra;
            var tap = holder.gameObject.AddComponent<Tap>();
            tap.Clicked = clicked;
            return tap;
        }

        public Tap Button(Transform parent, string name, string text, Color back, Color ink, Action clicked, float size = 18)
        {
            RectTransform holder = Rect(parent, name);
            Box(holder, "Face", back, 15);
            Label(holder, text, size, ink, TextAnchor.MiddleCenter, true);
            return Touch(holder, clicked);
        }

        public Tap IconButton(Transform parent, string name, string icon, Action clicked, float size = 24)
        {
            RectTransform holder = Rect(parent, name);
            Icon(holder, icon, size, C.Ink);
            return Touch(holder, clicked);
        }

        public static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0);
    }
}
