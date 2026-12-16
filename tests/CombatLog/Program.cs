using System;
using System.Linq;
using System.Text.RegularExpressions;
using FtkUi;
using Response = CharacterDummy.AttackResponse;
using DamageType = GridEditor.FTK_weaponStats2.DamageType;
using Fighter = FtkUi.CombatHistory.Fighter;

int count = 0;
void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
    count++;
}

var log = new CombatHistory();
string Rich() => string.Join("\n", log.Entries.Select(e => e.Heading + (e.Result == null ? "" : "\n     " + e.Result)));
string Plain() => Regex.Replace(Rich(), @"<color=#[0-9A-F]{6}>|</color>", "");
var hunter = Fighter.Ally("사냥꾼");
var scholar = Fighter.Ally("학자");
var wolf = Fighter.Enemy("늑대");
var skeleton = Fighter.Enemy("해골");
var view = new CombatLogView();
Check(!view.Open && !view.Unread(log), "처음에는 접힌 상태");
log.Begin(false);
log.Turn(hunter);
Check(log.Revision == 0, "전투 밖의 턴 이벤트 제외");
log.Begin(true);
log.Turn(hunter);
log.Hit(hunter, skeleton, "저격", new DummyDamageInfo
{
    m_AttackResponse = Response.Death, m_Damage = 32, m_CritDamage = 9, m_DamageType = DamageType.physical
});
Check(Plain().Contains("[1턴]  사냥꾼\n사냥꾼  →  해골    저격\n     치명타  ·  32 물리 피해  ·  사망"), "공격과 결과를 나누고 치명타 중복 합산 방지");
Check(Rich().Contains("<color=#5EE0C0>사냥꾼</color>") && Rich().Contains("<color=#FF7382>해골</color>"), "아군과 적 이름 색상 구분");
Check(Rich().Contains("<color=#FFE1A6>저격</color>") && Rich().Contains("<color=#FFD34F>32 물리 피해</color>") &&
    Rich().Contains("<color=#FFA162>치명타</color>"), "기술, 피해, 치명타 강조");
Check(view.Unread(log) && !view.Update(log, false, out _), "접은 동안 저장하고 새 기록 표시");
view.Toggle();
Check(view.Open && view.Update(log, false, out bool first) && first && !view.Unread(log), "열면 최신 기록 표시");
Check(!view.Update(log, true, out _), "변경 없는 프레임은 갱신 생략");
log.Turn(wolf);
log.Hit(wolf, scholar, "공격", new DummyDamageInfo { m_AttackResponse = Response.Dodge });
Check(Plain().EndsWith("[2턴]  늑대\n늑대  →  학자    공격\n     회피") &&
      Rich().EndsWith("<color=#98D6FF>회피</color>"), "턴 순서와 회피");
Check(view.Update(log, false, out bool scrolled) && !scrolled, "이전 기록을 읽을 때 스크롤 유지");
log.Health(scholar, 6, 15, null);
Check(Rich().EndsWith("<color=#8FEB99>체력 9 회복</color>"), "실제 회복량");
Check(view.Update(log, true, out bool follow) && follow, "맨 아래에서는 새 기록 따라가기");
int before = log.Revision;
log.Health(scholar, 15, 15, null);
log.Health(scholar, 15, 10, null);
Check(log.Revision == before, "변화 없는 체력과 직접 피해 중복 제외");
log.Health(skeleton, 5, -2, "출혈");
Check(Plain().EndsWith("해골  출혈\n     5 피해  ·  사망"), "지속 피해와 사망");
log.Hit(scholar, wolf, "불꽃", new DummyDamageInfo { m_Damage = 8, m_ProfImmune = true, m_DamageType = DamageType.magic });
Check(Plain().EndsWith("8 마법 피해  ·  효과 면역"), "피해와 효과 면역 구분");
log.Hit(scholar, wolf, "동결", new DummyDamageInfo { m_ProfSuccess = true });
Check(Plain().EndsWith("성공"), "피해 없는 기술");
log.Effect(wolf, "빙결");
Check(Plain().EndsWith("성공\n     늑대  빙결 적용") && Rich().Contains("<color=#CFB4FF>빙결</color>"), "상태 효과 들여쓰기와 색상");
log.Flee(hunter, false);
log.Flee(scholar, true);
Check(Plain().EndsWith("사냥꾼  도주\n     도주 실패\n학자  도주\n     도주 성공"), "도주 결과");
view.Toggle();
log.End();
before = log.Revision;
log.End();
log.Effect(scholar, "무시");
Check(!log.Active && log.Revision == before && Plain().EndsWith("전투 종료"), "종료 후 보관 및 중복 종료 방지");
Check(view.Unread(log), "닫은 뒤에도 기록");
log.Begin(true);
log.Turn(Fighter.Ally("학자\n이름"));
Check(Plain().Contains("전투 종료\n[전투 2 시작]\n[1턴]  학자 이름"), "연속 전투와 이름 줄바꿈");
log.Hit(Fighter.Ally("</color>\n< b>"), Fighter.Enemy("<size=90>"), "<i>\r기술", new DummyDamageInfo());
Check(Plain().EndsWith("＜/color＞ ＜ b＞  →  ＜size=90＞    ＜i＞ 기술\n     피해 없음"), "이름과 기술의 서식 태그 및 줄바꿈 무효화");
Check(Regex.Matches(Rich(), "<color=").Count == Regex.Matches(Rich(), "</color>").Count, "색상 태그 닫기");
log.Turn(Fighter.Ally("같은이름", "학자"));
Check(Plain().EndsWith("같은이름 (학자)"), "동명 아군의 직업 표시");
log.Health(Fighter.Ally("같은이름", "학자", 2), 2, 5, null);
Check(Plain().EndsWith("같은이름 (학자) #2  체력 3 회복"), "이름과 직업도 같으면 파티 번호 구분");
view.Toggle();
Check(view.Update(log, false, out bool reopen) && reopen, "다시 열기");
for (int i = 0; i < CombatHistory.Capacity + 5; i++)
    log.Hit(hunter, wolf, $"기록 {i}", new DummyDamageInfo { m_Damage = i });
var lines = Plain().Split('\n');
Check(lines.Length == CombatHistory.Capacity * 2 && lines[0].EndsWith("기록 5") && lines[1] == "     5 피해" &&
      lines[^2].EndsWith($"기록 {CombatHistory.Capacity + 4}"), "기록 상한에서 행동과 결과가 함께 유지됨");
log.End();
var icons = new[] { "Awareness", "miss", "Awareness", "miss" };
var roll = SlotRoll.Capture(icons, 2, 1, "Awareness");
icons[2] = "miss";
Check(roll.Count == 4 && roll.Successes == 2 && roll.Focus == 1 && roll.Icon(2) == "Awareness", "판정 배열 복사와 집중력 유지");
string Pattern(SlotRoll r) => string.Concat(Enumerable.Range(0, r.Count).Select(i => r.Passed(i) ? "O" : "X"));
Check(Pattern(roll) == "OXOX", "게임에 표시된 판정 순서");
Check(SlotRoll.Capture(null, 0, 0) == null && SlotRoll.Capture(Array.Empty<string>(), 0, 0) == null &&
      SlotRoll.Capture(icons, 5, 0) == null, "판정 정보 없는 행동에 가짜 칸을 만들지 않음");
var modified = SlotRoll.Capture(new[] { "miss", "vexxed", "encourage", "darkness", "distract", "illuminate", "scourgeCslot" }, 2, 0);
Check(Pattern(modified) == "XXOXXOX", "격려, 감전, 어둠, 방해, 조명, 스커지 적용");
var focus = SlotRoll.Capture(new[] { "Strength", "Strength" }, 2, 2, "Strength");
Check(Pattern(focus) == "OO" && focus.Summary == "2/2 성공", "집중력으로 전부 성공");
log.Action(hunter, "함정 해제", "함정 해제 성공", roll);
Check(!log.Active && log.Entries.Last().Roll == roll && Plain().EndsWith("사냥꾼  함정 해제\n     2/4 성공  ·  함정 해제 성공"), "던전 판정 기록");
log.Action(scholar, "신의 수염 사용");
log.Quest("무덤 탐사");
Check(!log.Active && Plain().EndsWith("학자  신의 수염 사용\n퀘스트 완료  무덤 탐사"), "전투 밖 아이템과 퀘스트 기록");
log.Begin(true);
var attack = SlotRoll.Capture(new[] { "Strength", "Strength", "miss" }, 2, 0, "Strength");
log.Hit(hunter, wolf, "공격", new DummyDamageInfo { m_Damage = 15, m_DamageType = DamageType.physical }, attack);
Check(Pattern(log.Entries.Last().Roll) == "OOX" && Plain().EndsWith("2/3 성공  ·  15 물리 피해"), "공격 판정과 피해를 같은 항목으로 기록");
log.Hit(hunter, skeleton, "공격", new DummyDamageInfo { m_AttackResponse = Response.Dodge }, focus);
Check(Plain().EndsWith("2/2 성공  ·  회피"), "굴림 성공과 상대 회피를 별도 표시");
log.Flee(scholar, false, roll);
Check(Plain().EndsWith("2/4 성공  ·  도주 실패"), "도주 판정");
Check(log.Entries.Count() == CombatHistory.Capacity, "월드맵과 전투 통합 보관 상한");
CombatLog.CheckActions(Check);
Console.WriteLine($"모험 기록 모의 테스트 {count}개 통과");

// Only the resolved hit fields read by the formatter are needed outside the game.
internal class DummyDamageInfo
{
    internal DamageType m_DamageType;
    internal Response m_AttackResponse;
    internal bool m_ProfImmune, m_ProfSuccess;
    internal int m_Damage, m_CritDamage;
}

namespace GridEditor
{
    internal class FTK_weaponStats2
    {
        internal enum DamageType { none, physical, magic }
    }
}

internal class CharacterDummy : GameObjectStub
{
    public void PlayCharacterAbilityEventRPC() { }
    internal enum AttackResponse
    {
        None, Block, MagicBlock, Dodge, Damaged, DamagedHeavy, Death, SteadFast, HarmlessAttack,
        Reflect, ResistDeath, ResistDeathSanctum, Protect, Petrify, BlackHole, Shield, PetrifyBreak, PetrifyBreakSanctum
    }
}
