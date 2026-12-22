using System;
using System.Collections.Generic;
using System.Reflection;
using GridEditor;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace FtkUi
{
    [HarmonyPatch(typeof(uiSelectCharacterInfo), nameof(uiSelectCharacterInfo.ShowCharacterInfo))]
    internal static class ClassSkillTooltip
    {
        [HarmonyPostfix]
        private static void Bind(uiSelectCharacterInfo __instance)
        {
            var label = __instance.m_ClassAbility;
            if (!label || !FTKHub.Instance) return;
            var hover = label.GetComponent<ClassSkillHover>() ?? label.gameObject.AddComponent<ClassSkillHover>();
            hover.Bind(label, __instance.m_ClassFlavor.rectTransform, FTKHub.Instance.m_Language == FTKHub.LanguageCode._ko);
        }
    }

    internal sealed class ClassSkillHover : MonoBehaviour
    {
        private Text label;
        private ClassSkillRows rows;
        private RectTransform description, panel, canvas;
        private Text title, body;
        private readonly Vector3[] corners = new Vector3[4];
        private int current = -1;
        private string displayed;
        private bool korean;

        internal void Bind(Text source, RectTransform flavor, bool useKorean)
        {
            if (label == source && displayed == source.text && korean == useKorean) return;
            Hide();
            label = source;
            description = flavor;
            displayed = source.text;
            korean = useKorean;
            // GetSkillDisplay(false) writes one localized ModDisplayName per ability.
            var descriptions = new Dictionary<string, string>();
            foreach (var field in typeof(CharacterSkills).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType != typeof(bool)) continue;
                var mod = (ModDisplayName)Attribute.GetCustomAttribute(field, typeof(ModDisplayName));
                if (string.IsNullOrEmpty(mod?.m_DisplayName)) continue;
                var translated = korean ? PassiveSkillTooltip.Describe(field.Name) : null;
                descriptions[mod.m_DisplayName.Trim()] = translated ?? mod.m_ToolTip;
            }
            rows = new ClassSkillRows(displayed, descriptions);
        }

        private void LateUpdate()
        {
            int row = HitTest(out float middle);
            if (row != current)
            {
                Hide();
                current = row;
                if (row < 0 || (!panel && !CreatePanel())) return;
                title.text = rows.Title(row);
                body.text = rows.Detail(row);
                panel.SetAsLastSibling();
                panel.gameObject.SetActive(true);
                float width = Mathf.Min(canvas.rect.width - 32, Mathf.Max(320, title.preferredWidth + 48));
                panel.sizeDelta = new Vector2(width, panel.sizeDelta.y);
                LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            }
            if (current >= 0 && panel) Place(middle);
        }

        // The battle HUD is inactive during character selection. Copy only its
        // tooltip visuals, leaving the game's singleton, timers and focus alone.
        private bool CreatePanel()
        {
            canvas = (RectTransform)label.canvas.rootCanvas.transform;
            foreach (var manager in Resources.FindObjectsOfTypeAll<uiToolTipManager>())
            {
                if (!manager || !manager.m_ToolTip || !manager.m_Text || !manager.m_DetailText) continue;
                var source = manager.m_ToolTip;
                if (!manager.m_Text.transform.IsChildOf(source) || !manager.m_DetailText.transform.IsChildOf(source))
                    continue;
                panel = (RectTransform)Instantiate(source, canvas, false);
                panel.name = "Class skill tooltip";
                panel.localScale = Vector3.one;
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0, 1);
                title = CopyOf(manager.m_Text, source, panel);
                body = CopyOf(manager.m_DetailText, source, panel);
                body.gameObject.SetActive(true);
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (manager.m_DetailFrameImage && manager.m_DetailFrameImage.transform.IsChildOf(source))
                    CopyOf(manager.m_DetailFrameImage, source, panel).enabled = true;
                if (manager.m_Image && manager.m_Image.transform.IsChildOf(source))
                    CopyOf(manager.m_Image, source, panel).gameObject.SetActive(false);
                foreach (var graphic in panel.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
                return true;
            }
            return false;
        }

        // Match references in the cloned hierarchy even when siblings share a name.
        private static T CopyOf<T>(T original, Transform source, Transform copy) where T : Component
        {
            var path = new Stack<int>();
            for (var node = original.transform; node != source; node = node.parent)
                path.Push(node.GetSiblingIndex());
            foreach (int index in path) copy = copy.GetChild(index);
            return copy.GetComponent<T>();
        }

        private void Place(float middle)
        {
            var area = canvas.rect;
            description.GetWorldCorners(corners);
            float left = canvas.InverseTransformPoint(corners[0]).x - area.xMin;
            float right = canvas.InverseTransformPoint(corners[2]).x - area.xMin;
            float y = area.yMax - canvas.InverseTransformPoint(label.transform.TransformPoint(0, middle, 0)).y;
            float x = ClassSkillLayout.Side(left, right, area.width, panel.rect.width);
            float top = ClassSkillLayout.Top(y, area.height, panel.rect.height);
            panel.anchoredPosition = new Vector2(x, -top);
        }

        // The selection panel can ignore raycasts. Read its rendered text without
        // turning the label into a button or intercepting class selection clicks.
        private int HitTest(out float middle)
        {
            middle = 0;
            if (!label || !label.isActiveAndEnabled || !label.canvas || displayed != label.text)
                return -1;
            var canvas = label.canvas.rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(label.rectTransform,
                    Input.mousePosition, camera, out var point)) return -1;
            var rect = label.rectTransform.rect;
            if (point.x < rect.xMin || point.x > rect.xMax) return -1;
            var generator = label.cachedTextGenerator;
            var vertices = generator.verts;
            var lines = generator.lines;
            float pixels = label.pixelsPerUnit;
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                int first = line.startCharIdx * 4;
                if (first + 3 >= vertices.Count) break;
                float top = vertices[first].position.y;
                float bottom = vertices[first + 2].position.y;
                middle = (top + bottom) * .5f / pixels;
                float height = line.height / pixels;
                if (Mathf.Abs(point.y - middle) > height * .5f) continue;
                return rows.Find(line.startCharIdx);
            }
            return -1;
        }

        private void OnDisable() => Hide();

        private void Hide()
        {
            current = -1;
            if (panel) panel.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (panel) Destroy(panel.gameObject);
        }
    }
}
