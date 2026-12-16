using UnityEngine;
using UnityEngine.UI;

namespace FtkUi
{
    internal sealed class CombatLogPanel
    {
        private static readonly Color Gold = new Color(1f, 0.82f, 0.48f);
        private static readonly Color Brass = new Color(0.63f, 0.50f, 0.30f);
        private static readonly Color Ink = new Color(0.085f, 0.073f, 0.10f);
        private readonly Image button;
        private readonly Image unread;
        private readonly RectTransform panel;
        private readonly ScrollRect scroll;
        private readonly Text body;
        private readonly Text title;
        private readonly CombatLogView view = new CombatLogView();
        internal RectTransform Root { get; }

        internal CombatLogPanel(RectTransform parent, Font font)
        {
            Root = Rect("BetterUI Combat Log", parent, -12, 0, 54, 54);
            Root.anchorMin = Root.anchorMax = new Vector2(1f, 0.69f);
            Box("Rim", Root, 0, 0, 54, 54, Brass);
            button = Box("Journal", Root, -2, -2, 50, 50, Ink);
            button.raycastTarget = true;
            var toggle = button.gameObject.AddComponent<Button>();
            toggle.targetGraphic = button;
            toggle.navigation = new Navigation { mode = Navigation.Mode.None };
            toggle.onClick.AddListener(Toggle);

            // Bound journal with a spine, three lines of writing and a ribbon bookmark.
            var cover = Box("Cover", button.transform, -11, -8, 28, 34, Gold).rectTransform;
            Box("Spine", cover, -22, 0, 2, 34, Brass);
            Box("Bookmark", cover, -4, 0, 5, 12, new Color(0.67f, 0.19f, 0.13f));
            Box("Line", cover, -12, -8, 7, 2, Ink);
            Box("Line", cover, -4, -16, 15, 2, Ink);
            Box("Line", cover, -8, -23, 11, 2, Ink);
            unread = Box("Unread", Root, -1, -1, 10, 10, new Color(1f, 0.4f, 0.2f));
            unread.enabled = false;

            const float width = 510f;
            const float height = 348f;
            panel = Box("History", Root, -62, 0, width, height, Brass).rectTransform;
            var background = Box("Paper", panel, -2, -2, width - 4, height - 4, Ink);
            background.raycastTarget = true;
            title = Label("Title", panel, font, -16, -5, width - 32, 38, 23);
            title.color = Gold;
            title.alignment = TextAnchor.MiddleLeft;
            title.text = "전투 기록";
            Box("Rule", panel, -16, -44, width - 32, 1, Brass);

            var viewport = Box("Viewport", panel, -16, -54, width - 32, height - 68, Ink);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;
            body = Label("Entries", viewport.transform, font, 0, 0, width - 32, height - 68, 20);
            body.supportRichText = true;
            body.lineSpacing = 1.15f;
            body.color = new Color(0.96f, 0.93f, 0.86f);
            body.verticalOverflow = VerticalWrapMode.Overflow;
            scroll.content = body.rectTransform;
            panel.gameObject.SetActive(false);
        }

        private void Toggle()
        {
            view.Toggle();
            panel.gameObject.SetActive(view.Open);
            button.color = view.Open ? new Color(0.29f, 0.22f, 0.16f) : Ink;
        }

        internal void Refresh(CombatHistory history)
        {
            unread.enabled = view.Unread(history);
            if (!view.Open)
                return;

            float height = scroll.viewport.rect.height;
            bool atBottom = scroll.content.anchoredPosition.y + height >= scroll.content.rect.height - 3f;
            if (!view.Update(history, atBottom, out bool follow))
                return;
            body.text = history.Text;
            title.text = history.Active ? "전투 기록   ·   전투 중" : "전투 기록";
            float contentHeight = Mathf.Max(height, Mathf.Ceil(body.preferredHeight));
            scroll.content.sizeDelta = new Vector2(scroll.viewport.rect.width, contentHeight);
            if (follow)
            {
                scroll.StopMovement();
                scroll.content.anchoredPosition = new Vector2(0f, contentHeight - height);
            }
        }

        internal bool ContainsPointer()
        {
            if (!Root || !Root.gameObject.activeInHierarchy || !button.canvas)
                return false;
            var canvas = button.canvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(Root, Input.mousePosition, camera) ||
                (panel.gameObject.activeSelf &&
                 RectTransformUtility.RectangleContainsScreenPoint(panel, Input.mousePosition, camera));
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static Image Box(string name, Transform parent, float x, float y, float width, float height, Color color)
        {
            var image = Rect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(string name, Transform parent, Font font, float x, float y, float w, float h, int size)
        {
            var text = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.UpperLeft;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        internal void Remove()
        {
            if (Root)
                Object.Destroy(Root.gameObject);
        }
    }
}
