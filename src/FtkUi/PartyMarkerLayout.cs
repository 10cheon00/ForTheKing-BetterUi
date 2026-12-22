using System;
using System.Collections.Generic;
using UnityEngine;

namespace FtkUi
{
    // Coordinates are in canvas units, measured from the lower left.
    internal sealed class PartyMarkerLayout
    {
        // Native world-map portrait and movement shield, in canvas units.
        internal const float PortraitSize = 72f;
        internal const float ShieldHeight = 71f;
        internal const float PortraitInset = PortraitSize - 8f;
        internal const float LabelHeight = 37f;
        private const float RowHeight = PortraitSize + 2f;

        internal sealed class Member
        {
            internal CharacterOverworld Player;
            internal string Caption;
            internal bool Mine;
            private string name;

            internal void Set(CharacterOverworld player, string value, bool mine)
            {
                // Identical display names can belong to different characters.
                Player = player;
                if (name == value && Mine == mine)
                    return;
                name = value;
                Mine = mine;
                Caption = value.Replace('\r', ' ').Replace('\n', ' ') + (mine ? " (나)" : "");
            }
        }

        internal sealed class Group
        {
            private readonly List<Member> members = new List<Member>();
            private float sumX;
            private int turnIndex;
            internal int Key;
            internal int Count { get; private set; }
            internal bool HasTurn => turnIndex >= 0;
            // Put the active character immediately below the shield, even on a shared tile.
            internal Member this[int row] => members[row > turnIndex ? row : row == 0 ? turnIndex : row - 1];
            internal float X, Y, Width, Height, PinOffset;
            internal float RowY(int index) => Y + (Count - index - 1) * RowHeight + PortraitSize / 2f;
            internal float PortraitX => X - Width / 2f + PortraitSize / 2f;
            internal float NameX => X + PortraitInset / 2f;
            internal float ShieldBottom => RowY(0) + PortraitSize / 2f + 4f;

            internal void Reset(int key)
            {
                Key = key;
                Count = 0;
                turnIndex = -1;
                sumX = Y = 0f;
            }

            internal void Add(CharacterOverworld player, string name, bool mine, float x, float y, bool active)
            {
                if (Count == members.Count)
                    members.Add(new Member());
                if (active)
                    turnIndex = Count;
                members[Count++].Set(player, name, mine);
                sumX += x;
                X = sumX / Count;
                Y = Math.Max(Y, y);
                Height = (Count - 1) * RowHeight + PortraitSize + (HasTurn ? ShieldHeight + 4f : 0f);
            }
        }

        private readonly List<Group> groups = new List<Group>();
        internal int Count { get; private set; }
        internal Group this[int index] => groups[index];
        private float width, height;

        internal void Clear()
        {
            groups.Clear();
            Count = 0;
        }

        internal void Begin(Rect canvas)
        {
            Count = 0;
            width = canvas.width;
            height = canvas.height;
        }

        internal void Collect(List<CharacterOverworld> party, Camera camera, Rect canvas, int? localId)
        {
            Begin(canvas);
            if (!camera || !camera.isActiveAndEnabled || party == null || width <= 0 || height <= 0)
                return;

            foreach (var player in party)
            {
                if (!player || !player.m_CharacterStats || player.m_WaitForRespawn || !player.m_HexLand)
                    continue;
                var stats = player.m_CharacterStats;
                if (stats.m_IsInCombat || player.IsInDungeon())
                    continue;

                // m_HexLand falls back to the last tile while walking. Use the actual
                // tile for grouping so the moving name leaves its old group immediately.
                var tile = player._HexLand;
                int key = tile ? tile.GetInstanceID() : player.GetInstanceID();
                bool mine = localId.HasValue ? localId.Value > 0 && player.m_FTKPlayerID.PhotonID == localId.Value :
                    stats.m_IsMyTurn;
                bool visible = player.IsVisible();
                var head = player.m_Avatar ? player.m_Avatar.m_TargetTopHead : null;
                var point = head && visible ? head.position :
                    player.transform.position + Vector3.up * VisualParams.Instance.m_MarkerHeightGeneric;
                var viewport = camera.WorldToViewportPoint(point);
                string name = string.IsNullOrEmpty(stats.m_CharacterName) ? player.m_PlayerName : stats.m_CharacterName;
                Add(key, player, name, mine, viewport.x, viewport.y, viewport.z, stats.m_IsMyTurn);
            }
        }

        internal void Add(int key, CharacterOverworld player, string name, bool mine, float x, float y, float depth, bool active)
        {
            if (string.IsNullOrEmpty(name) || !(depth > 0f && x >= 0f && x <= 1f && y >= 0f && y <= 1f))
                return;

            int index = 0;
            while (index < Count && groups[index].Key != key)
                index++;
            if (index == Count)
            {
                if (Count == groups.Count)
                    groups.Add(new Group());
                groups[Count++].Reset(key);
            }
            groups[index].Add(player, name, mine, x * width, y * height, active);
        }

        internal void Place(int index, float textWidth)
        {
            var group = groups[index];
            group.Width = Math.Min(width, PortraitInset + Math.Min(248f, Math.Max(72f, textWidth + 24f)));
            float half = group.Width / 2f;
            float target = group.X;
            group.X = Math.Max(half, Math.Min(width - half, target - PortraitInset / 2f));
            float pinRange = Math.Max(0f, half - 12f);
            group.PinOffset = Math.Max(-pinRange, Math.Min(pinRange, target - group.X));
            float top = height - 48f - group.Height;
            group.Y = Math.Max(0f, Math.Min(top, group.Y + 18f));

            // When zoomed out neighboring tiles may overlap. Try above the stack first.
            float below = group.Y;
            for (int pass = 0; pass < index; pass++)
            {
                for (int i = 0; i < index; i++)
                {
                    var other = groups[i];
                    if (Math.Abs(group.X - other.X) >= half + other.Width / 2f + 4f)
                        continue;
                    if (group.Y < other.Y + other.Height + 16f && group.Y + group.Height + 16f > other.Y)
                        group.Y = other.Y + other.Height + 16f;
                    if (below < other.Y + other.Height + 16f && below + group.Height + 16f > other.Y)
                        below = other.Y - group.Height - 16f;
                }
            }
            if (group.Y > top)
                group.Y = Math.Max(0f, below);
        }
    }
}
