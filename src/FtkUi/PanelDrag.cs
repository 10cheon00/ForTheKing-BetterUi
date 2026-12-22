using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FtkUi
{
    internal sealed class PanelDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private static readonly Vector2 Automatic = new Vector2(-1f, -1f);
        internal static ConfigEntry<Vector2> Damage { get; private set; }
        internal static ConfigEntry<Vector2> Journal { get; private set; }
        private static PanelDrag active;
        private ConfigEntry<Vector2> saved;
        private static int previewReset;
        private int lastReset;
        private Vector2 previewPosition = Automatic;
        private RectTransform panel;
        private PanelBounds bounds;
        private Vector2 home, offset, start, current;
        private GameObject shield;

        internal static void Configure(ConfigFile config)
        {
            Damage = config.Bind("Layout", "DamagePreview", Automatic, "예상 데미지 창 위치 (-1, -1은 자동 배치)");
            Journal = config.Bind("Layout", "Journal", Automatic, "모험 기록 창 위치 (-1, -1은 자동 배치)");
        }

        internal static void CheckReset(bool preview = false)
        {
            if (active && !Input.GetMouseButton(0))
                active.Finish(true);
            if (!Input.GetKeyDown(KeyCode.U) || !(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) ||
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
                return;
            var chat = uiChatBox.Instance;
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if ((chat && chat.IsTextInputInFocus()) || (selected && selected.GetComponent<InputField>()))
                return;
            if (active)
                active.Finish(false);
            if (preview)
                previewReset++;
            else
                Damage.Value = Journal.Value = Automatic;
        }

        internal static PanelDrag Attach(RectTransform panel, ConfigEntry<Vector2> saved)
        {
            var handle = (RectTransform)new GameObject("Drag title", typeof(RectTransform)).transform;
            handle.SetParent(panel, false);
            handle.anchorMin = new Vector2(0f, 1f);
            handle.anchorMax = Vector2.one;
            handle.pivot = new Vector2(0.5f, 1f);
            handle.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            handle.gameObject.AddComponent<Image>().color = Color.clear;
            for (int i = -1; i <= 1; i++)
            {
                var bar = (RectTransform)new GameObject("Grip", typeof(RectTransform)).transform;
                bar.SetParent(handle, false);
                bar.anchorMin = bar.anchorMax = new Vector2(1f, 0.5f);
                bar.anchoredPosition = new Vector2(-22f, i * 5f);
                bar.sizeDelta = new Vector2(14f, 2f);
                var image = bar.gameObject.AddComponent<Image>();
                image.color = new Color(0.93f, 0.80f, 0.57f, 0.85f);
                image.raycastTarget = false;
            }
            var drag = handle.gameObject.AddComponent<PanelDrag>();
            drag.panel = panel;
            drag.saved = saved;
            return drag;
        }

        internal void Layout(Rect screen, Vector2 defaultTopLeft, float titleHeight, float overhang = 0f)
        {
            var handle = (RectTransform)transform;
            handle.sizeDelta = new Vector2(0f, titleHeight);
            handle.anchoredPosition = new Vector2(0f, overhang);
            var rect = panel.rect;
            offset = new Vector2(-rect.xMin, -rect.yMax - overhang);
            bounds = new PanelBounds(screen.xMin, screen.yMax, screen.width, screen.height,
                rect.width, rect.height + overhang);
            home = defaultTopLeft;
            Restore();
        }

        internal void Restore()
        {
            if (active == this)
                return;
            // A preview has no config entry. Never write its location to the player's layout.
            if (lastReset != previewReset)
            {
                lastReset = previewReset;
                previewPosition = Automatic;
            }
            var value = saved == null ? previewPosition : saved.Value;
            Move(new Vector2(bounds.LoadX(value.x, home.x), bounds.LoadY(value.y, home.y)));
        }

        private void Move(Vector2 topLeft)
        {
            current = topLeft;
            Vector3 position = topLeft + offset;
            if (panel.localPosition != position)
                panel.localPosition = position;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || active)
                return;
            active = this;
            start = current;
            // Keep the pointer over UI even when a fast drag crosses a skill or enemy.
            // Unity continues sending the drag to the original title until release.
            shield = new GameObject("BetterUI Drag", typeof(RectTransform));
            var rect = (RectTransform)shield.transform;
            rect.SetParent(GetComponentInParent<Canvas>().rootCanvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            shield.AddComponent<Image>().color = Color.clear;
        }

        public void OnDrag(PointerEventData e)
        {
            if (active != this || e.button != PointerEventData.InputButton.Left)
                return;
            var parent = (RectTransform)panel.parent;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.pressPosition, e.pressEventCamera, out var origin) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var pointer))
                return;
            var next = start + pointer - origin;
            Move(new Vector2(bounds.ClampX(next.x), bounds.ClampY(next.y)));
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left)
                Finish(true);
        }

        private void OnDisable() => Finish(true);

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                Finish(true);
        }

        private void Finish(bool save)
        {
            if (active != this)
                return;
            active = null;
            if (shield)
            {
                shield.SetActive(false);
                Destroy(shield);
            }
            if (!save)
                return;
            var position = new Vector2(bounds.SaveX(current.x), bounds.SaveY(current.y));
            if (saved == null)
                previewPosition = position;
            else
                saved.Value = position;
        }
    }
}
