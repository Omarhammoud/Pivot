using UnityEngine;

namespace Pivot.Game
{
    [System.Serializable]
    public struct ThemeColors
    {
        public Color Background, Cell, Given, Near, Ink, Soft, Line, Link, Bad, Player, Hint, OnAccent, Shadow;
    }

    [CreateAssetMenu(menuName = "Pivot/Theme")]
    public sealed class ThemeConfig : ScriptableObject
    {
        public ThemeColors Colors = Light();

        public static ThemeColors Light() => new ThemeColors
        {
            Background = Hex(0xF3F0E9), Cell = Hex(0xFFFDF9), Given = Hex(0xE6E1D6), Near = Hex(0xDCEBE7), Ink = Hex(0x1F2A44), Soft = Hex(0x69708A),
            Line = Hex(0xD5CFC2), Link = Hex(0x2F7D76), Bad = Hex(0xB8472F), Player = Hex(0x2C5FA8), Hint = Hex(0xF6E3B4), OnAccent = Hex(0xFFFDF9),
            Shadow = new Color(0.12f, 0.16f, 0.27f, 0.13f)
        };

        public static ThemeColors Dark() => new ThemeColors
        {
            Background = Hex(0x161B28), Cell = Hex(0x232A3B), Given = Hex(0x303950), Near = Hex(0x24404A), Ink = Hex(0xECEAE4), Soft = Hex(0xA0A7BB),
            Line = Hex(0x3A4359), Link = Hex(0x64B8AE), Bad = Hex(0xEF8A72), Player = Hex(0x8FB8F2), Hint = Hex(0x5A4A22), OnAccent = Hex(0x161B28),
            Shadow = new Color(0f, 0f, 0f, 0.25f)
        };

        static Color Hex(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
    }
}
