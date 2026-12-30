using UnityEngine;

namespace Pivot.Game
{
    [CreateAssetMenu(menuName = "Pivot/Game Settings")]
    public sealed class GameConfig : ScriptableObject
    {
        public PuzzleRuleConfig Rules;
        public DifficultyConfig Difficulties;
        public ThemeConfig LightTheme, DarkTheme;
        public Font Regular, SemiBold;

        [Header("Motion, in seconds")]
        public float Select = 0.12f;
        public float Place = 0.18f, Link = 0.22f, Screen = 0.18f, Wave = 0.5f, WaveStep = 0.045f, WinDelay = 1.1f;

        [Header("Sound"), Range(0, 1)] public float EffectVolume = 0.55f;
        [Range(0, 1)] public float MusicVolume = 0.22f;
    }
}
