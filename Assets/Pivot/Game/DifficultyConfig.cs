using System;
using Pivot.Core;
using UnityEngine;

namespace Pivot.Game
{
    /// <summary>What players read about each difficulty. How hard each one is comes from the engine's DifficultyRater.</summary>
    [CreateAssetMenu(menuName = "Pivot/Difficulties")]
    public sealed class DifficultyConfig : ScriptableObject
    {
        [Serializable] public struct Entry { public string Name, Description; }

        public Entry[] Entries =
        {
            new Entry { Name = "Easy", Description = "One step at a time" },
            new Entry { Name = "Medium", Description = "Unknown cells give clues too" },
            new Entry { Name = "Hard", Description = "Suppose, then rule out" },
            new Entry { Name = "Expert", Description = "Follow ideas to the end" }
        };

        public Entry this[Difficulty d] => Entries[(int)d];
    }
}
