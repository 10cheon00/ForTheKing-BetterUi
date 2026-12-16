using System;
using HarmonyLib;
using UnityEngine;

namespace FtkUi
{
    [HarmonyPatch]
    internal static class GameSpeed
    {
        // PUN reserves codes >= 200. Check the payload too, in case another mod uses this code.
        private const byte SpeedEvent = 173;
        private static readonly string[] Messages =
            { "BetterUI.Speed?", "BetterUI.Speed=1", "BetterUI.Speed=2", "BetterUI.Speed=3" };

        private static GameLogic game;
        private static SpeedControls controls;
        private static bool online;
        private static int masterId;
        private static int speed;
        private static float appliedScale;
        private static float normalScale;

        internal static bool Active => controls != null;
        private static bool InRoom => PhotonNetwork.inRoom && !PhotonNetwork.offlineMode;
        private static bool CanChange => !online ||
            (InRoom && PhotonNetwork.masterClient != null && PhotonNetwork.isMasterClient);

        [HarmonyPostfix, HarmonyPatch(typeof(FTKHub), nameof(FTKHub.EnterFahrul))]
        private static void Start()
        {
            Stop();
            game = GameLogic.Instance;
            online = game.IsMultiplayer();
            speed = 1;
            controls = new SpeedControls(uiGameTrackerHUD.Instance, Select);
            if (online)
                PhotonNetwork.OnEventCall += Receive;
            Update();
        }

        internal static void Update()
        {
            if (!Active)
                return;
            if (!game || game.m_GameAborted || !controls.Root || (online && !InRoom))
            {
                Stop();
                return;
            }

            bool canChange = CanChange;
            if (online)
            {
                var host = PhotonNetwork.masterClient;
                if (host != null && host.ID != masterId)
                {
                    // A guest can finish loading after the host has already changed speed.
                    int message = canChange ? speed : 0;
                    if (Send(message))
                        masterId = host.ID;
                }
            }

            controls.Refresh(speed, canChange);
            ApplySpeed();
        }

        private static void Select(int value)
        {
            if (!Active || !CanChange || value < 1 || value > 3 || value == speed)
                return;
            if (!online || Send(value))
                speed = value;
        }

        private static bool Send(int message)
        {
            var receivers = message == 0 ? ReceiverGroup.MasterClient : ReceiverGroup.Others;
            return PhotonNetwork.RaiseEvent(SpeedEvent, Messages[message], true,
                new RaiseEventOptions { Receivers = receivers });
        }

        private static void Receive(byte code, object data, int sender)
        {
            if (code != SpeedEvent || !InRoom || !(data is string payload))
                return;

            int message = Array.IndexOf(Messages, payload);
            if (CanChange)
            {
                if (message == 0)
                    Send(speed);
                return;
            }

            var host = PhotonNetwork.masterClient;
            if (host != null && sender == host.ID && message > 0)
                speed = message;
        }

        // FTK also consumes raw clicks to skip rolls and combat animations.
        [HarmonyPostfix, HarmonyPatch(typeof(FTKInput), "Update")]
        private static void IgnoreSpeedClick(FTKInput __instance)
        {
            if (Active && Input.GetMouseButtonDown(0) && controls.ContainsPointer())
                __instance.ResetLeftClick();
        }

        private static void ApplySpeed()
        {
            // Leave normal play, pauses and scripted slow motion under the game's control.
            if ((speed == 1 && appliedScale == 0f) || Time.timeScale < 1f || uiOptionsMenu.Instance.IsPaused)
                return;

            // EnterFahrul uses 1 online and the user's normal/turbo setting locally.
            normalScale = online ? 1f : uiOptionsMenu.Instance.InGameTimeScale;
            float target = normalScale * speed;
            if (GameFlow.Instance.CombatSpeedUpOn)
                target = Mathf.Max(target, VisualParams.Instance.m_CombatSpeedup);

            // Both StopSpeedUp and PauseGame write the scale again during a run.
            if (Time.timeScale != target)
                Time.timeScale = target;
            appliedScale = speed == 1 ? 0f : target;
        }

        internal static void Stop()
        {
            if (!Active)
                return;
            if (online)
                PhotonNetwork.OnEventCall -= Receive;
            if (appliedScale > 0f && Time.timeScale == appliedScale)
                Time.timeScale = game ? normalScale : 1f;
            controls.Remove();
            controls = null;
            game = null;
            masterId = 0;
            appliedScale = 0f;
        }
    }
}
