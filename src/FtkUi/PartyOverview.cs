using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FtkUi
{
    [HarmonyPatch]
    internal static class PartyOverview
    {
        private static GameLogic game;
        private static PartyOverviewPanel panel;
        private static bool open;
        private static float nextRefresh;
        private static int closedFrame = -1;
        internal static bool Blocking => open || closedFrame == Time.frameCount || DeveloperMode.Blocking;
        internal static bool Open => open;
        internal static bool NativeInput => open && panel.Live;
        internal static bool CanControl(bool owner, bool turn, bool available) => owner && turn && available;

        [HarmonyPrefix, HarmonyPatch(typeof(uiPlayerInventory), "OnLeftCycle")]
        private static bool LeftCycle() => !open;

        [HarmonyPrefix, HarmonyPatch(typeof(uiPlayerInventory), "OnRightCycle")]
        private static bool RightCycle() => !open;

        [HarmonyPostfix, HarmonyPatch(typeof(FTKHub), nameof(FTKHub.EnterFahrul))]
        private static void Start()
        {
            DeveloperMode.Stop();
            Stop();
            game = GameLogic.Instance;
        }

        private static bool PlainTab => Input.GetKey(KeyCode.Tab) &&
            !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift) &&
            !Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl) &&
            !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt);

        // The original NextLocation action is also bound to Tab. Leave Shift+Tab
        // and any separately remapped camera keys alone when the sheet is closed.
        [HarmonyPrefix, HarmonyPatch(typeof(CharacterOverworld), "OverworldCameraControl")]
        private static bool CameraCycle() => !Blocking && !(game && PlainTab);

        [HarmonyPostfix, HarmonyPatch(typeof(FTKInput), "Update")]
        private static void IgnoreClicks(FTKInput __instance)
        {
            if (Blocking && !NativeInput)
                __instance.ResetLeftClick();
        }

        internal static bool Busy(FTKUI ui)
        {
            var chat = uiChatBox.Instance;
            var dialog = uiSystemDialog.Instance;
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            return ui.IsModal || (chat && chat.IsTextInputInFocus()) ||
                (selected && selected.GetComponent<InputField>()) ||
                (uiOptionsMenu.Instance && uiOptionsMenu.Instance.m_Showing) ||
                (dialog && ((dialog.m_DialogRoot && dialog.m_DialogRoot.gameObject.activeInHierarchy) ||
                            (dialog.m_BugFormRoot && dialog.m_BugFormRoot.gameObject.activeInHierarchy)));
        }

        internal static void Refresh()
        {
            if (DeveloperMode.Blocking)
                return;
            if (!game || game.m_GameAborted)
            {
                if (panel != null)
                    Stop();
                return;
            }
            bool toggle = Input.GetKeyDown(KeyCode.Tab) && PlainTab;
            if (!open && !toggle)
                return;
            var ui = FTKUI.Instance;
            var hub = FTKHub.Instance;
            if (!ui || !ui.m_MainCanvas || !hub || hub.m_CharacterOverworlds == null || (!NativeInput && Busy(ui)) ||
                (open && (!panel.Root || !panel.Root.gameObject.activeInHierarchy ||
                    panel.Root.parent != ui.m_MainCanvas || toggle || Input.GetKeyDown(KeyCode.Escape))))
            {
                Close();
                return;
            }
            if (!open)
            {
                if (panel == null || !panel.Root || panel.Root.parent != ui.m_MainCanvas)
                {
                    var hud = uiGameTrackerHUD.Instance;
                    if (!hud || !hud.m_CurrentDay || !hud.m_CurrentDay.font)
                        return;
                    panel?.Remove();
                    panel = new PartyOverviewPanel(ui.m_MainCanvas, hud.m_CurrentDay.font, Close);
                }
                panel.Root.gameObject.SetActive(true);
                open = true;
                nextRefresh = 0f;
            }
            try
            {
                if (Time.realtimeSinceStartup >= nextRefresh)
                {
                    nextRefresh = Time.realtimeSinceStartup + 0.5f;
                    if (!panel.Sync(hub.m_CharacterOverworlds))
                    {
                        Close();
                        return;
                    }
                }
                panel.Refresh();
            }
            catch
            {
                // A missing game asset or an encounter unloading must never trap input.
                Close();
                panel?.Remove();
                panel = null;
                throw;
            }
        }

        private static void Close()
        {
            if (!open)
                return;
            open = false;
            closedFrame = Time.frameCount;
            panel.Hide();
            panel = null;
        }

        internal static void Stop()
        {
            Close();
            panel?.Remove();
            panel = null;
            game = null;
        }
    }

    // FTKInput has overloads with a Rewired controller argument. Match both
    // without adding a dependency on the game's controller library.
    [HarmonyPatch]
    internal static class PartyOverviewInput
    {
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> Targets()
        {
            // Native confirm and cancel also go straight to the controller in Update.
            yield return AccessTools.Method(typeof(FTKInputFocus), "Update");
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(FTKInput)))
                if (method.Name == "GetButtonDown" || method.Name == "CheckSkipClick")
                    yield return method;
        }

        [HarmonyPrefix]
        internal static bool AllowGameInput() => !PartyOverview.Blocking || PartyOverview.NativeInput;
    }

    // The single-string overload forwards to this overload. Only allow the
    // weapon detail modifier through while inspecting another player's turn.
    [HarmonyPatch]
    internal static class PartyOverviewHeldInput
    {
        [HarmonyTargetMethods]
        private static IEnumerable<MethodBase> Targets()
        {
            foreach (var method in AccessTools.GetDeclaredMethods(typeof(FTKInput)))
                if (method.Name == "GetButton" && method.GetParameters().Length == 2)
                    yield return method;
        }

        [HarmonyPrefix]
        internal static bool AllowHeld(string __1) => PartyOverviewInput.AllowGameInput() ||
            (PartyOverview.Open && __1 == "WeaponInfo");
    }
}
