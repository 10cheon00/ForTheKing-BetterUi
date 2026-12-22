using FtkUi;
using UnityEngine;
using System.Reflection;
using Item = GridEditor.FTK_itembase.ID;

int passed = 0;
void Check(bool ok, string reason)
{
    if (!ok) throw new Exception(reason);
    passed++;
}

var abilities = new Dictionary<string, string> {
    ["패시브 스킬: 안정"] = "방패로 물리 피해 방어",
    ["격려"] = "아군의 판정 보조"
};
Check(ClassSkillLayout.Side(180, 540, 1700, 320) > 540, "left class tooltip clears equipment");
Check(ClassSkillLayout.Side(670, 1030, 1700, 320) > 1030, "middle class tooltip clears equipment");
Check(ClassSkillLayout.Side(1160, 1520, 1700, 320) + 320 < 1160, "right class tooltip opens to left");
Check(ClassSkillLayout.Side(90, 480, 600, 320) + 320 == 588, "narrow canvas keeps right edge visible");
Check(ClassSkillLayout.Side(120, 510, 600, 320) == 12, "narrow canvas keeps left edge visible");
Check(ClassSkillLayout.Top(5, 720, 150) == 32, "reserve space for native title");
Check(ClassSkillLayout.Top(710, 720, 150) == 558, "long tooltip clears bottom");
string skills = "패시브 스킬: 안정\r\n격려\n기타\n";
var rows = new ClassSkillRows(skills, abilities);
Check(rows.Title(rows.Find(0)) == "패시브 스킬: 안정", "localized class skill with prefix");
Check(rows.Detail(rows.Find(skills.IndexOf("안정"))) == "방패로 물리 피해 방어", "soft wrap keeps description");
Check(rows.Detail(rows.Find(skills.IndexOf("격려"))) == "아군의 판정 보조", "next ability after CRLF");
Check(rows.Find(skills.IndexOf("기타")) == -1, "unknown ability does not inherit previous hover");
Check(rows.Find(-1) == -1 && rows.Find(skills.Length) == -1, "outside skill rows");
Check(new ClassSkillRows("", abilities).Find(0) == -1, "class without skills");
Check(new ClassSkillRows("격려", abilities).Title(0) == "격려", "changed class replaces first row");

var leftGear = new PartyItemLayout(1920, 320, 622, 420, 420, 320);
Check(leftGear.DetailX - 210 > 631 && leftGear.EquippedX > leftGear.DetailX,
    "left backpack opens both tooltips to the right");
var middleGear = new PartyItemLayout(1920, 960, 622, 420, 420, 740);
Check(middleGear.Scale == 1 && middleGear.DetailX - 210 > 740 && middleGear.EquippedX - middleGear.DetailX == 430,
    "middle backpack hat comparison stays adjacent on the right");
foreach (float mouseX in new[] { 670f, 960f, 1250f })
{
    var shield = new PartyItemLayout(1920, 960, 622, 420, 0, mouseX);
    var spear = new PartyItemLayout(1920, 960, 622, 420, 420, mouseX);
    Check(shield.DetailX > mouseX && spear.DetailX > mouseX && spear.EquippedX > spear.DetailX,
        "middle shield and spear stay on the right across the whole row");
}
var rightGear = new PartyItemLayout(1920, 1600, 622, 420, 420, 1600);
Check(rightGear.DetailX + 210 < 1289 && rightGear.EquippedX < rightGear.DetailX,
    "right backpack opens both tooltips to the left");
foreach (float screen in new[] { 720f, 1280f, 1920f, 2560f })
    for (int column = 0; column < 3; column++)
    foreach (float fraction in new[] { .1f, .5f, .9f })
    {
        float pointer = screen * (column + fraction) / 3;
        var layout = new PartyItemLayout(screen, screen * (column + .5f) / 3, screen / 3 - 18, 420, 400, pointer);
        Check((column == 2 ? layout.DetailX < pointer : layout.DetailX > pointer) &&
              layout.DetailX - 210 * layout.Scale >= 11.99f && layout.DetailX + 210 * layout.Scale <= screen - 11.99f &&
              layout.EquippedX - 200 * layout.Scale >= 11.99f && layout.EquippedX + 200 * layout.Scale <= screen - 11.99f &&
              Math.Abs(Math.Abs(layout.DetailX - layout.EquippedX) - 410 * layout.Scale - 10) < .01f &&
              Math.Abs(layout.DetailX - pointer) >= 210 * layout.Scale + 11.99f,
              $"both tooltip frames fit without overlap at {screen}, column {column}");
    }
var single = new PartyItemLayout(720, 120, 220, 420, 0, 120);
Check(single.Scale == 1 && single.DetailX == 452, "no gap or scaling for a single item popup");

var worn = new uiItemIcon { Slot = new() };
var bagItem = new uiItemIcon();
var popup = new uiInventoryItemDisplay();
Check(PartyItemPopup.Refresh(popup, worn, new Transform { parent = worn.transform }, false) &&
    !popup.Closed && !popup.m_EquippedItem.gameObject.activeSelf, "keep illustrated detail only on worn item");
popup = new();
Check(PartyItemPopup.Refresh(popup, bagItem, bagItem.transform, false) &&
    popup.m_EquippedItem.gameObject.activeSelf, "same item in bag still compares");
Check(!PartyItemPopup.Refresh(popup, bagItem, null, false) && popup.Closed && !bagItem.Highlight,
    "missed pointer exit closes backpack detail");
Check(!PartyItemPopup.Refresh(new(), worn, bagItem.transform, false), "different row with same item ID");
Check(PartyItemPopup.Refresh(new(), worn, null, true), "controller selection does not require mouse");
worn.gameObject.SetActive(false);
Check(!PartyItemPopup.Refresh(new(), worn, worn.transform, false), "inactive slot closes on info switch");
bagItem.m_ItemName = Item.Shield;
Check(!PartyItemPopup.Refresh(new(), bagItem, bagItem.transform, false), "reused row drops stale detail");

var sanctum = new PartySanctum();
var shrineTip = new uiToolTipGeneral();
var stats = new CharacterStats { m_MySanctumID = GridEditor.FTK_sanctumStats.ID.Wealth,
    m_DevotedSanctum = new MiniHexSanctum() };
sanctum.Refresh(shrineTip, stats);
Check(shrineTip.Title == "Wealth" && shrineTip.Detail == "Wealth +1", "replace placeholder with shrine effect");
stats.m_DevotedSanctum.m_Grand = true;
sanctum.Refresh(shrineTip, stats);
Check(shrineTip.Title == "Grand Wealth" && shrineTip.Detail == "Wealth +2", "upgrade without inventory changes");
stats.m_MySanctumID = GridEditor.FTK_sanctumStats.ID.Wisdom;
stats.m_DevotedSanctum = null;
sanctum.Refresh(shrineTip, stats);
Check(shrineTip.Title == "Grand Wisdom" && shrineTip.Detail == "Wisdom +2", "dungeon sanctum lookup");
stats.m_MySanctumID = GridEditor.FTK_sanctumStats.ID.None;
sanctum.Refresh(shrineTip, stats);
Check(shrineTip.Title == "" && shrineTip.Detail == "", "losing devotion clears previous effect");

var player = new CharacterOverworld();
var inv = player.m_PlayerInventory;
inv.m_ContainerHead.m_ItemCounts[Item.Hat] = 1;
inv.m_ContainerBody.m_ItemCounts[Item.Armor] = 1;
inv.m_ContainerFoot.m_ItemCounts[Item.Boots] = 1;
inv.m_ContainerRightHand.m_ItemCounts[Item.Sword] = 1;
inv.m_ContainerNeck.m_ItemCounts[Item.Pendant] = 1;
inv.m_ContainerTrinket.m_ItemCounts[Item.Coin] = 1;
inv.m_ContainerLeftHand.m_ItemCounts[Item.Shield] = 1;
inv.m_ContainerBelt.m_ItemCounts[Item.Herb] = 3;
inv.m_ContainerBackpack.m_ItemCounts[Item.Herb] = 9;
inv.m_ContainerBackpack.m_ItemCounts[Item.None] = 2;
inv.m_ContainerBackpack.m_ItemCounts[Item.Coin] = 0;
var copy = new PartyLoadout();
copy.Read(inv);
Check(copy.Worn.Select(s => s.Id).SequenceEqual(new[] { Item.Hat, Item.Armor, Item.Boots, Item.Sword,
    Item.Pendant, Item.Coin, Item.Shield }), "seven distinct equipment slots");
Check(copy.Belt.Single().Count == 3 && copy.Bag.Single().Count == 9, "separate stacks and omit empty entries");
var empty = new PlayerInventory { m_ContainerHead = null };
empty.m_ContainerBackpack.m_ItemCounts = null;
var blank = new PartyLoadout();
blank.Read(empty);
Check(blank.Worn.Count == 7 && blank.Worn.All(s => s.Count == 0), "preserve empty positions");
Check(empty.m_ContainerBackpack.m_ItemCounts == null, "no mutation of missing inventory");

var members = new[] { new CharacterOverworld(), player, new CharacterOverworld() };
for (int mask = 0; mask < 8; mask++)
    Check(PartyOverview.CanControl((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0) == (mask == 7),
        "only an owned character with an active turn and enabled inventory gets input " + mask);
var previews = members.Select((p,i) => PartyPreview.Create(new UnityEngine.UI.RawImage(), i)).ToArray();
for (int i = 0; i < members.Length; i++)
{
    previews[i].Character(members[i], true);
    previews[i].Character(members[i], false);
    var camera = OffscreenCamManager.Instance.Cameras["BetterUI.Party" + i];
    Check(camera.starts == 1 && camera.Target == members[i].m_Avatar, "independent character camera");
}
FTKHub.Instance.m_CharacterOverworlds.AddRange(members);
var flags = BindingFlags.NonPublic | BindingFlags.Static;
typeof(PartyOverview).GetMethod("Start", flags).Invoke(null, null);
bool Frame(params KeyCode[] keys)
{
    Time.frameCount++;
    Input.Keys = new(keys);
    DeveloperMode.Refresh();
    PartyOverview.Refresh();
    return PartyOverview.Blocking;
}
Check(!Frame(KeyCode.Tab, KeyCode.LeftShift), "leave Shift+Tab available");
Check(!Frame(KeyCode.Tab, KeyCode.LeftAlt), "ignore window switching");
uiChatBox.Instance.Typing = true;
Check(!Frame(KeyCode.Tab), "typing in chat");
uiChatBox.Instance.Typing = false;
FTKUI.Instance.IsModal = true;
Check(!Frame(KeyCode.Tab), "native modal priority");
FTKUI.Instance.IsModal = false;
Check(Frame(KeyCode.Tab) && Frame(), "plain Tab opens and blocks game actions");
Check(!PartyOverviewInput.AllowGameInput() && PartyOverviewHeldInput.AllowHeld("WeaponInfo") &&
    !PartyOverviewHeldInput.AllowHeld("Inventory"), "read-only permits weapon details only");
Check(Frame(KeyCode.Tab) && !Frame(), "Tab closes without a click passing through");
Check(Frame(KeyCode.Tab) && Frame(KeyCode.Escape) && !Frame(), "Escape closes");
PartyOverviewPanel.HasNative = true;
Check(Frame(KeyCode.Tab) && PartyOverview.NativeInput && PartyOverviewInput.AllowGameInput(), "native controls available");
FTKUI.Instance.IsModal = true;
Check(Frame() && PartyOverview.Open, "inventory's own modal does not close party");
Check(Frame(KeyCode.Tab) && !PartyOverview.NativeInput && !Frame(), "release native input");
FTKUI.Instance.IsModal = PartyOverviewPanel.HasNative = false;
Check(Frame(KeyCode.Tab), "view reopens");
GameLogic.Instance.m_GameAborted = true;
Frame();
Check(!Frame(), "release input at game end");
GameLogic.Instance.m_GameAborted = false;
bool Toggle() => Frame(KeyCode.F8, KeyCode.LeftControl);
Check(!Frame(KeyCode.F8), "developer mode is opt-in");
GameLogic.Instance.Online = true;
Check(!Toggle(), "deny developer controls online");
GameLogic.Instance.Online = false;
uiChatBox.Instance.Typing = true;
Check(!Toggle(), "ignore developer shortcut in chat");
uiChatBox.Instance.Typing = false;
Check(Toggle() && Frame(KeyCode.Tab) && !PartyOverview.Open, "only developer panel consumes input");
Check(Toggle() && !Frame(), "developer mode releases input");
Check(Toggle(), "open for mirror");
DeveloperMode.StartMirror();
Check(!Frame() && DeveloperMode.Mirroring, "mirror leaves game controls available");
var stance = FTKUI.Instance.m_BattleStanceButtons;
stance.m_Initialized = EncounterSession.Instance.m_IsInCombat = true;
stance.CombatCow = player;
DeveloperMode.Select(stance.m_CombatActionProfile, true);
Frame();
Check(BattleWatchPanel.Last.Action == WatchAction.Attack, "mirror renders choice");
DeveloperMode.Select(stance.m_CombatActionProfile, false);
Frame();
Check(BattleWatchPanel.Last.Action == WatchAction.Choosing, "mirror clears canceled choice");
stance.m_Initialized = false;
Frame();
Check(BattleWatchPanel.Last.Action == WatchAction.Hidden, "turn end hides mirror");
GameLogic.Instance.Online = true;
Frame();
Check(!DeveloperMode.Mirroring && !DeveloperMode.Blocking, "joining multiplayer stops simulation");
Console.WriteLine($"파티 장비 및 정보 모의 테스트 {passed}개 통과");
