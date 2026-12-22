using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FtkUi
{
    internal sealed class PartyOverviewPanel
    {
        internal const string ClosePath = "InventoryBackground/close";
        internal static readonly Color Gold = new Color(1f, .84f, .53f);
        internal static readonly Color Brass = new Color(.61f, .49f, .31f);
        internal static readonly Color Muted = new Color(.78f, .76f, .71f);
        internal static readonly Color Ink = new Color(.085f, .076f, .10f);
        internal static readonly Color Slot = new Color(.16f, .15f, .18f);
        private readonly Font font;
        private readonly RectTransform canvas, close;
        private readonly List<PartyCard> cards = new List<PartyCard>();
        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        private PointerEventData pointer;
        private readonly Action onClose;
        private PartyCard live;
        private RectTransform shiftedDetail, shiftedComparison;
        private float originalX, comparisonX;
        private Vector3 originalScale;
        internal bool Live => live != null;
        internal RectTransform Root { get; }

        internal PartyOverviewPanel(RectTransform canvas, Font font, Action onClose)
        {
            this.canvas = canvas;
            this.font = font;
            this.onClose = onClose;
            var dim = Box(canvas, "BetterUI Party", 0, 0, 0, 0, new Color(.02f, .016f, .035f, .78f));
            dim.raycastTarget = true;
            Root = dim.rectTransform;
            Root.anchorMin = Vector2.zero;
            Root.anchorMax = Vector2.one;
            Root.offsetMin = Root.offsetMax = Vector2.zero;
            // Reuse the native artwork without copying its single-inventory click handler.
            var inventory = FTKUI.Instance.m_PlayerInventory;
            var nativeClose = inventory ? inventory.transform.Find(ClosePath) : null;
            var icon = nativeClose ? nativeClose.GetComponent<Image>() : null;
            close = Button(Root, icon && icon.sprite ? null : "X", 0, 0, 40, 40, onClose);
            close.anchorMin = close.anchorMax = close.pivot = Vector2.one;
            close.anchoredPosition = new Vector2(-10, -5);
            if (icon && icon.sprite)
            {
                var face = close.GetComponent<Image>();
                face.sprite = icon.sprite;
                face.color = icon.color;
                face.preserveAspect = true;
            }
        }

        internal bool Sync(List<CharacterOverworld> party)
        {
            var source = FTKUI.Instance.m_PlayerInventory;
            if (!source || party.Count == 0) return false;
            bool first = cards.Count == 0;
            if (!first && party.Count != cards.Count) return false;
            if (first && canvas == FTKUI.Instance.m_MainCanvas)
            {
                var layer = source.transform;
                while (layer && layer.parent != canvas) layer = layer.parent;
                if (layer) Root.SetSiblingIndex(layer.GetSiblingIndex());
            }
            for (int i = 0; i < party.Count; i++)
            {
                var p = party[i];
                if (!p || !p.m_CharacterStats || p.m_PlayerInventory == null) return false;
                if (first)
                {
                    var hud = p.m_UIPlayMainHud;
                    var button = hud ? hud.m_OpenInventory : null;
                    bool control = PartyOverview.Open && !Live && hud && hud.m_Cow == p && PartyOverview.CanControl(p.IsOwner,
                        p.m_CharacterStats.m_IsMyTurn, button && button.isActiveAndEnabled && button.IsInteractable());
                    var card = new PartyCard(this, source, p, i, control);
                    cards.Add(card);
                    if (control) live = card;
                }
                if (cards[i].Player != p) return false;
                cards[i].Sync();
            }
            if (first) live?.Open();
            return true;
        }

        internal void Refresh()
        {
            RestoreDetail();
            var detail = FTKUI.Instance.m_ItemCardDisplay;
            float step = canvas.rect.width / cards.Count;
            float width = Mathf.Min(step - 18, (canvas.rect.height - 100) / 1.36f);
            for (int i = 0; i < cards.Count; i++)
            {
                if (!cards[i].Valid)
                {
                    onClose();
                    return;
                }
                float x = step * (i + .5f);
                cards[i].Layout(canvas, x, width);
                if (detail && detail.gameObject.activeInHierarchy && cards[i].OwnsDetail(detail.m_LastOwner))
                {
                    PlaceDetail(detail, x, width);
                    cards[i].CheckDetail(detail, PointerTarget());
                }
            }
        }

        // Native backpack rows only handle pointer entry. Check the actual top
        // hit while a party popup is visible, including clipping and scrolling.
        private Transform PointerTarget()
        {
            var events = EventSystem.current;
            if (!events) return null;
            if (pointer == null) pointer = new PointerEventData(events);
            pointer.position = Input.mousePosition;
            events.RaycastAll(pointer, hits);
            var hit = hits.Count == 0 ? null : hits[0].gameObject.transform;
            hits.Clear();
            return hit;
        }

        private void PlaceDetail(uiInventoryItemDisplay detail, float x, float width)
        {
            shiftedDetail = (RectTransform)detail.transform;
            originalX = shiftedDetail.localPosition.x;
            originalScale = shiftedDetail.localScale;
            var equipped = detail.m_EquippedItem;
            if (equipped && equipped.gameObject.activeInHierarchy)
            {
                shiftedComparison = (RectTransform)equipped.transform;
                comparisonX = shiftedComparison.localPosition.x;
            }
            var root = canvas.GetComponentInParent<Canvas>().rootCanvas;
            var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            float pointerX = x;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, Input.mousePosition, camera, out var point))
                pointerX = Mathf.Clamp(point.x - canvas.rect.xMin, x - width / 2, x + width / 2);
            var layout = new PartyItemLayout(canvas.rect.width, x, width,
                CanvasWidth(shiftedDetail), shiftedComparison ? CanvasWidth(shiftedComparison) : 0, pointerX);
            // EquippedDisplay is a child of the item card. Move its parent first.
            shiftedDetail.localScale = originalScale * layout.Scale;
            CenterAt(shiftedDetail, layout.DetailX);
            if (shiftedComparison) CenterAt(shiftedComparison, layout.EquippedX);
        }

        private float CanvasWidth(RectTransform rect) =>
            rect.rect.width * Mathf.Abs(rect.lossyScale.x / canvas.lossyScale.x);

        private void CenterAt(RectTransform rect, float x)
        {
            var center = canvas.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            rect.position += canvas.TransformVector(new Vector3(canvas.rect.xMin + x - center.x, 0));
        }

        private void RestoreDetail()
        {
            if (shiftedComparison)
            {
                var pos = shiftedComparison.localPosition;
                pos.x = comparisonX;
                shiftedComparison.localPosition = pos;
            }
            if (shiftedDetail)
            {
                var pos = shiftedDetail.localPosition;
                pos.x = originalX;
                shiftedDetail.localPosition = pos;
                shiftedDetail.localScale = originalScale;
            }
            shiftedComparison = null;
            shiftedDetail = null;
        }

        internal static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        internal static Image Box(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        internal Text Label(Transform parent, string value, float x, float y, float w, float h,
            int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var label = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            label.raycastTarget = label.supportRichText = false;
            label.font = font;
            label.fontSize = label.resizeTextMaxSize = size;
            label.resizeTextMinSize = 13;
            label.resizeTextForBestFit = true;
            label.alignment = align;
            label.color = color;
            label.text = value;
            return label;
        }

        internal RectTransform Button(Transform parent, string label, float x, float y, float w, float h, Action action)
        {
            var face = Box(parent, "Button", x, y, w, h, new Color(.25f, .21f, .18f));
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => action());
            if (label != null)
                Label(face.transform, label, 0, 0, w, h, 20, Gold, TextAnchor.MiddleCenter);
            return face.rectTransform;
        }

        internal static void Remove(RectTransform root)
        {
            if (!root)
                return;
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }

        internal void Hide() => Remove();

        internal void Remove()
        {
            RestoreDetail();
            foreach (var card in cards) card.CloseDetail();
            Remove(Root);
            var original = live;
            live = null;
            original?.Restore();
        }
    }

    internal sealed class PartyHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal Action Enter, Exit;
        public void OnPointerEnter(PointerEventData e) => Enter();
        public void OnPointerExit(PointerEventData e) => Exit();
        private void OnDisable() => Exit?.Invoke();
    }
}
