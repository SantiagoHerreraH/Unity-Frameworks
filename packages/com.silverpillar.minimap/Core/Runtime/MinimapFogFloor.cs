using System;
using UnityEngine;

namespace SilverPillar.Minimap
{
    // Persistent, CPU-side alpha mask. Only uploaded when a previously hidden texel is revealed.
    internal sealed class MinimapFogFloor : IDisposable
    {
        public readonly Rect Bounds;
        public readonly Texture2D Texture;
        private readonly Color32[] m_Pixels;
        private readonly int m_Width, m_Height;
        private Vector2Int m_LastCell = new Vector2Int(int.MinValue, int.MinValue);
        private float m_LastRadius = -1;
        public MinimapFogFloor(Rect bounds, float unitsPerPixel, int maxResolution)
        {
            Bounds = bounds;
            float cell = Mathf.Max(0.1f, unitsPerPixel, bounds.width / Mathf.Max(16, maxResolution), bounds.height / Mathf.Max(16,
                maxResolution));
            m_Width = Mathf.Clamp(Mathf.CeilToInt(bounds.width / cell), 1, maxResolution);
            m_Height = Mathf.Clamp(Mathf.CeilToInt(bounds.height / cell), 1, maxResolution);
            Texture = new Texture2D(m_Width, m_Height, TextureFormat.RGBA32, false, true)
            {
                name = "Minimap Fog",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            m_Pixels = new Color32[m_Width * m_Height];
            Reset();
        }

        public Vector2 UV(Vector2 world) => new Vector2((world.x - Bounds.xMin) / Bounds.width, (world.y - Bounds.yMin) / Bounds.height);
        private Vector2Int Cell(Vector2 world)
        {
            var uv = UV(world);
            return new Vector2Int(Mathf.FloorToInt(uv.x * m_Width), Mathf.FloorToInt(uv.y * m_Height));
        }

        public void RevealPlayer(Vector2 world, float radius)
        {
            var cell = Cell(world);
            if (cell == m_LastCell && Mathf.Approximately(radius, m_LastRadius))
            {
                return;
            }
            m_LastCell = cell;
            m_LastRadius = radius;
            Reveal(world, radius);
        }

        public void Reveal(Vector2 world, float radius)
        {
            if (radius <= 0)
            {
                return;
            }
            var a = Cell(world - Vector2.one * radius);
            var b = Cell(world + Vector2.one * radius);
            bool changed = false;
            float r2 = radius * radius;
            for (int y = Mathf.Max(a.y, 0); y <= Mathf.Min(b.y, m_Height - 1); y++)
            {
                for (int x = Mathf.Max(a.x, 0); x <= Mathf.Min(b.x, m_Width - 1); x++)
                {
                    int i = y * m_Width + x;
                    if (m_Pixels[i].a == 0)
                    {
                        continue;
                    }
                    Vector2 p = new Vector2(Bounds.xMin + (x + 0.5f) * Bounds.width / m_Width, Bounds.yMin + (y + 0.5f) * Bounds.height / m_Height);
                    if ((world - p).sqrMagnitude > r2)
                    {
                        continue;
                    }
                    m_Pixels[i].a = 0;
                    changed = true;
                }
            }
            if (changed)
            {
                Upload();
            }
        }

        public void RevealAll()
        {
            for (int i = 0; i < m_Pixels.Length; i++)
            {
                m_Pixels[i].a = 0;
            }
            Upload();
        }

        public void Reset()
        {
            for (int i = 0; i < m_Pixels.Length; i++)
            {
                m_Pixels[i] = new Color32(255, 255, 255, 255);
            }
            m_LastCell = new Vector2Int(int.MinValue, int.MinValue);
            m_LastRadius = -1;
            Upload();
        }

        private void Upload()
        {
            Texture.SetPixels32(m_Pixels);
            Texture.Apply(false, false);
        }

        public MinimapExplorationData.FogEntry Capture(int floor)
        {
            var data = new MinimapExplorationData.FogEntry
            {
                FloorID = floor, Width = m_Width, Height = m_Height
            };
            for (int i = 0; i < m_Pixels.Length; i++)
            {
                if (m_Pixels[i].a == 0)
                {
                    data.Revealed.Add(i);
                }
            }
            return data;
        }

        public void Restore(MinimapExplorationData.FogEntry data)
        {
            if (data.Width != m_Width || data.Height != m_Height || data.Revealed == null)
            {
                return;
            }
            foreach (int i in data.Revealed)
            {
                if (i >= 0 && i < m_Pixels.Length)
                {
                    m_Pixels[i].a = 0;
                }
            }
            Upload();
        }

        public void Dispose()
        {
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(Texture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(Texture);
            }
        }
    }
}
