// Supply input, canvas coordinates and settings without loading the game.
namespace BepInEx.Configuration
{
    public class ConfigEntry<T> { public T Value; }
    public class ConfigFile
    {
        public ConfigEntry<T> Bind<T>(string group, string name, T value, string description) => new() { Value = value };
    }
}

public class uiChatBox : UnityEngine.Object
{
    public static uiChatBox Instance = new();
    public bool focused;
    public bool IsTextInputInFocus() => focused;
}

namespace UnityEngine
{
    public class Object
    {
        public static implicit operator bool(Object o) => o != null;
        public static void Destroy(Object o) { }
    }
    public class MonoBehaviour : Object
    {
        public RectTransform transform;
        public T GetComponentInParent<T>() where T : new() => new();
    }
    public class GameObject : Object
    {
        public RectTransform transform;
        public static bool ShieldActive;
        public GameObject(string name, System.Type type)
        {
            transform = new() { gameObject = this };
            if (name == "BetterUI Drag") ShieldActive = true;
        }
        public T AddComponent<T>() where T : new()
        {
            var item = new T();
            if (item is MonoBehaviour script) script.transform = transform;
            return item;
        }
        public T GetComponent<T>() where T : new() => new();
        public void SetActive(bool active) => ShieldActive = active;
    }
    public class Canvas
    {
        public Canvas rootCanvas => this;
        public RectTransform transform = new();
    }
    public record struct Color(float r, float g, float b, float a) { public static Color clear => default; }
    public record struct Vector2(float x, float y)
    {
        public static Vector2 one => new(1, 1);
        public static Vector2 zero => default;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
        public static implicit operator Vector3(Vector2 v) => new(v.x, v.y);
    }
    public record struct Vector3(float x, float y);
    public record struct Rect(float xMin, float yMax, float width, float height);
    public class RectTransform
    {
        public GameObject gameObject;
        public RectTransform parent;
        public Vector2 anchorMin, anchorMax, pivot, sizeDelta, anchoredPosition, offsetMin, offsetMax;
        public Vector3 localPosition;
        public Rect rect;
        public void SetParent(RectTransform p, bool preserve) => parent = p;
    }
    public static class RectTransformUtility
    {
        public static bool ScreenPointToLocalPointInRectangle(RectTransform parent, Vector2 point, object camera, out Vector2 local)
        {
            local = new Vector2(point.x / 2, point.y / 2);
            return true;
        }
    }
    public enum KeyCode { U, LeftControl, RightControl, LeftAlt, RightAlt, LeftShift, RightShift }
    public static class Input
    {
        public static System.Collections.Generic.HashSet<KeyCode> Keys = new();
        public static bool GetKeyDown(KeyCode code) => Keys.Contains(code);
        public static bool GetKey(KeyCode code) => Keys.Contains(code);
        public static bool GetMouseButton(int index) => GameObject.ShieldActive;
    }
}

namespace UnityEngine.UI
{
    public class InputField : Object { }
    public class LayoutElement { public bool ignoreLayout; }
    public class Image { public bool raycastTarget; public Color color; }
}

namespace UnityEngine.EventSystems
{
    public class EventSystem : Object
    {
        public static EventSystem current = new();
        public GameObject currentSelectedGameObject;
    }
    public class PointerEventData
    {
        public enum InputButton { Left, Right }
        public InputButton button;
        public object pressEventCamera;
        public Vector2 position, pressPosition;
    }
    public interface IBeginDragHandler { void OnBeginDrag(PointerEventData e); }
    public interface IDragHandler { void OnDrag(PointerEventData e); }
    public interface IEndDragHandler { void OnEndDrag(PointerEventData e); }
}
