// Compile-time check only. No plugin entry point or runtime hooks.
namespace FtkUi
{
    internal static class ReferenceCheck
    {
        internal static System.Type[] Types() => new[]
        {
            typeof(BepInEx.BaseUnityPlugin),
            typeof(HarmonyLib.Harmony),
            typeof(UnityEngine.GameObject),
            typeof(UnityEngine.UI.Button),
            typeof(GameLogic),
            typeof(Steamworks.SteamApps),
            typeof(ExitGames.Client.Photon.PhotonPeer),
            typeof(On.GameLogic)
        };
    }
}
