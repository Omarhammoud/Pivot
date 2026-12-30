using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Pivot.Game.UI
{
    /// <summary>A touch target that dips slightly while pressed.</summary>
    public sealed class Tap : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        public Action Clicked;
        public static Action Feedback;
        public bool Silent;
        CanvasGroup _group;
        bool _enabled = true;

        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled == value) return;
                _enabled = value;
                if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
                _group.alpha = value ? 1 : 0.35f;
            }
        }

        public void OnPointerDown(PointerEventData e) { if (_enabled) Scale(0.95f, 0.06f); }
        public void OnPointerUp(PointerEventData e) => Scale(1f, 0.12f);
        public void OnPointerExit(PointerEventData e) => Scale(1f, 0.12f);
        public void OnPointerClick(PointerEventData e)
        {
            if (!_enabled) return;
            if (!Silent) Feedback?.Invoke();
            Clicked?.Invoke();
        }

        void OnDisable() { Tween.Stop(this, 0); transform.localScale = Vector3.one; }

        void Scale(float to, float time)
        {
            if (!isActiveAndEnabled) return;
            float from = transform.localScale.x;
            if (Mathf.Approximately(from, to)) return;
            Tween.Run(this, 0, time, t => transform.localScale = Vector3.one * Mathf.Lerp(from, to, t));
        }
    }
}
