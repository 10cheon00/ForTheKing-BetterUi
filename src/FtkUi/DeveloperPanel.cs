using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FtkUi.PartyOverviewPanel;

namespace FtkUi
{
    internal sealed partial class DeveloperPanel
    {
        private static readonly string[] Tabs =
            { "관전 · 피해", "기록 · 창 이동", "파티원 위치", "파티 장비", "상태이상", "패시브", "배속" };
        private static readonly Color Sky = new Color(.55f, .86f, 1f);
        private readonly RectTransform canvas, root, stage;
        private readonly Image[] tabs = new Image[Tabs.Length];
        private RectTransform page;
        private Action update;
        private int nextPage = 0;
        private PartyOverviewPanel overview;
        private bool showParty;
        internal Font Font { get; }

        internal DeveloperPanel(RectTransform canvas, Font font)
        {
            this.canvas = canvas;
            Font = font;
            var dim = Box(canvas, "BetterUI Developer", 0, 0, 0, 0, new Color(.02f, .02f, .035f, .92f));
            dim.raycastTarget = true;
            root = dim.rectTransform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            stage = Box(root, "Lab", 0, 0, 1400, 850, Ink).rectTransform;
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f);
            stage.anchoredPosition = Vector2.zero;
            Label("BetterUI    개발자 모드", 30, 14, 400, 54, 32, Gold);
            Label("로컬 테스트   ·   게임은 계속 진행됩니다", 448, 17, 580, 48, 20, Muted);
            Button("Ctrl + F8    닫기  ×", 1140, 18, 230, DeveloperMode.Stop);
            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                tabs[i] = Button(Tabs[i], 30 + i * 193, 85, 182, () => nextPage = index);
            }
            Box(stage, "Rule", 30, 145, 1340, 1, Brass);
        }

        internal void Refresh()
        {
            if (!root || !root.gameObject.activeInHierarchy)
            {
                DeveloperMode.Stop();
                return;
            }
            if (root.GetSiblingIndex() != canvas.childCount - 1)
                root.SetAsLastSibling();
            stage.localScale = Vector3.one * Mathf.Max(.01f, Mathf.Min(
                (canvas.rect.width - 30) / 1400, (canvas.rect.height - 30) / 850));
            if (overview != null)
            {
                if (!showParty || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab))
                {
                    overview.Remove();
                    overview = null;
                    showParty = false;
                }
                else
                    overview.Refresh();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                DeveloperMode.Stop();
                return;
            }
            if (nextPage >= 0)
            {
                int tab = nextPage;
                nextPage = -1;
                PartyOverviewPanel.Remove(page);
                update = null;
                page = Box(stage, "Preview", 30, 165, 1340, 655, new Color(.11f, .105f, .135f)).rectTransform;
                page.pivot = new Vector2(.5f, .5f);
                page.anchoredPosition = new Vector2(700, -492.5f);
                for (int i = 0; i < tabs.Length; i++)
                    tabs[i].color = i == tab ? new Color(.38f, .28f, .16f) : Slot;
                switch (tab)
                {
                    case 0: Combat(false); break;
                    case 1: Combat(true); break;
                    case 2: Markers(); break;
                    case 3: Party(); break;
                    case 4: Effects(); break;
                    case 5: Skills(); break;
                    case 6: Speed(); break;
                }
            }
            update?.Invoke();
            if (showParty)
            {
                overview = new PartyOverviewPanel(root, Font, () => showParty = false);
                if (overview.Sync(FTKHub.Instance.m_CharacterOverworlds))
                    overview.Refresh();
                else
                    showParty = false;
            }
        }

        private Text Label(string value, float x, float y, float w, float h, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = Rect(page ? page : stage, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = text.resizeTextMaxSize = size;
            text.resizeTextMinSize = 13;
            text.resizeTextForBestFit = true;
            text.supportRichText = text.raycastTarget = false;
            text.color = color;
            text.alignment = align;
            text.text = value;
            return text;
        }

        private Image Button(string caption, float x, float y, float w, Action click)
        {
            var face = Box(page ? page : stage, "Button", x, y, w, 46, Slot);
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.highlightedColor = new Color(1.55f, 1.5f, 1.45f);
            colors.pressedColor = new Color(.74f, .74f, .74f);
            button.colors = colors;
            button.onClick.AddListener(() => click());
            Label(caption, x + 5, y, w - 10, 46, 20, Gold, TextAnchor.MiddleCenter);
            return face;
        }

        private void Party()
        {
            Label("장비와 소지품", 52, 65, 700, 52, 32, Gold);
            Label("현재 파티의 실제 데이터를 읽습니다. 캐릭터마다 정보와 장비를 바꾸고 아이템 설명을 확인하세요.",
                52, 140, 1220, 48, 22, Color.white);
            Label("Tab이나 Esc로 파티 창을 닫으면 테스트 화면으로 돌아옵니다.", 52, 195, 1000, 42, 20, Muted);
            Button("파티 창 열기", 52, 276, 240, () => showParty = true);
            showParty = true;
        }

        private void Speed()
        {
            Label("배속 조작 권한", 52, 60, 700, 48, 30, Gold);
            Label("호스트는 배속 버튼을 직접 누를 수 있습니다. 참가자는 호스트가 보낸 배속만 확인합니다.",
                52, 120, 1200, 45, 21, Color.white);
            Label("실제 게임 속도는 바뀌지 않습니다.", 52, 175, 800, 40, 20, Muted);
            bool host = true;
            int speed = 1;
            var sample = new SpeedControls(page, Font, value => speed = value);
            sample.Root.anchoredPosition = new Vector2(-310, -305);
            var state = Label("", 52, 290, 554, 70, 25, Sky);
            Button("호스트", 52, 390, 180, () => host = true);
            Button("참가자", 248, 390, 180, () => host = false);
            Button("배속 수신 재현", 444, 390, 216, () => speed = speed % 3 + 1);
            update = () =>
            {
                sample.Refresh(speed, host);
                state.text = (host ? "호스트" : "참가자") + "    ·    " + speed + "배속";
            };
        }

        private void Markers()
        {
            bool shared = true, edge = false;
            int active = 0;
            RectTransform area = null;
            Label("같은 이름을 가진 세 캐릭터의 초상화, 이동 칸 수와 이름표 겹침을 확인하세요.",
                28, 16, 1260, 42, 21, Muted);
            Button("합류 / 분리", 28, 76, 200, () => { shared = !shared; Draw(); });
            Button("다음 턴", 245, 76, 200, () => { active = (active + 1) % 3; Draw(); });
            Button("화면 가장자리", 462, 76, 200, () => { edge = !edge; Draw(); });
            void Draw()
            {
                PartyOverviewPanel.Remove(area);
                area = Box(page, "Map", 20, 140, 1300, 495, Ink).rectTransform;
                area.pivot = new Vector2(.5f, .5f);
                area.anchoredPosition = new Vector2(670, -387.5f);
                var players = FTKHub.Instance.m_CharacterOverworlds.FindAll(p => p && p.m_CharacterStats);
                if (players.Count == 0)
                    return;
                var layout = new PartyMarkerLayout();
                layout.Begin(area.rect);
                for (int i = 0; i < 3; i++)
                {
                    float x = shared ? .5f : .2f + .3f * i;
                    if (edge)
                        x = shared || i == 2 ? .99f : i == 0 ? .01f : .5f;
                    layout.Add(shared ? 0 : i, players[i % players.Count], "모험가", i == active,
                        x, edge ? .96f : .22f, 1f, i == active);
                }
                var manager = uiPortraitHolderManager.Instance;
                for (int i = 0; i < layout.Count; i++)
                {
                    var group = layout[i];
                    var badges = new List<PartyMarkers.Badge>();
                    float width = 0;
                    for (int j = 0; j < group.Count; j++)
                    {
                        var badge = new PartyMarkers.Badge(area);
                        badge.SetLabel(group[j], Font);
                        width = Mathf.Max(width, badge.TextWidth);
                        badges.Add(badge);
                    }
                    layout.Place(i, width);
                    for (int j = 0; j < badges.Count; j++)
                        badges[j].Place(group, j, area.rect, manager ? manager.m_Prefab : null, true);
                    if (!group.HasTurn)
                        continue;
                    var shield = Box(area, "Movement", group.NameX - 24,
                        area.rect.height - group.ShieldBottom - 58, 48, 58, Brass);
                    var text = Rect(shield.transform, "Count", 0, 0, 48, 58).gameObject.AddComponent<Text>();
                    text.font = Font;
                    text.text = (5 - active).ToString();
                    text.fontSize = 30;
                    text.alignment = TextAnchor.MiddleCenter;
                }
            }
            Draw();
        }

        internal void Remove() => PartyOverviewPanel.Remove(root);
    }
}
