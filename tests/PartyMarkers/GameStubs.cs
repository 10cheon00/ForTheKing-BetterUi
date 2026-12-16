using UnityEngine;

namespace UnityEngine
{
    public class Object
    {
        private static int next;
        private readonly int id = ++next;
        public int GetInstanceID() => id;
        public static implicit operator bool(Object obj) => obj != null;
    }
    public record struct Rect(float width, float height);
    public record struct Vector3(float x, float y, float z)
    {
        public static Vector3 one => new(1, 1, 1);
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator *(Vector3 a, float scale) => new(a.x * scale, a.y * scale, a.z * scale);
    }
    public class Transform : Object { public Vector3 position; }
    public class Camera : Object
    {
        public bool isActiveAndEnabled = true;
        // Tests supply viewport coordinates directly and can simulate panning.
        public Vector3 offset;
        public Vector3 WorldToViewportPoint(Vector3 point) => point + offset;
    }
}

public class VisualParams
{
    public static VisualParams Instance = new();
    public float m_MarkerHeightGeneric = 0.05f;
}
public class HexLand : UnityEngine.Object { }
public class CharacterStats : UnityEngine.Object
{
    public string m_CharacterName;
    public bool m_IsMyTurn, m_IsInCombat;
}
public class Avatar : UnityEngine.Object { public Transform m_TargetTopHead = new(); }
public class CharacterOverworld : UnityEngine.Object
{
    public HexLand _HexLand, Last;
    public HexLand m_HexLand => _HexLand ?? Last;
    public CharacterStats m_CharacterStats = new();
    public string m_PlayerName;
    public CharacterOverworld m_FTKPlayerID => this;
    public int PhotonID;
    public bool m_WaitForRespawn, Dungeon, Visible = true;
    public bool IsInDungeon() => Dungeon;
    public bool IsVisible() => Visible;
    public Transform transform = new();
    public Avatar m_Avatar = new();
}
