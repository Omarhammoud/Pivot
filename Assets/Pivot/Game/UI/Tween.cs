using System;
using System.Collections.Generic;
using UnityEngine;

namespace Pivot.Game.UI
{
    /// <summary>Short animations. Starting one with the same owner and channel replaces the old one.</summary>
    public sealed class Tween : MonoBehaviour
    {
        struct Item { public UnityEngine.Object Owner; public int Channel; public float Start, Length; public Action<float> Step; public Action Done; }

        static Tween _instance;
        readonly List<Item> _items = new List<Item>();

        public static float EaseOut(float t) => 1 - (1 - t) * (1 - t) * (1 - t);
        /// <summary>Goes slightly past the end and settles.</summary>
        public static float Spring(float t) { t -= 1; return 1 + t * t * (2.4f * t + 1.4f); }

        /// <summary>Calls step with 0 to 1 over the length.</summary>
        public static void Run(UnityEngine.Object owner, int channel, float length, Action<float> step, float delay = 0, Action done = null)
        {
            if (_instance == null) _instance = new GameObject("Tween") { hideFlags = HideFlags.DontSave }.AddComponent<Tween>();
            Stop(owner, channel);
            step(0);
            _instance._items.Add(new Item { Owner = owner, Channel = channel, Start = Time.unscaledTime + delay, Length = Mathf.Max(0.0001f, length), Step = step, Done = done });
        }

        public static void Stop(UnityEngine.Object owner, int channel)
        {
            if (_instance == null) return;
            for (int i = _instance._items.Count - 1; i >= 0; i--)
                if (_instance._items[i].Owner == owner && _instance._items[i].Channel == channel) _instance._items.RemoveAt(i);
        }

        void Update()
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < _items.Count; i++)
            {
                Item item = _items[i];
                if (item.Owner == null) { _items.RemoveAt(i--); continue; }
                if (now < item.Start) continue;
                float t = Mathf.Clamp01((now - item.Start) / item.Length);
                if (t >= 1) _items.RemoveAt(i--);
                item.Step(t);
                if (t >= 1) item.Done?.Invoke();
            }
        }
    }
}
