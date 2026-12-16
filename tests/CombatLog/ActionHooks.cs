using System;
using System.Linq;
using GridEditor;
using SlotType = SlotSystemBase.SlotType;

namespace FtkUi
{
    // Drive the same capture and resolution callbacks the mod uses, without Unity.
    internal static partial class CombatLog
    {
        private static readonly CombatHistory history = new();
        private static readonly GameLogic game = new();
        private static CombatHistory.Fighter AllyName(CharacterStats _) => CombatHistory.Fighter.Ally("학자");
        private static CombatHistory.Fighter Name(CharacterDummy _) => AllyName(null);
        private static string SkillName(FTK_proficiencyTable.ID _, string fallback) => fallback;

        internal static void CheckActions(Action<bool, string> check)
        {
            var player = FTKHub.Instance.Player;
            var slots = FTKUI.Instance.m_PlayerSlots;
            var values = new[] { "Strength", "miss", "Strength" };
            void Start(SlotType type) => CaptureSlots(slots, player, values, "Strength", 2, type, 0, default);
            var outcome = new uiSlotLegend.SlotOutput();
            Start(SlotType.action);
            WorldAbility(player, FTK_characterSkill.ID.EnergyBoost);
            check(history.Revision == 0 && combatRoll == null && dungeonRoll == null, "이동과 이동력 효과 제외");
            Start(SlotType.trapdisarm);
            DungeonResult(slots, SlotType.doorbash, outcome);
            check(history.Revision == 0, "다른 판정 결과와 섞지 않음");
            DungeonResult(slots, SlotType.trapdisarm, outcome);
            DungeonResult(slots, SlotType.trapdisarm, outcome);
            check(history.Revision == 1 && history.Entries.Last().Heading.Contains("함정 해제"), "함정 결과는 한 번만 기록");
            var world = new uiEncounterSlots();
            CaptureEvent(world, player, default, values, 2, 1);
            EventResult(world, new CharacterOverworld(), outcome);
            check(history.Revision == 1, "월드맵 결과 확정 전과 다른 캐릭터의 판정은 제외");
            EventResult(world, player, outcome);
            var entry = history.Entries.Last();
            check(history.Revision == 2 && entry.Heading.Contains("우물") && entry.Roll.Icon(0) == "Strength" &&
                entry.Result.Contains("2/3 성공") && entry.Result.Contains("보상"), "기본값 대신 이벤트의 실제 능력치와 보상 표시");
            UseItem(player, default);
            check(history.Entries.Last().Heading.Contains("약초 사용"), "전투 밖 소모품 사용");
            game.m_GameAborted = true;
            UseItem(player, default);
            check(history.Revision == 3, "세션 종료 후 무시");
            game.m_GameAborted = false;
            history.Begin(true);
            Start(SlotType.attack);
            check(TakeRoll(new CharacterDummy(), SlotType.attack) == null &&
                TakeRoll(player.m_CurrentDummy, SlotType.flee) == null, "반격과 다른 종류의 행동에 판정 전달 방지");
            check(TakeRoll(player.m_CurrentDummy, SlotType.attack)?.Summary == "2/3 성공" &&
                TakeRoll(player.m_CurrentDummy, SlotType.attack) == null, "광역 공격의 굴림을 한 번만 표시");
            Start(SlotType.shieldtaunt);
            Taunt(slots, false);
            check(history.Entries.Last().Result.Contains("도발 실패") && combatRoll == null, "방패 도발 실패");
            Start(SlotType.attack);
            FinishUnusedRoll();
            check(history.Entries.Last().Roll != null && combatRoll == null, "피격 콜백 없는 기술의 굴림 보존");
            Start(SlotType.flee);
            ClearRolls();
            check(TakeRoll(player.m_CurrentDummy, SlotType.flee) == null, "이전 전투의 결과 제거");
        }
    }
}

namespace HarmonyLib
{
    internal class HarmonyPrefix : Attribute { }
    internal class HarmonyPostfix : Attribute { }
    internal class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) { } }
    internal static class AccessTools
    {
        public static System.Reflection.MethodInfo Method(Type t, string name) => t.GetMethod(name);
    }
}

internal class GameObjectStub { public static implicit operator bool(GameObjectStub obj) => obj != null; }
internal class GameLogic : GameObjectStub { public bool m_GameAborted; }
internal class FTKPlayerID { }
internal class CharacterStats { }
internal class CharacterOverworld : GameObjectStub
{
    public enum ResurrectionType { Town }
    public CharacterDummy m_CurrentDummy = new();
    public CharacterStats m_CharacterStats = new();
    public MiniEncounter GetPOI() => new();
    public void CharacterUseItemRPC() { }
    public void PlayCharacterAbilityEventRPC() { }
    public void RespawnRPC() { }
}
internal class FTKHub
{
    public static FTKHub Instance = new();
    public CharacterOverworld Player = new();
    public CharacterOverworld GetCharacterOverworldByFID(FTKPlayerID id) => Player;
    public static string Localized<T>(string key) => key;
}
internal class FTKUI { public static FTKUI Instance = new(); public SlotControl m_PlayerSlots = new(); }
internal class SlotSystemBase : GameObjectStub
{
    public enum SlotType { none, action, attack, flee, shieldtaunt, doorbash, trapdisarm, trapproceed, dungeonminiencounter }
    public void ApplyQuickSlotOutputMeaning() { }
}
internal class SlotControl : SlotSystemBase { public void CalculateShieldTaunt() { } }
internal class MiniEncounter { public string m_SkillRoll = "Strength"; }
internal class uiEncounterSlots : SlotSystemBase
{
    public uiEncounterSlots m_Owner => this;
    public uiEncounterSlots m_PoiName => this;
    public string text => "우물";
    public void DisplaySlots() { }
}
internal class uiSlotLegend
{
    public class SlotOutput
    {
        public FTK_slotOutputMeaning.ID m_Meaning = FTK_slotOutputMeaning.ID.Reward;
        public string GetDisplayName(bool resolved) => "보상";
    }
}
internal class EncounterSession { public void CombatPartyHeal() { } }
internal class SanctumManager : GameObjectStub
{
    public void ClaimSanctumRPC() { }
    public SanctumManager GetSanctumByID(FTK_sanctumStats.ID id) => this;
    public string GetPOIDisplayValue() => "성소";
}
internal class QuestLogicBase
{
    public bool m_IsCompleted => true;
    public string m_OneLineDesc => "완료";
    public void OnCompleteQuest() { }
    public string GetLocalizedOneLineDesc() => m_OneLineDesc;
}
namespace Google2u { internal class TextMisc { } }
namespace GridEditor
{
    internal class FTK_proficiencyTable { public enum ID { None } }
    internal class FTK_sanctumStats { public enum ID { None } }
    internal class FTK_itembase { public enum ID { Herb } }
    internal class FTK_slotOutput { public enum ID { None } }
    internal class FTK_slotOutputMeaning { public enum ID { None, Reward } }
    internal class FTK_slotOutputDB
    {
        public static FTK_slotOutputDB Get(FTK_slotOutput.ID id) => new();
        public string m_TestSkill => "Awareness";
    }
    internal class FTK_itemsDB
    {
        public static FTK_itemsDB GetDB() => new();
        public FTK_itemsDB GetEntry(FTK_itembase.ID id) => this;
        public string GetLocalizedName() => "약초";
    }
    internal class FTK_characterSkill
    {
        public enum ID { None, EnergyBoost, FindHerb, FindTreasure, Refocus, Entertain, Inspire, MimicWhisper, ShieldTaunt, PartyHeal, CriticalStrike }
    }
    internal class FTK_characterSkillDB
    {
        public string m_HudDisplay => "격려";
        public static FTK_characterSkillDB Get(FTK_characterSkill.ID id) => new();
    }
}
