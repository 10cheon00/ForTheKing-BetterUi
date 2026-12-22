using HarmonyLib;
using UnityEngine;
using ButtonType = uiBattleButton.BattleButtonType;

namespace FtkUi
{
    [HarmonyPatch]
    internal static class BattleSpectator
    {
        private const byte ChoiceEvent = 174;
        private static readonly BattleWatchState State = new BattleWatchState();
        private static readonly RaiseEventOptions Others = new RaiseEventOptions { Receivers = ReceiverGroup.Others };
        private static GameLogic game;
        private static CharacterDummy actor;
        private static uiBattleButton selection;
        private static BattleWatchPanel panel;
        private static int owner;
        private static bool listening;
        private static bool InRoom => PhotonNetwork.inRoom && !PhotonNetwork.offlineMode && PhotonNetwork.player != null;

        [HarmonyPostfix, HarmonyPatch(typeof(FTKHub), nameof(FTKHub.EnterFahrul))]
        private static void Start()
        {
            Stop();
            if (!GameLogic.Instance.IsMultiplayer() || !InRoom)
                return;
            game = GameLogic.Instance;
            PhotonNetwork.OnEventCall += Receive;
            listening = true;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(CharacterDummy), nameof(CharacterDummy.EngageBattle))]
        private static void BeginTurn(CharacterDummy __instance, int _randomCheck)
        {
            EndTurn();
            if (!listening || __instance is EnemyInfo || !__instance.m_CharacterOverworld)
                return;
            actor = __instance;
            var id = actor.FID;
            owner = id.PhotonID;
            // EngageBattle's random consistency check is sent to every client.
            State.Begin(owner, id.TurnIndex, _randomCheck);
        }

        [HarmonyPrefix, HarmonyPatch(typeof(EncounterSession), nameof(EncounterSession.StartEndCombatSequence))]
        private static void EndTurn()
        {
            actor = null;
            owner = 0;
            selection = null;
            State.Begin(0, 0, 0);
            panel?.Hide();
        }

        [HarmonyPrefix, HarmonyPatch(typeof(EncounterSession), nameof(EncounterSession.OnEncounterSessionEnd))]
        private static void EndSession() => EndTurn();

        [HarmonyPrefix, HarmonyPatch(typeof(EncounterSession), nameof(EncounterSession.StartNextEncounter_Actual))]
        private static void NextEncounter() => EndTurn();

        // The retained combat profile alone is stale after deselection and for
        // actions without slots. Observe the actual mouse/controller preview.
        [HarmonyPostfix, HarmonyPatch(typeof(uiBattleStanceButtons), nameof(uiBattleStanceButtons.DisplayBattleActionInfo))]
        private static void Select(uiBattleButton _button, bool _on)
        {
            if (DeveloperMode.Mirroring)
                DeveloperMode.Select(_button, _on);
            if (!actor || !InRoom || PhotonNetwork.player.ID != owner)
                return;
            if (_on)
                selection = _button;
            else if (selection == _button)
                selection = null;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(uiBattleStanceButtons), nameof(uiBattleStanceButtons.BattleButtonsOff))]
        private static void ClearSelection()
        {
            selection = null;
            DeveloperMode.Select(null, true);
        }

        private static void Receive(byte code, object data, int sender)
        {
            if (code == ChoiceEvent && actor && InRoom && sender != PhotonNetwork.player.ID)
                State.Receive(data, sender, Time.realtimeSinceStartup);
        }

        internal static BattleChoice ReadChoice(uiBattleStanceButtons buttons, CharacterOverworld player,
            uiBattleButton selection, CharacterDummy actor)
        {
            if (!buttons || !buttons.m_Initialized || buttons.m_Hidden || !buttons.m_DisplayRoot ||
                !buttons.m_DisplayRoot.activeInHierarchy || buttons.CombatCow != player)
                return default;
            if (!selection || selection.m_Owner != buttons || !selection.m_CanUse || !selection.gameObject.activeInHierarchy)
                return BattleChoice.Choosing;

            var profile = buttons.m_CombatActionProfile;
            bool current = profile.m_Button == selection;
            int skill = current && selection.m_ButtonType == ButtonType.proficiency
                ? (int)buttons.GetCurrentSelectedProf() : -1;
            var target = actor.m_CurrentVictimID;
            return BattleChoice.FromButton(selection.m_ButtonType, skill, target.TurnIndex, target.PhotonID,
                player.m_CharacterStats.SpentFocus, current ? profile.m_Slots : 0);
        }

        internal static void Refresh()
        {
            if (!listening)
                return;
            if (!game || game.m_GameAborted || !InRoom)
            {
                Stop();
                return;
            }
            if (!actor || !actor.m_IsAttacking || !actor.m_IsAlive || !actor.m_CharacterOverworld)
            {
                panel?.Hide();
                return;
            }
            var player = actor.m_CharacterOverworld;
            var session = EncounterSession.Instance;
            var ui = FTKUI.Instance;
            if (owner <= 0 || owner != player.m_FTKPlayerID.PhotonID || !session || !session.m_IsInCombat ||
                !ui || !ui.m_MainCanvas || !player.m_CharacterStats)
            {
                EndTurn();
                return;
            }

            var buttons = ui.m_BattleStanceButtons;
            float now = Time.realtimeSinceStartup;
            if (owner == PhotonNetwork.player.ID)
            {
                panel?.Hide();
                var choice = player.IsOwner ? ReadChoice(buttons, player, selection, actor) : default;
                var packet = State.Prepare(choice, now);
                if (packet != null && PhotonNetwork.RaiseEvent(ChoiceEvent, packet, true, Others))
                    State.Sent(choice, now);
                return;
            }

            var observed = State.Current(now);
            if (observed.Action == WatchAction.Hidden || !buttons || !buttons.m_AttackButton ||
                buttons.m_Initialized || player.IsOwner || ui.IsModal || !buttons.m_BattleActionDisplay ||
                !buttons.m_BattleActionDisplay.font)
            {
                panel?.Hide();
                return;
            }
            if (panel == null || !panel.Root || panel.Root.parent != ui.m_MainCanvas)
            {
                panel?.Remove();
                panel = new BattleWatchPanel(ui.m_MainCanvas, buttons.m_BattleActionDisplay.font);
            }
            panel.Show(buttons, player, session, observed);
        }

        internal static void Stop()
        {
            if (listening)
                PhotonNetwork.OnEventCall -= Receive;
            listening = false;
            EndTurn();
            panel?.Remove();
            panel = null;
            game = null;
        }
    }
}
