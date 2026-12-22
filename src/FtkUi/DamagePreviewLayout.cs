using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FtkUi
{
    internal sealed class DamagePreviewLayout : MonoBehaviour
    {
        private RectTransform root;
        private PanelDrag drag;
        private Text title;
        private VerticalLayoutGroup layout;
        private uiBattleStanceButtons owner;
        private List<uiSlotLegendEntry> rows;
        private int count;
        private Rect viewport;

        internal void Initialize(RectTransform panel, Text heading, bool preview)
        {
            root = panel;
            title = heading;
            root.localScale = Vector3.one;
            root.anchorMin = root.anchorMax = ((RectTransform)root.parent).pivot;
            root.pivot = new Vector2(0f, 1f);
            root.GetComponent<ContentSizeFitter>().enabled = false;
            layout = root.GetComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childForceExpandHeight = true;
            layout.spacing = 0f;
            drag = PanelDrag.Attach(root, preview ? null : PanelDrag.Damage);
        }

        internal void Show(uiBattleStanceButtons buttons, List<uiSlotLegendEntry> entries, int visibleCount)
        {
            owner = buttons;
            rows = entries;
            count = visibleCount;
            gameObject.SetActive(true);
            Refresh();
        }

        private void LateUpdate()
        {
            // A resolution change need not trigger another button selection.
            if (owner && InPanelSpace((RectTransform)owner.transform) != viewport)
                Refresh();
            else
                drag.Restore();
        }

        internal bool OverTitle()
        {
            var canvas = title.canvas;
            if (!canvas)
                return false;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)drag.transform, Input.mousePosition, camera);
        }

        private Rect InPanelSpace(RectTransform source)
        {
            var rect = source.rect;
            var min = root.parent.InverseTransformPoint(source.TransformPoint(rect.min));
            var max = root.parent.InverseTransformPoint(source.TransformPoint(rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void MatchFont(Text target, Text source)
        {
            target.font = source.font;
            target.fontSize = source.fontSize;
            target.fontStyle = source.fontStyle;
            target.resizeTextForBestFit = false;
            target.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private void Refresh()
        {
            viewport = InPanelSpace((RectTransform)owner.transform);
            var strip = InPanelSpace((RectTransform)owner.m_AttackButton.transform.parent);
            var info = InPanelSpace((RectTransform)owner.m_InfoPanel.transform);
            Arrange(strip, info, owner.m_InfoPanel.m_Description[0], owner.m_BattleActionDisplay);
        }

        internal void ShowSample(List<uiSlotLegendEntry> entries, int visibleCount, Text body, Text heading)
        {
            rows = entries;
            count = visibleCount;
            viewport = ((RectTransform)root.parent).rect;
            gameObject.SetActive(true);
            Arrange(new Rect(-460, 70, 180, 60), new Rect(-460, -120, 180, 180), body, heading);
        }

        private void Arrange(Rect strip, Rect info, Text body, Text heading)
        {
            MatchFont(title, heading);

            var header = (RectTransform)title.transform.parent;
            float rise = Mathf.Ceil(title.fontSize * 2f / 3f);
            header.sizeDelta = new Vector2(header.sizeDelta.x, rise * 2f);
            header.anchoredPosition = new Vector2(0f, rise);
            layout.padding = new RectOffset(50, 16, Mathf.CeilToInt(rise + 10f), 14);

            float width = title.preferredWidth + 72f;
            for (int i = 0; i < count; i++)
            {
                var row = rows[i];
                MatchFont(row.m_IndexDisplay, body);
                MatchFont(row.m_PercentDisplay, body);
                MatchFont(row.m_EntryName, body);
                float textWidth = row.m_PercentDisplay.preferredWidth + row.m_EntryName.preferredWidth;
                width = Mathf.Max(width, textWidth + layout.padding.horizontal + 8f);
            }

            // Align the title with the top of the buttons and the last row with the info panel.
            // Long lists can grow downward without reducing the selection window's font size.
            float padding = rise + layout.padding.vertical;
            float lineHeight = Mathf.Max(body.rectTransform.rect.height, body.fontSize * 1.25f);
            float height = Mathf.Max(strip.yMax - info.yMin, padding + count * lineHeight);
            float badge = Mathf.Min(36f, (height - padding) / count - 2f);
            for (int i = 0; i < count; i++)
                rows[i].m_SlotBacker.rectTransform.sizeDelta = new Vector2(badge, badge);

            Rect box = Place(viewport, strip, Mathf.Ceil(width), height);
            root.sizeDelta = new Vector2(box.width, box.height - rise);
            drag.Layout(viewport, new Vector2(box.xMin, box.yMax), rise * 2f, rise);
        }

        internal static Rect Place(Rect screen, Rect strip, float width, float height)
        {
            // Share tight margins between the strip and screen edge before changing sides.
            float gap = Mathf.Clamp((screen.xMax - strip.xMax - width) * 0.5f, 4f, 12f);
            float left = strip.xMax + gap;
            float top = strip.yMax;
            if (left + width > screen.xMax - gap)
            {
                left = strip.xMin - gap - width;
                if (left < screen.xMin + gap)
                {
                    left = Mathf.Clamp(strip.center.x - width / 2f, screen.xMin + gap, screen.xMax - gap - width);
                    top = strip.yMax + gap + height;
                }
            }
            top = Mathf.Clamp(top, screen.yMin + height + gap, screen.yMax - gap);
            return new Rect(left, top - height, width, height);
        }
    }
}
