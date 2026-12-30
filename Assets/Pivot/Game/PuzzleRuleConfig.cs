using Pivot.Core;
using UnityEngine;

namespace Pivot.Game
{
    /// <summary>Links needed by the values 1, 2, 3 and so on. Changing this changes every puzzle, including dailies.</summary>
    [CreateAssetMenu(menuName = "Pivot/Rules")]
    public sealed class PuzzleRuleConfig : ScriptableObject
    {
        public int[] LinksNeeded = { 1, 2, 3, 2, 1 };
        public RuleSet Build() => new RuleSet(LinksNeeded);
    }
}
