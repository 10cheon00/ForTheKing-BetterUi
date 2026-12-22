using System;
using UnityEngine;
using UnityEngine.UI;

namespace FtkUi
{
    internal sealed class SpeedControls
    {
        private const float ButtonWidth = 60f;
        private const float Height = 42f;
        private static readonly Vector2 QuestOffset = new Vector2(0f, -32f);
        private static readonly Color Ink = new Color(0.12f, 0.11f, 0.14f);
        private static readonly Color Gold = new Color(1f, 0.84f, 0.52f);
        private readonly Button[] buttons = new Button[3];
        private readonly Text[] labels = new Text[3];
        private readonly GameObject hostOnly;
        private readonly CanvasGroup hudGroup;
        private readonly RectTransform quest;
        private readonly RectTransform alert;
        private int selection;
        private bool editable;

        internal RectTransform Root { get; }

        internal SpeedControls(uiGameTrackerHUD hud, Action<int> select)
            : this(hud.transform, hud.m_CurrentDay.font, select)
        {
            // The top bar ends at 42 and the hourglass extends 77 units from the right edge.
            hudGroup = hud.GetComponent<CanvasGroup>();
            quest = hud.m_StoryQuestParent as RectTransform;
            alert = hud.m_FlagAlert ? hud.m_FlagAlert.transform as RectTransform : null;
            if (quest)
                quest.anchoredPosition += QuestOffset;
            if (alert)
                alert.anchoredPosition += QuestOffset;
        }

        internal SpeedControls(Transform parent, Font font, Action<int> select)
        {
            Root = CreateRect("BetterUI Speed", parent, -82f, -46f, 3 * ButtonWidth + 4f);
            Root.gameObject.AddComponent<Image>().color = new Color(0.76f, 0.68f, 0.54f);
            for (int i = 0; i < buttons.Length; i++)
            {
                int value = i + 1;
                var rect = CreateRect($"Speed {value}", Root, -2f - (2 - i) * ButtonWidth, -2f,
                    ButtonWidth - 1f, Height - 4f);
                var background = rect.gameObject.AddComponent<Image>();
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = background;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => select(value));
                buttons[i] = button;
                labels[i] = CreateText(rect, font, $"{value}x", 26);
            }

            var tag = CreateRect("Read only", Root, -Root.sizeDelta.x, 0f, 124f);
            hostOnly = tag.gameObject;
            var backdrop = hostOnly.AddComponent<Image>();
            backdrop.color = Ink;
            backdrop.raycastTarget = false;
            CreateText(tag, font, "호스트 전용", 20).color = Gold;
        }

        private static RectTransform CreateRect(string name, Transform parent, float x, float y,
            float width, float height = Height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static Text CreateText(RectTransform parent, Font font, string value, int size)
        {
            var rect = CreateRect(value, parent, 0f, 0f, parent.sizeDelta.x, parent.sizeDelta.y);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = size;
            label.text = value;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        internal bool ContainsPointer()
        {
            if (!Root || !Root.gameObject.activeInHierarchy)
                return false;
            var canvas = labels[0].canvas;
            if (!canvas || !canvas.isActiveAndEnabled)
                return false;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(Root, Input.mousePosition, camera);
        }

        internal void Refresh(int speed, bool canChange)
        {
            // The game hides the HUD by changing only its alpha during map targeting.
            bool visible = !hudGroup || hudGroup.alpha > 0f;
            if (Root.gameObject.activeSelf != visible)
                Root.gameObject.SetActive(visible);
            if (speed == selection && canChange == editable)
                return;
            selection = speed;
            editable = canChange;
            hostOnly.SetActive(!editable);
            for (int i = 0; i < buttons.Length; i++)
            {
                bool selected = i + 1 == speed;
                var colors = ColorBlock.defaultColorBlock;
                colors.normalColor = Ink;
                colors.highlightedColor = new Color(0.34f, 0.27f, 0.21f);
                colors.pressedColor = new Color(0.48f, 0.36f, 0.2f);
                colors.disabledColor = selected ? Gold : Ink;
                buttons[i].colors = colors;
                buttons[i].interactable = editable && !selected;
                labels[i].color = selected ? Ink : editable ? Color.white : Color.gray;
            }
        }

        internal void Remove()
        {
            if (quest)
                quest.anchoredPosition -= QuestOffset;
            if (alert)
                alert.anchoredPosition -= QuestOffset;
            if (Root)
                UnityEngine.Object.Destroy(Root.gameObject);
        }
    }
}
