using System.Collections.Generic;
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
        private readonly PanelDrag drag;
        private Rect lastScreen;
        private readonly ScrollRect scroll;
        private readonly List<Text> lines = new List<Text>();
        private readonly List<Image> icons = new List<Image>();
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private int lineCount, iconCount;
        private const float IconSize = 30f;
        private readonly Text title;
        private readonly CombatLogView view = new CombatLogView();
        internal RectTransform Root { get; }

        internal CombatLogPanel(RectTransform parent, Font font, bool preview = false)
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
            // Keep the journal toggle accessible even if the window covers its home.
            panel.SetAsFirstSibling();
            var background = Box("Paper", panel, -2, -2, width - 4, height - 4, Ink);
            background.raycastTarget = true;
            title = Label("Title", panel, font, -216, -5, width - 232, 38, 23);
            title.color = Gold;
            title.alignment = TextAnchor.MiddleLeft;
            title.text = "모험 기록";
            var reset = Label("Reset hint", panel, font, -42, -8, 162, 30, 16);
            reset.text = "Ctrl+U 위치 초기화";
            reset.alignment = TextAnchor.MiddleRight;
            reset.color = Gold;
            Box("Rule", panel, -16, -44, width - 32, 1, Brass);

            var viewport = Box("Viewport", panel, -16, -54, width - 32, height - 68, Ink);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35f;
            scroll.content = Rect("Entries", viewport.transform, 0, 0, width - 32, height - 68);
            drag = PanelDrag.Attach(panel, preview ? null : PanelDrag.Journal);
            panel.gameObject.SetActive(false);
            if (preview)
                Toggle();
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

            var screen = ((RectTransform)Root.parent).rect;
            screen.position -= (Vector2)Root.localPosition;
            if (screen != lastScreen)
            {
                lastScreen = screen;
                drag.Layout(screen, new Vector2(-62f - panel.rect.width, 0f), 44f);
            }
            else
                drag.Restore();

            float height = scroll.viewport.rect.height;
            bool atBottom = scroll.content.anchoredPosition.y + height >= scroll.content.rect.height - 3f;
            if (!view.Update(history, atBottom, out bool follow))
                return;
            title.text = history.Active ? "모험 기록   ·   전투 중" : "모험 기록";
            float contentHeight = Mathf.Max(height, Render(history));
            scroll.content.sizeDelta = new Vector2(scroll.viewport.rect.width, contentHeight);
            if (follow)
            {
                scroll.StopMovement();
                scroll.content.anchoredPosition = new Vector2(0f, contentHeight - height);
            }
        }

        // Reuse the text and image components. Only lay out new revisions while open.
        private float Render(CombatHistory history)
        {
            lineCount = iconCount = 0;
            float y = 0;
            foreach (var entry in history.Entries)
            {
                y += Line(entry.Heading, 0, y);
                if (entry.Result == null)
                    continue;
                float x = 26f;
                if (entry.Roll != null)
                {
                    var roll = entry.Roll;
                    float size = Mathf.Min(IconSize, (scroll.content.rect.width - x - 115f) / roll.Count);
                    for (int i = 0; i < roll.Count; i++)
                    {
                        DrawSlot(roll, i, x, y, size);
                        x += size;
                    }
                    x += 7f;
                    if (scroll.content.rect.width - x < 205f)
                    {
                        x = 26f;
                        y += IconSize;
                    }
                }
                y += Line(entry.Result, x, y, entry.Roll == null ? 0 : IconSize);
            }
            if (lineCount == 0)
                y += Line("아직 모험 기록이 없습니다.", 0, 0);
            for (int i = lineCount; i < lines.Count; i++)
                lines[i].gameObject.SetActive(false);
            for (int i = iconCount; i < icons.Count; i++)
                icons[i].gameObject.SetActive(false);
            return y;
        }

        private static void Position(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private float Line(string value, float x, float y, float minHeight = 0)
        {
            if (lineCount == lines.Count)
            {
                var label = Label("Entry", scroll.content, title.font, 0, 0, 1, 1, 19);
                label.supportRichText = true;
                label.color = new Color(0.96f, 0.93f, 0.86f);
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.alignment = TextAnchor.MiddleLeft;
                lines.Add(label);
            }
            var line = lines[lineCount++];
            line.gameObject.SetActive(true);
            line.text = value;
            float width = scroll.content.rect.width - x;
            line.rectTransform.sizeDelta = new Vector2(width, line.rectTransform.sizeDelta.y);
            float height = Mathf.Max(minHeight, Mathf.Ceil(line.preferredHeight) + 3f);
            Position(line.rectTransform, x, y, width, height);
            return height;
        }

        private Sprite SlotSprite(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;
            if (!sprites.TryGetValue(key, out var sprite))
                sprites[key] = sprite = FTKUI.Instance.GetSlotIconSprite(key);
            return sprite;
        }

        private void DrawSlot(SlotRoll roll, int i, float x, float y, float size)
        {
            bool passed = roll.Passed(i);
            var sprite = SlotSprite(roll.Icon(i));
            if (!sprite)
            {
                Line(passed ? "<color=#8FEB99>O</color>" : "<color=#FF7382>X</color>", x, y, IconSize);
                return;
            }
            if (!passed && !string.IsNullOrEmpty(roll.Stat))
            {
                var ghost = SlotSprite(roll.Stat);
                if (ghost)
                    Icon(ghost, x, y, size, new Color(1f, 1f, 1f, 0.36f));
            }
            Icon(sprite, x, y, size, !passed ? new Color(1f, 0.35f, 0.35f) : i < roll.Focus ? Gold : Color.white);
        }

        private void Icon(Sprite sprite, float x, float y, float size, Color tint)
        {
            if (iconCount == icons.Count)
            {
                var icon = Box("Slot", scroll.content, 0, 0, size, size, tint);
                icon.preserveAspect = true;
                icons.Add(icon);
            }
            var image = icons[iconCount++];
            image.gameObject.SetActive(true);
            image.sprite = sprite;
            image.color = tint;
            Position(image.rectTransform, x, y + (IconSize - size) / 2f, size, size);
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
