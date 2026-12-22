using System;
using FtkUi;
using Button = uiBattleButton.BattleButtonType;

int checks = 0;
void Check(bool ok, string name)
{
    if (!ok)
        throw new Exception(name);
    checks++;
}

var player = new BattleWatchState();
var watcher = new BattleWatchState();
const int owner = 7, actor = 1, turn = 824;
var attack = BattleChoice.FromButton(Button.attack, -1, 2, -1, 0, 4);
Check(player.Prepare(attack, 0) == null, "no broadcast outside a turn");
player.Begin(owner, actor, turn);
watcher.Begin(owner, actor, turn);

int[] Send(BattleChoice choice, float now)
{
    var data = player.Prepare(choice, now);
    Check(data != null, $"expected update at {now}");
    player.Sent(choice, now);
    watcher.Receive(data, owner, now);
    Check(watcher.Current(now).Same(choice), $"round trip at {now}");
    return data;
}

Send(BattleChoice.Choosing, 0);
Check(player.Prepare(attack, 0.01f) == null, "merge fast changes");
Send(attack, 0.1f);
Check(watcher.Current(0.1f).Action == WatchAction.Attack, "basic attack");
var skill = BattleChoice.FromButton(Button.proficiency, 52, 2, -1, 1, 4);
Send(skill, 0.2f);
Check(watcher.Current(0.2f).Skill == 52, "skill before confirmation");
skill.TargetIndex = 0;
Send(skill, 0.3f);
skill.Focus = 3;
Send(skill, 0.4f);
skill.Focus = 0;
var packet = Send(skill, 0.5f);
Send(BattleChoice.Choosing, 0.6f);
Check(watcher.Current(0.6f).Skill == 0, "cancel clears previous skill");
Send(default, 0.61f);
Check(player.Prepare(default, 2) == null, "no repeated close");

watcher.Receive(packet, owner + 1, 2);
Check(watcher.Current(2).Action == WatchAction.Hidden, "unrelated sender");
watcher.Begin(owner, actor + 1, turn);
watcher.Receive(packet, owner, 2);
Check(watcher.Current(2).Action == WatchAction.Hidden, "other character of same player");
watcher.Begin(owner, actor, turn + 1);
watcher.Receive(packet, owner, 2);
Check(watcher.Current(2).Action == WatchAction.Hidden, "old turn");
watcher.Begin(owner, actor, turn);
foreach (var bad in new object[] { null, "unrelated", new int[8], new int[10] })
{
    watcher.Receive(bad, owner, 2);
    Check(watcher.Current(2).Action == WatchAction.Hidden, "invalid payload");
}
foreach (var (index, value) in new[] { (0, 0), (3, 100), (4, -1), (7, -1), (7, 5), (8, 100) })
{
    var bad = (int[])packet.Clone();
    bad[index] = value;
    watcher.Receive(bad, owner, 2);
    Check(watcher.Current(2).Action == WatchAction.Hidden, "invalid field " + index);
}

Send(attack, 3);
watcher.Begin(owner, actor, turn);
Check(player.Prepare(attack, 3.2f) == null, "skip identical state");
Send(attack, 4);
Check(watcher.Current(6.9f).Same(attack), "recovered after missed open");
Check(watcher.Current(7).Action == WatchAction.Hidden, "timeout");
Send(attack, 8);
watcher.Begin(0, 0, 0);
watcher.Receive(packet, owner, 8);
Check(watcher.Current(8).Action == WatchAction.Hidden, "end of combat clears and rejects");

foreach (var (button, action) in new[] { (Button.reload, WatchAction.Reload),
    (Button.equipweapon, WatchAction.Equip), (Button.revive, WatchAction.Revive),
    (Button.partyheal, WatchAction.Heal), (Button.proficiency, WatchAction.Choosing) })
{
    var utility = BattleChoice.FromButton(button, -1, 5, -1, 2, 4);
    Check(utility.Same(new BattleChoice { Action = action }), "no stale attack data for " + button);
}
foreach (var (button, action) in new[] { (Button.flee, WatchAction.Flee),
    (Button.shieldtaunt, WatchAction.Taunt) })
{
    var utility = BattleChoice.FromButton(button, -1, 5, -1, 6, 3);
    Check(utility.Same(new BattleChoice { Action = action, Focus = 3, Slots = 3 }), "self action " + button);
}
Check(BattleChoice.FromButton(Button.attackcrit, -1, 2, -1, -1, 4).Same(attack), "critical attack");
var loop = new BattleLoopback();
Check(loop.Update(attack, 0).Same(attack), "local mirror shows actual choice");
Check(loop.Update(skill, .1f).Same(skill), "local mirror switches skill");
Check(loop.Update(attack, .2f, false).Same(skill), "disconnected observer keeps last received choice");
Check(loop.Update(attack, 3.2f, false).Action == WatchAction.Hidden, "simulated disconnect expires");
Check(loop.Update(attack, 4.3f).Same(attack), "heartbeat recovers after reconnect");
loop.NextTurn();
Check(loop.Update(default, 4.4f).Action == WatchAction.Hidden, "new turn drops previous choice");
Check(loop.Update(BattleChoice.Choosing, 4.5f).Same(BattleChoice.Choosing), "sample cancellation");
Console.WriteLine($"아군 전투 관전 모의 테스트 {checks}개 통과");
checks = 0;
float[] timeline = { 0, 2, 4, 7, 9 };
int Turns(float remaining, int count = 1, bool own = false) =>
    StatusDuration.CountTurns(timeline.Length, i => timeline[i], i => i == 2, own, remaining, 2, count);
Check(Turns(0, 1, true) == 2, "end on owner turn");
Check(Turns(5, 2) == 4, "repeated effect uses timeline");
Check(Turns(0) == 0 && Turns(float.NaN) == 0, "unknown duration");
Check(StatusDuration.Suffix(Turns(20), 5, false, false) == " (해제까지 최소 5턴)", "timeline lower bound");
Check(StatusDuration.Suffix(Turns(5), 5, true, false) == " (사망까지 3턴)", "death mark");
Check(StatusDuration.Suffix(Turns(5), 5, true, true) == " (발동까지 3턴)", "protected death mark");
Check(StatusDuration.Suffix(0, 5, false, false) == "", "no duration suffix");
Check(StatusDuration.PoisonTurns(2, 3, 2) == 4, "poison duration");
timeline[2] = 1;
Check(Turns(5) == 0, "unordered timeline");
Console.WriteLine($"상태이상 모의 테스트 {checks}개 통과");

internal class uiBattleButton
{
    internal enum BattleButtonType { flee, shieldtaunt, attack, attackcrit, proficiency, equipweapon, partyheal, reload, revive }
}
