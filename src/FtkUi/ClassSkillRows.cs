using System;
using System.Collections.Generic;

namespace FtkUi
{
    internal static class ClassSkillLayout
    {
        // Leave space for the class frame and the tooltip's protruding title.
        internal static float Side(float left, float right, float screenWidth, float width)
        {
            const float gap = 24, margin = 12;
            float x = screenWidth - right >= left ? right + gap : left - gap - width;
            return Math.Max(margin, Math.Min(x, screenWidth - width - margin));
        }

        internal static float Top(float y, float screenHeight, float height) =>
            Math.Max(32, Math.Min(y - height * .5f, screenHeight - height - 12));
    }

    // A soft wrap adds a visual line, but only a newline starts a new ability.
    internal sealed class ClassSkillRows
    {
        private readonly string[] titles, details;
        private readonly int[] starts;
        private readonly int length;

        internal ClassSkillRows(string text, Dictionary<string, string> descriptions)
        {
            length = text.Length;
            titles = text.Split('\n');
            details = new string[titles.Length];
            starts = new int[titles.Length];
            int start = 0;
            for (int i = 0; i < titles.Length; i++)
            {
                starts[i] = start;
                start += titles[i].Length + 1;
                titles[i] = titles[i].Trim();
                descriptions.TryGetValue(titles[i], out details[i]);
            }
        }

        internal int Find(int character)
        {
            if (character < 0 || character >= length) return -1;
            for (int i = starts.Length - 1; i >= 0; i--)
                if (character >= starts[i])
                    return string.IsNullOrEmpty(details[i]) ? -1 : i;
            return -1;
        }

        internal string Title(int row) => titles[row];
        internal string Detail(int row) => details[row];
    }
}
