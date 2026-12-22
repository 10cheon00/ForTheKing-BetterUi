using System.Collections.Generic;
using GridEditor;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using ButtonType = uiBattleButton.BattleButtonType;
using DamageType = GridEditor.FTK_weaponStats2.DamageType;

namespace FtkUi
{
    [HarmonyPatch]
    internal static class DamagePreview
    {
        private static DamagePreviewLayout panel;
        private static readonly List<uiSlotLegendEntry> rows = new List<uiSlotLegendEntry>();
        private static readonly Color CritGold = new Color(1f, 0.81f, 0.32f);

        // The game calls this again when the selection, target or spent focus changes.
        [HarmonyPostfix, HarmonyPatch(typeof(uiBattleStanceButtons), nameof(uiBattleStanceButtons.DisplayBattleActionInfo))]
        private static void ShowPreview(uiBattleStanceButtons __instance, uiBattleButton _button, bool _on)
        {
            if (panel)
                panel.gameObject.SetActive(false);

            if (!_on || !_button || !_button.m_CanUse ||
                (_button.m_ButtonType != ButtonType.attack && _button.m_ButtonType != ButtonType.proficiency))
                return;

            var profile = __instance.m_CombatActionProfile;
            var player = __instance.CombatCow;
            if (profile.m_Button != _button || profile.m_Slots <= 0 || !player || !player.m_CurrentDummy)
                return;

            var target = EncounterSession.Instance.GetCurrentEnemy();
            var legend = uiSlotLegend.Instance;
            if (!target || !target.m_IsAlive || !legend || !legend.m_DisplayRoot || !legend.m_MasterEntry)
                return;

            FTK_proficiencyTable skill = null;
            var skillId = FTK_proficiencyTable.ID.None;
            if (_button.m_ButtonType == ButtonType.proficiency)
            {
                skillId = __instance.GetCurrentSelectedProf();
                if (skillId == FTK_proficiencyTable.ID.None)
                    return;
                skill = FTK_proficiencyTableDB.GetDB().GetEntry(skillId);
                if (skill == null || skill.m_Harmless || skill.m_TargetFriendly || skill.m_DmgMultiplier <= 0f)
                    return;
            }

            var weapon = FTK_weaponStats2DB.GetDB().GetEntry(player.m_WeaponID);
            var type = skill != null && skill.m_DmgTypeOverride != DamageType.none
                ? skill.m_DmgTypeOverride : weapon._dmgtype;
            if (type != DamageType.physical && type != DamageType.magic)
                return;

            // Read only the values used by combat. Constructing an attack can change dodge cooldowns.
            var stats = player.m_CharacterStats;
            var attacker = player.m_CurrentDummy;
            int slots = profile.m_Slots;
            int focus = Mathf.Clamp(stats.SpentFocus, 0, slots);
            float chance = stats.GetSkillValue(weapon._skilltest, true, skill?.m_PerSlotSkillRoll ?? 0f);
            int guaranteed = attacker.Illuminated ? slots : focus;
            int blocked = 0;
            if (attacker.Darkness)
                blocked = slots - guaranteed;
            else if (attacker.Shocked && guaranteed == 0)
                blocked = 1;

            int power = stats.GetWeaponMaxDamage(target.m_EnemyCombat.m_RaceTypes);
            int defense = type == DamageType.magic ? target.GetResist() : target.GetArmor();
            float frozen = target.Frozen ? GameFlow.Instance.m_FrozenDmgPercent : 1f;
            bool calledShot = stats.m_CharacterSkills.m_CalledShot && stats.SpentFocus > 0 &&
                !weapon.m_NoFocus && (skill == null || skill.m_Target == CharacterDummy.TargetType.None) &&
                CanUseCalledShot(attacker, skillId);
            float critical = AttackOutcome.CriticalChance(stats.ChanceToCrit, stats.SpentFocus, attacker.Shocked, calledShot);

            int DamageFor(int hits, float critBonus)
            {
                bool pierce = skill != null && skill.m_IgnoresArmor && (!skill.m_FullSlots || hits == slots);
                return AttackOutcome.Damage(slots, hits, power, skill?.m_DmgMultiplier ?? 1f,
                    frozen, pierce ? Mathf.Min(0, defense) : defense, type == DamageType.physical, critBonus);
            }

            if (!PreparePanel(legend, __instance, slots + 2))
                return;

            // A critical strike wins every unblocked slot before ordinary rolls are considered.
            int critDamage = DamageFor(slots - blocked, GameFlow.Instance.m_CritDmgPercent);
            SetCriticalRow(rows[0], critical, critDamage, attacker.Shocked);
            for (int hits = 0; hits <= slots; hits++)
            {
                int percent = AttackOutcome.Percent(slots, hits, guaranteed, blocked, chance, critical);
                var row = rows[slots - hits + 1];
                row.m_Index = hits;
                row.SetEntryDisplay(row.m_PercentDisplay.color, $"{DamageFor(hits, 0f)} 데미지", hits, percent);
            }
            panel.Show(__instance, rows, slots + 2);
        }

        private static bool CanUseCalledShot(CharacterDummy attacker, FTK_proficiencyTable.ID skillId)
        {
            if (attacker.m_SpecialAttack != CharacterDummy.SpecialAttack.None || !attacker.CanUseAbility() ||
                !attacker.m_EventListener || !attacker.m_EventListener.m_Weapon)
                return false;

            var type = attacker.m_EventListener.GetBestWeaponType(skillId);
            return type == Weapon.WeaponType.ranged || type == Weapon.WeaponType.firearm;
        }

        internal static void SetCriticalRow(uiSlotLegendEntry row, float chance, int damage, bool shocked)
        {
            row.m_Index = -1;
            row.m_IndexDisplay.text = "!";
            row.m_PercentDisplay.text = $"({chance * 100f:0.#}%) ";
            row.m_EntryName.text = shocked ? "치명타 불가 (감전)" :
                chance == 0f ? "치명타 불가" : $"치명타  {damage} 데미지";
            row.m_IndexDisplay.color = row.m_PercentDisplay.color = row.m_EntryName.color = CritGold;
        }

        private static bool PreparePanel(uiSlotLegend legend, uiBattleStanceButtons owner, int count)
        {
            var parent = owner.m_DisplayRoot.transform;
            return PreparePanel(legend, parent, count, ref panel, rows, false);
        }

        internal static bool PreparePanel(uiSlotLegend legend, Transform parent, int count,
            ref DamagePreviewLayout panel, List<uiSlotLegendEntry> rows, bool preview)
        {
            if (!panel || panel.transform.parent != parent)
            {
                if (panel)
                    Object.Destroy(panel.gameObject);
                panel = null;
                rows.Clear();
                // Clone only the visuals. The live legend owns encounter results and network state.
                var root = Object.Instantiate(legend.m_DisplayRoot, parent, false);
                root.name = "BetterUI Damage Preview";
                root.gameObject.SetActive(false);
                IgnorePointer(root);
                var title = root.Find("TitleBacker/LegendTitle")?.GetComponent<Text>();
                var content = root.Find("TextContent");
                if (!title || !content)
                {
                    Object.Destroy(root.gameObject);
                    return false;
                }
                title.text = "예상 데미지";
                content.gameObject.SetActive(false);
                panel = root.gameObject.AddComponent<DamagePreviewLayout>();
                panel.Initialize(root, title, preview);
                rows.AddRange(root.GetComponentsInChildren<uiSlotLegendEntry>(true));
            }

            while (rows.Count < count)
            {
                var row = Object.Instantiate(legend.m_MasterEntry, panel.transform, false);
                IgnorePointer(row);
                rows.Add(row);
            }
            for (int i = 0; i < rows.Count; i++)
                rows[i].gameObject.SetActive(i < count);
            return true;
        }

        // Only the new title handle should intercept clicks, never the damage rows.
        private static void IgnorePointer(Component root)
        {
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(FTKInput), "Update")]
        private static void IgnoreTitleClick(FTKInput __instance)
        {
            if (panel && panel.isActiveAndEnabled && Input.GetMouseButtonDown(0) && panel.OverTitle())
                __instance.ResetLeftClick();
        }

        internal static void RemovePanel()
        {
            if (panel)
                Object.Destroy(panel.gameObject);
            panel = null;
            rows.Clear();
        }
    }

    internal static class AttackOutcome
    {
        internal static float CriticalChance(float baseChance, int focus, bool shocked, bool calledShot)
        {
            if (shocked)
                return 0f;

            // Called Shot is checked only after the regular critical check fails.
            float chance = Mathf.Clamp01(baseChance + 0.05f * focus);
            return calledShot ? chance + (1f - chance) * 0.1f : chance;
        }

        internal static int Percent(int slots, int hits, int guaranteed, int blocked, float chance, float critical)
        {
            int rolls = slots - guaranteed - blocked;
            int successes = hits - guaranteed;
            if (successes < 0 || successes > rolls)
                return 0;
            float odds = rolls == 0 ? 1f : FTKUtil.CalcSkillValue(chance, rolls, successes);
            return FTKUtil.RoundToInt(100f * (1f - critical) * odds);
        }

        internal static int Damage(int slots, int hits, int power, float multiplier, float frozen,
            int defense, bool physical, float critBonus)
        {
            int raw = FTKUtil.RoundToInt((float)hits / slots * power * multiplier);
            if (raw <= 0)
                return 0;
            // The critical bonus uses the base hit, before the frozen multiplier and defense.
            int received = FTKUtil.RoundToInt(raw * frozen) + FTKUtil.RoundToInt(raw * critBonus) - defense;
            return Mathf.Clamp(received, 0, physical ? 1000 : int.MaxValue);
        }
    }
}
