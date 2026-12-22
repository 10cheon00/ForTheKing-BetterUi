using System;
using UnityEngine;
using UnityEngine.UI;
using static FtkUi.PartyOverviewPanel;

namespace FtkUi
{
    internal sealed partial class DeveloperPanel
    {
        private void Hint(string name, float x, float y, Text result, Func<string> detail)
        {
            void Inspect() => result.text = detail();
            var button = Button(name, x, y, 232, Inspect);
            var hover = button.gameObject.AddComponent<PartyHover>();
            hover.Enter = Inspect;
            hover.Exit = () => { };
        }

        private void Skills()
        {
            Label("스킬을 가리키거나 클릭해 설명을 확인하세요.", 36, 30, 1220, 50, 23, Muted);
            var result = Label("", 826, 162, 467, 354, 23, Color.white, TextAnchor.UpperLeft);
            int index = 0;
            foreach (var pair in PassiveSkillTooltip.GetSkillFields())
            {
                string detail = pair.Key + "\n\n" + PassiveSkillTooltip.Describe(pair.Value.Name);
                if (index == 0)
                    result.text = detail;
                Hint(pair.Key, 36 + index % 3 * 250, 130 + index / 3 * 82, result, () => detail);
                index++;
            }
            Label($"패시브 {index}종   ·   실제 보유 스킬은 파티 장비 탭의 정보에서 확인할 수 있습니다.",
                36, 565, 1200, 54, 20, Sky);
        }

        private void Effects()
        {
            int step = 0;
            bool protection = false;
            float[] order = { 0, 2, 4, 7, 9 };
            Label("상태를 가리키거나 클릭한 뒤 턴을 진행해 보세요.", 36, 30, 1220, 50, 23, Muted);
            var result = Label("", 612, 120, 692, 118, 28, Gold);
            var timeline = Label("", 612, 255, 690, 110, 22, Sky);
            string[] names = { "속박", "출혈", "죽음 표시", "중독", "장기 효과", "알 수 없는 기간" };
            int selected = 0;
            string Inspect()
            {
                string title = names[selected];
                if (selected == 3)
                    return title + $" (해제까지 {StatusDuration.PoisonTurns(2, 3, step)}턴)";
                int turns = StatusDuration.CountTurns(order.Length, i => order[i], i => i == 3 - step,
                    selected == 0, selected == 4 ? 20 : selected == 5 ? 0 : 5 - step * 2, 2, selected == 1 ? 2 : 1);
                return title + StatusDuration.Suffix(turns, order.Length, selected == 2, protection);
            }
            void Draw()
            {
                result.text = Inspect();
                timeline.text = $"진행한 턴   {step} / 2\n성소 보호   " + (protection ? "있음" : "없음");
            }
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                Hint(names[i], 36 + i % 2 * 250, 128 + i / 2 * 74, result, () => { selected = index; return Inspect(); });
            }
            Button("다음 턴", 36, 395, 232, () => { step = (step + 1) % 3; Draw(); });
            Button("성소 보호 전환", 286, 395, 232, () => { protection = !protection; selected = 2; Draw(); });
            Label("장기 효과는 ‘최소’가 붙고, 기간을 계산할 수 없는 효과에는 남은 턴을 붙이지 않습니다.",
                36, 537, 1240, 64, 21, Muted);
            Draw();
        }
    }
}
