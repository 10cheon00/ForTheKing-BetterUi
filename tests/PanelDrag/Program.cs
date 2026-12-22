using System;
using BepInEx.Configuration;
using FtkUi;
using UnityEngine;
using UnityEngine.EventSystems;

int checks = 0;
void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
    checks++;
}

void At(RectTransform panel, float x, float y, string message) =>
    Check(Math.Abs(panel.localPosition.x - x) < 0.01f && Math.Abs(panel.localPosition.y - y) < 0.01f, message);

PanelDrag.Configure(new ConfigFile());
var damage = new RectTransform { rect = new Rect(0, 0, 300, 180) };
var log = new RectTransform { rect = new Rect(-510, 0, 510, 348) };
var preview = PanelDrag.Attach(damage, PanelDrag.Damage);
var journal = PanelDrag.Attach(log, PanelDrag.Journal);
var screen = new Rect(-800, 450, 1600, 900);
var home = new Vector2(340, 0);
preview.Layout(screen, home, 40, 20);
journal.Layout(new Rect(-1588, 279, 1600, 900), new Vector2(-572, 0), 44);
At(damage, 340, -20, "preview header above body");
At(log, -62, 0, "journal beside toggle");
var e = new PointerEventData { pressPosition = new Vector2(1200, 800), position = new Vector2(400, 1000) };
preview.OnBeginDrag(e);
Check(GameObject.ShieldActive, "block hover while dragging");
preview.OnDrag(e);
preview.Restore();
At(damage, -60, 80, "scaled pointer delta from press point");
preview.OnEndDrag(e);
Check(!GameObject.ShieldActive, "release hover block");
damage.rect = new Rect(0, 0, 340, 300);
preview.Layout(screen, home, 40, 20);
At(damage, -60, 80, "more damage rows preserve title position");
preview.Layout(new Rect(-600, 337.5f, 1200, 675), home, 40, 20);
At(damage, -45, 55, "resolution change");
preview.Layout(new Rect(-400, 225, 800, 450), home, 40, 20);
At(damage, -30, 75, "small resolution keeps last row on screen");
preview.Layout(screen, home, 40, 20);
At(damage, -60, 80, "temporary clamp does not replace saved location");
At(log, -62, 0, "independent panels");

e.position = new Vector2(9000, -9000);
journal.OnBeginDrag(e);
journal.OnDrag(e);
journal.OnEndDrag(e);
At(log, 12, -273, "bottom right clamp");
e.position = new Vector2(-9000, 9000);
preview.OnBeginDrag(e);
preview.OnDrag(e);
preview.OnEndDrag(e);
At(damage, -800, 430, "top left includes overhang");
var reopened = PanelDrag.Attach(log, PanelDrag.Journal);
reopened.Layout(new Rect(-1588, 279, 1600, 900), new Vector2(-572, 0), 44);
At(log, 12, -273, "recreated journal reads saved placement");
e.button = PointerEventData.InputButton.Right;
reopened.OnBeginDrag(e);
reopened.OnDrag(e);
At(log, 12, -273, "ignore right button");
e.button = PointerEventData.InputButton.Left;

void Keys(params KeyCode[] keys)
{
    Input.Keys = new(keys);
    PanelDrag.CheckReset();
    preview.Restore();
}
Keys(KeyCode.U);
At(damage, -800, 430, "U alone");
Keys(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.U);
At(damage, -800, 430, "ignore extra modifiers");
uiChatBox.Instance.focused = true;
Keys(KeyCode.LeftControl, KeyCode.U);
At(damage, -800, 430, "ignore chat input");
uiChatBox.Instance.focused = false;
Keys(KeyCode.LeftControl, KeyCode.U);
At(damage, 340, -20, "reset preview");
reopened.Restore();
At(log, -62, 0, "reset while journal closed");
preview.OnBeginDrag(e);
preview.OnDrag(e);
Keys(KeyCode.RightControl, KeyCode.U);
preview.OnEndDrag(e);
preview.Restore();
At(damage, 340, -20, "reset cancels active drag");
Check(!GameObject.ShieldActive, "reset releases pointer");
var sample = new RectTransform { rect = damage.rect };
var sandbox = PanelDrag.Attach(sample, null);
sandbox.Layout(screen, home, 40, 20);
preview.OnBeginDrag(e);
preview.OnDrag(e);
preview.OnEndDrag(e);
sandbox.OnBeginDrag(e);
sandbox.OnDrag(e);
sandbox.OnEndDrag(e);
sandbox.Restore();
At(sample, -800, 430, "sample position is held in memory");
Input.Keys = new() { KeyCode.LeftControl, KeyCode.U };
PanelDrag.CheckReset(true);
sandbox.Restore();
preview.Restore();
At(sample, 340, -20, "developer reset restores sample");
At(damage, -800, 430, "developer reset preserves player settings");
var small = new PanelBounds(-50, 50, 100, 100, 500, 500);
Check(small.ClampX(900) == -50 && small.ClampY(-900) == 50, "oversized panel keeps title in view");
var bounds = new PanelBounds(0, 100, 100, 100, 30, 30);
Check(bounds.LoadX(float.NaN, 30) == 30 && bounds.LoadY(2, 55) == 55, "invalid saved coordinates");
Console.WriteLine($"창 이동 및 초기화 모의 테스트 {checks}개 통과");
