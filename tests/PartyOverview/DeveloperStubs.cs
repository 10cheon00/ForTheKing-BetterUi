using UnityEngine;

class uiBattleButton : UnityEngine.Object
{
    internal enum BattleButtonType { flee, shieldtaunt, attack, attackcrit, proficiency, equipweapon, partyheal, reload, revive }
    public uiBattleButton m_Button => this;
}
class uiBattleStanceButtons : UnityEngine.Object
{
    public bool m_Initialized;
    public CharacterOverworld CombatCow;
    public uiBattleButton m_CombatActionProfile = new();
}
class EncounterSession : UnityEngine.Object
{
    public static EncounterSession Instance = new();
    public bool m_IsInCombat;
}

namespace FtkUi
{
    static class GameSpeed { public static bool Active => true; }
    class DeveloperPanel
    {
        public Font Font { get; }
        public DeveloperPanel(RectTransform canvas, Font font) => Font = font;
        public void Refresh() { }
        public void Remove() { }
    }
    class BattleWatchPanel
    {
        public static BattleChoice Last;
        public RectTransform Root = new();
        public BattleWatchPanel(RectTransform parent, Font font, bool mirror) { }
        public void Render(uiBattleStanceButtons buttons, CharacterOverworld player, EncounterSession session,
            BattleChoice choice, string sampleEnemy = null, bool local = false) => Last = choice;
        public void Hide() => Last = default;
        public void Remove() => Hide();
    }
    static class BattleSpectator
    {
        public static BattleChoice ReadChoice(uiBattleStanceButtons buttons, CharacterOverworld player,
            uiBattleButton selected, UnityEngine.Object actor) =>
            selected ? new BattleChoice { Action = WatchAction.Attack } : BattleChoice.Choosing;
    }
}
