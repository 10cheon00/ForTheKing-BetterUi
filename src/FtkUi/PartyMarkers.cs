using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace FtkUi
{
    [HarmonyPatch(typeof(FTKHub), nameof(FTKHub.EnterFahrul))]
    internal static class PartyMarkers
    {
        private static GameLogic game;
        private static FTKHub hub;
        private static Transform layer;
        private static readonly PartyMarkerLayout Layout = new PartyMarkerLayout();
        private static readonly List<Badge> Badges = new List<Badge>();
        private static readonly List<uiPortraitHolder> Holders = new List<uiPortraitHolder>();
        private static readonly List<Placement> Placements = new List<Placement>();

        private struct Placement
        {
            internal RectTransform Rect;
            internal Vector2 Original;
            internal Vector3 Center;
        }

        [HarmonyPostfix]
        private static void Start(FTKHub __instance)
        {
            Stop();
            hub = __instance;
            game = GameLogic.Instance;
        }

        internal static void Refresh()
        {
            RestorePositions();
            if (!game || !hub || game.m_GameAborted)
            {
                if (layer || Badges.Count > 0)
                    Stop();
                return;
            }

            var camera = hub.m_OverworldCamera;
            var ui = FTKUI.Instance;
            var party = hub.m_CharacterOverworlds;
            if (!camera || !camera.isActiveAndEnabled || !ui || ui.IsModal || !ui.m_MainCanvas ||
                party == null || party.Count == 0)
            {
                Hide();
                return;
            }

            var manager = uiPortraitHolderManager.Instance;
            var hud = uiGameTrackerHUD.Instance;
            if (!manager || !manager.gameObject.activeInHierarchy || !hud || !hud.m_CurrentDay || !hud.m_CurrentDay.font)
            {
                Hide();
                return;
            }

            if (!layer || layer.parent != manager.transform)
            {
                RemoveLayer();
                layer = new GameObject("BetterUI Party", typeof(RectTransform)).transform;
                layer.SetParent(manager.transform, false);
                layer.SetAsFirstSibling();
                Canvas.willRenderCanvases += PositionNativeUI;
            }

            var canvas = ui.m_MainCanvas.rect;
            int? localId = game.IsMultiplayer() ? PhotonNetwork.player?.ID ?? 0 : (int?)null;
            Layout.Collect(party, camera, canvas, localId);

            if (Layout.Count == 0)
            {
                Hide();
                return;
            }
            if (!layer.gameObject.activeSelf)
                layer.gameObject.SetActive(true);
            manager.GetComponentsInChildren(false, Holders);
            int next = 0;
            for (int i = 0; i < Layout.Count; i++)
            {
                var group = Layout[i];
                int first = next;
                float textWidth = 0f;
                for (int row = 0; row < group.Count; row++)
                {
                    if (next == Badges.Count)
                        Badges.Add(new Badge(layer));
                    var badge = Badges[next++];
                    badge.SetLabel(group[row], hud.m_CurrentDay.font);
                    textWidth = Mathf.Max(textWidth, badge.TextWidth);
                }
                Layout.Place(i, textWidth);
                for (int row = 0; row < group.Count; row++)
                    Badges[first + row].Place(group, row, canvas, manager.m_Prefab);
            }
            Holders.Clear();
            for (int i = next; i < Badges.Count; i++)
                Badges[i].Hide();
        }

        // Include passenger portraits, which can belong to a carrier instead of a tile.
        private static uiPortraitActionPoint FindPortrait(CharacterOverworld player)
        {
            foreach (var holder in Holders)
            {
                if (holder.m_PortraitActionPoints == null)
                    continue;
                foreach (var icon in holder.m_PortraitActionPoints)
                    if (icon && icon.m_Cow == player && icon.gameObject.activeInHierarchy)
                        return icon;
            }
            return null;
        }

        private static void Move(RectTransform rect, Vector3 center)
        {
            if (rect && rect.gameObject.activeInHierarchy)
                Placements.Add(new Placement { Rect = rect, Original = rect.anchoredPosition, Center = center });
        }

        // Wait for both the game's LateUpdate and the portrait holder's layout group.
        // Move parents before their children. The two movement shields use different pivots.
        private static void PositionNativeUI()
        {
            if (!layer || !layer.gameObject.activeInHierarchy)
                return;
            foreach (var item in Placements)
            {
                var rect = item.Rect;
                if (rect && rect.gameObject.activeInHierarchy)
                    rect.position += layer.TransformPoint(item.Center) - rect.TransformPoint(rect.rect.center);
            }
        }

        private static void RestorePositions()
        {
            foreach (var item in Placements)
                if (item.Rect)
                    item.Rect.anchoredPosition = item.Original;
            Placements.Clear();
        }

        private static void Hide()
        {
            if (layer && layer.gameObject.activeSelf)
                layer.gameObject.SetActive(false);
        }

        private static void RemoveLayer()
        {
            Canvas.willRenderCanvases -= PositionNativeUI;
            RestorePositions();
            Holders.Clear();
            Layout.Clear();
            if (layer)
                Object.Destroy(layer.gameObject);
            layer = null;
            Badges.Clear();
        }

        internal static void Stop()
        {
            RemoveLayer();
            hub = null;
            game = null;
        }

        internal sealed class Badge
        {
            private static readonly Color Gold = new Color(1f, 0.83f, 0.43f);
            private static readonly Color Blue = new Color(0.55f, 0.86f, 1f);
            private static readonly Color Ink = new Color(0.075f, 0.07f, 0.10f);
            private readonly Image frame;
            private readonly Image pin;
            private readonly Text label;
            private uiPortraitActionPoint portrait;
            internal float TextWidth { get; private set; }

            internal Badge(Transform parent)
            {
                frame = Create<Image>("Party names", parent);
                var rect = frame.rectTransform;
                pin = Create<Image>("Location", rect);
                var tip = pin.rectTransform;
                tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 0f);
                tip.sizeDelta = new Vector2(14f, 14f);
                tip.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var center = Create<Image>("Center", tip);
                center.color = Ink;
                center.rectTransform.sizeDelta = new Vector2(7f, 7f);

                var background = Create<Image>("Background", rect);
                background.color = Ink;
                Inset(background.rectTransform, 2f);
                label = Create<Text>("Names", rect);
                Inset(label.rectTransform, 4f);
                label.alignment = TextAnchor.MiddleCenter;
                label.supportRichText = false;
                label.fontSize = 22;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 12;
                label.resizeTextMaxSize = 22;
            }

            private static T Create<T>(string name, Transform parent) where T : Graphic
            {
                var obj = new GameObject(name, typeof(RectTransform));
                obj.transform.SetParent(parent, false);
                var graphic = obj.AddComponent<T>();
                graphic.raycastTarget = false;
                return graphic;
            }

            private static void Inset(RectTransform rect, float padding)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.one * padding;
                rect.offsetMax = -rect.offsetMin;
            }

            internal void SetLabel(PartyMarkerLayout.Member member, Font font)
            {
                if (!frame.gameObject.activeSelf)
                    frame.gameObject.SetActive(true);
                label.color = member.Mine ? Gold : Color.white;
                frame.color = pin.color = member.Mine ? Gold : Blue;
                if (label.text == member.Caption && label.font == font)
                    return;
                label.font = font;
                label.text = member.Caption;
                TextWidth = label.preferredWidth;
            }

            internal void Place(PartyMarkerLayout.Group group, int row, Rect canvas, uiPortraitHolder prefab, bool preview = false)
            {
                var player = group[row].Player;
                float y = group.RowY(row) - canvas.height / 2f;
                float x = group.NameX - canvas.width / 2f;
                var rect = frame.rectTransform;
                rect.sizeDelta = new Vector2(group.Width - PartyMarkerLayout.PortraitInset, PartyMarkerLayout.LabelHeight);
                rect.anchoredPosition = new Vector2(x, y);
                bool bottom = row == group.Count - 1;
                if (pin.gameObject.activeSelf != bottom)
                    pin.gameObject.SetActive(bottom);
                float pinX = group.X + group.PinOffset;
                float pinDrop = pinX < group.PortraitX + PartyMarkerLayout.PortraitSize / 2f
                    ? (PartyMarkerLayout.PortraitSize - PartyMarkerLayout.LabelHeight) / 2f : 0f;
                pin.rectTransform.anchoredPosition = new Vector2(pinX - group.NameX, -5f - pinDrop);

                var native = preview ? null : FindPortrait(player);
                var iconCenter = new Vector3(group.PortraitX - canvas.width / 2f, y, 0f);
                if (native)
                    Move((RectTransform)native.transform, iconCenter);
                ShowPortrait(native ? null : player, prefab, iconCenter.x - x);

                if (preview || !player.m_CharacterStats.m_IsMyTurn)
                    return;
                var shield = new Vector3(x, group.ShieldBottom + PartyMarkerLayout.ShieldHeight / 2f - canvas.height / 2f, 0f);
                if (native && native.m_ActionPoint && native.m_ActionPoint.gameObject.activeInHierarchy)
                    Move((RectTransform)native.m_ActionPoint.transform, shield);
                else
                {
                    var points = uiActionPointLabel.Instance;
                    if (points)
                        Move(points.m_DisplayRoot, shield);
                }
            }

            // On open terrain the game shows only the model. Use the same hexagonal
            // UI template as towns, with the live HUD texture and no input handlers.
            private void ShowPortrait(CharacterOverworld player, uiPortraitHolder prefab, float offset)
            {
                var hud = player ? player.m_UIPlayMainHud : null;
                var texture = hud && hud.m_Portrait ? hud.m_Portrait.texture : null;
                if (!texture)
                {
                    if (portrait && portrait.gameObject.activeSelf)
                        portrait.gameObject.SetActive(false);
                    return;
                }
                if (!portrait)
                {
                    if (!prefab || prefab.m_PortraitActionPoints == null || prefab.m_PortraitActionPoints.Count == 0)
                        return;
                    portrait = Object.Instantiate(prefab.m_PortraitActionPoints[0], frame.transform, false);
                    portrait.m_ActionPoint.gameObject.SetActive(false);
                    portrait.m_GraveStone.gameObject.SetActive(false);
                    foreach (var graphic in portrait.GetComponentsInChildren<Graphic>(true))
                        graphic.raycastTarget = false;
                    var rect = (RectTransform)portrait.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                }
                portrait.m_Cow = player;
                portrait.m_Portrait.texture = texture;
                ((RectTransform)portrait.transform).anchoredPosition = new Vector2(offset, 0f);
                if (!portrait.gameObject.activeSelf)
                    portrait.gameObject.SetActive(true);
            }

            internal void Hide()
            {
                if (frame.gameObject.activeSelf)
                    frame.gameObject.SetActive(false);
            }
        }
    }
}
