using GridEditor;
using UnityEngine;
using UnityEngine.UI;
using TargetType = CharacterDummy.TargetType;

namespace FtkUi
{
    // Never initialize the observer's battle controls. All graphics are passive
    // and use the local client's fonts, translated names and sprites.
    internal sealed class BattleWatchPanel
    {
        private static readonly Color Sky = new Color(0.54f, 0.85f, 1f);
        private const float Width = 484f, Height = 144f;
        private readonly Font font;
        private readonly Image icon;
        private readonly Text actor, action, target, focus;
        private readonly RectTransform indicator;
        private BattleChoice last;
        internal RectTransform Root { get; }

        internal BattleWatchPanel(RectTransform parent, Font font, bool mirror = false)
        {
            this.font = font;
            if (mirror)
            {
                indicator = PartyOverviewPanel.Box(parent, "Local watch", 16, 72, Width, 32,
                    new Color(.11f, .21f, .29f)).rectTransform;
                var hint = PartyOverviewPanel.Rect(indicator, "Hint", 0, 0, Width, 32).gameObject.AddComponent<Text>();
                hint.font = font;
                hint.fontSize = 17;
                hint.alignment = TextAnchor.MiddleCenter;
                hint.raycastTarget = false;
                hint.text = "내 전투 관전 테스트   ·   Ctrl + F8 종료";
                hint.color = Sky;
            }
            Root = (RectTransform)new GameObject("BetterUI Battle Watch", typeof(RectTransform)).transform;
            Root.SetParent(parent, false);
            Root.pivot = new Vector2(0.5f, 1f);
            Root.sizeDelta = new Vector2(Width, Height);
            var group = Root.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            Box("Frame", 0, 0, Width, Height, Sky);
            Box("Body", 2, 2, Width - 4, Height - 4, new Color(0.08f, 0.085f, 0.11f));
            Box("Header", 2, 2, Width - 4, 42, new Color(0.11f, 0.21f, 0.29f));
            var eye = Box("Eye", 12, 6, 34, 34, Sky);
            eye.sprite = FTKUI.Instance.GetSlotIconSprite("awareness");
            eye.enabled = eye.sprite;
            actor = Label("Player", 54, 4, 306, 38, 21, Color.white);
            var mode = Label("Mode", 362, 4, 106, 38, 17, Sky);
            mode.alignment = TextAnchor.MiddleRight;
            mode.text = "읽기 전용";
            icon = Box("Icon", 16, 61, 66, 66, Color.white);
            action = Label("Action", 98, 52, 232, 40, 25, new Color(1f, 0.84f, 0.53f));
            focus = Label("Focus", 332, 52, 136, 40, 20, Sky);
            focus.alignment = TextAnchor.MiddleRight;
            target = Label("Target", 98, 93, 370, 38, 20, Color.white);
            Hide();
        }

        internal void Show(uiBattleStanceButtons buttons, CharacterOverworld player, EncounterSession session,
            BattleChoice choice)
        {
            // Follow the original strip even when the game deactivates it on other players' turns.
            var strip = (RectTransform)buttons.m_AttackButton.transform.parent;
            var centre = Root.parent.InverseTransformPoint(strip.TransformPoint(strip.rect.center));
            Root.localPosition = new Vector3(centre.x, centre.y + strip.rect.height / 2f, 0);
            Render(buttons, player, session, choice);
        }

        internal void Render(uiBattleStanceButtons buttons, CharacterOverworld player, EncounterSession session,
            BattleChoice choice, string sampleEnemy = null, bool local = false)
        {
            if (Root.gameObject.activeSelf && last.Same(choice))
                return;
            last = choice;
            var nickname = local ? null : player.m_FTKPlayerID.m_PhotonPlayer?.NickName;
            string name = player.m_CharacterStats.m_CharacterName;
            if (string.IsNullOrEmpty(name))
                name = string.IsNullOrEmpty(nickname) ? player.m_PlayerName : nickname;
            if (!string.IsNullOrEmpty(nickname) && nickname != name)
                name = nickname + " · " + name;
            string job = player.GetDBEntry()?.GetDisplayName();
            actor.text = (local ? "테스트   " : "관전   ") + name + (string.IsNullOrEmpty(job) ? "" : " (" + job + ")");
            focus.text = choice.Slots > 0 ? "집중력  " + choice.Focus + "개" : "";
            switch (choice.Action)
            {
                case WatchAction.Attack:
                    var weapons = FTK_weaponStats2DB.GetDB();
                    var weapon = weapons.IsContain(player.m_WeaponID) ? weapons.GetEntry(player.m_WeaponID) : null;
                    var attack = weapon?.GetAttackDisplay();
                    Display(string.IsNullOrEmpty(attack) ? "공격" : attack, sampleEnemy ?? Enemy(session, choice), weapon?.m_Icon);
                    break;
                case WatchAction.Skill:
                    var id = (FTK_proficiencyTable.ID)choice.Skill;
                    var db = FTK_proficiencyTableDB.GetDB();
                    if (!db.IsContain(id))
                        goto default;
                    var skill = db.GetEntry(id);
                    var title = skill.GetLocalizedDisplayTitle();
                    if (string.IsNullOrEmpty(title))
                        title = skill.GetLocalizedDisplayName();
                    Display(string.IsNullOrEmpty(title) ? "기술" : title, sampleEnemy ?? SkillTarget(session, choice, skill),
                        skill.m_BattleButton ? skill.m_BattleButton : skill.m_SlotIcon);
                    break;
                case WatchAction.Flee: Utility("도주", buttons.m_FleeButton); break;
                case WatchAction.Taunt: Utility("방패 도발", buttons.m_ShieldTauntButton); break;
                case WatchAction.Equip: Utility("무기 교체", buttons.m_EquipWeaponButton); break;
                case WatchAction.Heal: Utility("파티 회복", buttons.m_PartyHealButton, "아군 전체"); break;
                case WatchAction.Reload: Utility("재장전", buttons.m_ReloadButton); break;
                case WatchAction.Revive: Utility("부활", buttons.m_ReviveButton, "쓰러진 아군"); break;
                default:
                    focus.text = "";
                    Display("행동 선택 중…", "", null);
                    break;
            }
            Root.gameObject.SetActive(true);
        }

        private void Utility(string title, uiBattleButton button, string who = "자신") =>
            Display(title, who, button ? button.GetComponent<Image>()?.sprite : null);

        private void Display(string title, string who, Sprite sprite)
        {
            icon.sprite = sprite;
            icon.enabled = sprite;
            bool waiting = string.IsNullOrEmpty(who);
            action.alignment = waiting ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            action.rectTransform.anchoredPosition = waiting ? new Vector2(126, -73) : new Vector2(98, -52);
            action.text = title;
            target.text = waiting ? "" : "대상   " + who;
        }

        private static string SkillTarget(EncounterSession session, BattleChoice choice, FTK_proficiencyTable skill)
        {
            if (skill.m_Target == TargetType.PickFriendly)
                return "아군 선택";
            if (skill.m_Target == TargetType.OthersFriendly)
                return "다른 아군";
            if (skill.m_Target == TargetType.Aoe)
                return skill.m_TargetFriendly ? "아군 전체" : "적 전체";
            if (skill.m_TargetFriendly)
                return "자신";
            return Enemy(session, choice) + (skill.m_Target == TargetType.Splash ? " 및 인접한 적" : "");
        }

        private static string Enemy(EncounterSession session, BattleChoice choice)
        {
            var id = new FTKPlayerID(choice.TargetIndex, choice.TargetOwner);
            if (session.m_EnemyDummies.TryGetValue(id, out var enemy) && enemy && enemy.m_IsAlive)
                return enemy.m_EnemyCombat?.GetEnemyDisplay() ?? "적";
            return "선택 중…";
        }

        private RectTransform Rect(string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(Root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private Image Box(string name, float x, float y, float w, float h, Color color)
        {
            var image = Rect(name, x, y, w, h).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.color = color;
            return image;
        }

        private Text Label(string name, float x, float y, float w, float h, int size, Color color)
        {
            var label = Rect(name, x, y, w, h).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = label.resizeTextMaxSize = size;
            label.resizeTextMinSize = 13;
            label.resizeTextForBestFit = true;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = label.supportRichText = false;
            label.color = color;
            return label;
        }

        internal void Hide()
        {
            if (Root && Root.gameObject.activeSelf)
                Root.gameObject.SetActive(false);
        }

        internal void Remove()
        {
            PartyOverviewPanel.Remove(indicator);
            if (Root)
                Object.Destroy(Root.gameObject);
        }
    }
}
