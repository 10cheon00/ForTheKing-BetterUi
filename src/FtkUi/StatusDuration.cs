namespace FtkUi
{
    internal static class StatusDuration
    {
        internal static string Suffix(int turns, int length, bool death, bool protectedBySanctum)
        {
            if (turns <= 0)
                return "";
            string outcome = !death ? "해제" : protectedBySanctum ? "발동" : "사망";
            string qualifier = turns == length ? "최소 " : "";
            return $" ({outcome}까지 {qualifier}{turns}턴)";
        }

        internal static int PoisonTurns(int level, int period, int elapsed)
        {
            if (level <= 0 || period <= 0 || elapsed < 0 || elapsed >= period)
                return 0;
            return level * period - elapsed;
        }

        internal static int CountTurns(int length, System.Func<int, float> time, System.Func<int, bool> isOwner,
            bool endsOnTurn, float remaining, float interval, int count)
        {
            if (length < 2 || count <= 0)
                return 0;
            if (!endsOnTurn && (!IsPositiveTime(remaining) || (count > 1 && !IsPositiveTime(interval))))
                return 0;

            // Entry zero is acting now. UpdateProficiency fires at most once per advance
            // and resets the timer without carrying excess elapsed time into the next tick.
            float previous = 0f;
            for (int i = 1; i < length; i++)
            {
                float next = time(i);
                if (next < previous || float.IsNaN(next) || float.IsInfinity(next))
                    return 0;
                float elapsed = next - previous;
                previous = next;
                if (endsOnTurn)
                {
                    if (isOwner(i))
                        return i;
                    continue;
                }

                remaining -= elapsed;
                if (remaining > 0f)
                    continue;
                if (--count == 0)
                    return i;
                remaining = interval;
            }

            // The next turn outside the known timeline is only a lower bound.
            return length;
        }

        private static bool IsPositiveTime(float time) => time > 0f && !float.IsInfinity(time);
    }
}
