using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace FtkUi
{
    [BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private Harmony harmony;
        private GUIContent status;
        private GUIStyle style;

        private void Awake()
        {
            harmony = Harmony.CreateAndPatchAll(typeof(Plugin).Assembly, PluginInfo.PLUGIN_GUID);
            var buildId = typeof(Plugin).Module.ModuleVersionId.ToString("N").Substring(0, 8);
            status = new GUIContent($"BetterUI v{PluginInfo.PLUGIN_VERSION} [{buildId}] ON");
            Logger.LogInfo(status.text);
        }

        private void OnDestroy()
        {
            harmony?.UnpatchSelf();
            DayNightForecast.RemoveLabel();
            DamagePreview.RemovePanel();
        }

        private void OnGUI()
        {
            if (status == null || Event.current.type != EventType.Repaint)
                return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    padding = new RectOffset(8, 8, 4, 4)
                };
                style.normal.textColor = new Color(0.6f, 1f, 0.7f);
            }

            // Leave the timeline and its right-hand hourglass clear on the world map.
            bool belowTimeline = DayNightForecast.IsVisible;
            style.fontSize = Mathf.Clamp(Screen.height / (belowTimeline ? 90 : 72), 13, 30);
            var size = style.CalcSize(status);
            float right = belowTimeline ? Screen.height / 12f : 8f;
            float top = belowTimeline ? Screen.height / 25f : 8f;
            GUI.Label(new Rect(Screen.width - size.x - right, top, size.x, size.y), status, style);
        }
    }
}
