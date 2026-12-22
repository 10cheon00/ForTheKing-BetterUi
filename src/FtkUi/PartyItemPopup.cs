using System;
using UnityEngine;

namespace FtkUi
{
    internal readonly struct PartyItemLayout
    {
        internal readonly float DetailX, EquippedX, Scale;

        internal PartyItemLayout(float screen, float center, float cardWidth, float main, float equipped, float pointerX)
        {
            const float margin = 12, gap = 10;
            float spacing = equipped > 0 ? gap : 0;
            // Pick a side once per column, independent of the item and cursor.
            // Allow subpixel rounding when the middle column is centered.
            bool onRight = center <= screen / 2 + .01f;
            // A single full-width inventory may leave no space on its right.
            if (cardWidth > screen / 2 && pointerX > screen * .75f)
                onRight = false;
            float room = (onRight ? screen - pointerX : pointerX) - 2 * margin - spacing;
            Scale = Math.Min(1f, room / (main + equipped));
            main *= Scale;
            equipped *= Scale;
            float total = main + spacing + equipped;
            float left = center - cardWidth / 2 - margin;
            float right = center + cardWidth / 2 + margin;
            if (onRight)
            {
                float start = Math.Min(right, screen - margin - total);
                DetailX = start + main / 2;
                EquippedX = start + main + spacing + equipped / 2;
            }
            else
            {
                float end = Math.Max(left, margin + total);
                DetailX = end - main / 2;
                EquippedX = end - main - spacing - equipped / 2;
            }
        }
    }

    internal static class PartyItemPopup
    {
        // Test the slot, not the item ID. The backpack can contain another copy.
        internal static bool Equipped(uiItemIcon icon) =>
            icon.GetUIContainer() is uiInventory1ItemContainer ||
            icon.GetComponentInParent<uiInventory1ItemContainer>();

        internal static bool Refresh(uiInventoryItemDisplay detail, uiItemIcon icon, Transform hit, bool controller)
        {
            if (!icon || !icon.gameObject.activeInHierarchy || icon.m_ItemName != detail.GetCurrentItemID() ||
                (!controller && (!hit || !hit.IsChildOf(icon.transform))))
            {
                if (icon) icon.SetHighLight(false);
                detail.CloseImmediately(false);
                return false;
            }
            // Native selection always requests comparison, even for worn gear.
            if (detail.m_EquippedItem && detail.m_EquippedItem.gameObject.activeSelf && Equipped(icon))
                detail.m_EquippedItem.Hide();
            return true;
        }
    }
}
