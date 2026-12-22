using GridEditor;

namespace FtkUi
{
    // Read-only copies skip ShowCharacterInventory, which normally fills the
    // tooltip separately from UpdateStatusIcons. Cache per character, not per bag.
    internal sealed class PartySanctum
    {
        private FTK_sanctumStats.ID? previous;
        private bool wasGrand;

        internal void Refresh(uiToolTipGeneral tip, CharacterStats stats)
        {
            if (!tip) return;
            var id = stats.m_MySanctumID;
            if (id == FTK_sanctumStats.ID.None)
            {
                if (previous != id) tip.SetToolTipInfo("", "", true);
                previous = id;
                return;
            }

            var shrine = stats.m_DevotedSanctum;
            var manager = GameLogic.Instance ? GameLogic.Instance.m_SanctumManager : null;
            bool grand = shrine ? shrine.m_Grand : manager != null && manager.GetDungeonSanctumIsGrand(id);
            if (previous == id && wasGrand == grand) return;

            var name = MiniHexSanctum.GetSanctumPOIDisplayValue(id, grand);
            var effect = FTK_characterModifierDB.Get(MiniHexSanctum.GetSanctumModifierID(id, grand));
            tip.SetToolTipInfo(name, effect == null ? "" : CharacterSkills.GetModDisplay(effect, false), true);
            previous = id;
            wasGrand = grand;
        }
    }
}
