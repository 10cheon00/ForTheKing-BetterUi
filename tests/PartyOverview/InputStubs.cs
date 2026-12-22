using UnityEngine;
using UnityEngine.UI;

namespace HarmonyLib
{
    class HarmonyPatch : Attribute
    {
        public HarmonyPatch() { }
        public HarmonyPatch(Type type, string name) { }
    }
    class HarmonyPostfix : Attribute { }
    class HarmonyPrefix : Attribute { }
    class HarmonyTargetMethods : Attribute { }
    class AccessTools
    {
        public static System.Reflection.MethodInfo Method(Type t, string name) => t.GetMethod(name);
        public static System.Reflection.MethodInfo[] GetDeclaredMethods(Type t) => t.GetMethods();
    }
}
namespace UnityEngine
{
    class Font : Object { }
    class GameObject : Object { public T GetComponent<T>() where T : new() => new(); }
    static class Time { public static int frameCount; public static float realtimeSinceStartup => frameCount; public static float unscaledTime = 0; }
    enum KeyCode { Tab, LeftShift, RightShift, LeftControl, RightControl, LeftAlt, RightAlt, Escape, F8 }
    static class Input
    {
        public static HashSet<KeyCode> Keys = new();
        public static bool GetKey(KeyCode key) => Keys.Contains(key);
        public static bool GetKeyDown(KeyCode key) => GetKey(key);
    }
}
namespace UnityEngine.UI { class InputField : UnityEngine.Object { } }
namespace UnityEngine.EventSystems
{
    class EventSystem : UnityEngine.Object
    {
        public static EventSystem current = new();
        public GameObject currentSelectedGameObject = null;
    }
}
class GameLogic : UnityEngine.Object
{
    public SanctumManager m_SanctumManager = new();
    public static GameLogic Instance = new();
    public bool m_GameAborted, Online;
    public bool IsMultiplayer() => Online;
}
class FTKHub : UnityEngine.Object
{
    public int m_OffscreenAA = 2;
    public static FTKHub Instance = new();
    public List<CharacterOverworld> m_CharacterOverworlds = new();
    public void EnterFahrul() { }
}
class FTKInput { public void ResetLeftClick() { } }
class FTKInputFocus { }
class uiGameTrackerHUD : UnityEngine.Object { public static uiGameTrackerHUD Instance = new(); public Text m_CurrentDay = new(); }
class uiOptionsMenu : UnityEngine.Object { public static uiOptionsMenu Instance = new(); public bool m_Showing = false; }
class uiSystemDialog : UnityEngine.Object
{
    public static uiSystemDialog Instance = new();
    public Transform m_DialogRoot = null, m_BugFormRoot = null;
}
class uiChatBox : UnityEngine.Object
{
    public static uiChatBox Instance = new();
    public bool Typing;
    public bool IsTextInputInFocus() => Typing;
}
