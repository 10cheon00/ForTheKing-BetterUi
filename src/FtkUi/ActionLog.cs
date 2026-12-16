using GridEditor;
using HarmonyLib;
using SlotType = SlotSystemBase.SlotType;
using Output = uiSlotLegend.SlotOutput;
using Skill = GridEditor.FTK_proficiencyTable.ID;
using Ability = GridEditor.FTK_characterSkill.ID;

namespace FtkUi
{
    internal static partial class CombatLog
    {
        private sealed class PendingRoll
        {
            internal SlotSystemBase Source;
            internal CharacterOverworld Player;
            internal CharacterDummy Actor;
            internal SlotType Type;
            internal SlotRoll Roll;
            internal string Action;
        }

        private static PendingRoll combatRoll, dungeonRoll, eventRoll;
        private static readonly System.Reflection.MethodInfo GetRollActor =
            AccessTools.Method(typeof(SlotControl), "GetDummy");

        private static bool InGame => game && !game.m_GameAborted;

        private static void ClearRolls()
        {
            combatRoll = dungeonRoll = eventRoll = null;
        }

        // DisplaySlots receives the final RPC values on each client, before the
        // animation. Keep them private until the corresponding action resolves.
        [HarmonyPrefix, HarmonyPatch(typeof(SlotControl), "DisplaySlots")]
        private static void CaptureSlots(SlotControl __instance, CharacterOverworld _cow, string[] _slotResults,
            string _goodSlot, int _slotSuccess, SlotType _slotType, int _spentFocus, Skill _prof)
        {
            if (!InGame || !_cow || _slotType == SlotType.action || _slotType == SlotType.none)
                return;
            var roll = SlotRoll.Capture(_slotResults, _slotSuccess, _spentFocus, _goodSlot);
            if (roll == null)
                return;

            var pending = new PendingRoll { Source = __instance, Player = _cow, Type = _slotType, Roll = roll };
            switch (_slotType)
            {
                case SlotType.attack:
                case SlotType.flee:
                case SlotType.shieldtaunt:
                    if (!history.Active)
                        return;
                    // Enemy rolls use the controlling player's COW as well.
                    pending.Actor = __instance == FTKUI.Instance.m_PlayerSlots ? _cow.m_CurrentDummy :
                        GetRollActor?.Invoke(__instance, new object[] { _cow }) as CharacterDummy;
                    pending.Action = _slotType == SlotType.attack ? SkillName(_prof, "공격") :
                        _slotType == SlotType.flee ? "도주" : "방패 도발";
                    combatRoll = pending;
                    break;
                case SlotType.doorbash:
                case SlotType.trapdisarm:
                case SlotType.trapproceed:
                case SlotType.dungeonminiencounter:
                    pending.Action = _slotType switch
                    {
                        SlotType.doorbash => "문 부수기",
                        SlotType.trapdisarm => "함정 해제",
                        SlotType.trapproceed => "함정 통과",
                        _ => "던전 이벤트"
                    };
                    dungeonRoll = pending;
                    break;
            }
        }

        private static SlotRoll TakeRoll(CharacterDummy actor, SlotType type)
        {
            if (!actor || combatRoll == null || combatRoll.Actor != actor || combatRoll.Type != type)
                return null;
            var roll = combatRoll.Roll;
            combatRoll = null;
            return roll;
        }

        // Some support actions have no RespondToHit callback.
        private static void FinishUnusedRoll()
        {
            var pending = combatRoll;
            combatRoll = null;
            if (history.Active && pending != null && pending.Actor)
                history.Action(Name(pending.Actor), pending.Action, null, pending.Roll);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(SlotControl), nameof(SlotControl.CalculateShieldTaunt))]
        private static void Taunt(SlotControl __instance, bool _successful)
        {
            if (!history.Active || combatRoll == null || combatRoll.Source != __instance ||
                combatRoll.Type != SlotType.shieldtaunt)
                return;
            var pending = combatRoll;
            combatRoll = null;
            history.Action(Name(pending.Actor), pending.Action, _successful ? "도발 성공" : "도발 실패", pending.Roll);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(uiEncounterSlots), nameof(uiEncounterSlots.DisplaySlots))]
        private static void CaptureEvent(uiEncounterSlots __instance, CharacterOverworld _cow,
            FTK_slotOutput.ID _slotOutputID, string[] _results, int _slotSuccess, int _spentFocus)
        {
            eventRoll = null;
            if (!InGame || !_cow)
                return;
            var owner = __instance.m_Owner;
            var title = owner && owner.m_PoiName ? owner.m_PoiName.text : null;
            var stat = _cow.GetPOI() is MiniEncounter encounter ? encounter.m_SkillRoll.ToString() :
                FTK_slotOutputDB.Get(_slotOutputID)?.m_TestSkill.ToString();
            eventRoll = new PendingRoll
            {
                Source = __instance, Player = _cow, Action = string.IsNullOrEmpty(title) ? "이벤트 판정" : title,
                Roll = SlotRoll.Capture(_results, _slotSuccess, _spentFocus, stat)
            };
        }

        [HarmonyPrefix, HarmonyPatch(typeof(SlotSystemBase), nameof(SlotSystemBase.ApplyQuickSlotOutputMeaning))]
        private static void EventResult(SlotSystemBase __instance, CharacterOverworld _cow, Output _output)
        {
            if (eventRoll == null || eventRoll.Source != __instance || eventRoll.Player != _cow)
                return;
            var pending = eventRoll;
            eventRoll = null;
            RecordCheck(pending, _output);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(SlotControl), "SendVoteSlotOutput")]
        private static void DungeonResult(SlotControl __instance, SlotType _type, Output _slotOutput)
        {
            if (dungeonRoll == null || dungeonRoll.Source != __instance || dungeonRoll.Type != _type)
                return;
            var pending = dungeonRoll;
            dungeonRoll = null;
            RecordCheck(pending, _slotOutput);
        }

        private static void RecordCheck(PendingRoll pending, Output output)
        {
            if (!InGame || !pending.Player || pending.Roll == null)
                return;
            string result = output != null && output.m_Meaning != FTK_slotOutputMeaning.ID.None
                ? output.GetDisplayName(true) : null;
            history.Action(AllyName(pending.Player.m_CharacterStats), pending.Action, result, pending.Roll);
        }

        // Listen to committed actions, not the HUD, inventory selection or balance changes.
        [HarmonyPostfix, HarmonyPatch(typeof(CharacterOverworld), nameof(CharacterOverworld.PlayCharacterAbilityEventRPC))]
        private static void WorldAbility(CharacterOverworld __instance, Ability _skill)
        {
            if (InGame && _skill is Ability.FindHerb or Ability.FindTreasure or Ability.Refocus or
                Ability.Entertain or Ability.Inspire or Ability.MimicWhisper)
                RecordAbility(AllyName(__instance.m_CharacterStats), _skill);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(CharacterDummy), nameof(CharacterDummy.PlayCharacterAbilityEventRPC))]
        private static void CombatAbility(CharacterDummy __instance, Ability _skill)
        {
            if (history.Active && _skill is not (Ability.None or Ability.ShieldTaunt or Ability.PartyHeal or Ability.CriticalStrike))
                RecordAbility(Name(__instance), _skill);
        }

        private static void RecordAbility(CombatHistory.Fighter actor, Ability skill)
        {
            var key = FTK_characterSkillDB.Get(skill)?.m_HudDisplay;
            if (!string.IsNullOrEmpty(key))
                history.Action(actor, FTKHub.Localized<Google2u.TextMisc>(key));
        }

        [HarmonyPrefix, HarmonyPatch(typeof(EncounterSession), nameof(EncounterSession.CombatPartyHeal))]
        private static void PartyHeal(FTKPlayerID _playerSource, string _hud, int _healFor, int _focusGain)
        {
            if (!InGame || (_healFor <= 0 && _focusGain <= 0))
                return;
            var cow = FTKHub.Instance.GetCharacterOverworldByFID(_playerSource);
            if (cow)
                history.Action(AllyName(cow.m_CharacterStats), string.IsNullOrEmpty(_hud) ? "파티 회복" : _hud);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(CharacterOverworld), nameof(CharacterOverworld.CharacterUseItemRPC))]
        private static void UseItem(CharacterOverworld __instance, FTK_itembase.ID _item)
        {
            if (!InGame)
                return;
            var item = FTK_itemsDB.GetDB().GetEntry(_item)?.GetLocalizedName();
            if (!string.IsNullOrEmpty(item))
                history.Action(AllyName(__instance.m_CharacterStats), item + " 사용");
        }

        [HarmonyPostfix, HarmonyPatch(typeof(SanctumManager), nameof(SanctumManager.ClaimSanctumRPC))]
        private static void Devote(SanctumManager __instance, FTK_sanctumStats.ID _id, FTKPlayerID _player, bool _isClaim)
        {
            if (!InGame || !_isClaim)
                return;
            var cow = FTKHub.Instance.GetCharacterOverworldByFID(_player);
            var shrine = __instance.GetSanctumByID(_id);
            if (cow)
                history.Action(AllyName(cow.m_CharacterStats), shrine ? shrine.GetPOIDisplayValue() + " 봉헌" : "성소 봉헌");
        }

        [HarmonyPostfix, HarmonyPatch(typeof(CharacterOverworld), nameof(CharacterOverworld.RespawnRPC))]
        private static void Revive(CharacterOverworld __instance, CharacterOverworld.ResurrectionType _type)
        {
            if (InGame && _type != CharacterOverworld.ResurrectionType.Town)
                history.Action(AllyName(__instance.m_CharacterStats), "부활");
        }

        [HarmonyPostfix, HarmonyPatch(typeof(QuestLogicBase), nameof(QuestLogicBase.OnCompleteQuest))]
        private static void CompleteQuest(QuestLogicBase __instance)
        {
            if (!InGame || !__instance.m_IsCompleted || string.IsNullOrEmpty(__instance.m_OneLineDesc))
                return;
            string description = __instance.GetLocalizedOneLineDesc();
            if (!string.IsNullOrEmpty(description))
                history.Quest(description);
        }
    }
}
