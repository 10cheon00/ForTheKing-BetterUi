using System;
using System.Collections.Generic;
using System.Reflection;
using GridEditor;
using HarmonyLib;

namespace FtkUi
{
    [HarmonyPatch(typeof(uiPlayerStats), nameof(uiPlayerStats.UpdateDisplay))]
    internal static class PassiveSkillTooltip
    {
        [HarmonyPostfix]
        private static void UpdateSkills(uiPlayerStats __instance, CharacterOverworld _cow)
        {
            if (!_cow || !_cow.m_CharacterStats || !FTKHub.Instance)
                return;

            bool korean = FTKHub.Instance.m_Language == FTKHub.LanguageCode._ko;
            var fields = GetSkillFields();
            string className = _cow.GetDBEntry()?.GetDisplayName();
            string innate = korean ? "직업 고유" : "Class skill";
            if (!string.IsNullOrEmpty(className))
                innate += " · " + className;

            UpdateRows(__instance.m_ClassSkills, fields, korean, skill => innate);
            UpdateRows(__instance.m_EquippedSkills, fields, korean, skill => GetSources(_cow, skill, korean));
        }

        // UpdateDisplay uses these localized attributes for the title of each visible row.
        // Rebuild on opening the panel so a language change or translation patch is respected.
        internal static Dictionary<string, FieldInfo> GetSkillFields()
        {
            var fields = new Dictionary<string, FieldInfo>();
            foreach (var field in typeof(CharacterSkills).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.FieldType != typeof(bool) || Describe(field.Name) == null)
                    continue;
                var display = (ModDisplayName)Attribute.GetCustomAttribute(field, typeof(ModDisplayName));
                if (!string.IsNullOrEmpty(display?.m_DisplayName))
                    fields[display.m_DisplayName] = field;
            }
            return fields;
        }

        private static void UpdateRows(List<uiPlayerStatEntry> rows, Dictionary<string, FieldInfo> fields,
            bool korean, Func<FieldInfo, string> getSource)
        {
            if (rows == null)
                return;

            foreach (var row in rows)
            {
                if (!row || !row.gameObject.activeSelf || string.IsNullOrEmpty(row.m_Info) ||
                    !fields.TryGetValue(row.m_Info, out var skill))
                    continue;

                string detail = korean ? Describe(skill.Name) : row.m_DetailInfo;
                string source = getSource(skill);
                if (!string.IsNullOrEmpty(source))
                    detail = string.IsNullOrEmpty(detail) ? source : detail + "\n" + source;

                row.SetToolTipInfo(row.m_Info, detail, true);
                row.enabled = true;
                if (row.m_Text)
                    row.m_Text.raycastTarget = true;
            }
        }

        private static string GetSources(CharacterOverworld player, FieldInfo skill, bool korean)
        {
            var names = new List<string>();
            var inventory = player.m_PlayerInventory;
            var modifiers = FTK_characterModifierDB.GetDB();
            if (inventory != null && modifiers)
            {
                // Only worn items contribute. As in AddOrRemoveCharacterModifier, the two
                // databases share string IDs but their numeric enum values are unrelated.
                var slots = new ItemContainer[]
                {
                    inventory.m_ContainerRightHand, inventory.m_ContainerLeftHand,
                    inventory.m_ContainerHead, inventory.m_ContainerBody, inventory.m_ContainerFoot,
                    inventory.m_ContainerNeck, inventory.m_ContainerTrinket
                };
                foreach (var slot in slots)
                {
                    if (slot == null || slot.IsEmpty())
                        continue;
                    var item = slot.GetOne();
                    string key = item.ToString();
                    if (!modifiers.IsContainID(key) || !Grants(FTK_characterModifierDB.Get(key), skill))
                        continue;

                    string name = FTK_itembase.GetItemBase(item)?.GetLocalizedName();
                    names.Add(string.IsNullOrEmpty(name) ? key : name);
                }
            }

            string source = names.Count == 0 ? null :
                (korean ? "장비 · " : "Equipment · ") + string.Join(", ", names.ToArray());
            // GetEquippedSkills also includes the modifier granted by a sanctum.
            var stats = player.m_CharacterStats;
            var id = stats.m_MySanctumID;
            if (modifiers && id != FTK_sanctumStats.ID.None)
            {
                var sanctum = stats.m_DevotedSanctum;
                if (!sanctum && (!GameLogic.Instance || GameLogic.Instance.m_SanctumManager == null))
                    return source;
                bool grand = sanctum ? sanctum.m_Grand : GameLogic.Instance.m_SanctumManager.GetDungeonSanctumIsGrand(id);
                if (Grants(FTK_characterModifierDB.Get(MiniHexSanctum.GetSanctumModifierID(id, grand)), skill))
                {
                    string label = korean ? "성소 효과" : "Sanctum";
                    source = source == null ? label : source + "\n" + label;
                }
            }
            return source;
        }

        private static bool Grants(FTK_characterModifier modifier, FieldInfo skill) =>
            modifier?.m_CharacterSkills != null && (bool)skill.GetValue(modifier.m_CharacterSkills);

        // Never call the game's activation checks here. Some roll dice and apply effects.
        internal static string Describe(string field) => field switch
        {
            nameof(CharacterSkills.m_Encourage) => "다른 아군의 공격에서 실패한 칸마다 35% 확률로 성공으로 바꿉니다. 공격당 최대 한 칸만 바꿉니다.",
            nameof(CharacterSkills.m_Inspire) => "던전이나 날씨가 좋은 야외에서 턴을 마치면 주변 아군에게 경험치를 줄 수 있습니다. 재능이 높을수록 발동 확률이 높습니다.",
            nameof(CharacterSkills.m_Distract) => "적이 다른 아군을 공격할 때 성공한 칸 하나를 일정 확률로 실패로 바꿉니다.",
            nameof(CharacterSkills.m_CalledShot) => "집중력을 쓰지 않고 원거리 무기나 총기로 적 하나를 공격하면 치명타 판정 실패 시 10% 확률로 치명타가 됩니다. 집중력 사용 불가 무기는 제외됩니다.",
            nameof(CharacterSkills.m_Justice) => "양손 근접 무기로 적 하나를 공격할 때 일정 확률로 모든 칸이 성공하고 주변 적도 피해를 받습니다. 집중력을 쓸수록 발동 확률이 높습니다.",
            nameof(CharacterSkills.m_Discipline) => "치명타를 내거나 적을 처치하면 집중력이 바닥난 다른 아군의 집중력을 회복시킵니다.",
            nameof(CharacterSkills.m_SteadFast) => "방패를 장착한 상태로 물리 공격을 받으면 일정 확률로 피해를 모두 막습니다.",
            nameof(CharacterSkills.m_CounterAttack) => "적에게 기습당할 때 인지에 따라 기습을 무효화할 수 있습니다.",
            nameof(CharacterSkills.m_EnergyBoost) => "월드맵 야외에서 이동력을 정할 때 속도에 따라 행동 포인트를 1 더 얻을 수 있습니다. 중독 중에는 발동하지 않습니다.",
            nameof(CharacterSkills.m_Refocus) => "중독되지 않은 상태로 턴을 마치면 집중력을 1 회복할 수 있습니다. 월드맵에서 비가 오면 발동하지 않습니다.",
            nameof(CharacterSkills.m_FindHerb) => "던전이나 날씨가 좋은 야외에서 턴을 마치면 무작위 약초를 하나 얻을 수 있습니다.",
            nameof(CharacterSkills.m_Entertain) => "마을, 축제, 야시장에서 한 칸 이내로 턴을 마치면 골드를 얻습니다. 중독 상태이거나 날씨가 나쁘면 발동하지 않습니다.",
            nameof(CharacterSkills.m_MimicWhisper) => "흉내 상자를 열면 일반 보물 상자로 바뀝니다.",
            nameof(CharacterSkills.m_Glory) => "전투에서 첫 턴을 시작할 때 일정 확률로 공격력이 일시적으로 증가합니다.",
            nameof(CharacterSkills.m_BlackHole) => "적 하나를 직접 공격하면 일정 확률로 전투에서 제거합니다. 보스와 스커지에게는 통하지 않습니다.",
            _ => null
        };
    }
}
