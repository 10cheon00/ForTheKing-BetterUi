using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine.UI;
using Category = ProficiencyBase.Category;
using Entry = EncounterSessionMC.FightOrderEntry;

namespace FtkUi
{
    [HarmonyPatch(typeof(uiToolTipGeneral), nameof(uiToolTipGeneral.GetToolTip))]
    internal static class StatusTooltip
    {
        // The game updates these on the character owner's client at the end of a world turn.
        private static readonly FieldInfo PoisonCounter = AccessTools.Field(typeof(CharacterStats), "m_PoisonTimeCounter");
        private static readonly PropertyInfo PoisonPeriod = AccessTools.Property(typeof(CharacterStats), "PoisonTimeRounds");

        [HarmonyPostfix]
        private static void AppendDuration(uiToolTipGeneral __instance, ref string __result)
        {
            if (string.IsNullOrEmpty(__result))
                return;

            var hud = __instance.GetComponentInParent<uiPlayerMainHud>();
            if (!hud || !hud.m_Cow || !hud.m_PlayerHudStatus)
                return;

            var icon = __instance.GetComponent<Image>();
            var player = hud.m_Cow;
            var stats = player.m_CharacterStats;
            if (!icon || !stats)
                return;

            var icons = hud.m_PlayerHudStatus;
            if (icon == icons.m_PoisonIcon1 || icon == icons.m_PoisonIcon2 || icon == icons.m_PoisonIcon3)
            {
                if (player.m_FTKPlayerID.IsLocal() && PoisonCounter?.GetValue(stats) is int elapsed &&
                    PoisonPeriod?.GetValue(stats, null) is int period)
                {
                    int turns = StatusDuration.PoisonTurns(stats.m_PoisonLvl, period, elapsed);
                    if (turns > 0)
                        __result += $" (해제까지 {turns}턴)";
                }
                return;
            }

            var dummy = player.m_CurrentDummy;
            if (!stats.m_IsInCombat || !dummy || dummy.m_SufferingProficiencies == null)
                return;

            var effects = dummy.m_SufferingProficiencies;
            var category = GetCategory(icons, icon);
            if (category == Category.Stunned && !effects.ContainsKey(category))
                category = Category.Dazed;
            if (category == Category.None || !effects.TryGetValue(category, out var effect) ||
                effect == null || !effect.m_Proficiency)
                return;

            var session = EncounterSessionMC.Instance;
            if (!session || session.m_CombatTimeElapsed > 0f)
                return;

            bool deathMark = category == Category.Death;
            var turnsLeft = CombatTurns(session.m_FightOrder, player.m_FTKPlayerID,
                effect.m_Proficiency.m_IsEndOnTurn, effect.m_Time, effect.m_FullTime, deathMark ? 1 : effect.m_Count);
            if (turnsLeft <= 0)
                return;

            __result += StatusDuration.Suffix(turnsLeft, session.m_FightOrder.Count, deathMark,
                stats.m_MySanctumID != GridEditor.FTK_sanctumStats.ID.None);
        }

        private static Category GetCategory(uiPlayerMainHudStatus icons, Image icon)
        {
            if (icon == icons.m_Entangled) return Category.Entangle;
            if (icon == icons.m_DeathMark) return Category.Death;
            if (icon == icons.m_Bleeding) return Category.Bleed;
            if (icon == icons.m_Burning) return Category.Fire;
            if (icon == icons.m_Frozen) return Category.Ice;
            if (icon == icons.m_Shocked) return Category.Lightning;
            if (icon == icons.m_Stunned) return Category.Stunned;
            if (icon == icons.m_Confused) return Category.Confuse;
            if (icon == icons.m_Scared) return Category.Scare;
            if (icon == icons.m_Acid) return Category.Acid;
            if (icon == icons.m_wet) return Category.Water;
            if (icon == icons.m_SpeedDown) return Category.Time;
            if (icon == icons.m_AttackDown) return Category.Attack;
            if (icon == icons.m_ArmorDown) return Category.Armor;
            if (icon == icons.m_ResistDown) return Category.Resist;
            if (icon == icons.m_EvadeDown) return Category.Evade;
            return Category.None;
        }

        private static int CombatTurns(List<Entry> order, FTKPlayerID owner, bool endsOnTurn,
            float remaining, float interval, int count)
        {
            return StatusDuration.CountTurns(order?.Count ?? 0, i => order[i]?.m_TTA ?? float.NaN,
                i => order[i].m_Pid == owner, endsOnTurn, remaining, interval, count);
        }
    }
}
