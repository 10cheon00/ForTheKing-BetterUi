using System;
using System.Collections.Generic;
using FtkUi;
using UnityEngine;

var layout = new PartyMarkerLayout();
var camera = new Camera();
var canvas = new Rect(1600, 900);
var town = new HexLand();
var plain = new HexLand();
var party = new List<CharacterOverworld>();
int passed = 0;

void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    passed++;
}

CharacterOverworld Add(string name, int owner, HexLand tile, float x)
{
    var player = new CharacterOverworld { PhotonID = owner, _HexLand = tile };
    player.m_CharacterStats.m_CharacterName = name;
    player.m_Avatar.m_TargetTopHead.position = new Vector3(x, 0.5f, 1);
    party.Add(player);
    return player;
}

void Refresh(int? owner = 7)
{
    layout.Collect(party, camera, canvas, owner);
    for (int i = 0; i < layout.Count; i++)
    {
        float width = 0;
        for (int j = 0; j < layout[i].Count; j++)
            width = Math.Max(width, layout[i][j].Caption.Length * 18f);
        layout.Place(i, width);
    }
}

var a = Add("사냥꾼", 7, plain, 0.25f);
var b = Add("학자", 9, town, 0.75f);
b.m_CharacterStats.m_IsMyTurn = true;
Refresh();
Check(layout.Count == 2 && layout[0][0].Caption == "사냥꾼 (나)" && layout[1][0].Caption == "학자", "온라인 소유권");
Check(layout[0].NameX == 400 && layout[0].Y > 450, "머리 위에 이름을 중앙 정렬");
Check(!layout[0].HasTurn && layout[1].HasTurn && layout[1].Height > layout[0].Height, "소유자와 별개로 현재 턴에만 이동 숫자 공간 확보");
string original = layout[0][0].Caption;
camera.offset = new Vector3(0.125f, 0, 0);
Refresh();
Check(layout[0].NameX == 600 && ReferenceEquals(original, layout[0][0].Caption), "카메라 이동 및 이름 재사용");
camera.offset = default;
Refresh(null);
Check(!layout[0][0].Mine && layout[1][0].Caption == "학자 (나)", "로컬에서는 현재 턴 표시");
Refresh(0);
Check(!layout[0][0].Mine && !layout[1][0].Mine, "온라인 연결 전 소유자 미지정");

b._HexLand = plain;
b.m_Avatar.m_TargetTopHead.position = new Vector3(0.375f, 0.5f, 1);
Refresh();
Check(layout.Count == 1 && layout[0].Count == 2 && layout[0][0].Caption == "학자" &&
      layout[0][1].Caption == "사냥꾼 (나)" && layout[0].NameX == 500, "합류와 중앙 정렬");
var c = Add("학자", 7, plain, 0.3125f);
Refresh();
Check(layout.Count == 1 && layout[0].Count == 3 && layout[0][2].Caption == "학자 (나)", "동명 캐릭터와 다중 소유");
Check(layout[0].RowY(0) - layout[0].RowY(1) >= PartyMarkerLayout.PortraitSize &&
      layout[0].RowY(1) - layout[0].RowY(2) >= PartyMarkerLayout.PortraitSize, "같은 칸의 초상화 간격");
Check(layout[0][0].Player == b && layout[0].ShieldBottom > layout[0].RowY(0) + PartyMarkerLayout.PortraitSize / 2,
      "같은 칸에서 현재 턴의 캐릭터를 이동 숫자 바로 아래로 정렬");
b.PhotonID = 7;
b.m_CharacterStats.m_IsMyTurn = false;
c.m_CharacterStats.m_IsMyTurn = true;
Refresh();
Check(layout[0][0].Player == c && layout[0][1].Player == a && layout[0][2].Player == b, "턴 순서에 맞춰 초상화와 이름이 함께 이동");
c.m_CharacterStats.m_IsMyTurn = false;
Refresh();
(party[1], party[2]) = (party[2], party[1]);
Refresh();
Check(layout[0][1].Caption == layout[0][2].Caption && layout[0][1].Player == c && layout[0][2].Player == b,
      "이름과 소유자가 같아도 순서 변경 시 초상화 갱신");
(party[1], party[2]) = (party[2], party[1]);
b.PhotonID = 9;
b.m_CharacterStats.m_IsMyTurn = true;
c.Last = plain;
c._HexLand = null;
Refresh();
Check(layout.Count == 2 && layout[0].Count == 2 && layout[1][0].Player == c, "이동 중 직전 타일에서 분리");
c._HexLand = town;
b._HexLand = town;
Refresh();
Check(layout.Count == 2 && layout[1].Count == 2 && layout[1][0].Caption == "학자" && layout[1][1].Caption == "학자 (나)", "다른 타일로 재합류");
c.m_WaitForRespawn = true;
b.Dungeon = true;
Refresh();
Check(layout.Count == 1 && layout[0][0].Caption == "사냥꾼 (나)", "던전과 부활 대기 제외");
a.m_CharacterStats.m_IsInCombat = true;
Refresh();
Check(layout.Count == 0, "전투 중 숨김");
a.m_CharacterStats.m_IsInCombat = false;
a.Visible = false;
a.transform.position = new Vector3(0.5f, 0.5f, 1);
a.m_CharacterStats.m_IsMyTurn = true;
Refresh();
Check(layout.Count == 1 && layout[0].NameX == 800 && layout[0].Y > 495 && layout[0].HasTurn, "축소된 캐릭터와 초상화");
a.m_CharacterStats.m_IsMyTurn = false;
a.Visible = true;
a.m_CharacterStats.m_CharacterName = "";
a.m_PlayerName = "우주\n여행";
Refresh();
Check(layout[0][0].Caption == "우주 여행 (나)" && !layout[0].HasTurn, "이름 대체, 줄바꿈 제거 및 턴 변경");
camera.isActiveAndEnabled = false;
Refresh();
Check(layout.Count == 0, "월드맵 카메라 꺼짐");
camera.isActiveAndEnabled = true;
foreach (var point in new[] { new Vector3(-1, 0, 1), new Vector3(0, 1.1f, 1),
    new Vector3(0.5f, 0.5f, -1), new Vector3(float.NaN, 0, 1) })
{
    a.m_Avatar.m_TargetTopHead.position = point;
    Refresh();
    Check(layout.Count == 0, "화면 밖 또는 잘못된 위치 제외");
}

// Simulate zooming out until three different tiles project to almost the same point.
b.Dungeon = false;
c.m_WaitForRespawn = false;
c._HexLand = new HexLand();
a.m_CharacterStats.m_CharacterName = new string('가', 40);
foreach (float x in new[] { 0f, 0.5f, 1f })
foreach (float y in new[] { 0f, 0.5f, 1f })
{
    foreach (var member in party)
        member.m_Avatar.m_TargetTopHead.position = new Vector3(x, y, 1);
    Refresh();
    Check(layout.Count == 3, "서로 다른 타일 유지");
    for (int i = 0; i < layout.Count; i++)
    {
        var g = layout[i];
        float labelLeft = g.NameX - (g.Width - PartyMarkerLayout.PortraitInset) / 2;
        Check(g.PortraitX < labelLeft && g.PortraitX + PartyMarkerLayout.PortraitSize / 2 >= labelLeft,
              "닉네임 왼쪽에 붙은 초상화");
        if (g.HasTurn)
            Check(g.ShieldBottom > g.RowY(0) + PartyMarkerLayout.LabelHeight / 2 &&
                  g.ShieldBottom + PartyMarkerLayout.ShieldHeight <= g.Y + g.Height, "숫자가 이름표를 가리지 않고 그룹 영역 내에 있음");
        Check(Math.Abs(g.X + g.PinOffset - x * canvas.width) <= 12f, "화면 가장자리에서도 아이콘이 캐릭터를 가리킴");
        Check(g.X >= g.Width / 2 && g.X + g.Width / 2 <= canvas.width &&
              g.Y >= 0 && g.Y + g.Height <= canvas.height, "화면 경계");
        for (int j = 0; j < i; j++)
        {
            var other = layout[j];
            Check(g.Y >= other.Y + other.Height || other.Y >= g.Y + g.Height, "이름표 겹침 방지");
        }
    }
}
party.Clear();
party.Add(null);
Refresh();
Check(layout.Count == 0, "파티 해제 후 이름표 제거");
Console.WriteLine($"파티원 위치 모의 테스트 {passed}개 통과");
