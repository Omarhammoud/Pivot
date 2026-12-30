using UnityEngine;

namespace Pivot.Game.UI
{
    /// <summary>One full screen, or a sheet over the current one.</summary>
    public abstract class View : MonoBehaviour
    {
        protected UIManager Ui { get; private set; }
        protected Kit Kit { get; private set; }
        protected GameManager Game => Ui.Game;
        protected RectTransform Root { get; private set; }
        CanvasGroup _group;
        public virtual bool IsSheet => false;

        public static T Create<T>(UIManager ui, Kit kit, Transform parent) where T : View
        {
            RectTransform root = Kit.Rect(parent, typeof(T).Name);
            var v = root.gameObject.AddComponent<T>();
            v.Ui = ui; v.Kit = kit; v.Root = root;
            v._group = root.gameObject.AddComponent<CanvasGroup>();
            v.Build();
            root.gameObject.SetActive(false);
            return v;
        }

        protected abstract void Build();
        /// <summary>Called each time the view opens, to show current numbers.</summary>
        public virtual void Refresh() { }

        public void Open()
        {
            gameObject.SetActive(true); transform.SetAsLastSibling();
            Refresh();
            _group.blocksRaycasts = true;
            Tween.Run(this, 0, Kit.Config.Screen, t =>
            {
                _group.alpha = t;
                Root.anchoredPosition = new Vector2(0, -14 * (1 - Tween.EaseOut(t)));
            });
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            _group.blocksRaycasts = false;
            float from = _group.alpha;
            Tween.Run(this, 0, Kit.Config.Screen * 0.6f, t => _group.alpha = from * (1 - t), 0, () => gameObject.SetActive(false));
        }

        /// <summary>A centred column of readable width.</summary>
        protected RectTransform Column(Transform parent, float max = 440)
        {
            RectTransform r = Kit.Rect(parent, "Column");
            r.anchorMin = new Vector2(0.5f, 0); r.anchorMax = new Vector2(0.5f, 1);
            r.sizeDelta = new Vector2(Mathf.Min(max, Ui.Width - 36), 0);
            return r;
        }

        /// <summary>Dims what is behind a sheet. Tapping it closes the sheet.</summary>
        protected void Shade()
        {
            var shade = Kit.Picture(Root, "Shade");
            shade.color = new Color(0.07f, 0.09f, 0.15f, 0.45f);
            shade.rectTransform.offsetMin = Vector2.one * -200; shade.rectTransform.offsetMax = Vector2.one * 200;
            shade.gameObject.AddComponent<Tap>().Clicked = Ui.Back;
        }

        /// <summary>A title bar with a back button. Returns the area below it.</summary>
        protected RectTransform Page(string title, bool scroll, float height = 0)
        {
            RectTransform column = Column(Root);
            Pivot.Game.UI.Kit.At(Kit.IconButton(column, "Back", "back", Ui.Back), 0, 0, -12, 10, 48, 48);
            Pivot.Game.UI.Kit.Top(Kit.Label(column, title, 24, Kit.C.Ink, TextAnchor.MiddleLeft, true), 10, 48, 40);
            RectTransform body = Pivot.Game.UI.Kit.Rect(Root, "Body");
            body.offsetMax = new Vector2(0, -68);
            if (!scroll) return Column(body);

            var view = body.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            body.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var catcher = body.gameObject.AddComponent<UnityEngine.UI.Image>(); catcher.color = Color.clear;
            RectTransform content = Pivot.Game.UI.Kit.Top(Pivot.Game.UI.Kit.Rect(body, "Content"), 0, height);
            view.content = content; view.viewport = body; view.horizontal = false; view.scrollSensitivity = 30;
            view.movementType = UnityEngine.UI.ScrollRect.MovementType.Elastic; view.elasticity = 0.08f;
            return Column(content);
        }
    }
}
