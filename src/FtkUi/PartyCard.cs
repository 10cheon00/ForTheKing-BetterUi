using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FtkUi
{
    internal sealed class PartyCard
    {
        private static readonly System.Reflection.FieldInfo CurrentItem =
            AccessTools.Field(typeof(uiPlayerInventory), "m_CurrentItem");
        private uiItemIcon hovered;
        private readonly uiPlayerInventory view;
        private readonly PartySanctum sanctum = new PartySanctum();
        private readonly Transform[] headerControls;
        private readonly bool[] restoreControls;
        private readonly PartyPreview preview;
        private readonly RectTransform toggle;
        private readonly GameObject infoIcon, bagIcon;
        private readonly uiToolTipGeneral toggleTip;
        private PartyLoadout previous, current = new PartyLoadout();
        private readonly Vector3 position, scale;
        internal readonly CharacterOverworld Player;
        internal readonly bool Live;

        internal PartyCard(PartyOverviewPanel panel, uiPlayerInventory source, CharacterOverworld player, int index, bool live)
        {
            Player = player;
            Live = live;
            if (live)
            {
                view = source;
                position = view.transform.localPosition;
                scale = view.transform.localScale;
            }
            else
            {
                // Awake builds the category lists. Never open a copy through ShowCharacterInventory,
                // which takes global input focus and registers inventory callbacks.
                var holder = PartyOverviewPanel.Rect(panel.Root, "Inventory copy", 0, 0, 0, 0);
                holder.anchorMax = Vector2.one;
                holder.anchorMin = holder.offsetMin = holder.offsetMax = Vector2.zero;
                holder.gameObject.SetActive(false);
                view = Object.Instantiate(source, holder, false);
                view.enabled = false;
                view.m_IsShowing = false;
                CurrentItem.SetValue(view, null);
                view.m_InventoryOwner = player;
                view.m_InventoryRoot.gameObject.SetActive(true);
                view.m_StatsRoot.gameObject.SetActive(false);
                var bag = view.m_BackpackUIContainer;
                foreach (var icon in bag.GetComponentsInChildren<uiItemIcon>(true))
                    icon.gameObject.SetActive(false);
                bag.m_ItemTarget.gameObject.SetActive(true);
                view.gameObject.SetActive(true);
                holder.gameObject.SetActive(true);
                view.m_CanvasGroup.alpha = 1;
                view.m_CanvasGroup.interactable = true;
                view.m_CanvasGroup.blocksRaycasts = true;
                preview = PartyPreview.Create(view.m_PaperDoll, index);
                bag.m_uiPlayerInventory = view;
                Bind(bag);
                view.m_CurrentCatageory = uiPlayerInventory.BackpackCatagory.All;
                foreach (var filter in view.m_FilterButtons)
                {
                    var category = filter.m_Category;
                    filter.gameObject.AddComponent<PartyFilter>().SelectCategory = () =>
                    {
                        view.m_CurrentCatageory = category;
                        SwitchCategory();
                    };
                }
            }
            var nameplate = view.m_playerNameDisplay.transform.parent;
            headerControls = new[]
            {
                nameplate.Find("leftCycleButton"),
                nameplate.Find("rightCycleButton"),
                view.transform.Find(PartyOverviewPanel.ClosePath)
            };
            restoreControls = new bool[headerControls.Length];
            toggle = panel.Button(panel.Root, null, 0, 0, 36, 36, Toggle);
            toggle.name = "Party information";
            toggle.pivot = new Vector2(.5f, .5f);
            var gold = PartyOverviewPanel.Gold;
            var dark = PartyOverviewPanel.Ink;
            toggle.GetComponent<Image>().color = Live ? gold : PartyOverviewPanel.Brass;
            PartyOverviewPanel.Box(toggle, "Inset", 1, 1, 34, 34, dark);
            infoIcon = PartyOverviewPanel.Rect(toggle, "Skills", 0, 0, 36, 36).gameObject;
            for (int i = 0; i < 3; i++)
            {
                PartyOverviewPanel.Box(infoIcon.transform, "Bullet", 7, 9 + i * 7, 4, 4, gold);
                PartyOverviewPanel.Box(infoIcon.transform, "Line", 14, 9 + i * 7, 15, 4, gold);
            }
            bagIcon = PartyOverviewPanel.Rect(toggle, "Backpack", 0, 0, 36, 36).gameObject;
            PartyOverviewPanel.Box(bagIcon.transform, "Handle", 13, 5, 10, 6, gold);
            PartyOverviewPanel.Box(bagIcon.transform, "Grip", 15, 7, 6, 3, dark);
            PartyOverviewPanel.Box(bagIcon.transform, "Bag", 8, 10, 20, 19, gold);
            PartyOverviewPanel.Box(bagIcon.transform, "Flap", 8, 17, 20, 2, dark);
            PartyOverviewPanel.Box(bagIcon.transform, "Buckle", 16, 16, 4, 6, dark);
            toggleTip = toggle.gameObject.AddComponent<uiToolTipGeneral>();
            // The native tooltip grows upward from its bottom edge. Anchor below
            // the entire button instead of centering its frame on the cursor.
            toggleTip.m_IsFollowHoriz = true;
            toggleTip.m_ToolTipOffset = new Vector2(0, -112);
            UpdateIcon(false);
        }

        private void UpdateIcon(bool stats)
        {
            infoIcon.SetActive(!stats);
            bagIcon.SetActive(stats);
            toggleTip.SetToolTipInfo(stats ? "장비와 소지품" : "능력치와 스킬",
                Live ? "내 턴" : "열람 전용", true);
        }

        internal void Open() => Player.m_UIPlayMainHud.OnInventoryToggle();
        internal bool OwnsDetail(Transform owner) => view && owner == view.transform;

        internal void CheckDetail(uiInventoryItemDisplay detail, Transform hit)
        {
            var icon = Live ? (uiItemIcon)CurrentItem.GetValue(view) : hovered;
            bool controller = Live && FTKHub.Instance && FTKHub.Instance.IsAllController();
            if (!PartyItemPopup.Refresh(detail, icon, hit, controller)) hovered = null;
        }

        internal void CloseDetail()
        {
            hovered = null;
            if (!FTKUI.Instance) return;
            var detail = FTKUI.Instance.m_ItemCardDisplay;
            if (detail && detail.gameObject.activeSelf && OwnsDetail(detail.m_LastOwner))
                detail.CloseImmediately(false);
        }

        internal bool Valid => Player && view && (!Live || (view.m_IsShowing &&
            view.m_InventoryOwner == Player && Player.IsOwner && Player.m_CharacterStats.m_IsMyTurn));

        private void Toggle()
        {
            if (!Valid) return;
            CloseDetail();
            bool stats = !view.m_StatsRoot.gameObject.activeSelf;
            if (Live)
            {
                if (stats) view.ShowStats(Player, false);
                else view.ShowCharacterInventory(Player, false);
                return;
            }
            view.m_InventoryRoot.gameObject.SetActive(!stats);
            view.m_StatsRoot.gameObject.SetActive(stats);
            view.UpdateStatsText();
            if (stats) view.m_PlayerStats.UpdateDisplay(Player);
            else preview.Character(Player, true);
            Protect();
        }

        private void Bind(uiPlayerItemContainerBase container)
        {
            container.m_CharacterOverworld = Player;
            container.m_IsUseInMenu = container.m_IsLeftClickToUse = container.m_IsRightClickMenu = false;
        }

        private void Equip(uiInventory1ItemContainer slot, ItemContainer items)
        {
            Bind(slot);
            slot.m_uiPlayerInventory = view;
            slot.SetOneItemUI(items);
        }

        private void SwitchCategory()
        {
            // The public setter also changes the player's saved category.
            AccessTools.Method(typeof(uiPlayerInventory), "SwitchBackpackCatagory").Invoke(view, null);
        }

        internal void Sync()
        {
            if (Live) return;
            view.UpdateStatsText();
            view.UpdateStatusIcons();
            sanctum.Refresh(view.m_SanctumToolTip, Player.m_CharacterStats);
            var inventory = Player.m_PlayerInventory;
            current.Read(inventory);
            preview.Character(Player, previous == null || !previous.SameEquipment(current));
            if (previous != null && previous.Same(current)) return;
            Equip(view.m_HelmetUIContainer, inventory.m_ContainerHead);
            Equip(view.m_ArmourUIContainer, inventory.m_ContainerBody);
            Equip(view.m_BootUIContainer, inventory.m_ContainerFoot);
            Equip(view.m_RightHandUIContainer, inventory.m_ContainerRightHand);
            Equip(view.m_LeftHandUIContainer, inventory.m_ContainerLeftHand);
            Equip(view.m_TrinketUIContainer, inventory.m_ContainerTrinket);
            Equip(view.m_NecklaceUIContainer, inventory.m_ContainerNeck);
            AccessTools.Method(typeof(uiPlayerInventory), "UpdateBackpackUI").Invoke(view, null);
            SwitchCategory();
            Protect();
            var old = previous;
            previous = current;
            current = old ?? new PartyLoadout();
        }

        private void Protect()
        {
            // Generated rows include both Unity and FTK input handlers. Keep scrolling,
            // local filters and inspection, without forwarding clicks to any native row.
            foreach (var b in view.GetComponentsInChildren<MonoBehaviour>(true))
                if (b is FTKInputFocus || b is FTKSelectable || b is Button || b is EventTrigger)
                    b.enabled = false;
            foreach (var icon in view.GetComponentsInChildren<uiItemIcon>(true))
            {
                if (icon.GetComponent<PartyHover>()) continue;
                var hover = icon.gameObject.AddComponent<PartyHover>();
                hover.Enter = () =>
                {
                    if (!icon || !Valid || icon.m_ItemName == GridEditor.FTK_itembase.ID.None) return;
                    hovered = icon;
                    icon.SetHighLight(true);
                    FTKUI.Instance.m_ItemCardDisplay.Show(icon.m_ItemName, view.transform, Player,
                        uiItemDetail.Mode.Inventory, null, true, 0, null, !PartyItemPopup.Equipped(icon), false);
                };
                hover.Exit = () =>
                {
                    if (icon) icon.SetHighLight(false);
                    if (ReferenceEquals(hovered, icon)) CloseDetail();
                };
            }
        }

        internal void Layout(RectTransform canvas, float x, float width)
        {
            // The native inventory can re-enable the cyclers when switching tabs.
            for (int i = 0; i < headerControls.Length; i++)
            {
                var control = headerControls[i];
                if (!control || !control.gameObject.activeSelf) continue;
                restoreControls[i] = true;
                control.gameObject.SetActive(false);
            }
            var header = view.m_HeaderBG.rectTransform;
            float w = header.rect.width;
            if (w < 1) return;
            var t = view.transform;
            t.localScale = Vector3.one * (width / w * canvas.lossyScale.x / t.parent.lossyScale.x);
            var top = header.TransformPoint(new Vector3(header.rect.center.x, header.rect.yMax));
            t.position += canvas.TransformPoint(new Vector3(canvas.rect.xMin + x, canvas.rect.yMax - 78)) - top;
            // The live inventory renders above the party canvas. Attach only after
            // cloning it, so other players never inherit the live button.
            if (Live && toggle.parent != t) toggle.SetParent(t, false);
            toggle.position = header.TransformPoint(new Vector3(header.rect.xMax - w * .085f, header.rect.yMax));
            toggle.localScale = Vector3.one * (width * .06f / 36f * canvas.lossyScale.x / toggle.parent.lossyScale.x);
            bool stats = view.m_StatsRoot.gameObject.activeSelf;
            if (bagIcon.activeSelf != stats) UpdateIcon(stats);
        }

        internal void Restore()
        {
            if (!Live || !view) return;
            for (int i = 0; i < headerControls.Length; i++)
                if (restoreControls[i] && headerControls[i])
                    headerControls[i].gameObject.SetActive(true);
            PartyOverviewPanel.Remove(toggle);
            view.transform.localPosition = position;
            view.transform.localScale = scale;
            if (view.m_IsShowing && view.m_InventoryOwner == Player)
            {
                view.OnClose();
                // During the opening animation OnClose returns before doing any cleanup.
                if (view.m_IsShowing) view.CloseInventory();
            }
        }
    }

    internal sealed class PartyFilter : MonoBehaviour, IPointerClickHandler
    {
        internal System.Action SelectCategory;
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) SelectCategory();
        }
    }
}
