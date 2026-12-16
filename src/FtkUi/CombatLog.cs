using GridEditor;
using HarmonyLib;
using UnityEngine;
using Skill = GridEditor.FTK_proficiencyTable.ID;
using Fighter = FtkUi.CombatHistory.Fighter;

namespace FtkUi
{
    [HarmonyPatch]
    internal static partial class CombatLog
    {
        private static CombatHistory history = new CombatHistory();
        private static CombatLogPanel panel;
        private static GameLogic game;

        [HarmonyPostfix, HarmonyPatch(typeof(FTKHub), nameof(FTKHub.EnterFahrul))]
        private static void Start()
        {
            Stop();
            game = GameLogic.Instance;
        }

        internal static void Stop()
        {
            ClearRolls();
            panel?.Remove();
            panel = null;
            history = new CombatHistory();
            game = null;
        }

        internal static void Refresh()
        {
            if (!game || game.m_GameAborted)
            {
                if (panel != null)
                    Stop();
                return;
            }
            var ui = FTKUI.Instance;
            var hud = uiGameTrackerHUD.Instance;
            if (!ui || !ui.m_MainCanvas || !hud || !hud.m_CurrentDay || !hud.m_CurrentDay.font)
                return;
            if (panel == null || !panel.Root || panel.Root.parent != ui.m_MainCanvas)
            {
                panel?.Remove();
                panel = new CombatLogPanel(ui.m_MainCanvas, hud.m_CurrentDay.font);
            }
            panel.Refresh(history);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(FTKInput), "Update")]
        private static void IgnoreLogClick(FTKInput __instance)
        {
            if (panel != null && Input.GetMouseButtonDown(0) && panel.ContainsPointer())
                __instance.ResetLeftClick();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(EncounterSession), nameof(EncounterSession.StartEncounterSession_Actual))]
        private static void Begin(EncounterSession __instance)
        {
            ClearRolls();
            history.Begin(__instance.m_IsInCombat);
        }

        [HarmonyPostfix, HarmonyPatch(typeof(EncounterSession), nameof(EncounterSession.StartNextEncounter_Actual))]
        private static void Next(EncounterSession __instance) => Begin(__instance);

        [HarmonyPostfix, HarmonyPatch(typeof(EncounterSession), nameof(EncounterSession.OnEncounterSessionEnd))]
        private static void End()
        {
            FinishUnusedRoll();
            history.End();
        }

        [HarmonyPostfix, HarmonyPatch(typeof(EncounterSession), nameof(EncounterSession.StartEndCombatSequence))]
        private static void FinishBattle() => End();

        [HarmonyPrefix, HarmonyPatch(typeof(CharacterDummy), nameof(CharacterDummy.EngageBattle))]
        private static void Turn(CharacterDummy __instance)
        {
            if (history.Active)
            {
                FinishUnusedRoll();
                history.Turn(Name(__instance));
            }
        }

        // The roll and mitigation are resolved on entry. Log them before the method
        // applies secondary effects so their indented lines follow the correct attack.
        [HarmonyPrefix, HarmonyPatch(typeof(CharacterDummy), nameof(CharacterDummy.RespondToHit))]
        private static void Hit(CharacterDummy __instance, CharacterDummy ___m_AttackByDummy)
        {
            var hit = __instance.m_DamageInfo;
            if (history.Active && hit != null)
                history.Hit(Name(___m_AttackByDummy), Name(__instance), SkillName(hit.m_Prof, "공격"), hit,
                    TakeRoll(___m_AttackByDummy, SlotSystemBase.SlotType.attack));
        }

        [HarmonyPostfix, HarmonyPatch(typeof(CharacterDummy), nameof(CharacterDummy.FleeRPC))]
        private static void Flee(CharacterDummy __instance, bool _success)
        {
            if (history.Active)
                history.Flee(Name(__instance), _success, TakeRoll(__instance, SlotSystemBase.SlotType.flee));
        }

        [HarmonyPostfix, HarmonyPatch(typeof(ProficiencyBase), nameof(ProficiencyBase.AddToDummy))]
        private static void Effect(ProficiencyBase __instance, CharacterDummy _dummy)
        {
            if (!history.Active || __instance.m_ProficiencyData == null)
                return;
            string effect = __instance.m_ProficiencyData.GetLocalizedDisplayName();
            if (!string.IsNullOrEmpty(effect))
                history.Effect(Name(_dummy), effect);
        }

        // Direct hits also set HP here. Record only increases to avoid counting damage twice.
        [HarmonyPrefix, HarmonyPatch(typeof(CharacterStats), nameof(CharacterStats.SetSpecificHealthRPC))]
        private static void BeforeHealth(CharacterStats __instance, out int __state) => __state = __instance.m_HealthCurrent;

        [HarmonyPostfix, HarmonyPatch(typeof(CharacterStats), nameof(CharacterStats.SetSpecificHealthRPC))]
        private static void AfterHealth(CharacterStats __instance, int __state)
        {
            if (history.Active && __instance.m_IsInCombat)
                history.Health(AllyName(__instance), __state, __instance.m_HealthCurrent, null);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(CharacterStats), nameof(CharacterStats.TakeSecondaryDamageCombat))]
        private static void BeforeDamage(CharacterStats __instance, out int __state) => __state = __instance.m_HealthCurrent;

        [HarmonyPostfix, HarmonyPatch(typeof(CharacterStats), nameof(CharacterStats.TakeSecondaryDamageCombat))]
        private static void AfterDamage(CharacterStats __instance, int __state, Skill _profID)
        {
            if (history.Active && __instance.m_HealthCurrent < __state)
                history.Health(AllyName(__instance), __state, __instance.m_HealthCurrent, SkillName(_profID, "추가 피해"));
        }

        [HarmonyPrefix, HarmonyPatch(typeof(EnemyDummy), nameof(EnemyDummy.TakeSecondaryDamage))]
        private static void BeforeEnemyDamage(EnemyDummy __instance, out int __state) => __state = __instance.m_CurrentHealth;

        [HarmonyPostfix, HarmonyPatch(typeof(EnemyDummy), nameof(EnemyDummy.TakeSecondaryDamage))]
        private static void AfterEnemyDamage(EnemyDummy __instance, int __state, Skill _profID)
        {
            if (history.Active)
                history.Health(Name(__instance), __state, __instance.m_CurrentHealth, SkillName(_profID, "추가 피해"));
        }

        [HarmonyPrefix, HarmonyPatch(typeof(EnemyDummy), nameof(EnemyDummy.GainSpecificHealth))]
        private static void BeforeEnemyHeal(EnemyDummy __instance, out int __state) => __state = __instance.m_CurrentHealth;

        [HarmonyPostfix, HarmonyPatch(typeof(EnemyDummy), nameof(EnemyDummy.GainSpecificHealth))]
        private static void AfterEnemyHeal(EnemyDummy __instance, int __state)
        {
            if (history.Active)
                history.Health(Name(__instance), __state, __instance.m_CurrentHealth, null);
        }

        private static Fighter Name(CharacterDummy dummy)
        {
            if (!dummy)
                return default;
            if (dummy is EnemyInfo enemy)
                return Fighter.Enemy(enemy.m_EnemyCombat?.GetEnemyDisplay());
            var player = dummy.m_CharacterOverworld;
            return AllyName(player ? player.m_CharacterStats : null);
        }

        private static Fighter AllyName(CharacterStats stats)
        {
            if (!stats)
                return Fighter.Ally(null);
            var hub = FTKHub.Instance;
            var party = hub ? hub.m_CharacterOverworlds : null;
            string name = stats.m_CharacterName;
            if (party == null)
                return Fighter.Ally(name);

            int slot = -1;
            bool duplicate = false, sameClass = false;
            for (int i = 0; i < party.Count; i++)
            {
                var other = party[i] ? party[i].m_CharacterStats : null;
                if (other == stats)
                    slot = i;
                else if (other && other.m_CharacterName == name)
                {
                    duplicate = true;
                    sameClass |= other.m_CharacterClass == stats.m_CharacterClass;
                }
            }
            if (!duplicate || slot < 0)
                return Fighter.Ally(name);
            var job = party[slot].GetDBEntry()?.GetDisplayName();
            return Fighter.Ally(name, job, sameClass || string.IsNullOrEmpty(job) ? slot + 1 : 0);
        }

        private static string SkillName(Skill id, string fallback)
        {
            if (id == Skill.None)
                return fallback;
            string value = FTK_proficiencyTableDB.Get(id)?.GetLocalizedDisplayName();
            return string.IsNullOrEmpty(value) ? fallback : value;
        }
    }
}
