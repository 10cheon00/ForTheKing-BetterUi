namespace FtkUi
{
    // Two independent endpoints, with the same wire format and timers as online play.
    // No Photon callbacks, player IDs or live combat state are modified.
    internal sealed class BattleLoopback
    {
        private readonly BattleWatchState sender = new BattleWatchState();
        private readonly BattleWatchState observer = new BattleWatchState();
        private int turn;

        internal BattleLoopback() => NextTurn();

        internal void NextTurn()
        {
            sender.Begin(1, 0, ++turn);
            observer.Begin(1, 0, turn);
        }

        internal BattleChoice Update(BattleChoice choice, float now, bool connected = true)
        {
            var packet = sender.Prepare(choice, now);
            if (packet != null)
            {
                sender.Sent(choice, now);
                if (connected)
                    observer.Receive(packet, 1, now);
            }
            return observer.Current(now);
        }
    }
}
