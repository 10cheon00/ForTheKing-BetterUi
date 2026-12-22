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
            PanelDrag.Configure(Config);
            harmony = Harmony.CreateAndPatchAll(typeof(Plugin).Assembly, PluginInfo.PLUGIN_GUID);
            var buildId = typeof(Plugin).Module.ModuleVersionId.ToString("N").Substring(0, 8);
            status = new GUIContent($"BetterUI v{PluginInfo.PLUGIN_VERSION} [{buildId}] ON");
            Logger.LogInfo(status.text);
        }

        private void OnDestroy()
        {
            DeveloperMode.Stop();
            GameSpeed.Stop();
            PartyMarkers.Stop();
            CombatLog.Stop();
            BattleSpectator.Stop();
            PartyOverview.Stop();
            harmony?.UnpatchSelf();
            DamagePreview.RemovePanel();
        }

        private void LateUpdate()
        {
            PanelDrag.CheckReset(DeveloperMode.Blocking);
            GameSpeed.Update();
            PartyMarkers.Refresh();
            BattleSpectator.Refresh();
            CombatLog.Refresh();
            DeveloperMode.Refresh();
            PartyOverview.Refresh();
        }

        private void OnGUI()
        {
            if (status == null || GameSpeed.Active || Event.current.type != EventType.Repaint)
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

            style.fontSize = Mathf.Clamp(Screen.height / 72, 13, 30);
            var size = style.CalcSize(status);
            GUI.Label(new Rect(Screen.width - size.x - 8f, 8f, size.x, size.y), status, style);
        }
    }
}
