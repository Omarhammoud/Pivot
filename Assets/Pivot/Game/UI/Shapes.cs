using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pivot.Game.UI
{
    /// <summary>Every shape on screen, drawn once into small textures at start. No image files, sharp at any size.</summary>
    public static class Shapes
    {
        const int Size = 128;
        static Sprite _solid, _ring, _shadow, _dot, _hole;
        static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();

        /// <summary>A disc that stretches into any rounded rectangle.</summary>
        public static Sprite Solid => _solid ? _solid : _solid = Make("Solid", d => Mathf.Clamp01(Size / 2f - 1 - d + 0.5f), true);
        public static Sprite Ring => _ring ? _ring : _ring = Make("Ring", d => Mathf.Clamp01(Size / 2f - 1 - d + 0.5f) * Mathf.Clamp01(d - (Size / 2f - 11)), true);
        public static Sprite Shadow => _shadow ? _shadow : _shadow = Make("Shadow", d => { float t = Mathf.Clamp01(1 - (d - 24) / 39f); return t * t * (3 - 2 * t); }, true);

        /// <summary>Link dots, full and empty. The clear margin keeps tiny ones round, the thick line keeps empty ones visible.</summary>
        public static Sprite Dot => _dot ? _dot : _dot = Make("Dot", d => Mathf.Clamp01(52.5f - d), false);
        public static Sprite Hole => _hole ? _hole : _hole = Make("Hole", d => Mathf.Clamp01(52.5f - d) * Mathf.Clamp01(d - 30), false);
        /// <summary>How much larger than its dot the picture is.</summary>
        public const float DotScale = 64f / 52f;

        static Sprite Make(string name, Func<float, float> alpha, bool sliced) =>
            Bake(name, (x, y) => alpha(Mathf.Sqrt((x - 63.5f) * (x - 63.5f) + (y - 63.5f) * (y - 63.5f))), sliced ? Size / 2 - 1 : 0);

        static Sprite Bake(string name, Func<float, float, float> alpha, float border)
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(alpha(x, y) * 255));
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * border);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>Line icons on a 24 by 24 grid, y down. Strokes are separated by a bar.</summary>
        static readonly Dictionary<string, string> Strokes = new Dictionary<string, string>
        {
            ["back"] = "15,5 8,12 15,19",
            ["next"] = "9,5 16,12 9,19",
            ["undo"] = "9,7 4,12 9,17|4,12 14,12 17,12.8 19.2,15 20,18",
            ["redo"] = "15,7 20,12 15,17|20,12 10,12 7,12.8 4.800,15 4,18",
            ["erase"] = "9,20 20,20|5,14 14,5 20,11 11,20 8,20 4.500,16.500 4.300,15 5,14|9.500,9.500 15.500,15.500",
            ["pencil"] = "4,20 5,15 16,4 20,8 9,19 4,20|14,6 18,10",
            ["check"] = "4,13 9,18 20,7",
            ["hint"] = "9,18 15,18|10,21 14,21|9,15 8.500,13.500 7,12 6.100,10 6,8.500 6.800,5.800 9,3.700 12,3 15,3.700 17.200,5.800 18,8.500 17.900,10 17,12 15.500,13.500 15,15",
            ["settings"] = "4,7 13,7|19,7 20,7|4,17 5,17|11,17 20,17|16,4.500 18.200,5.400 19,7 18.200,8.600 16,9.500 13.800,8.600 13,7 13.800,5.400 16,4.500|8,14.500 10.200,15.400 11,17 10.200,18.600 8,19.500 5.800,18.600 5,17 5.800,15.400 8,14.500",
            ["stats"] = "5,20 5,13|12,20 12,5|19,20 19,9",
            ["help"] = "8,8.500 8.700,6 10.500,4.600 13,4.500 15.200,5.700 16,8 15.300,10.200 13,12 12,13.500 12,15|12,19.200 12,19.400",
            ["learn"] = "3,9 12,5 21,9 12,13 3,9|7,11 7,16 9.500,17.800 12,18.300 14.500,17.800 17,16 17,11|21,9 21,15",
            ["close"] = "6,6 18,18|18,6 6,18",
            ["lock"] = "6,11 18,11 18,20 6,20 6,11|8.500,11 8.500,7.500 9.500,5.200 12,4 14.500,5.200 15.500,7.500 15.500,11"
        };

        public static Sprite Icon(string name)
        {
            if (Icons.TryGetValue(name, out Sprite done) && done) return done;
            var lines = new List<Vector4>();
            foreach (string stroke in Strokes[name].Split('|'))
            {
                string[] points = stroke.Split(' ');
                for (int i = 1; i < points.Length; i++) { Vector2 a = Point(points[i - 1]), b = Point(points[i]); lines.Add(new Vector4(a.x, a.y, b.x, b.y)); }
            }
            const float half = 1f * Size / 24f;
            return Icons[name] = Bake("Icon " + name, (x, y) =>
            {
                float best = float.MaxValue; var p = new Vector2(x, y);
                foreach (Vector4 l in lines)
                {
                    Vector2 a = new Vector2(l.x, l.y), ab = new Vector2(l.z, l.w) - a;
                    best = Mathf.Min(best, (p - a - ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude)).sqrMagnitude);
                }
                return Mathf.Clamp01(half - Mathf.Sqrt(best) + 0.5f);
            }, 0);
        }

        static Vector2 Point(string s)
        {
            string[] p = s.Split(',');
            var c = System.Globalization.CultureInfo.InvariantCulture;
            return new Vector2(float.Parse(p[0], c), 24 - float.Parse(p[1], c)) * (Size / 24f);
        }
    }
}
