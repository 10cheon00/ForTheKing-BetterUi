using GridEditor;
using UnityEngine;
using UnityEngine.UI;

class uiWeaponDetail
{
    public static List<FTK_proficiencyTable.ID> Skills = new() { FTK_proficiencyTable.ID.Pierce };
    public static List<FTK_proficiencyTable.ID> GetWeaponProfIDs(FTK_weaponStats2 weapon) => Skills;
}
namespace UnityEngine
{
    class Texture : Object { }
    class Texture2D : Texture { }
    class MonoBehaviour : Object
    {
        public bool isActiveAndEnabled = true;
        public static void Destroy(Object obj) { }
    }
}
class CharacterEventListener : UnityEngine.Object { public enum DisplayLayer { Inventory } }
class OffscreenCamera : UnityEngine.Object
{
    public int starts;
    public object Target;
    public void SetTargetObject(CharacterEventListener avatar, string name, CharacterEventListener.DisplayLayer layer,
        int flag, bool portrait)
    {
        if (portrait || name != "InventoryCam") throw new Exception("incorrect preview framing");
        Target = avatar;
    }
    public void SetTargetObject(FTK_itembase.ID id) => Target = id;
    public Texture StartRenderStream(RawImage image) { starts++; return new Texture(); }
    public void StopStream() => Target = null;
}
class OffscreenCamManager : UnityEngine.Object
{
    public static OffscreenCamManager Instance = new();
    public Dictionary<string, OffscreenCamera> Cameras = new();
    public OffscreenCamera GetOSC(string key, int width, int height)
    {
        if (!Cameras.ContainsKey(key)) Cameras.Add(key, new());
        return Cameras[key];
    }
}
