using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SilverPillar.Minimap
{
    internal sealed class MinimapMarkerSystem : IDisposable
    {
        private sealed class Entry
        {
            public MinimapMarker Marker;
            public Image Image;
            public Vector3 Position;
            public float Heading, NextUpdate;
            public bool Dirty = true;
            public int? Room;
            public int? Floor;
        }

        private readonly List<Entry> m_Entries = new List<Entry>();
        private readonly Dictionary<MinimapMarker, Entry> m_ByMarker = new Dictionary<MinimapMarker, Entry>();
        private readonly Stack<Image> m_Pool = new Stack<Image>();
        private readonly RectTransform m_Root;
        private readonly MinimapController m_Controller;
        private bool m_OrderDirty;
        public MinimapMarkerSystem(RectTransform root, MinimapController controller)
        {
            m_Root = root;
            m_Controller = controller;
            foreach (var marker in MinimapMarker.Active)
            {
                Register(marker);
            }
            MinimapMarker.Registered += Register;
            MinimapMarker.Unregistered += Unregister;
            MinimapMarker.Changed += Changed;
        }

        private bool Matches(MinimapMarker m) => m != null && (m.Controller == null || m.Controller == m_Controller);
        private void Register(MinimapMarker marker)
        {
            if (!Matches(marker) || m_ByMarker.ContainsKey(marker))
            {
                return;
            }
            Image image;
            if (m_Pool.Count > 0)
            {
                image = m_Pool.Pop();
            }
            else
            {
                var rect = MinimapRenderer.NewRect("Marker", m_Root);
                image = rect.gameObject.AddComponent<Image>();
                image.raycastTarget = false;
            }
            image.gameObject.SetActive(false);
            var entry = new Entry
            {
                Marker = marker,
                Image = image
            };
            m_ByMarker.Add(marker, entry);
            m_Entries.Add(entry);
            ApplyStyle(entry);
            m_OrderDirty = true;
        }

        private void Unregister(MinimapMarker marker)
        {
            if (!m_ByMarker.TryGetValue(marker, out var e))
            {
                return;
            }
            m_ByMarker.Remove(marker);
            m_Entries.Remove(e);
            e.Image.gameObject.SetActive(false);
            m_Pool.Push(e.Image);
        }

        private void Changed(MinimapMarker marker)
        {
            if (!Matches(marker))
            {
                Unregister(marker);
                return;
            }
            if (!m_ByMarker.TryGetValue(marker, out var e))
            {
                Register(marker);
                return;
            }
            e.Dirty = true;
            ApplyStyle(e);
            m_OrderDirty = true;
        }

        private static void ApplyStyle(Entry e)
        {
            e.Image.sprite = e.Marker.Icon;
            e.Image.color = e.Marker.Color;
            e.Image.rectTransform.sizeDelta = e.Marker.Size;
            e.Image.preserveAspect = true;
        }

        private void Sort()
        {
            m_Entries.Sort((a, b) => a.Marker.Priority.CompareTo(b.Marker.Priority));
            foreach (var e in m_Entries)
            {
                e.Image.rectTransform.SetAsLastSibling();
            }
        }

        public void Invalidate()
        {
            foreach (var e in m_Entries)
            {
                e.Dirty = true;
            }
        }

        public void Tick(MinimapView view)
        {
            if (m_OrderDirty)
            {
                Sort();
                m_OrderDirty = false;
            }
            float time = Time.unscaledTime;
            for (int i = 0; i < m_Entries.Count; i++)
            {
                var entry = m_Entries[i];
                var marker = entry.Marker;
                if (marker == null)
                {
                    continue;
                }
                if (entry.Dirty || !marker.IsStatic && time >= entry.NextUpdate)
                {
                    entry.Position = marker.Target.position;
                    entry.Heading = marker.Target.eulerAngles.y;
                    entry.NextUpdate = time + (marker.UpdatesPerSecond > 0 ? 1f / marker.UpdatesPerSecond : 0);
                    entry.Dirty = false;
                    entry.Room = marker.ExplicitRoom;
                    if (!entry.Room.HasValue && m_Controller.TryFindRoom(entry.Position, out int id))
                    {
                        entry.Room = id;
                    }
                    entry.Floor = null;
                    if (marker.FloorMode == MinimapMarkerFloorMode.Explicit)
                    {
                        entry.Floor = marker.Floor;
                    }
                    else if (marker.FloorMode == MinimapMarkerFloorMode.Automatic &&
                             entry.Room.HasValue &&
                             m_Controller.TryGetRoomFloor(entry.Room.Value, out int floor))
                    {
                        entry.Floor = floor;
                    }
                }
                bool show = marker.Visible &&
                    m_Controller.HasLayout &&
                    marker.Target != m_Controller.Focus &&
                    (marker.FloorMode == MinimapMarkerFloorMode.AllFloors || entry.Floor == view.DisplayedFloorID);
                if (show)
                {
                    var v = entry.Room.HasValue ? m_Controller.GetRoomVisibility(entry.Room.Value) : MinimapRoomVisibility.Hidden;
                    switch (marker.Visibility)
                    {
                        case MinimapMarkerVisibility.WhenRoomDiscovered:
                            show = v != MinimapRoomVisibility.Hidden;
                            break;
                        case MinimapMarkerVisibility.WhenRoomExplored:
                            show = v == MinimapRoomVisibility.Explored;
                            break;
                        case MinimapMarkerVisibility.WhenWithinRange:
                            show = m_Controller.Focus != null &&
                                (entry.Position - m_Controller.Focus.position).sqrMagnitude <= marker.Range * marker.Range;
                            break;
                    }
                }
                if (show)
                {
                    Vector2 pos = view.WorldToViewport(entry.Position);
                    show = view.TryConstrainMarker(ref pos, marker.Size, marker.ClampToEdge);
                    if (show)
                    {
                        var rect = entry.Image.rectTransform;
                        if (rect.anchoredPosition != pos)
                        {
                            rect.anchoredPosition = pos;
                        }
                        Quaternion rotation = Quaternion.Euler(0, 0, marker.FollowRotation ? view.MapAngle - entry.Heading : 0);
                        if (rect.localRotation != rotation)
                        {
                            rect.localRotation = rotation;
                        }
                    }
                }
                if (entry.Image.gameObject.activeSelf != show)
                {
                    entry.Image.gameObject.SetActive(show);
                }
            }
        }

        public void Dispose()
        {
            MinimapMarker.Registered -= Register;
            MinimapMarker.Unregistered -= Unregister;
            MinimapMarker.Changed -= Changed;
            foreach (var e in m_Entries)
            {
                e.Image.gameObject.SetActive(false);
                MinimapRenderer.DestroyObject(e.Image.gameObject);
            }
            foreach (var image in m_Pool)
            {
                MinimapRenderer.DestroyObject(image.gameObject);
            }
            m_Entries.Clear();
            m_ByMarker.Clear();
            m_Pool.Clear();
        }
    }
}
