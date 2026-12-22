using UnityEngine;

namespace FtkUi
{
    internal static class DeveloperMode
    {
        private static DeveloperPanel panel;
        private static GameLogic game;
        private static RectTransform canvas;
        private static int closedFrame = -1;
        private static BattleWatchPanel mirror;
        private static BattleLoopback loop;
        private static CharacterOverworld actor;
        private static uiBattleButton selected;
        internal static bool Mirroring => mirror != null;
        internal static bool Blocking => panel != null || closedFrame == Time.frameCount;

        internal static void Refresh()
        {
            bool toggle = Input.GetKeyDown(KeyCode.F8) &&
                (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
            if (panel == null && !Mirroring && !toggle)
                return;

            var current = GameLogic.Instance;
            var ui = FTKUI.Instance;
            var hub = FTKHub.Instance;
            if (!GameSpeed.Active || !current || current.m_GameAborted || current.IsMultiplayer() ||
                !ui || !ui.m_MainCanvas || !hub || hub.m_CharacterOverworlds == null ||
                ((panel != null || Mirroring) &&
                    (current != game || canvas != ui.m_MainCanvas || !canvas.gameObject.activeInHierarchy)))
            {
                Stop();
                return;
            }

            try
            {
                if (PartyOverview.Open || PartyOverview.Busy(ui))
                {
                    if (Mirroring)
                        mirror.Hide();
                    else
                        Stop();
                    return;
                }
                if (toggle && (panel != null || Mirroring))
                {
                    Stop();
                    return;
                }
                if (Mirroring)
                {
                    UpdateMirror(ui);
                    return;
                }
                if (panel == null)
                {
                    var hud = uiGameTrackerHUD.Instance;
                    if (!hud || !hud.m_CurrentDay || !hud.m_CurrentDay.font ||
                        !hub.m_CharacterOverworlds.Exists(p => p && p.m_CharacterStats))
                        return;
                    game = current;
                    canvas = ui.m_MainCanvas;
                    panel = new DeveloperPanel(canvas, hud.m_CurrentDay.font);
                }
                panel.Refresh();
            }
            catch
            {
                // A scene change or missing template must not leave the input guard up.
                Stop();
                throw;
            }
        }

        internal static void StartMirror()
        {
            if (panel == null || !game || game.IsMultiplayer())
                return;
            var font = panel.Font;
            ClosePanel();
            loop = new BattleLoopback();
            mirror = new BattleWatchPanel(canvas, font, true);
            var buttons = FTKUI.Instance.m_BattleStanceButtons;
            if (buttons && buttons.m_Initialized)
                selected = buttons.m_CombatActionProfile.m_Button;
        }

        internal static void Select(uiBattleButton button, bool on)
        {
            if (on || selected == button)
                selected = on ? button : null;
        }

        private static void UpdateMirror(FTKUI ui)
        {
            if (!mirror.Root)
            {
                Stop();
                return;
            }
            var buttons = ui.m_BattleStanceButtons;
            var session = EncounterSession.Instance;
            var player = buttons && buttons.m_Initialized && session && session.m_IsInCombat
                ? buttons.CombatCow : null;
            if (actor != player)
            {
                actor = player;
                loop.NextTurn();
                mirror.Hide();
            }
            if (!player || !player.m_CurrentDummy || !player.m_CharacterStats)
            {
                selected = null;
                mirror.Hide();
                return;
            }
            var choice = BattleSpectator.ReadChoice(buttons, player, selected, player.m_CurrentDummy);
            var received = loop.Update(choice, Time.realtimeSinceStartup);
            if (received.Action == WatchAction.Hidden)
            {
                mirror.Hide();
                return;
            }
            mirror.Render(buttons, player, session, received, local: true);
            mirror.Root.anchorMin = mirror.Root.anchorMax = new Vector2(0f, 1f);
            mirror.Root.anchoredPosition = new Vector2(258f, -106f);
        }

        private static void ClosePanel()
        {
            if (panel == null)
                return;
            closedFrame = Time.frameCount;
            panel.Remove();
            panel = null;
        }

        internal static void Stop()
        {
            ClosePanel();
            mirror?.Remove();
            mirror = null;
            actor = null;
            selected = null;
            loop = null;
            game = null;
            canvas = null;
        }
    }
}
