using System;
using ButtonType = uiBattleButton.BattleButtonType;

namespace FtkUi
{
    internal enum WatchAction { Hidden, Choosing, Attack, Skill, Flee, Taunt, Equip, Heal, Reload, Revive }

    internal struct BattleChoice
    {
        internal WatchAction Action;
        internal int Skill, TargetIndex, TargetOwner, Focus, Slots;

        internal static BattleChoice Choosing => new BattleChoice { Action = WatchAction.Choosing };

        internal static BattleChoice FromButton(ButtonType button, int skill, int targetIndex, int targetOwner,
            int focus, int slots)
        {
            var action = button switch
            {
                ButtonType.attack or ButtonType.attackcrit => WatchAction.Attack,
                ButtonType.proficiency when skill >= 0 => WatchAction.Skill,
                ButtonType.flee => WatchAction.Flee,
                ButtonType.shieldtaunt => WatchAction.Taunt,
                ButtonType.equipweapon => WatchAction.Equip,
                ButtonType.partyheal => WatchAction.Heal,
                ButtonType.reload => WatchAction.Reload,
                ButtonType.revive => WatchAction.Revive,
                _ => WatchAction.Choosing
            };
            bool targeted = action == WatchAction.Attack || action == WatchAction.Skill;
            // Utility buttons can leave the previous attack profile in the game's HUD.
            if (!targeted && action != WatchAction.Flee && action != WatchAction.Taunt)
                slots = 0;
            return new BattleChoice
            {
                Action = action,
                Skill = action == WatchAction.Skill ? skill : 0,
                TargetIndex = targeted ? targetIndex : 0,
                TargetOwner = targeted ? targetOwner : 0,
                Slots = Math.Max(0, slots),
                Focus = Math.Max(0, Math.Min(focus, slots))
            };
        }

        internal bool Same(BattleChoice other) => Action == other.Action && Skill == other.Skill &&
            TargetIndex == other.TargetIndex && TargetOwner == other.TargetOwner &&
            Focus == other.Focus && Slots == other.Slots;
    }

    // The controller and observers share the encounter's turn token. Never accept
    // a choice from another player, another character they own, or an older turn.
    internal sealed class BattleWatchState
    {
        private const int Signature = 0x42555701;
        private int owner, actor, turn;
        private BattleChoice lastSent, received;
        private float nextSend, resend, expires;

        internal void Begin(int ownerId, int actorIndex, int turnToken)
        {
            owner = ownerId;
            actor = actorIndex;
            turn = turnToken;
            lastSent = received = default;
            nextSend = resend = expires = 0f;
        }

        internal int[] Prepare(BattleChoice choice, float now)
        {
            if (owner <= 0)
                return null;
            // Coalesce rapid hovers, but never delay a close. A periodic snapshot
            // also covers peers who reached the turn after the first selection.
            if (choice.Action == WatchAction.Hidden)
            {
                if (lastSent.Action == WatchAction.Hidden)
                    return null;
            }
            else if (now < nextSend || (choice.Same(lastSent) && now < resend))
                return null;

            return new[] { Signature, actor, turn, (int)choice.Action, choice.Skill, choice.TargetIndex,
                choice.TargetOwner, choice.Focus, choice.Slots };
        }

        internal void Sent(BattleChoice choice, float now)
        {
            lastSent = choice;
            nextSend = now + 0.07f;
            resend = now + 1f;
        }

        internal void Receive(object payload, int sender, float now)
        {
            if (owner <= 0 || sender != owner || !(payload is int[] data) || data.Length != 9 ||
                data[0] != Signature || data[1] != actor || data[2] != turn ||
                data[3] < 0 || data[3] > (int)WatchAction.Revive || data[4] < 0 ||
                data[7] < 0 || data[7] > data[8] || data[8] > 32)
                return;
            received = new BattleChoice
            {
                Action = (WatchAction)data[3], Skill = data[4], TargetIndex = data[5],
                TargetOwner = data[6], Focus = data[7], Slots = data[8]
            };
            expires = now + 3f;
        }

        internal BattleChoice Current(float now) => now < expires ? received : default;
    }
}
