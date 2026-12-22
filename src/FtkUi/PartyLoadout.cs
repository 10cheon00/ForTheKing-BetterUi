using System.Collections.Generic;
using Item = GridEditor.FTK_itembase.ID;

namespace FtkUi
{
    // Keep the game containers separate. A consumable can be on the belt and in the bag.
    internal sealed class PartyLoadout
    {
        internal struct Stack
        {
            internal Item Id;
            internal int Count;
        }

        internal readonly List<Stack> Worn = new List<Stack>();
        internal readonly List<Stack> Belt = new List<Stack>();
        internal readonly List<Stack> Bag = new List<Stack>();

        internal void Read(PlayerInventory inventory)
        {
            Worn.Clear();
            Belt.Clear();
            Bag.Clear();
            Wear(inventory.m_ContainerHead);
            Wear(inventory.m_ContainerBody);
            Wear(inventory.m_ContainerFoot);
            Wear(inventory.m_ContainerRightHand);
            Wear(inventory.m_ContainerNeck);
            Wear(inventory.m_ContainerTrinket);
            Wear(inventory.m_ContainerLeftHand);
            Collect(inventory.m_ContainerBelt, Belt);
            Collect(inventory.m_ContainerBackpack, Bag);
        }

        private void Wear(ItemContainer slot)
        {
            Collect(slot, Worn, true);
        }

        private static void Collect(ItemContainer slot, List<Stack> result, bool single = false)
        {
            if (slot?.m_ItemCounts != null)
            {
                foreach (var pair in slot.m_ItemCounts)
                {
                    if (pair.Key == Item.None || pair.Value <= 0)
                        continue;
                    result.Add(new Stack { Id = pair.Key, Count = pair.Value });
                    if (single)
                        return;
                }
            }
            if (single)
                result.Add(new Stack { Id = Item.None });
        }

        internal bool SameEquipment(PartyLoadout other) => Equal(Worn, other.Worn);
        internal bool Same(PartyLoadout other) =>
            SameEquipment(other) && Equal(Belt, other.Belt) && Equal(Bag, other.Bag);

        private static bool Equal(List<Stack> a, List<Stack> b)
        {
            if (a.Count != b.Count)
                return false;
            for (int i = 0; i < a.Count; i++)
                if (a[i].Id != b[i].Id || a[i].Count != b[i].Count)
                    return false;
            return true;
        }
    }
}
