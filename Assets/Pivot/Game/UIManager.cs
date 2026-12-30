using System;
using System.Collections.Generic;
using Pivot.Core;
using Pivot.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Pivot.Game
{
    /// <summary>Builds the screens and moves between them.</summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public sealed class UIManager : MonoBehaviour
    {
        /// <summary>Everything is designed to fit this size. Taller or wider screens get more room, never less.</summary>
        public static readonly Vector2 Design = new Vector2(390, 780);

        [SerializeField] GameManager _game;
        [SerializeField] AudioManager _audio;
        public GameManager Game => _game;
        public AudioManager Sound => _audio;
        /// <summary>The usable size in canvas units, inside notches and rounded corners.</summary>
        public float Width { get; private set; }
        public float Height { get; private set; }

        readonly Dictionary<Type, View> _views = new Dictionary<Type, View>();
        readonly List<View> _stack = new List<View>();
        RectTransform _root, _safe;
        Image _background;
        Rect _lastSafe; Vector2 _lastSize;
        float _resultAt = -1; SolveResult _result;

        public View Current => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;
        public bool IsBoardActive => Current is PlayView;

        void Start()
        {
            _root = (RectTransform)transform;
            if (EventSystem.current == null)
            {
                var events = new GameObject("Event System", typeof(EventSystem));
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
                EventSystem.current.pixelDragThreshold = 12;
            }
            Tap.Feedback = _audio.Tap;
            _game.PuzzleStarted += () => { _resultAt = -1; Open(Get<PlayView>(), true); };
            _game.Changed += () => { if (_views.TryGetValue(typeof(PlayView), out View v) && v.gameObject.activeSelf) v.Refresh(); };
            _game.Solved += r => { ((PlayView)Get<PlayView>()).Celebrate(); _result = r; _resultAt = Time.unscaledTime + _game.Config.WinDelay; };
            Rebuild();
        }

        void Update()
        {
            if (Screen.safeArea != _lastSafe || _root.rect.size != _lastSize) Rebuild();
            _game.ClockRuns = IsBoardActive;
            if (_resultAt > 0 && Time.unscaledTime >= _resultAt) { _resultAt = -1; if (IsBoardActive) ShowResult(_result); }
        }

        /// <summary>Throws the screens away and builds them again, after a theme or size change.</summary>
        public void Rebuild()
        {
            var open = _stack.ConvertAll(v => v.GetType());
            _stack.Clear(); _views.Clear();
            if (_safe != null) Destroy(_safe.gameObject);
            if (_background != null) Destroy(_background.gameObject);

            _lastSafe = Screen.safeArea; _lastSize = _root.rect.size;
            var kit = new Kit(_game.Config, _game.Profile.Settings.Theme == 1);
            _background = Kit.Rect(_root, "Background").gameObject.AddComponent<Image>();
            _background.color = kit.C.Background; _background.raycastTarget = false;
            Camera camera = GetComponent<Canvas>().worldCamera;
            if (camera != null) camera.backgroundColor = kit.C.Background;

            _safe = Kit.Rect(_root, "Safe area");
            float sw = Mathf.Max(1, Screen.width), sh = Mathf.Max(1, Screen.height);
            _safe.anchorMin = new Vector2(Mathf.Clamp01(_lastSafe.xMin / sw), Mathf.Clamp01(_lastSafe.yMin / sh));
            _safe.anchorMax = new Vector2(Mathf.Clamp01(_lastSafe.xMax / sw), Mathf.Clamp01(_lastSafe.yMax / sh));
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;
            Width = _lastSize.x * (_safe.anchorMax.x - _safe.anchorMin.x);
            Height = _lastSize.y * (_safe.anchorMax.y - _safe.anchorMin.y);
            // A tall notch can leave less height than the design needs: shrink everything a little instead of overlapping.
            float shrink = Mathf.Min(1, Mathf.Min(Height / (Design.y - 20), Width / Design.x));
            if (shrink < 1)
            {
                Width /= shrink; Height /= shrink;
                RectTransform inner = Kit.Rect(_safe, "Shrink");
                inner.anchorMin = inner.anchorMax = Vector2.one * 0.5f; inner.sizeDelta = new Vector2(Width, Height); inner.localScale = Vector3.one * shrink;
            }
            Transform parent = shrink < 1 ? _safe.GetChild(0) : _safe;
            Add<HomeView>(); Add<PlayView>(); Add<RulesView>(); Add<TutorialView>(); Add<LevelsView>(); Add<EndlessView>(); Add<StatsView>(); Add<SettingsView>(); Add<ResultView>();
            void Add<T>() where T : View => _views[typeof(T)] = View.Create<T>(this, kit, parent);

            if (open.Count == 0) open.Add(_game.Profile.TutorialDone ? typeof(HomeView) : typeof(TutorialView));
            foreach (Type t in open) { if (t == typeof(ResultView)) ((ResultView)_views[t]).Set(_result); Open(_views[t], false); }
        }

        View Get<T>() where T : View => _views[typeof(T)];

        public void Show<T>() where T : View => Open(Get<T>(), false);

        /// <summary>Opens a view on top of the stack. The board always sits directly above home.</summary>
        void Open(View view, bool replace)
        {
            // Leaving a sheet for a full screen closes the sheet for good.
            if (!replace && !view.IsSheet && Current != null && Current.IsSheet) { Current.Close(); _stack.RemoveAt(_stack.Count - 1); }
            View before = Current;
            if (replace) _stack.Clear();
            if (replace && !(view is HomeView)) _stack.Add(Get<HomeView>());
            _stack.Remove(view);
            _stack.Add(view);
            foreach (View v in _views.Values) if (v != view && !(view.IsSheet && v == before)) v.Close();
            view.Open();
        }

        public void Back()
        {
            if (_stack.Count <= 1)
            {
                if (Current is HomeView) { _game.Store(); if (Application.platform == RuntimePlatform.Android) Application.Quit(); }
                else Home();
                return;
            }
            View closing = Current;
            _stack.RemoveAt(_stack.Count - 1);
            if (closing is PlayView) _game.Store();
            if (closing.IsSheet) { closing.Close(); return; }
            View next = Current;
            closing.Close();
            next.Open();
        }

        public void Home() { _resultAt = -1; _game.Store(); Open(Get<HomeView>(), true); }

        /// <summary>Starts a puzzle. The board opens by itself when it is ready.</summary>
        public void Play(Action start) { if (!_game.Source.IsBusy) start(); }

        public void ShowResult(SolveResult result) { _result = result; ((ResultView)Get<ResultView>()).Set(result); Open(Get<ResultView>(), false); }

        /// <summary>At the end of the tutorial, or when it is skipped.</summary>
        public void FinishTutorial()
        {
            if (_game.Profile.TutorialDone) { Back(); return; }
            _game.Profile.TutorialDone = true; _game.Save.Save();
            Play(() => _game.PlayLevel(0));
        }
    }
}
