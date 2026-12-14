using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using TimeOfDay = TimeOfDayProperties.TimeOfDay;

namespace FtkUi
{
    [HarmonyPatch(typeof(uiGameTrackerHUD), nameof(uiGameTrackerHUD.SetCurrentGameTimeDisplay))]
    internal static class DayNightForecast
    {
        private static Text label;

        internal static bool IsVisible => label && label.isActiveAndEnabled && !string.IsNullOrEmpty(label.text);

        [HarmonyPostfix]
        private static void UpdateForecast(uiGameTrackerHUD __instance)
        {
            var day = __instance.m_CurrentDay;
            var hub = FTKHub.Instance;
            var clock = hub ? hub.m_TimeOfDayProperties : null;
            var flow = GameFlow.Instance;
            var forecast = day && clock && flow
                ? GetForecast(clock.m_TimeOfDayForRound, flow.TimeIndex)
                : null;

            if (forecast == null)
            {
                if (label)
                    label.text = string.Empty;
                return;
            }

            if (!label || label.transform.parent != day.transform)
            {
                RemoveLabel();
                label = CreateLabel(day);
            }

            label.font = day.font;
            label.text = forecast;
        }

        internal static string GetForecast(TimeOfDay[] schedule, int current)
        {
            if (schedule == null || current < 0 || current >= schedule.Length)
                return null;

            // Follow the timeline even while the previous round's lighting is fading out.
            bool isNight = schedule[current] == TimeOfDay.Night;
            for (int rounds = 1; rounds < schedule.Length; rounds++)
            {
                var next = schedule[(current + rounds) % schedule.Length];
                if ((next == TimeOfDay.Night) != isNight)
                    return $"{(isNight ? "낮" : "밤")}까지 {rounds}라운드";
            }

            return null;
        }

        private static Text CreateLabel(Text day)
        {
            var obj = new GameObject("BetterUI Day/Night", typeof(RectTransform), typeof(Text), typeof(Shadow));
            var text = obj.GetComponent<Text>();
            var rect = text.rectTransform;
            rect.SetParent(day.rectTransform, false);
            // The date uses half-scale units. Keep the left edge fixed as the count changes.
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(66f, 0f);
            rect.sizeDelta = new Vector2(336f, 68f);
            text.alignment = TextAnchor.MiddleLeft;
            text.fontSize = 48;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 36;
            text.resizeTextMaxSize = 48;
            text.raycastTarget = false;
            text.color = new Color(1f, 0.9f, 0.65f);
            obj.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);
            return text;
        }

        internal static void RemoveLabel()
        {
            if (label)
                Object.Destroy(label.gameObject);
            label = null;
        }
    }
}
