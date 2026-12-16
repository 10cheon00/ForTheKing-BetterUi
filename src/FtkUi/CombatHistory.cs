using System;
using System.Collections.Generic;
using Response = CharacterDummy.AttackResponse;
using DamageType = GridEditor.FTK_weaponStats2.DamageType;

namespace FtkUi
{
    // Snapshot the resolved slots before the next roll reuses the game's UI.
    internal sealed class SlotRoll
    {
        private readonly string[] icons;
        internal readonly int Successes, Focus;
        internal readonly string Stat;
        internal int Count => icons.Length;
        internal string Summary => $"{Successes}/{Count} 성공";
        internal string Icon(int i) => i < Focus && !string.IsNullOrEmpty(Stat) ? Stat : icons[i];

        private SlotRoll(string[] values, int successes, int focus, string stat)
        {
            icons = (string[])values.Clone();
            Successes = successes;
            Focus = Math.Min(successes, Math.Max(0, focus));
            Stat = stat;
        }

        internal static SlotRoll Capture(string[] values, int successes, int focus, string stat = null) =>
            values == null || values.Length == 0 || successes < 0 || successes > values.Length
                ? null : new SlotRoll(values, successes, focus, stat);

        // The total comes from the resolver, never from damage or the animation counter.
        internal bool Passed(int i) => i < Focus || (Successes > 0 && Icon(i) is not
            (null or "" or "miss" or "darkness" or "vexxed" or "distract" or "badweather" or "scourgeCslot" or "deadslot"));
    }

    internal sealed class CombatHistory
    {
        internal const int Capacity = 120;
        private const string Gold = "EFC783";
        private const string Skill = "FFE1A6";
        private const string Damage = "FFD34F";
        private const string Critical = "FFA162";
        private const string Recovery = "8FEB99";
        private const string Defense = "98D6FF";
        private const string Status = "CFB4FF";
        private const string Danger = "FF7382";
        private const string Indent = "     ";
        private const string Separator = "  ·  ";
        internal sealed class Entry
        {
            internal string Heading;
            internal string Result;
            internal SlotRoll Roll;
        }

        private readonly Queue<Entry> entries = new Queue<Entry>(Capacity);
        internal IEnumerable<Entry> Entries => entries;
        private int battle;
        private int turn;
        internal int Revision { get; private set; }
        internal bool Active { get; private set; }

        // Only the formatter can introduce tags and line breaks, including in multiplayer.
        private static string Paint(string color, string value)
        {
            var text = (value ?? "").Replace('<', '＜').Replace('>', '＞').Replace('\r', ' ').Replace('\n', ' ');
            return $"<color=#{color}>{text}</color>";
        }

        internal struct Fighter
        {
            private readonly string label;
            private Fighter(string color, string name) => label = Paint(color, name);
            internal static Fighter Ally(string name, string job = null, int slot = 0)
            {
                if (string.IsNullOrEmpty(name))
                    name = "아군";
                if (!string.IsNullOrEmpty(job))
                    name += $" ({job})";
                if (slot > 0)
                    name += $" #{slot}";
                return new Fighter("5EE0C0", name);
            }
            internal static Fighter Enemy(string name) => new Fighter(Danger, string.IsNullOrEmpty(name) ? "적" : name);
            public override string ToString() => label ?? "알 수 없음";
        }

        internal void Begin(bool combat)
        {
            End();
            if (!combat)
                return;
            Active = true;
            turn = 0;
            Write(Paint(Gold, $"[전투 {++battle} 시작]"));
        }

        internal void End()
        {
            if (Active)
                Write(Paint(Gold, "전투 종료"));
            Active = false;
        }

        private void Write(string heading, string result = null, SlotRoll roll = null, bool outsideCombat = false)
        {
            if (!Active && !outsideCombat)
                return;
            // Keep a complete action and its outcome together when the log rolls over.
            if (entries.Count == Capacity)
                entries.Dequeue();
            if (roll != null)
                result = Paint(Defense, roll.Summary) + (string.IsNullOrEmpty(result) ? "" : Separator + result);
            entries.Enqueue(new Entry { Heading = heading, Result = result, Roll = roll });
            Revision++;
        }

        internal void Action(Fighter actor, string action, string outcome = null, SlotRoll roll = null)
        {
            if (!string.IsNullOrEmpty(action))
                Write($"{actor}  {Paint(Skill, action)}", string.IsNullOrEmpty(outcome) ? null : Paint(Gold, outcome),
                    roll, outsideCombat: true);
        }

        internal void Quest(string description) =>
            Write(Paint(Recovery, "퀘스트 완료") + "  " + Paint(Skill, description), outsideCombat: true);

        internal void Turn(Fighter actor) => Write(Paint(Gold, $"[{++turn}턴]") + "  " + actor);

        internal void Flee(Fighter actor, bool success, SlotRoll roll = null) =>
            Write($"{actor}  {Paint(Skill, "도주")}", success ? Paint(Recovery, "도주 성공") : Paint(Danger, "도주 실패"), roll);

        internal void Effect(Fighter target, string effect) =>
            Write($"{Indent}{target}  {Paint(Status, effect)} 적용");

        internal void Hit(Fighter actor, Fighter target, string skill, DummyDamageInfo hit, SlotRoll roll = null)
        {
            string response = hit.m_AttackResponse switch
            {
                Response.Dodge => "회피",
                Response.Block => "방어",
                Response.MagicBlock => "마법 저항",
                Response.SteadFast => "피해 무효",
                Response.Reflect => "반사",
                Response.Protect => "보호",
                Response.Shield => "보호막",
                Response.Petrify => "석화",
                Response.PetrifyBreak => "석화 해제",
                Response.BlackHole => "전투에서 제거",
                Response.Death => "사망",
                Response.ResistDeath => "죽음 저항",
                Response.ResistDeathSanctum or Response.PetrifyBreakSanctum => "성소 발동",
                _ => ""
            };
            var results = new List<string>(4);
            if (hit.m_Damage > 0)
            {
                if (hit.m_CritDamage > 0)
                    results.Add(Paint(Critical, "치명타"));
                var damage = hit.m_DamageType switch
                {
                    DamageType.physical => "물리 피해",
                    DamageType.magic => "마법 피해",
                    _ => "피해"
                };
                results.Add(Paint(Damage, $"{hit.m_Damage} {damage}"));
            }
            if (response.Length != 0)
            {
                var color = hit.m_AttackResponse switch
                {
                    Response.Death or Response.BlackHole => Danger,
                    Response.Petrify or Response.PetrifyBreak or Response.PetrifyBreakSanctum => Status,
                    _ => Defense
                };
                results.Add(Paint(color, response));
            }
            if (hit.m_ProfImmune)
                results.Add(Paint(Defense, "효과 면역"));
            if (results.Count == 0)
                results.Add(hit.m_ProfSuccess ? Paint(Recovery, "성공") : Paint(Defense, "피해 없음"));

            Write($"{actor}  →  {target}    {Paint(Skill, skill)}", string.Join(Separator, results.ToArray()), roll);
        }

        internal void Health(Fighter target, int before, int after, string cause)
        {
            int change = Math.Max(0, after) - Math.Max(0, before);
            if (change > 0)
                Write($"{Indent}{target}  " + Paint(Recovery, $"체력 {change} 회복"));
            else if (change < 0 && cause != null)
                Write($"{target}  {Paint(Status, cause)}", Paint(Damage, $"{-change} 피해") +
                      (after <= 0 ? Separator + Paint(Danger, "사망") : ""));
        }
    }

    internal sealed class CombatLogView
    {
        private int shownRevision = -1;
        private bool justOpened;
        internal bool Open { get; private set; }
        internal bool Unread(CombatHistory history) =>
            !Open && history.Revision > 0 && shownRevision != history.Revision;

        internal void Toggle()
        {
            Open = !Open;
            justOpened = Open;
        }

        internal bool Update(CombatHistory history, bool atBottom, out bool follow)
        {
            follow = false;
            if (!Open || (!justOpened && shownRevision == history.Revision))
                return false;
            follow = justOpened || atBottom;
            justOpened = false;
            shownRevision = history.Revision;
            return true;
        }
    }
}
