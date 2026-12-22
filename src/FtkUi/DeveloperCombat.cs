using System.Collections.Generic;
using GridEditor;
using UnityEngine;
using static FtkUi.PartyOverviewPanel;
using ButtonType = uiBattleButton.BattleButtonType;
using Fighter = FtkUi.CombatHistory.Fighter;

namespace FtkUi
{
    internal sealed partial class DeveloperPanel
    {
        private void Combat(bool journal)
        {
            var heading = Label(journal ? "모험 기록과 창 이동" : "아군 전투 관전", 26, 24, 370, 38, 26, Gold);
            var body = Label("기본 명중 75%   ·   공격력 24", 26, 80, 348, 26, 19, Muted);
            var status = Label("", 26, 115, 340, 54, 19, Sky);
            var damageRows = new List<uiSlotLegendEntry>();
            DamagePreviewLayout damage = null;
            UnityEngine.UI.Text fallback = null;
            PanelDrag fallbackDrag = null;
            int focus = 1, slots = 4, target = 0;
            bool shocked = false, connected = true;
            var action = ButtonType.attack;
            bool cancel = false;
            var targets = new[] { "늑대", "바이손타우로스 챔피언" };
            Button("집중력 −", 26, 191, 155, () => { focus = Mathf.Max(0, focus - 1); Draw(); });
            Button("집중력 +", 193, 191, 155, () => { focus = Mathf.Min(slots, focus + 1); Draw(); });
            Button("굴림 칸 변경", 26, 249, 155, () =>
            {
                slots = slots % 6 + 1;
                focus = Mathf.Min(focus, slots);
                Draw();
            });
            Button("감전 전환", 193, 249, 155, () => { shocked = !shocked; Draw(); });

            void Draw()
            {
                int block = shocked && focus == 0 ? 1 : 0;
                int armor = target == 0 ? 2 : 6;
                status.text = $"굴림 {slots}칸   ·   집중력 {focus}개   ·   방어 {armor}" + (shocked ? "   ·   감전" : "");
                var legend = uiSlotLegend.Instance;
                float critical = AttackOutcome.CriticalChance(.1f, focus, shocked, false);
                int Hit(int hits, float bonus) => AttackOutcome.Damage(slots, hits, 24, 1, 1, armor, true, bonus);
                int crit = Hit(slots - block, .5f);
                // Some scenes haven't loaded the native encounter legend yet.
                if (!fallback && (!legend || !legend.m_DisplayRoot || !legend.m_MasterEntry ||
                    !DamagePreview.PreparePanel(legend, page, slots + 2, ref damage, damageRows, true)))
                {
                    var box = Box(page, "Sample damage", 0, 0, 318, 320, Ink).rectTransform;
                    var title = Label("예상 데미지   ·   간이 표시", 14, 0, 288, 48, 20, Gold);
                    title.transform.SetParent(box, false);
                    fallback = Label("", 14, 54, 288, 254, 20, Color.white, TextAnchor.UpperLeft);
                    fallback.transform.SetParent(box, false);
                    fallbackDrag = PanelDrag.Attach(box, null);
                    fallbackDrag.Layout(page.rect, new Vector2(-268, 130), 48);
                }
                if (fallback)
                    fallback.text = shocked ? "치명타 불가 (감전)" : $"치명타   {critical * 100:0.#}%   {crit} 데미지";
                else
                    DamagePreview.SetCriticalRow(damageRows[0], critical, crit, shocked);
                for (int hits = slots; hits >= 0; hits--)
                {
                    int odds = AttackOutcome.Percent(slots, hits, focus, block, .75f, critical);
                    if (fallback)
                    {
                        fallback.text += $"\n{hits}칸   {odds}%    {Hit(hits, 0f)} 데미지";
                        continue;
                    }
                    var row = damageRows[1 + slots - hits];
                    row.m_Index = hits;
                    row.SetEntryDisplay(row.m_PercentDisplay.color, $"{Hit(hits, 0f)} 데미지", hits, odds);
                }
                if (!fallback)
                    damage.ShowSample(damageRows, slots + 2, body, heading);
            }
            Draw();
            if (journal)
            {
                var history = new CombatHistory();
                var log = new CombatLogPanel(page, Font, true);
                AddHistory(history);
                Button("기록 한 묶음 추가", 26, 330, 322, () => AddHistory(history));
                Button("120개 상한 검사", 26, 390, 322, () =>
                {
                    for (int i = 0; i <= CombatHistory.Capacity; i++)
                        history.Quest("테스트 의뢰 " + i);
                });
                Label("두 창의 제목을 끌어 옮겨 보세요.\nCtrl + U로 테스트 위치만 초기화합니다.\n\n기록장을 닫고 기록을 추가하면\n새 기록 표시를 확인할 수 있습니다.",
                    26, 468, 355, 158, 18, Muted);
                update = () => { fallbackDrag?.Restore(); log.Refresh(history); };
                return;
            }

            var link = new BattleLoopback();
            var watch = new BattleWatchPanel(page, Font);
            var player = FTKHub.Instance.m_CharacterOverworlds.Find(p => p && p.m_CharacterStats);
            watch.Root.localPosition = new Vector3(382, 121, 0);
            var state = Label("", 812, 129, 496, 48, 21, Sky);
            Button("기본 공격", 26, 315, 155, () => { action = ButtonType.attack; cancel = false; });
            Button("출혈 기술", 193, 315, 155, () => { action = ButtonType.proficiency; cancel = false; });
            Button("대상 변경", 26, 373, 155, () => { target = 1 - target; Draw(); });
            Button("선택 취소", 193, 373, 155, () => cancel = true);
            Button("연결 끊기 / 복구", 26, 431, 322, () => connected = !connected);
            Label("오른쪽 관전 창에서 행동과 대상을 확인하세요.\n연결을 끊으면 약 3초 후 관전 창이 사라집니다.",
                810, 367, 503, 90, 19, Muted);
            Button("내 전투 관전 시작", 810, 475, 472, DeveloperMode.StartMirror);
            Label("테스트 화면이 닫히고 내 전투 턴에 실제 선택이\n왼쪽 위에 표시됩니다. Ctrl + F8로 종료합니다.",
                810, 534, 506, 93, 18, Muted);
            update = () =>
            {
                fallbackDrag?.Restore();
                var choice = cancel ? BattleChoice.Choosing : BattleChoice.FromButton(action,
                    (int)FTK_proficiencyTable.ID.bleed1, target, -1, focus, slots);
                var received = link.Update(choice, Time.realtimeSinceStartup, connected);
                state.text = connected ? "로컬 송수신 중" : "수신 중단";
                if (received.Action == WatchAction.Hidden || !player)
                    watch.Hide();
                else
                    watch.Render(FTKUI.Instance.m_BattleStanceButtons, player, null, received,
                        targets[received.TargetIndex], true);
            };
        }

        private static void AddHistory(CombatHistory history)
        {
            var hero = Fighter.Ally("모험가", "사냥꾼");
            var enemy = Fighter.Enemy("늑대");
            var roll = SlotRoll.Capture(new[] { "awareness", "miss", "awareness", "miss" }, 2, 1, "awareness");
            history.Action(hero, "함정 해제", "성공", roll);
            history.Quest("숲길 정찰");
            history.Begin(true);
            history.Turn(hero);
            history.Hit(hero, enemy, "출혈", new DummyDamageInfo
            {
                m_DamageType = FTK_weaponStats2.DamageType.physical,
                m_Damage = 15
            }, roll);
            history.Effect(enemy, "출혈");
            history.Turn(enemy);
            history.Hit(enemy, hero, "물어뜯기", new DummyDamageInfo
                { m_AttackResponse = CharacterDummy.AttackResponse.Dodge });
            history.Health(hero, 12, 21, "회복");
            history.End();
        }
    }
}
