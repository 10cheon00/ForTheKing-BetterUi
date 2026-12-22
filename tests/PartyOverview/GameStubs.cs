using GridEditor;
using UnityEngine;
using UnityEngine.UI;
using Item = GridEditor.FTK_itembase.ID;

class ItemContainer { public Dictionary<Item, int> m_ItemCounts = new(); }
class PlayerInventory
{
    public ItemContainer m_ContainerHead = new(), m_ContainerBody = new(), m_ContainerFoot = new(),
        m_ContainerRightHand = new(), m_ContainerLeftHand = new(), m_ContainerTrinket = new(),
        m_ContainerNeck = new(), m_ContainerBelt = new(), m_ContainerBackpack = new();
}
class CharacterOverworld : UnityEngine.Object
{
    public CharacterEventListener m_Avatar = new();
    public PlayerInventory m_PlayerInventory = new();
    public CharacterStats m_CharacterStats = new();
    public UnityEngine.Object m_CurrentDummy = new();
    public Hud m_UIPlayMainHud = new();
    public Item m_WeaponID = Item.Sword;
    public string m_PlayerName = "host";
    public CharacterOverworld GetDBEntry() => this;
    public string GetDisplayName() => "대장장이";
    public CharacterSkills m_CharacterSkills = new("격려");
}
class Hud : UnityEngine.Object { public RawImage m_Portrait = new(); }
class CharacterStats : UnityEngine.Object
{
    public string m_CharacterName = "same name";
    public int m_PlayerLevel = 3, m_Gold = 10, TotalArmor = 2, TotalResist = 1, WeaponMaxDamage = 11;
    public float EvadeRating = .15f, ChanceToCrit = .1f;
    public FTK_pipe.ID m_Pipe = FTK_pipe.ID.None;
    public FTK_sanctumStats.ID m_MySanctumID = FTK_sanctumStats.ID.None;
    public MiniHexSanctum m_DevotedSanctum;
    public FTK_pipe.ID GetPipe() => m_Pipe;
    public string GetHealthDisplayString() => "42 / 45";
    public string GetFocusDisplayString() => "2 / 3";
    public string GetXpDisplayString() => "80 / 90";
    public CharacterSkills GetEquippedSkills() => new("재집중");
    public (string m_Value, Color m_Color) GetSkillDisplay(FTK_weaponStats2.SkillType type) => (type.ToString(), Color.white);
}
record ModDisplayName(string m_DisplayName);
record CharacterSkills(string name)
{
    public List<ModDisplayName> GetEachSkillDisplay() => new() { new(name) };
    public static string GetModDisplay(object mod, bool full) => mod.ToString();
}
class FTKUtil { public static int RoundToInt(float f) => (int)Math.Round(f); }
class FTKUI : UnityEngine.Object
{
    public static FTKUI Instance = new();
    public uiBattleStanceButtons m_BattleStanceButtons = new();
    public RectTransform m_MainCanvas = new();
    public bool IsModal;
    public Sprite GetSlotIconSprite(string s) => new();
}
namespace GridEditor
{
    class FTK_itembase
    {
        public enum ID { None = -1, Sword, Shield, Hat, Boots, Armor, Pendant, Coin, Herb }
        public enum ObjectType { weapon, shield, armor, helmet, boots, necklace, trinket, candy, scroll, orb, herb, tool }
        public ObjectType m_ObjectType;
        public bool m_IsWeapon => m_ObjectType == ObjectType.weapon;
        public Sprite m_Icon = new();
        public FTK_itemRarityLevel.ID m_ItemRarity = FTK_itemRarityLevel.ID.rare;
        public string m_ID;
        public bool m_Equippable => m_ID != "Herb";
        public string GetLocalizedName() => m_ID;
        public static bool IsPipeItem(ID id) => false;
        public static FTK_itembase GetItemBase(ID id)
        {
            FTK_itembase item = id == ID.Sword ? new FTK_weaponStats2() : new FTK_itembase();
            item.m_ID = id.ToString();
            item.m_ObjectType = id switch
            {
                ID.Herb => ObjectType.herb, ID.Sword => ObjectType.weapon,
                ID.Shield => ObjectType.shield, ID.Armor => ObjectType.armor, _ => ObjectType.tool
            };
            return item;
        }
    }
    class FTK_itemRarityLevel { public enum ID { uncommon, rare, artifact, quest, lore } }
    class FTK_sanctumStats { public enum ID { None, Wealth, Wisdom } }
    class FTK_weaponStats2 : FTK_itembase
    {
        public enum SkillType { fortitude, toughness, quickness, awareness, vitality, talent, luck }
        public enum DamageType { none, physical, magic }
        public DamageType _dmgtype = DamageType.physical;
        public SkillType _skilltest = SkillType.toughness;
        public int _maxdmg = 10, _slots = 3;
        public bool m_CanBreak = true, m_NoFocus = false, m_NoRegularAttack = false;
        public int m_WeaponHands = 2;
        public GameObject _prefab = new();
        public string GetAttackDisplay() => "베기";
    }
    class FTK_proficiencyTable
    {
        public enum ID { None, Pierce }
        public int m_SlotOverride = 4;
        public string GetLocalizedDisplayTitle() => "꿰뚫기";
        public string GetLocalizedDisplayName() => "관통";
        public List<string> GetItemCardDetails(FTK_weaponStats2 weapon) => new() { "최대 피해 8", "방어력 무시" };
    }
    class FTK_proficiencyTableDB { public static FTK_proficiencyTable Get(FTK_proficiencyTable.ID id) => new(); }
    class FTK_weaponStats2DB
    {
        public static FTK_weaponStats2DB GetDB() => new();
        public bool IsContain(Item id) => id != Item.None;
    }
    class FTK_pipe { public enum ID { None } public Sprite m_Icon = new(); public string GetItemCardDescription() => "pipe"; }
    class FTK_pipeDB
    {
        public static FTK_pipeDB GetDB() => new();
        public static FTK_pipe Get(FTK_pipe.ID id) => new();
        public FTK_pipe GetPipeEntryFromItem(Item id) => new();
    }
    class FTK_characterModifierDB
    {
        public static FTK_characterModifierDB GetDB() => new();
        public bool IsContainID(string key) => true;
        public static object Get(string key) => key;
    }
}
namespace FTKItemName
{
    class FTKItem
    {
        public static FTKItem Get(Item id) => new();
        public string GetDescription(CharacterOverworld player) => "heal";
    }
}
namespace UnityEngine
{
    class Object { public static implicit operator bool(Object o) => o != null; }
    class Sprite : Object { }
    record struct Color(float r, float g, float b) { public static Color white => new(1, 1, 1); }
    record struct Vector2(float x, float y);
    enum TextAnchor { MiddleLeft, MiddleRight, MiddleCenter }
    class Transform : Object
    {
        public Transform gameObject => this;
        public bool activeSelf = true;
        public bool activeInHierarchy => activeSelf;
        public Transform parent;
        public bool IsChildOf(Transform ancestor) => this == ancestor || (parent && parent.IsChildOf(ancestor));
        public void SetActive(bool active) => activeSelf = active;
        public T AddComponent<T>() where T : new() => new();
    }
    class RectTransform : Transform
    {
        public Vector2 sizeDelta = new(256, 256);
        public Vector2 anchoredPosition, anchorMin, anchorMax;
        public (float width, float height) rect => (sizeDelta.x, sizeDelta.y);
    }
    class Mathf
    {
        public static int Max(int x, int y) => Math.Max(x, y);
        public static float Max(float x, float y) => Math.Max(x, y);
        public static float Clamp(float n, float x, float y) => Math.Clamp(n, x, y);
    }
}
namespace UnityEngine.UI
{
    class Image : UnityEngine.Object
    {
        public RectTransform rectTransform = new();
        public Transform transform => rectTransform;
        public bool enabled;
        public Transform gameObject => transform;
    }
    class RawImage : Image { public Texture texture; }
    class Text : UnityEngine.Object { public Font font = new(); }
    class ScrollRect : UnityEngine.Object { public RectTransform viewport = new(), content = new(); }
}
namespace FtkUi
{
    class PartyOverviewPanel
    {
        public RectTransform Root = new();
        public static bool HasNative;
        public bool Live => HasNative;
        public PartyOverviewPanel(RectTransform canvas, Font font, Action close) => Root.parent = canvas;
        public void Remove() => Hide();
        public void Hide() => Root.SetActive(false);
        public bool Sync(List<CharacterOverworld> members) => members.Count > 0;
        public void Refresh() { }
    }
}
class uiPlayerInventory { }
class uiToolTipGeneral : UnityEngine.Object
{
    public string Title = "#done in code#", Detail = "";
    public void SetToolTipInfo(string title, string detail, bool raw)
    {
        if (!raw) throw new Exception("sanctum strings already localized");
        Title = title;
        Detail = detail;
    }
}
class MiniHexSanctum : UnityEngine.Object
{
    public bool m_Grand;
    public static string GetSanctumPOIDisplayValue(FTK_sanctumStats.ID id, bool grand) =>
        (grand ? "Grand " : "") + id;
    public static string GetSanctumModifierID(FTK_sanctumStats.ID id, bool grand) =>
        id + (grand ? " +2" : " +1");
}
class SanctumManager
{
    public bool GetDungeonSanctumIsGrand(FTK_sanctumStats.ID id) => id == FTK_sanctumStats.ID.Wisdom;
}
class uiInventory1ItemContainer : UnityEngine.Object { }
class uiItemIcon : UnityEngine.Object
{
    public Transform transform = new();
    public Transform gameObject => transform;
    public Item m_ItemName = Item.Sword;
    public uiInventory1ItemContainer Slot;
    public UnityEngine.Object GetUIContainer() => Slot;
    public T GetComponentInParent<T>() where T : class => null;
    public bool Highlight = true;
    public void SetHighLight(bool value) => Highlight = value;
}
class uiEquipedItem : UnityEngine.Object
{
    public Transform gameObject = new();
    public void Hide() => gameObject.SetActive(false);
}
class uiInventoryItemDisplay
{
    public uiEquipedItem m_EquippedItem = new();
    public Item GetCurrentItemID() => Item.Sword;
    public bool Closed;
    public void CloseImmediately(bool force) => Closed = true;
}
